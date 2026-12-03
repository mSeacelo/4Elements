using System.Collections.Generic;
using UnityEngine;

/// Ataque que surge do chão (Tornado, Earth Spikes): toca uma vez e acerta cada
/// adversário no máximo uma vez enquanto está nos quadros ativos.
public class AtaqueArea : MonoBehaviour
{
    public static readonly List<AtaqueArea> Ativas = new List<AtaqueArea>();
    void OnEnable() { Ativas.Add(this); }
    void OnDisable() { Ativas.Remove(this); }

    DadosAtaque d; Elemento e; Lutador dono; int time;
    AnimacaoQuadros anim;
    readonly HashSet<Lutador> atingidos = new HashSet<Lutador>();

    public static AtaqueArea Criar(DadosAtaque d, Elemento e, Lutador dono, float x, int dir)
    {
        var go = new GameObject("Area_" + d.pasta);
        // o quadro de 64 px (100 PPU) tem o pivô no centro: sobe meio quadro para a base ficar no chão
        go.transform.position = new Vector3(x, 0.32f * d.escala, 0f);
        go.transform.localScale = Vector3.one * d.escala;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 20;
        sr.flipX = dir < 0;

        var a = go.AddComponent<AtaqueArea>();
        a.d = d; a.e = e; a.dono = dono; a.time = dono.time;
        a.anim = go.AddComponent<AnimacaoQuadros>();

        var q = Ataques.Quadros(d.pasta);
        if (q.Length == 0)
        {
            sr.sprite = Elementos.Circulo(); sr.color = Elementos.Cor(e);
            go.transform.localScale = new Vector3(d.tamanhoArea.x, d.tamanhoArea.y, 1f);
            go.transform.position = new Vector3(x, d.tamanhoArea.y * 0.5f, 0f);
            a.anim.Tocar(new Sprite[] { sr.sprite }, 0, 1, 2f, false, () => Destroy(go));
        }
        else a.anim.Tocar(q, 0, q.Length, d.fps, false, () => Destroy(go));
        return a;
    }

    Bounds Caixa()
    {
        return new Bounds(new Vector3(transform.position.x, d.tamanhoArea.y * 0.5f, 0f), d.tamanhoArea);
    }

    void Update()
    {
        if (anim.Atual < d.ativoDe || anim.Atual > d.ativoAte) return;
        Bounds b = Caixa();
        foreach (var l in Lutador.Todos.ToArray())
        {
            if (l.time == time || l.Morto || atingidos.Contains(l)) continue;
            if (!b.Intersects(l.Caixa)) continue;
            atingidos.Add(l);
            int lado = l.transform.position.x >= transform.position.x ? 1 : -1;
            l.ReceberDano(d.dano, e, new Vector2(d.forcaArea.x * lado, d.forcaArea.y), dono);
        }
    }

    void OnDrawGizmos()
    {
        if (d == null) return;
        Gizmos.color = Color.yellow;
        Bounds b = Caixa();
        Gizmos.DrawWireCube(b.center, b.size);
    }
}
