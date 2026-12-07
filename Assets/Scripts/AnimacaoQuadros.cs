using System.Collections.Generic;
using UnityEngine;

/// Toca uma sequência de sprites (sem Animator).
public class AnimacaoQuadros : MonoBehaviour
{
    SpriteRenderer sr; Sprite[] q; int de, ate; bool loop; float fps, t;
    System.Action fim;
    public int Atual { get; private set; }

    public void Tocar(Sprite[] quadros, int inicio, int fimExclusivo, float quadrosPorSeg, bool repetir, System.Action aoTerminar = null)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        q = quadros; de = inicio; ate = Mathf.Min(fimExclusivo, quadros.Length);
        fps = quadrosPorSeg; loop = repetir; fim = aoTerminar; t = 0f;
        Atual = de;
        if (q.Length > 0 && de < ate) sr.sprite = q[de];
    }

    void Update()
    {
        if (q == null || ate <= de) return;
        t += Time.deltaTime;
        int n = de + (int)(t * fps);
        if (n >= ate)
        {
            if (loop) { t = 0f; n = de; }
            else { var f = fim; q = null; if (f != null) f(); return; }
        }
        Atual = n;
        sr.sprite = q[n];
    }
}

/// A prancha da afinidade guarda as três variações de cada peso e as duas direções.
public static class PosesDeCombate
{
    const int Largura = 128, Altura = 224, Colunas = 8;
    static readonly Dictionary<string, Texture2D> pranchas =
        new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Sprite[]> sequencias =
        new Dictionary<string, Sprite[]>();
    static Sprite marca;

    public static Sprite[] Quadros(string skin, Elemento elemento, bool pesado, int variante, int direcao, int formaSombria = -1)
    {
        bool avatar = skin == "Davi" || skin == "Marcelo" || skin == "Hallison" || skin == "Vaatu";
        string caminho = "Personagens/" + skin + "/Combate";
        if (formaSombria >= 0) caminho += "_Caos";
        else if (avatar && elemento != Elemento.Ar) caminho += "_" + elemento;
        string chave = caminho + "/" + pesado + "/" + variante + "/" + direcao + "/" + formaSombria;
        if (sequencias.TryGetValue(chave, out var quadros)) return quadros;
        if (!pranchas.TryGetValue(caminho, out var textura))
            pranchas[caminho] = textura = Resources.Load<Texture2D>(caminho);

        int total = pesado ? 7 : 5;
        int primeiro = formaSombria >= 0 ? formaSombria * 2 * total : variante * 2 * total + (pesado ? 30 : 0);
        if (direcao < 0) primeiro += total;
        if (textura == null || textura.width != Colunas * Largura || textura.height < 9 * Altura)
            return sequencias[chave] = System.Array.Empty<Sprite>();
        quadros = new Sprite[total];
        for (int i = 0; i < total; i++)
        {
            int celula = primeiro + i;
            var r = new Rect(celula % Colunas * Largura, textura.height - (celula / Colunas + 1) * Altura,
                Largura, Altura);
            quadros[i] = Sprite.Create(textura, r, new Vector2(0.5f, (Altura - 128f) / Altura),
                128f, 0, SpriteMeshType.FullRect);
        }
        return sequencias[chave] = quadros;
    }

    public static SpriteRenderer MarcarChao(float x, float largura, Color cor)
    {
        if (marca == null)
        {
            const int w = 32, h = 8;
            var textura = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color[w * h];
            for (int linha = 0; linha < h; linha++)
            {
                int recuo = Mathf.Abs(linha - h / 2) * 2;
                for (int coluna = recuo; coluna < w - recuo; coluna++)
                {
                    bool contorno = linha == 0 || linha == h - 1 || coluna < recuo + 2 || coluna >= w - recuo - 2;
                    pixels[linha * w + coluna] = new Color(1, 1, 1, contorno ? 0.95f : 0.28f);
                }
            }
            textura.SetPixels(pixels);
            textura.Apply(false, true);
            marca = Sprite.Create(textura, new Rect(0, 0, w, h), new Vector2(0.5f, 0), w);
        }
        var objeto = new GameObject("Alvo do ataque pesado");
        objeto.transform.position = new Vector3(x, 0.025f, 0);
        objeto.transform.localScale = new Vector3(largura, 0.8f, 1f);
        var render = objeto.AddComponent<SpriteRenderer>();
        render.sprite = marca;
        render.sortingOrder = 7;
        render.color = cor;
        return render;
    }
}
