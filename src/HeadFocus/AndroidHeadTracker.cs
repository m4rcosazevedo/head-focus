using System.Buffers.Binary;
using System.ComponentModel;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace HeadFocus;

/// <summary>
/// Fones que seguem o protocolo aberto "Android Head Tracker" sobre HID (Sony WH-1000XM5 e outros).
/// https://source.android.com/docs/core/interaction/sensors/head-tracker-hid-protocol
/// </summary>
public sealed class AndroidHeadTracker : IHeadSource, IDisposable
{
    private const ushort SensorPage = 0x20, OtherCustom = 0xE1;
    private const ushort ReportInterval = 0x030E;
    private const ushort NoEvents = 0x0840, AllEvents = 0x0841, PowerFull = 0x0851, PowerOff = 0x0855;
    private const ushort TransportAcl = 0xF800; // só existe na versão 2 do protocolo
    private const ushort Rotation = 0x0544, AngularVelocity = 0x0545, ReferenceCounter = 0x0546;
    private static readonly byte[] Marker = "#AndroidHeadTracker#"u8.ToArray();

    private readonly SafeFileHandle _handle;
    private readonly nint _preparsed;
    private readonly Hid.Caps _caps;
    private readonly Hid.ValueCaps[] _inputs, _features;
    private readonly Hid.ButtonCaps[] _selectors;

    public string Id { get; }
    public string Name { get; }

    public IReadOnlyList<string> Sensors =>
    [
        .. _inputs.Select(c => $"{SensorName(c)} ({c.ReportCount} x {c.BitSize} bits)"),
        .. _features.Where(c => c.Usage == ReportInterval).Select(c =>
            $"Intervalo entre leituras: {c.PhysicalMin * UnitScale(c.UnitsExp) * 1000:0.#} a {c.PhysicalMax * UnitScale(c.UnitsExp) * 1000:0.#} ms"),
    ];

    private AndroidHeadTracker(SafeFileHandle handle, nint preparsed, Hid.Caps caps)
    {
        _handle = handle;
        _preparsed = preparsed;
        _caps = caps;
        _inputs = Hid.GetValueCaps(Hid.ReportType.Input, preparsed, caps.NumberInputValueCaps);
        _features = Hid.GetValueCaps(Hid.ReportType.Feature, preparsed, caps.NumberFeatureValueCaps);
        _selectors = Hid.GetButtonCaps(Hid.ReportType.Feature, preparsed, caps.NumberFeatureButtonCaps);
        // Em Bluetooth o número de série é o endereço do fone. O XM5 não informa o nome por HID,
        // então ele vem do pareamento.
        Id = ReadString(Hid.HidD_GetSerialNumberString).ToUpperInvariant();
        var product = ReadString(Hid.HidD_GetProductString);
        Name = Headset.ConnectedAudio().Find(h => h.Id == Id)?.Name
            ?? (product.Length > 0 ? product : "Fone com sensor de cabeça");
    }

    private string ReadString(Func<SafeFileHandle, byte[], int, byte> read)
    {
        var buffer = new byte[256];
        return read(_handle, buffer, buffer.Length) != 0 ? Encoding.Unicode.GetString(buffer).Split('\0')[0] : "";
    }

    /// <summary>Abre todos os sensores de cabeça conectados. Quem chama deve descartá-los.</summary>
    public static List<AndroidHeadTracker> Find()
    {
        var found = new List<AndroidHeadTracker>();
        foreach (var path in Hid.DevicePaths())
        {
            var handle = Hid.CreateFileW(path, Hid.GenericRead | Hid.GenericWrite, Hid.ShareReadWrite, 0,
                Hid.OpenExisting, Hid.FlagOverlapped, 0);
            if (handle.IsInvalid || Hid.HidD_GetPreparsedData(handle, out var preparsed) == 0)
            {
                handle.Dispose();
                continue;
            }
            if (Hid.HidP_GetCaps(preparsed, out var caps) == Hid.StatusSuccess
                && caps is { UsagePage: SensorPage, Usage: OtherCustom })
            {
                var tracker = new AndroidHeadTracker(handle, preparsed, caps);
                if (tracker.HasMarker())
                {
                    found.Add(tracker);
                    continue;
                }
                tracker.Dispose();
                continue;
            }
            Hid.HidD_FreePreparsedData(preparsed);
            handle.Dispose();
        }
        return found;
    }

    public async IAsyncEnumerable<HeadSample> ReadAsync([EnumeratorCancellation] CancellationToken cancellation)
    {
        Configure(PowerFull, AllEvents);
        using var stream = new FileStream(_handle, FileAccess.Read, bufferSize: 0, isAsync: true);
        try
        {
            var report = new byte[_caps.InputReportByteLength];
            while (true)
            {
                int read;
                try { read = await stream.ReadAsync(report, cancellation); }
                catch (OperationCanceledException) { break; }
                if (read == 0) break;
                if (Parse(report) is { } sample) yield return sample;
            }
        }
        finally
        {
            // Roda antes de o stream fechar o handle. Sem isso o sensor seguiria gastando bateria.
            try { Configure(PowerOff, NoEvents); }
            catch (Exception e) when (e is Win32Exception or InvalidOperationException)
            {
                // O fone já saiu ou não declara o desligamento: nada a fazer.
            }
        }
    }

    private bool HasMarker()
    {
        var ids = _features.Select(c => c.ReportId).Concat(_selectors.Select(c => c.ReportId)).Distinct();
        foreach (var id in ids)
        {
            var report = NewFeatureReport(id);
            if (Hid.HidD_GetFeature(_handle, report, report.Length) != 0 && report.AsSpan().IndexOf(Marker) >= 0)
                return true;
        }
        return false;
    }

