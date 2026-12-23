using System.ComponentModel;
using System.Runtime.InteropServices;

namespace HeadFocus;

/// <summary>
/// Às vezes o Windows pareia o fone mas não cria o nó do sensor. Desligar e religar só o
/// serviço HID daquele fone faz o Windows criá-lo de novo. Exige administrador.
/// </summary>
internal static class BluetoothRepair
{
    private static Guid _hidService = new("00001124-0000-1000-8000-00805F9B34FB");

    [StructLayout(LayoutKind.Sequential)]
    private struct SearchParams
    {
        public int Size;
        public int ReturnAuthenticated, ReturnRemembered, ReturnUnknown, ReturnConnected, IssueInquiry;
        public byte TimeoutMultiplier;
        public nint Radio;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct DeviceInfo
    {
        public int Size;
        public ulong Address;
        public uint ClassOfDevice;
        public int Connected, Remembered, Authenticated;
        public long LastSeen1, LastSeen2, LastUsed1, LastUsed2; // dois SYSTEMTIME, não usados
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string Name;
    }

    [DllImport("bthprops.cpl", SetLastError = true)]
    private static extern nint BluetoothFindFirstDevice(ref SearchParams search, ref DeviceInfo device);
    [DllImport("bthprops.cpl")] private static extern int BluetoothFindNextDevice(nint find, ref DeviceInfo device);
    [DllImport("bthprops.cpl")] private static extern int BluetoothFindDeviceClose(nint find);
    [DllImport("bthprops.cpl")]
    private static extern int BluetoothSetServiceState(nint radio, ref DeviceInfo device, ref Guid service, int flags);

    /// <summary>Fones e outros aparelhos Bluetooth pareados e conectados agora.</summary>
    public static List<DeviceInfo> ConnectedDevices()
    {
        var search = new SearchParams { Size = Marshal.SizeOf<SearchParams>(), ReturnConnected = 1 };
        var devices = new List<DeviceInfo>();
        var device = NewInfo();
        var find = BluetoothFindFirstDevice(ref search, ref device);
        if (find == 0) return devices;
        do
        {
            if (device.Connected != 0) devices.Add(device);
            device = NewInfo();
        } while (BluetoothFindNextDevice(find, ref device) != 0);
        BluetoothFindDeviceClose(find);
        return devices;
    }

    public static void RestartHidService(DeviceInfo device)
    {
        const int invalidParameter = 87; // o serviço já estava no estado pedido
        var result = BluetoothSetServiceState(0, ref device, ref _hidService, 0);
        if (result != 0 && result != invalidParameter) throw new Win32Exception(result);
        Thread.Sleep(1500);
        result = BluetoothSetServiceState(0, ref device, ref _hidService, 1);
        if (result != 0) throw new Win32Exception(result);
    }

    private static DeviceInfo NewInfo() => new() { Size = Marshal.SizeOf<DeviceInfo>(), Name = "" };
}
