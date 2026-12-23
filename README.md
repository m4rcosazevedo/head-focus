![HeadFocus: vire a cabeça e a janela ganha o foco](assets/cover.png)

# HeadFocus

Dá foco às janelas do Windows conforme a posição da cabeça, medida pelo sensor de movimento do fone.

A tela é dividida em esquerda, centro e direita. Ao virar a cabeça para um lado e ficar ali por 0,3 s, a janela usada por último naquela zona recebe o foco. Hoje o app funciona com o Sony WH-1000XM5.

- [Requisitos](#requisitos)
- [Instalação](#instalação)
- [Uso](#uso)
- [Solução de problemas](#solução-de-problemas)
- [Fones](#fones)
- [Privacidade](#privacidade)
- [Desenvolvimento](#desenvolvimento)
- [Créditos](#créditos)

## Requisitos

- Windows de 64 bits. O desenvolvimento e os testes são feitos no Windows 11.
- Um fone Bluetooth compatível, já pareado (veja [Fones](#fones)).
- Permissão de administrador para instalar e para o reparo do sensor. O uso normal não precisa dela.

## Instalação

Rode `HeadFocus-Setup-1.1.0.exe` e abra o HeadFocus pelo menu Iniciar. O .NET já vem junto.

O instalador não tem assinatura digital, então o Windows pode mostrar um aviso do SmartScreen. Para atualizar ou desinstalar, feche antes o app em Sair, no menu da bandeja.

## Uso

1. Conecte o fone e abra o HeadFocus. Ele fica na bandeja, ao lado do relógio.
2. Quando o fone envia as primeiras leituras, a calibração abre. Olhe para cada um dos três alvos, parado por um instante, e aperte Espaço.
3. Vire a cabeça para trocar de janela.

![Tela de calibração, com o alvo do centro](assets/screenshots/calibration.png)

A calibração é refeita a cada início. Sem ela o foco não muda; se você cancelar, use Calibrar no menu ou Ctrl+Alt+Home.

### Atalhos

| Atalho | Ação |
|---|---|
| Ctrl+Alt+Home | recentralizar: olhe para o centro da tela antes de apertar |
| Ctrl+Alt+End | pausar ou retomar |

O fone não sabe onde fica a tela. Por isso o app pede para recentralizar sempre que ele reconecta, e você pode repetir quando o centro se deslocar. O sensor mede a cabeça, não os olhos.

### Ícone e menu da bandeja

| Ícone | Situação |
|---|---|
| Azul com a janela amarela | ativo |
| Cinza | pausado ou procurando o fone |
| Dourado | falta calibrar ou recentralizar |
| Vermelho | fone conectado sem o sensor |

O menu, no botão direito do mouse, tem as ações acima e mais:

- Dispositivo: escolhe o fone quando há mais de um. A escolha fica salva; no automático, vale o primeiro com sensor.
- Reparar: aparece só quando o fone está conectado sem o sensor.
- Ajuda e Sobre o HeadFocus.

<img src="assets/screenshots/about.png" alt="Tela Sobre o HeadFocus, com versão, autor e créditos" width="420">

### Quando o foco não muda

O app espera enquanto você digita (até 1 s depois da última tecla), segura um botão do mouse ou usa um programa em tela cheia. Só o monitor principal é usado. Janelas de programas abertos como administrador podem recusar a troca.

## Solução de problemas

| Problema | O que fazer |
|---|---|
| As zonas saíram do lugar | Olhe para o centro e aperte Ctrl+Alt+Home. Se continuar, use Calibrar. |
| A calibração recusa as medidas | Vire mais a cabeça: são necessários pelo menos 6° para cada lado. |
| O app não encontra o fone | Confira se ele está conectado ao Windows e se é o marcado em Dispositivo. |
| O fone conecta sem o sensor | Use Reparar. Se não resolver, desligue e ligue o fone e tente de novo. |
| O instalador diz que o app está aberto | Feche em Sair, no menu da bandeja. |

O reparo também roda em um terminal do Windows aberto como administrador:

```
HeadFocus.exe repair "WH-1000XM5"
```

Ele religa o serviço HID do fone indicado. Se o driver de sensor do Windows falhar (código 10), troca o driver só desse sensor pelo HID genérico da Microsoft (`input.inf`). Para desfazer, desinstale o dispositivo no Gerenciador de Dispositivos e reconecte o fone.

## Fones

| Família | Situação |
|---|---|
| Sony WH-1000XM5 | leitura do sensor testada |
| Outros com o protocolo Android Head Tracker | devem funcionar, sem teste |
| AirPods e Beats | não implementado; no Windows dependem de um driver de kernel de terceiros |

## Privacidade

O app não usa a rede, não registra teclas nem lê títulos de janelas. Ele só sabe quando houve digitação, para esperar.

O único arquivo gravado é `%AppData%\HeadFocus\device.json`, com o nome e o endereço Bluetooth do fone escolhido. O desinstalador não o apaga.

## Desenvolvimento

O app usa .NET 10 e WinForms, sem pacotes de terceiros.

| Pasta | Conteúdo |
|---|---|
| `src/HeadFocus` | o app |
| `tests/HeadFocus.Tests` | testes com xUnit |
| `installer` | script do Inno Setup |
| `assets` | ícone, capa e imagem do instalador em SVG, com as versões geradas |
| `specs` | especificação, plano e tarefas |

O caminho de uma leitura até a troca de janela:

| Arquivo | Papel |
|---|---|
| `AndroidHeadTracker.cs` | lê o sensor do fone por HID |
| `HeadPose.cs` | calcula o ângulo em relação ao centro |
| `ZoneTracker.cs` | decide em qual zona a cabeça está |
| `FocusRules.cs` | escolhe a janela e o momento da troca |
| `Desktop.cs` | observa as janelas e muda o foco |
| `TrayApp.cs` | liga tudo e mostra o estado na bandeja |

Para incluir outra família de fones, crie uma classe que implemente `IHeadSource`.

### Comandos

O SDK fica em `C:\dev\tools\dotnet-sdk-10.0.405`. No WSL, a partir desta pasta:

```sh
DOTNET=/mnt/c/dev/tools/dotnet-sdk-10.0.405/dotnet.exe
$DOTNET test tests/HeadFocus.Tests
$DOTNET run --project src/HeadFocus -- list    # fones com sensor
$DOTNET run --project src/HeadFocus -- watch   # ângulos ao vivo
```

Para gerar o instalador em `dist/`, com o [Inno Setup 6](https://jrsoftware.org/isinfo.php) (a versão vem do `HeadFocus.csproj`):

```sh
$DOTNET publish src/HeadFocus -c Release -r win-x64 --self-contained -p:SatelliteResourceLanguages=pt-BR -p:DebugType=none -o dist/app
/mnt/c/dev/tools/inno-setup-6.7.3/ISCC.exe installer/headfocus.iss
```

Depois de editar um SVG, gere de novo o `.ico` e os PNG. O script precisa do Pillow e de um Chromium para Linux:

```sh
python3 assets/render.py /caminho/do/chromium
```

## Créditos

Criado por [Marcos Azevedo](https://github.com/m4rcosazevedo).

A sequência de reparo e as particularidades do WH-1000XM5 foram aprendidas com o [sony-head-tracker](https://github.com/NicholasSlattery/sony-head-tracker), de Nicholas Slattery (MIT).
