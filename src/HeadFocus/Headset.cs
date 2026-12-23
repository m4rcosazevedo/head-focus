using System.Text.Json;

namespace HeadFocus;

/// <summary>Um fone. Id é o endereço Bluetooth, que não muda ao parear de novo.</summary>
internal sealed record Headset(string Id, string Name)
{
    private const int MaxName = 40; // o texto da bandeja tem limite, e o nome vem do aparelho

    /// <summary>Nome curto e seguro para menus, onde "&amp;" viraria um atalho.</summary>
    public string Label => Shorten(Name).Replace("&", "&&");

    public static string Shorten(string name) => name.Length <= MaxName ? name : name[..MaxName] + "…";

    /// <summary>Fones de áudio Bluetooth conectados, tenham ou não o sensor. Nunca inclui mouse ou teclado.</summary>
    public static List<Headset> ConnectedAudio()
    {
        const uint audio = 0x04; // classe principal do aparelho Bluetooth
        return [.. BluetoothRepair.ConnectedDevices().Where(d => ((d.ClassOfDevice >> 8) & 0x1F) == audio)
            .Select(d => new Headset(d.Address.ToString("X12"), d.Name))];
    }

    /// <summary>Todos os fones conectados; os que têm sensor vêm primeiro.</summary>
    public static List<(Headset Headset, bool HasSensor)> Connected()
    {
        var trackers = AndroidHeadTracker.Find();
        trackers.ForEach(t => t.Dispose());
        return Merge([.. trackers.Select(t => new Headset(t.Id, t.Name))], ConnectedAudio());
    }

    internal static List<(Headset Headset, bool HasSensor)> Merge(List<Headset> withSensor, List<Headset> audio) =>
        [.. withSensor.Select(h => (h, true)), .. audio.Where(a => withSensor.All(h => h.Id != a.Id)).Select(h => (h, false))];

    /// <summary>Lê o fone escolhido. Null significa automático.</summary>
    public static Headset? Load(string file)
    {
        try
        {
            var saved = JsonSerializer.Deserialize<Headset>(File.ReadAllText(file));
            return saved is { Id.Length: > 0, Name: not null } ? saved : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null; // nunca escolheu, ou o arquivo se estragou
        }
    }

    public static void Save(string file, Headset? headset)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, JsonSerializer.Serialize(headset));
    }
}
