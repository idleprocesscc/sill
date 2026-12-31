using System.Threading;

namespace Sill;

static class Program
{
    static Mutex? one;

    public static void ReleaseSingleInstance()
    {
        try { one?.ReleaseMutex(); } catch { }
        one?.Dispose();
        one = null;
    }

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Contains("--exam"))
        {
            var L = When.Exam();
            System.IO.File.WriteAllLines(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sill-exam.txt"), L);
            Environment.Exit(L.All(x => x.StartsWith("PASS")) ? 0 : 1);
        }
        if (args.Contains("--know-exam"))
        {
            var L = Know.Exam();
            System.IO.File.WriteAllLines(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sill-know-exam.txt"), L);
            Environment.Exit(L.All(x => x.StartsWith("PASS")) ? 0 : 1);
        }
        if (args.Contains("--nod-exam"))
        {
            var L = Nod.Exam();
            System.IO.File.WriteAllLines(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sill-nod-exam.txt"), L);
            Environment.Exit(L.All(x => x.StartsWith("PASS")) ? 0 : 1);
        }
        int goneAt = Array.IndexOf(args, "--uninst");
        if (goneAt >= 0)
            Environment.Exit(Gone.Exam(args.Skip(goneAt + 1).ToArray()));
        int hookAt = Array.IndexOf(args, "--hook");
        if (hookAt >= 0)
            Environment.Exit(HookCli.Run(args.Skip(hookAt + 1).ToArray()));
        int nodAt = Array.IndexOf(args, "--nod");
        if (nodAt >= 0)
            Environment.Exit(NodCli.Run(nodAt + 1 < args.Length ? args[nodAt + 1] : ""));
        one = new Mutex(false, @"Local\Sill.Desktop.Pet");
        bool got;
        try { got = one.WaitOne(TimeSpan.FromSeconds(3)); } catch (AbandonedMutexException) { got = true; }
        if (!got) return;
        System.Windows.Forms.Application.EnableVisualStyles();
        var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += (_, e) =>
        {
            Log.W("unhandled: " + e.Exception);
            e.Handled = true;
        };
        app.Exit += (_, _) => ReleaseSingleInstance();
        var pet = new Pet();
        When.WarmEn();
        app.Startup += (_, _) => pet.Start();
        app.Run();
    }
}
