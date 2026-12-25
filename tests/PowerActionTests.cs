using System;
using System.ComponentModel;
using System.Threading;
using ShutdownSteam;

internal static class PowerActionTests
{
    private static void Equal(string expected, string actual)
    {
        if (expected != actual) throw new Exception("Expected " + expected + ", got " + actual);
    }

    private static void Main()
    {
        int caller = Thread.CurrentThread.ManagedThreadId;
        Func<bool> unexpectedLock = delegate { throw new Exception("Unexpected lock"); };
        Func<string, int> unexpectedShutdown = delegate { throw new Exception("Unexpected shutdown"); };
        foreach (var action in new[] { "Shutdown", "Restart", "Hibernate", "Cancel scheduled shutdown" })
        {
            string command = null;
            var result = PowerAction.RunAsync(action, delegate(string args)
            {
                if (caller == Thread.CurrentThread.ManagedThreadId) throw new Exception("Wait on caller thread");
                command = args;
                return 0;
            }, unexpectedLock).GetAwaiter().GetResult();
            Equal(action + " request accepted.", result);
            string expected = action == "Shutdown" ? "/s" : action == "Restart" ? "/r" : action == "Hibernate" ? "/h" : "/a";
            Equal(expected, command.Split(' ')[0]);
            Equal(action + " failed: shutdown.exe exit code 5.",
                PowerAction.RunAsync(action, delegate { return 5; }, unexpectedLock).GetAwaiter().GetResult());
        }
        Equal("Lock request accepted.", PowerAction.RunAsync("Lock", unexpectedShutdown, delegate { return true; }).Result);
        Equal("Lock failed: Windows rejected the request.", PowerAction.RunAsync("Lock", unexpectedShutdown, delegate { return false; }).Result);
        try
        {
            PowerAction.RunAsync("Hibernate", delegate { throw new Win32Exception("start failed"); }, unexpectedLock).GetAwaiter().GetResult();
            throw new Exception("Expected process start failure");
        }
        catch (Win32Exception ex) { Equal("start failed", ex.Message); }
        Console.WriteLine("Power action tests passed.");
    }
}
