namespace HeadFocus;

public enum Zone { Left, Center, Right }

/// <summary>Ângulos, em graus a partir do centro, em que a pessoa olha para cada lado da tela.</summary>
public sealed record Calibration(float LeftYaw, float RightYaw)
{
    private const float MinAngle = 6, MaxAngle = 90;

    public bool IsValid() => LeftYaw is <= -MinAngle and >= -MaxAngle && RightYaw is >= MinAngle and <= MaxAngle;

    /// <summary>Zona do ângulo. A fronteira se afasta da zona atual para a cabeça parada nela não oscilar.</summary>
    public Zone ZoneAt(float yaw, Zone current)
    {
        const float slack = 0.1f;
        var left = LeftYaw * (current == Zone.Left ? 0.5f - slack : 0.5f + slack);
        var right = RightYaw * (current == Zone.Right ? 0.5f - slack : 0.5f + slack);
        return yaw < left ? Zone.Left : yaw > right ? Zone.Right : Zone.Center;
    }
}

/// <summary>Só troca de zona depois que a cabeça permanece nela.</summary>
public sealed class ZoneTracker(Calibration calibration)
{
    private static readonly TimeSpan Dwell = TimeSpan.FromMilliseconds(300);
    private Zone? _candidate;
    private TimeSpan _since;

    public Zone Current { get; private set; } = Zone.Center;

    public Zone Update(HeadPose pose, TimeSpan now)
    {
        // Ninguém olha para a tela assim: a pessoa está tirando o fone ou se abaixou.
        var plausible = MathF.Abs(pose.Pitch) < 50 && MathF.Abs(pose.Roll) < 45 && MathF.Abs(pose.Yaw) < 110;
        var zone = calibration.ZoneAt(pose.Yaw, Current);
        if (!plausible || zone == Current)
        {
            _candidate = null;
        }
        else if (zone != _candidate)
        {
            (_candidate, _since) = (zone, now);
        }
        else if (now - _since >= Dwell)
        {
            (Current, _candidate) = (zone, null);
        }
        return Current;
    }
}
