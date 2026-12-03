using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum TipoAtaque { Projetil, Area }

/// Dados de um ataque elemental. J = ataque 1, K = ataque 2.
/// Os quadros ficam em Assets/Resources/Efeitos/<pasta>/001.png, 002.png...
public class DadosAtaque
{
    public string pasta;
    public TipoAtaque tipo;
    public int dano;
    public float escala = 2.6f;         // tamanho do efeito na cena (quadro de 64 px a 100 PPU)
    public float fps = 12f;
    public float recarga = 0.4f;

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

    /// J = ataque 1 do elemento (projétil).
    public static DadosAtaque J(Elemento e)
    {
        switch (e)
        {
            case Elemento.Ar:    return new DadosAtaque { pasta = "Ar_Wind", tipo = TipoAtaque.Projetil, dano = 4, velocidade = 13f, empurrao = 6f, atravessa = true, recarga = 0.3f };
            case Elemento.Terra: return new DadosAtaque { pasta = "Terra_Rocks", tipo = TipoAtaque.Projetil, dano = 7, velocidade = 7f, empurrao = 3f, alturaDisparo = -0.6f, raio = 0.35f, recarga = 0.5f };
            case Elemento.Agua:  return new DadosAtaque { pasta = "Agua_Water", tipo = TipoAtaque.Projetil, dano = 5, velocidade = 10f, empurrao = 1f, recarga = 0.4f };
            default:             return new DadosAtaque { pasta = "Fogo_FireBall", tipo = TipoAtaque.Projetil, dano = 6, velocidade = 14f, empurrao = 2f, recarga = 0.4f };
        }
    }

    /// K = ataque 2 do elemento. Água e Fogo usam a versão carregada (maior e mais forte) da mesma animação.
    public static DadosAtaque K(Elemento e)
    {
        switch (e)
        {
            case Elemento.Ar:    return new DadosAtaque { pasta = "Ar_Tornado", tipo = TipoAtaque.Area, dano = 6, escala = 3f, distancia = 2f, ativoDe = 0, ativoAte = 6, tamanhoArea = new Vector2(1.2f, 2f), forcaArea = new Vector2(3f, 9f), recarga = 1f };
            case Elemento.Terra: return new DadosAtaque { pasta = "Terra_EarthSpikes", tipo = TipoAtaque.Area, dano = 11, escala = 3f, distancia = 2.2f, ativoDe = 2, ativoAte = 6, tamanhoArea = new Vector2(1.8f, 1.2f), forcaArea = new Vector2(2f, 7f), recarga = 1.1f };
            case Elemento.Agua:  return new DadosAtaque { pasta = "Agua_Water", tipo = TipoAtaque.Projetil, dano = 8, escala = 4f, velocidade = 7f, empurrao = 3f, atravessa = true, raio = 0.6f, recarga = 0.9f };
            default:             return new DadosAtaque { pasta = "Fogo_FireBall", tipo = TipoAtaque.Projetil, dano = 13, escala = 4f, velocidade = 9f, empurrao = 5f, raio = 0.6f, recarga = 1f };
        }
    }

    /// Lança o ataque de 'dono' para a direção em que ele olha.
    /// alvoArea (opcional) = x no chão onde um ataque de área surge (o boss usa embaixo do jogador).
    public static void Lancar(DadosAtaque d, Elemento e, Lutador dono, float? alvoArea = null)
    {
        int dir = dono.Direcao;
        if (d.tipo == TipoAtaque.Projetil)
        {
            Vector2 pos = dono.Centro + new Vector2(dir * 0.7f, d.alturaDisparo);
            Projetil.Criar(d, e, dono, pos, dir);
        }
        else
        {
            float x = alvoArea ?? dono.transform.position.x + dir * d.distancia;
            x = Mathf.Clamp(x, -Lutador.LimiteArena + 0.5f, Lutador.LimiteArena - 0.5f);
            AtaqueArea.Criar(d, e, dono, x, dir);
        }
    }
}
