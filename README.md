# head-focus

Dá foco às janelas do Windows conforme a posição da cabeça, medida pelo sensor de movimento do fone.

A tela é dividida em esquerda, centro e direita. Ao virar a cabeça para um lado e ficar ali por 0,3 s, a janela usada por último naquela zona recebe o foco. O foco não muda enquanto você digita (até 1 s depois da última tecla), segura um botão do mouse ou usa um programa em tela cheia.

## Uso

Abra `HeadFocus.exe` sem argumentos. Ele fica na bandeja do Windows e, a cada início, abre a calibração assim que o fone envia leituras. Sem calibrar, o foco não muda; se você cancelar, use Calibrar no menu ou Ctrl+Alt+Home.

| Atalho | Ação |
|---|---|
| Ctrl+Alt+Home | recentralizar: olhe para o centro da tela antes de apertar |
| Ctrl+Alt+End | pausar ou retomar |

O fone não sabe onde fica a tela. Por isso o app pede para recentralizar sempre que ele reconecta, e você pode repetir quando o centro se deslocar. O sensor mede a cabeça, não os olhos.

Só o monitor principal é usado. Janelas de programas abertos como administrador podem recusar a troca.

O app não grava nada em disco. Também não lê teclas nem títulos de janelas e não usa a rede.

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
$DOTNET publish src/HeadFocus -c Release -o 'C:\dev\head-focus'
```

Se o fone está conectado mas `list` não acha o sensor, use Reparar no menu da bandeja ou rode em um terminal do Windows como administrador:

```
HeadFocus.exe repair "WH-1000XM5"
```

O reparo religa o serviço HID do fone indicado. Se o driver de sensor do Windows falhar (código 10), troca o driver só desse sensor pelo HID genérico da Microsoft (`input.inf`). Para desfazer, desinstale o dispositivo no Gerenciador de Dispositivos e reconecte o fone.

## Créditos

A sequência de reparo e as particularidades do WH-1000XM5 foram aprendidas com o [sony-head-tracker](https://github.com/NicholasSlattery/sony-head-tracker) (MIT).
