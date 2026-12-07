using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;

namespace Sdd.Tests;

public static class T59_Test
{
    public static int Run()
    {
        int checks = 0;
        int failures = 0;

        void Check(bool condition, string name)
        {
            checks++;
            if (condition)
            {
                Console.WriteLine($"  ✔ {name}");
            }
            else
            {
                failures++;
                Console.WriteLine($"  ✖ {name}");
            }
        }

        string sandbox = Path.Combine(Path.GetTempPath(), $"sdd-test-t59-{Guid.NewGuid():N}");
        Directory.CreateDirectory(sandbox);

        try
        {
            Console.WriteLine("T59 — sdd lint : règle no-existence-only-verify");

            // Test 1: verify d'existence seule détectée en error
            string dir1 = Path.Combine(sandbox, "lint-noexist-error");
            Directory.CreateDirectory(dir1);
            RunCli(dir1, "init", "--name", "test", "--lang", "fr", "--mode", "agile");
            RunCli(dir1, "new", "CORE");
            RunCli(dir1, "sprint", "start", "Test lint");

            string toml1 = File.ReadAllText(Path.Combine(dir1, "sdd.toml")) + "\n" +
                "[lintRules]\n" +
                "noExistenceOnlyVerify = \"error\"\n";
            File.WriteAllText(Path.Combine(dir1, "sdd.toml"), toml1);

            RunCli(dir1, "task", "add", "UC-CORE01", "Tâche existence", "--verify", "test -f fichier.txt");

            var (exit1, output1) = RunCli(dir1, "lint");
            System.Console.WriteLine(output1);
            System.Console.WriteLine(File.ReadAllText(Path.Combine(dir1, "sdd.toml")));
            System.Console.WriteLine(File.ReadAllText(Path.Combine(dir1, "docs", "SPRINT.md")));
            Check(exit1 != 0, "lint échoue en error");
            Check(output1.Contains("SDD-L009", StringComparison.Ordinal), "règle SDD-L009 détectée");
            Check(output1.Contains("vérification d'existence seule", StringComparison.Ordinal), "message correct");

            // Test 2: verify complet OK
            string dir2 = Path.Combine(sandbox, "lint-noexist-ok");
            Directory.CreateDirectory(dir2);
            RunCli(dir2, "init", "--name", "test", "--lang", "fr", "--mode", "agile");
            RunCli(dir2, "new", "CORE");
            RunCli(dir2, "sprint", "start", "Test lint");

            string toml2 = File.ReadAllText(Path.Combine(dir2, "sdd.toml")) + "\n" +
                "[lintRules]\n" +
                "noExistenceOnlyVerify = \"warn\"\n";
            File.WriteAllText(Path.Combine(dir2, "sdd.toml"), toml2);

            RunCli(dir2, "task", "add", "UC-CORE01", "Tâche complète", "--verify", "dotnet test");

            var (exit2, output2) = RunCli(dir2, "lint");
            Check(exit2 == 0, "lint OK pour verify complet");

            // Test 3: sans config (rétrocompatibilité)
            string dir3 = Path.Combine(sandbox, "lint-noexist-none");
            Directory.CreateDirectory(dir3);
            RunCli(dir3, "init", "--name", "test", "--lang", "fr", "--mode", "agile");
            RunCli(dir3, "new", "CORE");
            RunCli(dir3, "sprint", "start", "Test lint");

            RunCli(dir3, "task", "add", "UC-CORE01", "Tâche complète", "--verify", "dotnet test");

            var (exit3, _) = RunCli(dir3, "lint");
            Check(exit3 == 0, "sans config: comportement inchangé (rétrocompatibilité)");

            Console.WriteLine($"T59 — {checks - failures}/{checks} assertions OK, {failures} en échec");
        }
        finally
        {
            try { Directory.Delete(sandbox, true); } catch { }
        }

        return failures == 0 ? 0 : 1;
    }

    private static (int exit, string stdout) RunCli(string workDir, params string[] args)
    {
        string previous = Directory.GetCurrentDirectory();
        TextWriter originalOut = Console.Out;
        TextWriter originalErr = Console.Error;
        var outBuf = new StringWriter();
        Console.SetOut(outBuf);
        Console.SetError(outBuf);
        try
        {
            Directory.SetCurrentDirectory(workDir);
            int code = Sdd.Program.Main(args);
            return (code, outBuf.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalErr);
            Directory.SetCurrentDirectory(previous);
        }
    }

    public static int Main()
    {
        return Run();
    }
}
