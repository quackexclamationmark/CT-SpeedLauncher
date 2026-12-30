using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

public static class CredentialStore
{
    private const int UiForbidden = 0x1;

    private static string FilePath => Path.Combine(Application.persistentDataPath, "account.dat");

    [StructLayout(LayoutKind.Sequential)]
    private struct Blob
    {
        public int size;
        public IntPtr data;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(ref Blob input, string description, IntPtr entropy,
        IntPtr reserved, IntPtr prompt, int flags, out Blob output);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(ref Blob input, IntPtr description, IntPtr entropy,
        IntPtr reserved, IntPtr prompt, int flags, out Blob output);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr memory);

    public static void Save(string username, string password)
    {
        try
        {
            byte[] plain = Encoding.UTF8.GetBytes(username + "\n" + password);
            File.WriteAllBytes(FilePath, Transform(plain, true));
        }
        catch (Exception e) { Debug.LogWarning("Could not save credentials: " + e.Message); }
    }

    public static void Load(out string username, out string password)
    {
        username = "";
        password = "";
        try
        {
            if (!File.Exists(FilePath)) return;

            string text = Encoding.UTF8.GetString(Transform(File.ReadAllBytes(FilePath), false));
            int split = text.IndexOf('\n');
            if (split < 0) return;

            username = text.Substring(0, split);
            password = text.Substring(split + 1);
        }
        catch (Exception e) { Debug.LogWarning("Could not load credentials: " + e.Message); }
    }

    public static void Delete()
    {
        try { File.Delete(FilePath); }
        catch (Exception e) { Debug.LogWarning("Could not delete credentials: " + e.Message); }
    }

    private static byte[] Transform(byte[] bytes, bool protect)
    {
        var input = new Blob { size = bytes.Length, data = Marshal.AllocHGlobal(bytes.Length) };
        var output = new Blob();
        try
        {
            Marshal.Copy(bytes, 0, input.data, bytes.Length);

            bool ok = protect
                ? CryptProtectData(ref input, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, UiForbidden, out output)
                : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, UiForbidden, out output);
            if (!ok) throw new Win32Exception(Marshal.GetLastWin32Error());

            var result = new byte[output.size];
            Marshal.Copy(output.data, result, 0, output.size);
            return result;
        }
        finally
        {
            Marshal.FreeHGlobal(input.data);
            if (output.data != IntPtr.Zero) LocalFree(output.data);
        }
    }
}