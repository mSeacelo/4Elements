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
    float inicioAtaque, impactoAtaque, recuperaAtaque, fimAtaque;
    Vector2[] origensAtaque;
    readonly List<SpriteRenderer> marcas = new List<SpriteRenderer>();
    SpriteRenderer carga;
    bool golpeLancado;
    protected readonly RotacaoAtaques rotacao = new RotacaoAtaques();

    public bool EmAtaque => ataque != null;
    public bool PodeAtacar => !Morto && !Atordoado && !EmAtaque;
    public float OrigemGolpe => tamanho.x * 0.5f + 0.28f;
    protected virtual float EscalaVisual => 1f;
    protected virtual float AlturaLancamento => Centro.y;

    string skin;
    Sprite[] animAtual; string nomeAnim; float animT;
    static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

    protected virtual bool ResisteRecuo { get { return false; } }
    protected virtual float MultRecuo { get { return 1f; } }
    protected virtual float DuracaoCongelamento => time == 0 ? 0.2f : 0.4f;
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
        if (Jogo.Inst == null || !Jogo.Inst.EmDespertar) Fisica();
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
        inicioAtaque = Time.time;
        impactoAtaque = inicioAtaque + principal.preparo;
        recuperaAtaque = impactoAtaque + principal.execucao;
        fimAtaque = recuperaAtaque + principal.recuperacao;
        golpeLancado = false;
        vel.x = 0f;
        posesAtaque = PosesDeCombate.Quadros(skin, principal.elemento, principal.pesado, principal.variante, direcaoAtaque, principal.formaSombria);
        origensAtaque = new Vector2[golpes.Length];
        Color cor = principal.espiritual ? new Color(1f, 0.23f, 0.37f) : Elementos.Cor(principal.elemento);
        for (int i = 0; i < golpes.Length; i++)
        {
            var golpe = golpes[i];
            if (golpe.tipo != TipoAtaque.Area) continue;
            Vector2 origem = Ataques.CentroArea(golpe, this, direcaoAtaque, alvoArea);
            origensAtaque[i] = origem;
            if (principal.pesado)
            {
                var marca = PosesDeCombate.MarcarChao(origem.x, golpe.tamanhoArea.x, cor);
                marca.transform.position += Vector3.up * origem.y;
                marcas.Add(marca);
            }
        }
        if (principal.pesado)
        {
            var quadros = Ataques.Quadros(principal);
            if (quadros.Length > 0)
            {
                var objeto = new GameObject("Concentração do golpe");
                objeto.transform.SetParent(transform, false);
                objeto.transform.localPosition = new Vector3(direcaoAtaque * OrigemGolpe * 0.7f, tamanho.y * 0.55f, 0);
                carga = objeto.AddComponent<SpriteRenderer>();
                carga.sprite = quadros[0];
                carga.flipX = direcaoAtaque < 0;
                carga.sortingOrder = 19;
            }
        }
        Animar();
        return true;
    }

    public void CancelarAtaque()
    {
        ataque = null;
        posesAtaque = null;
        LimparMarca();
    }

    void LimparMarca()
    {
        foreach (var marca in marcas)
        {
            if (marca == null) continue;
            marca.gameObject.SetActive(false);
            Destroy(marca.gameObject);
        }
        marcas.Clear();
        if (carga != null)
        {
            carga.gameObject.SetActive(false);
            Destroy(carga.gameObject);
            carga = null;
        }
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
        if (carga != null)
        {
            float progresso = Mathf.InverseLerp(inicioAtaque, impactoAtaque, Time.time);
            carga.transform.localScale = Vector3.one * Mathf.Lerp(0.52f, 1.85f, progresso);
            carga.color = new Color(1, 1, 1, Mathf.Lerp(0.5f, 0.95f, progresso));
        }
        if (!golpeLancado && Time.time >= impactoAtaque)
        {
            golpeLancado = true;
            LimparMarca();
            golpeAte = Time.time + 0.12f;
            for (int i = 0; i < ataque.Length; i++)
            {
                var golpe = ataque[i];
                Vector2 origem = golpe.tipo == TipoAtaque.Area ? origensAtaque[i]
                    : new Vector2(transform.position.x + direcaoAtaque * OrigemGolpe, AlturaLancamento + golpe.alturaDisparo);
                Ataques.Lancar(golpe, this, direcaoAtaque, origem);
                if (golpe.tremor > 0f) Jogo.Inst.TremerArena(0.16f, golpe.tremor);
            }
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
        if (vida == 0) animT = 0f;
        piscarAte = Time.time + 0.15f;
        invulneravelAte = Time.time + InvulAposDano;
        if (e == Elemento.Agua) congeladoAte = Time.time + DuracaoCongelamento;   // congelamento curto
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

    protected void TrocarCorpo(string novaSkin)
    {
        skin = novaSkin;
        nomeAnim = null;
        visual.localScale = Vector3.one * (ESCALA_SPRITE * EscalaVisual);
        TrocarAnim("Idle");
        if (animAtual.Length > 0) sr.sprite = animAtual[0];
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
            int preparo = ataque[0].pesado ? 4 : 2;
            int indice;
            if (Time.time < impactoAtaque)
                indice = Mathf.Min(preparo - 1, (int)(Mathf.InverseLerp(inicioAtaque, impactoAtaque, Time.time) * preparo));
            else if (Time.time < recuperaAtaque)
                indice = preparo + (Time.time - impactoAtaque > ataque[0].execucao * 0.65f ? 1 : 0);
            else indice = posesAtaque.Length - 1;
            sr.sprite = posesAtaque[indice];
        }

        var queda = Morto && skin == "Vaatu" ? Quadros(skin, "Derrota") : null;
        if (queda != null && queda.Length > 0)
            sr.sprite = queda[Mathf.Min(queda.Length - 1, (int)(animT * 8f))];
        visual.localRotation = Quaternion.Euler(0f, 0f, Morto && queda == null ? 90f * Direcao : 0f);
        float avanco = Time.time < golpeAte ? 0.065f * Direcao : 0f;
        visual.localPosition = new Vector3(avanco, Morto && queda == null ? 0.45f : CENTRO_SPRITE * EscalaVisual, 0f);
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
