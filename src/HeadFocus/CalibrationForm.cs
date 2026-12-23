using System.Numerics;

namespace HeadFocus;

/// <summary>Mostra um alvo no meio de cada zona e mede o ângulo da cabeça em cada um.</summary>
internal sealed class CalibrationForm : Form
{
    private static readonly (string Text, int Sixths)[] Steps =
        [("Olhe para cá, no centro", 3), ("Agora olhe para cá, à esquerda", 1), ("Por fim, olhe para cá, à direita", 5)];

    private readonly Label _title = new()
    {
        Dock = DockStyle.Top, Height = 64, Font = new Font("Segoe UI Semibold", 15), TextAlign = ContentAlignment.MiddleCenter,
        BackColor = SystemInformation.HighContrast ? SystemColors.Highlight : InfoForm.Brand,
        ForeColor = SystemInformation.HighContrast ? SystemColors.HighlightText : Color.White,
    };
    private readonly Label _hint = new() { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10), TextAlign = ContentAlignment.MiddleCenter, Padding = new Padding(16, 0, 16, 0) };
    private readonly Button _next = new() { Dock = DockStyle.Bottom, Height = 44, Text = "Confirmar (Espaço)", FlatStyle = FlatStyle.System };
    private readonly Queue<Quaternion> _samples = new();
    private int _step;
    private float _left;

    public Quaternion Center { get; private set; }
    public Calibration? Result { get; private set; }

    public CalibrationForm()
    {
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(440, 200);
        BackColor = SystemColors.Window;
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        var cancel = new Button { DialogResult = DialogResult.Cancel, Size = Size.Empty, TabStop = false };
        CancelButton = cancel;
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(16, 0, 16, 16), Controls = { _next } };
        Controls.AddRange([_hint, _title, footer, cancel]);
        _next.Click += (_, _) => Confirm();
        Load += (_, _) => Restart();
        Shown += (_, _) => { Activate(); _next.Focus(); };
    }

    public void Add(Quaternion orientation)
    {
        _samples.Enqueue(orientation);
        if (_samples.Count > 8) _samples.Dequeue(); // cerca de 0,3 s
        _next.Enabled = _samples.Count == 8;
        if (_next.Enabled && !_next.Focused) _next.Focus();
    }

    /// <summary>Recomeça: o fone saiu ou mudou a referência, e as medidas anteriores perderam o sentido.</summary>
    public void Restart(string hint = "Vire a cabeça como faria trabalhando e fique parado um instante. Esc cancela.")
    {
        _samples.Clear();
        _next.Enabled = false;
        _hint.Text = hint;
        Show(0);
    }

    private void Show(int step)
    {
        _step = step;
        Text = $"Calibrar o HeadFocus ({step + 1} de {Steps.Length})";
        _title.Text = Steps[step].Text;
        var screen = Screen.PrimaryScreen!.Bounds;
        Location = new Point(screen.Left + screen.Width * Steps[step].Sixths / 6 - Width / 2, screen.Top + (screen.Height - Height) / 2);
    }

    private void Confirm()
    {
        if (_step == 0)
        {
            Center = _samples.Last();
            Show(1);
            return;
        }
        var yaw = _samples.Average(s => HeadPose.Relative(Center, s).Yaw);
        if (_step == 1)
        {
            _left = yaw;
            Show(2);
            return;
        }
        var result = new Calibration(_left, yaw);
        if (!result.IsValid())
        {
            Restart($"Medi {_left:0}° à esquerda e {yaw:0}° à direita. Preciso de pelo menos 6° para cada lado: vire um pouco mais a cabeça.");
            return;
        }
        Result = result;
        DialogResult = DialogResult.OK;
        Close();
    }
}
