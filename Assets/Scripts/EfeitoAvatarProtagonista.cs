using System.Collections.Generic;
using UnityEngine;

// Visual do Estado Avatar (tecla G), em pixel art gerada por código:
//  - olhos brilhando em branco-azulado sobre a foto
//  - contorno de energia em volta do corpo
//  - esfera de ar translúcida com redemoinhos girando
//  - anel de fogo, anel de água, pedras e correntes de ar orbitando
//  - explosão de luz ao ativar e fade ao terminar
// Uso:  EfeitoAvatarProtagonista.Ligar(gameObject);     ao entrar no estado
//       EfeitoAvatarProtagonista.Desligar(gameObject);  ao sair
// A leitura do quadro acompanha o deslocamento do retrato entre poses.
public class EfeitoAvatarProtagonista : MonoBehaviour
{
    // Pontos de referência nos retratos atuais, medidos em pixels a partir do topo.
    bool davi;
    readonly System.Random aleatorio = new System.Random();
    readonly List<Sprite> spritesGerados = new List<Sprite>();

    SpriteRenderer corpo;
    Transform raiz, centroTr;
    SpriteRenderer brilho, esfera, onda;
    readonly SpriteRenderer[] olhos = new SpriteRenderer[2];
    Material matSilhueta;

    class Orbital { public SpriteRenderer sr; public float ang, vel, a, b, incl, giro, escala, fase; public int tipo; }
    readonly List<Orbital> orbitais = new List<Orbital>();

    Vector2 centro; float raio, ppuFx, t, alfa, tempoOnda;
    bool encerrando;

    struct Info { public bool ok; public Rect caixa; public float cabecaX; }
    static readonly Dictionary<Sprite, Info> cache = new Dictionary<Sprite, Info>();

    public static EfeitoAvatarProtagonista Ligar(GameObject lutador)
    {
        var e = lutador.GetComponent<EfeitoAvatarProtagonista>();
        if (e == null) e = lutador.AddComponent<EfeitoAvatarProtagonista>();
        e.Iniciar();
        return e;
    }

    public static void Desligar(GameObject lutador)
    {
        var e = lutador.GetComponent<EfeitoAvatarProtagonista>();
        if (e != null) e.encerrando = true;
    }

