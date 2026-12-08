using UnityEngine;

public enum Personagem { Marcelo, Davi }

/// Marcelo ou Davi. Controles:
/// A/D ou setas = andar · W/Espaço/↑ = pular · L = leve · P = pesado ·
/// E = trocar elemento (Ar → Terra → Água → Fogo) · G = Estado Avatar (barra espiritual cheia).
public class Jogador : Lutador
{
    public Personagem personagem;
    public float barraEspiritual;
    public float barraMax = 80f;          // enche cerca de 1,7x mais devagar que antes (era 60)
    public float duracaoAvatar = 10f;
    public bool AvatarAtivo { get; private set; }
    public Jogador AdversarioLocal { get; set; }

    struct Comandos
    {
        public readonly Tecla esquerda, direita, pulo, leve, pesado, troca, avatar;

        public Comandos(Tecla esquerda, Tecla direita, Tecla pulo, Tecla leve, Tecla pesado, Tecla troca, Tecla avatar)
        {
            this.esquerda = esquerda; this.direita = direita; this.pulo = pulo;
            this.leve = leve; this.pesado = pesado; this.troca = troca; this.avatar = avatar;
        }
    }

    static readonly Comandos Historia = new Comandos(Tecla.A, Tecla.D, Tecla.W, Tecla.L, Tecla.P, Tecla.E, Tecla.G);
    static readonly Comandos Esquerda = new Comandos(Tecla.A, Tecla.D, Tecla.W, Tecla.Q, Tecla.E, Tecla.R, Tecla.F);
    static readonly Comandos Direita = new Comandos(Tecla.Esquerda, Tecla.Direita, Tecla.Cima, Tecla.J, Tecla.K, Tecla.L, Tecla.Cedilha);

    Comandos comandos = Historia;
    int posicaoVersus;

    public static int VidaInicial(Personagem p) => p == Personagem.Marcelo ? 100 : 90;
    public static float VelocidadeInicial(Personagem p) => p == Personagem.Marcelo ? 4.25f : 5.65f;
    public static float SaltoInicial(Personagem p) => p == Personagem.Marcelo ? 10f : 11f;

    protected override bool ResisteRecuo { get { return AvatarAtivo; } }
    protected override float DuracaoCongelamento => 0.2f;
    protected override float InvulAposDano { get { return 0.6f; } }
    protected override int ModificarDano(int d) { return AvatarAtivo ? d / 2 : d; }

    public void Iniciar(Personagem p)
    {
        personagem = p;
        time = posicaoVersus == 0 ? 0 : posicaoVersus + 1;
        usa4Elementos = true;
        elemento = Elemento.Ar;
        nome = p.ToString();
        vidaMax = VidaInicial(p);
        tamanho = p == Personagem.Marcelo ? new Vector2(0.9f, 2.45f) : new Vector2(0.7f, 1.95f);
        velocidade = VelocidadeInicial(p);
        forcaPulo = SaltoInicial(p);
        Montar(Quadros(nome, "Idle_side_right").Length > 0 ? nome : "Base", Color.white, 10);
    }

    public void IniciarVersus(Personagem p, int lado)
    {
        posicaoVersus = lado;
        comandos = lado == 1 ? Esquerda : Direita;
        Direcao = lado == 1 ? 1 : -1;
        // Regras de energia do duelo, iguais para os dois lados.
        barraMax = 45f;
        duracaoAvatar = 7f;
        Iniciar(p);
    }

    protected override void Update()
    {
        base.Update();
        if (Morto) { if (AvatarAtivo) DesligarAvatar(); return; }
        if (AvatarAtivo && (posicaoVersus == 0 || Jogo.Rodando) && (Jogo.Inst == null || !Jogo.Inst.EmDespertar)) AtualizarAvatar();
        if (!Jogo.Rodando) { if (NoChao) Mover(0f); return; }
        Controles();
    }

