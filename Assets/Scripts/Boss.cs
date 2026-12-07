using UnityEngine;

/// Boss de cada fase (Yuri, Clara e Duda, Everton, Emerson, Hallison).
/// Guardiões usam a afinidade da fase. Hallison é o único Avatar adversário.
public class Boss : Lutador
{
    public float intervaloAtaque = 1.8f;
    [Range(0f, 1f)] public float chanceEspecial = 0.3f;
    public float multiplicadorDano = 1f;

    [Header("Segunda etapa")]
    public float duracaoTransformacao = 1.6f;
    public bool Espiritual { get; private set; }
    public bool EmDueto => Time.time < duetoAte && !Morto;
    public bool VaatuManifesto { get; private set; }
    public string GolpeSombrio { get; private set; }
    public float ProgressoDespertar => Mathf.Clamp01(1f - (transformaAte - Time.time) / duracaoTransformacao);
    public bool Etapa2 { get; private set; }
    public bool Transformando { get { return Time.time < transformaAte; } }
    /// Entrando na luta no meio da fase (parceira): cai do céu, invulnerável e sem atacar.
    public bool Chegando { get { return Time.time < chegaAte; } }

    float proxAtaque, proxDecisao, intencao, transformaAte, chegaAte, proxDueto, duetoAte;
    int golpes, golpesSombrios, afinidadesUsadas;
    DadosAtaque planejado;
    float planejarAte;
    SpriteRenderer auraSR;

    protected override float AlturaLancamento => VaatuManifesto ? transform.position.y + 1.85f : base.AlturaLancamento;
    protected override float EscalaVisual => VaatuManifesto ? 1.95f : 1f;
    protected override int ModificarDano(int dano)
    {
        if (nome == "Everton") return Mathf.RoundToInt(dano * 0.88f);
        return Espiritual && !Etapa2 ? Mathf.Min(dano, vida - 1) : dano;
    }
    protected override float MultRecuo { get { return Etapa2 ? 0.3f : 0.5f; } }

    public void Iniciar(DadosFase f)
    {
        nome = f.boss;
        time = 1;
        Espiritual = f.espiritual;
        tamanho = f.porte;
        usa4Elementos = false;
        elemento = f.elemento;
        vidaMax = f.vida;
        velocidade = f.velocidade;
        forcaPulo = 10f;
        intervaloAtaque = f.intervalo;
        chanceEspecial = f.chanceEspecial;
        multiplicadorDano = f.multiplicadorDano;
        Direcao = -1;
        // usa Resources/Personagens/<Nome do boss> se existir; senão, o boneco padrão tingido com a cor do elemento
        if (Quadros(nome, "Idle_side_right").Length > 0) Montar(nome, Color.white, 9);
        else Montar("Base", Color.Lerp(Color.white, Elementos.Cor(f.elemento), 0.55f), 9);

        var a = new GameObject("AuraEtapa2");
        a.transform.SetParent(transform, false);
        a.transform.localPosition = new Vector3(0f, tamanho.y * 0.5f, 0f);
        auraSR = a.AddComponent<SpriteRenderer>();
        var selos = Espiritual ? Ataques.Quadros("Espirito_Selo") : System.Array.Empty<Sprite>();
        auraSR.sprite = selos.Length > 0 ? selos[0] : Elementos.Circulo();
        auraSR.sortingOrder = 8;
        a.SetActive(false);

        proxAtaque = Time.time + 1.2f;
        proxDueto = Time.time + 4.5f;
    }

    /// Entrada da parceira: cai do alto com um clarão do elemento e só começa a atacar depois.
    public void ChegarNaLuta(float duracao)
    {
        chegaAte = Time.time + duracao;
        invulneravelAte = chegaAte;
        proxAtaque = chegaAte + 0.6f;
        vel = Vector2.zero;
    }

    public override bool ReceberDano(int dano, Elemento e, Vector2 forca, Lutador atacante)
    {
        if (Transformando || Chegando) return false;
        bool acertou = base.ReceberDano(dano, e, forca, atacante);
        if (acertou && !Etapa2 && vida <= vidaMax / 2)
        {
            if (vida <= 0) vida = 1;   // não morre antes de mostrar a segunda etapa
            IniciarEtapa2();
        }
        return acertou;
    }

    void IniciarEtapa2()
    {
        CancelarAtaque();
        planejado = null;
        Etapa2 = true;
        transformaAte = Time.time + duracaoTransformacao;
        invulneravelAte = transformaAte;
        congeladoAte = 0f;
        if (Espiritual)
        {
            duracaoTransformacao = 3.4f;
            transformaAte = Time.time + duracaoTransformacao;
            invulneravelAte = transformaAte;
            vel = Vector2.zero;
            transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
            proxAtaque = transformaAte + 0.75f;
            Jogo.Inst.IniciarDespertar();
            return;
        }
        vel = new Vector2(0f, 6f);

        intervaloAtaque *= 0.6f;
        chanceEspecial = Mathf.Min(0.7f, chanceEspecial + 0.2f);
        velocidade *= 1.25f;
        multiplicadorDano *= 1.2f;
        transform.localScale = Vector3.one * 1.15f;
        tamanho *= 1.1f;
        auraSR.gameObject.SetActive(true);
        proxAtaque = transformaAte + 0.4f;

        // desfaz os projéteis do jogador que estavam no ar
        foreach (var p in Projetil.Ativos.ToArray()) if (p.Time_ != time) p.Explodir();
    }

