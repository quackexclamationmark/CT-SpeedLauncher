using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class TrainerManager : MonoBehaviour
{
    private const string AllowedPrefix = "https://github.com/";
    private const string SourceConfig = "w0uFFTogether-w0uFFTogether-Hotkeys.cfg";
    private const string TargetConfig = "UnchainedTogether-UnchainedTogether-Hotkeys.cfg";

    public VersionManager versionManager;
    public Button trainerButton;
    public Button removeTrainerButton;

    private bool busy;

    private void OnEnable()
    {
        versionManager.SelectionChanged += RefreshButton;
        trainerButton.onClick.AddListener(Install);
        removeTrainerButton.onClick.AddListener(Remove);
        RefreshButton();
    }

    private void OnDisable()
    {
        versionManager.SelectionChanged -= RefreshButton;
        trainerButton.onClick.RemoveListener(Install);
        removeTrainerButton.onClick.RemoveListener(Remove);
        busy = false;
    }

    private static string Win64Dir(string gameDir) =>
        Path.Combine(gameDir, "ChainedTogether", "Binaries", "Win64");

    private static string ConfigDir(string gameDir) =>
        Path.Combine(Win64Dir(gameDir), "ReturnOfModding", "config");

    private void RefreshButton()
    {
        VersionEntry entry = versionManager.SelectedEntry;
        bool installed = entry != null && File.Exists(TrainerPath(entry));
        bool available = entry != null
            && versionManager.GetTrainerUrl(entry.version).StartsWith(AllowedPrefix, StringComparison.Ordinal);

        trainerButton.gameObject.SetActive(!installed);
        removeTrainerButton.gameObject.SetActive(installed);

        trainerButton.interactable = !busy && available;
        removeTrainerButton.interactable = !busy;
    }

    private string TrainerPath(VersionEntry entry)
    {
        string url = versionManager.GetTrainerUrl(entry.version);
        string fileName = url.StartsWith(AllowedPrefix, StringComparison.Ordinal)
            ? Path.GetFileName(new Uri(url).LocalPath)
            : "d3d12.dll";
        return Path.Combine(Win64Dir(versionManager.GameDir(entry)), fileName);
    }

    private void Remove()
    {
        VersionEntry entry = versionManager.SelectedEntry;
        if (busy || entry == null) return;

        try
        {
            File.Delete(TrainerPath(entry));
            versionManager.SetStatus("Trainer removed from " + entry.version + ".");
        }
        catch (Exception e)
        {
            versionManager.SetStatus("Could not remove the trainer (is the game running?): " + e.Message);
        }
        RefreshButton();
    }

    private void Install()
    {
        VersionEntry entry = versionManager.SelectedEntry;
        if (busy || entry == null) return;

        StartCoroutine(DownloadTrainer(entry, versionManager.GetTrainerUrl(entry.version)));
    }

    private IEnumerator DownloadTrainer(VersionEntry entry, string url)
    {
        string gameDir = versionManager.GameDir(entry);
        if (!Directory.Exists(gameDir))
        {
            versionManager.SetStatus("Game folder not found: " + gameDir);
            yield break;
        }

        busy = true;
        RefreshButton();
        versionManager.SetStatus("Downloading trainer for " + entry.version + "...");

        string tempFile = Path.Combine(Application.temporaryCachePath, "trainer.tmp");
        using (var request = UnityWebRequest.Get(url))
        {
            request.downloadHandler = new DownloadHandlerFile(tempFile) { removeFileOnAbort = true };
            yield return request.SendWebRequest();

            busy = false;
            RefreshButton();

            if (request.result != UnityWebRequest.Result.Success)
            {
                versionManager.SetStatus("Trainer download failed: " + request.error);
                yield break;
            }
        }

        // Leaving the "using" block closes the downloaded file
        try
        {
            string folder = Win64Dir(gameDir);
            Directory.CreateDirectory(folder);
            string fileName = Path.GetFileName(new Uri(url).LocalPath);
            File.Copy(tempFile, Path.Combine(folder, fileName), true);
            File.Delete(tempFile);
        }
        catch (Exception e)
        {
            versionManager.SetStatus("Could not install the trainer (is the game running?): " + e.Message);
            yield break;
        }

        RefreshButton();
        versionManager.SetStatus("Trainer installed for " + entry.version + ".");
        OfferSettingsImport(entry, gameDir);
    }

    private void OfferSettingsImport(VersionEntry entry, string gameDir)
    {
        if (entry.isLatest || string.IsNullOrEmpty(versionManager.SteamGameDir)) return;

        string source = Path.Combine(ConfigDir(versionManager.SteamGameDir), SourceConfig);
        if (!File.Exists(source)) return;

        versionManager.Ask("Import your settings into " + entry.version + "?", () =>
        {
            try
            {
                string folder = ConfigDir(gameDir);
                Directory.CreateDirectory(folder);
                File.Copy(source, Path.Combine(folder, TargetConfig), true);
                versionManager.SetStatus("Settings imported into " + entry.version + ".");
            }
            catch (Exception e)
            {
                versionManager.SetStatus("Could not import settings: " + e.Message);
            }
        });
    }
}