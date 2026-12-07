using System.Text;
using System.Text.RegularExpressions;

namespace Sdd;

public sealed record Waiver(string Regle, string Portee, string Justification, int Line = 0);

/// <summary>Configuration d'un gate individuel (exécuté séquentiellement).</summary>
public sealed record GateConfig(string Name, string Command, bool Required = true);

/// <summary>Règle d'impact croisé : déclenche des commandes selon les fichiers modifiés (git diff).</summary>
public sealed record ImpactRuleConfig(
    string Name,
    List<string> Match,
    List<string> Run,
    bool Only = false,
    bool SkipDefaultOnTaskDone = false
);

/// <summary>Configuration des règles de lint additionnelles.</summary>
public sealed record LintRulesConfig(
    string NoExistenceOnlyVerify = "off", // "off" | "warn" | "error"
    UcTraceabilityConfig? UcTestTraceability = null
);

/// <summary>Configuration de la traçabilité UC ↔ tests.</summary>
public sealed record UcTraceabilityConfig(
    string Level = "off", // "off" | "warn" | "error"
    string TestsPath = "tests/"
);

/// <summary>Configuration de la phase QA.</summary>
public sealed record QaConfig(
    List<string>? BlockingSeverities = null, // défaut ["P0","P1"]
    string FindingsFile = "docs/QA_FINDINGS.md"
);

/// <summary>
/// Lecteur sdd.toml minimal (sections [projet], [doctrine], [[waiver]], [gates], [lintRules], [qa]).
/// Écrire un parser maison évite toute dépendance NuGet (règle dure P1/P2).
/// </summary>
public static class TomlLite
{
    public sealed class ProjectMeta
    {
        public string Nom { get; set; } = "";
        public string Doctrine { get; set; } = "";

        /// <summary>Locale du projet (« fr » | « en » | « es ») ; vide si absente du sdd.toml.</summary>
        public string Lang { get; set; } = "";

        /// <summary>Mode du projet (« classic » | « agile ») ; vide si absent du sdd.toml.</summary>
        public string Mode { get; set; } = "";

        public List<Waiver> Waivers { get; } = new();
        public bool Found { get; set; }

        // --- Quality Gates (P1) ---
        public List<GateConfig> OnTaskDone { get; } = new();
        public List<GateConfig> OnSprintClose { get; } = new();
        public bool RequireCleanGitOnSprintClose { get; set; } = false;
        public List<ImpactRuleConfig> ImpactRules { get; } = new();

        // --- Lint Rules (P4) ---
        public LintRulesConfig? LintRules { get; set; }

        // --- QA Phase (P5) ---
        public QaConfig? Qa { get; set; }

        /// <summary>Locale effective : déclarée si valide, sinon défaut (en).</summary>
        public string EffectiveLang => Locale.Normalize(Lang);

        /// <summary>Mode effectif : déclaré si valide, sinon défaut (classic).</summary>
        public string EffectiveMode => ProjectMode.Normalize(Mode);

        public bool IsAgile => ProjectMode.IsAgile(Mode);
    }

