using UnityEngine;

public partial class Jogo
{
    const float DuracaoIntroVersus = 2.7f;
    const float LimiteVersus = 7.4f;
    const float BordaCameraVersus = LimiteVersus + 2.3f;

    PartidaVersus versus;
    Jogador jogador2;
    EstadoJogo estadoAntesDaPausaVersus;
    float progressoAntesDaPausaVersus;

    void AbrirVersus()
    {
        versus = new PartidaVersus();
        Mudar(EstadoJogo.VersusPreparacao);
    }

    void VoltarParaPreparacaoVersus()
    {
        LimparFase();
        Time.timeScale = 1f;
        Mudar(EstadoJogo.VersusPreparacao);
        Musica.Tocar("Menu");
    }

    void IniciarPartidaVersus()
    {
        versus.Reiniciar();
        MontarArenaVersus();
        TocarMusicaDaFase(Fases.Lista[versus.Arena]);
        IniciarRoundVersus();
    }

    void MontarArenaVersus()
    {
        if (cenario != null) Destroy(cenario.gameObject);
        var arena = Fases.Lista[versus.Arena];
        aspectoArena = cam.aspect;
        cam.orthographicSize = Mathf.Max(4.5f, BordaCameraVersus / aspectoArena);
        cam.transform.position = new Vector3(0f, 2.5f, -10f);
        cenario = CenarioAnimado.Criar(arena.elemento, cam, arena.cenarioVaatu);
        cenario.transform.SetParent(transform, true);
        Lutador.LimiteArena = LimiteVersus;
    }

    void IniciarRoundVersus()
    {
        LimparFase();
        Time.timeScale = 1f;
        intensidadeTremor = tremorAte = 0f;
        versus.AbrirRound();
        raiz = new GameObject("Versus - Round " + versus.Round);
        jogador = CriarJogadorVersus(versus.Primeiro, 1, -3.25f);
        jogador2 = CriarJogadorVersus(versus.Segundo, 2, 3.25f);
        jogador.AdversarioLocal = jogador2;
        jogador2.AdversarioLocal = jogador;
        Mudar(EstadoJogo.Intro);
    }

    Jogador CriarJogadorVersus(Personagem lutador, int numero, float x)
    {
        var objeto = new GameObject("Jogador " + numero);
        objeto.transform.SetParent(raiz.transform, false);
        objeto.transform.localPosition = new Vector3(x, 0f, 0f);
        var controle = objeto.AddComponent<Jogador>();
        controle.IniciarVersus(lutador, numero);
        return controle;
    }

    void AtualizarVersus()
    {
        bool esc = Teclado.Apertou(Tecla.Esc);
        bool confirmar = Teclado.Apertou(Tecla.Enter);
        switch (estado)
        {
            case EstadoJogo.VersusPreparacao:
                if (esc) IrParaMenu();
                else if (confirmar) IniciarPartidaVersus();
                else if (Teclado.Apertou(Tecla.Um) || Teclado.Apertou(Tecla.Dois)) versus.TrocarPersonagens();
                else if (Teclado.Apertou(Tecla.Esquerda)) versus.MudarArena(-1, Fases.Lista.Length);
                else if (Teclado.Apertou(Tecla.Direita)) versus.MudarArena(1, Fases.Lista.Length);
                break;

            case EstadoJogo.Intro:
            case EstadoJogo.Lutando:
                if (esc) PausarVersus();
                else if (estado == EstadoJogo.Intro && NoEstado >= DuracaoIntroVersus) Mudar(EstadoJogo.Lutando);
                break;

            case EstadoJogo.Pausado:
                if (esc) ContinuarVersus();
                else if (Teclado.Apertou(Tecla.M)) IrParaMenu();
                break;

            case EstadoJogo.VersusFimDoRound:
                if (NoEstado > 2.1f || (NoEstado > 0.35f && confirmar)) IniciarRoundVersus();
                break;

            case EstadoJogo.VersusResultado:
                if (confirmar) IniciarPartidaVersus();
                else if (esc) VoltarParaPreparacaoVersus();
                break;
        }
    }

    void PausarVersus()
    {
        estadoAntesDaPausaVersus = estado;
        progressoAntesDaPausaVersus = NoEstado;
        Time.timeScale = 0f;
        Mudar(EstadoJogo.Pausado);
    }

    void ContinuarVersus()
    {
        Time.timeScale = 1f;
        Mudar(estadoAntesDaPausaVersus);
        desde -= progressoAntesDaPausaVersus;
    }

    void AtualizarRoundVersus()
    {
        Separar(jogador, jogador2, ajustarCantos: true);
        versus.Avaliar(Time.deltaTime, jogador.vida, jogador.vidaMax, jogador2.vida, jogador2.vidaMax);
        if (versus.Resultado == ResultadoRound.EmAndamento) return;

        jogador.CancelarAtaque();
        jogador2.CancelarAtaque();
        jogador.vel.x = jogador2.vel.x = 0f;
        LimparEfeitosDeCombate();
        Mudar(versus.Terminou ? EstadoJogo.VersusResultado : EstadoJogo.VersusFimDoRound);
    }

    Vector2 AtualizarCameraVersus()
    {
        const float y = 2.5f;
        if (Mathf.Abs(cam.aspect - aspectoArena) > 0.01f) MontarArenaVersus();

        Bounds a = jogador.Caixa, b = jogador2.Caixa;
        float margem1 = (jogador.AvatarAtivo || jogador.Morto) ? 2.15f : 0.7f;
        float margem2 = (jogador2.AvatarAtivo || jogador2.Morto) ? 2.15f : 0.7f;
        float esquerda = Mathf.Min(a.min.x - margem1, b.min.x - margem2);
        float direita = Mathf.Max(a.max.x + margem1, b.max.x + margem2);
        float centro = (esquerda + direita) * 0.5f;
        float minimo = Mathf.Max(3.6f, Mathf.Max(a.max.y, b.max.y) - y + 0.65f);
        float abertura = Mathf.Max(minimo, (direita - esquerda) / (2f * cam.aspect));
        float suave = 1f - Mathf.Exp(-Time.deltaTime * 5.5f);
        cam.orthographicSize = Mathf.Max(abertura, Mathf.Lerp(cam.orthographicSize, abertura, suave));

        float metadeVisivel = cam.orthographicSize * cam.aspect;
        float limite = Mathf.Max(0f, BordaCameraVersus - metadeVisivel);
        float alvo = Mathf.Clamp(centro, -limite, limite);
        float x = Mathf.Clamp(Mathf.Lerp(cam.transform.position.x, alvo, suave), -limite, limite);
        // Conserva os dois lutadores no quadro mesmo durante um salto ou redimensionamento.
        x = Mathf.Clamp(x, direita - metadeVisivel, esquerda + metadeVisivel);
        return new Vector2(x, y);
    }
}
