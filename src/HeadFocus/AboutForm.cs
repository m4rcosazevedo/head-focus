namespace HeadFocus;

/// <summary>Versão, autoria e créditos.</summary>
internal sealed class AboutForm() : InfoForm("Sobre o HeadFocus",
    Cover(),
    Title($"Versão {Application.ProductVersion}"),
    Body("Dá foco às janelas do Windows conforme a posição da cabeça, medida pelo sensor de movimento do fone."),
    Body("O HeadFocus não usa a rede e não registra o que você digita."),
    Title("Autor"),
    Body(Author),
    Link(GitHub),
    Title("Agradecimento"),
    Body("A leitura do sensor se baseia no que foi documentado pelo projeto sony-head-tracker, de Nicholas Slattery (licença MIT)."),
    Link("https://github.com/NicholasSlattery/sony-head-tracker"))
{
    public const string Author = "Marcos Azevedo", GitHub = "https://github.com/m4rcosazevedo", CoverResource = "cover.png";

    private static PictureBox Cover()
    {
        using var stream = typeof(AboutForm).Assembly.GetManifestResourceStream(CoverResource)!;
        using var image = Image.FromStream(stream);
        return new PictureBox
        {
            Image = new Bitmap(image), // cópia: a original exige o stream aberto
            SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(TextWidth, TextWidth / 2), Margin = new Padding(3, 8, 3, 0),
            AccessibleName = "HeadFocus: pessoa com fone olhando para a janela em foco", AccessibleRole = AccessibleRole.Graphic,
        };
    }
}
