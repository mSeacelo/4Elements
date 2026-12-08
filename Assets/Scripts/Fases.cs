using UnityEngine;

public class DadosFase
{
    public string titulo, boss;
    public Elemento elemento;
    public int vida;
    public Vector2 porte = new Vector2(0.8f, 2.15f);
    public bool espiritual;
    public bool cenarioVaatu;   // usa o cenário do espírito das trevas no lugar do cenário da nação

    // Trilha sonora: nome do arquivo em Assets/Resources/Musicas/ (sem a extensão).
    public string musica;
    public string musicaDespertar;   // troca para esta música quando o boss desperta (Hallison -> Vaatu)
    public float velocidade, intervalo, chanceEspecial, multiplicadorDano;

    // Fase dupla: a parceira entra na luta quando a boss principal chega à metade da vida.
    public string parceira;
    public int vidaParceira;
    public float intervaloParceira;

    public string Guardioes { get { return string.IsNullOrEmpty(parceira) ? boss : boss + " e " + parceira; } }
}

/// As fases, na ordem em que são jogadas. Troque aqui a ordem ou o elemento de cada boss.
/// O cenário de cada fase é o da nação do elemento do boss (CenarioAnimado).
/// A fase de Hallison usa o cenário de Vaatu (eclipse e o símbolo do espírito das trevas).
public static class Fases
{
    public static readonly DadosFase[] Lista =
    {
        new DadosFase { titulo = "Templo dos Ventos", boss = "Yuri", elemento = Elemento.Ar, musica = "Nacao_Ar",
            vida = 140, velocidade = 3.4f, intervalo = 1.9f, chanceEspecial = 0.25f, multiplicadorDano = 1f },

        // Gêmeas do Fogo: a Duda só aparece quando a Clara fica com metade da vida.
        new DadosFase { titulo = "Ninho das Gêmeas", boss = "Clara", elemento = Elemento.Fogo, musica = "Agni_Kai",
            vida = 150, porte = new Vector2(0.8f, 2.10f), velocidade = 3.5f, intervalo = 1.8f, chanceEspecial = 0.28f, multiplicadorDano = 1.05f,
            parceira = "Duda", vidaParceira = 110, intervaloParceira = 2.3f },

        new DadosFase { titulo = "Cripta de Pedra", boss = "Everton", elemento = Elemento.Terra, musica = "Nacao_Terra",
            vida = 180, porte = new Vector2(1.16f, 2.55f), velocidade = 3.0f, intervalo = 1.7f, chanceEspecial = 0.30f, multiplicadorDano = 1.1f },

        new DadosFase { titulo = "Santuário das Marés", boss = "Emerson", elemento = Elemento.Agua, musica = "Nacao_Agua",
            vida = 210, porte = new Vector2(0.78f, 2.55f), velocidade = 5.2f, intervalo = 1.5f, chanceEspecial = 0.35f, multiplicadorDano = 1.15f },

        new DadosFase { titulo = "Trono do Eclipse", boss = "Hallison", elemento = Elemento.Fogo,
            musica = "Nacao_Fogo", musicaDespertar = "Vaatu",
            vida = 240, espiritual = true, cenarioVaatu = true, porte = new Vector2(0.83f, 2.62f), velocidade = 3.6f, intervalo = 1.3f, chanceEspecial = 0.40f, multiplicadorDano = 1.2f },
    };

    // A tela mostra 180 px de arte a 20 PPU (9 unidades de altura). O chão fica em y = 0.
    public const int H = 180, PPU = 20;

    /// Dados da parceira (mesmo elemento, ataca com menos frequência).
    public static DadosFase Parceira(DadosFase f)
    {
        return new DadosFase
        {
            titulo = f.titulo, boss = f.parceira, elemento = f.elemento,
            vida = f.vidaParceira, porte = f.porte, velocidade = f.velocidade * 1.05f, intervalo = f.intervaloParceira,
            chanceEspecial = f.chanceEspecial, multiplicadorDano = f.multiplicadorDano
        };
    }
}
