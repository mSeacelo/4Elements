using System.Collections.Generic;
using UnityEngine;

/// Manifestação vinculada ao renderer do corpo. Os olhos são calibrados pelo retrato de cada Avatar.
public class EfeitoEstadoAvatar : MonoBehaviour
{
    struct Moldura
    {
        public Vector2 centro, olhos;
        public float altura;
    }

    static readonly Dictionary<Sprite, Moldura> molduras = new Dictionary<Sprite, Moldura>();
    static Sprite faixaLuz, faixaSombra, fagulha, olho;
    SpriteRenderer corpo, contorno, faixa;
    readonly SpriteRenderer[] olhos = new SpriteRenderer[2];
    readonly SpriteRenderer[] particulas = new SpriteRenderer[16];
    Transform raiz;
    Material materialContorno;
    bool sombrio, encerrando, davi;
    float tempo, alfa;

    public static EfeitoEstadoAvatar Ligar(GameObject lutador, bool sombrio = false)
    {
        var efeito = lutador.GetComponent<EfeitoEstadoAvatar>();
        if (efeito == null) efeito = lutador.AddComponent<EfeitoEstadoAvatar>();
        efeito.encerrando = false;
        efeito.sombrio = sombrio;
        if (efeito.raiz == null) efeito.Montar();
        return efeito;
    }

    public static void Desligar(GameObject lutador)
    {
        var efeito = lutador.GetComponent<EfeitoEstadoAvatar>();
        if (efeito != null) efeito.encerrando = true;
    }

    void Montar()
    {
        corpo = GetComponentInChildren<SpriteRenderer>();
        if (corpo == null || corpo.sprite == null) { Destroy(this); return; }

        davi = GetComponent<Jogador>()?.personagem == Personagem.Davi;
        raiz = new GameObject(sombrio ? "Manifestação de Vaatu" : "Manifestação de Raava").transform;
        raiz.SetParent(corpo.transform, false);

        if (faixaLuz == null)
        {
            faixaLuz = CriarFaixa(false);
            faixaSombra = CriarFaixa(true);
            fagulha = CriarBrilho(false);
            olho = CriarBrilho(true);
        }

        int ordem = corpo.sortingOrder;
        contorno = NovoRenderer("Contorno espiritual", corpo.sprite, ordem - 1);
        var shader = Shader.Find("GUI/Text Shader");
        if (shader != null)
        {
            materialContorno = new Material(shader);
            contorno.sharedMaterial = materialContorno;
        }
        faixa = NovoRenderer("Correntes espirituais", sombrio ? faixaSombra : faixaLuz, ordem - 3);
        for (int i = 0; i < olhos.Length; i++) olhos[i] = NovoRenderer("Olho " + i, olho, ordem + 2);
        for (int i = 0; i < particulas.Length; i++) particulas[i] = NovoRenderer("Partícula " + i, fagulha, ordem - 2);
    }

    SpriteRenderer NovoRenderer(string nome, Sprite sprite, int ordem)
    {
        var objeto = new GameObject(nome);
        objeto.transform.SetParent(raiz, false);
        var render = objeto.AddComponent<SpriteRenderer>();
        render.sprite = sprite;
        render.sortingOrder = ordem;
        return render;
    }

    void LateUpdate()
    {
        if (raiz == null || corpo == null || corpo.sprite == null) return;
        float dt = Time.deltaTime;
        tempo += dt;
        alfa = Mathf.MoveTowards(alfa, encerrando ? 0f : 1f, dt * (encerrando ? 3f : 5f));
        if (encerrando && alfa <= 0f) { Destroy(this); return; }

        Sprite sprite = corpo.sprite;
        Moldura moldura = Medir(sprite);
        float ppu = sprite.pixelsPerUnit;
        float sx = corpo.flipX ? -1f : 1f;
        Vector2 centro = (moldura.centro - sprite.pivot) / ppu;
        centro.x *= sx;
        float altura = moldura.altura / ppu;
        float pulso = Mathf.Sin(tempo * (sombrio ? 11f : 4f));
        Color primario = sombrio ? new Color(0.97f, 0.14f, 0.27f) : new Color(0.52f, 0.94f, 1f);
        Color claro = sombrio ? new Color(1f, 0.27f, 0.39f) : new Color(0.85f, 0.98f, 1f);

        float escala = 1.045f + (pulso + 1f) * (sombrio ? 0.028f : 0.012f);
        contorno.sprite = sprite;
        contorno.flipX = corpo.flipX;
        contorno.flipY = corpo.flipY;
        contorno.transform.localScale = new Vector3(escala, escala, 1);
        contorno.transform.localPosition = centro * (1f - escala);
        primario.a = alfa * (sombrio ? 0.80f : 0.64f);
        contorno.color = primario;

        faixa.transform.localPosition = centro + new Vector2(0, altura * 0.03f);
        faixa.transform.localScale = new Vector3(altura * (sombrio ? 0.94f : 0.72f), altura * (1.02f + pulso * 0.035f), 1);
        faixa.transform.localRotation = Quaternion.Euler(0, 0, pulso * (sombrio ? 11f : 3f));
        faixa.color = new Color(claro.r, claro.g, claro.b, alfa * (sombrio ? 0.78f : 0.58f));

        // Coordenadas na malha de pixels do quadro, inclusive nas células recortadas do atlas.
        float centroOlhoX = moldura.olhos.x + (sombrio ? -4f : davi ? -1f : -0.5f);
        float y = moldura.olhos.y - (sombrio ? 36f : davi ? 36f : 40f);
        float meio = sombrio ? 10f : davi ? 11f : 12f;
        for (int i = 0; i < olhos.Length; i++)
        {
            float x = centroOlhoX + (i == 0 ? -meio : meio);
            olhos[i].transform.localPosition = new Vector2((x - sprite.pivot.x) / ppu * sx, (y - sprite.pivot.y) / ppu);
            olhos[i].color = new Color(claro.r, claro.g, claro.b, alfa * (0.89f + pulso * 0.1f));
        }

        for (int i = 0; i < particulas.Length; i++)
        {
            float progresso = Mathf.Repeat(tempo * (sombrio ? 0.72f : 0.44f) + i * 0.17f, 1f);
            float lado = i % 2 == 0 ? -1f : 1f;
            float abertura = sombrio && tempo < 1.65f ? 1f - progresso : progresso;
            float x = lado * altura * (0.26f + abertura * 0.26f) + Mathf.Sin(tempo * 3f + i) * altura * 0.08f;
            float py = (progresso - 0.5f) * altura;
            var p = particulas[i];
            p.transform.localPosition = centro + new Vector2(Mathf.Round(x * 64f), Mathf.Round(py * 64f)) / 64f;
            p.transform.localScale = Vector3.one * (i % 3 == 0 ? 1.45f : 0.9f);
            p.color = new Color(claro.r, claro.g, claro.b, Mathf.Sin(progresso * Mathf.PI) * alfa);
        }
    }

