using System.Runtime.InteropServices;
using System.Text;

namespace HeadFocus;

/// <summary>Janelas do Windows e o que a pessoa está fazendo. Não lê títulos nem teclas.</summary>
internal sealed class Desktop
{
    private const int Style = -16, ExStyle = -20;
    private const long Caption = 0x00C00000, ToolWindow = 0x80, AppWindow = 0x40000, NoActivate = 0x08000000;
    private const uint OwnerWindow = 4;
    private const int ExtendedFrameBounds = 9, Cloaked = 14;

    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct LastInput { public int Size; public uint Tick; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseInput // INPUT com o membro MOUSEINPUT, o maior da união
    {
        public uint Type, Padding; // a união começa alinhada em 8 bytes
        public int X, Y;
        public uint Data, Flags, Time;
        public nint ExtraInfo;
    }

    private delegate bool EnumProc(nint window, nint parameter);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc callback, nint parameter);
    [DllImport("user32.dll")] private static extern bool IsWindow(nint window);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint window);
    [DllImport("user32.dll")] private static extern bool IsHungAppWindow(nint window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextLengthW(nint window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassNameW(nint window, StringBuilder name, int size);
    [DllImport("user32.dll")] private static extern nint GetWindowLongPtrW(nint window, int index);
    [DllImport("user32.dll")] private static extern nint GetWindow(nint window, uint command);
    [DllImport("user32.dll")] private static extern nint GetLastActivePopup(nint window);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint window);
    [DllImport("user32.dll")] private static extern uint SendInput(uint count, ref MouseInput input, int size);
    [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref LastInput info);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint window, int attribute, out Rect value, int size);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint window, int attribute, out int value, int size);

    private static readonly TimeSpan TypingPause = TimeSpan.FromSeconds(1), OwnInputDelay = TimeSpan.FromMilliseconds(100);
    private readonly List<nint> _recent = [];
    private uint _lastTick;
    private Point _lastCursor;
    private TimeSpan _typingUntil, _ownInputUntil;

    /// <summary>Atualiza o que se sabe da pessoa. Chamar a cada leitura do fone.</summary>
    public (nint Foreground, bool Busy) Observe(TimeSpan now)
    {
        var foreground = GetForegroundWindow();
        if (foreground != 0 && (_recent.Count == 0 || _recent[0] != foreground))
        {
            _recent.RemoveAll(w => w == foreground || !IsWindow(w));
            _recent.Insert(0, foreground);
        }

        var input = new LastInput { Size = Marshal.SizeOf<LastInput>() };
        GetLastInputInfo(ref input);
        var cursor = Cursor.Position;
        // Houve entrada e o cursor não andou: tecla, clique ou rolagem.
        if (input.Tick != _lastTick && cursor == _lastCursor && now > _ownInputUntil) _typingUntil = now + TypingPause;
        (_lastTick, _lastCursor) = (input.Tick, cursor);

        // Sem janela em foco: tela bloqueada ou troca em andamento.
        var busy = foreground == 0 || now < _typingUntil || MouseDown() || IsFullScreen(foreground);
        return (foreground, busy);
    }

    /// <summary>Foca a janela usada por último na zona. Não faz nada se ela já está em foco ou se não há janela.</summary>
    public void Focus(Zone zone, TimeSpan now)
    {
        if (FocusRules.Pick(zone, Windows(), Screen.PrimaryScreen!.Bounds, _recent) is not { } window) return;
        // Com um diálogo aberto, quem recebe o foco é o diálogo.
        var target = GetLastActivePopup(window) is var popup && popup != 0 && IsWindowVisible(popup) ? popup : window;
        if (target == GetForegroundWindow()) return;
        _ownInputUntil = now + OwnInputDelay;
        Activate(target);
    }

    internal static bool Activate(nint window)
    {
        // O Windows só deixa mudar o foco quem gerou a última entrada: um evento vazio de mouse, que não move nada.
        var nothing = new MouseInput();
        SendInput(1, ref nothing, Marshal.SizeOf<MouseInput>());
        return SetForegroundWindow(window);
    }

    private static List<(nint, Rectangle)> Windows()
    {
        var windows = new List<(nint, Rectangle)>();
        EnumWindows((window, _) =>
        {
            if (IsCandidate(window) && Bounds(window) is { } bounds) windows.Add((window, bounds));
            return true;
        }, 0);
        return windows;
    }

    /// <summary>As mesmas janelas que aparecem no Alt+Tab, menos as minimizadas e as travadas.</summary>
    private static bool IsCandidate(nint window)
    {
        if (!IsWindowVisible(window) || IsIconic(window) || GetWindowTextLengthW(window) == 0) return false;
        var style = (long)GetWindowLongPtrW(window, ExStyle);
        if ((style & (ToolWindow | NoActivate)) != 0) return false;
        if (GetWindow(window, OwnerWindow) != 0 && (style & AppWindow) == 0) return false;
        if (DwmGetWindowAttribute(window, Cloaked, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return false;
        return !IsShell(window) && !IsHungAppWindow(window);
    }

    private static bool IsShell(nint window)
    {
        var name = new StringBuilder(64);
        GetClassNameW(window, name, name.Capacity);
        return name.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd";
    }

    private static Rectangle? Bounds(nint window) =>
        DwmGetWindowAttribute(window, ExtendedFrameBounds, out Rect r, Marshal.SizeOf<Rect>()) == 0
            ? Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom)
            : null;

    private static bool IsFullScreen(nint window) =>
        ((long)GetWindowLongPtrW(window, Style) & Caption) != Caption
        && Bounds(window) is { } bounds && bounds.Contains(Screen.PrimaryScreen!.Bounds) && !IsShell(window);

    private static bool MouseDown() =>
        GetAsyncKeyState(0x01) < 0 || GetAsyncKeyState(0x02) < 0 || GetAsyncKeyState(0x04) < 0;
}
