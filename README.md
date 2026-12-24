![HeadFocus: vire a cabeça e a janela ganha o foco](assets/cover.png)

# HeadFocus

Dá foco às janelas do Windows conforme a posição da cabeça, medida pelo sensor de movimento do fone.

Em um monitor largo, com várias janelas lado a lado, é comum olhar para uma e digitar em outra. O HeadFocus usa o sensor que alguns fones têm para o áudio espacial e leva o foco do teclado para o lado que você está olhando, sem clique nem Alt+Tab.

A tela é dividida em esquerda, centro e direita. Ao virar a cabeça para um lado e ficar ali por 0,3 s, a janela usada por último naquela zona recebe o foco. O app fica na bandeja do Windows, com interface em português.

Situação: versão 1.1.0. A leitura do sensor foi testada com um Sony WH-1000XM5; o uso prolongado e a reconexão do fone ainda estão em validação. AirPods e Beats estão nos planos.

- [Como funciona](#como-funciona)
- [Requisitos](#requisitos)
- [Instalação](#instalação)
- [Uso](#uso)
- [Solução de problemas](#solução-de-problemas)
- [Fones](#fones)
- [Privacidade](#privacidade)
- [Desenvolvimento](#desenvolvimento)
- [Créditos](#créditos)

## Como funciona

1. O fone envia a orientação da cabeça pelo Bluetooth, no protocolo Android Head Tracker, e o Windows a entrega ao app como um sensor HID.
2. O app calcula o ângulo da cabeça em relação ao centro da tela, definido na calibração.
3. O ângulo indica a zona: esquerda, centro ou direita.
4. Depois de 0,3 s na zona nova, o app procura a janela usada por último ali e muda o foco.

### Zonas

Na calibração, você olha para o centro e para os dois lados da tela. A fronteira de cada lado fica perto da metade do ângulo medido. Para a janela não ficar alternando quando a cabeça para em cima da fronteira, é preciso passar de 60% do ângulo para entrar na zona lateral e voltar a menos de 40% para sair dela.

Se você mediu 30° para a direita, por exemplo, a zona direita começa em 18° e termina em 12°.

Leituras de quem está tirando o fone ou se abaixou são ignoradas.

### Escolha da janela

- Cada janela pertence à zona onde está o centro da sua parte visível, com a tela dividida em três partes iguais.
- Entre as janelas da zona, ganha a que você usou por último. Se nenhuma foi usada desde que o app abriu, ganha a que está mais à frente.
- Janelas minimizadas ou travadas ficam de fora, assim como as de outras áreas de trabalho virtuais.
- Se a janela tem um diálogo aberto, o diálogo recebe o foco.
- Em uma zona sem janelas, nada acontece.

O foco muda uma vez a cada troca de zona. Se depois você clicar em uma janela de outro lado, ela continua em foco até a cabeça mudar de zona de novo.

## Requisitos

- Windows de 64 bits. O desenvolvimento e os testes são feitos no Windows 11.
- Um fone Bluetooth compatível, já pareado (veja [Fones](#fones)).
- Permissão de administrador para instalar e para o reparo do sensor. O uso normal não precisa dela.

## Instalação

O repositório ainda não tem um instalador pronto para baixar. Gere o seu seguindo [Desenvolvimento](#gerar-o-instalador).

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

O app espera enquanto você digita (até 1 s depois da última tecla), segura um botão do mouse ou usa um programa em tela cheia. Se você escolher outra janela durante a espera, vale a sua escolha. Só o monitor principal é usado. Janelas de programas abertos como administrador podem recusar a troca.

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

É preciso ter o Windows e o [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0). No PowerShell:

```powershell
git clone https://github.com/m4rcosazevedo/head-focus.git
cd head-focus
dotnet test tests/HeadFocus.Tests
dotnet run --project src/HeadFocus             # abre o app na bandeja
dotnet run --project src/HeadFocus -- list     # fones com sensor
dotnet run --project src/HeadFocus -- watch    # ângulos ao vivo
```

No WSL, chame o `dotnet.exe` do Windows, porque o app usa APIs do sistema.

### Gerar o instalador

Com o [Inno Setup 6](https://jrsoftware.org/isinfo.php) instalado e o `ISCC.exe` no `PATH`:

```powershell
dotnet publish src/HeadFocus -c Release -r win-x64 --self-contained -p:SatelliteResourceLanguages=pt-BR -p:DebugType=none -o dist/app
ISCC.exe installer/headfocus.iss
```

O arquivo sai em `dist/`, com a versão definida no `HeadFocus.csproj`.

### Gerar as imagens

Depois de editar um SVG, gere de novo o `.ico` e os PNG. O script precisa do Pillow e de um Chromium para Linux:

```sh
python3 assets/render.py /caminho/do/chromium
```

## Créditos

Criado por [Marcos Azevedo](https://github.com/m4rcosazevedo).

A sequência de reparo e as particularidades do WH-1000XM5 foram aprendidas com o [sony-head-tracker](https://github.com/NicholasSlattery/sony-head-tracker), de Nicholas Slattery (MIT).