    // ======================================================================
    void Iniciar()
    {
        encerrando = false;
        tempoOnda = 0f;
        if (raiz != null) return; // já estava ligado: só reinicia a onda de luz

        corpo = GetComponent<SpriteRenderer>();
        if (corpo == null) corpo = GetComponentInChildren<SpriteRenderer>();
        if (corpo == null || corpo.sprite == null) { Debug.LogWarning("EfeitoAvatarProtagonista: SpriteRenderer não encontrado."); Destroy(this); return; }

        davi = GetComponent<Jogador>()?.personagem == Personagem.Davi;
        var sp = corpo.sprite;
        ppuFx = sp.pixelsPerUnit / 4f; // 1 pixel de arte = 4 pixels do quadro (sprites ampliados 4x)
        var info = Ler(sp);
        if (info.ok)
        {
            centro = new Vector2((info.caixa.center.x - sp.pivot.x) / sp.pixelsPerUnit, (info.caixa.center.y - sp.pivot.y) / sp.pixelsPerUnit);
            raio = info.caixa.height / sp.pixelsPerUnit * 0.62f;
        }
        else
        {
            var b = sp.bounds;
            centro = b.center;
            raio = b.size.y * 0.42f;
        }

        orbitais.Clear();
        raiz = new GameObject("EstadoAvatarFX").transform;
        raiz.SetParent(corpo.transform, false);
        centroTr = new GameObject("Centro").transform;
        centroTr.SetParent(raiz, false);

        // contorno de energia (silhueta do próprio quadro)
        var sh = Shader.Find("GUI/Text Shader");
        if (sh != null) matSilhueta = new Material(sh);
        brilho = NovoSR("Contorno", sp, corpo.sortingOrder - 1, raiz);
        if (matSilhueta != null) brilho.sharedMaterial = matSilhueta;

        // esfera de ar
        esfera = NovoSR("Esfera", SpriteEsfera(), corpo.sortingOrder + 3, centroTr);
        // onda de luz da ativação
        onda = NovoSR("Onda", SpriteAnel(), corpo.sortingOrder + 6, centroTr);

        // olhos
        var spOlho = SpriteOlho(sp.pixelsPerUnit / 2f);
        for (int i = 0; i < 2; i++) olhos[i] = NovoSR("Olho" + i, spOlho, corpo.sortingOrder + 7, raiz);

        // anel de fogo
        var chama = SpriteChama();
        for (int i = 0; i < 18; i++)
            orbitais.Add(new Orbital { sr = NovoSR("Fogo", chama, 0, centroTr), tipo = 0, ang = i * 20f, vel = 150f, a = raio * 1.3f, b = raio * 0.2f, incl = -14f, fase = i * 1.7f });
        // anel de água (gotas encostadas formando uma faixa)
        var gota = SpriteGota();
        for (int i = 0; i < 30; i++)
            orbitais.Add(new Orbital { sr = NovoSR("Agua", gota, 0, centroTr), tipo = 1, ang = i * 12f, vel = -175f, a = raio * 1.12f, b = raio * 0.3f, incl = 42f, fase = i });
        // pedras
        for (int i = 0; i < 6; i++)
            orbitais.Add(new Orbital
            {
                sr = NovoSR("Pedra", SpritePedra(5 + i % 3, i), 0, centroTr), tipo = 2, ang = i * 60f + Sortear(-15f, 15f),
                vel = Sortear(55f, 95f) * (i % 2 == 0 ? 1 : -1), a = raio * Sortear(1.05f, 1.35f), b = raio * Sortear(0.35f, 0.6f),
                incl = Sortear(-35f, 35f), giro = Sortear(-200f, 200f), fase = i
            });
        // correntes de ar
        var risco = SpriteRisco();
        for (int i = 0; i < 8; i++)
            orbitais.Add(new Orbital
            {
                sr = NovoSR("Ar", risco, 0, centroTr), tipo = 3, ang = i * 45f, vel = 320f * (i % 2 == 0 ? 1 : -1),
                a = raio * Sortear(0.6f, 0.9f), b = raio * Sortear(0.15f, 0.5f), incl = Sortear(-60f, 60f), fase = i
            });

        alfa = 0f;
        LateUpdate();
    }

