using UnityEngine;

public enum EstadoJogo { Menu, Intro, Lutando, Pausado, VitoriaFase, Derrota, Final }

/// Controla o jogo inteiro: menu, as lutas, HUD e telas de vitória/derrota.
/// Se monta sozinho ao dar Play em QUALQUER cena (não precisa montar nada no editor).
public class Jogo : MonoBehaviour
{
    public static Jogo Inst { get; private set; }
    public static bool Rodando { get { return Inst != null && Inst.estado == EstadoJogo.Lutando; } }

    public EstadoJogo estado = EstadoJogo.Menu;
    public Personagem personagem = Personagem.Marcelo;
    public int fase;
    public Jogador jogador;
    public Boss boss;
    public Boss parceira;               // segunda boss das fases duplas (Duda), entra no meio da luta
    public float tempoLuta = 99f;

    const float TEMPO_LUTA = 99f;
    Camera cam;
    GameObject raiz;
    CenarioAnimado cenario;
    float desde;
    bool venceuPorTempo;
    GUIStyle sTitulo, sTexto, sPequeno, sBotao, sCentro;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Auto()
    {
        if (Inst == null) new GameObject("Jogo").AddComponent<Jogo>();
    }

    void Awake()
    {
        if (Inst != null && Inst != this) { Destroy(gameObject); return; }
        Inst = this;
        Time.timeScale = 1f;
        PrepararCamera();
        IrParaMenu();
    }