    public static ProjectMeta Load(string root)
    {
        var meta = new ProjectMeta();
        string path = Path.Combine(root, "sdd.toml");
        if (!File.Exists(path))
        {
            return meta;
        }

        meta.Found = true;
        string section = "";
        string? subSection = null; // pour distinguer onTaskDone, onSprintClose, impactRules dans [gates]
        Waiver? currentWaiver = null;
        GateConfig? currentGate = null;
        ImpactRuleConfig? currentImpact = null;
        LintRulesConfig? currentLintRules = null;
        QaConfig? currentQa = null;

        var kv = new Regex(@"^\s*([A-Za-z_][A-Za-z0-9_]*)\s*=\s*""([^""]*)""\s*(?:#.*)?$");
        var kvBool = new Regex(@"^\s*([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(true|false)\s*(?:#.*)?$", RegexOptions.IgnoreCase);
        var kvArray = new Regex(@"^\s*([A-Za-z_][A-Za-z0-9_]*)\s*=\s*\[(.*)\]\s*(?:#.*)?$");
        var mlOpener = new Regex("^([A-Za-z_][A-Za-z0-9_]*)\\s*=\\s*(\"{3}|'{3})(.*)$");
        string? mlKey = null, mlDelim = null;
        var mlBuf = new StringBuilder();

        void ApplyPair(string key, string value)
        {
            switch (section)
            {
                case "projet":
                    if (key == "nom") meta.Nom = value;
                    if (key == "lang") meta.Lang = value.Trim();
                    if (key == "mode") meta.Mode = value.Trim();
                    break;
                case "doctrine":
                    if (key == "version") meta.Doctrine = value;
                    break;
                case "waiver" when currentWaiver is not null:
                    meta.Waivers[^1] = meta.Waivers[^1] with
                    {
                        Regle = key == "regle" ? value : meta.Waivers[^1].Regle,
                        Portee = key == "portee" ? value : meta.Waivers[^1].Portee,
                        Justification = key == "justification" ? value : meta.Waivers[^1].Justification,
                    };
                    break;
                case "gates" when subSection == "onTaskDone" && currentGate is not null:
                    ApplyGatePair(meta.OnTaskDone, key, value, ref currentGate);
                    break;
                case "gates" when subSection == "onSprintClose" && currentGate is not null:
                    ApplyGatePair(meta.OnSprintClose, key, value, ref currentGate);
                    break;
                case "gates" when subSection == "impactRules" && currentImpact is not null:
                    ApplyImpactPair(key, value, ref currentImpact);
                    break;
                case "lintRules":
                    ApplyLintRulesPair(key, value, ref currentLintRules);
                    break;
                case "qa":
                    ApplyQaPair(key, value, ref currentQa);
                    break;
            }
        }

        void ApplyBoolPair(string key, bool value)
        {
            switch (section)
            {
                case "gates" when subSection == null:
                    if (key.Equals("requirecleangitonsprintclose", StringComparison.OrdinalIgnoreCase)) meta.RequireCleanGitOnSprintClose = value;
                    break;
                case "gates" when subSection == "impactRules" && currentImpact is not null:
                    if (key.Equals("only", StringComparison.OrdinalIgnoreCase)) currentImpact = currentImpact with { Only = value };
                    else if (key.Equals("skipdefaultontaskdone", StringComparison.OrdinalIgnoreCase)) currentImpact = currentImpact with { SkipDefaultOnTaskDone = value };
                    break;
            }
        }

        void ApplyArrayPair(string key, string arrayContent)
        {
            var items = ParseArray(arrayContent);
            switch (section)
            {
                case "gates" when subSection == "impactRules" && currentImpact is not null:
                    if (key == "match") currentImpact = currentImpact with { Match = items };
                    else if (key == "run") currentImpact = currentImpact with { Run = items };
                    break;
                case "qa" when currentQa is not null:
                    if (key == "blockingseverities") currentQa = currentQa with { BlockingSeverities = items };
                    break;
            }
        }

                // Track array context for gates.onTaskDone, gates.onSprintClose, gates.impactRules
        string arrayContext = null; // "onTaskDone", "onSprintClose", "impactRules", or null
        int arrayBraceDepth = 0;

        int lineNo = 0;
        foreach (string raw in File.ReadAllLines(path))
        {
            lineNo++;
            string line = raw.Trim();

            // suite d'une chaine multiligne (""" ...""" ou '\' ... '\'')
            if (mlKey is not null)
            {
                if (line.EndsWith(mlDelim!, StringComparison.Ordinal))
                {
                    string endToken = line[..Math.Max(0, line.Length - mlDelim!.Length)];
                    if (mlBuf.Length > 0)
                    {
                        mlBuf.Append('\n');
                    }

                    mlBuf.Append(endToken.Trim());
                    ApplyPair(mlKey, mlBuf.ToString().Trim());
                    mlKey = mlDelim = null;
                    mlBuf.Clear();
                }
                else
                {
                    if (mlBuf.Length > 0)
                    {
                        mlBuf.Append('\n');
                    }

                    mlBuf.Append(line);
                }

                continue;
            }

            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (line == "[projet]") { section = "projet"; subSection = null; arrayContext = null; continue; }
            if (line == "[doctrine]") { section = "doctrine"; subSection = null; arrayContext = null; continue; }
            if (line == "[[waiver]]")
            {
                section = "waiver"; subSection = null; arrayContext = null;
                currentWaiver = new Waiver("", "", "", lineNo);
                meta.Waivers.Add(currentWaiver);
                continue;
            }
            if (line == "[gates]") { section = "gates"; subSection = null; arrayContext = null; continue; }
            if (line == "[lintRules]") { section = "lintRules"; subSection = null; arrayContext = null; currentLintRules = new LintRulesConfig(); continue; }
            if (line == "[qa]") { section = "qa"; subSection = null; arrayContext = null; currentQa = new QaConfig(); continue; }
            if (line.StartsWith('[') && line.EndsWith(']')) { section = ""; subSection = null; arrayContext = null; continue; }

            // ouverture d'une chaine multiligne ? key = """ / key = '\'
            Match mo = mlOpener.Match(line);
            if (mo.Success)
            {
                string key = mo.Groups[1].Value;
                string delim = mo.Groups[2].Value;
                string inline = mo.Groups[3].Value;
                int close = inline.LastIndexOf(delim, StringComparison.Ordinal);
                if (close >= 0)
                {
                    // """value""" sur une seule ligne physique
                    ApplyPair(key, inline[..close].Trim());
                    continue;
                }

                mlKey = key;
                mlDelim = delim;
                mlBuf.Clear();
                if (inline.Length > 0)
                {
                    mlBuf.Append(inline);
                }

                continue;
            }

            // Boolean key = true/false
            Match mb = kvBool.Match(line);
            if (mb.Success)
            {
                bool val = mb.Groups[2].Value.Equals("true", StringComparison.OrdinalIgnoreCase);
                ApplyBoolPair(mb.Groups[1].Value, val);
                continue;
            }

                        // Array key = [ ... ] - check for gates array properties
            Match ma = kvArray.Match(line);
            if (ma.Success)
            {
                string key = ma.Groups[1].Value;
                string arrayContent = ma.Groups[2].Value;
                ApplyArrayPair(key, arrayContent);
                // Check if this starts a multi-line array for gates
                if (section == "gates" && (key == "onTaskDone" || key == "onSprintClose" || key == "impactRules"))
                {
                    // Count braces to see if array continues on next lines
                    int openBraces = arrayContent.Count(c => c == '{');
                    int closeBraces = arrayContent.Count(c => c == '}');
                    if (openBraces > closeBraces)
                    {
                        arrayContext = key;
                        arrayBraceDepth = openBraces - closeBraces;
                    }
                }
                continue;
            }

            // Detect start of multi-line array: key = [ (without closing ] on same line)
            var multiLineArrayStart = new Regex(@"^\s*([A-Za-z_][A-Za-z0-9_]*)\s*=\s*\[\s*$");
            Match mla = multiLineArrayStart.Match(line);
            if (mla.Success)
            {
                string key = mla.Groups[1].Value;
                if (section == "gates" && (key == "onTaskDone" || key == "onSprintClose" || key == "impactRules"))
                {
                    arrayContext = key;
                    arrayBraceDepth = 0;
                }
                continue;
            }

            // If we're inside a gates array context, track braces
            if (arrayContext is not null && section == "gates")
            {
                // Check for closing bracket of the array
                if (line.Trim() == "]")
                {
                    arrayContext = null;
                    arrayBraceDepth = 0;
                    continue;
                }

                int openBraces = line.Count(c => c == '{');
                int closeBraces = line.Count(c => c == '}');
                arrayBraceDepth += openBraces - closeBraces;

                // Inline table within array
                if (line.Contains('{') && line.Contains('}'))
                {
                    ParseInlineTable(line, section, arrayContext, meta, ref currentGate, ref currentImpact);
                }

                if (arrayBraceDepth <= 0 && line.Contains('}'))
                {
                    // Array might be closing, but we wait for the ] line
                }
                continue;
            }

            // Inline table start { ... } { ... } - simplified: we treat as new object in current array
            if (line.StartsWith('{') && line.EndsWith('}'))
            {
                // Inline table like { name = "x", command = "y", required = true }
                ParseInlineTable(line, section, subSection, meta, ref currentGate, ref currentImpact);
                continue;
            }

            Match m = kv.Match(line);
            if (!m.Success)
            {
                continue;
            }

            ApplyPair(m.Groups[1].Value, m.Groups[2].Value);
        }
        if (currentLintRules is not null)
        {
            meta.LintRules = currentLintRules;
        }
        if (currentQa is not null)
        {
            meta.Qa = currentQa;
        }

        return meta;
    }

