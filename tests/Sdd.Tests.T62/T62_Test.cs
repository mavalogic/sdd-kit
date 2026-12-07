using System;
using System.IO;
using System.Text;

namespace Sdd.Tests;

public static class T62_Test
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

        string sandbox = Path.Combine(Path.GetTempPath(), $"sdd-test-t62-{Guid.NewGuid():N}");
        Directory.CreateDirectory(sandbox);

        try
        {
            Console.WriteLine("T62 — epic close bloqueado por QA");

            string dir = Path.Combine(sandbox, "epic-block");
            Directory.CreateDirectory(dir);
            RunCli(dir, "init", "--name", "test", "--lang", "fr", "--mode", "agile");
            RunCli(dir, "new", "CORE");
            RunCli(dir, "new", "AUTH");
            RunCli(dir, "sprint", "start", "Test epic close");

            // qa start
            RunCli(dir, "qa", "start");

            // Test 1: epic close bloqueado por P0 en la misma épica
            RunCli(dir, "qa", "add", "--severity", "P0", "--title", "Bloquea EPIC-CORE", "--epic", "EPIC-CORE");
            var (exit1, out1) = RunCli(dir, "epic", "close", "EPIC-CORE");
            Check(exit1 != 0, "epic close EPIC-CORE bloqueado por P0");
            Check(out1.Contains("bloqueado", StringComparison.OrdinalIgnoreCase), "mensaje de bloqueo");

            // Resolve P0, try again
            RunCli(dir, "qa", "resolve", "DISC-001", "--commit", "abc1234");
            var (exit2, out2) = RunCli(dir, "epic", "close", "EPIC-CORE");
            Check(exit2 == 0, "epic close EPIC-CORE OK tras resolver P0");
            Check(out2.Contains("puede cerrarse", StringComparison.OrdinalIgnoreCase), "mensaje de éxito");

            // Test 2: epic close bloqueado por P0 global (sin epic)
            RunCli(dir, "qa", "add", "--severity", "P0", "--title", "Bloqueo global");
            var (exit3, out3) = RunCli(dir, "epic", "close", "EPIC-AUTH");
            Check(exit3 != 0, "epic close EPIC-AUTH bloqueado por P0 global");
            Check(out3.Contains("bloqueado", StringComparison.OrdinalIgnoreCase), "mensaje de bloqueo global");

            // Resolve global P0
            RunCli(dir, "qa", "resolve", "DISC-002", "--commit", "def5678");
            var (exit4, out4) = RunCli(dir, "epic", "close", "EPIC-AUTH");
            Check(exit4 == 0, "epic close EPIC-AUTH OK tras resolver P0 global");

            // Test 3: P2 no bloquea (fuera de blockingSeverities)
            RunCli(dir, "qa", "add", "--severity", "P2", "--title", "No bloquea", "--epic", "EPIC-CORE");
            var (exit5, out5) = RunCli(dir, "epic", "close", "EPIC-CORE");
            Check(exit5 == 0, "epic close EPIC-CORE OK con P2 abierto (no bloqueante)");

            // Test 4: epic close sin QA config (retrocompatibilidad)
            string dir2 = Path.Combine(sandbox, "epic-no-qa");
            Directory.CreateDirectory(dir2);
            RunCli(dir2, "init", "--name", "test", "--lang", "fr", "--mode", "agile");
            RunCli(dir2, "new", "CORE");
            RunCli(dir2, "sprint", "start", "Test");
            var (exit6, out6) = RunCli(dir2, "epic", "close", "EPIC-CORE");
            Check(exit6 == 0, "epic close OK sin config QA (retrocompatibilidad)");

            Console.WriteLine($"T62 — {checks - failures}/{checks} assertions OK, {failures} en échec");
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