    void PrepararCamera()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var c = new GameObject("Main Camera");
            c.tag = "MainCamera";
            cam = c.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = Fases.H / (float)Fases.PPU * 0.5f;     // 4.5: mostra o cenário inteiro na altura
        cam.transform.position = new Vector3(0f, 2.5f, -10f);
        cam.transform.rotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
    }

    /// Cenário animado da nação do elemento (fogo vivo, chuva, pedras caindo ou ventania).
    void MostrarFundo(Elemento tema)
    {
        if (cenario != null) Destroy(cenario.gameObject);
        cenario = CenarioAnimado.Criar(tema, cam);
        cenario.transform.SetParent(transform, true);
        float meiaLargura = cam.orthographicSize * cam.aspect;
        Lutador.LimiteArena = Mathf.Min(7.4f, meiaLargura - 0.3f);
    }

    // ---------------- fluxo ----------------

    void IrParaMenu()
    {
        LimparFase();
        Time.timeScale = 1f;
        estado = EstadoJogo.Menu;
        MostrarFundo(Elemento.Fogo);
    }

    void LimparFase()
    {
        if (raiz != null) Destroy(raiz);
        foreach (var p in Projetil.Ativos.ToArray()) if (p) Destroy(p.gameObject);
        foreach (var a in AtaqueArea.Ativas.ToArray()) if (a) Destroy(a.gameObject);
        jogador = null; boss = null; parceira = null;
    }

    void IniciarFase(int i)
    {
        LimparFase();
        Time.timeScale = 1f;
        fase = i;
        MostrarFundo(Fases.Lista[i].elemento);
        raiz = new GameObject("Fase" + (i + 1));

        var gj = new GameObject("Jogador");
        gj.transform.SetParent(raiz.transform, false);
        gj.transform.position = new Vector3(-4f, 0f, 0f);
        jogador = gj.AddComponent<Jogador>();
        jogador.Iniciar(personagem);

        var gb = new GameObject("Boss_" + Fases.Lista[i].boss);
        gb.transform.SetParent(raiz.transform, false);
        gb.transform.position = new Vector3(4f, 0f, 0f);
        boss = gb.AddComponent<Boss>();
        boss.Iniciar(Fases.Lista[i]);

        tempoLuta = TEMPO_LUTA;
        venceuPorTempo = false;
        Mudar(EstadoJogo.Intro);
    }

    void Mudar(EstadoJogo e) { estado = e; desde = Time.unscaledTime; }
    float NoEstado { get { return Time.unscaledTime - desde; } }

    void Update()
    {
        switch (estado)
        {
            case EstadoJogo.Menu:
                if (Teclado.Apertou(Tecla.Um) || Teclado.Apertou(Tecla.Esquerda) || Teclado.Apertou(Tecla.A)) personagem = Personagem.Marcelo;
                if (Teclado.Apertou(Tecla.Dois) || Teclado.Apertou(Tecla.Direita) || Teclado.Apertou(Tecla.D)) personagem = Personagem.Davi;
                if (Teclado.Apertou(Tecla.Enter) || Teclado.Apertou(Tecla.Espaco)) IniciarFase(0);
                break;

            case EstadoJogo.Intro:
                if (NoEstado > 2f) Mudar(EstadoJogo.Lutando);
                break;

            case EstadoJogo.Lutando:
                if (Teclado.Apertou(Tecla.Esc)) { Time.timeScale = 0f; Mudar(EstadoJogo.Pausado); break; }
                tempoLuta -= Time.deltaTime;
                // fase dupla: a parceira entra quando a boss principal chega à metade da vida
                if (TemParceira && parceira == null && boss.Etapa2) ChamarParceira();
                if (BossesDerrotados) { Mudar(EstadoJogo.VitoriaFase); break; }
                if (jogador.Morto) { Mudar(EstadoJogo.Derrota); break; }
                if (tempoLuta <= 0f)
                {
                    // tempo esgotado: vence quem tiver mais vida (em %)
                    tempoLuta = 0f;
                    venceuPorTempo = true;
                    float vidaB = boss.vida + (parceira != null ? parceira.vida : 0);
                    float maxB = boss.vidaMax + (parceira != null ? parceira.vidaMax : 0);
                    bool ganhou = jogador.vida / (float)jogador.vidaMax > vidaB / maxB;
                    Mudar(ganhou ? EstadoJogo.VitoriaFase : EstadoJogo.Derrota);
                }
                Separar();
                break;

            case EstadoJogo.Pausado:
                if (Teclado.Apertou(Tecla.Esc)) { Time.timeScale = 1f; Mudar(EstadoJogo.Lutando); }
                if (Teclado.Apertou(Tecla.M)) IrParaMenu();
                break;

            case EstadoJogo.VitoriaFase:
                if (NoEstado > 1f && (Teclado.Apertou(Tecla.Enter) || Teclado.Apertou(Tecla.Espaco)))
                {
                    if (fase + 1 < Fases.Lista.Length) IniciarFase(fase + 1);
                    else Mudar(EstadoJogo.Final);
                }
                break;

            case EstadoJogo.Derrota:
                if (NoEstado > 1f && (Teclado.Apertou(Tecla.Enter) || Teclado.Apertou(Tecla.Espaco))) IniciarFase(fase);
                if (NoEstado > 1f && (Teclado.Apertou(Tecla.Esc) || Teclado.Apertou(Tecla.M))) IrParaMenu();
                break;

            case EstadoJogo.Final:
                if (NoEstado > 1f && (Teclado.Apertou(Tecla.Enter) || Teclado.Apertou(Tecla.Espaco))) IrParaMenu();
                break;
        }
    }

    bool TemParceira { get { return !string.IsNullOrEmpty(Fases.Lista[fase].parceira); } }

    bool BossesDerrotados
    {
        get
        {
            if (!boss.Morto) return false;
            if (!TemParceira) return true;
            return parceira != null && parceira.Morto;
        }
    }

    void ChamarParceira()
    {
        var f = Fases.Lista[fase];
        var gp = new GameObject("Boss_" + f.parceira);
        gp.transform.SetParent(raiz.transform, false);
        // cai do céu do lado oposto ao jogador
        float x = jogador.transform.position.x < 0f ? Lutador.LimiteArena - 1.2f : -Lutador.LimiteArena + 1.2f;
        gp.transform.position = new Vector3(x, 7f, 0f);
        parceira = gp.AddComponent<Boss>();
        parceira.Iniciar(Fases.Parceira(f));
        parceira.ChegarNaLuta(1.6f);
    }

    /// Boss viva mais perto de x (o jogador olha para ela quando está parado).
    public Boss BossMaisPerto(float x)
    {
        Boss melhor = null;
        foreach (var b in new[] { boss, parceira })
        {
            if (b == null || b.Morto) continue;
            if (melhor == null || Mathf.Abs(b.transform.position.x - x) < Mathf.Abs(melhor.transform.position.x - x)) melhor = b;
        }
        return melhor;
    }

    void Separar()
    {
        Separar(boss);
        Separar(parceira);
    }

    /// Impede que o jogador e uma boss fiquem um dentro do outro.
    void Separar(Boss boss)
    {
        if (jogador == null || boss == null || jogador.Morto || boss.Morto) return;
        Vector3 a = jogador.transform.position, b = boss.transform.position;
        float min = (jogador.tamanho.x + boss.tamanho.x) * 0.5f;
        float dx = b.x - a.x;
        if (Mathf.Abs(dx) >= min || Mathf.Abs(b.y - a.y) > 1.2f) return;
        float s = dx >= 0f ? 1f : -1f;
        if (dx == 0f) s = jogador.Direcao;
        float empurra = (min - Mathf.Abs(dx)) * 0.5f;
        float lim = Lutador.LimiteArena - min * 0.5f;
        jogador.transform.position = new Vector3(Mathf.Clamp(a.x - s * empurra, -lim, lim), a.y, a.z);
        boss.transform.position = new Vector3(Mathf.Clamp(b.x + s * empurra, -lim, lim), b.y, b.z);
    }

    // ---------------- telas (IMGUI, desenhadas numa tela virtual de 1280x720) ----------------

    void Estilos()
    {
        if (sTitulo != null) return;
        sTitulo = new GUIStyle(GUI.skin.label) { fontSize = 54, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        sTitulo.normal.textColor = new Color(1f, 0.85f, 0.45f);
        sCentro = new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        sCentro.normal.textColor = Color.white;
        sTexto = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
        sTexto.normal.textColor = Color.white;
        sPequeno = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
        sPequeno.normal.textColor = new Color(0.9f, 0.9f, 0.9f);
        sBotao = new GUIStyle(GUI.skin.button) { fontSize = 26, fontStyle = FontStyle.Bold };
    }

    void OnGUI()
    {
        Estilos();
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1280f, Screen.height / 720f, 1f));

        if (estado == EstadoJogo.Menu) { Menu(); return; }
        HUD();
        if (estado == EstadoJogo.Lutando && parceira != null && parceira.Chegando)
        {
            Faixa(280, 120);
            GUI.Label(new Rect(0, 290, 1280, 60), parceira.nome.ToUpper() + " ENTROU NA LUTA!", sTitulo);
            GUI.Label(new Rect(0, 350, 1280, 40), "As gêmeas do " + Elementos.Nome(parceira.elemento) + " agora lutam juntas", sCentro);
        }
        else
            foreach (var b in new[] { boss, parceira })
                if (estado == EstadoJogo.Lutando && b != null && b.Transformando)
                {
                    Faixa(280, 120);
                    GUI.Label(new Rect(0, 290, 1280, 60), "2ª ETAPA!", sTitulo);
                    GUI.Label(new Rect(0, 350, 1280, 40), b.nome + " despertou todo o poder do elemento " + Elementos.Nome(b.elemento), sCentro);
                    break;
                }
        switch (estado)
        {
            case EstadoJogo.Intro:
                Faixa(250, 200);
                var f = Fases.Lista[fase];
                GUI.Label(new Rect(0, 260, 1280, 60), "FASE " + (fase + 1) + " — " + f.titulo, sTitulo);
                GUI.Label(new Rect(0, 330, 1280, 50), f.Guardioes + (string.IsNullOrEmpty(f.parceira) ? ", guardiã(o)" : ", guardiãs") + " do elemento " + Elementos.Nome(f.elemento) +
                          "  ·  fraqueza: " + Elementos.Nome(Elementos.Oposto(f.elemento)), sCentro);
                if (NoEstado > 1.2f) GUI.Label(new Rect(0, 385, 1280, 50), "LUTE!", sCentro);
                break;
            case EstadoJogo.Pausado:
                Faixa(250, 220);
                GUI.Label(new Rect(0, 270, 1280, 60), "PAUSA", sTitulo);
                GUI.Label(new Rect(0, 340, 1280, 40), "ESC continua  ·  M volta ao menu", sCentro);
                if (GUI.Button(new Rect(440, 390, 190, 55), "Continuar", sBotao)) { Time.timeScale = 1f; Mudar(EstadoJogo.Lutando); }
                if (GUI.Button(new Rect(650, 390, 190, 55), "Menu", sBotao)) IrParaMenu();
                break;
            case EstadoJogo.VitoriaFase:
                Faixa(250, 220);
                GUI.Label(new Rect(0, 270, 1280, 60), venceuPorTempo ? "TEMPO! VOCÊ VENCEU" : "VITÓRIA!", sTitulo);
                GUI.Label(new Rect(0, 340, 1280, 40), Fases.Lista[fase].Guardioes + (TemParceira ? " foram derrotadas." : " foi derrotado(a)."), sCentro);
                if (GUI.Button(new Rect(490, 395, 300, 55), fase + 1 < Fases.Lista.Length ? "Próxima fase (Enter)" : "Final (Enter)", sBotao))
                { if (fase + 1 < Fases.Lista.Length) IniciarFase(fase + 1); else Mudar(EstadoJogo.Final); }
                break;
            case EstadoJogo.Derrota:
                Faixa(250, 220);
                GUI.Label(new Rect(0, 270, 1280, 60), venceuPorTempo ? "TEMPO ESGOTADO" : "DERROTA", sTitulo);
                GUI.Label(new Rect(0, 340, 1280, 40), "Enter tenta de novo  ·  ESC volta ao menu", sCentro);
                if (GUI.Button(new Rect(440, 395, 190, 55), "Tentar de novo", sBotao)) IniciarFase(fase);
                if (GUI.Button(new Rect(650, 395, 190, 55), "Menu", sBotao)) IrParaMenu();
                break;
            case EstadoJogo.Final:
                Faixa(200, 320);
                GUI.Label(new Rect(0, 230, 1280, 70), "4ELEMENTS — FIM", sTitulo);
                GUI.Label(new Rect(140, 310, 1000, 110), personagem + " derrotou " + TodosOsBosses() + " e dominou os 4 elementos!", sCentro);
                if (GUI.Button(new Rect(490, 440, 300, 55), "Voltar ao menu (Enter)", sBotao)) IrParaMenu();
                break;
        }
    }

    static string TodosOsBosses()
    {
        var nomes = new System.Collections.Generic.List<string>();
        foreach (var f in Fases.Lista) { nomes.Add(f.boss); if (!string.IsNullOrEmpty(f.parceira)) nomes.Add(f.parceira); }
        return nomes.Count < 2 ? string.Join("", nomes) : string.Join(", ", nomes.GetRange(0, nomes.Count - 1)) + " e " + nomes[nomes.Count - 1];
    }

    void Menu()
    {
        GUI.color = new Color(0f, 0f, 0f, 0.5f);      // escurece o cenário animado atrás do menu
        GUI.DrawTexture(new Rect(0, 0, 1280, 720), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(0, 40, 1280, 70), "4ELEMENTS", sTitulo);
        GUI.Label(new Rect(0, 105, 1280, 45), "A Lenda dos Dois Avatares", sCentro);
        GUI.Label(new Rect(0, 165, 1280, 30), "Escolha o seu Avatar (1 / 2 ou ← →) e aperte Enter", sCentro);

        Carta(new Rect(300, 215, 300, 330), Personagem.Marcelo, "Marcelo", "Vida 100 · equilibrado", "Marcelo");
        Carta(new Rect(680, 215, 300, 330), Personagem.Davi, "Davi", "Vida 90 · mais rápido e pula mais alto",
              Lutador.Quadros("Davi", "Idle_front").Length > 0 ? "Davi" : "Base");

        if (GUI.Button(new Rect(490, 565, 300, 60), "INICIAR", sBotao)) IniciarFase(0);
        GUI.Label(new Rect(140, 640, 1000, 70),
            "A/D ou ← → andar · W/Espaço pular · J ataque 1 · K ataque 2 · L troca elemento · G Estado Avatar (barra cheia) · ESC pausa", sPequeno);
    }

    void Carta(Rect r, Personagem p, string nome, string desc, string skin)
    {
        bool sel = personagem == p;
        GUI.color = sel ? new Color(1f, 0.85f, 0.4f, 0.9f) : new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = new Color(0.08f, 0.06f, 0.12f, 0.92f);
        GUI.DrawTexture(new Rect(r.x + 5, r.y + 5, r.width - 10, r.height - 10), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var q = Lutador.Quadros(skin, "Idle_front");
        if (q.Length > 0)
        {
            var s = q[(int)(Time.unscaledTime * 7f) % q.Length];
            // o boneco ocupa o centro do quadro de 256 px: recorta essa parte para aparecer grande
            Rect uv = new Rect(0.25f, 0.2f, 0.5f, 0.65f);
            GUI.DrawTextureWithTexCoords(new Rect(r.x + 50, r.y + 10, 200, 260), s.texture, uv);
        }
        GUI.Label(new Rect(r.x, r.y + 262, r.width, 36), nome, sCentro);
        var st = new GUIStyle(sPequeno) { alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(r.x + 10, r.y + 290, r.width - 20, 30), desc, st);
        if (GUI.Button(r, GUIContent.none, GUIStyle.none)) personagem = p;
    }

    void HUD()
    {
        if (jogador == null || boss == null) return;
        // jogador (esquerda)
        GUI.Label(new Rect(30, 18, 400, 30), jogador.nome + (jogador.AvatarAtivo ? "  — ESTADO AVATAR" : ""), sTexto);
        Barra(new Rect(30, 50, 420, 26), jogador.vida / (float)jogador.vidaMax, new Color(0.85f, 0.15f, 0.2f));
        Barra(new Rect(30, 80, 250, 12), jogador.barraEspiritual / jogador.barraMax,
              jogador.barraEspiritual >= jogador.barraMax ? Color.Lerp(Color.cyan, Color.white, Mathf.PingPong(Time.unscaledTime * 3f, 1f)) : new Color(0.4f, 0.8f, 1f));
        GUI.color = Elementos.Cor(jogador.elemento);
        GUI.DrawTexture(new Rect(30, 100, 26, 26), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(64, 98, 420, 30), "Elemento: " + Elementos.Nome(jogador.elemento) + "   (L troca)" +
                  (jogador.barraEspiritual >= jogador.barraMax && !jogador.AvatarAtivo ? "   G = AVATAR!" : ""), sPequeno);

        // boss (direita)
        var f = Fases.Lista[fase];
        var dir = new GUIStyle(sTexto) { alignment = TextAnchor.UpperRight };
        GUI.Label(new Rect(830, 18, 420, 30), boss.nome + " · " + Elementos.Nome(boss.elemento) + (boss.Etapa2 ? " · 2ª ETAPA" : ""), dir);
        Barra(new Rect(830, 50, 420, 26), boss.vida / (float)boss.vidaMax, Elementos.Cor(f.elemento) * 0.85f + new Color(0, 0, 0, 1));
        if (!boss.Etapa2)   // marca onde começa a segunda etapa (e a entrada da parceira)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(830 + 210 - 1, 46, 3, 34), Texture2D.whiteTexture);
        }
        if (parceira != null)
        {
            GUI.Label(new Rect(830, 84, 420, 30), parceira.nome + " · " + Elementos.Nome(parceira.elemento) + (parceira.Etapa2 ? " · 2ª ETAPA" : ""), dir);
            Barra(new Rect(1000, 116, 250, 14), parceira.vida / (float)parceira.vidaMax, Elementos.Cor(parceira.elemento) * 0.7f + new Color(0, 0, 0, 1));
        }

        // centro: tempo e fase
        GUI.Label(new Rect(565, 12, 150, 60), Mathf.CeilToInt(Mathf.Max(0f, tempoLuta)).ToString(), sTitulo);
        GUI.Label(new Rect(490, 68, 300, 30), "Fase " + (fase + 1) + " / " + Fases.Lista.Length, new GUIStyle(sPequeno) { alignment = TextAnchor.MiddleCenter });
    }

    void Barra(Rect r, float v, Color cor)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Texture2D.whiteTexture);
        GUI.color = new Color(0.25f, 0.25f, 0.25f, 1f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = cor;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Faixa(float y, float h)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.65f);
        GUI.DrawTexture(new Rect(0, y, 1280, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
