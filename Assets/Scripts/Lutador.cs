using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Base de quem luta (jogador e bosses): vida, física simples de arena, animação por quadros e reação a golpes.
/// O transform fica nos PÉS do personagem; o chão da arena é y = 0.
public class Lutador : MonoBehaviour
{
    public static readonly List<Lutador> Todos = new List<Lutador>();
    public static float LimiteArena = 7f;     // paredes em -Limite e +Limite (definido pela fase)

    // escala do quadro de 256 px (importado a 128 PPU) e altura do centro do quadro em relação aos pés
    const float ESCALA_SPRITE = 2.5f;
    const float CENTRO_SPRITE = 1.016f;
    const float GRAVIDADE = 28f;

    [Header("Lutador")]
    public string nome = "Lutador";
    public int time;                    // 0 = jogador, 1 = boss
    public int vidaMax = 100;
    public int vida;
    public float velocidade = 4.5f;
    public float forcaPulo = 10f;
    public Vector2 tamanho = new Vector2(0.8f, 1.7f);
    public bool usa4Elementos;          // só Marcelo e Davi
    public Elemento elemento;

    public int Direcao { get; protected set; } = 1;
    public bool Morto { get { return vida <= 0; } }
    public bool NoChao { get; private set; } = true;
    public bool Congelado { get { return Time.time < congeladoAte; } }
    public bool Atordoado { get { return Time.time < atordoadoAte || Congelado; } }
    public Bounds Caixa { get { return new Bounds(transform.position + Vector3.up * tamanho.y * 0.5f, tamanho); } }
    public Vector2 Centro { get { return (Vector2)transform.position + Vector2.up * tamanho.y * 0.55f; } }

    public Vector2 vel;
    protected SpriteRenderer sr;
    protected Transform visual;
    protected Color tinta = Color.white;
    protected float congeladoAte, atordoadoAte, invulneravelAte, piscarAte, golpeAte;

    DadosAtaque[] ataque;
    Sprite[] posesAtaque;
    int direcaoAtaque;
    float inicioAtaque, impactoAtaque, fimAtaque, proximoAtaque;
    float? alvoAtaque;
    bool golpeLancado;
    SpriteRenderer marcaAtaque;

    public bool EmAtaque => ataque != null;
    public bool PodeAtacar => !Morto && !Atordoado && !EmAtaque && Time.time >= proximoAtaque;
    public float OrigemGolpe => 0.78f + (EscalaVisual - 1f) * 1.25f;
    protected virtual float EscalaVisual => 1f;

    string skin;
    Sprite[] animAtual; string nomeAnim; float animT;
    static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

    protected virtual bool ResisteRecuo { get { return false; } }
    protected virtual float MultRecuo { get { return 1f; } }
    protected virtual float InvulAposDano { get { return 0f; } }
    protected virtual int ModificarDano(int d) { return d; }
    public virtual void AoAcertar(int dano) { }

    protected void Montar(string skinPasta, Color cor, int ordem)
    {
        skin = skinPasta; tinta = cor;
        var v = new GameObject("Visual");
        v.transform.SetParent(transform, false);
        v.transform.localPosition = new Vector3(0f, CENTRO_SPRITE * EscalaVisual, 0f);
        v.transform.localScale = Vector3.one * (ESCALA_SPRITE * EscalaVisual);
        visual = v.transform;
        sr = v.AddComponent<SpriteRenderer>();
        sr.sortingOrder = ordem;
        vida = vidaMax;
        TrocarAnim("Idle");
        if (animAtual.Length > 0) sr.sprite = animAtual[0];
    }

    void OnEnable() { Todos.Add(this); }
    void OnDisable() { Todos.Remove(this); CancelarAtaque(); }

    public static Sprite[] Quadros(string skin, string anim)
    {
        string chave = skin + "/" + anim;
        Sprite[] s;
        if (cache.TryGetValue(chave, out s)) return s;
        s = Resources.LoadAll<Sprite>("Personagens/" + chave).OrderBy(x => x.name).ToArray();
        foreach (var q in s) if (q.texture) q.texture.filterMode = FilterMode.Point;
        cache[chave] = s;
        return s;
    }

    protected virtual void Update()
    {
        Fisica();
        AtualizarAtaque();
        Animar();
        Colorir();
    }

    void Fisica()
    {
        float dt = Time.deltaTime;
        if (Atordoado || Morto) vel.x = Mathf.MoveTowards(vel.x, 0f, 18f * dt);
        vel.y -= GRAVIDADE * dt;
        Vector3 p = transform.position + (Vector3)(vel * dt);
        if (p.y <= 0f) { p.y = 0f; if (vel.y < 0f) vel.y = 0f; NoChao = true; }
        else NoChao = false;
        float lim = LimiteArena - tamanho.x * 0.5f;
        p.x = Mathf.Clamp(p.x, -lim, lim);
        transform.position = p;
    }

    public void Mover(float x)
    {
        if (Atordoado || Morto || EmAtaque) return;
        vel.x = x * velocidade;
    }

    public void Pular()
    {
        if (NoChao && !Atordoado && !Morto && !EmAtaque) { vel.y = forcaPulo; NoChao = false; }
    }

    public void Olhar(int d) { if (d != 0 && !EmAtaque) Direcao = d > 0 ? 1 : -1; }

    protected bool PrepararAtaque(DadosAtaque golpe, float? alvoArea = null)
    {
        return PrepararAtaque(new[] { golpe }, alvoArea);
    }

