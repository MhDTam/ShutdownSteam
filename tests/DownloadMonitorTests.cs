using System;
using System.IO;
using ShutdownSteam;

internal static class DownloadMonitorTests
{
    private static void Expect(DownloadState expected, DownloadObservation actual)
    {
        if (actual.State != expected)
            throw new Exception("Expected " + expected + ", got " + actual.State);
    }

    public static void Main()
    {
        string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(root);
        try
        {
            string manifest = Path.Combine(root, "appmanifest_123.acf");
            string downloading = Path.Combine(root, "downloading", "123");
            var monitor = new DownloadMonitor();
            Func<DownloadObservation> poll = () => monitor.Poll(manifest, downloading);
            const string installed = "\"StateFlags\" \"4\"";
            const string partial = "\"BytesDownloaded\" \"50\"";

            Expect(DownloadState.MissingManifest, poll());
            File.WriteAllText(manifest, partial);
            Expect(DownloadState.Unknown, poll());
            File.WriteAllText(manifest, installed);
            Expect(DownloadState.Installed, poll());

            File.WriteAllText(manifest, "\"StateFlags\" \"6\"\n\"BytesToDownload\" \"100\"\n" + partial);
            var pending = poll();
            Expect(DownloadState.Pending, pending);
            if (pending.TotalBytes != 100 || pending.DownloadedBytes != 50)
                throw new Exception("Incorrect progress values");
            File.Delete(manifest);
            Expect(DownloadState.MissingManifest, poll());
            File.WriteAllText(manifest, partial);
            Expect(DownloadState.Unknown, poll());
            File.WriteAllText(manifest, installed);
            Expect(DownloadState.Completed, poll());
            Expect(DownloadState.Installed, poll());

            Directory.CreateDirectory(downloading);
            Expect(DownloadState.Pending, poll());
            Directory.Delete(downloading);
            Expect(DownloadState.Installed, new DownloadMonitor().Poll(manifest, downloading));
            Expect(DownloadState.Completed, poll());
            Console.WriteLine("Download monitor tests passed.");
        }
        finally { Directory.Delete(root, true); }
    }
}
