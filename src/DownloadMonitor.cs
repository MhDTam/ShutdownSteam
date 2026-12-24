using System.IO;
using System.Text.RegularExpressions;

namespace ShutdownSteam
{
    internal enum DownloadState { MissingManifest, Unknown, Pending, Installed, Completed }

    internal sealed class DownloadObservation
    {
        public readonly DownloadState State;
        public readonly long TotalBytes;
        public readonly long DownloadedBytes;

        public DownloadObservation(DownloadState state, long totalBytes = -1, long downloadedBytes = -1)
        {
            State = state;
            TotalBytes = totalBytes;
            DownloadedBytes = downloadedBytes;
        }
    }

    // One instance per monitoring session. Unknown observations are not evidence of a download.
    internal sealed class DownloadMonitor
    {
        private bool sawIncomplete;

        public DownloadObservation Poll(string manifestPath, string downloadingDirectory)
        {
            if (!File.Exists(manifestPath)) return new DownloadObservation(DownloadState.MissingManifest);
            string manifest = File.ReadAllText(manifestPath);
            long flags = ReadNumber(manifest, "StateFlags");
            if (flags < 0) return new DownloadObservation(DownloadState.Unknown);

            bool installed = flags == 4 && !Directory.Exists(downloadingDirectory);
            DownloadState state = installed
                ? (sawIncomplete ? DownloadState.Completed : DownloadState.Installed)
                : DownloadState.Pending;
            sawIncomplete = !installed;
            return new DownloadObservation(state, ReadNumber(manifest, "BytesToDownload"), ReadNumber(manifest, "BytesDownloaded"));
        }

        private static long ReadNumber(string manifest, string key)
        {
            var match = Regex.Match(manifest, "\"" + key + "\"\\s+\"(\\d+)\"");
            long value;
            return match.Success && long.TryParse(match.Groups[1].Value, out value) ? value : -1;
        }
    }
}
