using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum TipoAtaque { Projetil, Area }
public enum PosicaoAtaque { Frente, Alvo, Corpo }

public class DadosAtaque
{
    public string nome, pasta;
    public int arte, variante, dano;
    public int formaSombria = -1;
    public TipoAtaque tipo;
    public PosicaoAtaque posicao;
    public float escala, preparo, execucao, recuperacao;
    public bool pesado, espiritual, atravessa;
    public Elemento elemento;
    public float velocidade, alcance, empurrao, alturaDisparo, raio;
    public float distancia, tremor;
    public Vector2 tamanhoArea, forcaArea;

    public float Fps => 8f / execucao;
    public DadosAtaque Copiar() => (DadosAtaque)MemberwiseClone();
}

public static class Ataques
{
    static readonly Dictionary<string, Sprite[]> recursos = new Dictionary<string, Sprite[]>();
    static readonly Dictionary<int, Sprite[]> efeitos = new Dictionary<int, Sprite[]>();
    static Texture2D atlas;

    // A ordem acompanha as linhas da prancha: Ar, Terra, Água e Fogo.
    static readonly DadosAtaque[] elementais =
    {
        ModeloProjetil("Corte de Vento", 4, 15f, 5.6f, 0.28f, 3.5f, 2.2f, atravessa: true),
        ModeloProjetil("Palma dos Ventos", 5, 17f, 3.8f, 0.32f, 4.5f, 2.0f),
        Area("Chute Ascendente", 5, 1.55f, 1.65f, 1.05f, 1.5f, 5.5f),
        Area("Vórtice Tempestuoso", 11, 2.15f, 2.75f, 1.45f, 3.3f, 7f, deslize: 3.9f),
        ModeloProjetil("Canhão de Ar", 13, 12f, 8f, 0.53f, 6.5f, 3.8f, atravessa: true),
        Area("Tempestade Circular", 12, 3.7f, 2.7f, 0f, 5f, 5.2f, PosicaoAtaque.Corpo),

        ModeloProjetil("Projétil Rochoso", 6, 12f, 5.8f, 0.30f, 2.6f, 2.1f, -0.56f),
        Area("Punho de Pedra", 7, 1.65f, 1.2f, 1.05f, 3.8f, 2.4f),
        ModeloProjetil("Estilhaços Terrestres", 6, 15f, 4.2f, 0.37f, 1.6f, 2.3f, -0.34f),
        Area("Ruptura Terrestre", 15, 2.65f, 2.05f, 1.7f, 3f, 7.3f, deslize: 2.6f, tremor: 0.075f),
        ModeloProjetil("Rocha Colossal", 16, 8f, 6.4f, 0.62f, 5.3f, 3.6f, -0.4f),
        Area("Impacto Sísmico", 14, 4.2f, 0.72f, 0f, 5.3f, 4.8f, PosicaoAtaque.Corpo, tremor: 0.075f),

        ModeloProjetil("Chicote Aquático", 5, 16f, 3.7f, 0.29f, 1.4f, 2.35f),
        ModeloProjetil("Disparo Aquático", 5, 12f, 6f, 0.29f, 2.1f, 2.1f),
        ModeloProjetil("Corte das Correntes", 6, 14f, 4.8f, 0.40f, 2.1f, 2.6f, atravessa: true),
        ModeloProjetil("Onda das Marés", 13, 7.8f, 8.4f, 0.56f, 5.8f, 4.2f, -0.25f, true),
        Area("Prisão de Gelo", 12, 2.25f, 2.1f, 2.3f, 0f, 0f, PosicaoAtaque.Alvo),
        ModeloProjetil("Redemoinho das Correntes", 14, 10f, 7.5f, 0.51f, 4f, 4.1f, 0.12f, true),

        Area("Punho Flamejante", 6, 1.7f, 1.28f, 1.1f, 3f, 2f),
        Area("Chute Incandescente", 6, 1.85f, 1.65f, 1.25f, 2.7f, 4.3f),
        ModeloProjetil("Projétil de Fogo", 5, 16f, 5.8f, 0.32f, 2.3f, 2.2f),
        Area("Erupção Flamejante", 14, 2.65f, 2.8f, 2f, 4.5f, 5.3f),
        ModeloProjetil("Cometa Flamejante", 15, 10f, 7.7f, 0.56f, 5.3f, 4.1f, atravessa: true),
        Area("Turbilhão Infernal", 13, 3.4f, 2.45f, 0f, 4.8f, 4.8f, PosicaoAtaque.Corpo)
    };

    static readonly DadosAtaque[] sombrios =
    {
        ModeloProjetil("Rajada do Caos", 11, 11f, 8f, 0.52f, 4.8f, 3.9f, -0.55f),
        Area("Ruptura Espiritual", 14, 3.2f, 1.55f, 2.3f, 4.7f, 5.6f, deslize: 3.5f),
        Area("Tentáculos de Vaatu", 15, 2.6f, 3.2f, 2.5f, 3.2f, 6.5f, PosicaoAtaque.Alvo),
        Area("Pulso Sombrio", 16, 5.1f, 2.85f, 0f, 7f, 4.5f, PosicaoAtaque.Corpo),
        Area("Colapso Elemental", 9, 5.3f, 2.9f, 0f, 6f, 4f, PosicaoAtaque.Corpo)
    };

