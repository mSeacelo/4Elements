using System.Globalization;
using UnityEngine;

public partial class Jogo
{
    static readonly Color CorJogador1 = new Color(0.35f, 0.83f, 0.98f);
    static readonly Color CorJogador2 = new Color(1f, 0.56f, 0.40f);
    static readonly CultureInfo Portugues = CultureInfo.GetCultureInfo("pt-BR");

    void DesenharVersus(float largura, float altura)
    {
        if (estado == EstadoJogo.VersusPreparacao)
        {
            PreparacaoVersus(largura, altura);
            return;
        }

        HudVersus(largura);
        string placar = versus.Pontos1 + "  –  " + versus.Pontos2;
        switch (estado)
        {
            case EstadoJogo.Intro:
                if (NoEstado < 0.85f)
                    PainelMensagem(largura, altura, "ROUND " + versus.Round, Fases.Lista[versus.Arena].titulo, "", "");
                else if (NoEstado < 1.9f)
                    PainelMensagem(largura, altura, "PREPAREM-SE", jogador.nome + "  ×  " + jogador2.nome, "", "");
                else
                    PainelMensagem(largura, altura, "LUTEM!", jogador.nome + "  ×  " + jogador2.nome, "", "");
                break;

            case EstadoJogo.Pausado:
                Rect pausa = PainelMensagem(largura, altura, "Pausa", "Esc continua  ·  M volta ao menu", "", "", true);
                if (BotaoInterface(ColunaVersus(pausa, 0, 2), "Continuar")) ContinuarVersus();
                if (BotaoInterface(ColunaVersus(pausa, 1, 2), "Menu principal", false)) IrParaMenu();
                break;

            case EstadoJogo.VersusFimDoRound:
                string anuncio = versus.Resultado == ResultadoRound.Empate ? "Round empatado" : VencedorVersus();
                string proximo = versus.Resultado == ResultadoRound.Empate ? "Round decisivo a seguir" : "Próximo round";
                PainelMensagem(largura, altura, anuncio, placar, "Round " + versus.Round, proximo);
                break;

            case EstadoJogo.VersusResultado:
                Rect resultado = PainelMensagem(largura, altura, VencedorVersus(),
                    "Placar final  " + placar + "\n" + jogador.nome + "  ×  " + jogador2.nome,
                    "Vitória no Versus Local", "", true);
                if (BotaoInterface(ColunaVersus(resultado, 0, 3), "Revanche")) IniciarPartidaVersus();
                if (BotaoInterface(ColunaVersus(resultado, 1, 3), "Seleção", false)) VoltarParaPreparacaoVersus();
                if (BotaoInterface(ColunaVersus(resultado, 2, 3), "Menu", false)) IrParaMenu();
                break;
        }
    }

    string VencedorVersus() => versus.Resultado == ResultadoRound.Jogador1
        ? "Jogador 1 · " + jogador.nome : "Jogador 2 · " + jogador2.nome;

    static Rect ColunaVersus(Rect r, int coluna, int total)
    {
        const float espaco = 10f;
        float largura = (r.width - (total - 1) * espaco) / total;
        return new Rect(r.x + coluna * (largura + espaco), r.y, largura, r.height);
    }

