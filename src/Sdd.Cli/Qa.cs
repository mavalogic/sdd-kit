using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Sdd;

public static class Qa
{
    // ---------- Modèle de données ----------

    public sealed record Finding(
        string Id,           // DISC-NNN
        string Severity,     // P0 | P1 | P2
        string Title,
        string Status,       // open | resolved
        string? EpicId,      // EPIC-XXX o null
        string? Ref,         // UC-XXX o null
        string? Commit,      // hash de resolución
        string? Note,        // nota de resolución
        int Iteration,       // número de iteración QA
        DateTime CreatedAt,
        DateTime? ResolvedAt
    );

    public sealed record QaFile(
        int CurrentIteration,
        List<Finding> Findings
    );

    // ---------- Utilidades ----------

    private static string QaFindingsPath(string root, string? configuredPath = null)
    {
        string file = configuredPath ?? "docs/QA_FINDINGS.md";
        if (!Path.IsPathRooted(file))
        {
            file = Path.Combine(root, file);
        }
        return file;
    }

    private static QaFile LoadQaFile(string path)
    {
        if (!File.Exists(path))
        {
            return new QaFile(0, new List<Finding>());
        }

        string content = File.ReadAllText(path);
        var findings = new List<Finding>();
        int currentIteration = 0;

        // Parse: # QA Findings — Iteración N
        var iterMatch = Regex.Match(content, @"# QA Findings\s*[—-]\s*Iteraci[oó]n\s+(\d+)", RegexOptions.IgnoreCase);
        if (iterMatch.Success)
        {
            currentIteration = int.Parse(iterMatch.Groups[1].Value);
        }

        // Parse each DISC-NNN entry
        // Format: ## DISC-001 [P0] Título — EPIC-XXX UC-XXX — open/resolved
        var findingPattern = new Regex(
            @"^##\s+(DISC-\d+)\s+\[(P[0-2])\]\s+(.+?)\s*[—-]\s*(?:EPIC-([A-Z0-9-]+)\s+)?(?:UC-([A-Z0-9-]+)\s+)?(open|resolved)",
            RegexOptions.Multiline | RegexOptions.IgnoreCase);

        foreach (Match m in findingPattern.Matches(content))
        {
            string id = m.Groups[1].Value.ToUpperInvariant();
            string severity = m.Groups[2].Value.ToUpperInvariant();
            string title = m.Groups[3].Value.Trim();
            string? epic = m.Groups[4].Success ? "EPIC-" + m.Groups[4].Value.ToUpperInvariant() : null;
            string? uc = m.Groups[5].Success ? "UC-" + m.Groups[5].Value.ToUpperInvariant() : null;
            string status = m.Groups[6].Value.ToLowerInvariant();

            // Extract commit and note from resolved entries
            string? commit = null;
            string? note = null;
            DateTime? resolvedAt = null;
            if (status == "resolved")
            {
                // Look for commit and note in the detail lines
                int startIdx = m.Index + m.Length;
                int endIdx = content.IndexOf("\n## ", startIdx);
                if (endIdx < 0) endIdx = content.Length;
                string detail = content.Substring(startIdx, endIdx - startIdx);

                var commitMatch = Regex.Match(detail, @"commit:\s*([a-f0-9]{7,40})", RegexOptions.IgnoreCase);
                if (commitMatch.Success) commit = commitMatch.Groups[1].Value;

                var noteMatch = Regex.Match(detail, @"note:\s*(.+)", RegexOptions.IgnoreCase);
                if (noteMatch.Success) note = noteMatch.Groups[1].Value.Trim();

                // Try to parse date from "resolved at:"
                var dateMatch = Regex.Match(detail, @"resolved at:\s*(.+)", RegexOptions.IgnoreCase);
                if (dateMatch.Success && DateTime.TryParse(dateMatch.Groups[1].Value.Trim(), out var dt))
                {
                    resolvedAt = dt;
                }
            }

            findings.Add(new Finding(id, severity, title, status, epic, uc, commit, note, currentIteration, DateTime.UtcNow, resolvedAt));
        }

        return new QaFile(currentIteration, findings);
    }

