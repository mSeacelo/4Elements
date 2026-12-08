using System.Collections.Generic;
using UnityEngine;

// Cenário animado em pixel art, gerado por código (sem arquivos de imagem).
// Um tema por elemento, cada um com o emblema da sua nação ao fundo:
//   Fogo  -> fogo vivo atrás da arena + brasas subindo
//   Agua  -> chuva (atrás e na frente), respingos, relâmpagos e mar agitado
//   Terra -> pedras caindo do céu, impacto com poeira e detritos
//   Ar    -> ventania: rajadas, folhas voando e nuvens correndo
//   Vaatu -> (fase de Hallison) mundo espiritual das trevas: eclipse vermelho,
//            símbolo de Vaatu (desenhado no código, em SimboloVaatu), espinhos negros,
//            fendas de energia, névoa sombria e espíritos subindo em espiral
// Uso: CenarioAnimado.Criar(Elemento.Fogo);   (chão do jogo em y = 0)
//      CenarioAnimado.Criar(Elemento.Fogo, cam, true);   (cenário de Vaatu)

public class CenarioAnimado : MonoBehaviour
{
    const int ResVertical = 180;          // pixels de arte na altura da tela
    const int OrdemCeu = -100, OrdemMontanha = -90, OrdemNuvem = -85, OrdemFogo = -60,
              OrdemEmblema = -55, OrdemFundoFx = -50, OrdemChao = -40, OrdemFlash = -30, OrdemFrente = 500;

    public Elemento tema;
    public bool vaatu;
    Camera cam;
    float ppu, alturaTela, larguraTela, yBase, yTopo, t;
    int largPx;

    SpriteRenderer emblema, flash, ceu, corona;
    Vector3 escalaEmblema, posEmblema;
    float proximoPulso = 2.5f, pulso;

    // ---------- Fogo vivo (algoritmo de propagação de calor) ----------
    Texture2D texFogo; byte[] calor; Color32[] pixFogo; Color32[] paletaFogo;
    int fogoW, fogoH; float acumFogo; uint semente = 2463534242;

    // ---------- Partículas (pool próprio, sem alocação por quadro) ----------
    enum Tipo { Brasa, Chuva, Respingo, Rocha, Poeira, Detrito, Vento, Folha, Espirito, Nevoa }
    class Particula
    {
        public GameObject go; public Transform tr; public SpriteRenderer sr;
        public Tipo tipo; public Vector2 vel; public float vida, vidaMax, giro, fase, alvoY, alfa, escala;
        public bool ativa;
    }
    readonly List<Particula> particulas = new List<Particula>();
    Transform raizParticulas;
    Sprite spPixel, spPoeira, spFolha, spGota; Sprite[] spRochas;

    // ---------- Camadas que rolam (nuvens, ondas) ----------
    class Rolante { public Transform tr; public float vel, largura; }
    readonly List<Rolante> rolantes = new List<Rolante>();

    float proximoRelampago = 3f, proximaRocha = 0.5f;
    Vector3 cameraPos0;

    public static CenarioAnimado Criar(Elemento tema, Camera camera = null, bool vaatu = false)
    {
        var go = new GameObject(vaatu ? "Cenario_Vaatu" : "Cenario_" + tema);
        var c = go.AddComponent<CenarioAnimado>();
        c.tema = tema;
        c.vaatu = vaatu;
        c.cam = camera != null ? camera : Camera.main;
        c.Montar();
        return c;
    }

    // ======================================================================
    void Montar()
    {
        if (cam == null) { Debug.LogWarning("CenarioAnimado: nenhuma câmera encontrada."); return; }
        alturaTela = cam.orthographicSize * 2f;
        larguraTela = alturaTela * cam.aspect;
        ppu = ResVertical / alturaTela;
        largPx = Mathf.CeilToInt(larguraTela * ppu) + 16;
        cameraPos0 = cam.transform.position;
        transform.position = new Vector3(cameraPos0.x, 0f, 1f);
        yBase = cameraPos0.y - alturaTela / 2f;
        yTopo = cameraPos0.y + alturaTela / 2f;

        raizParticulas = new GameObject("Particulas").transform;
        raizParticulas.SetParent(transform, false);
        CriarSpritesBase();

        MontarCeu();
        MontarMontanhas();
        MontarNuvens();
        MontarChao();
        if (vaatu)
        {
            MontarEmblemaVaatu();
            MontarFlash();
            flash.color = new Color(0.8f, 0.05f, 0.1f, 0f);
            for (int i = 0; i < 60; i++) NovoEspirito(true);
            for (int i = 0; i < 26; i++) NovaNevoa(true);
            return;
        }
        MontarEmblema();

        switch (tema)
        {
            case Elemento.Fogo: MontarFogoVivo(); for (int i = 0; i < 70; i++) NovaBrasa(true); break;
            case Elemento.Agua: MontarMar(); MontarFlash(); for (int i = 0; i < 170; i++) NovaChuva(i < 45, true); break;
            case Elemento.Terra: for (int i = 0; i < 25; i++) NovaPoeiraFlutuante(true); break;
            case Elemento.Ar: for (int i = 0; i < 55; i++) NovoVento(i < 12, true); for (int i = 0; i < 18; i++) NovaFolha(true); break;
        }
    }

    // ---------------------------- utilidades ------------------------------
    float Px(float texels) => texels / ppu;

    uint Rnd() { semente ^= semente << 13; semente ^= semente >> 17; semente ^= semente << 5; return semente; }

    static Texture2D NovaTextura(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    Sprite NovoSprite(Texture2D tex, Vector2 pivo, float ppuSprite = -1f)
    {
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivo, ppuSprite > 0 ? ppuSprite : ppu);
    }

