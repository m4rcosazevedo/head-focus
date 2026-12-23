# head-focus

Dá foco às janelas do Windows conforme a posição da cabeça, medida pelo sensor de movimento do fone.

A tela é dividida em esquerda, centro e direita. Ao virar a cabeça para um lado e ficar ali por 0,3 s, a janela usada por último naquela zona recebe o foco. O foco não muda enquanto você digita (até 1 s depois da última tecla), segura um botão do mouse ou usa um programa em tela cheia.

## Instalação

Rode `HeadFocus-Setup-1.0.0.exe` e abra o HeadFocus pelo menu Iniciar. O .NET já vem junto. A instalação pede administrador porque o app fica em Arquivos de Programas; o uso normal não pede. O instalador não tem assinatura digital, então o Windows pode mostrar um aviso do SmartScreen.

Para instalar por cima ou desinstalar, feche antes o app em Sair, no menu da bandeja.

## Uso

Abra o HeadFocus. Ele fica na bandeja do Windows e, a cada início, abre a calibração assim que o fone envia leituras. Sem calibrar, o foco não muda; se você cancelar, use Calibrar no menu ou Ctrl+Alt+Home.

| Atalho | Ação |
|---|---|
| Ctrl+Alt+Home | recentralizar: olhe para o centro da tela antes de apertar |
| Ctrl+Alt+End | pausar ou retomar |

O fone não sabe onde fica a tela. Por isso o app pede para recentralizar sempre que ele reconecta, e você pode repetir quando o centro se deslocar. O sensor mede a cabeça, não os olhos.

Com mais de um fone, escolha qual usar em Dispositivo, no menu da bandeja. A escolha fica salva; no automático, vale o primeiro com sensor. O menu também tem a Ajuda.

Só o monitor principal é usado. Janelas de programas abertos como administrador podem recusar a troca.

O app grava apenas o fone escolhido (nome e endereço Bluetooth), em `%AppData%\HeadFocus\device.json`. O desinstalador não apaga esse arquivo. O app não lê teclas nem títulos de janelas e não usa a rede.

## Fones

| Família | Situação |
|---|---|
| Sony WH-1000XM5 e outros com o protocolo Android Head Tracker | implementado |
| AirPods e Beats | não implementado; no Windows dependem de um driver de kernel de terceiros |

Para incluir outra família, crie uma classe que implemente `IHeadSource`.

## Comandos

O SDK do .NET 10 fica em `C:\dev\tools\dotnet-sdk-10.0.405`. No WSL, a partir desta pasta:

```sh
DOTNET=/mnt/c/dev/tools/dotnet-sdk-10.0.405/dotnet.exe
$DOTNET test tests/HeadFocus.Tests
$DOTNET run --project src/HeadFocus -- list
$DOTNET run --project src/HeadFocus -- watch
```

Para gerar o instalador em `dist/`, com o [Inno Setup 6](https://jrsoftware.org/isinfo.php) (a versão vem do `HeadFocus.csproj`):

```sh
$DOTNET publish src/HeadFocus -c Release -r win-x64 --self-contained -p:SatelliteResourceLanguages=pt-BR -p:DebugType=none -o dist/app
/mnt/c/dev/tools/inno-setup-6.7.3/ISCC.exe installer/headfocus.iss
```

Se o fone está conectado mas `list` não acha o sensor, use Reparar no menu da bandeja ou rode em um terminal do Windows como administrador:

```
HeadFocus.exe repair "WH-1000XM5"
```

O reparo religa o serviço HID do fone indicado. Se o driver de sensor do Windows falhar (código 10), troca o driver só desse sensor pelo HID genérico da Microsoft (`input.inf`). Para desfazer, desinstale o dispositivo no Gerenciador de Dispositivos e reconecte o fone.

## Créditos

Criado por [Marcos Azevedo](https://github.com/m4rcosazevedo).

A sequência de reparo e as particularidades do WH-1000XM5 foram aprendidas com o [sony-head-tracker](https://github.com/NicholasSlattery/sony-head-tracker) (MIT).
