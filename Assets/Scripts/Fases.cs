using UnityEngine;

public class DadosFase
{
    public string titulo, boss;
    public Elemento elemento;
    public int vida;
    public float velocidade, intervalo, chanceEspecial, multiplicadorDano;
    public Color ceuTopo, ceuBase, longe, perto, janela, chao, rejunte;
}

/// As 4 fases, na ordem em que são jogadas. Troque aqui a ordem ou o elemento de cada boss.
public static class Fases
{
    public static readonly DadosFase[] Lista =
    {
        new DadosFase { titulo = "Torre dos Ventos", boss = "Clara", elemento = Elemento.Ar,
            vida = 140, velocidade = 3.4f, intervalo = 1.9f, chanceEspecial = 0.25f, multiplicadorDano = 1f,
            ceuTopo = C(0.42f, 0.55f, 0.85f), ceuBase = C(0.85f, 0.80f, 0.95f), longe = C(0.55f, 0.60f, 0.80f),
            perto = C(0.30f, 0.32f, 0.50f), janela = C(1f, 0.95f, 0.70f), chao = C(0.55f, 0.55f, 0.62f), rejunte = C(0.38f, 0.38f, 0.45f) },

        new DadosFase { titulo = "Cripta de Pedra", boss = "Everton", elemento = Elemento.Terra,
            vida = 170, velocidade = 3.0f, intervalo = 1.7f, chanceEspecial = 0.30f, multiplicadorDano = 1.05f,
            ceuTopo = C(0.30f, 0.16f, 0.12f), ceuBase = C(0.90f, 0.55f, 0.30f), longe = C(0.45f, 0.28f, 0.18f),
            perto = C(0.22f, 0.13f, 0.09f), janela = C(1f, 0.75f, 0.35f), chao = C(0.45f, 0.33f, 0.22f), rejunte = C(0.28f, 0.19f, 0.12f) },

        new DadosFase { titulo = "Salão Submerso", boss = "Yuri", elemento = Elemento.Agua,
            vida = 200, velocidade = 3.6f, intervalo = 1.5f, chanceEspecial = 0.35f, multiplicadorDano = 1.1f,
            ceuTopo = C(0.03f, 0.05f, 0.18f), ceuBase = C(0.10f, 0.30f, 0.50f), longe = C(0.08f, 0.18f, 0.35f),
            perto = C(0.04f, 0.09f, 0.20f), janela = C(0.60f, 0.90f, 1f), chao = C(0.25f, 0.35f, 0.45f), rejunte = C(0.14f, 0.20f, 0.28f) },

        new DadosFase { titulo = "Trono em Chamas", boss = "Hallison", elemento = Elemento.Fogo,
            vida = 240, velocidade = 3.8f, intervalo = 1.3f, chanceEspecial = 0.40f, multiplicadorDano = 1.2f,
            ceuTopo = C(0.10f, 0.02f, 0.03f), ceuBase = C(0.75f, 0.18f, 0.05f), longe = C(0.35f, 0.06f, 0.05f),
            perto = C(0.12f, 0.03f, 0.03f), janela = C(1f, 0.80f, 0.20f), chao = C(0.32f, 0.20f, 0.18f), rejunte = C(0.18f, 0.08f, 0.07f) },
    };

    static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

    // Cenário em pixel art gerado por código: 320x180 px a 20 PPU = 16 x 9 unidades.
    // As 40 linhas de baixo são o chão; o topo do chão fica em y = 0 quando o sprite está em (0, 2.5).
    public const int W = 320, H = 180, CHAO = 40, PPU = 20;