    static Moldura Medir(Sprite sprite)
    {
        if (molduras.TryGetValue(sprite, out var pronta)) return pronta;
        var r = sprite.textureRect;
        int w = (int)r.width, h = (int)r.height;
        var moldura = new Moldura { centro = sprite.rect.size * 0.5f,
            olhos = new Vector2(sprite.rect.width * 0.5f, sprite.rect.height * 0.85f), altura = sprite.rect.height * 0.65f };
        if (!sprite.texture.isReadable) return moldura;
        var px = sprite.texture.GetPixels((int)r.x, (int)r.y, w, h);
        int x0 = w, x1 = 0, baixo = h, cima = -1;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            if (px[y * w + x].a < 0.5f) continue;
            x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x);
            baixo = Mathf.Min(baixo, y); cima = Mathf.Max(cima, y);
        }
        if (cima < 0) return moldura;

        int esquerda = w, direita = 0;
        for (int y = Mathf.Max(0, cima - 46); y <= cima; y++)
        for (int x = 0; x < w; x++)
        {
            if (px[y * w + x].a < 0.5f) continue;
            esquerda = Mathf.Min(esquerda, x); direita = Mathf.Max(direita, x);
        }
        Vector2 corte = sprite.textureRectOffset;
        moldura.centro = corte + new Vector2((x0 + x1) * 0.5f, (baixo + cima) * 0.5f);
        moldura.olhos = corte + new Vector2((esquerda + direita) * 0.5f, cima + 0.5f);
        moldura.altura = cima - baixo + 1;
        return molduras[sprite] = moldura;
    }

    static Sprite CriarFaixa(bool sombra)
    {
        const int n = 64;
        var pixels = new Color[n * n];
        for (int y = 0; y < n; y++)
        {
            float altura = (y + 0.5f) / n;
            float abertura = Mathf.Sin(altura * Mathf.PI);
            float curva = sombra ? Mathf.Sin(y * 1.15f) * 3f + Mathf.Sin(y * 0.34f) * 5f
                : Mathf.Sin(y * 0.17f) * 4f;
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Abs(x - 31.5f - curva);
                float largura = abertura * (sombra ? 21f : 23f);
                if (d < largura && d > largura - 2.6f)
                    pixels[y * n + x] = new Color(1f, 1f, 1f, (0.4f + altura * 0.55f) * abertura);
                else if (sombra && Mathf.Abs(d - largura * 0.85f) < 2)
                    pixels[y * n + x] = new Color(0.23f, 0.045f, 0.14f, abertura * 0.8f);
            }
        }
        return CriarSprite(pixels, n, n, n);
    }

    static Sprite CriarBrilho(bool facial)
    {
        const int w = 9, h = 5;
        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float d = Mathf.Abs((x - 4) / 4.5f) + Mathf.Abs((y - 2) / 2.7f);
            if (d <= 1f) pixels[y * w + x] = new Color(1, 1, 1, 1f - d * 0.55f);
        }
        return CriarSprite(pixels, w, h, facial ? 128f : 210f);
    }

    static Sprite CriarSprite(Color[] pixels, int w, int h, float ppu)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
    }

    void OnDestroy()
    {
        if (raiz != null) Destroy(raiz.gameObject);
        if (materialContorno != null) Destroy(materialContorno);
    }
}
