# Plano: foco de janelas pela posição da cabeça

**Data**: 2026-12-23 | **Especificação**: [spec.md](spec.md)

## Abordagem

C#/.NET 10, WinForms (já vem no .NET) para a bandeja e a calibração, sem dependências novas. O mesmo executável abre na bandeja sem argumentos e mantém `list`, `watch` e `repair`.

| Arquivo | Papel | Teste |
|---|---|---|
| `ZoneTracker.cs` | calibração, zonas, folga e permanência | unitário |
| `FocusRules.cs` | quando agir e qual janela escolher | unitário |
| `Desktop.cs` | Win32: janelas, ocupação do usuário, ativação | manual |
| `CalibrationForm.cs` | três posições | manual |
| `TrayApp.cs` | leitura, estado, atalhos, bandeja | manual |

## Decisões

- **Digitação:** `GetLastInputInfo` diz *quando* houve entrada, nunca qual tecla. Entrada sem movimento do cursor conta como digitação ou clique. Evita um gancho de teclado.
- **Ativação:** o Windows só deixa trocar o foco quem gerou a última entrada. O app envia um evento de mouse vazio (sem movimento) antes de `SetForegroundWindow`.
- **Usada por último:** o app acompanha a janela em foco; as que ele ainda não viu em foco seguem a ordem de empilhamento.
- **Centro:** a referência do fone é arbitrária, então cada conexão pede para recentralizar. Os ângulos da calibração valem até o app ser fechado; cada início pede uma nova.
- **Reparo:** o app se abre como administrador só para o `repair`, depois de o usuário pedir no menu.

## Constituição

Sem violações: regras de foco não conhecem o fone, lógica pura testada, uso normal sem administrador, só o fone escolhido é gravado em disco.