    private static void ApplyGatePair(List<GateConfig> list, string key, string value, ref GateConfig? current)
    {
        if (current is null)
        {
            current = new GateConfig("", "", true);
            list.Add(current);
        }

        current = key switch
        {
            "name" => current with { Name = value },
            "command" => current with { Command = value },
            "required" => current with { Required = value.Equals("true", StringComparison.OrdinalIgnoreCase) },
            _ => current
        };
    }

    private static void ApplyImpactPair(string key, string value, ref ImpactRuleConfig? current)
    {
        if (current is null)
        {
            current = new ImpactRuleConfig("", new(), new());
            // Note: we need access to meta.ImpactRules to add, but we can't from here easily
            // Instead, we'll handle creation in ParseInlineTable
        }

        if (key == "name")
        {
            current = current with { Name = value };
        }
        // match and run are handled via ApplyArrayPair
    }

    private static void ApplyLintRulesPair(string key, string value, ref LintRulesConfig? current)
    {
        if (current is null) return;

        if (key.StartsWith("uctesttraceability.", StringComparison.OrdinalIgnoreCase))
        {
            var subKey = key.Substring("uctesttraceability.".Length);
            var traceability = current.UcTestTraceability ?? new UcTraceabilityConfig();
            traceability = subKey.ToLowerInvariant() switch
            {
                "level" => traceability with { Level = value.ToLowerInvariant() },
                "testspath" => traceability with { TestsPath = value },
                _ => traceability
            };
            current = current with { UcTestTraceability = traceability };
            return;
        }

        current = key.ToLowerInvariant() switch
        {
            "noexistenceonlyverify" => current with { NoExistenceOnlyVerify = value.ToLowerInvariant() },
            _ => current
        };
    }

