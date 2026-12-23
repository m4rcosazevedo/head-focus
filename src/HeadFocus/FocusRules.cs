namespace HeadFocus;

/// <summary>Decide quando agir: uma vez por mudança de zona, e nunca por cima de uma escolha da pessoa.</summary>
public sealed class FocusRules
{
    private Zone _handled = Zone.Center;
    private nint? _foregroundWhenPending;

    /// <summary>Devolve a zona a focar agora, ou null.</summary>
    public Zone? Step(Zone zone, bool busy, nint foreground)
    {
        if (zone == _handled)
        {
            _foregroundWhenPending = null;
            return null;
        }
        _foregroundWhenPending ??= foreground;
        // Enquanto a troca esperava, a pessoa escolheu outra janela: vale a escolha dela.
        var chosenByUser = _foregroundWhenPending != foreground;
        if (busy && !chosenByUser) return null;
        Skip(zone);
        return chosenByUser ? null : zone;
    }

    /// <summary>Considera a zona atendida, sem trocar o foco.</summary>
    public void Skip(Zone zone) => (_handled, _foregroundWhenPending) = (zone, null);

    /// <summary>
    /// Janela usada por último na zona. <paramref name="windows"/> vem na ordem de empilhamento e
    /// <paramref name="recent"/> traz as janelas já vistas em foco, da mais recente para a mais antiga.
    /// </summary>
    public static nint? Pick(Zone zone, IEnumerable<(nint Handle, Rectangle Bounds)> windows, Rectangle screen,
        List<nint> recent)
    {
        var inZone = windows.Where(w => ZoneOf(w.Bounds, screen) == zone).Select(w => w.Handle).ToList();
        foreach (var handle in recent)
            if (inZone.Contains(handle)) return handle;
        return inZone.Count > 0 ? inZone[0] : null;
    }

    internal static Zone? ZoneOf(Rectangle bounds, Rectangle screen)
    {
        const int minVisible = 80; // menos que isso é uma aba escondida na borda, não uma janela
        var visible = Rectangle.Intersect(bounds, screen);
        if (visible.Width < minVisible || visible.Height < minVisible) return null;
        var center = visible.Left + visible.Width / 2 - screen.Left;
        return center * 3 < screen.Width ? Zone.Left : center * 3 < screen.Width * 2 ? Zone.Center : Zone.Right;
    }
}
