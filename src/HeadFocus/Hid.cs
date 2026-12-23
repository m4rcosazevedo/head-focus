using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace HeadFocus;

/// <summary>Chamadas nativas de HID (hid.dll, cfgmgr32.dll, kernel32.dll).</summary>
internal static class Hid
{
    public const int StatusSuccess = 0x00110000;
    public const uint GenericRead = 0x80000000, GenericWrite = 0x40000000;
    public const uint ShareReadWrite = 3, OpenExisting = 3, FlagOverlapped = 0x40000000;

    public enum ReportType { Input, Output, Feature }

    [StructLayout(LayoutKind.Explicit, Size = 64)]
    public struct Caps
    {
        [FieldOffset(0)] public ushort Usage;
        [FieldOffset(2)] public ushort UsagePage;
        [FieldOffset(4)] public ushort InputReportByteLength;
        [FieldOffset(8)] public ushort FeatureReportByteLength;
        [FieldOffset(48)] public ushort NumberInputValueCaps;
        [FieldOffset(58)] public ushort NumberFeatureButtonCaps;
        [FieldOffset(60)] public ushort NumberFeatureValueCaps;
    }

    [StructLayout(LayoutKind.Explicit, Size = 72)]
    public struct ValueCaps
    {
        [FieldOffset(0)] public ushort UsagePage;
        [FieldOffset(2)] public byte ReportId;
        [FieldOffset(6)] public ushort LinkCollection;
        [FieldOffset(18)] public ushort BitSize;
        [FieldOffset(20)] public ushort ReportCount;
        [FieldOffset(32)] public uint UnitsExp;
        [FieldOffset(40)] public int LogicalMin;
        [FieldOffset(44)] public int LogicalMax;
        [FieldOffset(48)] public int PhysicalMin;
        [FieldOffset(52)] public int PhysicalMax;
        [FieldOffset(56)] public ushort Usage; // também é UsageMin quando for um intervalo
    }

    [StructLayout(LayoutKind.Explicit, Size = 72)]
    public struct ButtonCaps
    {
        [FieldOffset(0)] public ushort UsagePage;
        [FieldOffset(2)] public byte ReportId;
        [FieldOffset(6)] public ushort LinkCollection;
        [FieldOffset(12)] public byte IsRange;
        [FieldOffset(56)] public ushort UsageMin;
        [FieldOffset(58)] public ushort UsageMax;

        public readonly bool Contains(ushort usage) =>
            IsRange != 0 ? usage >= UsageMin && usage <= UsageMax : usage == UsageMin;
    }

    [DllImport("hid.dll")] public static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("hid.dll", SetLastError = true)] public static extern byte HidD_GetPreparsedData(SafeFileHandle device, out nint preparsed);
    [DllImport("hid.dll")] public static extern byte HidD_FreePreparsedData(nint preparsed);
    [DllImport("hid.dll", SetLastError = true)] public static extern byte HidD_GetFeature(SafeFileHandle device, byte[] report, int length);
    [DllImport("hid.dll", SetLastError = true)] public static extern byte HidD_SetFeature(SafeFileHandle device, byte[] report, int length);
    [DllImport("hid.dll")] public static extern byte HidD_GetProductString(SafeFileHandle device, byte[] buffer, int length);
    [DllImport("hid.dll")] public static extern byte HidD_GetSerialNumberString(SafeFileHandle device, byte[] buffer, int length);
    [DllImport("hid.dll")] public static extern int HidP_GetCaps(nint preparsed, out Caps caps);
    [DllImport("hid.dll")] public static extern int HidP_GetValueCaps(ReportType type, [Out] ValueCaps[] caps, ref ushort length, nint preparsed);
    [DllImport("hid.dll")] public static extern int HidP_GetButtonCaps(ReportType type, [Out] ButtonCaps[] caps, ref ushort length, nint preparsed);
    [DllImport("hid.dll")] public static extern int HidP_SetUsages(ReportType type, ushort page, ushort link, ref ushort usage, ref uint count, nint preparsed, byte[] report, uint length);
    [DllImport("hid.dll")] public static extern int HidP_SetScaledUsageValue(ReportType type, ushort page, ushort link, ushort usage, int value, nint preparsed, byte[] report, uint length);
    [DllImport("hid.dll")] public static extern int HidP_GetUsageValue(ReportType type, ushort page, ushort link, ushort usage, out uint value, nint preparsed, byte[] report, uint length);
    [DllImport("hid.dll")] public static extern int HidP_GetUsageValueArray(ReportType type, ushort page, ushort link, ushort usage, byte[] value, ushort valueLength, nint preparsed, byte[] report, uint length);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_Device_Interface_List_SizeW(out uint length, in Guid guid, string? device, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_Device_Interface_ListW(in Guid guid, string? device, [Out] char[] buffer, uint length, uint flags);

    /// <summary>Caminhos de todos os dispositivos HID presentes.</summary>
    public static string[] DevicePaths()
    {
        HidD_GetHidGuid(out var guid);
        if (CM_Get_Device_Interface_List_SizeW(out var length, guid, null, 0) != 0) return [];
        var buffer = new char[length];
        return CM_Get_Device_Interface_ListW(guid, null, buffer, length, 0) == 0
            ? new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries)
            : [];
    }

    public static ValueCaps[] GetValueCaps(ReportType type, nint preparsed, ushort count)
    {
        var caps = new ValueCaps[count];
        return count > 0 && HidP_GetValueCaps(type, caps, ref count, preparsed) == StatusSuccess ? caps[..count] : [];
    }

    public static ButtonCaps[] GetButtonCaps(ReportType type, nint preparsed, ushort count)
    {
        var caps = new ButtonCaps[count];
        return count > 0 && HidP_GetButtonCaps(type, caps, ref count, preparsed) == StatusSuccess ? caps[..count] : [];
    }
}
