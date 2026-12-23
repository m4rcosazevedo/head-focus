using System.ComponentModel;
using System.Runtime.InteropServices;

namespace HeadFocus;

/// <summary>
/// O Windows entrega o sensor do fone ao driver "Sensor Personalizado HID", que falha ao iniciar
/// (código 10). Aqui ele passa para o driver HID genérico da Microsoft. Exige administrador.
/// </summary>
internal static class SensorDriver
{
    private const int FailedStart = 10; // CM_PROB_FAILED_START, o "código 10"
    private const uint FilterEnumerator = 0x1, FilterPresent = 0x100;
    private const uint HardwareIdProperty = 2;

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_Device_ID_List_SizeW(out uint length, string filter, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_Device_ID_ListW(string filter, [Out] char[] buffer, uint length, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Locate_DevNodeW(out uint node, string id, uint flags);
    [DllImport("cfgmgr32.dll")] private static extern int CM_Get_DevNode_Status(out uint status, out uint problem, uint node, uint flags);
    [DllImport("cfgmgr32.dll")] private static extern int CM_Get_Parent(out uint parent, uint node, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_Device_IDW(uint node, [Out] char[] buffer, uint length, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_DevNode_Registry_PropertyW(uint node, uint property, nint type, [Out] char[] buffer, ref uint bytes, uint flags);
    [DllImport("newdev.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int UpdateDriverForPlugAndPlayDevicesW(nint window, string hardwareId, string inf, uint flags, out int reboot);

    /// <summary>ID de hardware do sensor de cabeça deste fone que falhou ao iniciar, ou null.</summary>
    public static string? FindFailedSensor(ulong bluetoothAddress)
    {
        const uint flags = FilterEnumerator | FilterPresent;
        if (CM_Get_Device_ID_List_SizeW(out var length, "HID", flags) != 0) return null;
        var buffer = new char[length];
        if (CM_Get_Device_ID_ListW("HID", buffer, length, flags) != 0) return null;

        foreach (var id in SplitList(buffer))
        {
            if (CM_Locate_DevNodeW(out var node, id, 0) != 0
                || CM_Get_DevNode_Status(out _, out var problem, node, 0) != 0 || problem != FailedStart
                || CM_Get_Parent(out var parent, node, 0) != 0) continue;

            var parentId = new char[201];
            if (CM_Get_Device_IDW(parent, parentId, (uint)parentId.Length, 0) != 0
                || !BelongsTo(new string(parentId).TrimEnd('\0'), bluetoothAddress)) continue;

            var ids = new char[2048];
            var bytes = (uint)ids.Length * sizeof(char);
            if (CM_Get_DevNode_Registry_PropertyW(node, HardwareIdProperty, 0, ids, ref bytes, 0) != 0) continue;
            var hardwareIds = SplitList(ids);
            if (hardwareIds.Any(h => h.Contains("UP:0020_U:00E1", StringComparison.OrdinalIgnoreCase)))
                return hardwareIds[0]; // o primeiro é o mais específico: não alcança outros sensores
        }
        return null;
    }

    public static void UseGenericHid(string hardwareId)
    {
        const uint forceNonInteractive = 0x1 | 0x4;
        var inf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "INF", "input.inf");
        if (UpdateDriverForPlugAndPlayDevicesW(0, hardwareId, inf, forceNonInteractive, out var reboot) == 0)
            throw new Win32Exception(Marshal.GetLastWin32Error());
        if (reboot != 0) Console.WriteLine("O Windows pediu para reiniciar o PC para concluir a troca.");
    }

    internal static bool BelongsTo(string parentId, ulong bluetoothAddress) =>
        parentId.StartsWith(@"BTHENUM\", StringComparison.OrdinalIgnoreCase)
        && parentId.Contains($"&{bluetoothAddress:X12}_", StringComparison.OrdinalIgnoreCase);

    private static string[] SplitList(char[] buffer) =>
        new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries);
}