    private static void ApplyQaPair(string key, string value, ref QaConfig? current)
    {
        if (current is null) return;

        if (key == "findingsfile")
        {
            current = current with { FindingsFile = value };
        }
        // blockingSeverities handled via ApplyArrayPair
    }

    private static List<string> ParseArray(string content)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;
        char quoteChar = '"';

        for (int i = 0; i < content.Length; i++)
        {
            char c = content[i];
            if ((c == '"' || c == '\'') && (i == 0 || content[i - 1] != '\\'))
            {
                if (!inQuotes)
                {
                    inQuotes = true;
                    quoteChar = c;
                }
                else if (c == quoteChar)
                {
                    inQuotes = false;
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == ',' && !inQuotes)
            {
                string item = current.ToString().Trim();
                if (item.Length > 0)
                {
                    result.Add(item.Trim('"', '\'', ' '));
                }
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        string last = current.ToString().Trim();
        if (last.Length > 0)
        {
            result.Add(last.Trim('"', '\'', ' '));
        }

        return result;
    }

    private static void ParseInlineTable(string line, string section, string? subSection, ProjectMeta meta, ref GateConfig? currentGate, ref ImpactRuleConfig? currentImpact)
    {
        // Remove { } - handle lines like: { name = "x", command = "y" } or { name = "x", command = "y" },
        string trimmed = line.Trim();
        if (!trimmed.StartsWith('{') || (!trimmed.EndsWith('}') && !trimmed.EndsWith("},")))
        {
            return;
        }
        // Remove outer braces: first char is '{', last char is either '}' or '}'
        // If it ends with '},', remove the last 2 chars; otherwise remove last 1 char
        string content;
        if (trimmed.EndsWith("},"))
        {
            content = trimmed[1..^2].Trim(); // Remove '{' and '},'
        }
        else
        {
            content = trimmed[1..^1].Trim(); // Remove '{' and '}'
        }
        var (pairs, arrays) = ParseInlineTableWithArrays(content);

        if (section == "gates" && subSection == "onTaskDone")
        {
            string name = pairs.GetValueOrDefault("name", "");
            string command = pairs.GetValueOrDefault("command", "");
            bool required = pairs.GetValueOrDefault("required", "true").Equals("true", StringComparison.OrdinalIgnoreCase);
            if (name.Length > 0 && command.Length > 0)
            {
                meta.OnTaskDone.Add(new GateConfig(name, command, required));
            }
        }
        else if (section == "gates" && subSection == "onSprintClose")
        {
            string name = pairs.GetValueOrDefault("name", "");
            string command = pairs.GetValueOrDefault("command", "");
            bool required = pairs.GetValueOrDefault("required", "true").Equals("true", StringComparison.OrdinalIgnoreCase);
            if (name.Length > 0 && command.Length > 0)
            {
                meta.OnSprintClose.Add(new GateConfig(name, command, required));
            }
        }
        else if (section == "gates" && subSection == "impactRules")
        {
            string name = pairs.GetValueOrDefault("name", "");
            bool only = pairs.GetValueOrDefault("only", "false").Equals("true", StringComparison.OrdinalIgnoreCase);
            bool skipDefault = pairs.GetValueOrDefault("skipdefaultontaskdone", "false").Equals("true", StringComparison.OrdinalIgnoreCase);
            var match = arrays.GetValueOrDefault("match", new List<string>());
            var run = arrays.GetValueOrDefault("run", new List<string>());
            if (name.Length > 0)
            {
                meta.ImpactRules.Add(new ImpactRuleConfig(name, match, run, only, skipDefault));
                currentImpact = meta.ImpactRules[^1];
            }
        }
        else if (section == "lintRules")
        {
            if (pairs.ContainsKey("uctesttraceability"))
            {
                // This is a nested inline table, we'd need more complex parsing
                // For now, handle simple case where it's on same line
                // { uctesttraceability = { level = "warn", testspath = "tests/" } }
            }
            else if (pairs.ContainsKey("level") || pairs.ContainsKey("testspath"))
            {
                // uctesttraceability inline table content
                string level = pairs.GetValueOrDefault("level", "off");
                string testsPath = pairs.GetValueOrDefault("testspath", "tests/");
                if (meta.LintRules is not null)
                {
                    meta.LintRules = meta.LintRules with { UcTestTraceability = new UcTraceabilityConfig(level, testsPath) };
                }
            }
        }
        else if (section == "qa")
        {
            // blockingSeverities handled as array, findingsFile as string
        }
    }

    
    /// <summary>
    /// Parse un tableau inline comme [ "a", "b" ] et retourne la liste des éléments.
    /// </summary>
    private static List<string> ParseInlineArray(string content)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;
        char quoteChar = '"';

        for (int i = 0; i < content.Length; i++)
        {
            char c = content[i];
            if ((c == '"' || c == '\'') && (i == 0 || content[i - 1] != '\''))
            {
                if (!inQuotes)
                {
                    inQuotes = true;
                    quoteChar = c;
                }
                else if (c == quoteChar)
                {
                    inQuotes = false;
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == ',' && !inQuotes)
            {
                string item = current.ToString().Trim();
                if (item.Length > 0)
                {
                    result.Add(item.Trim('"', '\'', ' '));
                }
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        string last = current.ToString().Trim();
        if (last.Length > 0)
        {
            result.Add(last.Trim('"', '\'', ' '));
        }

        return result;
    }

    /// <summary>
    /// Parse une table inline qui peut contenir des tableaux, ex: { name = "x", match = ["a", "b"], run = ["c"] }
    /// Retourne (pairs, arrays) où arrays contient les clés qui sont des tableaux.
    /// </summary>
    private static (Dictionary<string, string> Pairs, Dictionary<string, List<string>> Arrays) ParseInlineTableWithArrays(string content)
    {
        var pairs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var arrays = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        var current = new StringBuilder();
        string? key = null;
        bool inValue = false;
        bool inQuotes = false;
        char quoteChar = '"';
        bool inArray = false;
        var arrayContent = new StringBuilder();

        for (int i = 0; i < content.Length; i++)
        {
            char c = content[i];
            if ((c == '"' || c == '\'') && (i == 0 || content[i - 1] != '\''))
            {
                if (!inQuotes)
                {
                    inQuotes = true;
                    quoteChar = c;
                    inValue = true;
                }
                else if (c == quoteChar)
                {
                    inQuotes = false;
                }
                else
                {
                    current.Append(c);
                    if (inArray) arrayContent.Append(c);
                }
            }
            else if (c == '=' && !inQuotes && !inValue && !inArray)
            {
                key = current.ToString().Trim();
                current.Clear();
                inValue = true;
            }
            else if (c == '[' && !inQuotes && inValue && !inArray)
            {
                // Start of array
                inArray = true;
                arrayContent.Clear();
            }
            else if (c == ']' && !inQuotes && inArray)
            {
                // End of array
                inArray = false;
                if (key is not null)
                {
                    arrays[key] = ParseInlineArray(arrayContent.ToString());
                }
                key = null;
                inValue = false;
            }
            else if (c == ',' && !inQuotes && !inArray)
            {
                if (key is not null && !inArray)
                {
                    pairs[key] = current.ToString().Trim().Trim('"', '\'', ' ');
                }
                key = null;
                inValue = false;
                current.Clear();
            }
            else
            {
                current.Append(c);
                if (inArray) arrayContent.Append(c);
            }
        }

        // Handle last item
        if (key is not null && !inArray)
        {
            pairs[key] = current.ToString().Trim().Trim('"', '\'', ' ');
        }

        return (pairs, arrays);
    }

private static Dictionary<string, string> ParseInlinePairs(string content)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var current = new StringBuilder();
        string? key = null;
        bool inValue = false;
        bool inQuotes = false;
        char quoteChar = '"';

        for (int i = 0; i < content.Length; i++)
        {
            char c = content[i];
            if ((c == '"' || c == '\'') && (i == 0 || content[i - 1] != '\\'))
            {
                if (!inQuotes)
                {
                    inQuotes = true;
                    quoteChar = c;
                    inValue = true;
                }
                else if (c == quoteChar)
                {
                    inQuotes = false;
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '=' && !inQuotes && !inValue)
            {
                key = current.ToString().Trim();
                current.Clear();
                inValue = true;
            }
            else if (c == ',' && !inQuotes)
            {
                if (key is not null)
                {
                    result[key] = current.ToString().Trim().Trim('"', '\'', ' ');
                }
                key = null;
                inValue = false;
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        if (key is not null)
        {
            result[key] = current.ToString().Trim().Trim('"', '\'', ' ');
        }

        return result;
    }
}
