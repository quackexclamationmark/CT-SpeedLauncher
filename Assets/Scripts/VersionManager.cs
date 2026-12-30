using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

public class VersionManager : MonoBehaviour
{
    private const string VersionsUrl = "https://raw.githubusercontent.com/quackexclamationmark/CT-SpeedLauncher/refs/heads/main/Remote%20Config/versions.json";
    private const string RemoteConfigUrl = "https://raw.githubusercontent.com/quackexclamationmark/CT-SpeedLauncher/refs/heads/main/Remote%20Config/remoteconfig.json";
    private const string InstallRoot = @"C:\CTSpeedLauncher";
    private const string LinkPrefix = "steam://openurl/https://store.steampowered.com/";

    [Header("Steam Detection")]
    public string steamGameFolderName = "ChainedTogether";
    public string gameExeName = "ChainedTogether.exe";
    public string steamExePath;

    [Header("List")]
    public GameObject template;
    public Transform entriesParent;
    public List<VersionEntry> entries = new List<VersionEntry>();

    [Header("Confirmation Panel")]
    public GameObject confirmPanel;
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;
    public TMP_Dropdown authDropdown;
    public Button confirmButton;
    public Button cancelButton;
    public Button showPasswordButton;
    public Button hidePasswordButton;

    [Header("Delete Panel")]
    public GameObject deletePanel;
    public TMP_Text deleteMessage;
    public Button deleteYesButton;
    public Button deleteNoButton;

    [Header("Optional")]
    public TMP_Text statusText;
    public TMP_Text activeVersionText;

    private VersionEntry selected;
    private bool downloading;
    private string selectedVersion = "";
    private Action pendingConfirm;
    private readonly Dictionary<string, string> trainers = new Dictionary<string, string>();

    private readonly Dictionary<string, bool> skipSplash = new Dictionary<string, bool>();

    public event Action SelectionChanged;
    public VersionEntry SelectedEntry => entries.FirstOrDefault(e => e.version == selectedVersion);
    public string SteamGameDir => string.IsNullOrEmpty(steamExePath) ? "" : Path.GetDirectoryName(steamExePath);

    [Serializable]
    private class RemoteConfig
    {
        public string[] steamSearchPaths;
    }
    private string AppDir => Directory.GetParent(Application.dataPath).FullName;
    private string ConfigPath => Path.Combine(AppDir, "config.json");

    private void Start()
    {
        template.SetActive(false);
        confirmPanel.SetActive(false);
        deletePanel.SetActive(false);
        deleteYesButton.onClick.AddListener(DeleteConfirmed);
        deleteNoButton.onClick.AddListener(CloseDeletePanel);

        authDropdown.ClearOptions();
        authDropdown.AddOptions(new List<string> { "Choose...", "Normal (Steam app confirmation, might bug)", "No Mobile (Steam guard code)", "QR (Scan with Steam mobile app)" });
        passwordInput.contentType = TMP_InputField.ContentType.Password;

        usernameInput.onValueChanged.AddListener(_ => Validate());
        passwordInput.onValueChanged.AddListener(_ => Validate());
        authDropdown.onValueChanged.AddListener(_ => Validate());
        confirmButton.onClick.AddListener(Download);
        cancelButton.onClick.AddListener(ClosePanel);
        showPasswordButton.onClick.AddListener(() => SetPasswordVisible(true));
        hidePasswordButton.onClick.AddListener(() => SetPasswordVisible(false));

        LoadSkipSplash();
        StartCoroutine(LoadVersions());
    }

    private IEnumerator LoadRemoteConfig()
    {
        using (var request = UnityWebRequest.Get(RemoteConfigUrl + "?t=" + DateTime.UtcNow.Ticks))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("Could not load remoteconfig.json: " + request.error);
                yield break;
            }

