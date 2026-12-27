using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace ShutdownSteam
{
    internal static class PowerAction
    {
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool LockWorkStation();

        internal static int RunShutdown(string arguments)
        {
            var start = new ProcessStartInfo("shutdown.exe", arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var process = Process.Start(start))
            {
                process.WaitForExit();
                return process.ExitCode;
            }
        }

        internal static Task<string> RunAsync(string action, Func<string, int> runShutdown, Func<bool> lockWorkStation)
        {
            return Task.Run(delegate
            {
                if (action == "Lock")
                    return lockWorkStation() ? "Lock request accepted." : "Lock failed: Windows rejected the request.";

                string arguments;
                switch (action)
                {
                    case "Shutdown": arguments = "/s /t 60 /c \"Steam download completed. ShutdownSteam will shut down in 60 seconds.\""; break;
                    case "Restart": arguments = "/r /t 60 /c \"Steam download completed. ShutdownSteam will restart in 60 seconds.\""; break;
                    case "Hibernate": arguments = "/h"; break;
                    case "Cancel scheduled shutdown": arguments = "/a"; break;
                    default: throw new ArgumentException("Unknown power action.");
                }
                int code = runShutdown(arguments);
                return code == 0 ? action + " request accepted." : action + " failed: shutdown.exe exit code " + code + ".";
            });
        }
    }
}
