using System;

/// Guarda placar e tempo sem depender da campanha nem da apresentação.
internal sealed class PartidaVersus
{
    public const float DuracaoRound = 90f;
    public const int VitoriasParaGanhar = 2;

    public Personagem Primeiro { get; private set; } = Personagem.Davi;
    public Personagem Segundo => Primeiro == Personagem.Davi ? Personagem.Marcelo : Personagem.Davi;
    public int Arena { get; private set; }
    public int Round { get; private set; }
    public int Pontos1 { get; private set; }
    public int Pontos2 { get; private set; }
    public float Tempo { get; private set; }
    public ResultadoRound Resultado { get; private set; }
    public bool Terminou => Pontos1 == VitoriasParaGanhar || Pontos2 == VitoriasParaGanhar;

    public void TrocarPersonagens() => Primeiro = Segundo;

    public void MudarArena(int passo, int total) => Arena = (Arena + passo + total) % total;

    public void Reiniciar()
    {
        Round = 0;
        Pontos1 = Pontos2 = 0;
    }

    public void AbrirRound()
    {
        Round++;
        Tempo = DuracaoRound;
        Resultado = ResultadoRound.EmAndamento;
    }

    public void Avaliar(float delta, int vida1, int max1, int vida2, int max2)
    {
        if (Resultado != ResultadoRound.EmAndamento) return;
        Tempo = Math.Max(0f, Tempo - delta);
        if (vida1 > 0 && vida2 > 0 && Tempo > 0f) return;

        // Comparação exata das frações, inclusive com vidas máximas diferentes.
        long diferenca = (long)vida1 * max2 - (long)vida2 * max1;
        if (diferenca > 0)
        {
            Resultado = ResultadoRound.Jogador1;
            Pontos1++;
        }
        else if (diferenca < 0)
        {
            Resultado = ResultadoRound.Jogador2;
            Pontos2++;
        }
        else Resultado = ResultadoRound.Empate;
    }
}

internal enum ResultadoRound { EmAndamento, Empate, Jogador1, Jogador2 }
