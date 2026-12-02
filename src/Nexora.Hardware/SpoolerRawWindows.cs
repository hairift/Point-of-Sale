using System.Runtime.InteropServices;

namespace Nexora.Hardware;

/// <summary>
/// Jembatan spooler Windows (winspool.drv) untuk pencetakan mentah ESC/POS/ZPL dan enumerasi printer lokal.
/// </summary>
internal static class SpoolerRawWindows
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DOCINFO_1
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string pDocName;
        [MarshalAs(UnmanagedType.LPWStr)] public string? pOutputFile;
        [MarshalAs(UnmanagedType.LPWStr)] public string pDataType;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PRINTER_INFO_4
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string pPrinterName;
        [MarshalAs(UnmanagedType.LPWStr)] public string pServerName;
        public uint Attributes;
    }

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool OpenPrinter(string szPrinter, out IntPtr hPrinter, IntPtr pd);

    [DllImport("winspool.drv", EntryPoint = "ClosePrinter", SetLastError = true)]
    private static extern bool ClosePrinter(IntPtr hPrinter);

    [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int StartDocPrinter(IntPtr hPrinter, int level, [In] ref DOCINFO_1 di);

    [DllImport("winspool.drv", EntryPoint = "EndDocPrinter", SetLastError = true)]
    private static extern bool EndDocPrinter(IntPtr hPrinter);

    [DllImport("winspool.drv", EntryPoint = "StartPagePrinter", SetLastError = true)]
    private static extern bool StartPagePrinter(IntPtr hPrinter);

    [DllImport("winspool.drv", EntryPoint = "EndPagePrinter", SetLastError = true)]
    private static extern bool EndPagePrinter(IntPtr hPrinter);

    [DllImport("winspool.drv", EntryPoint = "WritePrinter", SetLastError = true)]
    private static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

    [DllImport("winspool.drv", EntryPoint = "EnumPrintersW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool EnumPrinters(uint flags, string? name, uint level, IntPtr pPrinterEnum, uint cbBuf, out uint pcbNeeded, out uint pcReturned);

    private const uint PRINTER_ENUM_LOCAL = 0x00000002;
    private const uint PRINTER_ENUM_CONNECTIONS = 0x00000004;

    public static IReadOnlyList<string> DapatkanDaftarPrinterTerpasang()
    {
        if (!OperatingSystem.IsWindows())
        {
            return Array.Empty<string>();
        }

        EnumPrinters(PRINTER_ENUM_LOCAL | PRINTER_ENUM_CONNECTIONS, null, 4, IntPtr.Zero, 0, out var butuhByte, out _);
        if (butuhByte == 0)
        {
            return Array.Empty<string>();
        }

        var buffer = Marshal.AllocHGlobal((int)butuhByte);
        try
        {
            if (!EnumPrinters(PRINTER_ENUM_LOCAL | PRINTER_ENUM_CONNECTIONS, null, 4, buffer, butuhByte, out _, out var jumlah))
            {
                return Array.Empty<string>();
            }

            var hasil = new List<string>((int)jumlah);
            var ukuranStruct = Marshal.SizeOf<PRINTER_INFO_4>();
            for (var i = 0; i < jumlah; i++)
            {
                var ptrItem = IntPtr.Add(buffer, i * ukuranStruct);
                var info = Marshal.PtrToStructure<PRINTER_INFO_4>(ptrItem);
                if (!string.IsNullOrWhiteSpace(info.pPrinterName))
                {
                    hasil.Add(info.pPrinterName);
                }
            }
            return hasil;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    public static (bool Berhasil, string Pesan) KirimByteMentah(string namaPrinter, byte[] data, string namaDokumen = "Struk NEXORA")
    {
        if (!OperatingSystem.IsWindows())
        {
            return (false, "Spooler raw winspool hanya berjalan pada sistem operasi Windows. Gunakan jalur TCP/Serial untuk Linux/macOS.");
        }

        if (!OpenPrinter(namaPrinter, out var handle, IntPtr.Zero))
        {
            return (false, $"Gagal membuka printer '{namaPrinter}' (Kode Win32: {Marshal.GetLastWin32Error()}).");
        }

        var ptrData = Marshal.AllocHGlobal(data.Length);
        try
        {
            Marshal.Copy(data, 0, ptrData, data.Length);
            var di = new DOCINFO_1
            {
                pDocName = namaDokumen,
                pDataType = "RAW"
            };

            if (StartDocPrinter(handle, 1, ref di) <= 0)
            {
                return (false, $"StartDocPrinter gagal (Kode Win32: {Marshal.GetLastWin32Error()}).");
            }

            try
            {
                if (!StartPagePrinter(handle))
                {
                    return (false, $"StartPagePrinter gagal (Kode Win32: {Marshal.GetLastWin32Error()}).");
                }

                try
                {
                    var ok = WritePrinter(handle, ptrData, data.Length, out var tertulis);
                    if (!ok || tertulis != data.Length)
                    {
                        return (false, $"WritePrinter tidak lengkap ({tertulis}/{data.Length} byte).");
                    }
                    return (true, $"Berhasil mengirim {tertulis} byte RAW ke '{namaPrinter}'.");
                }
                finally
                {
                    EndPagePrinter(handle);
                }
            }
            finally
            {
                EndDocPrinter(handle);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(ptrData);
            ClosePrinter(handle);
        }
    }
}