    void Controles()
    {
        bool historia = posicaoVersus == 0;
        bool esquerda = Teclado.Segurando(comandos.esquerda) || (historia && Teclado.Segurando(Tecla.Esquerda));
        bool direita = Teclado.Segurando(comandos.direita) || (historia && Teclado.Segurando(Tecla.Direita));
        int x = (direita ? 1 : 0) - (esquerda ? 1 : 0);
        Mover(x);

        Lutador alvo = historia ? Jogo.Inst.BossMaisPerto(transform.position.x) : AdversarioLocal;
        if (x != 0) Olhar(x);
        else if (alvo != null && !alvo.Morto) Olhar(alvo.transform.position.x >= transform.position.x ? 1 : -1);

        if (Teclado.Apertou(comandos.pulo) || (historia && (Teclado.Apertou(Tecla.Cima) || Teclado.Apertou(Tecla.Espaco)))) Pular();
        if (Teclado.Apertou(comandos.troca) && !EmAtaque) elemento = (Elemento)(((int)elemento + 1) % 4);
        bool ativar = Teclado.Apertou(comandos.avatar) || (posicaoVersus == 2 && Teclado.Apertou(Tecla.ShiftDireito));
        if (ativar && !AvatarAtivo && barraEspiritual >= barraMax) LigarAvatar();
        if (Teclado.Apertou(comandos.pesado)) Atacar(true);
        else if (Teclado.Apertou(comandos.leve)) Atacar(false);
    }

    void Atacar(bool pesado)
    {
        if (!PodeAtacar) return;
        if (!AvatarAtivo)
        {
            PrepararAtaque(CriarGolpe(elemento, pesado));
            return;
        }

        // O primeiro elemento define a pose. Todos os efeitos saem juntos no impacto.
        var golpes = new DadosAtaque[4];
        for (int i = 0; i < golpes.Length; i++)
        {
            Elemento e = (Elemento)(((int)elemento + i) % golpes.Length);
            var d = CriarGolpe(e, pesado);
            if (d.tipo == TipoAtaque.Projetil) d.alturaDisparo += ((int)e - 1.5f) * 0.35f;
            else d.distancia += (int)e * 0.6f;
            golpes[i] = d;
        }
        PrepararAtaque(golpes);
    }

    DadosAtaque CriarGolpe(Elemento afinidade, bool pesado)
    {
        var golpe = rotacao.Proximo(afinidade, pesado);
        if (personagem == Personagem.Marcelo)
        {
            golpe.dano += pesado ? 2 : 1;
            golpe.preparo *= 1.08f;
        }
        else
        {
            golpe.preparo *= 0.9f;
            golpe.recuperacao *= 0.94f;
        }
        return golpe;
    }

    public override void AoAcertar(int dano)
    {
        if (!AvatarAtivo) barraEspiritual = Mathf.Min(barraMax, barraEspiritual + dano * 1.2f);   // era x1,5
    }

    public override bool ReceberDano(int dano, Elemento e, Vector2 forca, Lutador atacante)
    {
        bool acertou = base.ReceberDano(dano, e, forca, atacante);
        // apanhar também carrega um pouco a barra
        if (acertou && !AvatarAtivo && !Morto) barraEspiritual = Mathf.Min(barraMax, barraEspiritual + dano * 0.5f);   // era x0,6
        return acertou;
    }

    // A manifestação luminosa acompanha o corpo durante o Estado Avatar.
    void LigarAvatar() { AvatarAtivo = true; EfeitoAvatarProtagonista.Ligar(gameObject); }

    void DesligarAvatar()
    {
        AvatarAtivo = false;
        barraEspiritual = 0f;
        EfeitoAvatarProtagonista.Desligar(gameObject);
    }

    void AtualizarAvatar()
    {
        barraEspiritual -= barraMax / duracaoAvatar * Time.deltaTime;
        if (barraEspiritual <= 0f) DesligarAvatar();
    }

    protected override Color CorAtual()
    {
        Color c = base.CorAtual();
        if (AvatarAtivo && !Morto) c = Color.Lerp(c, new Color(0.85f, 0.97f, 1f), 0.2f + Mathf.Sin(Time.time * 6f) * 0.08f);
        return c;
    }
}
