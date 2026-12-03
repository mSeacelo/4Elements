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