    void PreparacaoVersus(float largura, float altura)
    {
        Preencher(new Rect(0f, 0f, largura, altura), new Color(0.04f, 0.02f, 0.08f, 0.68f));
        float w = Mathf.Min(720f, largura - 40f);
        float x = (largura - w) * 0.5f;
        float y = (altura - 656f) * 0.5f;
        GUI.Label(new Rect(x, y, w, 64), "Versus Local", sTitulo);
        GUI.Label(new Rect(x, y + 63, w, 28), "2 jogadores  ·  Melhor de três  ·  90 s por round", sRotulo);

        var cartoes = new Rect(x, y + 106, w, 354);
        CartaoVersus(ColunaVersus(cartoes, 0, 2), versus.Primeiro, 1, CorJogador1);
        CartaoVersus(ColunaVersus(cartoes, 1, 2), versus.Segundo, 2, CorJogador2);
        if (BotaoInterface(new Rect(largura * 0.5f - 146f, y + 473, 292, 38), "Trocar lados · 1 / 2", false))
            versus.TrocarPersonagens();

        var arena = Fases.Lista[versus.Arena];
        Rect selecao = new Rect(x, y + 524, w, 54);
        Moldura(selecao, Borda);
        if (BotaoInterface(new Rect(x, selecao.y, 54, 54), "←", false)) versus.MudarArena(-1, Fases.Lista.Length);
        if (BotaoInterface(new Rect(x + w - 54, selecao.y, 54, 54), "→", false)) versus.MudarArena(1, Fases.Lista.Length);
        GUI.Label(new Rect(x + 57, selecao.y + 1, w - 114, 20), "Arena " + (versus.Arena + 1) + " / " + Fases.Lista.Length, sRotulo);
        GUI.Label(new Rect(x + 57, selecao.y + 20, w - 114, 30), arena.titulo, sAcao);

        Rect botoes = new Rect(x, y + 593, w, 52);
        if (BotaoInterface(ColunaVersus(botoes, 0, 2), "Voltar · Esc", false)) IrParaMenu();
        if (BotaoInterface(ColunaVersus(botoes, 1, 2), "Lutar · Enter")) IniciarPartidaVersus();
    }

    void CartaoVersus(Rect r, Personagem escolhido, int numero, Color cor)
    {
        Moldura(r, cor);
        GUI.Label(new Rect(r.x + 8, r.y + 9, r.width - 16, 28), "Jogador " + numero, sAcao);
        Preencher(new Rect(r.x + 10, r.y + 42, r.width - 20, 119), new Color(0.15f, 0.10f, 0.17f));
        RetratoVersus(new Rect(r.center.x - 39, r.y + 43, 78, 117), escolhido, false);
        GUI.Label(new Rect(r.x + 9, r.y + 167, r.width - 18, 35), escolhido.ToString(), sNomeCarta);

        string atributos = "Vida " + Jogador.VidaInicial(escolhido) +
            "  ·  Vel. " + Jogador.VelocidadeInicial(escolhido).ToString("0.##", Portugues);
        GUI.Label(new Rect(r.x + 6, r.y + 204, r.width - 12, 22), atributos, sRotulo);
        GUI.Label(new Rect(r.x + 8, r.y + 229, r.width - 16, 22),
            "Salto " + Jogador.SaltoInicial(escolhido).ToString("0", Portugues) + "  ·  " +
            (escolhido == Personagem.Davi ? "Mais ágil" : "Mais força"), sRotulo);
        Preencher(new Rect(r.x + 16, r.y + 259, r.width - 32, 1), Borda);

        bool primeiro = numero == 1;
        GUI.Label(new Rect(r.x + 8, r.y + 266, r.width - 16, 22),
            primeiro ? "A / D  Mover  ·  W  Pular" : "← / →  Mover  ·  ↑  Pular", sRotulo);
        GUI.Label(new Rect(r.x + 8, r.y + 291, r.width - 16, 22),
            primeiro ? "Q leve · E pesado · R troca" : "J leve · K pesado · L troca", sRotulo);
        GUI.Label(new Rect(r.x + 8, r.y + 318, r.width - 16, 25),
            primeiro ? "F  Estado Avatar" : "Ç / ; ou Shift dir.  Avatar", sRotulo);
    }

    static void RetratoVersus(Rect r, Personagem escolhido, bool rosto)
    {
        var quadros = Lutador.Quadros(escolhido.ToString(), "Idle_front");
        if (quadros.Length == 0) return;
        int quadro = rosto ? 0 : (int)(Time.unscaledTime * 7f) % quadros.Length;
        Rect recorte = rosto ? new Rect(0.28f, 0.48f, 0.44f, 0.48f) : new Rect(0.25f, 0.25f, 0.5f, 0.75f);
        GUI.DrawTextureWithTexCoords(r, quadros[quadro].texture, recorte);
    }

