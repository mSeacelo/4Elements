using System.Collections.Generic;
using UnityEngine;

/// Trilha sonora: toca uma música em loop e faz a transição suave (crossfade) entre elas.
/// As músicas ficam em Assets/Resources/Musicas/ (mp3, ogg ou wav); o nome do arquivo,
/// sem a extensão, é o nome usado aqui. Ex.: Musicas/Menu.mp3  ->  Musica.Tocar("Menu").
/// Se o arquivo não existir, o jogo segue em silêncio e avisa uma vez no Console.
public class Musica : MonoBehaviour
{
    public static float Volume = 0.6f;       // volume geral da trilha (0 a 1)
    const float VolumePausa = 0.3f;          // fração do volume enquanto o jogo está pausado

    static Musica inst;
    AudioSource[] fontes;
    int atual;
    string tocando;
    float fade = 1f, mistura = 1f, abafado = 1f;
    bool pausado;
    static readonly HashSet<string> avisados = new HashSet<string>();

    static Musica Inst
    {
        get
        {
            if (inst == null)
            {
                var go = new GameObject("Musica");
                DontDestroyOnLoad(go);
                inst = go.AddComponent<Musica>();
                inst.fontes = new AudioSource[2];
                for (int i = 0; i < 2; i++)
                {
                    var f = go.AddComponent<AudioSource>();
                    f.loop = true;
                    f.playOnAwake = false;
                    f.spatialBlend = 0f;
                    f.volume = 0f;
                    inst.fontes[i] = f;
                }
            }
            return inst;
        }
    }

    /// Troca para a música indicada (se já estiver tocando, não reinicia).
    public static void Tocar(string nome, float segundosFade = 1.2f)
    {
        var m = Inst;
        if (m.tocando == nome) return;
        m.tocando = nome;

        AudioClip clip = string.IsNullOrEmpty(nome) ? null : Resources.Load<AudioClip>("Musicas/" + nome);
        if (clip == null && !string.IsNullOrEmpty(nome) && avisados.Add(nome))
            Debug.LogWarning("Musica: coloque o arquivo \"" + nome + "\" (mp3, ogg ou wav) em Assets/Resources/Musicas/.");

        m.atual = 1 - m.atual;
        var nova = m.fontes[m.atual];
        nova.Stop();
        nova.clip = clip;
        nova.volume = 0f;
        if (clip != null) nova.Play();
        m.fade = Mathf.Max(0.01f, segundosFade);
        m.mistura = 0f;
    }

    /// Diminui o volume durante a pausa.
    public static void Abafar(bool sim) { Inst.pausado = sim; }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;               // funciona com o jogo pausado (timeScale = 0)
        mistura = Mathf.MoveTowards(mistura, 1f, dt / fade);
        abafado = Mathf.MoveTowards(abafado, pausado ? VolumePausa : 1f, dt * 2f);
        var nova = fontes[atual];
        var velha = fontes[1 - atual];
        nova.volume = Volume * abafado * mistura;
        velha.volume = Volume * abafado * (1f - mistura);
        if (mistura >= 1f && velha.isPlaying) { velha.Stop(); velha.clip = null; }
    }
}
