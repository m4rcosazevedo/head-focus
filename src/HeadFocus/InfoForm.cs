using System.ComponentModel;
using System.Diagnostics;

namespace HeadFocus;

/// <summary>Janela de texto com botão Fechar, base da Ajuda e do Sobre.</summary>
internal abstract class InfoForm : Form
{
    protected const int TextWidth = 460;

    /// <summary>Azul-petróleo da marca, igual ao de assets/icon.svg.</summary>
    public static readonly Color Brand = Color.FromArgb(0x0E, 0x5A, 0x6B);

    protected InfoForm(string title, params Control[] content)
    {
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = title;
        Font = new Font("Segoe UI", 10);
        BackColor = SystemColors.Window;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);

        var page = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(24, 16, 24, 16),
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        var close = new Button
        {
            Text = "Fechar", AutoSize = true, Padding = new Padding(12, 4, 12, 4), Margin = new Padding(3, 16, 3, 3),
            Anchor = AnchorStyles.Right, FlatStyle = FlatStyle.System,
        };
        close.Click += (_, _) => Close();
        CancelButton = AcceptButton = close;
        page.Controls.AddRange([.. content, close]);
        Controls.Add(page);
        ActiveControl = close;
    }

    protected static Label Title(string text, float size = 11) => new()
    {
        Text = text, Font = new Font("Segoe UI Semibold", size), ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : Brand,
        AutoSize = true, Margin = new Padding(3, 12, 3, 2),
    };

    protected static Label Body(string text) => new()
    {
        Text = text, AutoSize = true, MaximumSize = new Size(TextWidth, 0), Margin = new Padding(3, 2, 3, 2),
    };

    protected static LinkLabel Link(string url)
    {
        var link = new LinkLabel { Text = url["https://".Length..], AutoSize = true, Margin = new Padding(3, 2, 3, 6) };
        if (!SystemInformation.HighContrast) link.LinkColor = Brand;
        link.LinkClicked += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose(); }
            catch (Win32Exception) { MessageBox.Show($"Não foi possível abrir o navegador. Endereço: {url}", "HeadFocus"); }
        };
        return link;
    }
}
