using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("FrostBound Launcher")]
[assembly: AssemblyVersion("0.1.0.1")]
[assembly: AssemblyFileVersion("0.1.0.1")]
[assembly: AssemblyInformationalVersion("0.1.0-alpha.1")]

public sealed class Release
{
    public sealed class Asset { public string name, digest; public long size; }
    public string tag_name;
    public bool draft, prerelease;
    public Asset[] assets;
    const string SetupPrefix = "setup-v";
    public static readonly Version LauncherVersion = typeof(Release).Assembly.GetName().Version;
    public static string Display(Version v)
    {
        return v.Major == 0 && v.Revision > 0 ? v.ToString(3) + "-alpha." + v.Revision : v.ToString(3);
    }
    public Version Version
    {
        get
        {
            string value = tag_name.Substring(tag_name.StartsWith(SetupPrefix, StringComparison.Ordinal) ? SetupPrefix.Length : 1);
            return new Version(value.Replace("-alpha.", "."));
        }
    }
    public Asset Package { get; private set; }
    const string Repo = "Legion64/FrostBound";
#if INSTALLED
    const string LauncherAsset = "FrostBound-Setup.exe";
#else
    const string LauncherAsset = "FrostBound-Launcher.exe";
#endif

    static WebClient Client()
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        var client = new WebClient();
        client.Headers["User-Agent"] = "FrostBound-Launcher/" + Display(LauncherVersion);
        return client;
    }

    static async Task<string> Metadata(WebClient client, string endpoint)
    {
        var request = client.DownloadStringTaskAsync("https://api.github.com/repos/" + Repo + endpoint);
        if (await Task.WhenAny(request, Task.Delay(8000)) != request) client.CancelAsync();
        return await request;
    }

    public static Task<Release> Latest() { return FindAlpha(false); }

    void SelectPackage(string name)
    {
        foreach (var a in assets ?? new Asset[0])
            if (a != null && a.name == name && a.size > 0 && Regex.IsMatch(a.digest ?? "", @"^sha256:[a-f0-9]{64}\z"))
                Package = a;
        if (Package == null) throw new InvalidDataException("Missing installer or SHA-256 digest.");
    }

    public static Release LauncherUpdate(string json) { return SelectAlpha(json, true); }

    public static Release SelectAlpha(string json, bool launcher)
    {
        Release best = null;
        string prefix = launcher ? SetupPrefix : "v";
        var serializer = new JavaScriptSerializer { MaxJsonLength = 8388608 };
        foreach (var r in serializer.Deserialize<Release[]>(json))
        {
            Version version;
            if (r == null || r.draft || !r.prerelease ||
                !Regex.IsMatch(r.tag_name ?? "", "^" + prefix + @"0\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)-alpha\.[1-9][0-9]*\z") ||
                !Version.TryParse(r.tag_name.Substring(prefix.Length).Replace("-alpha.", "."), out version) ||
                (launcher && version <= LauncherVersion) || (best != null && version <= best.Version)) continue;
            best = r;
        }
        if (best != null) best.SelectPackage(launcher ? LauncherAsset :
            "FrostBound-" + Display(best.Version) + "-Full-Windows-x64.exe");
        return best;
    }

    public static Task<Release> CheckLauncher() { return FindAlpha(true); }

    static async Task<Release> FindAlpha(bool launcher)
    {
        using (var client = Client())
        {
            Release best = null;
            for (int page = 1; ; page++)
            {
                var candidate = SelectAlpha(await Metadata(client, "/releases?per_page=100&page=" + page), launcher);
                if (candidate != null && (best == null || candidate.Version > best.Version)) best = candidate;
                if (!(client.ResponseHeaders["Link"] ?? "").Contains("rel=\"next\"")) return best;
            }
        }
    }

    public async Task<byte[]> Download(Action<int> report)
    {
        using (var client = Client())
        {
            client.DownloadProgressChanged += delegate(object sender, DownloadProgressChangedEventArgs e) {
                if (report != null) report(Math.Min(100, (int)(100L * e.BytesReceived / Package.size)));
            };
            var data = await client.DownloadDataTaskAsync("https://github.com/" + Repo + "/releases/download/" + tag_name + "/" + Package.name);
            Verify(data);
            return data;
        }
    }

    public void Verify(byte[] data)
    {
        using (var hash = SHA256.Create())
            if (data.LongLength != Package.size ||
                "sha256:" + BitConverter.ToString(hash.ComputeHash(data)).Replace("-", "").ToLowerInvariant() != Package.digest)
                throw new InvalidDataException("Installer integrity check failed.");
    }

    static Version ReadVersion(string root, string name)
    {
        try {
            var a = AssemblyName.GetAssemblyName(Path.Combine(root, "Mods", name + ".dll"));
            if (a.Name == name) return a.Version;
        } catch (IOException) {} catch (BadImageFormatException) {}
        return null;
    }

    public static Version Installed(string root, out bool complete)
    {
        var c = ReadVersion(root, "FrostBoundClient");
        var s = ReadVersion(root, "FrostBoundServer");
        complete = c != null && c == s && File.Exists(Path.Combine(root, "winhttp.dll"))
            && Directory.Exists(Path.Combine(root, "MelonLoader"));
        return c == null || (s != null && s > c) ? s : c;
    }

    public string Install(byte[] data, string root)
    {
        Verify(data);
        bool complete;
        var current = Installed(root, out complete);
        if (current != null && current > Version) throw new Exception("A newer build is installed.");
        if (Process.GetProcessesByName("tld").Length != 0) throw new Exception("Close The Long Dark first.");
        var setup = Assembly.Load(data).GetType("Setup", true).GetMethod("Install");
        if (setup == null) throw new Exception("This release requires the full installer.");
        string backup = (string)setup.Invoke(null, new object[] { root, null, null });
        if (Installed(root, out complete) != Version || !complete)
            throw new Exception("Installation incomplete. Check backups in " + backup);
        return backup;
    }
}

