using System;
using System.IO;
using ShutdownSteam;

internal static class SteamScannerTests
{
    public static void Main()
    {
        string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        string steamApps = Path.Combine(root, "steamapps");
        Directory.CreateDirectory(steamApps);
        try
        {
            File.WriteAllText(Path.Combine(steamApps, "appmanifest_100.acf"),
                "\"appid\" \"100\"\n\"name\" \"Alpha Game\"\n\"StateFlags\" \"4\"\n");
            File.WriteAllText(Path.Combine(steamApps, "appmanifest_200.acf"),
                "\"appid\" \"200\"\n\"name\" \"Beta Game\"\n\"StateFlags\" \"4\"\n");
            string locked = Path.Combine(steamApps, "appmanifest_300.acf");
            File.WriteAllText(locked,
                "\"appid\" \"300\"\n\"name\" \"Locked Game\"\n\"StateFlags\" \"4\"\n");

            int skipped;
            using (new FileStream(locked, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                var apps = SteamScanner.GetApps(root, out skipped);
                if (skipped != 1)
                    throw new Exception("Expected 1 skipped manifest, got " + skipped);
                if (apps.Count != 2)
                    throw new Exception("Expected 2 apps, got " + apps.Count);
                if (apps[0].Name != "Alpha Game" || apps[1].Name != "Beta Game")
                    throw new Exception("Unexpected apps: " + apps[0].Name + ", " + apps[1].Name);
            }

            var all = SteamScanner.GetApps(root, out skipped);
            if (skipped != 0 || all.Count != 3)
                throw new Exception("Expected all 3 apps once unlocked, got " + all.Count +
                    " with " + skipped + " skipped");
            VerifyLibraryAliases(root);
            Console.WriteLine("Steam scanner tests passed.");
        }
        finally { Directory.Delete(root, true); }
    }

    private static void VerifyLibraryAliases(string root)
    {
        string other = Path.Combine(root, "second-library");
        string otherApps = Directory.CreateDirectory(Path.Combine(other, "steamapps")).FullName;
        File.WriteAllText(Path.Combine(otherApps, "appmanifest_400.acf"),
            "\"appid\" \"400\"\n\"name\" \"Other Game\"\n");

        string vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
        File.WriteAllLines(vdf, new[] {
            "\"path\" \"" + root.ToUpperInvariant().Replace(@"\", @"\\") + "\"",
            "\"path\" \"" + other.Replace(@"\", @"\\") + "\""
        });

        var apps = SteamScanner.GetApps(root.Replace('\\', '/'));
        if (apps.Count != 4 || apps.FindAll(app => app.AppId == "100").Count != 1
            || apps.FindAll(app => app.AppId == "400").Count != 1)
            throw new Exception("Expected each Steam library to be scanned exactly once.");
    }
}
