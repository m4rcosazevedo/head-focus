using System.Numerics;

namespace HeadFocus;

/// <summary>Ângulos em graus. Yaw + = direita, Pitch + = para cima, Roll + = inclinada para a direita.</summary>
public readonly record struct HeadPose(float Yaw, float Pitch, float Roll)
{
    /// <summary>Ângulos da cabeça em relação à posição que foi definida como centro.</summary>
    public static HeadPose Relative(Quaternion center, Quaternion current)
    {
        var turn = Quaternion.Conjugate(center) * current;
        var nose = Vector3.Transform(Vector3.UnitY, turn);
        var rightEar = Vector3.Transform(Vector3.UnitX, turn);
        return new(
            Degrees(MathF.Atan2(nose.X, nose.Y)),
            Degrees(MathF.Asin(Math.Clamp(nose.Z, -1f, 1f))),
            Degrees(-MathF.Asin(Math.Clamp(rightEar.Z, -1f, 1f))));
    }

    /// <summary>Converte vetor de rotação (eixo × ângulo em radianos) em quaternion.</summary>
    public static Quaternion FromRotationVector(Vector3 vector)
    {
        var angle = vector.Length();
        return angle < 1e-6f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(vector / angle, angle);
    }

    private static float Degrees(float radians) => radians * 180f / MathF.PI;
}