    protected bool PrepararAtaque(DadosAtaque[] golpes, float? alvoArea = null)
    {
        if (!PodeAtacar) return false;
        var principal = golpes[0];
        ataque = golpes;
        direcaoAtaque = Direcao;
        alvoAtaque = alvoArea;
        inicioAtaque = Time.time;
        impactoAtaque = inicioAtaque + principal.preparo;
        fimAtaque = impactoAtaque + principal.recuperacao;
        proximoAtaque = fimAtaque;
        foreach (var golpe in golpes)
            proximoAtaque = Mathf.Max(proximoAtaque, impactoAtaque + golpe.recarga);
        golpeLancado = false;
        vel.x = 0f;
        posesAtaque = PosesDeCombate.Quadros(skin, principal.elemento, principal.pesado, direcaoAtaque);
        if (principal.tipo == TipoAtaque.Area && principal.pesado)
        {
            float x = alvoArea ?? transform.position.x + direcaoAtaque * principal.distancia;
            marcaAtaque = PosesDeCombate.MarcarChao(Ataques.AlvoNoChao(x), principal.tamanhoArea.x,
                principal.espiritual ? new Color(0.88f, 0.54f, 1f) : Elementos.Cor(principal.elemento));
        }
        Animar();
        return true;
    }

    protected void CancelarAtaque()
    {
        ataque = null;
        posesAtaque = null;
        LimparMarca();
    }

    void LimparMarca()
    {
        if (marcaAtaque == null) return;
        marcaAtaque.gameObject.SetActive(false);
        Destroy(marcaAtaque.gameObject);
        marcaAtaque = null;
    }

    void AtualizarAtaque()
    {
        if (!EmAtaque) return;
        if (Morto || Atordoado || !Jogo.Rodando)
        {
            // Na pausa, o tempo e a pose ficam congelados até a luta voltar.
            if (Morto || Atordoado || Jogo.Inst == null || Jogo.Inst.estado != EstadoJogo.Pausado)
                CancelarAtaque();
            return;
        }
        if (!golpeLancado && Time.time >= impactoAtaque)
        {
            golpeLancado = true;
            LimparMarca();
            golpeAte = Time.time + 0.12f;
            foreach (var golpe in ataque) Ataques.Lancar(golpe, this, direcaoAtaque, alvoAtaque);
        }
        if (Time.time >= fimAtaque) CancelarAtaque();
    }

    /// Retorna true se o golpe contou.
    public virtual bool ReceberDano(int dano, Elemento e, Vector2 forca, Lutador atacante)
    {
        if (Morto || Time.time < invulneravelAte) return false;
        if (!usa4Elementos && e == Elementos.Oposto(elemento)) dano *= 2;   // fraqueza do boss
        dano = Mathf.Max(1, ModificarDano(dano));

        vida = Mathf.Max(0, vida - dano);
        piscarAte = Time.time + 0.15f;
        invulneravelAte = Time.time + InvulAposDano;
        if (e == Elemento.Agua) congeladoAte = Time.time + (time == 0 ? 0.2f : 0.4f);   // congelamento curto
        if (e == Elemento.Ar) forca *= 1.6f;
        if (!ResisteRecuo && forca != Vector2.zero)
        {
            vel = forca * MultRecuo;
            atordoadoAte = Time.time + 0.25f;
        }
        if (atacante != null) atacante.AoAcertar(dano);
        if (Morto) vel = new Vector2(-Direcao * 3f, 6f);
        return true;
    }

    void TrocarAnim(string anim)
    {
        string lado = Direcao > 0 ? "side_right" : "side_left";
        string n = anim + "_" + lado;
        if (n == nomeAnim) return;
        var q = Quadros(skin, n);
        if (q.Length == 0) q = Quadros(skin, "Idle_" + lado);
        nomeAnim = n; animAtual = q; animT = 0f;
    }

    void Animar()
    {
        if (sr == null) return;
        string a = !NoChao ? "Run" : Mathf.Abs(vel.x) > 0.1f && !Atordoado ? "Walk" : "Idle";
        if (Morto) a = "Idle";
        TrocarAnim(a);
        float fps = a == "Idle" ? 7f : a == "Walk" ? 10f : 12f;
        animT += Time.deltaTime;
        if (animAtual != null && animAtual.Length > 0)
            sr.sprite = animAtual[Morto ? 0 : (int)(animT * fps) % animAtual.Length];

        if (EmAtaque && posesAtaque.Length > 0)
        {
            int preparo = ataque[0].pesado ? 3 : 2;
            int indice = Time.time < impactoAtaque
                ? Mathf.Min(preparo - 1, (int)(Mathf.InverseLerp(inicioAtaque, impactoAtaque, Time.time) * preparo))
                : Mathf.Min(posesAtaque.Length - 1, preparo + (int)(Mathf.InverseLerp(impactoAtaque, fimAtaque, Time.time) * 2f));
            sr.sprite = posesAtaque[indice];
        }

        // caído quando morre; pequeno avanço ao golpear
        visual.localRotation = Quaternion.Euler(0f, 0f, Morto ? 90f * Direcao : 0f);
        float avanco = Time.time < golpeAte ? 0.15f * Direcao : 0f;
        visual.localPosition = new Vector3(avanco, Morto ? 0.45f : CENTRO_SPRITE * EscalaVisual, 0f);
    }

    protected virtual Color CorAtual()
    {
        if (Morto) return new Color(tinta.r * 0.6f, tinta.g * 0.6f, tinta.b * 0.6f, 1f);
        if (Time.time < piscarAte) return new Color(1f, 0.45f, 0.45f);
        if (Congelado) return new Color(0.55f, 0.8f, 1f);
        return tinta;
    }

    void Colorir()
    {
        if (sr == null) return;
        Color c = CorAtual();
        if (Time.time < invulneravelAte && !Morto && ((int)(Time.time * 20f) % 2 == 0)) c.a = 0.4f;
        sr.color = c;
    }
}
