# Constituição do HeadFocus

## Princípios

### I. O usuário manda, a cabeça sugere
Teclado e mouse têm prioridade. O app nunca tira o foco enquanto a pessoa digita, clica ou arrasta, e pausar está sempre a um atalho de distância.

### II. Fones são intercambiáveis
Tudo o que é específico de um fone fica atrás de `IHeadSource`. As regras de foco não sabem qual fone está em uso.

### III. Lógica testada sem hardware
Pose, zonas e decisão de foco são funções puras, testadas com leituras simuladas. O que depende do fone real é validado à mão e declarado como tal.

### IV. Privilégio mínimo e dados locais
O uso normal não exige administrador; só o reparo do driver exige. Nada é enviado pela rede. Títulos de janelas e movimentos da cabeça não são gravados.

### V. Simplicidade
Biblioteca padrão e recursos do Windows antes de dependências. Sem opção que ninguém pediu.

## Governança
Código e commits em inglês; documentação e comentários em português. Os testes passam antes de cada commit. Mudanças nestes princípios são registradas aqui.

**Versão**: 1.0.0 | **Ratificada**: 2026-12-23 | **Última alteração**: 2026-12-23
