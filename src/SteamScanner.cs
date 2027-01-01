using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ShutdownSteam
{
    internal sealed class SteamApp
    {
        public string AppId;
        public string Name;
        public int StateFlags;
        public string LibraryPath;
        public string ManifestPath;

        public override string ToString()
        {
            return Name + " (" + AppId + ")";
        }
    }

    internal static class SteamScanner
    {
        public static string GetSteamRoot()
        {
            var candidates = new List<string>();
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (key != null)
                    {
                        var value = key.GetValue("SteamPath") as string;
                        if (!string.IsNullOrEmpty(value))
                        {
                            candidates.Add(value);
                        }
                    }
                }
            }
            catch
            {
            }

            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"));

            foreach (var path in candidates.Where(p => !string.IsNullOrEmpty(p)))
            {
                if (Directory.Exists(Path.Combine(path, "steamapps")))
                {
                    return path;
                }
            }

            return null;
        }

        public static List<SteamApp> GetApps(string steamRoot)
        {
            int skippedManifests;
            return GetApps(steamRoot, out skippedManifests);
        }

        public static List<SteamApp> GetApps(string steamRoot, out int skippedManifests)
        {
            skippedManifests = 0;
            var apps = new List<SteamApp>();
            foreach (var library in GetLibraries(steamRoot))
            {
                foreach (var manifestPath in Directory.GetFiles(library, "appmanifest_*.acf"))
                {
                    try
                    {
                        var data = ReadKeyValueFile(manifestPath);
                        var id = data.ContainsKey("appid") ? data["appid"] : Path.GetFileNameWithoutExtension(manifestPath).Replace("appmanifest_", "");
                        var name = data.ContainsKey("name") ? data["name"] : "App " + id;
                        var state = 0;
                        if (data.ContainsKey("StateFlags"))
                        {
                            int.TryParse(data["StateFlags"], out state);
                        }

                        apps.Add(new SteamApp { AppId = id, Name = name, StateFlags = state, LibraryPath = library, ManifestPath = manifestPath });
                    }
                    catch (IOException)
                    {
                        // Steam may be writing this manifest; skip it instead of losing the whole list.
                        skippedManifests++;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        skippedManifests++;
                    }
                }
            }

            return apps.OrderBy(a => a.Name).ToList();
        }

        private static IEnumerable<string> GetLibraries(string steamRoot)
        {
            var libraries = new List<string>();
            var defaultLibrary = Path.Combine(steamRoot, "steamapps");
            if (Directory.Exists(defaultLibrary))
            {
                libraries.Add(defaultLibrary);
            }

            var libraryFile = Path.Combine(defaultLibrary, "libraryfolders.vdf");
            if (File.Exists(libraryFile))
            {
                foreach (var line in File.ReadAllLines(libraryFile))
                {
                    var match = Regex.Match(line, "^\\s*\"path\"\\s*\"([^\"]+)\"\\s*$");
                    if (match.Success)
                    {
                        var path = match.Groups[1].Value.Replace(@"\\", @"\");
                        var steamApps = Path.Combine(path, "steamapps");
                        if (Directory.Exists(steamApps))
                        {
                            libraries.Add(steamApps);
                        }
                    }
                }
            }

            return libraries.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase);
        }

        private static Dictionary<string, string> ReadKeyValueFile(string path)
        {
            var data = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var regex = new Regex("^\\s*\"([^\"]+)\"\\s*\"([^\"]*)\"\\s*$");
            foreach (var line in File.ReadAllLines(path))
            {
                var match = regex.Match(line);
                if (match.Success)
                {
                    data[match.Groups[1].Value] = match.Groups[2].Value;
                }
            }

            return data;
        }
    }
}
