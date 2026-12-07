using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum TipoAtaque { Projetil, Area }

/// Dados de um ataque elemental, incluindo a duração da preparação e da recuperação.
/// Os quadros ficam em Assets/Resources/Efeitos/<pasta>/001.png, 002.png...
public class DadosAtaque
{
    public string pasta;
    public TipoAtaque tipo;
    public int dano;
    public float escala = 2.6f;         // tamanho do efeito na cena (quadro de 64 px a 100 PPU)
    public float fps = 12f;
    public float recarga = 0.4f;
    public float preparo = 0.12f, recuperacao = 0.16f;
    public bool pesado, espiritual;
    public Elemento elemento;

    // Projétil: quadros [0, quadrosViagem) repetem enquanto voa; o resto é o impacto.
    public int quadrosViagem = 5;
    public float velocidade = 10f;
    public float empurrao = 2f;
    public bool atravessa;
    public float alturaDisparo = 0f;    // em relação ao centro do corpo
    public float raio = 0.35f;

    // Área: surge no chão; dá dano entre os quadros ativos.
    public float distancia = 1.8f;
    public int ativoDe = 1, ativoAte = 6;
    public Vector2 tamanhoArea = new Vector2(1.2f, 1.6f);
    public Vector2 forcaArea = new Vector2(3f, 5f);
}

public static class Ataques
{
    static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

    public static Sprite[] Quadros(string pasta)
    {
        Sprite[] s;
        if (cache.TryGetValue(pasta, out s)) return s;
        s = Resources.LoadAll<Sprite>("Efeitos/" + pasta).OrderBy(x => x.name).ToArray();
        foreach (var q in s) if (q.texture) q.texture.filterMode = FilterMode.Point;
        if (s.Length == 0) Debug.LogWarning("Sem quadros em Resources/Efeitos/" + pasta);
        cache[pasta] = s;
        return s;
    }

    public static DadosAtaque Criar(Elemento elemento, bool pesado, bool espiritual = false)
    {
        DadosAtaque golpe = espiritual ? Espiritual(pesado) : pesado ? Pesado(elemento) : Leve(elemento);
        golpe.elemento = elemento;
        golpe.pesado = pesado;
        golpe.espiritual = espiritual;
        if (pesado)
        {
            golpe.preparo = espiritual ? 0.72f : 0.42f;
            golpe.recuperacao = 0.30f;
        }
        return golpe;
    }

    static DadosAtaque Leve(Elemento e)
    {
        switch (e)
        {
            case Elemento.Ar:    return new DadosAtaque { pasta = "Ar_Wind", tipo = TipoAtaque.Projetil, dano = 4, velocidade = 13f, empurrao = 6f, atravessa = true, recarga = 0.3f };
            case Elemento.Terra: return new DadosAtaque { pasta = "Terra_Rocks", tipo = TipoAtaque.Projetil, dano = 7, velocidade = 7f, empurrao = 3f, alturaDisparo = -0.6f, raio = 0.35f, recarga = 0.5f };
            case Elemento.Agua:  return new DadosAtaque { pasta = "Agua_Water", tipo = TipoAtaque.Projetil, dano = 5, velocidade = 10f, empurrao = 1f, recarga = 0.4f };
            default:             return new DadosAtaque { pasta = "Fogo_FireBall", tipo = TipoAtaque.Projetil, dano = 6, velocidade = 14f, empurrao = 2f, recarga = 0.4f };
        }
    }

    static DadosAtaque Pesado(Elemento e)
    {
        switch (e)
        {
            case Elemento.Ar:    return new DadosAtaque { pasta = "Ar_Tornado", tipo = TipoAtaque.Area, dano = 9, escala = 3.5f, distancia = 2f, ativoDe = 0, ativoAte = 6, tamanhoArea = new Vector2(1.2f, 2f), forcaArea = new Vector2(3f, 9f), recarga = 1f };
            case Elemento.Terra: return new DadosAtaque { pasta = "Terra_EarthSpikes", tipo = TipoAtaque.Area, dano = 11, escala = 3f, distancia = 2.2f, ativoDe = 2, ativoAte = 6, tamanhoArea = new Vector2(1.8f, 1.2f), forcaArea = new Vector2(2f, 7f), recarga = 1.1f };
            case Elemento.Agua:  return new DadosAtaque { pasta = "Agua_Mare", tipo = TipoAtaque.Projetil, dano = 10, quadrosViagem = 6, escala = 4f, velocidade = 7f, empurrao = 3f, atravessa = true, raio = 0.6f, recarga = 0.9f };
            default:             return new DadosAtaque { pasta = "Fogo_Fornalha", tipo = TipoAtaque.Projetil, dano = 13, quadrosViagem = 6, escala = 4f, velocidade = 9f, empurrao = 5f, raio = 0.6f, recarga = 1f };
        }
    }

    static DadosAtaque Espiritual(bool pesado)
    {
        if (!pesado)
            return new DadosAtaque { pasta = "Espirito_Orbe", tipo = TipoAtaque.Projetil, dano = 7,
                escala = 3.1f, velocidade = 12f, atravessa = true, quadrosViagem = 6, recarga = 0.6f };

        return new DadosAtaque { pasta = "Espirito_Eclipse", tipo = TipoAtaque.Area, dano = 16,
            escala = 4.5f, distancia = 2.8f, ativoDe = 2, ativoAte = 6, fps = 13,
            tamanhoArea = new Vector2(2.1f, 3f), forcaArea = new Vector2(4f, 8f), recarga = 1.3f };
    }

    public static float AlvoNoChao(float x)
    {
        float limite = Mathf.Max(0f, Lutador.LimiteArena - 0.5f);
        return Mathf.Clamp(x, -limite, limite);
    }

    public static void Lancar(DadosAtaque d, Lutador dono, int dir, float? alvoArea)
    {
        if (d.tipo == TipoAtaque.Projetil)
        {
            Vector2 pos = dono.Centro + new Vector2(dir * dono.OrigemGolpe, d.alturaDisparo);
            Projetil.Criar(d, d.elemento, dono, pos, dir);
        }
        else
        {
            float x = alvoArea ?? dono.transform.position.x + dir * d.distancia;
            AtaqueArea.Criar(d, d.elemento, dono, AlvoNoChao(x), dir);
        }
    }
}