sealed partial class Launcher : Form
{
    const string Key = @"HKEY_CURRENT_USER\Software\FrostBound\Launcher";
    string root;
    Release latest;
    bool busy, installing, checkedMod;
#if INSTALLED
    string pendingSetup;
#endif
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--uninstall-prompt")
        {
            Environment.ExitCode = 2;
            Application.EnableVisualStyles();
            bool tr = args[1] == "turkish";
            try
            {
                Environment.ExitCode = AskToRemove(FindGame(), tr, message =>
                    MessageBox.Show(message, "FrostBound", MessageBoxButtons.YesNoCancel,
                        MessageBoxIcon.Question, MessageBoxDefaultButton.Button2));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "FrostBound", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return;
        }
        if (args.Length == 3 && args[0] == "--check-sdr")
        {
            Environment.ExitCode = (int)RelayCheck.Probe(Path.GetDirectoryName(args[1]), args[2]);
            return;
        }
        bool first;
#if INSTALLED
        string setup;
#endif
        using (var mutex = new Mutex(true, @"Local\FrostBoundLauncher", out first))
        {
            if (!first) return;
            Application.EnableVisualStyles();
            var form = new Launcher();
            Application.Run(form);
#if INSTALLED
            setup = form.pendingSetup;
#endif
        }
#if INSTALLED
        // Inno Setup checks AppMutex as soon as it starts.
        if (setup != null)
        {
            try {
                Process.Start(new ProcessStartInfo(setup, "/VERYSILENT /NORESTART /FROSTBOUNDUPDATE=1") {
                    UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(setup)
                });
            } catch (Exception ex) {
                MessageBox.Show(ex.Message, "Launcher update failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
#endif
    }

    Launcher()
    {
        InitializeScene();
        const int footerTop = 501 - SnowSign.FooterHeight/2;
        const int mainTop = 248 - SnowSign.MainHeight/2;
        browse = ActionButton("Game folder",42,footerTop,155,SnowSign.FooterHeight,Choose);
        remove = ActionButton("Uninstall mod",592,footerTop,163,SnowSign.FooterHeight,RemoveMod);
        check = ActionButton("Check updates",765,footerTop,167,SnowSign.FooterHeight,async delegate { await Check(true); });
        install = ActionButton("Install",48,mainTop,174,SnowSign.MainHeight,UpdateGame);
        play = ActionButton("Play",234,mainTop,174,SnowSign.MainHeight,delegate {
            if (relayCheck != null) relayCheck.Cancel();
            try { Process.Start(new ProcessStartInfo(Path.Combine(root,"tld.exe")) { WorkingDirectory = root }); Close(); }
            catch (Exception ex) { MessageBox.Show(ex.Message,Text); }
        });
        select = ActionButton("Select tld.exe",48,mainTop,264,SnowSign.MainHeight,Choose);
        ActionButton("Minimize",847,12,44,42,delegate { WindowState = FormWindowState.Minimized; });
        ActionButton("Close",891,12,44,42,delegate { Close(); });
        root = FindGame();
        Shown += async delegate { await Check(false); };
        FormClosed += delegate { if (relayCheck != null) relayCheck.Cancel(); };
        Activated += delegate { if (!busy) Render(); };
        FormClosing += delegate(object sender, FormClosingEventArgs e) { if (installing) e.Cancel = true; };
    }

    static bool Valid(string path) { return !String.IsNullOrEmpty(path) && File.Exists(Path.Combine(path,"tld.exe")); }

    static string FindGame()
    {
        foreach (string path in new[] { Registry.GetValue(Key,"Folder",null) as string,
            AppDomain.CurrentDomain.BaseDirectory,
            Path.Combine((Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string) ?? "",
                @"steamapps\common\TheLongDark") })
            if (Valid(path)) return Path.GetFullPath(path);
        return null;
    }

    // Inno Setup waits for 0 (continue), 1 (cancel) or 2 (error).
    static int AskToRemove(string path, bool tr, Func<string,DialogResult> prompt)
    {
        if (!Valid(path) || !ModRemoval.Present(path)) return 0;
        string message = tr
            ? "FrostBound modunu da kaldırmak istiyor musunuz?\n\n" + path +
              "\n\nBaşka mod veya tanınmayan bağımlılık bulunmazsa MelonLoader da kaldırılır." +
              "\nDosyalar FrostBound-Backups klasörüne taşınır. Oyun kayıtlarınız korunur." +
              "\n\nHayır yalnızca başlatıcıyı kaldırır. İptal tüm işlemi durdurur."
            : "Do you also want to uninstall the FrostBound mod?\n\n" + path +
              "\n\nMelonLoader will also be removed if no other mods or unknown dependencies are found." +
              "\nFiles will be moved to FrostBound-Backups. Your saves will be preserved." +
              "\n\nNo removes only the launcher. Cancel stops the entire uninstall.";
        DialogResult answer = prompt(message);
        if (answer == DialogResult.No) return 0;
        if (answer != DialogResult.Yes) return 1;
        ModRemoval.Run(path, ModRemoval.CanRemoveLoader(path));
        return 0;
    }

    void Choose(object sender, EventArgs e)
    {
        using (var dlg = new OpenFileDialog { Filter = "The Long Dark|tld.exe", Title = "Select tld.exe" })
        {
            if (dlg.ShowDialog() != DialogResult.OK || !String.Equals(Path.GetFileName(dlg.FileName),"tld.exe",StringComparison.OrdinalIgnoreCase)) return;
            root = Path.GetDirectoryName(dlg.FileName);
            Registry.SetValue(Key,"Folder",root);
            CheckRelay();
            Render();
        }
    }

    void Render()
    {
        bool valid = Valid(root), complete = false;
        Version local = valid ? Release.Installed(root,out complete) : null;
        folder = valid ? root : "No game selected";
        installedVersion = local == null ? null : "v" + Release.Display(local);
        updateAvailable = local != null && latest != null && local < latest.Version;
        check.Enabled = browse.Enabled = select.Enabled = !busy;
        play.Enabled = !busy && complete;
        remove.Visible = valid && ModRemoval.Present(root);
        remove.Enabled = !busy;
        install.Enabled = !busy && valid && latest != null && (local == null || local <= latest.Version);
        install.Text = local == null ? "Install" : updateAvailable ? "Update" : "Repair";
        bool ready = complete && (latest == null || local >= latest.Version);
        select.Visible = !valid;
        install.Visible = play.Visible = valid;
        select.Primary = true;
        play.Primary = ready;
        install.Primary = !ready;
        play.Left = ready ? 48 : 264;
        install.Left = ready ? 264 : 48;
        play.Width = ready ? 204 : 140;
        install.Width = ready ? 140 : 204;
        AcceptButton = valid ? (ready ? play : install) : select;
        if (!busy) status = !checkedMod ? "Could not check GitHub for updates." :
            latest == null ? "No mod alpha has been published yet." :
            !valid ? "Select your Steam game folder to get started." : local != null && local > latest.Version ? "" :
            local == null ? "Ready to install." : local < latest.Version ? "Update available. Close the game first." :
            complete ? "FrostBound is up to date." : "Incomplete installation. Choose Repair.";
        Invalidate(true);
    }
    async Task Check(bool manual)
    {
        CheckRelay();
        busy = true;
        progress = -1;
        status = "Checking GitHub for updates…";
        Render();
        if (!manual) ShowFirstFrame();
        try
        {
            var launcher = Release.CheckLauncher();
            try { latest = await Release.Latest(); checkedMod = true; }
            catch (Exception) { latest = null; checkedMod = false; }
            Release update;
            try { update = await launcher; }
            catch (Exception ex) {
                if (manual && !IsDisposed) MessageBox.Show(this, ex.Message, "Launcher update check failed");
                return;
            }
            if (IsDisposed || update == null) return;
#if INSTALLED
            if (MessageBox.Show(this, "Update FrostBound Launcher from v" + Release.Display(Release.LauncherVersion) +
                " to v" + Release.Display(update.Version) + "?\n\nThe launcher will restart. Your mod and settings will stay unchanged.",
                "Launcher update available", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes) return;
#else
            string path;
            using (var dialog = new SaveFileDialog {
                Title = "Save portable launcher v" + Release.Display(update.Version),
                Filter = "Launcher|*.exe", FileName = "FrostBound-Launcher-" + Release.Display(update.Version) + ".exe"
            }) {
                if (MessageBox.Show(this, "Download portable launcher v" + Release.Display(update.Version) +
                    "? Save it as a new file, then close this launcher and open the new one.",
                    "Launcher update available", MessageBoxButtons.YesNo) != DialogResult.Yes ||
                    dialog.ShowDialog(this) != DialogResult.OK) return;
                path = dialog.FileName;
            }
#endif
            status = "Downloading launcher update…";
            progress = 0;
            byte[] data = await update.Download(delegate(int percent) {
                if (!IsDisposed) { progress = percent; Invalidate(); }
            });
            if (IsDisposed) return;
#if INSTALLED
            string cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FrostBound", "Updates");
            Directory.CreateDirectory(cache);
            string path = Path.Combine(cache, "FrostBound-Setup.exe");
#endif
            File.WriteAllBytes(path, data);
            update.Verify(File.ReadAllBytes(path));
#if INSTALLED
            pendingSetup = path;
            Close();
#else
            MessageBox.Show(this, "Download verified. Close this launcher and open:\n" + path, "Portable launcher");
#endif
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Launcher update failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { busy = false; progress = -1; if (!IsDisposed) Render(); }
    }

    async void RemoveMod(object sender, EventArgs e)
    {
        if (busy) return;
        try
        {
            busy = installing = true;
            status = "Checking installed mods…";
            Render();
            bool full = await Task.Run(() => ModRemoval.CanRemoveLoader(root));
            string scope = full ? "MelonLoader and bundled dependencies will also be removed."
                : "MelonLoader and shared files will stay because other or unrecognized files were found.";
            if (MessageBox.Show(this, "Uninstall FrostBound from\n" + root + "?\n\n" + scope +
                "\n\nFiles will be moved to FrostBound-Backups. Saves and settings will stay in place.",
                "Uninstall mod", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
                != DialogResult.Yes) return;
            status = "Uninstalling FrostBound…";
            Invalidate();
            string backup = await Task.Run(() => ModRemoval.Run(root, full));
            MessageBox.Show(this, "FrostBound removed.\n\nBackup location:\n" + backup, Text);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Uninstall failed", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally { installing = busy = false; Render(); }
    }

    async void UpdateGame(object sender, EventArgs e)
    {
        if (Process.GetProcessesByName("tld").Length > 0) { MessageBox.Show("Close The Long Dark first.",Text); return; }
        if (MessageBox.Show("Install FrostBound " + Release.Display(latest.Version) + " in\n" + root +
            "\n\nReplaced files will be backed up under FrostBound-Backups. Keep the game closed until setup finishes.",
            Text,MessageBoxButtons.OKCancel) != DialogResult.OK) return;
        busy = true;
        Render();
        progress = 0;
        Invalidate();
        status = "Downloading installer…";
        try
        {
            byte[] data = await latest.Download(delegate(int percent) {
                if (IsDisposed || installing) return;
                progress = percent; Invalidate();
                status = "Downloading installer… " + percent + "%";
            });
            if (IsDisposed) return;
            installing = true;
            status = "Verifying and installing…"; Invalidate();
            await Task.Run(() => latest.Install(data,root));
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show((ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex).Message,
                Text,MessageBoxButtons.OK,MessageBoxIcon.Error);
        }
        finally { installing = busy = false; if (!IsDisposed) { progress = -1; Render(); } }
    }
}
