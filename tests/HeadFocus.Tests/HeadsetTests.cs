using HeadFocus;
using Xunit;

public class HeadsetTests
{
    private static readonly Headset Sony = new("AABBCCDDEEFF", "WH-1000XM5"), Beats = new("112233445566", "Beats");

    [Fact]
    public void About_cover_is_embedded() =>
        Assert.Contains(AboutForm.CoverResource, typeof(AboutForm).Assembly.GetManifestResourceNames());

    [Fact]
    public void Headset_with_sensor_is_listed_once_and_first() =>
        Assert.Equal([(Sony, true), (Beats, false)], Headset.Merge([Sony], [Beats, Sony]));

    [Fact]
    public void Identical_models_are_told_apart_by_address()
    {
        var other = Sony with { Id = "001122334455" };
        Assert.Equal([(Sony, true), (other, false)], Headset.Merge([Sony], [Sony, other]));
    }

    [Fact]
    public void Label_is_safe_for_menus()
    {
        Assert.Equal("Fone R&&B", new Headset("1", "Fone R&B").Label);
        Assert.Equal(41, new Headset("1", new string('x', 200)).Label.Length);
    }

    [Fact]
    public void Choice_survives_a_restart_and_a_broken_file_means_automatic()
    {
        var folder = Directory.CreateTempSubdirectory("headfocus-test");
        try
        {
            var file = Path.Combine(folder.FullName, "new", "device.json");
            Assert.Null(Headset.Load(file));
            Headset.Save(file, Sony);
            Assert.Equal(Sony, Headset.Load(file));
            Headset.Save(file, null);
            Assert.Null(Headset.Load(file));
            foreach (var broken in new[] { "", "{", "{}", "[1]" })
            {
                File.WriteAllText(file, broken);
                Assert.Null(Headset.Load(file));
            }
        }
        finally { folder.Delete(recursive: true); }
    }
}