    static DadosAtaque ModeloProjetil(string nome, int dano, float velocidade, float alcance, float raio,
        float forca, float escala, float altura = 0f, bool atravessa = false)
    {
        return new DadosAtaque { nome = nome, tipo = TipoAtaque.Projetil, dano = dano, velocidade = velocidade,
            alcance = alcance, raio = raio, empurrao = forca, escala = escala, alturaDisparo = altura, atravessa = atravessa };
    }

    static DadosAtaque Area(string nome, int dano, float largura, float altura, float distancia,
        float empurrao, float elevacao, PosicaoAtaque posicao = PosicaoAtaque.Frente, float deslize = 0f, float tremor = 0f)
    {
        return new DadosAtaque { nome = nome, tipo = TipoAtaque.Area, dano = dano, posicao = posicao, distancia = distancia,
            tamanhoArea = new Vector2(largura, altura), forcaArea = new Vector2(empurrao, elevacao), velocidade = deslize, tremor = tremor };
    }

    public static DadosAtaque Criar(Elemento elemento, bool pesado, int variante = 0)
    {
        variante = Mathf.Clamp(variante, 0, 2);
        int indice = (int)elemento * 6 + (pesado ? 3 : 0) + variante;
        return Configurar(elementais[indice], elemento, pesado, variante, indice);
    }

    public static DadosAtaque CriarSombrio(int variante)
    {
        variante = Mathf.Clamp(variante, 0, 4);
        var golpe = Configurar(sombrios[variante], Elemento.Fogo, true, variante % 3, 24 + variante);
        golpe.espiritual = true;
        golpe.formaSombria = variante;
        golpe.preparo = 0.94f + 0.06f * variante;
        return golpe;
    }

    static DadosAtaque Configurar(DadosAtaque modelo, Elemento elemento, bool pesado, int variante, int arte)
    {
        var golpe = modelo.Copiar();
        golpe.elemento = elemento;
        golpe.pesado = pesado;
        golpe.variante = variante;
        golpe.arte = arte;
        golpe.pasta = "Golpe_" + arte;
        golpe.preparo = pesado ? 0.72f + variante * 0.08f : 0.13f + variante * 0.035f;
        golpe.execucao = pesado ? 0.52f : 0.24f;
        golpe.recuperacao = pesado ? 0.50f + variante * 0.055f : 0.15f + variante * 0.025f;
        return golpe;
    }

    public static Sprite[] Quadros(string pasta)
    {
        if (!recursos.TryGetValue(pasta, out var sprites))
            recursos[pasta] = sprites = Resources.LoadAll<Sprite>("Efeitos/" + pasta).OrderBy(x => x.name).ToArray();
        return sprites;
    }

    public static Sprite[] Quadros(DadosAtaque golpe)
    {
        if (efeitos.TryGetValue(golpe.arte, out var quadros)) return quadros;
        const int celula = 64, colunas = 32, total = 8;
        if (atlas == null) atlas = Resources.Load<Texture2D>("Efeitos/Elementais");
        if (atlas == null || atlas.width != 2048 || atlas.height != 512) return System.Array.Empty<Sprite>();
        quadros = new Sprite[total];
        for (int i = 0; i < total; i++)
        {
            int n = golpe.arte * total + i;
            var r = new Rect(n % colunas * celula, atlas.height - (n / colunas + 1) * celula, celula, celula);
            quadros[i] = Sprite.Create(atlas, r, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
        return efeitos[golpe.arte] = quadros;
    }

    public static float AlvoNoChao(float x, float margem = 0.5f)
    {
        float limite = Mathf.Max(0f, Lutador.LimiteArena - margem);
        return Mathf.Clamp(x, -limite, limite);
    }

    public static Vector2 CentroArea(DadosAtaque d, Lutador dono, int dir, float? alvo)
    {
        float x = dono.transform.position.x;
        if (d.posicao == PosicaoAtaque.Alvo && alvo.HasValue) x = alvo.Value;
        else if (d.posicao != PosicaoAtaque.Corpo) x += dir * d.distancia;
        float y = d.posicao == PosicaoAtaque.Alvo || d.velocidade > 0f ? 0f : dono.transform.position.y;
        return new Vector2(AlvoNoChao(x, d.tamanhoArea.x * 0.5f), y);
    }

    public static void Lancar(DadosAtaque d, Lutador dono, int dir, Vector2 origem)
    {
        if (d.tipo == TipoAtaque.Projetil)
            Projetil.Criar(d, d.elemento, dono, origem, dir);
        else
            AtaqueArea.Criar(d, d.elemento, dono, origem, dir);
    }
}

/// Preserva a próxima variação de cada afinidade e peso de forma independente.
public class RotacaoAtaques
{
    readonly int[,] proxima = new int[4, 2];

    public DadosAtaque Proximo(Elemento e, bool pesado)
    {
        int p = pesado ? 1 : 0;
        int v = proxima[(int)e, p];
        proxima[(int)e, p] = (v + 1) % 3;
        return Ataques.Criar(e, pesado, v);
    }
}
