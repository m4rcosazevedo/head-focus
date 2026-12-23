# Especificação: foco de janelas pela posição da cabeça

**Pasta**: `specs/001-zone-focus`

**Criada em**: 2026-12-23

**Status**: Aprovada em 2026-12-23

**Pedido**: usar os sensores do fone para dar foco às janelas do sistema de acordo com a posição da cabeça. Genérico para vários fones, começando pelo Sony WH-1000XM5.

## Cenários de uso e testes

### História 1 - Focar olhando para o lado (P1)

Com janelas espalhadas pela tela, a pessoa vira a cabeça para um lado e a janela daquele lado recebe o foco, sem mouse nem Alt+Tab.

**Por que esta prioridade**: é o motivo de o app existir.

**Teste independente**: abrir uma janela em cada terço da tela, calibrar e virar a cabeça para cada lado.

**Cenários de aceite**:

1. **Dado** o app calibrado e uma janela em cada zona, **quando** a pessoa vira a cabeça para a direita e a mantém ali, **então** a janela da direita recebe o foco.
2. **Dado** o foco na direita, **quando** a pessoa volta ao centro, **então** a janela do centro recebe o foco.
3. **Dada** uma olhada rápida para o lado, **quando** a cabeça volta antes do tempo de permanência, **então** o foco não muda.
4. **Dada** uma zona sem janela, **quando** a pessoa olha para ela, **então** o foco continua onde estava.
5. **Dadas** várias janelas sobrepostas em uma zona, **quando** a pessoa olha para ela, **então** a usada por último ali recebe o foco.

---

### História 2 - Calibrar para o meu corpo (P1)

A pessoa olha para o centro, a esquerda e a direita da tela, e o app aprende os ângulos dela.

**Por que esta prioridade**: o giro necessário depende da distância até a tela e de quanto a pessoa move só os olhos. Sem isso, as zonas não coincidem com o olhar.

**Teste independente**: calibrar, fechar, abrir de novo e conferir que o app pede a calibração outra vez.

**Cenários de aceite**:

1. **Dado** o fone conectado, **quando** a pessoa confirma as três posições, **então** as zonas passam a valer até o app ser fechado.
2. **Dadas** posições próximas demais ou na ordem errada, **quando** a calibração termina, **então** o app explica o problema e mantém a anterior.
3. **Dado** que o centro se deslocou com o tempo, **quando** a pessoa usa o atalho de recentralizar, **então** a posição atual vira o novo centro.

---

### História 3 - Não atrapalhar (P1)

O app não rouba o foco de quem está trabalhando.

**Por que esta prioridade**: texto digitado na janela errada pode causar dano real, como uma mensagem enviada à pessoa errada.

**Teste independente**: digitar e arrastar enquanto vira a cabeça.

**Cenários de aceite**:

1. **Dado** que a pessoa está digitando ou com um botão do mouse pressionado, **quando** vira a cabeça, **então** o foco não muda.
2. **Dado** que a pessoa acabou de escolher uma janela com o mouse ou o teclado, **quando** a cabeça continua na mesma zona, **então** a escolha é mantida.
3. **Dado** o app ativo, **quando** a pessoa usa o atalho de pausa, **então** nenhuma troca acontece até ela retomar.

---

### História 4 - Deixar rodando (P2)

O app fica na bandeja, mostra o estado e se recupera quando o fone desconecta.

**Por que esta prioridade**: necessário para o dia a dia, mas a troca de foco já pode ser avaliada sem isso.

**Teste independente**: desligar e ligar o fone com o app aberto.

**Cenários de aceite**:

1. **Dado** o app aberto, **quando** o fone desconecta, **então** a bandeja mostra isso e o foco para de mudar.
2. **Dado** o fone de volta com o sensor disponível, **então** o app retoma sozinho e pede para recentralizar.
3. **Dado** o fone conectado sem o sensor, **então** o app explica a causa e oferece o reparo.

### Casos de borda