    SpriteRenderer NovoSR(string nome, Sprite sp, int ordem, Transform pai)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingLayerID = corpo.sortingLayerID;
        sr.sortingOrder = ordem;
        return sr;
    }

    // ======================================================================
    void LateUpdate()
    {
        if (raiz == null || corpo == null) return;
        float dt = Time.deltaTime;
        t += dt;
        alfa = encerrando ? alfa - dt / 0.4f : Mathf.Min(1f, alfa + dt / 0.25f);
        if (encerrando && alfa <= 0f) { Limpar(); return; }

        var sp = corpo.sprite;
        if (sp == null) return;
        var info = Ler(sp);
        if (info.ok) centro = (info.caixa.center - sp.pivot) / sp.pixelsPerUnit;

        bool flip = corpo.flipX;
        float sx = flip ? -1f : 1f;
        centroTr.localPosition = new Vector3(centro.x * sx, centro.y + Mathf.Sin(t * 2.2f) * raio * 0.03f, 0f);
        int ordem = corpo.sortingOrder;

        // contorno: cópia do quadro atual, em silhueta, um pouco maior
        brilho.sprite = sp; brilho.flipX = corpo.flipX; brilho.flipY = corpo.flipY;
        brilho.sortingOrder = ordem - 1;
        float pulso = 0.5f + 0.5f * Mathf.Sin(t * 6f);
        tempoOnda += dt;
        float extra = Mathf.Clamp01(1f - tempoOnda / 0.6f); // clarão inicial
        float esc = 1.08f + 0.03f * pulso + 0.1f * extra;
        brilho.transform.localScale = new Vector3(esc, esc, 1f);
        brilho.transform.localPosition = new Vector3(centro.x * sx, centro.y, 0f) * (1f - esc);
        brilho.color = new Color(0.72f, 0.95f, 1f, (0.45f + 0.25f * pulso + 0.3f * extra) * alfa);

        // esfera
        float r = raio * (1f + 0.035f * Mathf.Sin(t * 3.1f));
        esfera.transform.localScale = Vector3.one * (r / raio);
        esfera.transform.localRotation = Quaternion.Euler(0, 0, -t * 40f);
        esfera.color = new Color(1f, 1f, 1f, (0.85f + 0.15f * pulso) * alfa);
        esfera.sortingOrder = ordem + 3;

        // onda de luz
        float k = Mathf.Clamp01(tempoOnda / 0.5f);
        onda.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 2.6f, k);
        onda.color = new Color(1f, 1f, 1f, (1f - k) * alfa);
        onda.enabled = k < 1f;

        // olhos
        PosicionarOlhos(sp, flip, ordem);

        // órbitas
        foreach (var o in orbitais)
        {
            o.ang += o.vel * dt;
            float th = o.ang * Mathf.Deg2Rad;
            Vector2 p = new Vector2(Mathf.Cos(th) * o.a, Mathf.Sin(th) * o.b);
            Vector2 tg = new Vector2(-Mathf.Sin(th) * o.a, Mathf.Cos(th) * o.b) * Mathf.Sign(o.vel);
            float ci = Mathf.Cos(o.incl * Mathf.Deg2Rad), si = Mathf.Sin(o.incl * Mathf.Deg2Rad);
            p = new Vector2(p.x * ci - p.y * si, p.x * si + p.y * ci);
            tg = new Vector2(tg.x * ci - tg.y * si, tg.x * si + tg.y * ci);
            bool atras = Mathf.Sin(th) > 0f;
            o.sr.sortingOrder = atras ? ordem - 2 : ordem + 5;
            o.sr.transform.localPosition = p;
            float angTg = Mathf.Atan2(tg.y, tg.x) * Mathf.Rad2Deg;
            float a = alfa * (atras ? 0.75f : 1f);
            switch (o.tipo)
            {
                case 0: // labaredas apontando para trás do movimento
                    o.sr.transform.localRotation = Quaternion.Euler(0, 0, angTg + 90f);
                    float fl = 0.8f + 0.4f * Mathf.PerlinNoise(t * 9f, o.fase);
                    o.sr.transform.localScale = new Vector3(1f, fl, 1f);
                    o.sr.color = new Color(1f, 1f, 1f, a);
                    break;
                case 1: // água esticada no sentido do giro
                    o.sr.transform.localRotation = Quaternion.Euler(0, 0, angTg);
                    o.sr.transform.localScale = new Vector3(1f + 0.25f * Mathf.Sin(t * 8f + o.fase), 1f, 1f);
                    o.sr.color = new Color(1f, 1f, 1f, a * 0.95f);
                    break;
                case 2: // pedras girando e flutuando
                    o.sr.transform.localRotation = Quaternion.Euler(0, 0, t * o.giro);
                    o.sr.transform.localPosition = (Vector3)p + new Vector3(0, Mathf.Sin(t * 2f + o.fase) * raio * 0.05f, 0);
                    o.sr.color = new Color(1f, 1f, 1f, a);
                    break;
                default: // riscos de vento dentro da esfera
                    o.sr.transform.localRotation = Quaternion.Euler(0, 0, angTg);
                    o.sr.color = new Color(1f, 1f, 1f, a * 0.6f * (0.5f + 0.5f * Mathf.Sin(t * 5f + o.fase)));
                    o.sr.sortingOrder = ordem + 4;
                    break;
            }
        }
    }

    void PosicionarOlhos(Sprite sp, bool flip, int ordem)
    {
        var info = Ler(sp);
        float ppu = sp.pixelsPerUnit;
        float sx = flip ? -1f : 1f;
        float x = info.ok ? info.cabecaX - (davi ? 1f : 0.5f) : sp.rect.width * 0.5f;
        float y = info.ok ? info.caixa.yMax - (davi ? 36f : 40f) : sp.rect.height * 0.70f;
        float meio = davi ? 11f : 12f;
        Vector2 e = new Vector2(x - meio - sp.pivot.x, y - sp.pivot.y) / ppu;
        Vector2 d = new Vector2(x + meio - sp.pivot.x, y - sp.pivot.y) / ppu;
        float pisca = 0.85f + 0.15f * Mathf.Sin(t * 11f);
        olhos[0].transform.localPosition = new Vector3(e.x * sx, e.y, 0);
        olhos[1].transform.localPosition = new Vector3(d.x * sx, d.y, 0);
        for (int i = 0; i < 2; i++)
        {
            olhos[i].color = new Color(1f, 1f, 1f, pisca * alfa);
            olhos[i].sortingOrder = ordem + 7;
        }
    }

    // Lê a caixa do conteúdo opaco e o centro da cabeça de cada quadro (fica em cache).
    Info Ler(Sprite sp)
    {
        if (sp == null) return new Info();
        if (cache.TryGetValue(sp, out var info)) return info;
        info = new Info();
        try
        {
            var tex = sp.texture;
            if (tex != null && tex.isReadable)
            {
                var r = sp.textureRect;
                int w = (int)r.width, h = (int)r.height;
                var px = tex.GetPixels((int)r.x, (int)r.y, w, h);
                int x0 = w, y0 = h, x1 = -1, y1 = -1;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (px[y * w + x].a > 0.39f)
                        {
                            if (x < x0) x0 = x; if (x > x1) x1 = x;
                            if (y < y0) y0 = y; if (y > y1) y1 = y;
                        }
                if (x1 >= 0)
                {
                    int esquerda = w, direita = 0;
                    for (int y = Mathf.Max(0, y1 - 46); y <= y1; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (px[y * w + x].a <= 0.39f) continue;
                        esquerda = Mathf.Min(esquerda, x);
                        direita = Mathf.Max(direita, x);
                    }
                    Vector2 recorte = sp.textureRectOffset;
                    info.ok = true;
                    info.caixa = new Rect(x0 + recorte.x, y0 + recorte.y, x1 - x0 + 1, y1 - y0 + 1);
                    info.cabecaX = (esquerda + direita) * 0.5f + recorte.x;
                }
            }
        }
        catch (System.Exception) { info.ok = false; }
        cache[sp] = info;
        return info;
    }

    float Sortear(float de, float ate) => Mathf.Lerp(de, ate, (float)aleatorio.NextDouble());

    void Limpar() => Destroy(this);

    void OnDestroy()
    {
        if (raiz != null) Destroy(raiz.gameObject);
        if (matSilhueta != null) Destroy(matSilhueta);
        foreach (var sprite in spritesGerados)
        {
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }

    // ------------------------- texturas do efeito -------------------------
    static Texture2D Tex(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp;
        var limpo = new Color32[w * h];
        t.SetPixels32(limpo);
        return t;
    }

    Sprite Fazer(Texture2D tex, float ppuSprite, Vector2? pivo = null)
    {
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivo ?? new Vector2(0.5f, 0.5f), ppuSprite);
        spritesGerados.Add(sprite);
        return sprite;
    }

    Sprite SpriteEsfera()
    {
        int R = Mathf.Max(8, Mathf.CeilToInt(raio * ppuFx));
        int n = R * 2 + 2;
        var tex = Tex(n, n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x + 0.5f - n / 2f, v = y + 0.5f - n / 2f;
                float d = Mathf.Sqrt(u * u + v * v) / R;
                if (d > 1f) continue;
                float ang = Mathf.Atan2(v, u);
                Color c = new Color(0.85f, 0.97f, 1f, 0.08f);
                float espiral = Mathf.Repeat(d * 5f + ang / (2f * Mathf.PI) * 2f, 1f);
                if (espiral < 0.09f) c.a = 0.22f;                         // redemoinhos
                if (d > 0.9f) c = new Color(1f, 1f, 1f, 0.55f);           // borda
                if (d > 0.9f && Mathf.Repeat(ang * 6f, 1f) < 0.25f) c.a = 0.8f;
                if (u < -R * 0.3f && v > R * 0.3f && d > 0.72f && d < 0.84f) c = new Color(1f, 1f, 1f, 0.45f); // reflexo
                tex.SetPixel(x, y, c);
            }
        return Fazer(tex, ppuFx);
    }

    Sprite SpriteAnel()
    {
        int R = Mathf.Max(8, Mathf.CeilToInt(raio * ppuFx * 0.6f));
        int n = R * 2 + 2;
        var tex = Tex(n, n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x + 0.5f - n / 2f, v = y + 0.5f - n / 2f;
                float d = Mathf.Sqrt(u * u + v * v);
                if (d < R && d > R - 2.2f) tex.SetPixel(x, y, new Color(0.9f, 1f, 1f, 1f));
                else if (d < R - 2.2f && d > R - 4f) tex.SetPixel(x, y, new Color(0.6f, 0.9f, 1f, 0.5f));
            }
        // escala do sprite: raio do anel = 0,6 * raio da esfera
        return Fazer(tex, ppuFx);
    }

    Sprite SpriteOlho(float ppuOlho)
    {
        // 9x5: núcleo branco, halo azul-claro
        var tex = Tex(9, 5);
        string[] m = { "..aaaaa..", ".abbbbba.", "abbwwwbba", ".abbbbba.", "..aaaaa.." };
        for (int y = 0; y < 5; y++)
            for (int x = 0; x < 9; x++)
            {
                char ch = m[y][x];
                Color c = ch == 'w' ? Color.white : ch == 'b' ? new Color(0.85f, 0.97f, 1f, 1f) : ch == 'a' ? new Color(0.5f, 0.85f, 1f, 0.45f) : Color.clear;
                tex.SetPixel(x, y, c);
            }
        return Fazer(tex, ppuOlho);
    }

    Sprite SpriteChama()
    {
        // 5x9, ponta para cima
        var tex = Tex(5, 9);
        string[] m =
        {
            "..r..", ".ror.", ".ror.", "roeor", "royor", "oyyyo", "oywyo", ".yww.", "..w.."
        };
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 5; x++)
            {
                char ch = m[8 - y][x];
                Color c = ch == 'r' ? new Color(0.85f, 0.2f, 0.08f) : ch == 'o' ? new Color(1f, 0.5f, 0.1f) : ch == 'e' ? new Color(1f, 0.65f, 0.15f)
                        : ch == 'y' ? new Color(1f, 0.85f, 0.3f) : ch == 'w' ? new Color(1f, 0.98f, 0.8f) : Color.clear;
                tex.SetPixel(x, y, c);
            }
        // base da chama no centro do anel
        return Fazer(tex, ppuFx, new Vector2(0.5f, 0.15f));
    }

    Sprite SpriteGota()
    {
        var tex = Tex(6, 4);
        string[] m = { ".bbbb.", "bccccb", "bcwwcb", ".bbbb." };
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 6; x++)
            {
                char ch = m[y][x];
                Color c = ch == 'b' ? new Color(0.2f, 0.55f, 0.95f, 0.95f) : ch == 'c' ? new Color(0.45f, 0.8f, 1f, 0.95f) : ch == 'w' ? Color.white : Color.clear;
                tex.SetPixel(x, y, c);
            }
        return Fazer(tex, ppuFx);
    }

    Sprite SpritePedra(int n, int semente)
    {
        var tex = Tex(n, n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1;
                float ang = Mathf.Atan2(v, u);
                float lim = 0.8f + 0.18f * Mathf.Sin(ang * 3 + semente);
                if (Mathf.Sqrt(u * u + v * v) > lim) continue;
                Color c = u + v > 0.4f ? new Color(0.72f, 0.52f, 0.36f) : u + v < -0.5f ? new Color(0.32f, 0.22f, 0.16f) : new Color(0.52f, 0.36f, 0.25f);
                tex.SetPixel(x, y, c);
            }
        return Fazer(tex, ppuFx);
    }

    Sprite SpriteRisco()
    {
        var tex = Tex(8, 1);
        for (int x = 0; x < 8; x++) tex.SetPixel(x, 0, new Color(1f, 1f, 1f, x / 7f));
        return Fazer(tex, ppuFx);
    }
}