    public void AtualizarDespertar()
    {
        if (!VaatuManifesto && ProgressoDespertar >= 0.55f)
        {
            VaatuManifesto = true;
            tamanho = new Vector2(2.45f, 5.5f);
            velocidade = 2.75f;
            multiplicadorDano *= 1.08f;
            TrocarCorpo("Vaatu");
            float limite = Mathf.Max(0f, Lutador.LimiteArena - tamanho.x * 0.5f);
            transform.position = new Vector3(Mathf.Clamp(transform.position.x, -limite, limite), 0, 0);
            auraSR.gameObject.SetActive(true);
            EfeitoEstadoAvatar.Ligar(gameObject, true);
        }
    }

    protected override void Update()
    {
        base.Update();
        AtualizarAura();
        if (Morto && VaatuManifesto) EfeitoEstadoAvatar.Desligar(gameObject);
        var j = Jogo.Inst != null ? Jogo.Inst.jogador : null;
        if (!Jogo.Rodando || Morto || j == null || j.Morto || Transformando || Chegando) { if (NoChao) Mover(0f); return; }

        float dx = j.transform.position.x - transform.position.x;
        float dist = Mathf.Abs(dx);
        Olhar(dx >= 0f ? 1 : -1);

        if (Time.time >= proxDecisao)
        {
            proxDecisao = Time.time + Random.Range(0.4f, 0.9f) * (Etapa2 ? 0.7f : 1f);
            if (dist > 5f) intencao = Mathf.Sign(dx);                 // se aproxima
            else if (dist < 2.5f) intencao = -Mathf.Sign(dx);         // mantém distância
            else intencao = Random.value < 0.4f ? 0f : Random.Range(-1, 2);
            if (!VaatuManifesto && Random.value < (Etapa2 ? 0.2f : 0.12f)) Pular();
        }
        Esquivar();
        Mover(intencao);

        if (TentarDueto(j) || Time.time < proxAtaque || !PodeAtacar) return;

        if (planejado == null && VaatuManifesto && golpes % 3 == 0)
        {
            LancarSombrio(j);
            return;
        }

        if (planejado == null)
        {
            bool pesado = golpes % 3 == 2 || Random.value < chanceEspecial;
            GolpeSombrio = null;
            Elemento afinidade = Espiritual ? EscolherAfinidade(j, dist) : elemento;
            planejado = CriarGolpe(afinidade, pesado);
            planejarAte = Time.time + 1.15f;
        }
        if (planejado.tipo == TipoAtaque.Area && planejado.posicao != PosicaoAtaque.Alvo &&
            dist > planejado.distancia + planejado.tamanhoArea.x * 0.43f + j.tamanho.x * 0.5f)
        {
            Mover(Mathf.Sign(dx));
            if (Time.time >= planejarAte) planejado = null;
            return;
        }
        if (PrepararAtaque(planejado, j.transform.position.x))
        {
            planejado = null;
            RegistrarGolpe();
        }
    }

    Elemento EscolherAfinidade(Jogador alvo, float distancia)
    {
        if (afinidadesUsadas == 15) afinidadesUsadas = 0;
        Elemento preferido = distancia > 4.2f ? Elemento.Ar
            : alvo.elemento == Elemento.Fogo ? Elemento.Agua : Elemento.Fogo;
        for (int i = 0; i < 4; i++)
        {
            int e = ((int)preferido + i) % 4;
            if ((afinidadesUsadas & (1 << e)) != 0) continue;
            afinidadesUsadas |= 1 << e;
            return (Elemento)e;
        }
        return elemento;
    }

    void RegistrarGolpe()
    {
        golpes++;
        proxAtaque = Time.time + intervaloAtaque + Random.Range(0f, 0.3f);
    }

    void LancarSombrio(Jogador alvo)
    {
        int variante = golpesSombrios % 5;
        var golpe = Ataques.CriarSombrio(variante);
        GolpeSombrio = golpe.nome;
        if (variante == 4)
        {
            golpe.preparo = 1.26f;
            var colapso = new DadosAtaque[5];
            colapso[0] = golpe;
            for (int i = 0; i < 4; i++)
            {
                var elemental = Ataques.Criar((Elemento)i, false, 0);
                elemental.dano = 4;
                elemental.distancia += i * 0.48f;
                elemental.alturaDisparo -= 0.85f + i * 0.19f;
                colapso[i + 1] = elemental;
            }
            PrepararAtaque(colapso, alvo.transform.position.x);
        }
        else PrepararAtaque(golpe, alvo.transform.position.x);
        golpesSombrios++;
        RegistrarGolpe();
    }

