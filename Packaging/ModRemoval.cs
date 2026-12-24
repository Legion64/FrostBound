using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;

public static class ModRemoval
{
    static readonly string[] owned = {
        "Mods/FrostBoundClient.dll", "Mods/FrostBoundServer.dll", "Mods/FrostBound.modcomponent",
        "Mods/FrostBoundRelayProbe.dll", "Mods/skycoop", "Mods/_ModComponentTemp/FrostBound",
        "FrostBound-Licenses"
    };

    public static bool Present(string root)
    {
        return File.Exists(Path.Combine(root, owned[0])) || File.Exists(Path.Combine(root, owned[1]))
            || File.Exists(Path.Combine(root, owned[2]));
    }

    static void CheckPath(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Cannot uninstall through a linked path: " + path);
    }

    static Dictionary<string,string> Runtime()
    {
        var files = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        using (var reader = new StreamReader(typeof(ModRemoval).Assembly.GetManifestResourceStream("runtime")))
        {
            string line;
            while ((line = reader.ReadLine()) != null) files.Add(line.Substring(65), line.Substring(0,64));
        }
        return files;
    }

    static bool Matches(string path, string expected)
    {
        using (var stream = File.OpenRead(path))
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "") == expected;
    }

    public static bool CanRemoveLoader(string root)
    {
        if (!File.Exists(Path.Combine(root,"tld.exe")) || !Present(root))
            throw new IOException("Select a The Long Dark folder with FrostBound installed.");
        if (Process.GetProcessesByName("tld").Length != 0)
            throw new IOException("Close The Long Dark first.");
        var runtime = Runtime();
        var known = new HashSet<string>(owned, StringComparer.OrdinalIgnoreCase) {
            "Mods/FrostBoundClient.json", "Mods/SkyCoopClient.json", "Mods/ModComponent.json",
            "Mods/SkyModData", "Mods/_ModComponentTemp"
        };
        bool full = true;
        foreach (string name in new[] {"Mods", "Plugins", "UserLibs", "Mods/_ModComponentTemp"})
        {
            string dir = Path.Combine(root,name);
            if (!Directory.Exists(dir)) continue;
            CheckPath(dir);
            foreach (string path in Directory.GetFileSystemEntries(dir))
            {
                string key = name + "/" + Path.GetFileName(path);
                if (known.Contains(key)) continue;
                string hash;
                if (!runtime.TryGetValue(key,out hash) || !File.Exists(path) || !Matches(path,hash))
                    full = false;
            }
        }
        string proxy = Path.Combine(root,"winhttp.dll");
        return full && (!File.Exists(proxy) || Matches(proxy,runtime["winhttp.dll"]));
    }

    public static string Run(string root, bool full)
    {
        bool safe = CanRemoveLoader(root);
        if (full && !safe) throw new IOException("The game folder changed. Please try again.");
        var paths = new List<string>(owned);
        if (full)
        {
            paths.AddRange(Runtime().Keys);
            paths.Add("Mods/SkyModData");
            paths.Add("MelonLoader");
        }
        string parent = Path.Combine(root,"FrostBound-Backups");
        Directory.CreateDirectory(parent);
        CheckPath(parent);
        string backup = Path.Combine(parent,"Uninstall-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        if (Directory.Exists(backup)) throw new IOException("Backup already exists. Please retry.");
        var moved = new Stack<string>();
        try
        {
            foreach (string name in paths)
            {
                string source = Path.Combine(root,name);
                if (!File.Exists(source) && !Directory.Exists(source)) continue;
                CheckPath(source);
                string target = Path.Combine(backup,name);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                Move(source,target);
                moved.Push(name);
            }
            return backup;
        }
        catch (Exception ex)
        {
            bool restored = true;
            foreach (string name in moved)
            {
                try { Move(Path.Combine(backup,name),Path.Combine(root,name)); }
                catch { restored = false; }
            }
            throw new IOException(ex.Message + (restored ? "\nRemoval rolled back." : "\nCheck backups: " + backup),ex);
        }
    }

    static void Move(string source, string target)
    {
        if (Directory.Exists(source)) Directory.Move(source,target);
        else File.Move(source,target);
    }
}
