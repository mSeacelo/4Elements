# 4Elements: A Lenda dos Dois Avatares — jogo de luta (Unity 2D) TRABALHO EM DESENVOLVIMENTO

## Como rodar

1. Crie um projeto novo na Unity (template **2D** ou **Universal 2D**).
2. Copie o conteúdo de `Assets/` deste pacote para a pasta `Assets/` do projeto (pastas `Scripts`, `Resources` e `Editor`).
3. Espere a Unity importar e aperte **Play** em qualquer cena (a SampleScene serve).

## Fluxo

Menu → escolha **Marcelo** ou **Davi** → cinco fases → Final.
Cada luta tem 99 s. Se o tempo acabar, vence quem tiver a maior proporção de vida restante.

| Fase | Arena | Guardiões | Afinidade | Fraqueza |
| --- | --- | --- | --- | --- |
| 1 | Templo dos Ventos | Yuri | Ar | Terra |
| 2 | Ninho das Gêmeas | Clara e Duda | Fogo | Água |
| 3 | Cripta de Pedra | Everton | Terra | Ar |
| 4 | Santuário das Marés | Emerson | Água | Fogo |
| 5 | Trono do Eclipse | Hallison | Energia espiritual e Fogo | Água |

## Controles

| Tecla | Ação |
| --- | --- |
| A/D ou ←/→ | Mover |
| W, Espaço ou ↑ | Pular |
| E | Ciclar Ar → Terra → Água → Fogo |
| L | Ataque leve |
| P | Ataque pesado |
| G | Estado Avatar com a barra espiritual cheia |
| Esc | Pausar. M volta ao menu a partir da pausa |
| Enter | Confirmar nas telas |

## Combate

- O ataque leve tem preparação curta e menor dano. O pesado tem preparação e recuperação mais longas, mais dano e efeitos próprios.
- Marcelo causa mais dano por golpe. Davi se desloca e prepara ataques mais rápido, além de saltar mais alto.
- Os guardiões preferem a afinidade da fase e alternam com as outras três. As fraquezas continuam ligadas à afinidade original.
- Duda entra quando Clara chega à metade da vida. Com as duas ativas, Duda abre o dueto com uma rajada leve e Clara segue com um golpe pesado.
- Hallison usa orbes espirituais e, na segunda etapa, ameaça o chão com uma ruptura anunciada por uma marca violeta.
- O Estado Avatar mantém a barragem conjunta dos quatro elementos. A pose do disparo acompanha o elemento selecionado.