    DadosAtaque CriarGolpe(Elemento afinidade, bool pesado)
    {
        var golpe = rotacao.Proximo(afinidade, pesado);
        golpe.dano = Mathf.Max(1, Mathf.RoundToInt(golpe.dano * multiplicadorDano));
        if (nome == "Emerson")
        {
            golpe.preparo *= 0.89f;
            golpe.recuperacao *= 0.94f;
        }
        return golpe;
    }

    bool TentarDueto(Jogador alvo)
    {
        if (nome != "Clara" || Time.time < proxDueto) return false;
        Boss gemea = Jogo.Inst.parceira;
        if (gemea == null || gemea.Morto || gemea.Chegando || gemea.Transformando) return false;
        if (!PodeAtacar || !gemea.PodeAtacar) return true;

        float dx = alvo.transform.position.x - transform.position.x;
        float distancia = Mathf.Abs(dx);
        if (distancia > 4.5f)
        {
            Mover(Mathf.Sign(dx));
            return true;
        }

        // Duda pressiona primeiro, Clara libera o golpe de área depois.
        var chama = Ataques.Criar(elemento, true, 0);
        chama.posicao = PosicaoAtaque.Alvo;
        chama.preparo = 0.9f;
        var faisca = Ataques.Criar(gemea.elemento, false, 2);
        faisca.preparo = 0.23f;
        PrepararAtaque(chama, alvo.transform.position.x);
        gemea.Olhar(alvo.transform.position.x >= gemea.transform.position.x ? 1 : -1);
        gemea.PrepararAtaque(faisca);

        duetoAte = gemea.duetoAte = Time.time + chama.preparo + chama.execucao;
        proxAtaque = gemea.proxAtaque = Time.time + 2.5f;
        proxDueto = Time.time + 8f;
        return true;
    }

    void AtualizarAura()
    {
        if (auraSR == null) return;
        if (Chegando)
        {   // clarão de entrada
            auraSR.gameObject.SetActive(true);
            Color ce = Elementos.Cor(elemento);
            ce.a = 0.6f + Mathf.Sin(Time.time * 16f) * 0.2f;
            auraSR.color = ce;
            auraSR.transform.localScale = Vector3.one * (3.2f + Mathf.Sin(Time.time * 16f) * 0.3f);
            return;
        }
        if (Espiritual)
        {
            auraSR.gameObject.SetActive(!Morto && (Transformando || VaatuManifesto));
            auraSR.transform.localPosition = Vector3.up * (tamanho.y * 0.53f);
            auraSR.transform.localScale = Vector3.one * ((VaatuManifesto ? 6.2f : 3.8f) + Mathf.Sin(Time.time * 8f) * 0.25f);
            auraSR.color = new Color(1f, 0.25f, 0.29f, Transformando ? 0.75f : 0.55f);
            return;
        }
        if (!Etapa2 && auraSR.gameObject.activeSelf) auraSR.gameObject.SetActive(false);
        if (!auraSR.gameObject.activeSelf) return;
        if (Morto) { auraSR.gameObject.SetActive(false); return; }
        Color c = Elementos.Cor(elemento);
        float pulso = Transformando ? 14f : 6f;
        c.a = (Transformando ? 0.7f : 0.35f) + Mathf.Sin(Time.time * pulso) * 0.1f;
        auraSR.color = c;
        auraSR.transform.localScale = Vector3.one * ((Transformando ? 3f : 2.2f) + Mathf.Sin(Time.time * pulso) * 0.15f);
    }

    protected override Color CorAtual()
    {
        Color c = base.CorAtual();
        if (VaatuManifesto && !Morto) return Color.Lerp(c, new Color(1f, 0.68f, 0.70f), 0.14f);
        if ((Transformando || Chegando) && !Morto) c = Color.Lerp(Color.white, Elementos.Cor(elemento), Mathf.PingPong(Time.time * 6f, 1f));
        else if (Etapa2 && !Morto) c = Color.Lerp(c, Elementos.Cor(elemento), 0.25f);
        return c;
    }

    /// Às vezes pula projéteis do jogador que estão chegando.
    void Esquivar()
    {
        if (!NoChao) return;
        foreach (var p in Projetil.Ativos)
        {
            if (p.Time_ == time || p.Explodindo) continue;
            float dx = transform.position.x - p.transform.position.x;
            if (Mathf.Sign(dx) == p.Dir && Mathf.Abs(dx) < 2.2f && Mathf.Abs(dx) > 1.2f && Random.value < (Etapa2 ? 0.05f : 0.03f))
            { Pular(); return; }
        }
    }
}
