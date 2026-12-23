using System.Numerics;

namespace HeadFocus;

/// <summary>
/// Amostra de um fone. Eixos da cabeça: X = orelha direita, Y = nariz, Z = topo.
/// Se ReferenceId mudar, o fone trocou a referência e é preciso recentralizar.
/// </summary>
public readonly record struct HeadSample(Quaternion Orientation, Vector3? AngularVelocity, int ReferenceId);

/// <summary>Fonte de movimento da cabeça. Cada família de fones (Sony, AirPods...) implementa a sua.</summary>
public interface IHeadSource
{
    /// <summary>Identifica este aparelho, mesmo entre dois do mesmo modelo.</summary>
    string Id { get; }

    string Name { get; }

    /// <summary>Sensores e controles que o aparelho declara ter.</summary>
    IReadOnlyList<string> Sensors { get; }

    IAsyncEnumerable<HeadSample> ReadAsync(CancellationToken cancellation);
}
