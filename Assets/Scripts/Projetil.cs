using System.Collections.Generic;
using UnityEngine;

/// Projétil elemental animado: voa repetindo os quadros de viagem e toca o impacto ao acertar.
/// Projéteis de lados opostos que se encontram se anulam.
public class Projetil : MonoBehaviour
{
    public static readonly List<Projetil> Ativos = new List<Projetil>();

    public int Time_ { get; private set; }      // time do dono (0 jogador, 1 boss)
    public bool Explodindo { get; private set; }
    public float Raio { get { return d.raio; } }
    public int Dir { get; private set; }

    DadosAtaque d; Elemento e; Lutador dono;
    Sprite[] quadros; AnimacaoQuadros anim; SpriteRenderer sr;
    float percorreu;
    const int QuadrosViagem = 5;
    readonly HashSet<Lutador> atingidos = new HashSet<Lutador>();

    public static Projetil Criar(DadosAtaque d, Elemento e, Lutador dono, Vector2 pos, int dir)
    {
        var go = new GameObject("Proj_" + d.pasta);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * d.escala;

        var p = go.AddComponent<Projetil>();
        p.d = d; p.e = e; p.dono = dono; p.Dir = dir; p.Time_ = dono.time;
        p.sr = go.AddComponent<SpriteRenderer>();
        p.sr.sortingOrder = 20;
        p.sr.flipX = dir < 0;
        p.quadros = Ataques.Quadros(d);
        p.anim = go.AddComponent<AnimacaoQuadros>();
        if (p.quadros.Length > 0)
            p.anim.Tocar(p.quadros, 0, Mathf.Clamp(QuadrosViagem, 1, p.quadros.Length), d.Fps, true);
        else { p.sr.sprite = Elementos.Circulo(); p.sr.color = Elementos.Cor(e); go.transform.localScale = Vector3.one * d.raio * 2f; }
        return p;
    }

    void OnEnable() { Ativos.Add(this); }
    void OnDisable() { Ativos.Remove(this); }

    void Update()
    {
        if (Explodindo || !Jogo.Rodando) return;
        float passo = Mathf.Min(d.velocidade * Time.deltaTime, d.alcance - percorreu);
        float anterior = transform.position.x;
        transform.position += new Vector3(Dir * passo, 0f, 0f);
        percorreu += passo;

        Vector2 c = transform.position;
        foreach (var l in Lutador.Todos.ToArray())
        {
            if (l.time == Time_ || l.Morto || atingidos.Contains(l)) continue;
            if (!Toca(c, anterior, d.raio, l.Caixa)) continue;
            atingidos.Add(l);
            l.ReceberDano(d.dano, e, new Vector2(Dir * d.empurrao, d.empurrao > 0f ? 2f : 0f), dono);
            if (!d.atravessa) { Explodir(); return; }
        }

        foreach (var p in Ativos.ToArray())
        {
            if (p == this || p.Time_ == Time_ || p.Explodindo) continue;
            if (Vector2.Distance(c, p.transform.position) < d.raio + p.Raio) { p.Explodir(); Explodir(); return; }
        }
        if (percorreu >= d.alcance || Mathf.Abs(c.x) > Lutador.LimiteArena + 0.3f) Explodir();
    }

    static bool Toca(Vector2 c, float anterior, float r, Bounds b)
    {
        float maisProximo = Mathf.Clamp(b.center.x, Mathf.Min(anterior, c.x), Mathf.Max(anterior, c.x));
        float x = Mathf.Clamp(maisProximo, b.min.x, b.max.x);
        float y = Mathf.Clamp(c.y, b.min.y, b.max.y);
        return new Vector2(maisProximo - x, c.y - y).sqrMagnitude <= r * r;
    }

    public void Explodir()
    {
        if (Explodindo) return;
        Explodindo = true;
        int viagem = Mathf.Clamp(QuadrosViagem, 1, Mathf.Max(1, quadros.Length));
        if (quadros.Length > viagem)
            anim.Tocar(quadros, viagem, quadros.Length, d.Fps + 4f, false, () => Destroy(gameObject));
        else Destroy(gameObject);
    }
}
