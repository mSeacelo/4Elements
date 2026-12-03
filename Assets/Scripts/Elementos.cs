using UnityEngine;

public enum Elemento { Ar, Terra, Agua, Fogo }

public static class Elementos
{
    public static Color Cor(Elemento e)
    {
        switch (e)
        {
            case Elemento.Ar:    return new Color(0.80f, 0.95f, 1.00f);
            case Elemento.Terra: return new Color(0.70f, 0.50f, 0.30f);
            case Elemento.Agua:  return new Color(0.25f, 0.60f, 1.00f);
            default:             return new Color(1.00f, 0.45f, 0.10f);
        }
    }

    public static string Nome(Elemento e)
    {
        return e == Elemento.Agua ? "Água" : e.ToString();
    }

    /// Fraqueza: Ar x Terra, Água x Fogo. O boss leva dano dobrado do elemento oposto ao dele.
    public static Elemento Oposto(Elemento e)
    {
        switch (e)
        {
            case Elemento.Ar:    return Elemento.Terra;
            case Elemento.Terra: return Elemento.Ar;
            case Elemento.Agua:  return Elemento.Fogo;
            default:             return Elemento.Agua;
        }
    }

    static Sprite circulo;

    /// Círculo branco gerado por código (aura do Estado Avatar e reserva quando falta arte).
    public static Sprite Circulo()
    {
        if (circulo == null)
        {
            const int n = 64;
            var t = new Texture2D(n, n) { filterMode = FilterMode.Point };
            float r = n / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                    t.SetPixel(x, y, d <= 1f ? new Color(1f, 1f, 1f, 1f - d * d) : Color.clear);
                }
            t.Apply();
            circulo = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }
        return circulo;
    }
}
