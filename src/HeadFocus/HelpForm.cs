namespace HeadFocus;

/// <summary>Uso, atalhos e solução de problemas.</summary>
internal sealed class HelpForm() : InfoForm("Ajuda do HeadFocus",
    Title("Como usar"),
    Body("Vire a cabeça para um lado da tela e a janela que você usou por último ali recebe o foco."),
    Body("1. Conecte o fone e abra o HeadFocus. A calibração aparece a cada início.\n"
        + "2. Olhe para cada alvo e aperte Espaço.\n"
        + "3. Vire a cabeça e fique parado por um instante para trocar de janela."),
    Title("Atalhos"),
    Body("Ctrl+Alt+Home: recentralizar, olhando para o centro da tela\nCtrl+Alt+End: pausar ou retomar"),
    Title("Ícone na bandeja"),
    Body("Com a janela amarela: ativo\nCinza: pausado ou procurando o fone\n"
        + "Dourado: falta calibrar ou recentralizar\nVermelho: fone conectado sem o sensor"),
    Title("Se algo não funcionar"),
    Body("As zonas saíram do lugar: recentralize ou use Calibrar no menu da bandeja."),
    Body("O fone errado está em uso: escolha outro em Dispositivo."),
    Body("O fone conectou sem o sensor: use Reparar, que pede permissão de administrador."),
    Body("O foco não muda enquanto você digita, segura o mouse ou usa um programa em tela cheia."));
