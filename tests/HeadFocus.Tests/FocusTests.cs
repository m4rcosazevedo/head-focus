using System.Drawing;
using System.Runtime.InteropServices;
using HeadFocus;
using Xunit;

public class FocusTests
{
    private static readonly Calibration Angles = new(-20, 30);
    private static readonly Rectangle ScreenBounds = new(0, 0, 3440, 1440);

    private static HeadPose Yaw(float yaw) => new(yaw, 0, 0);
    private static TimeSpan Ms(int ms) => TimeSpan.FromMilliseconds(ms);

    [Theory]
    [InlineData(-20, 20, true)]
    [InlineData(-3, 20, false)]    // esquerda perto demais do centro
    [InlineData(20, -20, false)]   // lados trocados
    [InlineData(float.NaN, 20, false)]
    public void Calibration_rejects_unusable_angles(float left, float right, bool valid) =>
        Assert.Equal(valid, new Calibration(left, right).IsValid());

    [Fact]
    public void Zone_edges_have_slack_in_both_directions()
    {
        // Fronteira direita em 15°, com 3° de folga para cada lado.
        Assert.Equal(Zone.Center, Angles.ZoneAt(17, Zone.Center));
        Assert.Equal(Zone.Right, Angles.ZoneAt(19, Zone.Center));
        Assert.Equal(Zone.Right, Angles.ZoneAt(13, Zone.Right));
        Assert.Equal(Zone.Center, Angles.ZoneAt(11, Zone.Right));
        Assert.Equal(Zone.Left, Angles.ZoneAt(-13, Zone.Center));
    }

    [Fact]
    public void Zone_changes_only_after_the_head_stays_there()
    {
        var zones = new ZoneTracker(Angles);
        Assert.Equal(Zone.Center, zones.Update(Yaw(28), Ms(0)));
        Assert.Equal(Zone.Center, zones.Update(Yaw(28), Ms(280)));
        Assert.Equal(Zone.Center, zones.Update(Yaw(0), Ms(290)));  // foi só uma olhada
        Assert.Equal(Zone.Center, zones.Update(Yaw(28), Ms(320)));
        Assert.Equal(Zone.Center, zones.Update(Yaw(28), Ms(600)));
        Assert.Equal(Zone.Right, zones.Update(Yaw(28), Ms(620)));
    }

    [Fact]
    public void Taking_the_headset_off_does_not_change_zone()
    {
        var zones = new ZoneTracker(Angles);
        for (var t = 0; t < 2000; t += 40)
            Assert.Equal(Zone.Center, zones.Update(new HeadPose(40, -70, 0), Ms(t)));
    }

    [Fact]
    public void Focus_moves_once_per_zone_change()
    {
        var rules = new FocusRules();
        Assert.Null(rules.Step(Zone.Center, false, 1));
        Assert.Equal(Zone.Right, rules.Step(Zone.Right, false, 1));
        // A pessoa clica em outra janela sem mexer a cabeça: a escolha fica.
        Assert.Null(rules.Step(Zone.Right, false, 2));
    }

    [Fact]
    public void Focus_waits_while_busy_and_follows_the_current_zone()
    {
        var rules = new FocusRules();
        Assert.Null(rules.Step(Zone.Right, true, 1));
        Assert.Equal(Zone.Right, rules.Step(Zone.Right, false, 1));
        Assert.Null(rules.Step(Zone.Left, true, 1));
        Assert.Null(rules.Step(Zone.Right, true, 1)); // voltou antes de poder trocar
        Assert.Null(rules.Step(Zone.Right, false, 1));
    }

    [Fact]
    public void User_choice_cancels_a_waiting_change()
    {
        var rules = new FocusRules();
        Assert.Null(rules.Step(Zone.Right, true, 1));
        Assert.Null(rules.Step(Zone.Right, true, 2));
        Assert.Null(rules.Step(Zone.Right, false, 2));
    }

    [Fact]
    public void Picks_the_last_used_window_of_the_zone()
    {
        (nint, Rectangle)[] windows =
        [
            (1, new(1500, 100, 500, 500)),  // centro
            (2, new(100, 100, 900, 900)),   // esquerda, por cima
            (3, new(-300, 200, 1200, 900)), // esquerda, por baixo, saindo da tela
            (4, new(100, -44, 340, 44)),    // escondida acima da tela
        ];
        Assert.Equal((nint)2, FocusRules.Pick(Zone.Left, windows, ScreenBounds, []));
        Assert.Equal((nint)3, FocusRules.Pick(Zone.Left, windows, ScreenBounds, [1, 3, 2]));
        Assert.Null(FocusRules.Pick(Zone.Right, windows, ScreenBounds, [1, 3, 2]));
    }

    [Fact]
    public void A_maximized_window_belongs_to_the_center() =>
        Assert.Equal(Zone.Center, FocusRules.ZoneOf(new(-8, -8, 3456, 1408), ScreenBounds));

    [Fact]
    public void Mouse_input_matches_the_windows_sdk_size() => Assert.Equal(40, Marshal.SizeOf<Desktop.MouseInput>());
}