    public static Sprite Fundo(int indice)
    {
        var f = Lista[indice];
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[W * H];
        var rnd = new System.Random(1234 + indice * 77);

        // céu em faixas (degradê com bandas, estilo pixel art)
        for (int y = CHAO; y < H; y++)
        {
            float k = Mathf.Floor((y - CHAO) / (float)(H - CHAO) * 10f) / 10f;
            Color c = Color.Lerp(f.ceuBase, f.ceuTopo, k);
            for (int x = 0; x < W; x++) px[y * W + x] = c;
        }

        // detalhe do céu de cada elemento
        switch (f.elemento)
        {
            case Elemento.Ar:
                for (int i = 0; i < 7; i++) Nuvem(px, rnd.Next(0, W), rnd.Next(110, 170), rnd.Next(14, 30), new Color(1f, 1f, 1f, 0.85f));
                break;
            case Elemento.Terra:
                Disco(px, 250, 120, 16, new Color(1f, 0.75f, 0.40f));
                break;
            case Elemento.Agua:
                Disco(px, 70, 140, 14, new Color(0.90f, 0.95f, 1f));
                Disco(px, 76, 144, 12, f.ceuTopo * 0.9f + new Color(0, 0, 0, 1));
                for (int i = 0; i < 60; i++) P(px, rnd.Next(0, W), rnd.Next(90, H), new Color(0.8f, 0.9f, 1f));
                break;
            default:
                for (int i = 0; i < 90; i++) P(px, rnd.Next(0, W), rnd.Next(CHAO + 5, H), new Color(1f, rnd.Next(40, 90) / 100f, 0.1f));
                break;
        }

        // montanhas/rochas ao longe
        int[] alturaLonge = Perfil(rnd, f.elemento == Elemento.Terra ? 70 : 45, f.elemento == Elemento.Terra ? 4 : 2);
        for (int x = 0; x < W; x++)
            for (int y = CHAO; y < CHAO + alturaLonge[x]; y++) px[y * W + x] = f.longe;

        // silhueta do castelo: torres com ameias e janelas acesas
        int xi = 0;
        while (xi < W)
        {
            int larg = rnd.Next(18, 34);
            int alt = f.elemento == Elemento.Ar ? rnd.Next(60, 125) : rnd.Next(35, 85);
            if (rnd.Next(0, 4) == 0) alt = rnd.Next(18, 30);   // muro baixo
            for (int x = xi; x < Mathf.Min(W, xi + larg); x++)
            {
                int topo = CHAO + alt + (((x - xi) / 4) % 2 == 0 ? 4 : 0);   // ameias
                for (int y = CHAO; y < Mathf.Min(H, topo); y++) px[y * W + x] = f.perto;
            }
            if (alt > 40)
                for (int j = 0; j < 3; j++)
                {
                    int wx = xi + rnd.Next(4, Mathf.Max(5, larg - 6)), wy = CHAO + rnd.Next(12, alt - 8);
                    for (int x = wx; x < Mathf.Min(W, wx + 3); x++)
                        for (int y = wy; y < wy + 5; y++) px[y * W + x] = f.janela;
                }
            xi += larg + rnd.Next(0, 6);
        }

        // água do Salão Submerso: faixa com ondas na frente do castelo
        if (f.elemento == Elemento.Agua)
            for (int y = CHAO; y < CHAO + 14; y++)
                for (int x = 0; x < W; x++)
                    px[y * W + x] = ((x + y * 3) % 17 == 0) ? new Color(0.6f, 0.85f, 1f) : Color.Lerp(px[y * W + x], new Color(0.1f, 0.35f, 0.6f), 0.7f);

        // chama na base do Trono em Chamas
        if (f.elemento == Elemento.Fogo)
            for (int x = 0; x < W; x++)
            {
                int h = 6 + (int)(Mathf.Abs(Mathf.Sin(x * 0.35f)) * 10f) + rnd.Next(0, 4);
                for (int y = CHAO; y < CHAO + h; y++)
                    px[y * W + x] = Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(0.9f, 0.2f, 0.05f), (y - CHAO) / (float)h);
            }

        // chão de pedra: tijolos com rejunte
        for (int y = 0; y < CHAO; y++)
            for (int x = 0; x < W; x++)
            {
                int linha = y / 8;
                bool rejunte = y % 8 == 0 || (x + (linha % 2) * 8) % 16 == 0;
                float sombra = 0.75f + 0.25f * (y / (float)CHAO);
                Color c = rejunte ? f.rejunte : f.chao * sombra;
                c.a = 1f;
                px[y * W + x] = c;
            }
        for (int x = 0; x < W; x++) px[(CHAO - 1) * W + x] = f.chao * 1.25f + new Color(0, 0, 0, 1);   // borda do piso

        t.SetPixels(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), PPU);
    }

    static int[] Perfil(System.Random rnd, int amplitude, int passo)
    {
        var h = new int[W];
        float v = amplitude * 0.5f;
        for (int x = 0; x < W; x++)
        {
            if (x % passo == 0) v = Mathf.Clamp(v + rnd.Next(-3, 4), amplitude * 0.3f, amplitude);
            h[x] = (int)v;
        }
        return h;
    }

    static void P(Color[] px, int x, int y, Color c)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        px[y * W + x] = c.a >= 1f ? c : Color.Lerp(px[y * W + x], new Color(c.r, c.g, c.b, 1f), c.a);
    }

    static void Disco(Color[] px, int cx, int cy, int r, Color c)
    {
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                if (x * x + y * y <= r * r) P(px, cx + x, cy + y, c);
    }

    static void Nuvem(Color[] px, int cx, int cy, int r, Color c)
    {
        for (int y = -r / 2; y <= r / 2; y++)
            for (int x = -r; x <= r; x++)
                if (x * x / (float)(r * r) + y * y / (float)(r * r / 4 + 1) <= 1f) P(px, cx + x, cy + y, c);
    }
}
