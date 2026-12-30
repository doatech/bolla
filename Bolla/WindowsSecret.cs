using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Bolla;

// Encrypts for the Windows user who is signed in (DPAPI): a copy of the file is of no use on another PC or to another user.
// Wine has it as well, but only makes the data unreadable there, it doesn't really protect it.
internal static unsafe partial class WindowsSecret
{
    private const uint NoWindows = 1;

    [StructLayout(LayoutKind.Sequential)]
    private struct Blob
    {
        public uint Length;
        public byte* Data;
    }

    public static byte[] Encrypt(byte[] data) => Turn(data, encrypt: true);
    public static byte[] Decrypt(byte[] data) => Turn(data, encrypt: false);

    private static byte[] Turn(byte[] data, bool encrypt)
    {
        fixed (byte* start = data)
        {
            var from = new Blob { Length = (uint)data.Length, Data = start };
            var to = default(Blob);
            if (!(encrypt ? CryptProtectData(&from, null, null, null, null, NoWindows, &to) : CryptUnprotectData(&from, null, null, null, null, NoWindows, &to)))
                throw new CryptographicException(Marshal.GetLastPInvokeError());
            try
            {
                return new ReadOnlySpan<byte>(to.Data, (int)to.Length).ToArray();
            }
            finally
            {
                LocalFree(to.Data);
            }
        }
    }

    [LibraryImport("crypt32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CryptProtectData(Blob* from, char* description, Blob* entropy, void* reserved, void* prompt, uint flags, Blob* to);

    [LibraryImport("crypt32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CryptUnprotectData(Blob* from, char** description, Blob* entropy, void* reserved, void* prompt, uint flags, Blob* to);

    [LibraryImport("kernel32")]
    private static partial void* LocalFree(void* data);
}
