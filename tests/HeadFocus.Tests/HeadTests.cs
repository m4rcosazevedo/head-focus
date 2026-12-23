using System.Numerics;
using System.Runtime.InteropServices;
using HeadFocus;
using Xunit;

public class HeadTests
{
    private const float Deg = MathF.PI / 180f;

    // Regra da mão direita: girar +Z leva o nariz para a esquerda.
    [Theory]
    [InlineData(0, 0, -30, 30, 0, 0)]  // direita
    [InlineData(0, 0, 30, -30, 0, 0)]  // esquerda
    [InlineData(20, 0, 0, 0, 20, 0)]   // cima
    [InlineData(0, 15, 0, 0, 0, 15)]   // orelha direita para baixo
    public void Pose_has_the_documented_signs(float x, float y, float z, float yaw, float pitch, float roll)
    {
        var turn = HeadPose.FromRotationVector(new Vector3(x, y, z) * Deg);
        // O centro não pode influenciar: a referência do fone é arbitrária.
        var center = HeadPose.FromRotationVector(new Vector3(0, 0, 100) * Deg);

        var pose = HeadPose.Relative(center, center * turn);

        Assert.Equal(yaw, pose.Yaw, 0.01f);
        Assert.Equal(pitch, pose.Pitch, 0.01f);
        Assert.Equal(roll, pose.Roll, 0.01f);
    }

    [Fact]
    public void Rotation_report_is_scaled_to_radians()
    {
        var caps = new Hid.ValueCaps
        {
            LogicalMin = -32767, LogicalMax = 32767,
            PhysicalMin = -314159265, PhysicalMax = 314159265, UnitsExp = 0x8,
        };

        var vector = AndroidHeadTracker.DecodeVector([0xFF, 0x7F, 0x01, 0x80, 0x00, 0x00], caps);

        Assert.Equal(MathF.PI, vector.X, 0.0001f);
        Assert.Equal(-MathF.PI, vector.Y, 0.0001f);
        Assert.Equal(0f, vector.Z, 0.0001f);
    }

    [Fact]
    public void Native_structs_match_the_windows_sdk_sizes()
    {
        Assert.Equal(64, Marshal.SizeOf<Hid.Caps>());
        Assert.Equal(72, Marshal.SizeOf<Hid.ValueCaps>());
        Assert.Equal(72, Marshal.SizeOf<Hid.ButtonCaps>());
        Assert.Equal(560, Marshal.SizeOf<BluetoothRepair.DeviceInfo>());
    }

    // IDs no formato visto no Windows, com endereços fictícios.
    [Theory]
    [InlineData(@"BTHENUM\{00001124}_VID&0002054C_PID&0DF0\9&53131D9&0&0A1B2C3D4E5F_C00000000", true)]
    [InlineData(@"BTHENUM\{00001124}_VID&0002057E_PID&2007\9&53131D9&0&0A1B2C3D4E60_C00000000", false)]
    [InlineData(@"USB\VID_054C&PID_0DF0\9&0&0A1B2C3D4E5F_C00000000", false)]
    public void Driver_swap_only_targets_the_chosen_headset(string parentId, bool expected) =>
        Assert.Equal(expected, SensorDriver.BelongsTo(parentId, 0x0A1B2C3D4E5F));
}
