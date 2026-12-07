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
    GUIStyle sRotulo, sNomeCarta, sAcao, sHudNome, sHudNomeDireita, sHudDetalhe, sHudDetalheDireita, sTempo;
    static readonly Color Dourado = new Color(1f, 0.85f, 0.45f);
    static readonly Color Borda = new Color(0.42f, 0.32f, 0.31f);
    static readonly Color PainelEscuro = new Color(0.09f, 0.07f, 0.12f, 0.96f);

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
        sTitulo.normal.textColor = Dourado;
        sCentro = new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        sCentro.normal.textColor = Color.white;
        sTexto = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
        sTexto.normal.textColor = Color.white;
        sPequeno = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
        sPequeno.normal.textColor = new Color(0.9f, 0.9f, 0.9f);
        sBotao = new GUIStyle(GUI.skin.button) { fontSize = 26, fontStyle = FontStyle.Bold };
        sRotulo = new GUIStyle(sPequeno) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset() };
        sNomeCarta = new GUIStyle(sRotulo) { fontSize = 28, fontStyle = FontStyle.Bold };
        sAcao = new GUIStyle(sNomeCarta) { fontSize = 21 };
        sHudNome = new GUIStyle(sAcao) { alignment = TextAnchor.MiddleLeft };
        sHudNomeDireita = new GUIStyle(sHudNome) { alignment = TextAnchor.MiddleRight };
        sHudDetalhe = new GUIStyle(sRotulo) { alignment = TextAnchor.MiddleLeft };
        sHudDetalheDireita = new GUIStyle(sHudDetalhe) { alignment = TextAnchor.MiddleRight };
        sTempo = new GUIStyle(sTitulo) { fontSize = 36, padding = new RectOffset() };
    }

    void OnGUI()
    {
        Estilos();
        Matrix4x4 matriz = GUI.matrix;
        try
        {
            float escala = Mathf.Min(Screen.width / 560f, Screen.height / 700f);
            GUI.matrix = matriz * Matrix4x4.Scale(new Vector3(escala, escala, 1f));
            float largura = Screen.width / escala;
            float altura = Screen.height / escala;
            if (estado == EstadoJogo.Menu)
            {
                Menu(largura, altura);
                return;
            }

            HUD(largura);
            float escalaFaixa = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            var origemFaixa = new Vector3((Screen.width - 1280f * escalaFaixa) * 0.5f,
                                          (Screen.height - 720f * escalaFaixa) * 0.5f, 0f);
            GUI.matrix = matriz * Matrix4x4.TRS(origemFaixa, Quaternion.identity,
                new Vector3(escalaFaixa, escalaFaixa, 1f));
            DesenharLuta();
        }
        finally
        {
            GUI.matrix = matriz;
        }
    }

    void DesenharLuta()
    {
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

    void Menu(float largura, float altura)
    {
        Preencher(new Rect(0, 0, largura, altura), new Color(0.04f, 0.02f, 0.08f, 0.56f));
        float centro = largura * 0.5f;
        float topo = (altura - 660f) * 0.5f;
        float larguraConteudo = Mathf.Min(largura - 40f, 710f);
        float esquerda = centro - larguraConteudo * 0.5f;

        GUI.Label(new Rect(esquerda, topo, larguraConteudo, 68), "4ELEMENTS", sTitulo);
        GUI.Label(new Rect(esquerda, topo + 68, larguraConteudo, 34), "A Lenda dos Dois Avatares", sNomeCarta);
        GUI.Label(new Rect(esquerda, topo + 116, larguraConteudo, 26), "Escolha seu avatar  ·  1 / 2 ou ← →", sRotulo);

        const float espacoCartas = 16f;
        float larguraCarta = (larguraConteudo - espacoCartas) * 0.5f;
        Carta(new Rect(esquerda, topo + 156, larguraCarta, 312), Personagem.Marcelo, "Marcelo",
              "100 de vida", "Estilo equilibrado", "Marcelo", "1");
        Carta(new Rect(centro + espacoCartas * 0.5f, topo + 156, larguraCarta, 312), Personagem.Davi, "Davi",
              "90 de vida", "Mais rápido e pula mais alto",
              Lutador.Quadros("Davi", "Idle_front").Length > 0 ? "Davi" : "Base", "2");

        if (BotaoInterface(new Rect(centro - 140, topo + 484, 280, 52), "Iniciar  ·  Enter"))
            IniciarFase(0);

        Moldura(new Rect(esquerda, topo + 556, larguraConteudo, 96), Borda);
        GUI.Label(new Rect(esquerda + 12, topo + 562, larguraConteudo - 24, 26),
            "A/D ou ← →  Mover    ·    W/Espaço  Pular", sRotulo);
        GUI.Label(new Rect(esquerda + 12, topo + 590, larguraConteudo - 24, 26),
            "J / K  Atacar    ·    L  Trocar elemento    ·    Esc  Pausar", sRotulo);
        GUI.Label(new Rect(esquerda + 12, topo + 618, larguraConteudo - 24, 26),
            "G  Estado Avatar com a barra cheia", sRotulo);
    }

    void Carta(Rect r, Personagem p, string nome, string vida, string desc, string skin, string atalho)
    {
        bool selecionado = personagem == p;
        bool sobre = r.Contains(Event.current.mousePosition);
        Color corBorda = selecionado ? Dourado : sobre ? Color.white : Borda;
        Moldura(r, corBorda);
        Preencher(new Rect(r.x + 12, r.y + 12, r.width - 24, 174), new Color(0.15f, 0.10f, 0.17f));
        GUI.Label(new Rect(r.x + 16, r.y + 16, 30, 26), atalho, sRotulo);

        var quadros = Lutador.Quadros(skin, "Idle_front");
        if (quadros.Length > 0)
        {
            var sprite = quadros[(int)(Time.unscaledTime * 7f) % quadros.Length];
            // O retrato mantém a proporção do recorte original de 128 por 160 pixels.
            GUI.DrawTextureWithTexCoords(new Rect(r.center.x - 64, r.y + 20, 128, 160),
                sprite.texture, new Rect(0.25f, 0.25f, 0.5f, 0.625f));
        }

        GUI.Label(new Rect(r.x + 10, r.y + 192, r.width - 20, 35), nome, sNomeCarta);
        GUI.Label(new Rect(r.x + 10, r.y + 230, r.width - 20, 24), vida, sRotulo);
        GUI.Label(new Rect(r.x + 8, r.y + 256, r.width - 16, 23), desc, sRotulo);
        if (selecionado)
            GUI.Label(new Rect(r.x + 10, r.y + 280, r.width - 20, 24), "Selecionado", sRotulo);
        if (GUI.Button(r, GUIContent.none, GUIStyle.none)) personagem = p;
    }

    bool BotaoInterface(Rect r, string texto, bool primario = true)
    {
        bool sobre = r.Contains(Event.current.mousePosition);
        Color fundo = primario ? Dourado : PainelEscuro;
        if (sobre) fundo = Color.Lerp(fundo, Color.white, 0.25f);
        Preencher(r, primario ? Dourado : Borda);
        Preencher(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), fundo);
        Color anterior = GUI.contentColor;
        GUI.contentColor = primario ? new Color(0.15f, 0.10f, 0.15f) : Color.white;
        GUI.Label(r, texto, sAcao);
        GUI.contentColor = anterior;
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    static void Moldura(Rect r, Color borda)
    {
        Preencher(r, borda);
        Preencher(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), PainelEscuro);
    }

    static void Preencher(Rect r, Color cor)
    {
        Color anterior = GUI.color;
        GUI.color = cor;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = anterior;
    }

    void HUD(float largura)
    {
        if (jogador == null || boss == null) return;

        const float margem = 16f;
        const float larguraTempo = 84f;
        float centro = largura * 0.5f;
        float larguraPainel = Mathf.Min(380f, (largura - larguraTempo) * 0.5f - 2 * margem);
        float recuo = Mathf.Max(margem, (largura - 1440f) * 0.5f);
        var painelJogador = new Rect(recuo, margem, larguraPainel, 128);
        var painelBoss = new Rect(largura - recuo - larguraPainel, margem, larguraPainel, parceira != null ? 132 : 76);
        var painelTempo = new Rect(centro - larguraTempo * 0.5f, margem, larguraTempo, 76);
        Moldura(painelJogador, Borda);
        Moldura(painelBoss, Borda);
        Moldura(painelTempo, Borda);

        DesenharHudJogador(painelJogador);
        DesenharHudBoss(boss, new Rect(painelBoss.x + 10, painelBoss.y + 6, painelBoss.width - 20, 60), true);
        if (parceira != null)
            DesenharHudBoss(parceira, new Rect(painelBoss.x + 10, painelBoss.y + 70, painelBoss.width - 20, 54), false);

        GUI.Label(new Rect(painelTempo.x, painelTempo.y + 3, larguraTempo, 44),
            Mathf.CeilToInt(Mathf.Max(0f, tempoLuta)).ToString(), sTempo);
        GUI.Label(new Rect(painelTempo.x, painelTempo.y + 47, larguraTempo, 22),
            "Fase " + (fase + 1) + "/" + Fases.Lista.Length, sRotulo);
    }

    void DesenharHudJogador(Rect r)
    {
        float x = r.x + 10;
        float largura = r.width - 20;
        bool energiaCheia = jogador.barraEspiritual >= jogador.barraMax;
        GUI.Label(new Rect(x, r.y + 6, largura, 24), jogador.nome, sHudNome);
        Barra(new Rect(x, r.y + 33, largura, 12), jogador.vida / (float)jogador.vidaMax, new Color(0.93f, 0.27f, 0.3f));
        GUI.Label(new Rect(x, r.y + 50, largura, 22), "Energia espiritual", sHudDetalhe);
        Barra(new Rect(x, r.y + 73, largura, 8), jogador.barraEspiritual / jogador.barraMax,
            energiaCheia ? Color.cyan : new Color(0.4f, 0.8f, 1f));
        Preencher(new Rect(x, r.y + 89, 12, 12), Elementos.Cor(jogador.elemento));
        GUI.Label(new Rect(x + 19, r.y + 84, largura - 19, 22),
            Elementos.Nome(jogador.elemento) + "  ·  L troca", sHudDetalhe);
        if (jogador.AvatarAtivo || energiaCheia)
            GUI.Label(new Rect(x, r.y + 104, largura, 21),
                jogador.AvatarAtivo ? "Estado Avatar ativo" : "G  Ativar Estado Avatar", sHudDetalhe);
    }

    void DesenharHudBoss(Boss inimigo, Rect r, bool principal)
    {
        GUI.Label(new Rect(r.x, r.y, r.width, 23), inimigo.nome, sHudNomeDireita);
        GUI.Label(new Rect(r.x, r.y + 23, r.width, 21),
            Elementos.Nome(inimigo.elemento) + (inimigo.Etapa2 ? "  ·  2ª etapa" : ""), sHudDetalheDireita);

        var barra = new Rect(r.x, r.y + 46, r.width, principal ? 12 : 8);
        Barra(barra, inimigo.vida / (float)inimigo.vidaMax, Elementos.Cor(inimigo.elemento));
        if (principal && !inimigo.Etapa2)
            Preencher(new Rect(barra.center.x - 1, barra.y, 2, barra.height), Color.white);
    }

    static void Barra(Rect r, float valor, Color cor)
    {
        Preencher(r, new Color(0.26f, 0.23f, 0.29f));
        float largura = r.width * Mathf.Clamp01(valor);
        if (largura > 0f)
            Preencher(new Rect(r.x, r.y, largura, r.height), cor);
    }

    void Faixa(float y, float h)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.65f);
        GUI.DrawTexture(new Rect(0, y, 1280, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
