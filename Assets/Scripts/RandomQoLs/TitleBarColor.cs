using System;
using System.Runtime.InteropServices;
using UnityEngine;

public class TitleBarColor : MonoBehaviour
{
    [SerializeField] private Color32 barColor = new Color32(0x1E, 0x1E, 0x1E, 255);
    [SerializeField] private Color32 textColor = new Color32(0xFF, 0xFF, 0xFF, 255);

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private const int DarkMode = 20;
    private const int BorderColor = 34;
    private const int CaptionColor = 35;
    private const int CaptionTextColor = 36;

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private void Start() => Apply();

    private void OnApplicationFocus(bool focused)
    {
        if (focused) Apply();
    }

    private void Apply()
    {
        IntPtr window = GetActiveWindow();
        if (window == IntPtr.Zero) return;

        Set(window, DarkMode, 1);

        Set(window, CaptionColor, ToColorRef(barColor));
        Set(window, BorderColor, ToColorRef(barColor));
        Set(window, CaptionTextColor, ToColorRef(textColor));
    }

    private static void Set(IntPtr window, int attribute, int value) =>
        DwmSetWindowAttribute(window, attribute, ref value, sizeof(int));

    private static int ToColorRef(Color32 c) => c.r | (c.g << 8) | (c.b << 16);
#endif
}