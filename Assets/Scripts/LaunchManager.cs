using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class LaunchManager : MonoBehaviour
{
    private const string SteamAppId = "2567870";
    private const string BackupKey = "movieBackupGameDir";
    private static readonly string[] GameProcesses = { "ChainedTogether-Win64-Shipping", "ChainedTogether" };
    private static readonly string[] Movies = { "Lab42_ident_Palette_B.mp4", "SM_Ident_4K_2024_update.mp4" };

    public VersionManager versionManager;
    public Button launchButton;

    private bool sessionActive;
    private bool gameSeen;
    private int missingSeconds;

    private void OnEnable()
    {
        Application.runInBackground = true;
        Application.wantsToQuit += CanQuit;
        versionManager.SelectionChanged += RefreshButton;
        launchButton.onClick.AddListener(AskLaunch);
        RefreshButton();
        StartCoroutine(WatchGame());
    }

    private void OnDisable()
    {
        Application.wantsToQuit -= CanQuit;
        versionManager.SelectionChanged -= RefreshButton;
        if (launchButton != null) launchButton.onClick.RemoveListener(AskLaunch);
    }

    private void Update()
    {
        if (WindowTray.ConsumeClick()) WindowTray.BringToFront();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused) WindowTray.RememberWindow();
    }

    private void OnApplicationQuit() => WindowTray.Dispose();

    private bool CanQuit()
    {
        if (!sessionActive && !IsGameRunning()) return true;

        WindowTray.HideToTray();
        return false;
    }

    private void RefreshButton()
    {
        launchButton.interactable = !sessionActive && versionManager.SelectedEntry != null;
    }

    private void AskLaunch()
    {
        VersionEntry entry = versionManager.SelectedEntry;
        if (entry == null) return;

        versionManager.Ask("Are you sure you want to launch the game with these launch options?",
            () => Launch(entry));
    }

    private void Launch(VersionEntry entry)
    {
        if (IsGameRunning())
        {
            versionManager.SetStatus("The game is already running.");
            return;
        }

        string folder = versionManager.GameDir(entry);
        string exe = Path.Combine(folder, versionManager.gameExeName);
        if (!File.Exists(exe))
        {
            versionManager.SetStatus("Game executable not found: " + exe);
            return;
        }

        try
        {
            File.WriteAllText(Path.Combine(folder, "steam_appid.txt"), SteamAppId);

            RestoreMovies();
            if (versionManager.TryGetSkipSplash(entry.version, out bool skip) && skip)
                HideMovies(folder);

            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                WorkingDirectory = folder,
                UseShellExecute = true
            });

            sessionActive = true;
            gameSeen = false;
            missingSeconds = 0;
            RefreshButton();
            versionManager.SetStatus("Launching " + entry.version + "...");
        }
        catch (Exception e)
        {
            RestoreMovies();
            versionManager.SetStatus("Could not launch the game: " + e.Message);
        }
    }

    private IEnumerator WatchGame()
    {
        if (!IsGameRunning()) RestoreMovies();

        var wait = new WaitForSecondsRealtime(1f);
        while (true)
        {
            if (IsGameRunning())
            {
                sessionActive = gameSeen = true;
                missingSeconds = 0;
                RefreshButton();
            }
            else if (sessionActive)
            {
                missingSeconds++;
                if (missingSeconds >= (gameSeen ? 3 : 60)) EndSession();
            }
            yield return wait;
        }
    }

    private void EndSession()
    {
        sessionActive = gameSeen = false;
        RestoreMovies();
        RefreshButton();
        WindowTray.BringToFront();
    }

    private static bool IsGameRunning()
    {
        bool running = false;
        foreach (string name in GameProcesses)
            foreach (Process process in Process.GetProcessesByName(name))
            {
                running = true;
                process.Dispose();
            }
        return running;
    }

    private static string MoviesDir(string gameDir) =>
        Path.Combine(gameDir, "ChainedTogether", "Content", "Movies");

    private static string BackupDir(string gameDir) =>
        Path.Combine(gameDir, "ChainedTogether", "Content", "MoviesBackup");

    private void HideMovies(string gameDir)
    {
        PlayerPrefs.SetString(BackupKey, gameDir);
        PlayerPrefs.Save();
        Directory.CreateDirectory(BackupDir(gameDir));

        foreach (string movie in Movies)
        {
            string source = Path.Combine(MoviesDir(gameDir), movie);
            string backup = Path.Combine(BackupDir(gameDir), movie);
            if (!File.Exists(source)) continue;

            if (File.Exists(backup)) File.Delete(backup);
            File.Move(source, backup);
        }
    }

    private void RestoreMovies()
    {
        string gameDir = PlayerPrefs.GetString(BackupKey, "");
        if (gameDir == "") return;

        try
        {
            foreach (string movie in Movies)
            {
                string source = Path.Combine(MoviesDir(gameDir), movie);
                string backup = Path.Combine(BackupDir(gameDir), movie);
                if (!File.Exists(backup)) continue;

                if (File.Exists(source)) File.Delete(backup);
                else File.Move(backup, source);
            }
            PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }
        catch (Exception e)
        {
            versionManager.SetStatus("Could not restore the intro videos: " + e.Message);
        }
    }
}