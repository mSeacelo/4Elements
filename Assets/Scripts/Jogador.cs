using System;
using UnityEngine;

public enum Personagem { Marcelo, Davi }

/// Marcelo ou Davi. Controles:
/// A/D ou setas = andar · W/Espaço/↑ = pular · J = ataque 1 · K = ataque 2 ·
/// L = trocar elemento (Ar → Terra → Água → Fogo) · R = Estado Avatar (barra espiritual cheia).
public class Jogador : Lutador
{
    public Personagem personagem;
    public float barraEspiritual;
    public float barraMax = 60f;          // barra curta: enche rápido
    public float duracaoAvatar = 10f;
    public bool AvatarAtivo { get; private set; }

    float proxJ, proxK;
    SpriteRenderer auraSR;

    protected override bool ResisteRecuo { get { return AvatarAtivo; } }
    protected override float InvulAposDano { get { return 0.6f; } }
    protected override int ModificarDano(int d) { return AvatarAtivo ? d / 2 : d; }

    public void Iniciar(Personagem p)
    {
        personagem = p;
        time = 0;
        usa4Elementos = true;
        elemento = Elemento.Ar;
        if (p == Personagem.Marcelo) { nome = "Marcelo"; vidaMax = 100; velocidade = 4.5f; forcaPulo = 10f; }
        else                         { nome = "Davi";    vidaMax = 90;  velocidade = 5.3f; forcaPulo = 11f; }
        // usa Resources/Personagens/<Nome> se existir; senão, o boneco padrão (Davi, por enquanto)
        Montar(Quadros(nome, "Idle_side_right").Length > 0 ? nome : "Base", Color.white, 10);

        var a = new GameObject("Aura");
        a.transform.SetParent(transform, false);
        a.transform.localPosition = new Vector3(0f, tamanho.y * 0.5f, 0f);
        auraSR = a.AddComponent<SpriteRenderer>();
        auraSR.sprite = Elementos.Circulo();
        auraSR.sortingOrder = 9;
        a.SetActive(false);
    }

    protected override void Update()
    {
        base.Update();
        if (Morto) { if (AvatarAtivo) DesligarAvatar(); return; }
        if (AvatarAtivo) AtualizarAvatar();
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
        var b = Jogo.Inst != null ? Jogo.Inst.boss : null;
        if (x != 0f) Olhar((int)x);
        else if (b != null && !b.Morto) Olhar(b.transform.position.x >= transform.position.x ? 1 : -1);

        if (Teclado.Apertou(Tecla.W) || Teclado.Apertou(Tecla.Cima) || Teclado.Apertou(Tecla.Espaco)) Pular();
        if (Teclado.Apertou(Tecla.L)) elemento = (Elemento)(((int)elemento + 1) % 4);
        if (Teclado.Apertou(Tecla.J) && Time.time >= proxJ) Atacar(true);
        if (Teclado.Apertou(Tecla.K) && Time.time >= proxK) Atacar(false);
        if (Teclado.Apertou(Tecla.G) && !AvatarAtivo && barraEspiritual >= barraMax) LigarAvatar();
    }

    void Atacar(bool golpeJ)
    {
        if (Atordoado) return;
        Golpear();

        if (AvatarAtivo)   // Estado Avatar: o golpe sai dos 4 elementos de uma vez
        {
            float maior = 0f;
            foreach (Elemento e in Enum.GetValues(typeof(Elemento)))
            {
                var d = golpeJ ? Ataques.J(e) : Ataques.K(e);
                if (d.tipo == TipoAtaque.Projetil) d.alturaDisparo += ((int)e - 1.5f) * 0.35f;  // espalha na vertical
                else d.distancia += (int)e * 0.6f;                                              // espalha na horizontal
                Ataques.Lancar(d, e, this);
                maior = Mathf.Max(maior, d.recarga);
            }
            if (golpeJ) proxJ = Time.time + maior; else proxK = Time.time + maior;
            return;
        }

        var dados = golpeJ ? Ataques.J(elemento) : Ataques.K(elemento);
        Ataques.Lancar(dados, elemento, this);
        if (golpeJ) proxJ = Time.time + dados.recarga; else proxK = Time.time + dados.recarga;
    }

    public override void AoAcertar(int dano)
    {
        if (!AvatarAtivo) barraEspiritual = Mathf.Min(barraMax, barraEspiritual + dano * 1.5f);
    }

    public override bool ReceberDano(int dano, Elemento e, Vector2 forca, Lutador atacante)
    {
        bool acertou = base.ReceberDano(dano, e, forca, atacante);
        // apanhar também carrega um pouco a barra
        if (acertou && !AvatarAtivo && !Morto) barraEspiritual = Mathf.Min(barraMax, barraEspiritual + dano * 0.6f);
        return acertou;
    }

    void LigarAvatar() { AvatarAtivo = true; auraSR.gameObject.SetActive(true); }

    void DesligarAvatar()
    {
        AvatarAtivo = false;
        barraEspiritual = 0f;
        auraSR.gameObject.SetActive(false);
    }

    void AtualizarAvatar()
    {
        barraEspiritual -= barraMax / duracaoAvatar * Time.deltaTime;
        Color c = Elementos.Cor((Elemento)((int)(Time.time * 4f) % 4));
        c.a = 0.45f + Mathf.Sin(Time.time * 8f) * 0.1f;
        auraSR.color = c;
        auraSR.transform.localScale = Vector3.one * (2.4f + Mathf.Sin(Time.time * 8f) * 0.15f);
        if (barraEspiritual <= 0f) DesligarAvatar();
    }

    protected override Color CorAtual()
    {
        Color c = base.CorAtual();
        if (AvatarAtivo && !Morto) c = Color.Lerp(c, Elementos.Cor((Elemento)((int)(Time.time * 4f) % 4)), 0.35f);
        return c;
    }
}
