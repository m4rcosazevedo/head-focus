using System.ComponentModel;
using System.Diagnostics;

namespace HeadFocus;

/// <summary>Ajuda e créditos.</summary>
internal sealed class HelpForm : Form
{
    public const string Author = "Marcos Azevedo", GitHub = "https://github.com/m4rcosazevedo";
    private const int TextWidth = 460;

    public HelpForm()
    {
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Ajuda do HeadFocus";
        Font = new Font("Segoe UI", 10);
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
        var close = new Button { Text = "Fechar", AutoSize = true, Padding = new Padding(12, 4, 12, 4), Margin = new Padding(3, 16, 3, 3), Anchor = AnchorStyles.Right };
        close.Click += (_, _) => Close();
        CancelButton = AcceptButton = close;
        page.Controls.AddRange([
            Title($"HeadFocus {Application.ProductVersion}", 16),
            Body("Vire a cabeça para um lado da tela e a janela que você usou por último ali recebe o foco."),
            Title("Como usar", 11),
            Body("1. Conecte o fone e abra o HeadFocus. A calibração aparece a cada início.\n"
                + "2. Olhe para cada alvo e aperte Espaço.\n"
                + "3. Vire a cabeça e fique parado por um instante para trocar de janela."),
            Title("Atalhos", 11),
            Body("Ctrl+Alt+Home: recentralizar, olhando para o centro da tela\nCtrl+Alt+End: pausar ou retomar"),
            Title("Se algo não funcionar", 11),
            Body("As zonas saíram do lugar: recentralize ou use Calibrar no menu da bandeja.\n"
                + "O fone errado está em uso: escolha outro em Dispositivo.\n"
                + "O fone conectou sem o sensor: use Reparar, que pede permissão de administrador.\n"
                + "O foco não muda enquanto você digita, segura o mouse ou usa um programa em tela cheia."),
            Title("Créditos", 11),
            Body($"Criado por {Author}."),
            Link(GitHub),
            Body("Leitura do sensor baseada no que foi documentado pelo projeto sony-head-tracker (MIT)."),
            Link("https://github.com/NicholasSlattery/sony-head-tracker"),
            close,
        ]);
        Controls.Add(page);
        ActiveControl = close;
    }

    private static Label Title(string text, float size) => new()
    {
        Text = text, Font = new Font("Segoe UI Semibold", size), AutoSize = true, Margin = new Padding(3, 12, 3, 2),
    };

    private static Label Body(string text) => new()
    {
        Text = text, AutoSize = true, MaximumSize = new Size(TextWidth, 0), Margin = new Padding(3, 2, 3, 2),
    };

    private static LinkLabel Link(string url)
    {
        var link = new LinkLabel { Text = url["https://".Length..], AutoSize = true, Margin = new Padding(3, 2, 3, 6) };
        link.LinkClicked += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose(); }
            catch (Win32Exception) { MessageBox.Show($"Não foi possível abrir o navegador. Endereço: {url}", "HeadFocus"); }
        };
        return link;
    }
}
