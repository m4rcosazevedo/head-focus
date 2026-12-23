using System.ComponentModel;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;

namespace HeadFocus;

/// <summary>Aplicativo da bandeja. Todo o estado vive na thread da interface; só a leitura do fone roda fora dela.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private const string RecenterKeys = "Ctrl+Alt+Home", PauseKeys = "Ctrl+Alt+End";
    private static readonly string ChoiceFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HeadFocus", "device.json");

    private readonly SynchronizationContext _ui;
    private readonly CancellationTokenSource _stop = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Desktop _desktop = new();
    private readonly NotifyIcon _tray = new() { Visible = true };
    private readonly ToolStripMenuItem _statusItem = new() { Enabled = false }, _pauseItem = new(), _repairItem = new() { Visible = false }, _devicesItem = new("Dispositivo");
    private readonly Dictionary<Color, Icon> _icons = [];
    private readonly HotKeys _hotKeys;
    private readonly Task _reading;

    // Lidos também pela thread de leitura.
    private volatile Headset? _choice = Headset.Load(ChoiceFile); // null = automático
    private volatile CancellationTokenSource _reopen = new();

    private Calibration? _calibration; // refeita a cada início, nunca salva
    private ZoneTracker? _zones;
    private FocusRules _rules = new();
    private CalibrationForm? _form;
    private string _headset = "";
    private HeadSample? _last;
    private Quaternion? _center;
    private bool _paused, _calibrationOffered;
    private string? _brokenHeadset;

    public TrayApp()
    {
        _ui = SynchronizationContext.Current!;
        _pauseItem.Click += (_, _) => TogglePause();
        _repairItem.Click += async (_, _) => await RepairAsync();
        var menu = new ContextMenuStrip();
        menu.Items.AddRange([_statusItem, new ToolStripSeparator(),
            new ToolStripMenuItem("Recentralizar", null, (_, _) => Recenter()) { ShortcutKeyDisplayString = RecenterKeys },
            _pauseItem, new ToolStripMenuItem("Calibrar...", null, (_, _) => Calibrate()), _devicesItem, _repairItem,
            new ToolStripSeparator(), new ToolStripMenuItem("Ajuda", null, (_, _) => Open<HelpForm>()),
            new ToolStripMenuItem("Sobre o HeadFocus", null, (_, _) => Open<AboutForm>()), new ToolStripMenuItem("Sair", null, async (_, _) => await QuitAsync())]);
        menu.Opening += async (_, _) => ShowDevices(await Task.Run(Headset.Connected));
        ShowDevices([]);
        _tray.ContextMenuStrip = menu;
        _pauseItem.ShortcutKeyDisplayString = PauseKeys;

        _hotKeys = new HotKeys((Keys.Home, Recenter), (Keys.End, TogglePause));
        if (!_hotKeys.AllRegistered)
            Notify($"Outro programa já usa {RecenterKeys} ou {PauseKeys}. Use o menu da bandeja.");
        Refresh();
        _reading = Task.Run(ReadLoopAsync);
    }

    private async Task ReadLoopAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            string? broken = null;
            // Nesta ordem: se a escolha mudar no meio, o token já cancelado refaz a volta.
            var reopen = _reopen.Token;
            var choice = _choice;
            using var cancel = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token, reopen);
            try
            {
                var trackers = AndroidHeadTracker.Find();
                using var tracker = trackers.Find(t => choice is null || t.Id == choice.Id);
                foreach (var other in trackers.Where(t => t != tracker)) other.Dispose();
                if (tracker is not null)
                {
                    using var silence = CancellationTokenSource.CreateLinkedTokenSource(cancel.Token);
                    silence.CancelAfter(TimeSpan.FromSeconds(10));
                    await foreach (var sample in tracker.ReadAsync(silence.Token))
                    {
                        silence.CancelAfter(TimeSpan.FromSeconds(3)); // fone calado: reabre
                        _ui.Post(_ => OnSample(sample, tracker.Name), null);
                    }
                }
                else
                {
                    broken = Headset.ConnectedAudio().Find(h => choice is null || h.Id == choice.Id)?.Name;
                }
            }
            catch (Exception e)
            {
                // Fone desligado no meio da leitura cai aqui; a próxima volta tenta de novo.
                Debug.WriteLine(e);
            }
            if (_stop.IsCancellationRequested) return;
            _ui.Post(_ => OnDisconnected(broken), null);
            try { await Task.Delay(TimeSpan.FromSeconds(4), cancel.Token); }
            catch (OperationCanceledException) { } // encerrando ou trocando de fone: o laço decide
        }
    }

    private void ShowDevices(List<(Headset Headset, bool HasSensor)> connected)
    {
        var items = _devicesItem.DropDownItems;
        items.Clear();
        items.Add(new ToolStripMenuItem("Automático (primeiro fone com sensor)", null, (_, _) => Choose(null)) { Checked = _choice is null });
        items.Add(new ToolStripSeparator());
        foreach (var (headset, hasSensor) in connected)
            items.Add(new ToolStripMenuItem(headset.Label + (hasSensor ? "" : " (sem sensor disponível)"), null, (_, _) => Choose(headset))
            { Enabled = hasSensor, Checked = headset.Id == _choice?.Id });
        if (_choice is { } choice && connected.All(c => c.Headset.Id != choice.Id))
            items.Add(new ToolStripMenuItem($"{choice.Label} (desconectado)") { Enabled = false, Checked = true });
        if (items.Count == 2) items.Add(new ToolStripMenuItem("Nenhum fone conectado") { Enabled = false });
    }

    private void Choose(Headset? headset)
    {
        if (_choice?.Id == headset?.Id) return;
        _choice = headset;
        var previous = _reopen;
        _reopen = new CancellationTokenSource();
        previous.Cancel();
        try { Headset.Save(ChoiceFile, headset); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Notify($"A escolha vale agora, mas não pôde ser salva: {e.Message}");
        }
        Refresh();
    }

    private static void Open<T>() where T : InfoForm, new()
    {
        var window = Application.OpenForms.OfType<T>().FirstOrDefault() ?? new T();
        window.Show();
        window.Activate();
    }

    private void OnSample(HeadSample sample, string headset)
    {
        var isNew = _last is null;
        var moved = _last is { } last && last.ReferenceId != sample.ReferenceId;
        _last = sample;
        if (isNew || moved)
        {
            _center = null;
            _brokenHeadset = null;
            _headset = Headset.Shorten(headset);
            _form?.Restart();
            Refresh();
            if (_calibration is not null && _form is null) Notify($"Olhe para o centro da tela e aperte {RecenterKeys}.");
        }
        if (_form is not null)
        {
            _form.Add(sample.Orientation);
            return;
        }
        if (_calibration is null)
        {
            if (_calibrationOffered) return;
            _calibrationOffered = true;
            Calibrate();
            return;
        }
        if (_center is not { } center || _zones is null) return;

        var now = _clock.Elapsed;
        var (foreground, busy) = _desktop.Observe(now);
        var zone = _zones.Update(HeadPose.Relative(center, sample.Orientation), now);
        if (_paused) _rules.Skip(zone);
        else if (_rules.Step(zone, busy, foreground) is { } target) _desktop.Focus(target, now);
    }

    private void OnDisconnected(string? broken)
    {
        if (_last is null && _brokenHeadset == broken) return;
        var newlyBroken = broken is not null && _brokenHeadset != broken;
        (_last, _center, _brokenHeadset) = (null, null, broken);
        _form?.Restart("Sem leitura do fone. Conecte-o para continuar. Esc cancela.");
        Refresh();
        if (newlyBroken) Notify($"{broken} está conectado, mas sem o sensor de cabeça. Se ele não voltar logo, use Reparar no menu.");
    }

    private void Recenter()
    {
        if (_form is not null) return;
        if (_last is not { } sample) Notify("O fone ainda não está enviando leituras.");
        else if (_calibration is null) Calibrate();
        else CenterOn(sample.Orientation);
    }

    private void CenterOn(Quaternion center)
    {
        _center = center;
        _zones = new ZoneTracker(_calibration!);
        _rules = new FocusRules();
        Refresh();
    }

    private void TogglePause()
    {
        _paused = !_paused;
        Refresh();
    }

    private void Calibrate()
    {
        if (_form is not null)
        {
            _form.Activate();
            return;
        }
        _form = new CalibrationForm();
        _form.FormClosed += (_, _) =>
        {
            var form = _form!;
            _form = null;
            if (form.Result is null) return;
            _calibration = form.Result;
            CenterOn(form.Center);
        };
        _form.Show();
    }

    private async Task RepairAsync()
    {
        if (_brokenHeadset is not { } name) return;
        _repairItem.Enabled = false;
        try
        {
            // ArgumentList escapa o nome, que vem do aparelho Bluetooth e não é confiável.
            var start = new ProcessStartInfo(Environment.ProcessPath!) { Verb = "runas", UseShellExecute = true, ArgumentList = { "repair", name } };
            using var process = Process.Start(start);
            if (process is null) return;
            await process.WaitForExitAsync();
            if (process.ExitCode != 0) Notify("O reparo não trouxe o sensor de volta. Desligue e ligue o fone e tente de novo.");
        }
        catch (Win32Exception)
        {
            Notify("O reparo precisa da permissão de administrador e não foi feito.");
        }
        finally
        {
            _repairItem.Enabled = true;
        }
    }

    private async Task QuitAsync()
    {
        _stop.Cancel();
        await _reading; // espera o sensor do fone ser desligado
        _form?.Close();
        foreach (var window in Application.OpenForms.OfType<InfoForm>().ToList()) window.Close();
        _hotKeys.DestroyHandle();
        _tray.Dispose();
        ExitThread();
    }

    private void Refresh()
    {
        var (text, color) = this switch
        {
            { _brokenHeadset: not null } => ("Fone sem o sensor de cabeça", Color.Firebrick),
            { _last: null } => (_choice is { } choice ? $"Procurando {Headset.Shorten(choice.Name)}" : "Procurando o fone", Color.Gray),
            { _paused: true } => ("Pausado", Color.Gray),
            { _calibration: null } => ("Falta calibrar", Color.Goldenrod),
            { _center: null } => ("Aguardando recentralizar", Color.Goldenrod),
            _ => ($"Ativo com {_headset}", InfoForm.Brand),
        };
        _statusItem.Text = text.Replace("&", "&&");
        _tray.Text = $"HeadFocus: {text}";
        _tray.Icon = _icons.TryGetValue(color, out var icon) ? icon : _icons[color] = Draw(color);
        _pauseItem.Text = _paused ? "Retomar" : "Pausar";
        _repairItem.Visible = _brokenHeadset is not null;
        _repairItem.Text = $"Reparar o sensor de {Headset.Shorten(_brokenHeadset ?? "").Replace("&", "&&")} (administrador)...";
    }

    private void Notify(string message) => _tray.ShowBalloonTip(5000, "HeadFocus", message, ToolTipIcon.Info);

    /// <summary>O desenho de assets/icon-small.svg com a cor do estado. A janela amarela só aparece quando o app está ativo.</summary>
    private static Icon Draw(Color color)
    {
        using var image = new Bitmap(32, 32);
        using var graphics = Graphics.FromImage(image);
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        graphics.ScaleTransform(32 / 256f, 32 / 256f);
        using var fill = new SolidBrush(color);
        using var band = new Pen(Color.White, 26);
        graphics.FillRoundedRectangle(fill, new Rectangle(0, 0, 256, 256), new Size(104, 104));
        graphics.DrawArc(band, 48, 44, 160, 160, 180, 180);
        graphics.FillRoundedRectangle(Brushes.White, new Rectangle(22, 124, 52, 90), new Size(36, 36));
        graphics.FillRoundedRectangle(Brushes.White, new Rectangle(182, 124, 52, 90), new Size(36, 36));
        if (color == InfoForm.Brand) graphics.FillRectangle(Brushes.Gold, 92, 112, 72, 88);
        return Icon.FromHandle(image.GetHicon());
    }

    /// <summary>Atalhos globais com Ctrl+Alt.</summary>
    private sealed class HotKeys : NativeWindow
    {
        private const int HotKeyMessage = 0x0312;
        private const uint ControlAltNoRepeat = 0x1 | 0x2 | 0x4000;
        private readonly Action[] _actions;

        public bool AllRegistered { get; } = true;

        [DllImport("user32.dll")] private static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

        public HotKeys(params (Keys Key, Action Action)[] keys)
        {
            CreateHandle(new CreateParams());
            _actions = [.. keys.Select(k => k.Action)];
            for (var id = 0; id < keys.Length; id++)
                AllRegistered &= RegisterHotKey(Handle, id, ControlAltNoRepeat, (uint)keys[id].Key);
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == HotKeyMessage) _actions[(int)message.WParam]();
            base.WndProc(ref message);
        }
    }
}