    void HudVersus(float largura)
    {
        if (jogador == null || jogador2 == null) return;
        const float margem = 14f, larguraTempo = 90f;
        float w = Mathf.Min(440f, (largura - larguraTempo) * 0.5f - margem * 2f);
        float recuo = Mathf.Max(margem, (largura - 1440f) * 0.5f);
        DesenharLadoVersus(new Rect(recuo, margem, w, 128), jogador, versus.Pontos1, false);
        DesenharLadoVersus(new Rect(largura - recuo - w, margem, w, 128), jogador2, versus.Pontos2, true);

        Rect tempo = new Rect((largura - larguraTempo) * 0.5f, margem, larguraTempo, 72);
        Moldura(tempo, Borda);
        GUI.Label(new Rect(tempo.x, tempo.y + 2, tempo.width, 43), Mathf.CeilToInt(versus.Tempo).ToString(), sTempo);
        GUI.Label(new Rect(tempo.x + 2, tempo.y + 46, tempo.width - 4, 21), "Round " + versus.Round, sRotulo);
    }

    void DesenharLadoVersus(Rect r, Jogador lutador, int pontos, bool direita)
    {
        Color cor = direita ? CorJogador2 : CorJogador1;
        var nome = direita ? sHudNomeDireita : sHudNome;
        var detalhe = direita ? sHudDetalheDireita : sHudDetalhe;
        float retratoX = direita ? r.xMax - 68 : r.x + 8;
        float x = direita ? r.x + 9 : r.x + 76;
        float w = r.width - 85;
        Moldura(r, cor);
        Preencher(new Rect(retratoX, r.y + 8, 60, 64), new Color(0.19f, 0.14f, 0.22f));
        RetratoVersus(new Rect(retratoX + 1, r.y + 7, 58, 64), lutador.personagem, true);
        GUI.Label(new Rect(x, r.y + 5, w, 22), direita ? "Jogador 2" : "Jogador 1", detalhe);
        GUI.Label(new Rect(x, r.y + 25, w, 24), lutador.nome, nome);
        BarraVersus(new Rect(x, r.y + 53, w, 12), lutador.vida / (float)lutador.vidaMax,
            new Color(0.93f, 0.27f, 0.30f), direita);

        bool pronta = lutador.barraEspiritual >= lutador.barraMax;
        BarraVersus(new Rect(x, r.y + 72, w, 7), lutador.barraEspiritual / lutador.barraMax,
            pronta ? Color.cyan : new Color(0.4f, 0.8f, 1f), direita);

        float xElemento = direita ? r.x + 9 : r.x + 76;
        float larguraElemento = r.width - 85;
        float quadradoX = direita ? xElemento + larguraElemento - 10 : xElemento;
        Preencher(new Rect(quadradoX, r.y + 88, 10, 10), Elementos.Cor(lutador.elemento));
        GUI.Label(new Rect(xElemento + (direita ? 0 : 15), r.y + 82, larguraElemento - 15, 22),
            Elementos.Nome(lutador.elemento), detalhe);
        GUI.Label(new Rect(x, r.y + 102, w, 22),
            lutador.AvatarAtivo ? "Avatar ativo" : pronta ? (direita ? "Ç · Ativar" : "F · Ativar") : "Energia", detalhe);

        GUI.Label(new Rect(retratoX - 1, r.y + 76, 62, 19), pontos + " / " + PartidaVersus.VitoriasParaGanhar, sRotulo);
        for (int i = 0; i < PartidaVersus.VitoriasParaGanhar; i++)
            Preencher(new Rect(retratoX + 12 + 20 * i, r.y + 101, 15, 10), i < pontos ? cor : Borda);
    }

    static void BarraVersus(Rect r, float valor, Color cor, bool direita)
    {
        Preencher(r, new Color(0.26f, 0.23f, 0.29f));
        float w = r.width * Mathf.Clamp01(valor);
        if (w > 0f) Preencher(new Rect(direita ? r.xMax - w : r.x, r.y, w, r.height), cor);
    }
}
