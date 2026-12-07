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
    float baseY;
    int dir;
    readonly HashSet<Lutador> atingidos = new HashSet<Lutador>();

    public static AtaqueArea Criar(DadosAtaque d, Elemento e, Lutador dono, Vector2 origem, int dir)
    {
        var go = new GameObject("Area_" + d.pasta);
        go.transform.position = new Vector3(origem.x, origem.y + d.tamanhoArea.y * 0.5f, 0f);
        go.transform.localScale = new Vector3(d.tamanhoArea.x / 0.64f, d.tamanhoArea.y / 0.64f, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 20;
        sr.flipX = dir < 0;

        var a = go.AddComponent<AtaqueArea>();
        a.d = d; a.e = e; a.dono = dono; a.time = dono.time; a.baseY = origem.y; a.dir = dir;
        a.anim = go.AddComponent<AnimacaoQuadros>();

        var q = Ataques.Quadros(d);
        if (q.Length == 0)
        {
            sr.sprite = Elementos.Circulo(); sr.color = Elementos.Cor(e);
            go.transform.localScale = new Vector3(d.tamanhoArea.x, d.tamanhoArea.y, 1f);
            go.transform.position = new Vector3(origem.x, origem.y + d.tamanhoArea.y * 0.5f, 0f);
            a.anim.Tocar(new Sprite[] { sr.sprite }, 0, 1, 2f, false, () => Destroy(go));
        }
        else a.anim.Tocar(q, 0, q.Length, d.Fps, false, () => Destroy(go));
        return a;
    }

    Bounds Caixa()
    {
        float altura = d.tamanhoArea.y;
        if (d.pesado && d.posicao != PosicaoAtaque.Corpo)
            altura *= Mathf.Clamp01((anim.Atual + 1) / 4f);
        return new Bounds(new Vector3(transform.position.x, baseY + altura * 0.5f, 0f),
            new Vector2(d.tamanhoArea.x * 0.87f, altura));
    }

    void Update()
    {
        if (!Jogo.Rodando) return;
        if (d.velocidade > 0f)
        {
            float x = transform.position.x + dir * d.velocidade * Time.deltaTime;
            transform.position = new Vector3(Ataques.AlvoNoChao(x, d.tamanhoArea.x * 0.5f), transform.position.y, 0);
        }
        if (anim.Atual < (d.pesado ? 2 : 1) || anim.Atual > 6) return;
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