    private static void SaveQaFile(string path, QaFile qaFile)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# QA Findings — Iteración {qaFile.CurrentIteration}");
        sb.AppendLine();

        if (qaFile.Findings.Count == 0)
        {
            sb.AppendLine("_Sin constataciones registradas._");
        }
        else
        {
            foreach (var f in qaFile.Findings)
            {
                sb.AppendLine($"## {f.Id} [{f.Severity}] {f.Title} — {BuildRefs(f)} {f.Status}");
                if (f.Status == "resolved")
                {
                    if (f.Commit is not null)
                        sb.AppendLine($"commit: {f.Commit}");
                    if (f.Note is not null)
                        sb.AppendLine($"note: {f.Note}");
                    if (f.ResolvedAt.HasValue)
                        sb.AppendLine($"resolved at: {f.ResolvedAt:u}");
                }
                sb.AppendLine();
            }
        }

        string dir = Path.GetDirectoryName(path)!;
        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
        File.WriteAllText(path, sb.ToString());
    }

    private static string BuildRefs(Finding f)
    {
        var parts = new List<string>();
        if (f.EpicId is not null) parts.Add(f.EpicId);
        if (f.Ref is not null) parts.Add(f.Ref);
        return parts.Count > 0 ? string.Join(" ", parts) : "";
    }

    private static int NextDiscNumber(List<Finding> findings, int iteration)
    {
        int max = 0;
        foreach (var f in findings)
        {
            if (f.Iteration == iteration)
            {
                var m = Regex.Match(f.Id, @"DISC-(\d+)");
                if (m.Success && int.TryParse(m.Groups[1].Value, out int n))
                {
                    max = Math.Max(max, n);
                }
            }
        }
        return max + 1;
    }

    // ---------- Comandos CLI ----------

    public static int QaRun(string root, TomlLite.ProjectMeta meta, string[] args, TextWriter? writer = null)
    {
        writer ??= Console.Out;
        if (args.Length == 0)
        {
            return UsageErr("usage: sdd qa start|add|resolve|status|close", writer);
        }

        string qaPath = QaFindingsPath(root, meta.Qa?.FindingsFile);
        var qaFile = LoadQaFile(qaPath);
        var blockingSeverities = meta.Qa?.BlockingSeverities ?? new List<string> { "P0", "P1" };

        return args[0].ToLowerInvariant() switch
        {
            "start" => QaStart(root, args[1..], qaPath, qaFile, writer),
            "add" => QaAdd(root, args[1..], qaPath, qaFile, writer),
            "resolve" => QaResolve(root, args[1..], qaPath, qaFile, writer),
            "status" => QaStatus(root, args[1..], qaPath, qaFile, blockingSeverities, writer),
            "close" => QaClose(root, args[1..], qaPath, qaFile, blockingSeverities, writer),
            _ => UsageErr($"subcomando qa desconocido: {args[0]} — esperado: start|add|resolve|status|close", writer)
        };
    }

    private static int QaStart(string root, string[] args, string qaPath, QaFile qaFile, TextWriter writer)
    {
        int nextIteration = qaFile.CurrentIteration + 1;
        var newQaFile = new QaFile(nextIteration, qaFile.Findings);
        SaveQaFile(qaPath, newQaFile);
        writer.WriteLine($"  ✔ Iteración QA {nextIteration} iniciada — {qaPath}");
        return 0;
    }

    private static int QaAdd(string root, string[] args, string qaPath, QaFile qaFile, TextWriter writer)
    {
        if (qaFile.CurrentIteration == 0)
        {
            return UsageErr("no hay iteración QA activa — ejecute `sdd qa start` primero", writer);
        }

        string? severity = null;
        string? title = null;
        string? epic = null;
        string? uc = null;

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--severity" && i + 1 < args.Length)
            {
                severity = args[++i].ToUpperInvariant();
            }
            else if (args[i] == "--title" && i + 1 < args.Length)
            {
                title = args[++i];
            }
            else if (args[i] == "--epic" && i + 1 < args.Length)
            {
                epic = args[++i].ToUpperInvariant();
            }
            else if (args[i] == "--ref" && i + 1 < args.Length)
            {
                uc = args[++i].ToUpperInvariant();
            }
            else
            {
                return UsageErr($"argumento desconocido: {args[i]}", writer);
            }
        }

        if (string.IsNullOrWhiteSpace(severity) || string.IsNullOrWhiteSpace(title))
        {
            return UsageErr("usage: sdd qa add --severity <P0|P1|P2> --title \"<título>\" [--epic <EPIC-ID>] [--ref <UC-ID>]", writer);
        }

        if (severity != "P0" && severity != "P1" && severity != "P2")
        {
            return UsageErr("severity debe ser P0, P1 o P2", writer);
        }

        int discNum = NextDiscNumber(qaFile.Findings, qaFile.CurrentIteration);
        string discId = $"DISC-{discNum:D3}";

        var finding = new Finding(
            Id: discId,
            Severity: severity,
            Title: title,
            Status: "open",
            EpicId: epic,
            Ref: uc,
            Commit: null,
            Note: null,
            Iteration: qaFile.CurrentIteration,
            CreatedAt: DateTime.UtcNow,
            ResolvedAt: null
        );

        var updatedFindings = new List<Finding>(qaFile.Findings) { finding };
        var updatedQaFile = new QaFile(qaFile.CurrentIteration, updatedFindings);
        SaveQaFile(qaPath, updatedQaFile);

        writer.WriteLine($"  ✔ {discId} [{severity}] {title} añadida (iteración {qaFile.CurrentIteration})");
        return 0;
    }

    private static int QaResolve(string root, string[] args, string qaPath, QaFile qaFile, TextWriter writer)
    {
        if (args.Length < 1)
        {
            return UsageErr("usage: sdd qa resolve <DISC-ID> --commit <hash> [--note \"<nota>\"]", writer);
        }

        string discId = args[0].ToUpperInvariant();
        string? commit = null;
        string? note = null;

        for (int i = 1; i < args.Length; i++)
        {
            if (args[i] == "--commit" && i + 1 < args.Length)
            {
                commit = args[++i];
            }
            else if (args[i] == "--note" && i + 1 < args.Length)
            {
                note = args[++i];
            }
            else
            {
                return UsageErr($"argumento desconocido: {args[i]}", writer);
            }
        }

        if (string.IsNullOrWhiteSpace(commit))
        {
            return UsageErr("--commit <hash> es obligatorio", writer);
        }

        var findingIdx = qaFile.Findings.FindIndex(f => f.Id.Equals(discId, StringComparison.OrdinalIgnoreCase));
        if (findingIdx < 0)
        {
            return UsageErr($"constatación no encontrada: {discId}", writer);
        }

        var f = qaFile.Findings[findingIdx];
        if (f.Status == "resolved")
        {
            return UsageErr($"constatación {discId} ya está resuelta", writer);
        }

        var updated = f with
        {
            Status = "resolved",
            Commit = commit,
            Note = note,
            ResolvedAt = DateTime.UtcNow
        };

        var updatedFindings = new List<Finding>(qaFile.Findings);
        updatedFindings[findingIdx] = updated;
        var updatedQaFile = new QaFile(qaFile.CurrentIteration, updatedFindings);
        SaveQaFile(qaPath, updatedQaFile);

        writer.WriteLine($"  ✔ {discId} resuelta (commit {commit.Substring(0, Math.Min(7, commit.Length))})");
        return 0;
    }

    private static int QaStatus(string root, string[] args, string qaPath, QaFile qaFile, List<string> blockingSeverities, TextWriter writer)
    {
        var openFindings = qaFile.Findings.Where(f => f.Status == "open").ToList();
        var resolvedFindings = qaFile.Findings.Where(f => f.Status == "resolved").ToList();

        int openP0 = openFindings.Count(f => f.Severity == "P0");
        int openP1 = openFindings.Count(f => f.Severity == "P1");
        int openP2 = openFindings.Count(f => f.Severity == "P2");

        writer.WriteLine($"QA Status — Iteración {qaFile.CurrentIteration} {(qaFile.CurrentIteration > 0 ? "activa" : "inactiva")}");
        writer.WriteLine($"  Abiertas: P0={openP0} P1={openP1} P2={openP2} | Resueltas: {resolvedFindings.Count}");

        if (openFindings.Count > 0)
        {
            writer.WriteLine();
            writer.WriteLine("Constataciones abiertas:");
            foreach (var f in openFindings.OrderBy(f => f.Severity).ThenBy(f => f.Id))
            {
                string refs = BuildRefs(f);
                writer.WriteLine($"  {f.Id} [{f.Severity}] {f.Title} {refs}".Trim());
            }
        }

        bool hasBlocking = openFindings.Any(f => blockingSeverities.Contains(f.Severity, StringComparer.OrdinalIgnoreCase));
        writer.WriteLine();
        writer.WriteLine($"  Bloqueo epic close: {(hasBlocking ? "SÍ (hay abiertas en " + string.Join(",", blockingSeverities) + ")" : "NO")}");

        return hasBlocking ? 1 : 0;
    }

    private static int QaClose(string root, string[] args, string qaPath, QaFile qaFile, List<string> blockingSeverities, TextWriter writer)
    {
        if (qaFile.CurrentIteration == 0)
        {
            return UsageErr("no hay iteración QA activa para cerrar", writer);
        }

        var openBlocking = qaFile.Findings
            .Where(f => f.Status == "open" && blockingSeverities.Contains(f.Severity, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (openBlocking.Count > 0)
        {
            writer.WriteLine($"  ✖ No se puede cerrar: {openBlocking.Count} constatación(es) abierta(s) en severidades bloqueantes ({string.Join(", ", blockingSeverities)})");
            foreach (var f in openBlocking)
            {
                writer.WriteLine($"    {f.Id} [{f.Severity}] {f.Title}");
            }
            return 1;
        }

        var closedQaFile = new QaFile(0, qaFile.Findings); // iteration 0 = cerrada
        SaveQaFile(qaPath, closedQaFile);
        writer.WriteLine($"  ✔ Iteración QA {qaFile.CurrentIteration} cerrada — {qaPath}");
        return 0;
    }

    // ---------- Utilidades para Epic Close ----------

    public static bool HasBlockingFindings(string root, TomlLite.ProjectMeta meta, string epicId)
    {
        string qaPath = QaFindingsPath(root, meta.Qa?.FindingsFile);
        var qaFile = LoadQaFile(qaPath);
        var blockingSeverities = meta.Qa?.BlockingSeverities ?? new List<string> { "P0", "P1" };

        return qaFile.Findings.Any(f =>
            f.Status == "open" &&
            blockingSeverities.Contains(f.Severity, StringComparer.OrdinalIgnoreCase) &&
            (f.EpicId?.Equals(epicId, StringComparison.OrdinalIgnoreCase) == true || f.EpicId is null)
        );
    }

    public static int QaSummaryForStatus(string root, TomlLite.ProjectMeta meta, TextWriter writer)
    {
        string qaPath = QaFindingsPath(root, meta.Qa?.FindingsFile);
        var qaFile = LoadQaFile(qaPath);
        var blockingSeverities = meta.Qa?.BlockingSeverities ?? new List<string> { "P0", "P1" };

        var openFindings = qaFile.Findings.Where(f => f.Status == "open").ToList();
        var resolvedFindings = qaFile.Findings.Where(f => f.Status == "resolved").ToList();

        int openP0 = openFindings.Count(f => f.Severity == "P0");
        int openP1 = openFindings.Count(f => f.Severity == "P1");
        int openP2 = openFindings.Count(f => f.Severity == "P2");

        writer.WriteLine($"  qa: active={(qaFile.CurrentIteration > 0).ToString().ToLower()} openP0={openP0} openP1={openP1} openP2={openP2} resolved={resolvedFindings.Count}");

        return 0;
    }

    private static int UsageErr(string msg, TextWriter writer)
    {
        writer.WriteLine($"  ✖ {msg}");
        return 1;
    }
}