- Todas as janelas estão minimizadas: nada recebe foco.
- Uma janela ocupa a tela toda ou várias zonas: pertence só à zona do seu centro.
- Um jogo ou vídeo está em tela cheia: o app não troca o foco.
- A janela pertence a um programa aberto como administrador: o Windows pode recusar a troca; o app segue funcionando.
- O fone muda a referência de orientação: o app suspende as trocas e pede para recentralizar.
- A pessoa tira o fone: um movimento brusco não pode causar uma sequência de trocas.

## Requisitos

### Funcionais

- **FR-001**: O app DEVE dividir a tela em três zonas horizontais iguais: esquerda, centro e direita.
- **FR-002**: O app DEVE associar as zonas aos ângulos medidos na calibração, que DEVE ser refeita a cada início do app. Sem ela, o foco não muda.
- **FR-003**: O app DEVE trocar o foco só depois que a cabeça permanecer na nova zona por um tempo mínimo (300 ms por padrão), com folga nas fronteiras para não oscilar.
- **FR-004**: Cada janela visível DEVE pertencer à zona em que está o centro da sua parte visível na tela; entre várias, o app DEVE focar a usada por último e trazê-la para a frente.
- **FR-005**: O app DEVE agir só quando a cabeça muda de zona, nunca repetidamente na mesma.
- **FR-006**: O app NÃO DEVE trocar o foco durante a digitação (até 1 s após a última tecla), com botão do mouse pressionado ou com um programa em tela cheia. Passado o impedimento, vale a zona atual.
- **FR-007**: O app DEVE ter atalhos globais para recentralizar e para pausar ou retomar.
- **FR-008**: O app DEVE mostrar na bandeja: ativo, pausado, sem fone ou sem sensor.
- **FR-009**: O app DEVE retomar a leitura quando o fone voltar, sem ser reiniciado.
- **FR-010**: O app DEVE aceitar novos modelos de fone sem mudança nas regras de foco.
- **FR-011**: O app NÃO DEVE gravar nem enviar títulos de janelas, teclas ou movimentos da cabeça. Para FR-006 basta saber quando houve digitação, nunca o quê.
- **FR-012**: O app DEVE permitir escolher qual fone usar e lembrar a escolha; no automático, usa o primeiro com sensor.
- **FR-013**: O app DEVE ter uma ajuda com o uso, os atalhos e as cores do ícone, e uma tela Sobre com versão, autoria e créditos.
- **FR-014**: O app DEVE ter um instalador que não exija o .NET já instalado e que remova o app por completo, exceto a escolha do fone.

### Entidades

- **Calibração**: ângulos de esquerda e direita em relação ao centro. Dependem da pessoa e da tela, não do fone.
- **Zona**: faixa horizontal da tela e faixa de ângulos correspondente.
- **Janela candidata**: posição, zona e ordem de uso.

## Critérios de sucesso

- **SC-001**: Em 30 mudanças intencionais de zona, pelo menos 27 focam a janela esperada.
- **SC-002**: O foco muda em até meio segundo depois que a cabeça chega à nova zona.
- **SC-003**: Em 30 minutos de trabalho normal, nenhuma troca acontece durante a digitação e há no máximo 2 trocas indesejadas.
- **SC-004**: A calibração leva menos de 30 segundos.
- **SC-005**: O uso normal não pede administrador.

## Premissas

- Um monitor (3440×1440). Vários monitores e zonas verticais ficam para depois.
- O sensor mede a cabeça, não os olhos: a pessoa precisa virar um pouco a cabeça.
- Janelas soltas e sobrepostas são o caso normal; na medição de 2026-12-23 nenhuma estava encaixada em colunas.
- A leitura do WH-1000XM5 foi confirmada em 2026-12-23: 25 por segundo, três eixos.
- AirPods e Beats ficam fora desta entrega; no Windows exigem um driver de terceiros.

## Em aberto

- Não se sabe se o sensor volta sozinho quando o fone reconecta ou se exige novo reparo, que pede administrador. Precisa ser medido antes do plano de FR-009.
