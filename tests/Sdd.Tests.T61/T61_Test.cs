using System;
using System.IO;
using System.Text;

namespace Sdd.Tests;

public static class T61_Test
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

        string sandbox = Path.Combine(Path.GetTempPath(), $"sdd-test-t61-{Guid.NewGuid():N}");
        Directory.CreateDirectory(sandbox);

        try
        {
            Console.WriteLine("T61 — ciclo QA completo: start → add → resolve → status → close");

            string dir = Path.Combine(sandbox, "qa-cycle");
            Directory.CreateDirectory(dir);
            RunCli(dir, "init", "--name", "test", "--lang", "fr", "--mode", "agile");
            RunCli(dir, "new", "CORE");
            RunCli(dir, "sprint", "start", "Test QA");

            // qa start
            var (exitStart, _) = RunCli(dir, "qa", "start");
            Check(exitStart == 0, "qa start exit 0");

            // qa add P0
            var (exitAdd1, _) = RunCli(dir, "qa", "add", "--severity", "P0", "--title", "Critical issue", "--epic", "EPIC-CORE", "--ref", "UC-CORE01");
            Check(exitAdd1 == 0, "qa add P0 exit 0");

            // qa add P1
            var (exitAdd2, _) = RunCli(dir, "qa", "add", "--severity", "P1", "--title", "Minor issue");
            Check(exitAdd2 == 0, "qa add P1 exit 0");

            // qa add P2
            var (exitAdd3, _) = RunCli(dir, "qa", "add", "--severity", "P2", "--title", "Cosmetic issue");
            Check(exitAdd3 == 0, "qa add P2 exit 0");

            // qa status - check counts
            var (exitStatus1, outStatus1) = RunCli(dir, "qa", "status");
            Check(exitStatus1 == 1, "qa status exit 1 (bloqueantes abiertas)");
            Check(outStatus1.Contains("P0=1", StringComparison.Ordinal), "status muestra P0=1");
            Check(outStatus1.Contains("P1=1", StringComparison.Ordinal), "status muestra P1=1");
            Check(outStatus1.Contains("P2=1", StringComparison.Ordinal), "status muestra P2=1");
            Check(outStatus1.Contains("Resueltas: 0", StringComparison.Ordinal), "status muestra Resueltas=0");

            // qa resolve P0
            var (exitResolve1, _) = RunCli(dir, "qa", "resolve", "DISC-001", "--commit", "abc1234", "--note", "Fixed critical");
            Check(exitResolve1 == 0, "qa resolve P0 exit 0");

            // qa status after resolve
            var (exitStatus2, outStatus2) = RunCli(dir, "qa", "status");
            Check(exitStatus2 == 1, "qa status exit 1 (P1 aún abierta)");
            Check(outStatus2.Contains("Resueltas: 1", StringComparison.Ordinal), "status muestra Resueltas=1");

            // qa resolve P1
            var (exitResolve2, _) = RunCli(dir, "qa", "resolve", "DISC-002", "--commit", "def5678");
            Check(exitResolve2 == 0, "qa resolve P1 exit 0");

            // qa status after resolve P1 (P2 aún abierta, no bloqueante → exit 0)
            var (exitStatus3, outStatus3) = RunCli(dir, "qa", "status");
            Check(exitStatus3 == 0, "qa status exit 0 (P2 no bloqueante)");
            Check(outStatus3.Contains("Resueltas: 2", StringComparison.Ordinal), "status muestra Resueltas=2");

            // qa resolve P2
            var (exitResolve3, _) = RunCli(dir, "qa", "resolve", "DISC-003", "--commit", "ghi9012");
            Check(exitResolve3 == 0, "qa resolve P2 exit 0");

            // qa status - all resolved
            var (exitStatus4, outStatus4) = RunCli(dir, "qa", "status");
            Check(exitStatus4 == 0, "qa status exit 0 (sin bloqueantes)");
            Check(outStatus4.Contains("Resueltas: 3", StringComparison.Ordinal), "status muestra Resueltas=3");
            Check(outStatus4.Contains("Bloqueo epic close: NO", StringComparison.Ordinal), "status muestra bloqueo NO");

            // qa close
            var (exitClose, _) = RunCli(dir, "qa", "close");
            Check(exitClose == 0, "qa close exit 0");

            // qa status after close
            var (exitStatus5, outStatus5) = RunCli(dir, "qa", "status");
            Check(exitStatus5 == 0, "qa status exit 0 (iteración cerrada)");
            Check(outStatus5.Contains("inactiva", StringComparison.Ordinal), "status muestra iteración inactiva");

            // Verify QA_FINDINGS.md content
            string findingsContent = File.ReadAllText(Path.Combine(dir, "docs", "QA_FINDINGS.md"));
            Check(findingsContent.Contains("DISC-001", StringComparison.Ordinal), "DISC-001 en archivo");
            Check(findingsContent.Contains("DISC-002", StringComparison.Ordinal), "DISC-002 en archivo");
            Check(findingsContent.Contains("DISC-003", StringComparison.Ordinal), "DISC-003 en archivo");
            Check(findingsContent.Contains("commit: abc1234", StringComparison.Ordinal), "commit en archivo");
            Check(findingsContent.Contains("note: Fixed critical", StringComparison.Ordinal), "note en archivo");

            Console.WriteLine($"T61 — {checks - failures}/{checks} assertions OK, {failures} en échec");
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