    private void Configure(ushort power, ushort reporting)
    {
        // Os campos podem dividir o mesmo report: monta todos e envia cada report uma única vez.
        var reports = new Dictionary<byte, byte[]>();
        byte[] ReportFor(byte id) => reports.TryGetValue(id, out var r) ? r : reports[id] = NewFeatureReport(id);

        foreach (var c in _features.Where(c => c.UsagePage == SensorPage && c.Usage == ReportInterval))
        {
            var report = ReportFor(c.ReportId);
            // O protocolo pede de 10 a 20 ms; o XM5 só chega a 40 ms, então usa o mais rápido que ele aceitar.
            var interval = Math.Clamp((int)Math.Round(0.010 / UnitScale(c.UnitsExp)), c.PhysicalMin, c.PhysicalMax);
            Check(Hid.HidP_SetScaledUsageValue(Hid.ReportType.Feature, SensorPage, c.LinkCollection, ReportInterval,
                interval, _preparsed, report, (uint)report.Length), "intervalo");
        }

        foreach (var wanted in new[] { TransportAcl, power, reporting })
        {
            var index = Array.FindIndex(_selectors, s => s.UsagePage == SensorPage && s.Contains(wanted));
            if (index < 0)
            {
                if (wanted == TransportAcl) continue;
                throw new InvalidOperationException($"O fone não declara o controle 0x{wanted:X4}.");
            }
            var report = ReportFor(_selectors[index].ReportId);
            var usage = wanted;
            uint count = 1;
            Check(Hid.HidP_SetUsages(Hid.ReportType.Feature, SensorPage, _selectors[index].LinkCollection, ref usage,
                ref count, _preparsed, report, (uint)report.Length), $"controle 0x{wanted:X4}");
        }

        foreach (var report in reports.Values)
            if (Hid.HidD_SetFeature(_handle, report, report.Length) == 0)
                throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    private HeadSample? Parse(byte[] report)
    {
        Vector3? rotation = null, gyro = null;
        uint reference = 0;
        foreach (var c in _inputs)
        {
            if (c.UsagePage != SensorPage || (c.ReportId != 0 && c.ReportId != report[0])) continue;
            if (c.Usage == Rotation) rotation = ReadVector(c, report);
            else if (c.Usage == AngularVelocity) gyro = ReadVector(c, report);
            else if (c.Usage == ReferenceCounter)
                Hid.HidP_GetUsageValue(Hid.ReportType.Input, SensorPage, c.LinkCollection, c.Usage, out reference,
                    _preparsed, report, (uint)report.Length);
        }
        return rotation is { } r ? new(HeadPose.FromRotationVector(r), gyro, (int)reference) : null;
    }

    private Vector3? ReadVector(Hid.ValueCaps c, byte[] report)
    {
        // shortcut: só eixos de 16 bits, como no XM5; ampliar se surgir um fone com outro tamanho.
        if (c is not { BitSize: 16, ReportCount: 3 })
            throw new NotSupportedException($"Formato de sensor não suportado: {c.ReportCount} x {c.BitSize} bits.");
        var raw = new byte[6];
        return Hid.HidP_GetUsageValueArray(Hid.ReportType.Input, SensorPage, c.LinkCollection, c.Usage, raw, 6,
            _preparsed, report, (uint)report.Length) == Hid.StatusSuccess
            ? DecodeVector(raw, c)
            : null;
    }

    internal static Vector3 DecodeVector(ReadOnlySpan<byte> raw, Hid.ValueCaps c) =>
        new(Scale(raw, c), Scale(raw[2..], c), Scale(raw[4..], c));

    private static float Scale(ReadOnlySpan<byte> raw, Hid.ValueCaps c)
    {
        double value = BinaryPrimitives.ReadInt16LittleEndian(raw);
        // Pela norma HID, faixa física zerada significa "igual à lógica".
        if (c.PhysicalMin != 0 || c.PhysicalMax != 0)
            value = c.PhysicalMin + (value - c.LogicalMin) * ((double)c.PhysicalMax - c.PhysicalMin)
                / ((double)c.LogicalMax - c.LogicalMin);
        return (float)(value * UnitScale(c.UnitsExp));
    }

    /// <summary>O expoente HID é um número de 4 bits com sinal: 0xF = -1, 0x8 = -8.</summary>
    internal static double UnitScale(uint unitsExp)
    {
        var exponent = (int)(unitsExp & 0xF);
        return Math.Pow(10, exponent > 7 ? exponent - 16 : exponent);
    }

    private static string SensorName(Hid.ValueCaps c) => c.Usage switch
    {
        Rotation => "Orientação da cabeça",
        AngularVelocity => "Giroscópio (velocidade de giro)",
        ReferenceCounter => "Contador de troca de referência",
        _ => $"Desconhecido 0x{c.UsagePage:X2}:0x{c.Usage:X4}",
    };

    private byte[] NewFeatureReport(byte id)
    {
        var report = new byte[_caps.FeatureReportByteLength];
        report[0] = id;
        return report;
    }

    private static void Check(int status, string what)
    {
        if (status != Hid.StatusSuccess)
            throw new InvalidOperationException($"Não foi possível configurar {what} (HID 0x{status:X8}).");
    }

    public void Dispose()
    {
        if (!_handle.IsClosed) _handle.Dispose();
        Hid.HidD_FreePreparsedData(_preparsed);
    }
}
