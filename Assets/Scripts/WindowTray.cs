using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

public static class WindowTray
{
    private static bool clicked;

    public static bool ConsumeClick()
    {
        bool result = clicked;
        clicked = false;
        return result;
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    private const uint TrayMessage = 0x8001;

    private static IntPtr window;
    private static IntPtr messageWindow;
    private static bool iconShown;
    private static readonly WndProc Handler = HandleMessage; // kept alive for Windows
    private static IntPtr previousProc;

    private delegate IntPtr WndProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct IconData
    {
        public int size;
        public IntPtr window;
        public uint id;
        public uint flags;
        public uint callbackMessage;
        public IntPtr icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string tip;
        public uint state;
        public uint stateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string info;
        public uint version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string infoTitle;
        public uint infoFlags;
        public Guid guid;
        public IntPtr balloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(uint message, ref IconData data);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr ExtractIcon(IntPtr instance, string file, int index);
    [DllImport("user32.dll")]
    private static extern IntPtr LoadIcon(IntPtr instance, IntPtr name);
    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowEx(int exStyle, string className, string title, int style,
        int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr hwnd);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CallWindowProc(IntPtr proc, IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    public static void RememberWindow()
    {
        IntPtr active = GetActiveWindow();
        if (active != IntPtr.Zero) window = active;
    }

    public static void HideToTray()
    {
        RememberWindow();
        if (window == IntPtr.Zero) return;

        if (!iconShown)
        {
            CreateMessageWindow();
            IconData data = NewData();
            data.flags = 0x1 | 0x2 | 0x4; // message, icon, tooltip
            data.callbackMessage = TrayMessage;
            data.icon = ExtractIcon(IntPtr.Zero, Path.GetFullPath(Environment.GetCommandLineArgs()[0]), 0);
            if (data.icon == IntPtr.Zero) data.icon = LoadIcon(IntPtr.Zero, (IntPtr)32512);
            data.tip = Application.productName;
            iconShown = Shell_NotifyIcon(0, ref data); // add
        }

        // Never hide the window without an icon to bring it back
        ShowWindow(window, iconShown ? 0 : 6);
    }

    public static void BringToFront()
    {
        RemoveIcon();
        if (window == IntPtr.Zero) return;

        ShowWindow(window, 5); // show
        ShowWindow(window, 9); // restore
        SetWindowPos(window, (IntPtr)(-1), 0, 0, 0, 0, 0x3); // on top...
        SetWindowPos(window, (IntPtr)(-2), 0, 0, 0, 0, 0x3); // ...but not stuck on top
        SetForegroundWindow(window);
    }

    public static void Dispose()
    {
        RemoveIcon();
        if (messageWindow != IntPtr.Zero) DestroyWindow(messageWindow);
        messageWindow = IntPtr.Zero;
    }

    private static void RemoveIcon()
    {
        if (!iconShown) return;

        IconData data = NewData();
        Shell_NotifyIcon(2, ref data); // delete
        iconShown = false;
    }

    private static IconData NewData() => new IconData
    {
        size = Marshal.SizeOf(typeof(IconData)),
        window = messageWindow,
        id = 1
    };

    // Small invisible window that receives the clicks on the icon
    private static void CreateMessageWindow()
    {
        if (messageWindow != IntPtr.Zero) return;

        messageWindow = CreateWindowEx(0, "STATIC", "CTTray", 0, 0, 0, 0, 0,
            IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        previousProc = SetWindowLongPtr(messageWindow, -4, Marshal.GetFunctionPointerForDelegate(Handler));
    }

    [AOT.MonoPInvokeCallback(typeof(WndProc))]
    private static IntPtr HandleMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam)
    {
        // Left or right button released on the icon
        if (message == TrayMessage && (lParam.ToInt64() == 0x202 || lParam.ToInt64() == 0x205))
            clicked = true;

        return CallWindowProc(previousProc, hwnd, message, wParam, lParam);
    }
#else
    public static void RememberWindow() { }
    public static void HideToTray() { }
    public static void BringToFront() { }
    public static void Dispose() { }
#endif
}