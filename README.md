# 4Elements: A Lenda dos Dois Avatares — jogo de luta (Unity 2D) TRABALHO EM DESENVOLVIMENTO

## Como rodar

1. Crie um projeto novo na Unity (template **2D** ou **Universal 2D**).
2. Copie o conteúdo de `Assets/` deste pacote para a pasta `Assets/` do projeto (pastas `Scripts`, `Resources` e `Editor`).
3. Espere a Unity importar e aperte **Play** em qualquer cena (a SampleScene serve).

## Fluxo

Menu → escolha **Marcelo** ou **Davi** → Fase 1 → Fase 2 → Fase 3 → Fase 4 → Final.
Vencer o boss libera a próxima fase. Perder permite tentar a mesma fase de novo ou voltar ao menu.
Cada luta tem 99 s; se o tempo acabar, vence quem tiver mais vida (em %).


| Fase | Arena            | Boss     | Elemento do boss | Fraqueza |
| ---- | ---------------- | -------- | ---------------- | -------- |
| 1    | Torre dos Ventos | Clara    | Ar               | Terra    |
| 2    | Cripta de Pedra  | Everton  | Terra            | Ar       |
| 3    | Salão Submerso  | Yuri     | Água            | Fogo     |
| 4    | Trono em Chamas  | Hallison | Fogo             | Água    |

## Controles


| Tecla            | Ação                                                             |
| ---------------- | ------------------------------------------------------------------ |
| A / D ou ← →   | andar                                                              |
| W, Espaço ou ↑ | pular                                                              |
| J                | ataque 1 do elemento atual                                         |
| K                | ataque 2 do elemento atual                                         |
| **L**            | trocar elemento (Ar → Terra → Água → Fogo), só Marcelo e Davi |
| R                | Estado Avatar (quando a barra espiritual está cheia)              |
| ESC              | pausa (M volta ao menu)                                            |
| Enter            | confirmar nas telas                                                |

## Personagens

- **Marcelo**: vida 100, equilibrado.
- **Davi**: vida 90, mais rápido e pula mais alto.
- **Bosses**: Clara, Everton, Yuri e Hallison. Cada um usa **apenas** os 2 ataques do próprio elemento.

### Segunda etapa dos bosses

Com metade da vida (marcada por um risco na barra), o boss se transforma: fica 1,6 s invulnerável, ganha aura e cresce, e os projéteis do jogador no ar se desfazem. A partir daí ele:

- ataca cerca de 40% mais rápido e usa mais o ataque especial (K);
- anda 25% mais rápido e bate 20% mais forte;
- dispara o J em rajada dupla e sofre menos recuo.
- Só Marcelo e Davi usam os 4 elementos (tecla L).

## Ataques (J e K)


| Elemento | J                                                     | K                                                      |
| -------- | ----------------------------------------------------- | ------------------------------------------------------ |
| Ar       | Wind (dano 4): rajada rápida que atravessa e empurra | Tornado (6): surge no chão à frente e joga para cima |
| Terra    | Rocks (7): pedras rasteiras                           | Earth Spikes (11): espinhos saindo do chão            |
| Água    | Water (5): bolha que congela por um instante          | Water carregada (8): onda grande que atravessa         |
| Fogo     | Fire Ball (6)                                         | Fire Ball carregada (13): maior e mais forte           |

- Projéteis de lados opostos que se encontram se anulam.
- O boss lança J na direção do jogador; o Tornado e o Earth Spikes dele surgem embaixo do jogador.
- A barra espiritual é curta (60 pontos): enche acertando golpes e, um pouco, apanhando. Com ela cheia, R ativa o **Estado Avatar** por 10 s: aura, metade do dano recebido, sem recuo, e J/K disparam os 4 elementos ao mesmo tempo.
- A Água congela por pouco tempo: 0,2 s no jogador e 0,4 s no boss.
