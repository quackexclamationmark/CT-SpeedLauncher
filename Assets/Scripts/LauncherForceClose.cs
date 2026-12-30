using UnityEngine;
using System;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

public class LauncherForceClose : MonoBehaviour
{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    // Called only when the quit is accepted: if LaunchManager refuses it
    // (game running), this is not called and the launcher stays alive.
    void OnApplicationQuit()
    {
        try
        {
            Process.GetCurrentProcess().Kill();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Kill failed: {ex}. Trying Environment.Exit...");
            try
            {
                Environment.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"Environment.Exit failed: {e}");
            }
        }
    }
#endif
}