    SpriteRenderer NovoRenderer(string nome, Sprite sp, int ordem, Vector3 pos, Transform pai = null)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(pai != null ? pai : transform, false);
        go.transform.localPosition = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp; sr.sortingOrder = ordem;
        return sr;
    }

    static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

    static Color32 Mistura(Color32 a, Color32 b, float k) => Color32.Lerp(a, b, Mathf.Clamp01(k));

    // Pontilhado 4x4 (Bayer) para degradês com cara de pixel art
    static readonly float[] bayer = { 0f, 8f, 2f, 10f, 12f, 4f, 14f, 6f, 3f, 11f, 1f, 9f, 15f, 7f, 13f, 5f };
    static float Bayer(int x, int y) => (bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;

    static Color32 DegradeFaixas(Color32[] cores, float k, int x, int y)
    {
        float pos = Mathf.Clamp01(k) * (cores.Length - 1);
        int i = Mathf.Min((int)pos, cores.Length - 2);
        float f = pos - i;
        return f > Bayer(x, y) ? cores[i + 1] : cores[i];
    }

    // ------------------------------- céu ----------------------------------
    Color32[] CoresCeu()
    {
        if (vaatu) return new[] { C(150, 26, 30), C(98, 16, 34), C(58, 10, 38), C(30, 6, 28), C(12, 3, 16) };
        switch (tema)
        {
            case Elemento.Fogo: return new[] { C(255, 150, 60), C(214, 72, 30), C(140, 30, 24), C(70, 14, 20), C(30, 6, 14) };
            case Elemento.Agua: return new[] { C(96, 120, 140), C(62, 84, 108), C(40, 56, 80), C(26, 36, 58), C(14, 20, 36) };
            case Elemento.Terra: return new[] { C(232, 170, 96), C(196, 122, 66), C(146, 86, 52), C(96, 58, 40), C(52, 34, 28) };
            default: return new[] { C(236, 246, 255), C(190, 224, 248), C(140, 196, 238), C(98, 160, 222), C(70, 128, 204) };
        }
    }

    void MontarCeu()
    {
        var tex = NovaTextura(largPx, ResVertical);
        var cores = CoresCeu();
        var px = new Color32[largPx * ResVertical];
        for (int y = 0; y < ResVertical; y++)
            for (int x = 0; x < largPx; x++)
                px[y * largPx + x] = DegradeFaixas(cores, y / (float)(ResVertical - 1), x, y);
        tex.SetPixels32(px);
        ceu = NovoRenderer("Ceu", NovoSprite(tex, new Vector2(0.5f, 0f)), OrdemCeu, new Vector3(0, yBase, 0));
    }

    // ---------------------------- montanhas -------------------------------
    void MontarMontanhas()
    {
        int h = 90;
        var tex = NovaTextura(largPx, h);
        var px = new Color32[largPx * h];
        Color32 longe, perto;
        if (vaatu) { MontarEspinhosVaatu(); return; }
        switch (tema)
        {
            case Elemento.Fogo: longe = C(92, 26, 26); perto = C(44, 14, 18); break;
            case Elemento.Agua: longe = C(44, 62, 86); perto = C(26, 38, 56); break;
            case Elemento.Terra: longe = C(150, 92, 58); perto = C(98, 60, 40); break;
            default: longe = C(170, 200, 232); perto = C(120, 160, 205); break;
        }
        float semX = (int)tema * 37.1f;
        for (int x = 0; x < largPx; x++)
        {
            float hl = 26 + 34 * Mathf.PerlinNoise(x * 0.012f + semX, 1.3f) + 8 * Mathf.PerlinNoise(x * 0.05f, 4.1f);
            float hp = 10 + 22 * Mathf.PerlinNoise(x * 0.02f + semX, 7.7f) + 5 * Mathf.PerlinNoise(x * 0.09f, 2.2f);
            if (tema == Elemento.Terra) { hl = Mathf.Round(hl / 6f) * 6f; hp = Mathf.Round(hp / 4f) * 4f; } // mesas em degraus
            if (tema == Elemento.Ar) hl += 14; // picos mais altos
            for (int y = 0; y < h; y++)
            {
                Color32 c = new Color32(0, 0, 0, 0);
                if (y < hl) c = (tema == Elemento.Ar && y > hl - 6) ? C(245, 250, 255) : longe; // neve no Ar
                if (y < hp) c = perto;
                if (tema == Elemento.Fogo && y < hp && y > hp - 2 && (x * 7 + y) % 11 < 3) c = C(240, 90, 30); // veios de lava
                px[y * largPx + x] = c;
            }
        }
        tex.SetPixels32(px);
        NovoRenderer("Montanhas", NovoSprite(tex, new Vector2(0.5f, 0f)), OrdemMontanha, Vector3.zero);
    }

    // ------------------------------ nuvens --------------------------------
    void MontarNuvens()
    {
        Color32 cor, sombra; float vel; int qtd;
        if (vaatu) { cor = C(64, 14, 42, 190); sombra = C(32, 6, 26, 190); vel = 9; qtd = 5; }
        else
        switch (tema)
        {
            case Elemento.Fogo: cor = C(70, 30, 30, 200); sombra = C(40, 16, 18, 200); vel = 6; qtd = 4; break;
            case Elemento.Agua: cor = C(58, 70, 90, 235); sombra = C(34, 42, 58, 235); vel = 10; qtd = 6; break;
            case Elemento.Terra: cor = C(200, 140, 90, 150); sombra = C(160, 104, 66, 150); vel = 5; qtd = 3; break;
            default: cor = C(255, 255, 255, 235); sombra = C(214, 230, 246, 235); vel = 55; qtd = 6; break;
        }
        for (int i = 0; i < qtd; i++)
        {
            int w = 60 + (int)(Rnd() % 60), h = 14 + (int)(Rnd() % 12);
            var tex = NovaTextura(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x - w / 2f) / (w / 2f), v = (y - h * 0.35f) / (h * 0.65f);
                    float n = Mathf.PerlinNoise(x * 0.15f + i * 9, y * 0.2f) * 0.5f;
                    bool dentro = u * u + v * v * 1.2f < 0.75f + n;
                    px[y * w + x] = dentro ? (y < h * 0.35f ? sombra : cor) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px);
            float yN = Mathf.Lerp(Mathf.Max(yBase, 0) + Px(40), yTopo - Px(10), (i + 0.5f) / qtd);
            float xN = (Rnd() % 1000) / 1000f * larguraTela - larguraTela / 2f;
            var sr = NovoRenderer("Nuvem", NovoSprite(tex, new Vector2(0.5f, 0.5f)), OrdemNuvem, new Vector3(xN, yN, 0));
            rolantes.Add(new Rolante { tr = sr.transform, vel = -Px(vel * (0.7f + 0.6f * i / qtd)), largura = Px(w) });
        }
    }

    // ------------------------------- chão ---------------------------------
    void MontarChao()
    {
        if (yBase >= 0f) return;
        int h = Mathf.CeilToInt(-yBase * ppu) + 2;
        var tex = NovaTextura(largPx, h);
        var px = new Color32[largPx * h];
        Color32 a, b, borda, detalhe;
        if (vaatu) { a = C(30, 16, 26); b = C(20, 10, 18); borda = C(210, 44, 40); detalhe = C(255, 96, 40); }
        else
        switch (tema)
        {
            case Elemento.Fogo: a = C(46, 24, 26); b = C(30, 16, 20); borda = C(255, 120, 30); detalhe = C(240, 70, 20); break;
            case Elemento.Agua: a = C(70, 86, 102); b = C(50, 62, 78); borda = C(140, 170, 196); detalhe = C(90, 140, 190); break;
            case Elemento.Terra: a = C(122, 84, 56); b = C(92, 62, 42); borda = C(170, 124, 80); detalhe = C(66, 44, 30); break;
            default: a = C(206, 206, 196); b = C(176, 176, 168); borda = C(250, 250, 242); detalhe = C(140, 196, 120); break;
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < largPx; x++)
            {
                int yy = h - 1 - y; // 0 = linha do chão
                bool pedra = ((x / 24 + yy / 10) & 1) == 0;
                Color32 c = pedra ? a : b;
                if (yy % 10 == 0 || (x + (yy / 10) * 12) % 24 == 0) c = Mistura(c, C(0, 0, 0), 0.35f); // rejunte
                if (yy < 2) c = borda;
                float n = Mathf.PerlinNoise(x * 0.11f, yy * 0.11f);
                if (vaatu)
                {   // obsidiana com fendas de energia sombria (núcleo laranja, borda vermelha)
                    if (n > 0.70f && yy > 3) c = C(150, 20, 40);
                    if (n > 0.75f && yy > 3) c = detalhe;
                    px[y * largPx + x] = c;
                    continue;
                }
                if (tema == Elemento.Fogo && n > 0.72f && yy > 3) c = detalhe;                 // rachaduras de lava
                if (tema == Elemento.Agua && n > 0.70f && yy > 2 && yy < 14) c = detalhe;        // poças
                if (tema == Elemento.Terra && n > 0.68f && yy > 3) c = detalhe;                // fendas
                if (tema == Elemento.Ar && yy >= 2 && yy < 4 && (x * 13) % 7 < 3) c = detalhe; // grama
                px[y * largPx + x] = c;
            }
        tex.SetPixels32(px);
        NovoRenderer("Chao", NovoSprite(tex, new Vector2(0.5f, 1f)), OrdemChao, Vector3.zero);
    }

    // ----------------------------- emblema --------------------------------
    // Símbolos originais para cada nação (medalhão de pedra com o símbolo).
    void MontarEmblema()
    {
        const int N = 72;
        var tex = NovaTextura(N, N);
        var px = new Color32[N * N];
        Color32 disco, aro, simb, simbClaro;
        switch (tema)
        {
            case Elemento.Fogo: disco = C(60, 18, 16, 230); aro = C(200, 120, 40); simb = C(250, 110, 30); simbClaro = C(255, 220, 110); break;
            case Elemento.Agua: disco = C(20, 34, 60, 230); aro = C(120, 170, 210); simb = C(60, 150, 230); simbClaro = C(200, 236, 255); break;
            case Elemento.Terra: disco = C(60, 42, 26, 230); aro = C(180, 150, 90); simb = C(100, 170, 70); simbClaro = C(190, 230, 120); break;
            default: disco = C(230, 236, 240, 210); aro = C(230, 190, 90); simb = C(230, 150, 60); simbClaro = C(255, 230, 160); break;
        }
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                Color32 c = new Color32(0, 0, 0, 0);
                if (r < 0.97f) c = disco;
                if (r > 0.86f && r < 0.97f) c = aro;
                if (r > 0.80f && r < 0.83f) c = Mistura(aro, disco, 0.5f);
                int s = Simbolo(u * 1.25f, v * 1.25f);
                if (r < 0.8f && s == 1) c = simb;
                if (r < 0.8f && s == 2) c = simbClaro;
                px[y * N + x] = c;
            }
        tex.SetPixels32(px);
        float y0 = Mathf.Lerp(Mathf.Max(0f, yBase), yTopo, 0.5f);
        emblema = NovoRenderer("Emblema", NovoSprite(tex, new Vector2(0.5f, 0.5f)), OrdemEmblema, new Vector3(0, y0, 0));
        escalaEmblema = Vector3.one;
    }

    // 0 = vazio, 1 = símbolo, 2 = brilho interno
    int Simbolo(float u, float v)
    {
        switch (tema)
        {
            case Elemento.Fogo:
            {
                // três labaredas
                int s = Chama(u, v, 0f, -0.55f, 0.32f, 1.15f, 0f);
                s = Mathf.Max(s, Chama(u, v, -0.42f, -0.55f, 0.2f, 0.75f, 0.18f));
                s = Mathf.Max(s, Chama(u, v, 0.42f, -0.55f, 0.2f, 0.75f, -0.18f));
                if (s > 0 && Chama(u, v, 0f, -0.5f, 0.15f, 0.6f, 0f) > 0) s = 2;
                return s;
            }
            case Elemento.Agua:
            {
                // gota com duas ondas dentro
                int s = Chama(u, v, 0f, -0.3f, 0.45f, 0.95f, 0f) > 0 ? 1 : 0; // gota (ponta para cima)
                if (s == 1)
                    for (int k = 0; k < 2; k++)
                    {
                        float yo = -0.18f - k * 0.26f + 0.06f * Mathf.Sin(u * 9f);
                        if (Mathf.Abs(v - yo) < 0.06f) return 2;
                    }
                return s;
            }
            case Elemento.Terra:
            {
                // três picos sobre uma base
                if (v > -0.62f && v < -0.48f && Mathf.Abs(u) < 0.75f) return 1;
                if (Pico(u, v, 0f, -0.48f, 0.42f, 0.95f)) return Pico(u, v, 0f, -0.1f, 0.14f, 0.5f) ? 2 : 1;
                if (Pico(u, v, -0.45f, -0.48f, 0.3f, 0.55f)) return 1;
                if (Pico(u, v, 0.45f, -0.48f, 0.3f, 0.55f)) return 1;
                return 0;
            }
            default:
            {
                // três correntes de vento terminando em caracol
                for (int k = 0; k < 3; k++)
                {
                    float yo = 0.38f - k * 0.38f;
                    float ini = -0.7f + k * 0.12f, fim = 0.35f - k * 0.1f;
                    if (u > ini && u < fim && Mathf.Abs(v - (yo + 0.08f * Mathf.Sin((u - ini) * 5f))) < 0.065f) return k == 1 ? 2 : 1;
                    float cx = fim, cy = yo + 0.08f * Mathf.Sin((fim - ini) * 5f) - 0.12f;
                    float d = Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy));
                    if (d > 0.07f && d < 0.18f && !(u < cx && v < cy + 0.02f)) return k == 1 ? 2 : 1;
                }
                return 0;
            }
        }
    }

    // gota/labareda: círculo embaixo + ponta inclinada para cima
    static int Chama(float u, float v, float cx, float cy, float r, float h, float incl)
    {
        float dx = u - cx, dy = v - cy;
        if (dy < 0) return dx * dx + dy * dy < r * r ? 1 : 0;
        if (dy > h) return 0;
        float k = dy / h;
        float meio = cx + incl * k * k;
        float larg = r * Mathf.Pow(1f - k, 0.75f);
        return Mathf.Abs(u - meio) < larg ? 1 : 0;
    }

    static bool Pico(float u, float v, float cx, float baseY, float meiaLarg, float alt)
    {
        if (v < baseY || v > baseY + alt) return false;
        return Mathf.Abs(u - cx) < meiaLarg * (1f - (v - baseY) / alt);
    }

    // ------------------------------ Vaatu ---------------------------------
    // Espinhos negros do mundo espiritual, com a borda iluminada pelo eclipse.
    void MontarEspinhosVaatu()
    {
        int h = 100;
        var tex = NovaTextura(largPx, h);
        var px = new Color32[largPx * h];
        Color32 longe = C(52, 10, 30), borda = C(120, 20, 36), perto = C(14, 4, 12), brilho = C(200, 40, 40);
        for (int x = 0; x < largPx; x++)
        {
            // espinhos: dente de serra irregular sobre um relevo suave
            float dente = 1f - Mathf.Abs(Mathf.Repeat(x + 7f * Mathf.PerlinNoise(x * 0.05f, 1f), 19f) / 9.5f - 1f);
            float hl = 22 + 22 * Mathf.PerlinNoise(x * 0.012f + 91f, 1.3f) + 34 * Mathf.Pow(dente, 3f) * Mathf.PerlinNoise(x * 0.03f, 6.6f);
            float dente2 = 1f - Mathf.Abs(Mathf.Repeat(x + 5f, 13f) / 6.5f - 1f);
            float hp = 8 + 12 * Mathf.PerlinNoise(x * 0.025f + 40f, 7.7f) + 16 * Mathf.Pow(dente2, 4f) * Mathf.PerlinNoise(x * 0.06f, 3.1f);
            for (int y = 0; y < h; y++)
            {
                Color32 c = new Color32(0, 0, 0, 0);
                if (y < hl) c = y > hl - 2 ? borda : longe;
                if (y < hp) c = y > hp - 1.5f ? brilho : perto;
                px[y * largPx + x] = c;
            }
        }
        tex.SetPixels32(px);
        NovoRenderer("Espinhos", NovoSprite(tex, new Vector2(0.5f, 0f)), OrdemMontanha, Vector3.zero);
    }

    // Símbolo de Vaatu em pixel art (78x118), convertido da imagem enviada pelo usuário.
    // Linhas de cima para baixo. . vazio  p preto  v vermelho  l losango laranja  c contorno  h halo
    static readonly string[] SimboloVaatu =
    {
        "..............................................................................",
        ".......................................h......................................",
        "......................................hch.....................................",
        ".....................................hcpch....................................",
        "....................................hcppch....................................",
        "....................................hcppch....................................",
        "...................................hcppppch...................................",
        "...................................hcpppppch..................................",
        "..................................hcpppppppch.................................",
        "...............................hhhcppppppppchhh...............................",
        "............................hhhcccppppppppppccchhh............................",
        "...hhh.................hhhhhcccppppppppppppppppccchhhhh.................hhh...",
        "..hccchhhhhhhhhhhhhhhhhcccccpppppppppppvppppppppppccccchhhhhhhhhhhhhhhhhccch..",
        ".hcpppcccccccccccccccccppppppppppppppppppppppppppppppppcccccccccccccccccpppch.",
        ".hcppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppch.",
        "..hcpppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppppch.",
        "..hcpppppppppppppppppppppvvppvppppppvvvvvvvppppppppvvpppppppppppppppppppppch..",
        "...hcppppppccpppppppppppppvvvvppppvvvvppvvvvpppppvvvpppppppppppppcccpppppch...",
        "....hccccppccppcccccccpppppvvppppvvvpppppppvvppppvvpppppvcccppppchhhcppcch....",
        ".....hccpppccppchhhhhhccpppvppppvvppvvppvvppvvppppvppppcchhcpppcccccpppch.....",
        "....hcppppchcvpch.....hcpppppppvvppvvvppvvvppvvpppppppchh..hcpppppppppch......",
        "...hcpppcchhcppch.....hcppppppvvpppvvvppvvvpppvvppppppch....hcpppppppppch.....",
        "..hcpppchh.hcppch.....hcppppvpvvppppvpplpvpppppvpvppppch.....hcccppppppch.....",
        ".hcpppchh.hcppccch....hcppppvpvppvppvpllpvppvppvppppppch......hhhcpppppch.....",
        ".hcpppccchcpppvvpchhhhcppppvppvvvvpppllllpppvvvvppvppppchhhhh..hcpppppchhh....",
        "..hcpppppcpppcccpccccccppppvpppvvvppllllllpppvvpppvvppppccccchhcppppppcccch...",
        "...hccpppppppccvppppppppppvvpvvpppppllpplllppppvvpvvpppppppppccppppcppppppch..",
        "....hhcpppppppppppppppppppvvpvpppppplllpllppppppvpvvvppppppppcpppcchccccppch..",
        ".....hcppccccccccpppppvppvvvpppvvvvppllllpppvvvppppvvppvppppppppchh.hhhhcpch..",
        ".....hcppcpppppchcppppvvpvvvppvvppvvppllpppvvpvvppvvvppvppppcppch.....hcppch..",
        ".....hcppppppppchcpppppppvvvpvvpppvvppllpppvpppvvpvvvpppppppcppch....hcppch...",
        ".....hcppppcpppchhcppppppvvvppvvpvvppppppppvvpvvvpvvvppppppchcppchh.hcppch....",
        ".....hcpppppppch..hcppppppvvvppvppppvvpppvppppvpppvvpppppppchhcppcchhcppvch...",
        ".....hcpppcccch....hcpppppvvvvppppvvvvppvvvvpppppvvvpppppppch.hcpppchhcpvch...",
        ".....hcppppchh.....hcppppppvvvvvvvvvvvvvvvvvvvvvvvvppppppppchhhhcpppcchcch....",
        "......hccpppch.....hcppppppppppppppppvvvvppppppppppppppcccppccchhccpppchh.....",
        ".......hhcpppch...hhcppcppvpppppppppppvvpppppppppppvppchhcpppppchhcpppch......",
        "........hccppchhhhcccppccpvvvppppppppppvpppppppppvvvpch..hcppppchcppppch......",
        ".......hcpcppchcccppppchcppvvppvvvvppppppppvvvvpppvvpch..hcccppchcpppch.......",
        ".......hcppppccpppppppchcpppppvvvpvvvppppvvvpvvvpppppch.hcpppppchcppppch......",
        "........hcccccpppppccch.hcpppvvpvvpvvvpppvvpvvpvvppppchhcppppppchhcpppch......",
        ".........hhhcpppccchhh..hcpppvvpvvpvvvppvpvpvvvpvpppchhcpppcccchhcccpppch.....",
        "...........hcppchhh.....hcpppvvpvpvvpvppvpvvpvvpvvppchcpppchhhhhcppccppch.....",
        "...........hcpppcch.....hcpppvvppvvppvppvppvvvppvvppchcppchhh..hcppcpppch.....",
        "............hcppppch....hcpppvvppppppvppvppppppvvvpppccpppccchh.hcppppch......",
        "...........hcvvpppvch..hcppppvvvvvvvvvppvvvvvvvvvvpppchcpppppcchhhcpcch.......",
        "..........hcccvccppch.hcpppppvvvvvvvvvppvvvvvvvvvpppppccpppppppcchhchh........",
        ".........hcpppvccppchhcppppppvvppvvvvpppppvvvvpvvpppppppccvppppppchh..........",
        ".........hcppcccppch.hcppppppvvvppppppppppppppvvvppppppchhcccccpppch..........",
        "..........hcppppppch.hcpppppppvvvvvpvvpppvppvvvvvppppppch.hhhhccppch..........",
        "...........hcpppcch...hcppppppvvpvvvvppppvvvvpvvvpppppch....hcvvppch..........",
        "............hccchh.....hcpppppvvvpppppppppppppvvppppppch.....hcppch...........",
        ".............hhh.......hcpppppvvvvvvvvpppvpvvvvvpppppch.......hcch............",
        "........................hcppppvvppvvvppppvvvppvvppppch.........hh.............",
        "........................hcpppppvvvppppppppppvvvvppppch........................",
        ".........................hcppppvvvvvvvpppvvvvvvppppch.........................",
        ".........................hcppppvvvpppppppppppvvppppch.........................",
        ".........................hcpppppvvvvpvpppvvvvvvppppch.........................",
        "..........................hcppppvvvvvvpppvvvvvppppvch.........................",
        "..........................hcppppvvvpppppvppvvvppppch..........................",
        "..........................hcpppppvvvvvpppvvvvpppppch..........................",
        "..........................hcpppppvvvppppppvvvpppppch..........................",
        "..........................hcvpppvvvvvvppvvvvvpvpppch..........................",
        "...........................hcppvvvvvvvppvvvvvvvpppch..........................",
        "...........................hcppvpvvvvvppvvvpvppppvch..........................",
        "...........................hcpppppvpvvppvvpvvppppch...........................",
        "...........................hcpppppvppvppvppvvppppch...........................",
        "...........................hcppppvvvppppppvvvppppch...........................",
        "...........................hcppppppvvppppvvvpppppch...........................",
        "............................hcppppppvppppvpppppppch...........................",
        "............................hcpppppvvvpppvvpppppch............................",
        "............................hcpppppvvvppvvvpppppch............................",
        "............................hcppppppvvppvvvpppppch............................",
        ".............................hcpppppvvppvvppppppch............................",
        ".............................hcppppppvppvppppppch.............................",
        ".............................hcppppppvppvppppppch.............................",
        "..............................hcpppppvppvpppppvch.............................",
        "..............................hcppppppppppppppch..............................",
        "..............................hcppppppppppppppch..............................",
        "...............................hcpppppppppppppch..............................",
        "...............................hcppppppppppppch...............................",
        "...............................hcppppppppppppch...............................",
        "...............................hcpppppppppppch................................",
        "...............................hcpppppppppppch................................",
        "............................hhhhcppppppppppch.................................",
        "...........................hcccccpppppppppch................hhhhhhh...........",
        "..........................hcppppcpppppppppch...............hccccccchh.........",
        ".........................hcppppppppppppppch...............hcpppppppcchh.......",
        "........................hcppppppppppppppch.....hhhhhhh...hcppppppppppcch......",
        ".......................hcppppcppppppppppch...hhccccccchh.hcpppccpppppppch.....",
        "........hhhh..........hcppppchccpppppppch...hccpppppppcchcpppchhccccppppch....",
        ".......hcccchh........hcpppch.hcpppppppch..hcpppppppppppccpppcccccchcppppch...",
        "......hcppppcchh.....hcpppch..hcpppppppch.hcpppppppppppppppppcpppppchcpppch...",
        ".....hcpppppppcchhhhhcppppch..hcppppppppchcppppcccccccccpppppcppppppcccpppch..",
        ".....hcpppppppppcccccppppch...hcpppppppppcppppchhhhhhhhhccppppppccppppcpppch..",
        ".....hcpppcccpppppppppppch...hcpppppppppppcppppch.......hcpppppppppppppcppch..",
        ".....hcpppchhccppppppppch....hcppppppcpppppcppppch......hcpppcpppppppppcppch..",
        "......hcppch.hhccpppppch.....hcppppppccppppppppppch....hcvpppcppccccvpccppch..",
        "......hcpppch..hhccccch......hcppppppchcpppppppppch.....hcpppccpppcccccpppch..",
        "......hcpppch....hhhhh......hcpppppppchhcpppppppch......hcppppccppppppppppch..",
        ".......hcppch....hhccch.....hcpppppppch.hcccppcch........hcppppccccppppppch...",
        ".......hcpppch..hccvppch....hcppppppppch.hhhcchh..........hcppppchhcccccch....",
        "........hcpppchhcppppppch...hcppppppppch....hh............hcpppppchhhhhhh.....",
        ".........hcppchhcppcccppch..hcpppppppppch..................hcppppch...........",
        ".........hcpppchhcpccppch....hcpppppppppch................hcpppppch...........",
        "..........hcpppchhcccppch....hcppppppppppch............hhhccppppppch..........",
        "...........hcpppcccpppch......hcppppppppppch........hhhcccppppppppch..........",
        "............hccppppppch.......hcppppppppppcchh..hhhhcccppppppppppch...........",
        ".............hhcpppcch.........hcppppppppppvcchhccccpppppppppppppch...........",
        "...............hccchh...........hccpppppppppppccvpppppppppppppppch............",
        "................hhh..............hhcpppppppppppppppppppppppppppch.............",
        "...................................hcpppppppppppppppppppppppppch..............",
        "....................................hcppppppppppppppppppppppcch...............",
        ".....................................hccpppppppppppppppppccchh................",
        "......................................hhccpppppppppppcccchhh..................",
        "........................................hhccccccccccchhhh.....................",
        "..........................................hhhhhhhhhhh.........................",
        ".............................................................................."
    };

    Texture2D TexturaSimboloVaatu()
    {
        int h = SimboloVaatu.Length, w = SimboloVaatu[0].Length;
        var tex = NovaTextura(w, h);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            string linha = SimboloVaatu[h - 1 - y];
            for (int x = 0; x < w; x++)
            {
                Color32 c;
                switch (linha[x])
                {
                    case 'p': c = C(22, 12, 16); break;
                    case 'v': c = C(196, 54, 40); break;
                    case 'l': c = C(255, 176, 72); break;
                    case 'c': c = C(255, 110, 40, 200); break;
                    case 'h': c = C(190, 30, 30, 80); break;
                    default: c = new Color32(0, 0, 0, 0); break;
                }
                px[y * w + x] = c;
            }
        }
        tex.SetPixels32(px);
        return tex;
    }

    // Eclipse vermelho com o símbolo de Vaatu à frente.
    void MontarEmblemaVaatu()
    {
        float chao = Mathf.Max(0f, yBase);
        float yC = Mathf.Lerp(chao, yTopo, 0.44f);

        var texSimb = TexturaSimboloVaatu();
        float altSimb = texSimb.height;
        // o eclipse fica atrás da "cabeça" do símbolo (o losango laranja)
        float yEclipse = yC + Px(altSimb * 0.5f - altSimb * 0.23f);

        const int R = 30, Cor = 16, N = (R + Cor) * 2;
        var tc = NovaTextura(N, N);
        var pc = new Color32[N * N];
        var td = NovaTextura(N, N);
        var pd = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = x + 0.5f - N / 2f, dy = y + 0.5f - N / 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy), ang = Mathf.Atan2(dy, dx);
                Color32 c = new Color32(0, 0, 0, 0), d = new Color32(0, 0, 0, 0);
                if (r < R) d = r > R - 3 ? C(84, 10, 24) : (r > R - 7 && Bayer(x, y) > 0.5f ? C(58, 8, 22) : C(34, 4, 16));
                if (r >= R - 1)
                {
                    float k = (r - R + 1) / Cor;
                    float raio = 0.5f + 0.5f * Mathf.Sin(ang * 7f) * Mathf.Sin(ang * 3f + 1.3f);
                    float lim = 0.3f + 0.7f * raio * (0.6f + 0.4f * Mathf.PerlinNoise(Mathf.Cos(ang) * 1.5f + 5f, Mathf.Sin(ang) * 1.5f + 5f));
                    if (k < lim)
                    {
                        float q = k / lim + (Bayer(x, y) - 0.5f) * 0.25f;
                        c = q < 0.15f ? C(255, 210, 130) : q < 0.4f ? C(255, 112, 40) : q < 0.7f ? C(200, 36, 30) : C(110, 14, 34, 180);
                    }
                }
                pc[y * N + x] = c; pd[y * N + x] = d;
            }
        tc.SetPixels32(pc); td.SetPixels32(pd);
        corona = NovoRenderer("Eclipse_Corona", NovoSprite(tc, new Vector2(0.5f, 0.5f)), OrdemEmblema - 2, new Vector3(0, yEclipse, 0));
        NovoRenderer("Eclipse_Disco", NovoSprite(td, new Vector2(0.5f, 0.5f)), OrdemEmblema - 1, new Vector3(0, yEclipse, 0));

        var sp = NovoSprite(texSimb, new Vector2(0.5f, 0.5f));
        posEmblema = new Vector3(0, yC, 0);
        emblema = NovoRenderer("Emblema_Vaatu", sp, OrdemEmblema, posEmblema);
        escalaEmblema = Vector3.one;
    }

    void NovoEspirito(bool espalhar)
    {
        var p = Pegar(Tipo.Espirito, spPixel, OrdemFundoFx);
        float y = espalhar ? Random.Range(0f, yTopo) : Random.Range(-Px(4), Px(10));
        p.tr.localPosition = new Vector3(XAleatorio(), y, 0);
        p.vel = new Vector2(0, Px(Random.Range(10f, 26f)));
        p.vidaMax = p.vida = Random.Range(4f, 7f);
        p.escala = Random.value < 0.25f ? 2f : 1f;
        p.giro = Random.Range(6f, 16f);                 // raio da espiral (px)
        float s = Random.value;
        p.sr.color = s < 0.4f ? new Color(0.55f, 0.15f, 0.6f) : s < 0.8f ? new Color(0.9f, 0.15f, 0.2f) : new Color(1f, 0.55f, 0.2f);
    }

    void NovaNevoa(bool espalhar)
    {
        var p = Pegar(Tipo.Nevoa, spPoeira, OrdemFundoFx + 2);
        p.tr.localPosition = new Vector3(XAleatorio(), Px(Random.Range(0f, 14f)), 0);
        p.vel = new Vector2(Px(Random.Range(-8f, 8f)), Px(Random.Range(2f, 6f)));
        p.vidaMax = Random.Range(3f, 6f);
        p.vida = espalhar ? Random.Range(0.3f, p.vidaMax) : p.vidaMax;
        p.escala = Random.Range(3f, 6f);
        p.sr.color = Random.value < 0.5f ? new Color(0.12f, 0.03f, 0.12f, 0.6f) : new Color(0.3f, 0.05f, 0.15f, 0.5f);
    }

    void AtualizarVaatu(float dt)
    {
        // batida de coração do espírito das trevas: pulso duplo vermelho
        proximoPulso -= dt;
        if (proximoPulso <= 0f) { proximoPulso = Random.Range(5f, 8f); pulso = 1f; }
        pulso = Mathf.Max(0f, pulso - dt * 0.9f);
        float batida = pulso > 0f ? Mathf.Max(0f, Mathf.Sin((1f - pulso) * Mathf.PI * 4f)) * pulso : 0f;
        if (flash != null) flash.color = new Color(0.8f, 0.05f, 0.1f, 0.22f * batida);

        if (corona != null)
        {
            corona.transform.localRotation = Quaternion.Euler(0, 0, t * 6f);
            float cs = 1f + 0.04f * Mathf.Sin(t * 1.3f) + 0.12f * batida;
            corona.transform.localScale = new Vector3(cs, cs, 1f);
            float b = 0.8f + 0.2f * Mathf.PerlinNoise(t * 2f, 3f);
            corona.color = new Color(b, b, b, 1f);
        }
        if (emblema != null)
        {
            float flutua = Mathf.Sin(t * 0.9f) * Px(2f);
            emblema.transform.localPosition = posEmblema + new Vector3(0, flutua, 0);
            emblema.transform.localScale = escalaEmblema * (1f + 0.015f * Mathf.Sin(t * 1.6f) + 0.05f * batida);
            float br = 0.82f + 0.12f * Mathf.Sin(t * 2.1f) + 0.3f * batida;
            emblema.color = new Color(Mathf.Min(1f, br), Mathf.Min(1f, br * 0.95f), Mathf.Min(1f, br * 0.95f), 1f);
        }
        ceu.color = Color.Lerp(Color.white, new Color(1.5f, 1.1f, 1.1f), batida * 0.6f);
    }

    // ----------------------------- fogo vivo ------------------------------
    void MontarFogoVivo()
    {
        fogoW = largPx / 2 + 2; fogoH = 48;
        calor = new byte[fogoW * fogoH];
        pixFogo = new Color32[fogoW * fogoH];
        texFogo = NovaTextura(fogoW, fogoH);
        paletaFogo = new Color32[37];
        var chaves = new[] { C(0, 0, 0, 0), C(60, 10, 10, 90), C(130, 22, 12, 200), C(200, 50, 14), C(240, 110, 20), C(255, 180, 50), C(255, 230, 120), C(255, 252, 220) };
        for (int i = 0; i <= 36; i++)
        {
            float p = i / 36f * (chaves.Length - 1);
            int k = Mathf.Min((int)p, chaves.Length - 2);
            paletaFogo[i] = Color32.Lerp(chaves[k], chaves[k + 1], p - k);
        }
        for (int i = 0; i < 40; i++) PassoFogo(); // já começa aceso
        NovoRenderer("FogoVivo", NovoSprite(texFogo, new Vector2(0.5f, 0f), ppu / 2f), OrdemFogo, new Vector3(0, -Px(2), 0));
    }

    void PassoFogo()
    {
        int w = fogoW, h = fogoH;
        for (int x = 0; x < w; x++)
        {
            float n = Mathf.PerlinNoise(x * 0.09f, t * 1.1f);
            calor[x] = (byte)Mathf.Clamp(Mathf.RoundToInt(14f + n * 30f), 0, 36);
        }
        int deriva = Mathf.RoundToInt(Mathf.Sin(t * 0.7f) * 0.6f);
        for (int y = 1; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                uint r = Rnd();
                int sx = Mathf.Clamp(x + (int)(r & 3) - 1 - deriva, 0, w - 1);
                int dec = (int)((r >> 2) & 1) + (((r >> 3) & 7) < 3 ? 1 : 0);
                int v = calor[(y - 1) * w + sx] - dec;
                calor[y * w + x] = (byte)(v < 0 ? 0 : v);
            }
        for (int i = 0; i < calor.Length; i++) pixFogo[i] = paletaFogo[calor[i]];
        texFogo.SetPixels32(pixFogo);
        texFogo.Apply(false);
    }

    // ------------------------------ mar (água) -----------------------------
    void MontarMar()
    {
        int w = largPx + 64, h = 16;
        for (int camada = 0; camada < 2; camada++)
        {
            var tex = NovaTextura(w, h);
            var px = new Color32[w * h];
            Color32 fundo = camada == 0 ? C(30, 50, 80) : C(40, 68, 104), espuma = C(170, 200, 222);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float crista = h - 3 - 2.5f * Mathf.Sin(x * Mathf.PI * 2f / 32f) - camada * 4;
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (y < crista) c = fundo;
                    if (y < crista && y >= crista - 1) c = espuma;
                    if (y < crista - 3 && ((x + y * 3) % 17) == 0) c = espuma;
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            var sr = NovoRenderer("Mar" + camada, NovoSprite(tex, new Vector2(0.5f, 0f)), OrdemMontanha + 2 + camada, Vector3.zero);
            rolantes.Add(new Rolante { tr = sr.transform, vel = Px(camada == 0 ? 8f : -14f), largura = -Px(32) }); // largura < 0: oscila em ciclo de 32 px
        }
    }

    void MontarFlash()
    {
        var tex = NovaTextura(1, 1);
        tex.SetPixel(0, 0, Color.white);
        flash = NovoRenderer("Relampago", NovoSprite(tex, new Vector2(0.5f, 0.5f), 1f), OrdemFlash, new Vector3(0, cameraPos0.y, 0));
        flash.transform.localScale = new Vector3(larguraTela + 2, alturaTela + 2, 1);
        flash.color = new Color(0.85f, 0.92f, 1f, 0f);
    }

    // --------------------------- sprites base ------------------------------
    void CriarSpritesBase()
    {
        var t1 = NovaTextura(1, 1); t1.SetPixel(0, 0, Color.white);
        spPixel = NovoSprite(t1, new Vector2(0.5f, 0.5f));

        var tp = NovaTextura(5, 5);
        for (int y = 0; y < 5; y++) for (int x = 0; x < 5; x++)
            {
                float d = Mathf.Abs(x - 2) + Mathf.Abs(y - 2);
                tp.SetPixel(x, y, new Color(1, 1, 1, d <= 1 ? 1f : d <= 2 ? 0.6f : d <= 3 ? 0.25f : 0f));
            }
        spPoeira = NovoSprite(tp, new Vector2(0.5f, 0.5f));

        var tf = NovaTextura(3, 4);
        string folha = ".X.XXXXXX.X.";
        for (int i = 0; i < 12; i++) tf.SetPixel(i % 3, i / 3, folha[i] == 'X' ? Color.white : Color.clear);
        spFolha = NovoSprite(tf, new Vector2(0.5f, 0.5f));

        var tg = NovaTextura(1, 7);
        for (int y = 0; y < 7; y++) tg.SetPixel(0, y, new Color(1, 1, 1, 0.3f + 0.7f * y / 6f));
        spGota = NovoSprite(tg, new Vector2(0.5f, 0.5f));

        spRochas = new Sprite[4];
        for (int k = 0; k < 4; k++)
        {
            int n = 8 + k * 3;
            var tr = NovaTextura(n, n);
            Color32 claro = C(150, 112, 80), medio = C(110, 80, 58), escuro = C(66, 46, 34), lava = C(255, 130, 40);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1;
                    float ang = Mathf.Atan2(v, u);
                    float raio = 0.78f + 0.18f * Mathf.Sin(ang * 3 + k) + 0.08f * Mathf.Sin(ang * 7 + k * 2);
                    float r = Mathf.Sqrt(u * u + v * v);
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (r < raio) c = (u + v > 0.3f) ? claro : (u + v < -0.6f ? escuro : medio);
                    if (r < raio && r > raio - 0.22f && u + v < -0.2f) c = escuro;
                    if (r < raio && k == 3 && Mathf.Abs(u - v * 0.5f) < 0.08f) c = lava; // pedra grande brilhando
                    tr.SetPixel(x, y, c);
                }
            spRochas[k] = NovoSprite(tr, new Vector2(0.5f, 0.5f));
        }
    }

    // ------------------------------ pool ----------------------------------
    Particula Pegar(Tipo tipo, Sprite sp, int ordem)
    {
        Particula p = null;
        for (int i = 0; i < particulas.Count; i++) if (!particulas[i].ativa) { p = particulas[i]; break; }
        if (p == null)
        {
            var sr = NovoRenderer("p", sp, ordem, Vector3.zero, raizParticulas);
            p = new Particula { go = sr.gameObject, tr = sr.transform, sr = sr };
            particulas.Add(p);
        }
        p.go.SetActive(true);
        p.ativa = true; p.tipo = tipo; p.sr.sprite = sp; p.sr.sortingOrder = ordem;
        p.tr.localRotation = Quaternion.identity; p.tr.localScale = Vector3.one;
        p.giro = 0; p.fase = Random.value * 10f; p.alfa = 1f; p.escala = 1f; p.vel = Vector2.zero;
        return p;
    }

    void Soltar(Particula p) { p.ativa = false; p.go.SetActive(false); }

    float XAleatorio() => Random.Range(-larguraTela / 2f - Px(8), larguraTela / 2f + Px(8));

    void NovaBrasa(bool espalhar)
    {
        var p = Pegar(Tipo.Brasa, spPixel, OrdemFundoFx);
        float y = espalhar ? Random.Range(0f, yTopo) : Random.Range(0f, Px(20));
        p.tr.localPosition = new Vector3(XAleatorio(), y, 0);
        p.vel = new Vector2(Px(Random.Range(-6f, 6f)), Px(Random.Range(18f, 40f)));
        p.vidaMax = p.vida = Random.Range(2.5f, 5f);
        p.escala = Random.value < 0.3f ? 2f : 1f;
        p.sr.color = Random.value < 0.5f ? new Color(1f, 0.75f, 0.3f) : new Color(1f, 0.45f, 0.15f);
    }

    void NovaChuva(bool frente, bool espalhar)
    {
        var p = Pegar(Tipo.Chuva, spGota, frente ? OrdemFrente : OrdemFundoFx);
        p.tr.localPosition = new Vector3(XAleatorio() + Px(30), espalhar ? Random.Range(yBase, yTopo) : yTopo + Px(Random.Range(2f, 30f)), 0);
        float vel = frente ? Random.Range(300f, 360f) : Random.Range(200f, 260f);
        p.vel = new Vector2(-Px(vel * 0.18f), -Px(vel));
        p.tr.localRotation = Quaternion.Euler(0, 0, -10f);
        p.escala = frente ? 1.6f : 1f;
        p.alvoY = frente ? Random.Range(yBase, Px(-4)) : Random.Range(Px(-3), Px(3));
        p.sr.color = frente ? new Color(0.75f, 0.85f, 1f, 0.35f) : new Color(0.7f, 0.82f, 0.95f, 0.65f);
    }

    void NovoRespingo(Vector3 pos, bool frente)
    {
        for (int i = 0; i < 2; i++)
        {
            var p = Pegar(Tipo.Respingo, spPixel, frente ? OrdemFrente : OrdemFundoFx);
            p.tr.localPosition = pos;
            p.vel = new Vector2(Px(Random.Range(-25f, 25f)), Px(Random.Range(15f, 35f)));
            p.vidaMax = p.vida = 0.25f;
            p.sr.color = new Color(0.8f, 0.9f, 1f, frente ? 0.4f : 0.8f);
        }
    }

    void NovaRocha()
    {
        int k = Random.value < 0.15f ? 3 : Random.Range(0, 3);
        float prof = Random.value;                     // 0 = longe, 1 = perto
        var p = Pegar(Tipo.Rocha, spRochas[k], OrdemFundoFx - 5 + Mathf.RoundToInt(prof * 4));
        p.tr.localPosition = new Vector3(XAleatorio(), yTopo + Px(20), 0);
        p.vel = new Vector2(Px(Random.Range(-20f, 20f)), -Px(Random.Range(30f, 60f)));
        p.giro = Random.Range(-240f, 240f);
        p.escala = Mathf.Lerp(0.6f, 1.4f, prof);
        p.alvoY = Mathf.Lerp(Px(12), 0f, prof);
        float tom = Mathf.Lerp(0.55f, 1f, prof);
        p.sr.color = new Color(tom, tom, tom, 1f);
        p.vidaMax = p.vida = 20f;
        // rastro de poeira atrás da pedra
        p.fase = 0f;
    }

    void Impacto(Vector3 pos, float escala, int ordem)
    {
        int n = Mathf.RoundToInt(6 * escala);
        for (int i = 0; i < n; i++)
        {
            var p = Pegar(Tipo.Poeira, spPoeira, ordem);
            p.tr.localPosition = pos + new Vector3(Px(Random.Range(-6f, 6f)), 0, 0);
            p.vel = new Vector2(Px(Random.Range(-30f, 30f)), Px(Random.Range(4f, 18f)));
            p.vidaMax = p.vida = Random.Range(0.6f, 1.2f);
            p.escala = Random.Range(1f, 2.2f) * escala;
            p.sr.color = new Color(0.72f, 0.56f, 0.4f, 0.8f);
        }
        for (int i = 0; i < 4; i++)
        {
            var p = Pegar(Tipo.Detrito, spPixel, ordem);
            p.tr.localPosition = pos;
            p.vel = new Vector2(Px(Random.Range(-50f, 50f)), Px(Random.Range(40f, 90f)));
            p.vidaMax = p.vida = 0.9f;
            p.escala = Random.value < 0.5f ? 2f : 1f;
            p.alvoY = pos.y;
            p.sr.color = new Color(0.45f, 0.32f, 0.22f);
        }
    }

    void NovaPoeiraFlutuante(bool espalhar)
    {
        var p = Pegar(Tipo.Poeira, spPixel, OrdemFundoFx);
        p.tr.localPosition = new Vector3(XAleatorio(), Random.Range(0f, yTopo), 0);
        p.vel = new Vector2(Px(Random.Range(4f, 10f)), Px(Random.Range(-2f, 2f)));
        p.vidaMax = p.vida = Random.Range(4f, 8f);
        p.escala = 1f;
        p.sr.color = new Color(0.95f, 0.8f, 0.6f, 0.6f);
        p.fase = -1f; // marca de poeira flutuante (renasce)
        p.giro = Random.value * 10f;
    }

    void NovoVento(bool frente, bool espalhar)
    {
        var p = Pegar(Tipo.Vento, spPixel, frente ? OrdemFrente : OrdemFundoFx);
        float x = espalhar ? XAleatorio() : larguraTela / 2f + Px(Random.Range(10f, 120f));
        p.tr.localPosition = new Vector3(x, Random.Range(Px(4), yTopo - Px(10)), 0);
        float vel = Random.Range(160f, 320f) * (frente ? 1.4f : 1f);
        p.vel = new Vector2(-Px(vel), 0);
        p.tr.localScale = new Vector3(Random.Range(8f, 34f) * (frente ? 1.5f : 1f), 1f, 1f);
        p.sr.color = new Color(1f, 1f, 1f, frente ? 0.25f : Random.Range(0.35f, 0.7f));
    }

    void NovaFolha(bool espalhar)
    {
        var p = Pegar(Tipo.Folha, spFolha, OrdemFundoFx + 1);
        float x = espalhar ? XAleatorio() : larguraTela / 2f + Px(Random.Range(5f, 80f));
        p.tr.localPosition = new Vector3(x, Random.Range(Px(5), yTopo * 0.8f), 0);
        p.vel = new Vector2(-Px(Random.Range(110f, 200f)), 0);
        p.giro = Random.Range(300f, 700f);
        p.sr.color = Random.value < 0.5f ? new Color(0.45f, 0.7f, 0.3f) : new Color(0.85f, 0.7f, 0.3f);
    }

    // ----------------------------- animação -------------------------------
    void Update()
    {
        if (cam == null) return;
        float dt = Time.deltaTime;
        t += dt;

        // segue a câmera na horizontal
        var pos = transform.position;
        pos.x = cam.transform.position.x;
        transform.position = pos;

        // emblema "respirando"
        if (emblema != null && !vaatu)
        {
            float p = 1f + 0.025f * Mathf.Sin(t * 1.6f);
            emblema.transform.localScale = escalaEmblema * p;
            float brilho = 0.85f + 0.15f * Mathf.Sin(t * 2.3f);
            if (tema == Elemento.Fogo) brilho = 0.85f + 0.15f * Mathf.PerlinNoise(t * 5f, 0f);
            emblema.color = new Color(brilho, brilho, brilho, 1f);
            if (tema == Elemento.Ar) emblema.transform.localRotation = Quaternion.Euler(0, 0, 3f * Mathf.Sin(t * 2.7f));
        }

        // camadas que rolam
        foreach (var r in rolantes)
        {
            var lp = r.tr.localPosition;
            if (r.largura < 0) // mar: vai e volta dentro de um ciclo de onda
                lp.x = Mathf.Repeat(t * r.vel, -r.largura) - (-r.largura) / 2f;
            else
            {
                lp.x += r.vel * dt;
                float lim = larguraTela / 2f + r.largura / 2f;
                if (lp.x < -lim) lp.x = lim;
                if (lp.x > lim) lp.x = -lim;
            }
            r.tr.localPosition = lp;
        }

        if (vaatu) AtualizarVaatu(dt);
        else
        switch (tema)
        {
            case Elemento.Fogo:
                acumFogo += dt;
                if (acumFogo >= 1f / 24f) { acumFogo = 0; PassoFogo(); }
                ceu.color = Color.Lerp(new Color(0.85f, 0.85f, 0.85f), Color.white, Mathf.PerlinNoise(t * 3f, 5f));
                break;
            case Elemento.Agua:
                proximoRelampago -= dt;
                if (proximoRelampago <= 0f)
                {
                    proximoRelampago = Random.Range(4f, 9f);
                    flash.color = new Color(0.85f, 0.92f, 1f, 0.55f);
                }
                var fc = flash.color; fc.a = Mathf.Max(0f, fc.a - dt * 1.8f);
                // pisca duas vezes no começo
                if (fc.a > 0.3f && fc.a < 0.4f) fc.a = 0.12f;
                flash.color = fc;
                ceu.color = Color.Lerp(Color.white, new Color(1.6f, 1.7f, 1.9f), fc.a);
                break;
            case Elemento.Terra:
                proximaRocha -= dt;
                if (proximaRocha <= 0f) { proximaRocha = Random.Range(0.35f, 1.1f); NovaRocha(); }
                break;
        }

        AtualizarParticulas(dt);
    }

    void AtualizarParticulas(float dt)
    {
        float meiaLarg = larguraTela / 2f + Px(40);
        for (int i = 0; i < particulas.Count; i++)
        {
            var p = particulas[i];
            if (!p.ativa) continue;
            var lp = p.tr.localPosition;
            switch (p.tipo)
            {
                case Tipo.Brasa:
                    p.vida -= dt;
                    lp += (Vector3)(p.vel * dt);
                    lp.x += Mathf.Sin(t * 3f + p.fase) * Px(10f) * dt;
                    SetAlfa(p, Mathf.Clamp01(p.vida / p.vidaMax * 1.5f) * (Mathf.PerlinNoise(t * 8f, p.fase) > 0.3f ? 1f : 0.4f));
                    p.tr.localScale = Vector3.one * p.escala;
                    if (p.vida <= 0 || lp.y > yTopo) { Soltar(p); NovaBrasa(false); continue; }
                    break;

                case Tipo.Chuva:
                    lp += (Vector3)(p.vel * dt);
                    p.tr.localScale = Vector3.one * p.escala;
                    if (lp.y <= p.alvoY)
                    {
                        bool frente = p.sr.sortingOrder == OrdemFrente;
                        if (lp.x > -meiaLarg && lp.x < meiaLarg) NovoRespingo(new Vector3(lp.x, p.alvoY, 0), frente);
                        Soltar(p); NovaChuva(frente, false); continue;
                    }
                    break;

                case Tipo.Respingo:
                case Tipo.Detrito:
                    p.vida -= dt;
                    p.vel.y -= Px(260f) * dt;
                    lp += (Vector3)(p.vel * dt);
                    if (p.tipo == Tipo.Detrito && lp.y < p.alvoY) { lp.y = p.alvoY; p.vel.y *= -0.35f; p.vel.x *= 0.6f; }
                    p.tr.localScale = Vector3.one * p.escala;
                    SetAlfa(p, Mathf.Clamp01(p.vida / p.vidaMax * 2f));
                    if (p.vida <= 0) { Soltar(p); continue; }
                    break;

                case Tipo.Rocha:
                    p.vel.y -= Px(140f) * dt;
                    lp += (Vector3)(p.vel * dt);
                    p.tr.localRotation = Quaternion.Euler(0, 0, p.tr.localEulerAngles.z + p.giro * dt);
                    p.tr.localScale = Vector3.one * p.escala;
                    p.fase += dt;
                    if (p.fase > 0.06f)
                    {   // rastro
                        p.fase = 0f;
                        var r = Pegar(Tipo.Poeira, spPoeira, p.sr.sortingOrder - 1);
                        r.tr.localPosition = lp; r.vidaMax = r.vida = 0.5f; r.escala = p.escala;
                        r.vel = new Vector2(0, Px(6)); r.sr.color = new Color(0.6f, 0.45f, 0.33f, 0.45f);
                    }
                    if (lp.y <= p.alvoY) { Impacto(new Vector3(lp.x, p.alvoY, 0), p.escala, p.sr.sortingOrder); Soltar(p); continue; }
                    break;

                case Tipo.Poeira:
                    p.vida -= dt;
                    lp += (Vector3)(p.vel * dt);
                    p.vel *= 1f - 2f * dt * (p.fase < 0 ? 0f : 1f);
                    if (p.fase < 0)
                    {   // poeira flutuante da arena de Terra
                        lp.y += Mathf.Sin(t + p.giro) * Px(3f) * dt;   // giro guarda a fase do balanço
                        SetAlfa(p, 0.6f * Mathf.Clamp01(Mathf.Min(p.vida, p.vidaMax - p.vida)));
                        if (p.vida <= 0) { Soltar(p); NovaPoeiraFlutuante(false); continue; }
                    }
                    else
                    {
                        float k = 1f - p.vida / p.vidaMax;
                        p.tr.localScale = Vector3.one * p.escala * (1f + k * 1.5f);
                        SetAlfa(p, (1f - k) * 0.8f);
                        if (p.vida <= 0) { Soltar(p); continue; }
                    }
                    break;

                case Tipo.Vento:
                    lp += (Vector3)(p.vel * dt);
                    lp.y += Mathf.Sin(t * 4f + p.fase) * Px(14f) * dt;
                    if (lp.x < -meiaLarg - Px(40)) { bool f = p.sr.sortingOrder == OrdemFrente; Soltar(p); NovoVento(f, false); continue; }
                    break;

                case Tipo.Espirito:
                    p.vida -= dt;
                    lp.y += p.vel.y * dt;
                    lp.x += Mathf.Cos(t * 2.2f + p.fase) * Px(p.giro) * 2.2f * dt;   // espiral
                    p.tr.localScale = Vector3.one * p.escala;
                    SetAlfa(p, Mathf.Clamp01(Mathf.Min(p.vida, p.vidaMax - p.vida)) * (Mathf.PerlinNoise(t * 6f, p.fase) > 0.35f ? 0.9f : 0.35f));
                    if (p.vida <= 0 || lp.y > yTopo) { Soltar(p); NovoEspirito(false); continue; }
                    break;

                case Tipo.Nevoa:
                {
                    p.vida -= dt;
                    lp += (Vector3)(p.vel * dt);
                    float k = 1f - p.vida / p.vidaMax;
                    p.tr.localScale = Vector3.one * p.escala * (1f + k);
                    var cn = p.sr.color; cn.a = 0.55f * Mathf.Sin(k * Mathf.PI); p.sr.color = cn;
                    if (p.vida <= 0) { Soltar(p); NovaNevoa(false); continue; }
                    break;
                }

                case Tipo.Folha:
                    lp += (Vector3)(p.vel * dt);
                    lp.y += Mathf.Sin(t * 3f + p.fase) * Px(40f) * dt;
                    p.tr.localRotation = Quaternion.Euler(0, 0, p.tr.localEulerAngles.z + p.giro * dt);
                    if (lp.x < -meiaLarg) { Soltar(p); NovaFolha(false); continue; }
                    break;
            }
            p.tr.localPosition = lp;
        }
    }

    static void SetAlfa(Particula p, float a)
    {
        var c = p.sr.color; c.a = a; p.sr.color = c;
    }

    void OnDestroy()
    {
        if (texFogo != null) Destroy(texFogo);
    }
}
