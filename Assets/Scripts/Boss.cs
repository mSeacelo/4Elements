using UnityEngine;

/// Boss de cada fase (Yuri, Clara e Duda, Everton, Emerson, Hallison).
/// Usa APENAS os 2 ataques do próprio elemento: J = projétil na direção do jogador;
/// K = Tornado / Earth Spikes embaixo do jogador, ou a versão carregada (Água e Fogo).
/// Leva dano dobrado do elemento oposto ao dele.
/// SEGUNDA ETAPA: com metade da vida, se transforma (fica invulnerável por um instante, ganha aura e cresce)
/// e passa a atacar mais rápido, usar mais o especial, andar mais rápido e disparar o J em rajada dupla.
public class Boss : Lutador
{
    public float intervaloAtaque = 1.8f;
    [Range(0f, 1f)] public float chanceEspecial = 0.3f;
    public float multiplicadorDano = 1f;

    [Header("Segunda etapa")]
    public float duracaoTransformacao = 1.6f;
    public bool Etapa2 { get; private set; }
    public bool Transformando { get { return Time.time < transformaAte; } }
    /// Entrando na luta no meio da fase (parceira): cai do céu, invulnerável e sem atacar.
    public bool Chegando { get { return Time.time < chegaAte; } }

    float proxAtaque, proxDecisao, intencao, transformaAte, chegaAte, segundoTiroEm = -1f;
    SpriteRenderer auraSR;

    protected override float MultRecuo { get { return Etapa2 ? 0.3f : 0.5f; } }

    public void Iniciar(DadosFase f)
    {
        nome = f.boss;
        time = 1;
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
        auraSR.sprite = Elementos.Circulo();
        auraSR.sortingOrder = 8;
        a.SetActive(false);

        proxAtaque = Time.time + 1.2f;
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
        Etapa2 = true;
        transformaAte = Time.time + duracaoTransformacao;
        invulneravelAte = transformaAte;
        congeladoAte = 0f;
        vel = new Vector2(0f, 6f);                 // pulinho da transformação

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

    protected override void Update()
    {
        base.Update();
        AtualizarAura();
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
            if (Random.value < (Etapa2 ? 0.2f : 0.12f)) Pular();
        }
        Esquivar();
        Mover(intencao);

        // rajada dupla da segunda etapa
        if (segundoTiroEm > 0f && Time.time >= segundoTiroEm && !Atordoado)
        {
            segundoTiroEm = -1f;
            var d2 = Ataques.J(elemento);
            d2.dano = Mathf.Max(1, Mathf.RoundToInt(d2.dano * multiplicadorDano));
            Golpear();
            Ataques.Lancar(d2, elemento, this);
        }

        if (Time.time >= proxAtaque && !Atordoado)
        {
            bool especial = Random.value < chanceEspecial;
            var d = especial ? Ataques.K(elemento) : Ataques.J(elemento);
            d.dano = Mathf.Max(1, Mathf.RoundToInt(d.dano * multiplicadorDano));
            Golpear();
            if (d.tipo == TipoAtaque.Area) Ataques.Lancar(d, elemento, this, j.transform.position.x);
            else Ataques.Lancar(d, elemento, this);
            if (Etapa2 && !especial) segundoTiroEm = Time.time + 0.3f;
            proxAtaque = Time.time + intervaloAtaque + d.recarga * 0.5f + Random.Range(0f, 0.6f);
        }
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
