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

Cada afinidade gira de forma independente entre as três variações de cada tecla. A preparação, a execução e a recuperação ocupam o lutador até terminar o golpe.

| Elemento | L · leves | P · pesados |
| --- | --- | --- |
| Água | Chicote Aquático, Disparo Aquático, Corte das Correntes | Onda das Marés, Prisão de Gelo, Redemoinho das Correntes |
| Terra | Projétil Rochoso, Punho de Pedra, Estilhaços Terrestres | Ruptura Terrestre, Rocha Colossal, Impacto Sísmico |
| Fogo | Punho Flamejante, Chute Incandescente, Projétil de Fogo | Erupção Flamejante, Cometa Flamejante, Turbilhão Infernal |
| Ar | Corte de Vento, Palma dos Ventos, Chute Ascendente | Vórtice Tempestuoso, Canhão de Ar, Tempestade Circular |

- Marcelo demora mais para preparar e causa mais dano. Davi e Emerson preparam golpes mais depressa. Everton resiste melhor ao dano.
- Yuri usa Ar, Everton Terra, Emerson Água, e Clara e Duda Fogo. Duda entra à metade da vida de Clara e inicia o dueto antes da erupção marcada no chão.
- Os protagonistas mantêm o ciclo dos quatro elementos e a rajada conjunta durante o Estado Avatar. O brilho nos olhos, a esfera de ar e as órbitas dos quatro elementos acompanham a pose atual.
- Hallison usa os quatro elementos em forma humana. Ao atingir metade da vida, a luta é interrompida durante o despertar de Vaatu e depois retomada com a vida restante. A forma espiritual usa Rajada do Caos, Ruptura Espiritual, Tentáculos de Vaatu, Pulso Sombrio e Colapso Elemental.

## Versus Local

Selecione **Versus Local — 2 Jogadores** no menu. Na preparação, troque os personagens entre os dois lados com **1** ou **2** e percorra as cinco arenas com **←/→**. **Enter** começa a partida.

| Ação | Jogador 1 | Jogador 2 |
| --- | --- | --- |
| Mover | A / D | ← / → |
| Pular | W | ↑ |
| Ataque leve | Q | J |
| Ataque pesado | E | K |
| Trocar elemento | R | L |
| Estado Avatar | F | Ç / ; ou Shift direito |

**Esc** pausa para ambos. Cada jogador usa as 24 variações de golpes e carrega sua própria barra de 45 pontos ao causar ou receber dano. Cheia, a barra libera o Estado Avatar por até 7 segundos. Os dois podem ativá-lo ao mesmo tempo.

A partida termina quando um lado vence dois rounds de 90 segundos. No tempo esgotado, vale a porcentagem de vida restante. Empates abrem um novo round sem alterar o placar. Cada round reinicia vidas, energia e efeitos temporários. A tela final oferece revanche, seleção de personagens e retorno ao menu.
