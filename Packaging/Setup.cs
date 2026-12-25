using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
using System.Collections.Generic;

[assembly: AssemblyTitle("FrostBound")]
[assembly: AssemblyProduct("FrostBound")]
[assembly: AssemblyVersion("0.2.0.1")]
[assembly: AssemblyFileVersion("0.2.0.1")]
[assembly: AssemblyInformationalVersion("0.2.0-alpha.1")]
internal static class Setup
{
    const string Title = "FrostBound 0.2.0-alpha.1  •  The Long Dark 2.61";
    [STAThread]
    static int Main()
    {
        Application.EnableVisualStyles();
        try
        {
            using (var picker = new OpenFileDialog { Title = Title + "  •  Select tld.exe in your game folder", Filter = "The Long Dark|tld.exe" })
            {
                if (picker.ShowDialog() != DialogResult.OK) return 0;
                if (!String.Equals(Path.GetFileName(picker.FileName),"tld.exe",StringComparison.OrdinalIgnoreCase))
                    throw new Exception("Select tld.exe.");
                if (Process.GetProcessesByName("tld").Length > 0) throw new Exception("Close the game first.");
                string root = Path.GetDirectoryName(picker.FileName);
                if (MessageBox.Show(root + "\n\nSetup will install MelonLoader and all mod files, back up replaced and legacy files, and keep your saves.\n\nContinue?",Title,MessageBoxButtons.OKCancel) != DialogResult.OK) return 0;
                string backup;
                using (var progress = new Form { Text = Title, Width=480, Height=100, ControlBox=false, StartPosition=FormStartPosition.CenterScreen })
                {
                    var bar = new ProgressBar { Dock=DockStyle.Fill };
                    progress.Controls.Add(bar);
                    progress.Show();
                    progress.Refresh();
                    backup = Install(root,null,bar);
                }
                MessageBox.Show("Installation complete.\nEnter   Chat     Tab   Players     Insert   Room\nTP player name   •   Press Tab to complete" +
                    (Directory.Exists(backup) ? "\nBackups: " + backup : ""),Title);
            }
            return 0;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Error); return 1; }
    }

    public static string Install(string root, string source, ProgressBar bar)
    {
        root = Path.GetFullPath(root).TrimEnd('\\') + "\\";
        string backup = Path.Combine(root,"FrostBound-Backups",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        var changes = new Stack<string>();
        try
        {
            using (var stream = typeof(Setup).Assembly.GetManifestResourceStream("payload"))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                if (bar != null) bar.Maximum = archive.Entries.Count;
                foreach (var entry in archive.Entries)
                {
                    string path = Path.GetFullPath(Path.Combine(root,entry.FullName));
                    if (!path.StartsWith(root,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
                    if (entry.Name.Length == 0) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    if (File.Exists(path))
                    {
                        string old = Path.Combine(backup,path.Substring(root.Length));
                        Directory.CreateDirectory(Path.GetDirectoryName(old));
                        File.Copy(path,old);
                    }
                    changes.Push(path);
                    using (var input = entry.Open())
                    using (var output = File.Create(path)) input.CopyTo(output);
                    if (bar != null) { bar.Value++; Application.DoEvents(); }
                }
            }
            // Prevent duplicate mods and item definitions after an upgrade.
            foreach (string name in new[] { "SkyCoopClient.dll", "SkyCoopServer.dll", "SkyCoop.modcomponent", "FrostBoundRelayProbe.dll" })
            {
                string path = Path.Combine(root, "Mods", name);
                if (!File.Exists(path)) continue;
                string old = Path.Combine(backup, "Mods", name);
                Directory.CreateDirectory(Path.GetDirectoryName(old));
                File.Move(path, old);
                changes.Push(path);
            }
            return backup;
        }
        catch (Exception ex)
        {
            bool restored = true;
            foreach (string path in changes)
            {
                string old = Path.Combine(backup,path.Substring(root.Length));
                try { if (File.Exists(old)) File.Copy(old,path,true); else File.Delete(path); }
                catch { restored = false; }
            }
            throw new Exception(ex.Message + (restored ? "\nInstallation rolled back." : "\nCheck the backups: " + backup));
        }
    }
}
