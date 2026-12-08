using UnityEngine;

public enum EstadoJogo { Menu, Intro, Lutando, Pausado, VitoriaFase, Derrota, Final, Despertar, VersusPreparacao, VersusFimDoRound, VersusResultado }

/// Controla o jogo inteiro: menu, as lutas, HUD e telas de vitória/derrota.
/// Se monta sozinho ao dar Play em QUALQUER cena (não precisa montar nada no editor).
public partial class Jogo : MonoBehaviour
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
    float tremorAte, intensidadeTremor, aspectoArena;
    public bool EmDespertar => estado == EstadoJogo.Despertar;
    GameObject raiz;
    CenarioAnimado cenario;
    float desde;
    bool venceuPorTempo;
    GUIStyle sTitulo, sRotulo, sNomeCarta, sAcao, sAcaoPrimaria, sTituloPainel, sMensagem, sTempo;
    GUIStyle sHudNome, sHudNomeDireita, sHudDetalhe, sHudDetalheDireita;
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
        // sem AudioListener na cena a trilha sonora não toca
        if (Object.FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        cam.orthographicSize = Fases.H / (float)Fases.PPU * 0.5f;     // 4.5: mostra o cenário inteiro na altura
        cam.transform.position = new Vector3(0f, 2.5f, -10f);
        cam.transform.rotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
    }

    /// Cenário animado da nação do elemento (fogo vivo, chuva, pedras caindo ou ventania).
    void MostrarFundo(Elemento tema, bool vaatu = false)
    {
        if (cenario != null) Destroy(cenario.gameObject);
        bool ultima = estado != EstadoJogo.Menu && fase == Fases.Lista.Length - 1;
        cam.orthographicSize = ultima ? Mathf.Max(4.5f, 4.8f / cam.aspect) : 4.5f;
        aspectoArena = cam.aspect;
        cam.transform.position = new Vector3(0, 2.5f, -10f);
        intensidadeTremor = 0;
        tremorAte = 0;
        cenario = CenarioAnimado.Criar(tema, cam, vaatu);
        cenario.transform.SetParent(transform, true);
        float meiaLargura = cam.orthographicSize * cam.aspect;
        Lutador.LimiteArena = Mathf.Min(7.4f, meiaLargura - 0.3f);
    }

    // ---------------- fluxo ----------------

    void IrParaMenu()
    {
        LimparFase();
        versus = null;
        Time.timeScale = 1f;
        estado = EstadoJogo.Menu;
        Musica.Abafar(false);
        Musica.Tocar("Menu");
        MostrarFundo(Elemento.Fogo);
    }

    void LimparFase()
    {
        if (raiz != null)
        {
            if (versus != null) raiz.SetActive(false);
            Destroy(raiz);
        }
        LimparEfeitosDeCombate();
        jogador = null; jogador2 = null; boss = null; parceira = null;
    }

    void LimparEfeitosDeCombate()
    {
        foreach (var p in Projetil.Ativos.ToArray()) if (p) RemoverEfeito(p.gameObject);
        foreach (var a in AtaqueArea.Ativas.ToArray()) if (a) RemoverEfeito(a.gameObject);
    }

    void RemoverEfeito(GameObject objeto)
    {
        if (versus != null) objeto.SetActive(false);
        Destroy(objeto);
    }

    void IniciarFase(int i)
    {
        LimparFase();
        Time.timeScale = 1f;
        fase = i;
        MostrarFundo(Fases.Lista[i].elemento, Fases.Lista[i].cenarioVaatu);
        TocarMusicaDaFase(Fases.Lista[i]);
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

    void Mudar(EstadoJogo e)
    {
        estado = e;
        desde = Time.unscaledTime;
        Musica.Abafar(e == EstadoJogo.Pausado);
        if (e == EstadoJogo.Final) Musica.Tocar("Menu", 2f);
    }

    // Música da fase. Se a da forma humana não existir, já começa com a do despertar.
    static void TocarMusicaDaFase(DadosFase f)
    {
        string nome = f.musica;
        bool temDespertar = !string.IsNullOrEmpty(f.musicaDespertar);
        if (temDespertar && (string.IsNullOrEmpty(nome) || Resources.Load<AudioClip>("Musicas/" + nome) == null))
            nome = f.musicaDespertar;
        Musica.Tocar(nome);
    }
    float NoEstado { get { return Time.unscaledTime - desde; } }

    public void IniciarDespertar()
    {
        jogador.CancelarAtaque();
        jogador.vel = Vector2.zero;
        foreach (var p in Projetil.Ativos.ToArray()) { p.gameObject.SetActive(false); Destroy(p.gameObject); }
        foreach (var a in AtaqueArea.Ativas.ToArray()) { a.gameObject.SetActive(false); Destroy(a.gameObject); }
        Mudar(EstadoJogo.Despertar);
        TremerArena(3.4f, 0.13f);
        var dadosFase = Fases.Lista[fase];
        if (!string.IsNullOrEmpty(dadosFase.musicaDespertar)) Musica.Tocar(dadosFase.musicaDespertar, 2.5f);
    }

    public void TremerArena(float duracao, float intensidade)
    {
        tremorAte = Mathf.Max(tremorAte, Time.time + duracao);
        intensidadeTremor = Mathf.Max(intensidadeTremor, intensidade);
    }

    void LateUpdate()
    {
        if (cam == null) return;
        if (boss != null && boss.Espiritual && Mathf.Abs(cam.aspect - aspectoArena) > 0.01f)
        {
            aspectoArena = cam.aspect;
            cam.orthographicSize = Mathf.Max(4.5f, (Lutador.LimiteArena + 0.5f) / aspectoArena);
            cam.transform.position = new Vector3(0, 2.5f, -10f);
            if (cenario != null) Destroy(cenario.gameObject);
            cenario = CenarioAnimado.Criar(Fases.Lista[fase].elemento, cam, Fases.Lista[fase].cenarioVaatu);
            cenario.transform.SetParent(transform, true);
        }
        Vector2 centroCamera = new Vector2(0f, 2.5f);
        if (jogador2 != null)
        {
            if (estado == EstadoJogo.Lutando) AtualizarRoundVersus();
            centroCamera = AtualizarCameraVersus();
        }
        if (Time.time >= tremorAte) intensidadeTremor = 0f;
        float forca = intensidadeTremor * Mathf.Clamp01((tremorAte - Time.time) * 6f);
        float t = Time.time;
        cam.transform.position = new Vector3(centroCamera.x + Mathf.Sin(t * 66f) * forca, centroCamera.y + Mathf.Sin(t * 81f) * forca * 0.7f, -10f);
    }

    void Update()
    {
        if (versus != null) { AtualizarVersus(); return; }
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

            case EstadoJogo.Despertar:
                boss.AtualizarDespertar();
                if (!boss.Transformando) Mudar(EstadoJogo.Lutando);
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

    /// Mantém lutadores em lados distintos quando colidem no chão.
    void Separar(Boss inimigo) => Separar(jogador, inimigo);

    static void Separar(Lutador primeiro, Lutador segundo, bool ajustarCantos = false)
    {
        if (primeiro == null || segundo == null || primeiro.Morto || segundo.Morto) return;
        Vector3 a = primeiro.transform.position, b = segundo.transform.position;
        float min = (primeiro.tamanho.x + segundo.tamanho.x) * 0.5f;
        float dx = b.x - a.x;
        if (Mathf.Abs(dx) >= min || Mathf.Abs(b.y - a.y) > 1.2f) return;
        float s = dx >= 0f ? 1f : -1f;
        if (dx == 0f) s = primeiro.Direcao;
        float empurra = (min - Mathf.Abs(dx)) * 0.5f;
        float margem1 = ajustarCantos ? primeiro.tamanho.x : min;
        float margem2 = ajustarCantos ? segundo.tamanho.x : min;
        float lim1 = Lutador.LimiteArena - margem1 * 0.5f;
        float lim2 = Lutador.LimiteArena - margem2 * 0.5f;
        float x1 = Mathf.Clamp(a.x - s * empurra, -lim1, lim1);
        float x2 = Mathf.Clamp(b.x + s * empurra, -lim2, lim2);
        if (ajustarCantos)
        {
            x2 = Mathf.Clamp(x2 + s * Mathf.Max(0f, min - s * (x2 - x1)), -lim2, lim2);
            x1 = Mathf.Clamp(x1 - s * Mathf.Max(0f, min - s * (x2 - x1)), -lim1, lim1);
        }
        primeiro.transform.position = new Vector3(x1, a.y, a.z);
        segundo.transform.position = new Vector3(x2, b.y, b.z);
    }

    // ---------------- interface IMGUI ----------------

    void Estilos()
    {
        if (sTitulo != null) return;
        sRotulo = new GUIStyle(GUI.skin.label)
        {
            fontSize = 17,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            padding = new RectOffset()
        };
        sRotulo.normal.textColor = new Color(0.94f, 0.91f, 0.94f);
        sTitulo = new GUIStyle(sRotulo) { fontSize = 54, fontStyle = FontStyle.Bold };
        sTitulo.normal.textColor = Dourado;
        sTituloPainel = new GUIStyle(sTitulo) { fontSize = 38 };
        sNomeCarta = new GUIStyle(sRotulo) { fontSize = 28, fontStyle = FontStyle.Bold };
        sAcao = new GUIStyle(sNomeCarta) { fontSize = 21 };
        sAcaoPrimaria = new GUIStyle(sAcao);
        sAcaoPrimaria.normal.textColor = new Color(0.15f, 0.10f, 0.15f);
        sMensagem = new GUIStyle(sRotulo) { fontSize = 22 };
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

            if (versus != null)
            {
                DesenharVersus(largura, altura);
                return;
            }
            HUD(largura);
            DesenharTelasDaLuta(largura, altura);
        }
        finally
        {
            GUI.matrix = matriz;
        }
    }

    void DesenharTelasDaLuta(float largura, float altura)
    {
        switch (estado)
        {
            case EstadoJogo.Lutando:
                DesenharAviso(largura, altura);
                break;

            case EstadoJogo.Intro:
                var dados = Fases.Lista[fase];
                PainelMensagem(largura, altura, dados.titulo,
                    dados.Guardioes + "  ·  " + (dados.espiritual ? "Dobrador espiritual" : Elementos.Nome(dados.elemento)) +
                    "\nFraqueza: " + Elementos.Nome(Elementos.Oposto(dados.elemento)),
                    "Fase " + (fase + 1) + " de " + Fases.Lista.Length, NoEstado > 1.2f ? "LUTE!" : "");
                break;

            case EstadoJogo.Despertar:
                float progresso = boss.ProgressoDespertar;
                Preencher(new Rect(0, 0, largura, altura), new Color(0.10f, 0.015f, 0.04f,
                    Mathf.Sin(progresso * Mathf.PI) * 0.72f));
                AvisoCombate(largura, "HALLISON — AVATAR DE VAATU", "A escuridão encontrou seu Avatar.", altura);
                break;

            case EstadoJogo.Pausado:
                var pausa = PainelMensagem(largura, altura, "Pausa", "Esc continua  ·  M volta ao menu", "", "", true);
                if (BotaoInterface(new Rect(pausa.x, pausa.y, (pausa.width - 12) * 0.5f, pausa.height), "Continuar"))
                {
                    Time.timeScale = 1f;
                    Mudar(EstadoJogo.Lutando);
                }
                if (BotaoInterface(new Rect(pausa.center.x + 6, pausa.y, (pausa.width - 12) * 0.5f, pausa.height),
                    "Menu", false))
                    IrParaMenu();
                break;

            case EstadoJogo.VitoriaFase:
                bool temProximaFase = fase + 1 < Fases.Lista.Length;
                var vitoria = PainelMensagem(largura, altura, venceuPorTempo ? "Vitória por tempo" : "Vitória!",
                    venceuPorTempo ? "Você terminou com uma proporção maior de vida." :
                    "Fase concluída  ·  " + Fases.Lista[fase].Guardioes, "", "", true);
                if (BotaoInterface(vitoria, temProximaFase ? "Próxima fase  ·  Enter" : "Ver final  ·  Enter"))
                {
                    if (temProximaFase) IniciarFase(fase + 1);
                    else Mudar(EstadoJogo.Final);
                }
                break;

            case EstadoJogo.Derrota:
                var derrota = PainelMensagem(largura, altura, venceuPorTempo ? "Tempo esgotado" : "Derrota",
                    "Enter tenta de novo  ·  Esc volta ao menu", "", "", true);
                if (BotaoInterface(new Rect(derrota.x, derrota.y, (derrota.width - 12) * 0.5f, derrota.height), "Tentar de novo"))
                    IniciarFase(fase);
                if (BotaoInterface(new Rect(derrota.center.x + 6, derrota.y, (derrota.width - 12) * 0.5f, derrota.height),
                    "Menu", false))
                    IrParaMenu();
                break;

            case EstadoJogo.Final:
                var final = PainelMensagem(largura, altura, "4ELEMENTS — Fim",
                    personagem + " derrotou " + TodosOsBosses() + " e dominou os 4 elementos!", "", "", true);
                if (BotaoInterface(final, "Voltar ao menu  ·  Enter")) IrParaMenu();
                break;
        }
    }

    void DesenharAviso(float largura, float altura)
    {
        if (parceira != null && parceira.Chegando)
        {
            AvisoCombate(largura, parceira.nome + " entrou na luta!",
                "As gêmeas do " + Elementos.Nome(parceira.elemento) + " agora lutam juntas.");
            return;
        }

        Boss transformando = boss != null && boss.Transformando ? boss : parceira;
        if (transformando != null && transformando.Transformando)
            AvisoCombate(largura, "2ª etapa!", transformando.nome + " despertou o poder de " +
                Elementos.Nome(transformando.elemento) + ".");
        else if (boss != null && boss.VaatuManifesto && boss.EmAtaque && !string.IsNullOrEmpty(boss.GolpeSombrio))
            AvisoCombate(largura, boss.GolpeSombrio, "Antecipe o disparo ou saia da área marcada.", altura);
        else if (boss != null && boss.EmDueto)
            AvisoCombate(largura, "Dueto das gêmeas", "Duda abre a rajada. Clara lança o golpe pesado.");
    }

    void AvisoCombate(float largura, string titulo, string mensagem, float? alturaTela = null)
    {
        float larguraPainel = Mathf.Min(largura - 32, 520);
        float larguraTexto = larguraPainel - 32;
        float alturaTitulo = AlturaTexto(titulo, sNomeCarta, larguraTexto);
        float alturaMensagem = AlturaTexto(mensagem, sMensagem, larguraTexto);
        float alturaPainel = 30 + alturaTitulo + alturaMensagem;
        float topo = alturaTela.HasValue ? alturaTela.Value - alturaPainel - 24f : 160f;
        var r = new Rect((largura - larguraPainel) * 0.5f, topo, larguraPainel, alturaPainel);
        Moldura(r, Borda);
        GUI.Label(new Rect(r.x + 16, r.y + 10, larguraTexto, alturaTitulo), titulo, sNomeCarta);
        GUI.Label(new Rect(r.x + 16, r.y + 16 + alturaTitulo, larguraTexto, alturaMensagem), mensagem, sMensagem);
    }

    Rect PainelMensagem(float largura, float altura, string titulo, string mensagem,
        string rotulo, string rodape, bool comAcoes = false)
    {
        const float margem = 24;
        float larguraPainel = Mathf.Min(largura - 32, 680);
        float larguraTexto = larguraPainel - 2 * margem;
        float alturaTitulo = AlturaTexto(titulo, sTituloPainel, larguraTexto);
        float alturaMensagem = AlturaTexto(mensagem, sMensagem, larguraTexto);
        float alturaRotulo = string.IsNullOrEmpty(rotulo) ? 0 : 28;
        float alturaRodape = comAcoes ? 72 : string.IsNullOrEmpty(rodape) ? 0 : 48;
        float alturaPainel = 2 * margem + alturaRotulo + alturaTitulo + 12 + alturaMensagem + alturaRodape;
        var r = new Rect((largura - larguraPainel) * 0.5f, (altura - alturaPainel) * 0.5f, larguraPainel, alturaPainel);
        if (comAcoes)
            Preencher(new Rect(0, 0, largura, altura), new Color(0.03f, 0.02f, 0.06f, 0.58f));
        Moldura(r, Borda);
        Preencher(new Rect(r.center.x - 36, r.y, 72, 3), Dourado);

        float x = r.x + margem;
        float y = r.y + margem;
        if (alturaRotulo > 0)
            GUI.Label(new Rect(x, y, larguraTexto, alturaRotulo), rotulo, sRotulo);
        y += alturaRotulo;
        GUI.Label(new Rect(x, y, larguraTexto, alturaTitulo), titulo, sTituloPainel);
        y += alturaTitulo + 12;
        GUI.Label(new Rect(x, y, larguraTexto, alturaMensagem), mensagem, sMensagem);
        y += alturaMensagem;
        if (!string.IsNullOrEmpty(rodape))
            GUI.Label(new Rect(x, y + 12, larguraTexto, 36), rodape, sNomeCarta);

        float larguraAcoes = Mathf.Min(larguraTexto, 440);
        return new Rect(r.center.x - larguraAcoes * 0.5f, y + 20, larguraAcoes, 52);
    }

    static float AlturaTexto(string texto, GUIStyle estilo, float largura)
    {
        return Mathf.Ceil(estilo.CalcHeight(new GUIContent(texto), largura)) + 4;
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
              "100 de vida", "Forte e mais lento", "Marcelo", "1");
        Carta(new Rect(centro + espacoCartas * 0.5f, topo + 156, larguraCarta, 312), Personagem.Davi, "Davi",
              "90 de vida", "Baixo e ágil",
              Lutador.Quadros("Davi", "Idle_front").Length > 0 ? "Davi" : "Base", "2");

        float larguraBotoes = Mathf.Min(larguraConteudo, 560f);
        float inicioBotoes = centro - larguraBotoes * 0.5f;
        if (BotaoInterface(new Rect(inicioBotoes, topo + 484, 190, 52), "História · Enter"))
            IniciarFase(0);
        if (BotaoInterface(new Rect(inicioBotoes + 200, topo + 484, larguraBotoes - 200, 52), "Versus Local — 2 Jogadores", false))
            AbrirVersus();

        Moldura(new Rect(esquerda, topo + 556, larguraConteudo, 96), Borda);
        GUI.Label(new Rect(esquerda + 12, topo + 562, larguraConteudo - 24, 26),
            "A/D ou ← →  Mover    ·    W/Espaço  Pular", sRotulo);
        GUI.Label(new Rect(esquerda + 12, topo + 590, larguraConteudo - 24, 26),
            "L  Leve    ·    P  Pesado    ·    E  Elemento    ·    Esc  Pausa", sRotulo);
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
            // Recorte de 128 × 192 px com o mesmo enquadramento para os dois portes.
            GUI.DrawTextureWithTexCoords(new Rect(r.center.x - 56, r.y + 15, 112, 168),
                sprite.texture, new Rect(0.25f, 0.25f, 0.5f, 0.75f));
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
        GUI.Label(r, texto, primario ? sAcaoPrimaria : sAcao);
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
            Elementos.Nome(jogador.elemento) + "  ·  E troca", sHudDetalhe);
        if (jogador.AvatarAtivo || energiaCheia)
            GUI.Label(new Rect(x, r.y + 104, largura, 21),
                jogador.AvatarAtivo ? "Estado Avatar ativo" : "G  Ativar Avatar", sHudDetalhe);
    }

    void DesenharHudBoss(Boss inimigo, Rect r, bool principal)
    {
        GUI.Label(new Rect(r.x, r.y, r.width, 23), inimigo.nome, sHudNomeDireita);
        string afinidade = inimigo.Espiritual
            ? inimigo.Etapa2 ? "Avatar de Vaatu" : "Avatar Sombrio"
            : Elementos.Nome(inimigo.elemento) + (inimigo.Etapa2 ? "  ·  2ª etapa" : "");
        GUI.Label(new Rect(r.x, r.y + 23, r.width, 21), afinidade, sHudDetalheDireita);

        var barra = new Rect(r.x, r.y + 46, r.width, principal ? 12 : 8);
        Barra(barra, inimigo.vida / (float)inimigo.vidaMax,
            inimigo.Espiritual ? new Color(0.93f, 0.29f, 0.39f) : Elementos.Cor(inimigo.elemento));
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
}