            try
            {
                RemoteConfig config = JsonUtility.FromJson<RemoteConfig>(request.downloadHandler.text);
                steamExePath = FindSteamExe(config.steamSearchPaths);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not use remoteconfig.json: " + e.Message);
            }
        }
    }

    private string FindSteamExe(string[] searchPaths)
    {
        if (searchPaths == null) return "";

        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            if (drive.DriveType != DriveType.Fixed || !drive.IsReady) continue;

            foreach (string relativePath in searchPaths)
            {
                if (string.IsNullOrEmpty(relativePath)) continue;

                string exe = Path.Combine(drive.Name, relativePath, steamGameFolderName, gameExeName);
                if (File.Exists(exe))
                {
                    Debug.Log("Found Steam install: " + exe);
                    return exe;
                }
            }
        }

        Debug.LogWarning("Steam install not found.");
        return "";
    }

    private IEnumerator LoadVersions()
    {
        yield return LoadRemoteConfig();

        using (var request = UnityWebRequest.Get(VersionsUrl + "?t=" + DateTime.UtcNow.Ticks))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                SetStatus("Could not load versions.json: " + request.error);
                yield break;
            }
            Populate(request.downloadHandler.text);
        }
    }
    private void Populate(string json)
    {
        const string str = "\"(?:\\\\.|[^\"\\\\])*\"";
        string blockPattern = "\"([^\"]+)\"\\s*:\\s*\\[((?:\\s*" + str + "(?:\\s*,)?)*)\\s*\\]";
        selectedVersion = LoadSelected();

        foreach (Match block in Regex.Matches(json, blockPattern))
        {
            string version = block.Groups[1].Value;
            string manifest = "", title = "", link = "", trainer = "";
            bool isLatest = false;

            foreach (Match item in Regex.Matches(block.Groups[2].Value, str))
            {
                string line = Regex.Unescape(item.Value.Substring(1, item.Value.Length - 2));
                if (line.Trim().Equals("latest", StringComparison.OrdinalIgnoreCase))
                {
                    isLatest = true;
                    continue;
                }
                int colon = line.IndexOf(':');
                if (colon < 0) continue;
                string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                string value = line.Substring(colon + 1).Trim();

                if (key == "manifest") manifest = value;
                else if (key == "title") title = value;
                else if (key == "link") link = value;
                else if (key == "trainer") trainer = value;
            }
            if (!Regex.IsMatch(version, @"^\d+(\.\d+)*[a-zA-Z]*\z") || !Regex.IsMatch(manifest, @"^[0-9]+\z"))
            {
                Debug.LogWarning("Skipped entry: " + version);
                continue;
            }
            Transform parent = entriesParent != null ? entriesParent : template.transform.parent;
            GameObject clone = Instantiate(template, parent);

            VersionEntry entry = clone.GetComponent<VersionEntry>();
            if (entry == null) entry = clone.AddComponent<VersionEntry>();
            if (!entry.Bind())
            {
                Destroy(clone);
                continue;
            }

            entry.name = "Version_" + version;
            entry.version = version;
            entry.manifest = manifest;
            trainers[version] = trainer;
            entry.versionText.text = version;
            entry.titleText.text = title;

            bool linkOk = link.StartsWith(LinkPrefix, StringComparison.Ordinal);
            entry.steamPage.SetUrl(linkOk ? link : "");
            entry.linkButton.interactable = linkOk;
            entry.linkButton.onClick.AddListener(entry.steamPage.OpenSteamPagePLS);
            entry.installButton.onClick.AddListener(() => OpenPanel(entry));

            entry.isLatest = isLatest;
            entry.swapButton.onClick.AddListener(() => Swap(entry));
            entry.latestSwapButton.onClick.AddListener(() => Swap(entry));
            entry.deleteButton.onClick.AddListener(() => OpenDeletePanel(entry));
            entry.gameObject.SetActive(true);
            entries.Add(entry);
        }

        if (entries.Count == 0) SetStatus("No versions found.");
        else RefreshEntries();
    }
    private bool InSteam(VersionEntry entry) => entry.isLatest && !string.IsNullOrEmpty(steamExePath);

    private bool IsDownloaded(string version) => LoadInstalled().Contains(version) && Directory.Exists(InstallDir(version));

    private bool IsInstalled(VersionEntry entry) => InSteam(entry) || IsDownloaded(entry.version);

    private void RefreshEntries()
    {
        if (!entries.Any(e => e.version == selectedVersion && IsInstalled(e)))
        {
            VersionEntry latest = entries.FirstOrDefault(e => e.isLatest && IsInstalled(e));
            selectedVersion = latest != null ? latest.version : "";
        }

        foreach (VersionEntry e in entries)
            e.SetState(IsInstalled(e), e.version == selectedVersion, IsDownloaded(e.version));

        UpdateActiveVersionText();
        SaveConfig(LoadInstalled());
        SelectionChanged?.Invoke();
    }

    private void UpdateActiveVersionText()
    {
        if (activeVersionText == null) return;

        VersionEntry active = entries.FirstOrDefault(e => e.version == selectedVersion);
        string version = "None";
        if (active != null) version = active.isLatest ? active.version + " (Latest)" : active.version;

        activeVersionText.text = "<color=#FFFFFF>Selected Version:</color> <color=#3DEC08><b>" + version + "</b></color>";
    }

    private void Swap(VersionEntry entry)
    {
        selectedVersion = entry.version;
        RefreshEntries();
    }

    public string GetTrainerUrl(string version) =>
        trainers.TryGetValue(version, out string url) ? url : "";

    // Latest uses the Steam install, other versions use their own folder
    public string GameDir(VersionEntry entry) => InSteam(entry) ? SteamGameDir : InstallDir(entry.version);

    // Shows the Yes / No panel and runs onYes if the player accepts
    public void Ask(string message, Action onYes)
    {
        pendingConfirm = onYes;
        if (deleteMessage != null) deleteMessage.text = message;
        deletePanel.SetActive(true);
    }

    private void OpenDeletePanel(VersionEntry entry)
    {
        Ask("Delete version " + entry.version + "?", () => DeleteVersion(entry));
    }

    private void CloseDeletePanel()
    {
        pendingConfirm = null;
        deletePanel.SetActive(false);
    }

    private void DeleteConfirmed()
    {
        Action action = pendingConfirm;
        CloseDeletePanel();
        action?.Invoke();
    }

    private void DeleteVersion(VersionEntry entry)
    {
        try
        {
            if (Directory.Exists(InstallDir(entry.version)))
                Directory.Delete(InstallDir(entry.version), true);
        }
        catch (Exception e)
        {
            SetStatus("Could not delete " + entry.version + ": " + e.Message);
            return;
        }

        HashSet<string> installed = LoadInstalled();
        installed.Remove(entry.version);
        SaveConfig(installed);
        RefreshEntries();
        SetStatus(entry.version + " deleted.");
    }

    public void PlaySelected()
    {
        VersionEntry entry = entries.FirstOrDefault(e => e.version == selectedVersion);
        if (entry == null) { SetStatus("No version selected."); return; }

        string exe = IsDownloaded(entry.version) ? Path.Combine(InstallDir(entry.version), gameExeName) : steamExePath;
        if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) { SetStatus("Game executable not found."); return; }

        try
        {
            string folder = Path.GetDirectoryName(exe);
            File.WriteAllText(Path.Combine(folder, "steam_appid.txt"), "2567870");
            Process.Start(new ProcessStartInfo { FileName = exe, WorkingDirectory = folder, UseShellExecute = true });
        }
        catch (Exception e)
        {
            SetStatus("Could not launch the game: " + e.Message);
        }
    }

    private void OpenPanel(VersionEntry entry)
    {
        if (downloading) { SetStatus("A download is already in progress."); return; }

        selected = entry;
        CredentialStore.Load(out string savedUser, out string savedPassword);
        usernameInput.text = savedUser;
        passwordInput.text = savedPassword;
        authDropdown.value = 0;
        SetPasswordVisible(false);
        confirmPanel.SetActive(true);
        Validate();
    }

    private void SetPasswordVisible(bool visible)
    {
        passwordInput.contentType = visible ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
        passwordInput.ForceLabelUpdate();
        showPasswordButton.gameObject.SetActive(!visible);
        hidePasswordButton.gameObject.SetActive(visible);
    }

    private void ClosePanel()
    {
        passwordInput.text = "";
        confirmPanel.SetActive(false);
        selected = null;
    }

    private void Validate()
    {
        bool qr = authDropdown.value == 3;
        usernameInput.interactable = !qr;
        passwordInput.interactable = !qr;

        bool credentialsOk = qr || (!string.IsNullOrWhiteSpace(usernameInput.text) && passwordInput.text.Length > 0);
        confirmButton.gameObject.SetActive(authDropdown.value > 0 && credentialsOk);
    }

    private void Download()
    {
        string depotDir = Path.Combine(Application.streamingAssetsPath, "DepotDL");
        string exe = Path.Combine(depotDir, "DepotDownloader.exe");
        if (!File.Exists(exe)) { SetStatus("DepotDownloader.exe was not found: " + exe); return; }

        VersionEntry entry = selected;
        var args = new StringBuilder("-app 2567870 -depot 2567871 -manifest " + entry.manifest);

        if (authDropdown.value == 3) args.Append(" -qr");
        else
        {
            args.Append(" -username ").Append(Quote(usernameInput.text.Trim()));
            args.Append(" -password ").Append(Quote(passwordInput.text));
            if (authDropdown.value == 2) args.Append(" -no-mobile");
        }
        args.Append(" -max-downloads 124");

        args.Append(" -dir ").Append(Quote(InstallDir(entry.version)));

        if (authDropdown.value != 3) // not in QR mode
            CredentialStore.Save(usernameInput.text.Trim(), passwordInput.text);

        ClosePanel();

        try
        {
            Process process = Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                Arguments = args.ToString(),
                WorkingDirectory = depotDir,
                UseShellExecute = true
            });
            StartCoroutine(WaitForDownload(process, entry));
        }
        catch (Exception e)
        {
            SetStatus("Could not start the download: " + e.Message);
        }
    }

    private IEnumerator WaitForDownload(Process process, VersionEntry entry)
    {
        downloading = true;
        SetStatus("Downloading " + entry.version + "...");

        while (!process.HasExited) yield return new WaitForSeconds(1f);

        downloading = false;
        if (process.ExitCode == 0 && Directory.Exists(InstallDir(entry.version)))
        {
            HashSet<string> installed = LoadInstalled();
            installed.Add(entry.version);
            SaveConfig(installed);
            RefreshEntries();
            SetStatus(entry.version + " installed.");

            try { File.WriteAllText(Path.Combine(InstallDir(entry.version), "steam_appid.txt"), "2567870"); }
            catch (Exception e) { SetStatus("Could not write steam_appid.txt: " + e.Message); }
        }
        else SetStatus("Download failed (code " + process.ExitCode + ").");

        process.Dispose();
    }

    private static string InstallDir(string version) => Path.Combine(InstallRoot, "ChainedTogether_" + version);
    private static string Quote(string value)
    {
        string escaped = Regex.Replace(value, "(\\\\*)\"", "$1$1\\\"");
        escaped = Regex.Replace(escaped, @"(\\+)$", "$1$1");
        return "\"" + escaped + "\"";
    }

    private HashSet<string> LoadInstalled()
    {
        var result = new HashSet<string>();
        try
        {
            if (File.Exists(ConfigPath))
                foreach (Match m in Regex.Matches(File.ReadAllText(ConfigPath), "\"([^\"]+)\"\\s*:\\s*true"))
                    result.Add(m.Groups[1].Value);
        }
        catch (Exception e) { Debug.LogWarning("Could not read config.json: " + e.Message); }
        return result;
    }

    private string LoadSelected()
    {
        try
        {
            if (File.Exists(ConfigPath))
                return Regex.Match(File.ReadAllText(ConfigPath), "\"play\"\\s*:\\s*\"([^\"]*)\"").Groups[1].Value;
        }
        catch (Exception e) { Debug.LogWarning("Could not read config.json: " + e.Message); }
        return "";
    }

    private void LoadSkipSplash()
    {
        skipSplash.Clear();
        try
        {
            if (!File.Exists(ConfigPath)) return;

            string block = Regex.Match(File.ReadAllText(ConfigPath), "\"skip_splash\"\\s*:\\s*\\{([^}]*)\\}").Groups[1].Value;
            foreach (Match m in Regex.Matches(block, "\"([^\"]+)\"\\s*:\\s*\"(true|false)\""))
                skipSplash[m.Groups[1].Value] = m.Groups[2].Value == "true";
        }
        catch (Exception e) { Debug.LogWarning("Could not read config.json: " + e.Message); }
    }

    // Returns false if nothing was ever chosen for this version
    public bool TryGetSkipSplash(string version, out bool value) => skipSplash.TryGetValue(version, out value);

    public void SetSkipSplash(string version, bool value)
    {
        skipSplash[version] = value;
        SaveConfig(LoadInstalled());
    }

    private void SaveConfig(HashSet<string> installed)
    {
        var lines = new List<string> { "  \"play\": \"" + selectedVersion + "\"" };
        lines.AddRange(installed.Select(v => "  \"" + v + "\": true"));
        if (skipSplash.Count > 0)
        {
            var values = skipSplash.Select(p => "    \"" + p.Key + "\": \"" + (p.Value ? "true" : "false") + "\"");
            lines.Add("  \"skip_splash\": {\n" + string.Join(",\n", values) + "\n  }");
        }
        try { File.WriteAllText(ConfigPath, "{\n" + string.Join(",\n", lines) + "\n}\n"); }
        catch (Exception e) { SetStatus("Could not write config.json: " + e.Message); }
    }

    public void SetStatus(string message)
    {
        Debug.Log(message);
        if (statusText != null) statusText.text = message;
    }
}