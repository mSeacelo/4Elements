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

    protected override bool ResisteRecuo { get { return AvatarAtivo; } }
    protected override float InvulAposDano { get { return 0.6f; } }
    protected override int ModificarDano(int d) { return AvatarAtivo ? d / 2 : d; }

    public void Iniciar(Personagem p)
    {
        personagem = p;
        time = 0;
        usa4Elementos = true;
        elemento = Elemento.Ar;
        if (p == Personagem.Marcelo) { nome = "Marcelo"; vidaMax = 100; tamanho = new Vector2(0.9f, 2.45f); velocidade = 4.25f; forcaPulo = 10f; }
        else                         { nome = "Davi";    vidaMax = 90; tamanho = new Vector2(0.7f, 1.95f); velocidade = 5.65f; forcaPulo = 11f; }
        // usa Resources/Personagens/<Nome> se existir; senão, o boneco padrão (Davi, por enquanto)
        Montar(Quadros(nome, "Idle_side_right").Length > 0 ? nome : "Base", Color.white, 10);
    }

    protected override void Update()
    {
        base.Update();
        if (Morto) { if (AvatarAtivo) DesligarAvatar(); return; }
        if (AvatarAtivo && (Jogo.Inst == null || !Jogo.Inst.EmDespertar)) AtualizarAvatar();
        if (!Jogo.Rodando) { if (NoChao) Mover(0f); return; }
        Controles();
    }

    void Controles()
    {
        float x = 0f;
        if (Teclado.Segurando(Tecla.Esquerda) || Teclado.Segurando(Tecla.A)) x -= 1f;
        if (Teclado.Segurando(Tecla.Direita) || Teclado.Segurando(Tecla.D)) x += 1f;
        Mover(x);

        // olha para onde anda; parado, encara o boss
        var b = Jogo.Inst != null ? Jogo.Inst.BossMaisPerto(transform.position.x) : null;
        if (x != 0f) Olhar((int)x);
        else if (b != null && !b.Morto) Olhar(b.transform.position.x >= transform.position.x ? 1 : -1);

        if (Teclado.Apertou(Tecla.W) || Teclado.Apertou(Tecla.Cima) || Teclado.Apertou(Tecla.Espaco)) Pular();
        if (Teclado.Apertou(Tecla.E) && !EmAtaque) elemento = (Elemento)(((int)elemento + 1) % 4);
        if (Teclado.Apertou(Tecla.G) && !AvatarAtivo && barraEspiritual >= barraMax) LigarAvatar();
        if (Teclado.Apertou(Tecla.P)) Atacar(true);
        else if (Teclado.Apertou(Tecla.L)) Atacar(false);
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
