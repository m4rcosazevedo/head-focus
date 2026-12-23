# head-focus

Usa o sensor de movimento do fone para saber para onde a cabeça aponta e, em uma próxima etapa, dar foco às janelas do Windows.

Hoje o projeto lê e mostra os ângulos da cabeça. O foco de janelas ainda não existe.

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

Se o fone está conectado mas `list` não acha o sensor, rode em um terminal do Windows como administrador:

```
HeadFocus.exe repair "WH-1000XM5"
```

O reparo religa o serviço HID do fone indicado. Se o driver de sensor do Windows falhar (código 10), troca o driver só desse sensor pelo HID genérico da Microsoft (`input.inf`). Para desfazer, desinstale o dispositivo no Gerenciador de Dispositivos e reconecte o fone.

## Créditos

A sequência de reparo e as particularidades do WH-1000XM5 foram aprendidas com o [sony-head-tracker](https://github.com/NicholasSlattery/sony-head-tracker) (MIT).
