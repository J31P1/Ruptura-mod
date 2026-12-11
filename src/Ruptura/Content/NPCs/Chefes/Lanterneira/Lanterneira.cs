using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaLanterneira;

namespace Ruptura.Content.NPCs.Chefes.Lanterneira;

// Lanterneira (chefe 4): na Masmorra, depois do Skeletron. Anda no chão de verdade nas três fases, com cinco lanternas
// flutuando em arco por cima dela. Cada lanterna acesa dá um poder (fúria, escudo, vigor, pressa e mira) e dispara dardos
// curtos de luz. Se o jogador foge para onde ela não alcança, some (ou derrete) e reaparece no chão perto dele.
// A cada três golpes vem o fim do ciclo, e no fim do ciclo todas as lanternas reacendem.
//   Fase 1: acertar uma lanterna a apaga e tira o poder dela. No fim do ciclo as acesas disparam uma de cada vez, e a
//     última espera antes de soltar. Poder das Lanternas (explosão de luz que cresce com as acesas, avisada por dois
//     estalos de metal), três botes de garra (o terceiro confunde) e um soco baixo com um estouro escuro.
//   Fase 2: no fim do ciclo as cinco piscam em vermelho numa ordem; acertá-las na mesma ordem (cada acerto fica verde)
//     derruba a Lanterneira; errar faz cair a Espada de Luz. Quatro varridas (a quarta enfraquece), a esfera de luz com a
//     onda rasteira e quatro botes, cada um avisado por um grito.
//   Fase 3, a Lanterneira Cromática: as lanternas disparam da esquerda para a direita num compasso fixo; três lanternas
//     no peito comandam a luz. Depois de alguns ciclos (ou com as cinco apagadas) cai a escuridão e ela fica intocável até
//     o jogador acertar as do peito na ordem em que piscaram. Duas vezes surgem lanternas roxas que a curam até serem
//     quebradas, e dano demais de uma vez provoca um contra-ataque na hora.
[AutoloadBossHead]
public class Lanterneira : ChefeV4
{
    const int Andar = 0, Salva = 1, Sumir = 2, Poder = 3, Botes = 4, Soco = 5, Ordem = 6, Espada = 7, Varridas = 8, Esfera = 9,
        Garras = 10, Cambalear = 11, Trevas = 12, Derreter = 13, Contra = 14, Roxas = 15;
    public const int Furia = 0, Escudo = 1, Vigor = 2, Pressa = 3, Mira = 4, NLuzes = 5, NPeito = 3;
    // estado da luz de cada lanterna (ai[3] dela)
    public const int Acesa = 0, Apagada = 1, Vermelha = 2, Verde = 3, Branca = 4;
    const int Normal = 1, Escuro = 2;   // Aux: 0 = começo, 1 = luz normal, 2 = escuridão (fase 3)
    public const float Esc = 2f;

    // quadros feitos no código (tools/lanterneira_pernas.py): pernas novas de dois ossos sobre a arte original
    static readonly Anim F1Andar = new(138, 9), F1Agachar = new(147, 4), F1Bote = new(151, 6), F2Parada = new(157, 9), F2Andar = new(166, 9),
        F2Agachar = new(175, 4), F3Rastejar = new(179, 9), F3Derreter = new(188, 8);

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaLanterneira.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.7f, 0.35f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override Anim IdleDaFase(int f) => f == 2 ? F2Parada : base.IdleDaFase(f);
    protected override bool GuardaFase => false;
    protected override int VidaBase => 5800;
    protected override int DanoBase => 35;
    protected override int DefesaBase => 12;
    protected override string NomeTrilha => "chefe04_lanterneira";
    protected override int MusicaReserva => MusicID.Boss3;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/Lanterneira/Lanterneira_Fundo";
    public override Color CorTema => new(255, 170, 80);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraCarne>();
    protected override int PoeiraTema => DustID.Torch;
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => 1.3f;
    protected override float NucleoContato => 0.55f;
    protected override bool ChaoDeVerdade => true;
    protected override bool GolpeDeCorpo => (Estado == Garras && !NoPiso) || (Estado == Botes && Math.Abs(NPC.velocity.X) > 7f);
    protected override float Rastro => GolpeDeCorpo ? 0.85f : Estado == Sumir ? 0.4f : 0f;

    // a arte das fases 1 e 2 olha para a esquerda; a da fase 3 olha para a direita (ela vira no meio da segunda transformação)
    protected override bool ArteParaEsquerda => Fase == 1 || (Fase == 2 && !(Estado == Transicao && Timer > 24));

    // linha do chão dentro do quadro, medida do centro (px de arte): o pé do desenho fica sempre na base da caixa
    float PeArte => Fase == 1 ? 59f : Fase == 2 ? (Estado == Transicao ? MathHelper.Lerp(63f, 54f, MathHelper.Clamp(Timer / 34f, 0f, 1f)) : 63f) : 54f;
    protected override Vector2 Desvio
    {
        get
        {
            float d = PeArte * Esc;
            return new Vector2((float)Math.Sin(NPC.rotation) * d, NPC.height / 2f - (float)Math.Cos(NPC.rotation) * d);
        }
    }
    protected override Vector2 Esticar
    {
        get
        {
            if (Estado == Cambalear) return new Vector2(1f + (float)Math.Sin(Timer * 0.4f) * 0.06f, 1f - (float)Math.Sin(Timer * 0.4f) * 0.06f);
            if (Estado == Soco && Timer >= 22 && Timer < 30) return new Vector2(1.08f, 0.92f);
            if (Estado == Garras && pousou && Timer - tPouso < 8) return new Vector2(1.1f, 0.88f);
            return Vector2.One;
        }
    }

    static readonly int Brasa = ProjChefe.Gravidade | ProjChefe.Queima | ProjChefe.Brilho | ProjChefe.Cor(0);
    static readonly int Luz = ProjChefe.Brilho;   // dardo de luz: para nos blocos
    public static readonly Color[] CorLuz = { new(255, 90, 60), new(90, 170, 255), new(110, 255, 120), new(255, 225, 90), new(235, 240, 255) };
    public static readonly int[] CorProj = { 8, 2, 7, 5, 0 };
    static readonly int[] Prisma = { 8, 4, 5, 7, 2, 6, 9 };
    static int CorPrisma(int i) => Prisma[i % Prisma.Length];
    static readonly Color Clara = new(255, 232, 160);

    // poderes vindos das lanternas que não estão apagadas (recalculado a cada tick)
    int luzes;
    bool Tem(int k) => (luzes & (1 << k)) != 0;
    int Acesas
    {
        get
        {
            int n = 0;
            for (int k = 0; k < NLuzes; k++) if (Tem(k)) n++;
            return n;
        }
    }
    float Rt => R * (Tem(Pressa) ? 1.2f : 1f);
    int Extra => Tem(Furia) ? 1 : 0;
    public bool NoEscuro => Aux == Escuro;

    // estado local dos saltos e do derretimento
    bool pousou;
    int tPouso, semAlcance, tChegada;

    // ciclo de golpes, lanternas e quebra-cabeças (decididos no servidor)
    readonly int[] chama = new int[NLuzes];
    readonly int[] ordem = new int[NLuzes];
    int passo, ataquesNoCiclo, ciclos, roxasFeitas, ritmo, contraEspera, histI;
    uint ultimoAcerto;
    readonly int[] vidaHist = new int[4];

    const int OrdemIni = 24, OrdemPasso = 24, OrdemAbre = OrdemIni + NLuzes * OrdemPasso + 6, OrdemJanela = 330;
    const int TrevasIni = 44, TrevasPasso = 28, TrevasAbre = TrevasIni + NPeito * TrevasPasso + 6, TrevasJanela = 260;
    const int PoderEstoura = 60, BoteAgacha = 14, CicloGarras = 62;

    public override void SetDefaults()
    {
        base.SetDefaults();
        Caixa(1);
        NPC.HitSound = SoundID.NPCHit54;
        NPC.DeathSound = SoundID.NPCDeath52;
        NPC.value = Item.buyPrice(gold: 8);
    }

    void Caixa(int fase)
    {
        Vector2 pe = NPC.Bottom;
        float l = fase == 1 ? CaixaL1 : fase == 2 ? CaixaL2 : CaixaL3;
        float a = fase == 1 ? CaixaA1 : fase == 2 ? CaixaA2 : CaixaA3;
        NPC.width = (int)(l * 0.55f * Esc);
        NPC.height = (int)(a * 0.7f * Esc);
        if (pe != Vector2.Zero) NPC.Bottom = pe;
    }

    protected override bool QuadroRuim(int i) => Em(i, F2Garras, 5, 5);

    bool Movendo => NoPiso && Math.Abs(NPC.velocity.X) > 0.6f;
    // o passo da arte cobre uns 10 px de chão por quadro: o ritmo dos quadros segue a velocidade para o pé não patinar
    int TicksPasso => (int)MathHelper.Clamp((float)Math.Round((Fase == 3 ? 7f : 9.8f) / Math.Max(0.5f, Math.Abs(NPC.velocity.X))), 2, 7);
    int CicloBote => Math.Max(26, (int)((Fase == 2 ? 46f : 40f) / R));
    int CicloVarrida => Math.Max(18, (int)(28f / R));

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        int t = (int)Timer;
        Anim parada = Fase == 1 ? F1Idle : Fase == 2 ? F2Parada : F3Idle;
        Anim andar = Fase == 1 ? F1Andar : Fase == 2 ? F2Andar : F3Rastejar;
        (Anim, int, bool) chao = Movendo ? (andar, TicksPasso, true) : (parada, 6, true);
        (Anim, int, bool) erguer = Fase == 1 ? (F1Lanternas, 4, false) : Fase == 3 ? (F3Erupcao, 4, false) : (F2Parada, 3, true);
        switch ((int)Estado)
        {
            case Salva:
                return Fase == 1 ? (F1Lanternas, 5, true) : Fase == 3 ? (F3Erupcao, 5, true) : chao;
            case Poder:
            case Espada:
            case Contra:
            case Roxas:
                return erguer;
            case Botes:
            {
                bool agacha = t % CicloBote < BoteAgacha && t < CicloBote * 3;
                if (Fase == 1) return agacha ? (F1Agachar, 4, false) : (F1Bote, 4, false);
                if (Fase == 2) return agacha ? (F2Agachar, 4, false) : (F2Garras, 2, true);
                return (F3Erupcao, 3, false);
            }
            case Soco:
                if (Fase == 3) return (F3Erupcao, 3, false);
                return t < 22 ? (F1Agachar, 5, false) : (F1Bote, 4, false);
            case Varridas:
                return Fase == 3 ? (F3Erupcao, 3, true) : (F2Garras, 2, true);
            case Esfera:
                if (Fase == 3) return (F3Erupcao, 4, false);
                return t < 30 ? (F2Parada, 3, true) : (F2Agachar, 3, false);
            case Ordem:
            case Trevas:
                return chao;
            case Sumir:
                return Fase == 1 ? (F1Sumir, 5, false) : chao;
            case Garras:
                if (Fase != 2) return chao;
                if (!NoPiso) return (F2Garras, 2, true);
                return (F2Agachar, 4, false);
            case Derreter:
                return (F3Derreter, 4, false);
            case Cambalear:
                return (parada, 12, true);
            default:
                return chao;
        }
    }

    // relógio das animações de várias partes (agachar e depois soltar; derreter e depois subir de volta)
    protected override int TempoAnim
    {
        get
        {
            int t = (int)Timer;
            switch ((int)Estado)
            {
                case Botes:
                {
                    int k = t % CicloBote;
                    return k < BoteAgacha ? k : k - BoteAgacha;
                }
                case Soco: return t < 22 ? t : t - 22;
                case Esfera: return t < 30 ? t : t - 30;
                case Garras:
                {
                    int k = t % CicloGarras;
                    if (pousou) return Math.Max(0, 15 - (t - tPouso));
                    return Math.Min(15, k);
                }
                case Derreter:
                    if (t < 32) return t;
                    if (tChegada == 0) return 31;
                    return Math.Max(0, 31 - (t - tChegada));
                default: return t;
            }
        }
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(10f);
        NPC.alpha = 0;
        Caixa(nova);
        if (nova == 3) NPC.defense = DefesaBase - 4;
        pousou = false;
        tChegada = 0;
        ataquesNoCiclo = 0;
        Aux = Normal;
        GarantirLanternas();
        AcenderTodas();
    }

    protected override void AoTransicionar(int t)
    {
        NPC.alpha = 0;
        NPC.rotation = 0f;
        PisoReal();
        NPC.velocity.X *= 0.8f;
        if (t == 1) Tocar("golpe4", 1f, -0.2f);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(12f);
            for (int i = 0; i < 18; i++)
                Atirar(NPC.Center, (MathHelper.TwoPi * i / 18f).ToRotationVector2() * 6f, 20, ProjChefe.SpriteFeixe, Luz | ProjChefe.Cor(CorPrisma(i)), 1.2f);
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Torch, 0, -3f, 0, default, 1.8f).noGravity = true;
    }

    protected override void AoMorrerAnim(int t)
    {
        NPC.alpha = 0;
        NPC.rotation = 0f;
        PisoReal();
        NPC.velocity.X *= 0.8f;
        if (t == 1) LimparTipo(ModContent.NPCType<LanternaDaCoroa>(), ModContent.NPCType<LanternaRoxa>(), ModContent.NPCType<LanternaErrante>());
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, Main.rand.NextBool() ? DustID.Torch : DustID.BlueTorch,
                Main.rand.NextFloat(-4, 4), Main.rand.NextFloat(-5, 1), 0, default, 1.8f).noGravity = true;
        if (t == DuracaoMorte - 10) { Tremor(16f); Explosao(NPC.Center, 220f, 0); }
    }

    // ---- lanternas: 0 a 4 em arco (fúria, escudo, vigor, pressa, mira), 5 a 7 no peito (fase 3)
    static int TipoLanterna => ModContent.NPCType<LanternaDaCoroa>();

    public NPC LanternaQual(int qual)
    {
        int tipo = TipoLanterna;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == tipo && (int)n.ai[0] == NPC.whoAmI && (int)n.ai[1] == qual) return n;
        }
        return default;
    }

    LanternaDaCoroa Lc(int qual)
    {
        NPC n = LanternaQual(qual);
        return n.IsNull ? null : n.ModNPC as LanternaDaCoroa;
    }

    void GarantirLanternas()
    {
        if (!Servidor) return;
        int total = Fase == 3 ? NLuzes + NPeito : NLuzes;
        for (int q = 0; q < NLuzes + NPeito; q++)
        {
            NPC n = LanternaQual(q);
            if (q >= total)
            {
                if (!n.IsNull)
                {
                    n.active = false;
                    if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: n.whoAmI);
                }
                continue;
            }
            if (n.IsNull) NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, TipoLanterna, 0, NPC.whoAmI, q);
        }
    }

    int EstadoLuz(int qual)
    {
        NPC n = LanternaQual(qual);
        return n.IsNull ? Apagada : (int)n.ai[3];
    }

    void DefinirLuz(int qual, int e)
    {
        if (!Servidor) return;
        NPC n = LanternaQual(qual);
        if (n.IsNull || (int)n.ai[3] == e) return;
        n.ai[3] = e;
        n.netUpdate = true;
    }

    void AcenderTodas()
    {
        for (int q = 0; q < NLuzes; q++) { DefinirLuz(q, Acesa); chama[q] = 0; }
        for (int q = NLuzes; q < NLuzes + NPeito; q++) DefinirLuz(q, Acesa);
    }

    // onde cada lanterna fica: arco por cima dela (da esquerda para a direita) ou presa no peito
    public Vector2 VagaLanterna(int qual, float tempo)
    {
        if (qual >= NLuzes)
        {
            int i = qual - NLuzes;
            Vector2 o = i == 0 ? new Vector2(-44f, 8f) : i == 1 ? new Vector2(0f, -20f) : new Vector2(44f, 8f);
            return Peito + o;
        }
        float a = MathHelper.Pi + MathHelper.Pi * (qual + 0.5f) / NLuzes;
        Vector2 c = NPC.Bottom - new Vector2(0f, NPC.height * 0.55f);
        return c + new Vector2((float)Math.Cos(a) * 250f, (float)Math.Sin(a) * 120f + (float)Math.Sin(tempo * 0.06f + qual * 1.3f) * 6f);
    }

    public bool OrdemAberta => Estado == Ordem && Timer >= OrdemAbre;
    public bool PeitoAberto => Estado == Trevas && Timer >= TrevasAbre && Aux == Escuro;

    // quem pode levar golpe: as do arco quando acesas (ou todas na janela da ordem), as do peito só na janela da escuridão
    public bool LanternaProtegida(int qual, int luz)
    {
        if (Estado == Transicao || Estado == Morrendo || Estado == Apresentacao || NPC.alpha > 200) return true;
        if (qual >= NLuzes) return !PeitoAberto || luz == Verde;
        if (Estado == Ordem) return Timer < OrdemAbre || luz == Verde;
        if (Aux == Escuro) return true;
        return luz == Apagada;
    }

    int LimiteChama => Fase == 1 ? 150 : Fase == 2 ? 200 : 240;

    // chamado pela lanterna (no servidor) com o dano que ela levou
    public void Acertou(int qual, int dano)
    {
        if (!Servidor || dano <= 0) return;
        if (qual >= NLuzes) { AcertouPeito(qual - NLuzes); return; }
        if (Estado == Ordem) { AcertouOrdem(qual); return; }
        if (Aux == Escuro || EstadoLuz(qual) == Apagada) return;
        chama[qual] += dano;
        if (chama[qual] < LimiteChama) return;
        chama[qual] = 0;
        DefinirLuz(qual, Apagada);
    }

    void AcertouOrdem(int qual)
    {
        if (!OrdemAberta || passo >= NLuzes || EstadoLuz(qual) == Verde) return;
        if (qual == ordem[passo])
        {
            DefinirLuz(qual, Verde);
            ultimoAcerto = Main.GameUpdateCount;
            passo++;
            if (passo >= NLuzes) OrdemCerta();
            return;
        }
        // um golpe largo pode pegar a vizinha logo depois do acerto: isso não conta como erro
        if (Main.GameUpdateCount - ultimoAcerto < 14) return;
        OrdemErrada();
    }

    void OrdemCerta()
    {
        Tocar("dano", 1.2f, -0.2f);
        Mudar(Cambalear, -40);
        NPC.dontTakeDamage = false;
        NPC.SimpleStrikeNPC(Math.Max(1, NPC.lifeMax / 20), 0, false, 0f);
        LimparHistorico();
    }

    void OrdemErrada()
    {
        for (int q = 0; q < NLuzes; q++) DefinirLuz(q, Vermelha);
        Mudar(Espada);
    }

    void AcertouPeito(int i)
    {
        if (!PeitoAberto || passo >= NPeito || EstadoLuz(NLuzes + i) == Verde) return;
        if (i == ordem[passo])
        {
            DefinirLuz(NLuzes + i, Verde);
            ultimoAcerto = Main.GameUpdateCount;
            passo++;
            if (passo >= NPeito) TrevasCerta();
            return;
        }
        if (Main.GameUpdateCount - ultimoAcerto < 14) return;
        TrevasErrada();
    }

    void TrevasCerta()
    {
        Aux = Normal;
        ataquesNoCiclo = 0;
        Tocar("dano", 1.2f, -0.3f);
        AcenderTodas();
        Mudar(Cambalear, -40);
        NPC.dontTakeDamage = false;
        NPC.SimpleStrikeNPC(Math.Max(1, NPC.lifeMax * 3 / 100), 0, false, 0f);
        LimparHistorico();
    }

    // errou (ou o tempo acabou): continua no escuro e volta a atacar; a escuridão volta a ser testada depois de dois golpes
    void TrevasErrada()
    {
        for (int q = NLuzes; q < NLuzes + NPeito; q++) DefinirLuz(q, Vermelha);
        ataquesNoCiclo = 0;
        Mudar(Andar);
    }

    void LimparHistorico()
    {
        for (int i = 0; i < vidaHist.Length; i++) vidaHist[i] = NPC.life;
    }

    // dardo de luz de uma lanterna (com Mira acesa, mira onde o jogador vai estar)
    void TiroLanterna(int q, Player alvo, int n, float vel)
    {
        NPC l = LanternaQual(q);
        if (l.IsNull) return;
        if (l.ModNPC is LanternaDaCoroa lc) lc.Brilhar = 16;
        if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item12, l.Center);
        float v = vel * Rt;
        Vector2 mira = alvo.Center;
        if (Tem(Mira)) mira += alvo.velocity * MathHelper.Clamp(Vector2.Distance(l.Center, alvo.Center) / v, 0f, 40f);
        Vector2 dir = (mira - l.Center).SafeNormalize(Vector2.UnitY);
        for (int i = 0; i < n; i++)
        {
            float a = n == 1 ? 0f : MathHelper.ToRadians(-8f + 16f * i / (n - 1));
            Atirar(l.Center, dir.RotatedBy(a) * v, 18, ProjChefe.SpriteFeixe, Luz | ProjChefe.Cor(CorProj[q]), 1.2f);
        }
    }

    bool LanternasLivres => Estado != Ordem && Estado != Trevas && Estado != Salva && Estado != Cambalear && Estado != Sumir
        && Estado != Derreter && Estado != Espada && Estado != Contra;

    // fases 1 e 2: de tempos em tempos uma acesa dispara; fase 3: compasso fixo da esquerda para a direita
    void DisparosDasLanternas(Player alvo)
    {
        if (!LanternasLivres) return;
        if (Fase == 3)
        {
            int passoR = Math.Max(14, (int)(26f / Rt));
            if (Main.GameUpdateCount % (uint)passoR != 0) return;
            int q = ritmo;
            ritmo = (ritmo + 1) % NLuzes;
            if (Tem(q)) TiroLanterna(q, alvo, 1 + Extra, 10.5f);
            return;
        }
        int espera = Math.Max(40, (int)((Fase == 1 ? 96f : 76f) / Rt));
        if (Main.GameUpdateCount % (uint)espera != 0) return;
        for (int i = 0; i < NLuzes; i++)
        {
            int q = (ritmo + i) % NLuzes;
            if (!Tem(q)) continue;
            ritmo = (q + 1) % NLuzes;
            TiroLanterna(q, alvo, 1 + Extra, 9.5f);
            break;
        }
    }

    // fase 3: dano demais de uma vez (mais de 3,5% da vida em uns 45 ticks) provoca um contra-ataque na hora
    void VigiarContra()
    {
        if (contraEspera > 0) contraEspera--;
        if (Estado == Cambalear || Aux == Escuro) { LimparHistorico(); return; }
        if (Main.GameUpdateCount % 15 == 0)
        {
            vidaHist[histI] = NPC.life;
            histI = (histI + 1) % vidaHist.Length;
        }
        int velha = vidaHist[histI];
        bool pode = Estado == Andar || Estado == Poder || Estado == Botes || Estado == Soco || Estado == Varridas || Estado == Esfera;
        if (pode && contraEspera == 0 && velha > 0 && velha - NPC.life > NPC.lifeMax * 0.035f)
        {
            contraEspera = 420;
            LimparHistorico();
            Mudar(Contra);
        }
    }

    void DebuffLocal(int buff, int ticks, Vector2 c, float raio, int lado = 0)
    {
        if (Main.dedServ) return;
        Player p = Main.LocalPlayer;
        if (!p.active || p.dead || p.Distance(c) > raio) return;
        if (lado != 0 && Math.Sign(p.Center.X - NPC.Center.X) != lado) return;
        p.AddBuff(buff, ticks);
    }

    // pontos medidos na arte (px a partir do centro do quadro, no sentido em que a arte foi desenhada)
    Vector2 Mao => Fase == 1 ? Ponto(-46, -2) : Fase == 2 ? Ponto(-28, -30) : Ponto(46, 8);
    Vector2 Peito => Fase == 2 ? Ponto(-2, -2) : Fase == 3 ? Ponto(8, -18) : Ponto(-8, -18);
    float RaioPoder => 120f + 55f * Acesas;

    // anda no chão até o jogador; devolve o lado em que ele está
    int Caminhar(Player alvo, float vel, float folga = 40f)
    {
        int dir = alvo.Center.X > NPC.Center.X ? 1 : -1;
        NPC.spriteDirection = -dir;
        if (Math.Abs(alvo.Center.X - NPC.Center.X) > NPC.width * 0.5f + folga)
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * vel, 0.08f);
        else NPC.velocity.X *= 0.85f;
        return dir;
    }

    void Parar(Player alvo, float atrito = 0.82f)
    {
        NPC.velocity.X *= atrito;
        NPC.spriteDirection = alvo.Center.X > NPC.Center.X ? -1 : 1;
    }

    // som e poeira de cada pisada, no quadro em que o pé encosta no chão
    int quadroAntes = -1;
    void Passos()
    {
        if (Main.dedServ || !Movendo || Estado == Derreter) { quadroAntes = -1; return; }
        int q = NPC.frame.X / L + NPC.frame.Y / A * FolhaLanterneira.Colunas;
        Anim andar = Fase == 1 ? F1Andar : Fase == 2 ? F2Andar : F3Rastejar;
        int k = q - andar.Ini;
        if (k < 0 || k >= andar.N || q == quadroAntes) return;
        quadroAntes = q;
        if (Fase == 3)
        {
            // a cera escorre: brasas soltas atrás dela
            if (k % 3 == 0)
                Dust.NewDustPerfect(NPC.Bottom + new Vector2(-Face * NPC.width * 0.35f, -6f), DustID.Torch, new Vector2(-Face * 1.5f, -1f), 0, default, 1.6f).noGravity = true;
            return;
        }
        if (k != 0 && k != 5) return;
        Tremor(Fase == 1 ? 2.5f : 1.5f);
        Tocar("golpe1", 0.3f, Fase == 1 ? -0.6f : -0.2f);
        for (int i = 0; i < 6; i++)
            Dust.NewDustPerfect(NPC.Bottom + new Vector2(Main.rand.NextFloat(-NPC.width * 0.4f, NPC.width * 0.4f), -4f), i % 2 == 0 ? DustID.Smoke : DustID.Torch,
                new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-2.5f, -0.5f)), 100, default, 1.4f).noGravity = i % 2 == 1;
    }

    // o jogador está onde ela não chega andando (muito acima, muito longe, ou há uma parede no caminho)
    bool ForaDeAlcance(Player alvo)
    {
        bool fora = NPC.Distance(alvo.Center) > 1300f || alvo.Bottom.Y < NPC.Top.Y - 420f || alvo.Top.Y > NPC.Bottom.Y + 260f || Escalando;
        semAlcance = fora ? semAlcance + 1 : Math.Max(0, semAlcance - 2);
        return semAlcance > 150;
    }

    void EspadaDeLuz(Player alvo)
    {
        float x = alvo.Center.X + alvo.velocity.X * 8f;
        float y = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 40f), 40);
        Fenda(new Vector2(x, y), 84f, 124, 0.05f, 5, 6, -1, 55);
    }

    int ProximoGolpe(Player alvo, float distX)
    {
        bool longe = distX > 520f || alvo.Bottom.Y < NPC.Top.Y - 160f;
        if (Fase == 3)
        {
            float v = NPC.life / (float)NPC.lifeMax;
            if ((roxasFeitas == 0 && v < 0.26f) || (roxasFeitas == 1 && v < 0.14f)) { roxasFeitas++; return Roxas; }
            if (Aux != Escuro && Acesas == 0) { ataquesNoCiclo = 0; return Trevas; }   // as cinco apagadas: cai a escuridão
            if (Aux == Escuro && ataquesNoCiclo >= 2) { ataquesNoCiclo = 0; return Trevas; }
        }
        if (ataquesNoCiclo >= 3)
        {
            ataquesNoCiclo = 0;
            ciclos++;
            if (Fase == 1) return Salva;
            if (Fase == 2) return Ordem;
            if (Aux == Escuro || ciclos % 3 == 0) return Trevas;
            return ciclos % 2 == 0 ? Salva : Ordem;
        }
        ataquesNoCiclo++;
        if (Fase == 1) return longe ? Sortear(Botes, Poder, Botes) : Sortear(Botes, Soco, Poder, Soco);
        if (Fase == 2) return longe ? Sortear(Esfera, Garras, Esfera, Garras) : Sortear(Varridas, Garras, Esfera, Varridas);
        return longe ? Sortear(Esfera, Derreter, Botes, Poder) : Sortear(Varridas, Soco, Botes, Poder, Esfera);
    }

    protected override void IA(Player alvo)
    {
        if (Aux == 0 && Servidor)
        {
            Aux = Normal;
            GarantirLanternas();
            Mudar(Andar);
            NPC.netUpdate = true;
        }
        if (Servidor && Main.GameUpdateCount % 30 == 0) GarantirLanternas();
        luzes = 0;
        for (int q = 0; q < NLuzes; q++)
        {
            NPC l = LanternaQual(q);
            if (!l.IsNull && (int)l.ai[3] != Apagada) luzes |= 1 << q;
        }

        bool escuro = Aux == Escuro;
        if (escuro)
        {
            NPC.dontTakeDamage = true;
            EscuridaoSystem.Pedir(1f);
            Player eu = Main.LocalPlayer;
            if (!Main.dedServ && Main.GameUpdateCount % 20 == 0 && eu.active && !eu.dead && eu.Distance(NPC.Center) < 3000f) eu.AddBuff(BuffID.Darkness, 45);
        }
        else if (Estado == Trevas && Timer < 30) EscuridaoSystem.Pedir(Timer / 30f);

        bool submersa = Estado == Derreter && Timer >= 24 && (tChegada == 0 || Timer - tChegada < 12);
        // nas janelas dos quebra-cabeças o corpo não machuca: dá para chegar perto das lanternas
        NPC.damage = submersa || OrdemAberta || PeitoAberto ? 0 : (int)(DanoBase * Escala.Dano * (Tem(Furia) ? 1.25f : 1f));
        if (Tem(Vigor) && Estado != Cambalear && Main.GameUpdateCount % 15 == 0 && NPC.life < NPC.lifeMax)
        {
            int cura = Math.Max(1, NPC.lifeMax / 1000);
            NPC.life = Math.Min(NPC.lifeMax, NPC.life + cura);
            if (Main.GameUpdateCount % 60 == 0) NPC.HealEffect(cura * 4);
        }

        Passos();
        if (!escuro) Lighting.AddLight(NPC.Center, 1.1f, 0.85f, 0.45f);
        int t = (int)Timer;
        NPC.alpha = Estado == Sumir ? NPC.alpha : Math.Max(0, NPC.alpha - 25);
        if (Estado != Cambalear) NPC.rotation *= 0.8f;
        int dir = alvo.Center.X > NPC.Center.X ? 1 : -1;
        float distX = Math.Abs(alvo.Center.X - NPC.Center.X);
        if (Servidor && Fase == 3)
        {
            VigiarContra();
            t = (int)Timer;
        }
        DisparosDasLanternas(alvo);

        switch ((int)Estado)
        {
            case Andar:
            {
                // anda até o jogador pelo chão de verdade; se ele fica fora de alcance, some (ou derrete) e reaparece perto
                PisoReal();
                Caminhar(alvo, (Fase == 1 ? 3.3f : Fase == 2 ? 4.6f : 2.8f) * Rt);
                if (Fase == 3 && Servidor && t % 26 == 13 && Movendo)
                    Atirar(NPC.Bottom + new Vector2(-Face * NPC.width * 0.3f, -14f), Vector2.Zero, 14, 104 + Main.rand.Next(8), ProjChefe.Curto | ProjChefe.Queima | ProjChefe.Brilho | ProjChefe.Cor(0), 1.1f);
                if (Servidor && ForaDeAlcance(alvo) && t > 30) { semAlcance = 0; Mudar(Fase == 3 ? Derreter : Sumir); break; }
                if (Servidor && t > (Fase == 1 ? 64 : Fase == 2 ? 46 : 50) / Rt)
                {
                    NPC.localAI[2] = 0;
                    pousou = false;
                    tChegada = 0;
                    Mudar(ProximoGolpe(alvo, distX));
                }
                break;
            }
            case Salva:
            {
                // fim do ciclo: as acesas disparam uma de cada vez, da esquerda para a direita; a última espera e solta três
                PisoReal();
                Parar(alvo);
                if (t == 1) NPC.localAI[0] = luzes;
                int mask = (int)NPC.localAI[0], n = 0, ultima = -1;
                for (int q = 0; q < NLuzes; q++) if ((mask & (1 << q)) != 0) { n++; ultima = q; }
                int passoS = Math.Max(10, (int)(18f / Rt)), idx = 0;
                for (int q = 0; q < NLuzes; q++)
                {
                    if ((mask & (1 << q)) == 0) continue;
                    bool atrasada = q == ultima && n > 1;
                    int quando = 16 + idx * passoS + (atrasada ? 40 : 0);
                    LanternaDaCoroa lc = null;
                    if (t == quando - 12 || (atrasada && t > quando - 40 && t < quando && t % 8 == 0)) lc = Lc(q);
                    if (lc != null) lc.Brilhar = 12;
                    if (t == quando) TiroLanterna(q, alvo, atrasada ? 3 : 1 + Extra, 10f);
                    idx++;
                }
                int fim = 16 + Math.Max(0, n - 1) * passoS + (n > 1 ? 40 : 0) + 30;
                if (t > fim) { AcenderTodas(); Mudar(Andar); }
                break;
            }
            case Poder:
            {
                // Poder das Lanternas: dois estalos de metal e a luz das acesas explode em volta dela (menos acesas, menor)
                PisoReal();
                Parar(alvo, 0.85f);
                if (t == 1) NPC.localAI[0] = RaioPoder;
                if ((t == 2 || t == 24) && !Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.NPCHit4, NPC.Center);
                    SoundEngine.PlaySound(SoundID.Item37, NPC.Center);
                }
                if (t < PoderEstoura && t % 3 == 0 && !Main.dedServ) Vfx.Carga(Peito, Clara, 90f, 2);
                if (t == PoderEstoura)
                {
                    float raio = NPC.localAI[0] > 0 ? NPC.localAI[0] : RaioPoder;
                    Tremor(raio > 300f ? 13f : 9f);
                    Tocar("golpe3", 1.1f, -0.2f);
                    Explosao(NPC.Center, raio, 34);
                    if (!Main.dedServ) Vfx.Estouro(NPC.Center, Clara, raio * 0.7f, 20);
                    if (Fase == 3)
                        for (int i = 0; i < 16; i++)
                            Atirar(NPC.Center, (MathHelper.TwoPi * i / 16f).ToRotationVector2() * 8.5f * Rt, 18, ProjChefe.SpriteFeixe, Luz | ProjChefe.Cor(CorPrisma(i)), 1.2f);
                }
                if (t > PoderEstoura + 30) Mudar(Andar);
                break;
            }
            case Botes:
            {
                // três botes de garra; o terceiro deixa o jogador confuso
                PisoReal();
                int ciclo = CicloBote, k = t % ciclo, n = t / ciclo;
                if (n >= 3)
                {
                    NPC.velocity.X *= 0.8f;
                    if (t > 3 * ciclo + 16) Mudar(Andar);
                    break;
                }
                bool ultimo = n == 2;
                if (k == 1)
                {
                    NPC.localAI[0] = dir;
                    NPC.spriteDirection = -dir;
                    Aviso(NPC.Center + new Vector2(0f, NPC.height * 0.1f), 420f, dir > 0 ? 0f : MathHelper.Pi, ultimo ? 9 : 4);
                }
                int lado = NPC.localAI[0] >= 0 ? 1 : -1;
                if (k < BoteAgacha) NPC.velocity.X *= 0.75f;
                if (k == BoteAgacha)
                {
                    NPC.velocity.X = lado * Math.Min(distX / 14f + 7f, 15f) * Rt;
                    Tocar("golpe2", 1f, 0.1f + n * 0.12f);
                }
                if (k == BoteAgacha + 4)
                {
                    Corte(Mao, 230f, lado > 0 ? 0f : MathHelper.Pi, ultimo ? 9 : 4, n % 2 == 0 ? 1 : -1, NPC.whoAmI, 26);
                    if (ultimo) DebuffLocal(BuffID.Confused, 100, Mao, 250f, lado);
                }
                if (k > BoteAgacha + 4) NPC.velocity.X *= 0.92f;
                break;
            }
            case Soco:
            {
                // soco baixo: agacha, dá um passo e bate rente ao chão; estoura uma nuvem escura
                PisoReal();
                if (t < 22)
                {
                    Parar(alvo, 0.7f);
                    NPC.localAI[0] = dir;
                    if (t == 3) Aviso(NPC.Bottom - new Vector2(0f, 30f), 380f, dir > 0 ? 0f : MathHelper.Pi, 6);
                }
                int lado = NPC.localAI[0] >= 0 ? 1 : -1;
                if (t == 22) { NPC.velocity.X = lado * 9f * Rt; Tocar("golpe1", 1.1f, -0.3f); }
                if (t == 26)
                {
                    Vector2 punho = new(NPC.Center.X + lado * NPC.width * 0.7f, NPC.Bottom.Y - 28f);
                    Tremor(8f);
                    Explosao(punho, 130f, 30);
                    for (int i = 0; i < 6 + 2 * Extra; i++)
                        Atirar(punho, new Vector2(lado * Main.rand.NextFloat(2f, 7f), Main.rand.NextFloat(-3f, 0.5f)), 20, 208 + i % 3,
                            ProjChefe.Fumaca | ProjChefe.Atravessa | ProjChefe.Cor(6), 1.3f);
                    if (!Main.dedServ) Vfx.Estouro(punho, new Color(120, 70, 200), 120f, 12);
                    DebuffLocal(BuffID.Darkness, 180, punho, 170f);
                }
                if (t > 22) NPC.velocity.X *= 0.86f;
                if (t > 56) Mudar(Andar);
                break;
            }
            case Ordem:
            {
                // as cinco piscam em vermelho numa ordem; o jogador acerta na mesma ordem (cada acerto fica verde)
                PisoReal();
                if (t < OrdemAbre) Parar(alvo);
                else Caminhar(alvo, 1.3f * Rt, 220f);
                if (t == 1 && Servidor)
                {
                    for (int q = 0; q < NLuzes; q++) { ordem[q] = q; DefinirLuz(q, Acesa); chama[q] = 0; }
                    for (int q = NLuzes - 1; q > 0; q--)
                    {
                        int j = Main.rand.Next(q + 1), tmp = ordem[q];
                        ordem[q] = ordem[j];
                        ordem[j] = tmp;
                    }
                    passo = 0;
                }
                if (t == 2) Tocar("golpe4", 0.8f, 0.4f);
                if (Servidor && t >= OrdemIni && t < OrdemIni + NLuzes * OrdemPasso)
                {
                    int i = (t - OrdemIni) / OrdemPasso, k = (t - OrdemIni) % OrdemPasso;
                    if (k == 0) DefinirLuz(ordem[i], Vermelha);
                    if (k == OrdemPasso - 6) DefinirLuz(ordem[i], Acesa);
                }
                if (Servidor && t > OrdemAbre + OrdemJanela) OrdemErrada();
                break;
            }
            case Espada:
            {
                // errou a ordem: ergue os braços e uma espada de luz enorme cai em cima do jogador
                PisoReal();
                Parar(alvo);
                if (t == 2) { Tocar("golpe4", 1f, -0.3f); EspadaDeLuz(alvo); }
                if (Fase == 3 && t == 46) EspadaDeLuz(alvo);
                if (t == 30) for (int q = 0; q < NLuzes; q++) DefinirLuz(q, Acesa);
                if (t > (Fase == 3 ? 120 : 92)) { AcenderTodas(); Mudar(Andar); }
                break;
            }
            case Varridas:
            {
                // quatro varridas de braço, avançando; a quarta deixa o jogador fraco
                PisoReal();
                int ciclo = CicloVarrida, k = t % ciclo, n = t / ciclo;
                if (n >= 4)
                {
                    NPC.velocity.X *= 0.8f;
                    if (t > 4 * ciclo + 14) Mudar(Andar);
                    break;
                }
                bool ultima = n == 3;
                if (k == 1)
                {
                    NPC.localAI[0] = dir;
                    NPC.spriteDirection = -dir;
                    if (n == 0) Aviso(NPC.Center, 360f, dir > 0 ? 0f : MathHelper.Pi, 4);
                    if (ultima && !Main.dedServ) Vfx.Carga(Mao, new Color(200, 120, 255), 80f, 6);
                }
                int lado = NPC.localAI[0] >= 0 ? 1 : -1;
                if (k == 6) { NPC.velocity.X = lado * 7.5f * Rt; Tocar("golpe2", 0.9f, 0.2f - n * 0.1f); }
                if (k == 9)
                {
                    Corte(Mao, ultima ? 280f : 230f, lado > 0 ? 0f : MathHelper.Pi, ultima ? 6 : 4, n % 2 == 0 ? 1 : -1, NPC.whoAmI, 26);
                    if (ultima) DebuffLocal(BuffID.Weak, 420, Mao, 300f, lado);
                }
                if (k > 9) NPC.velocity.X *= 0.85f;
                break;
            }
            case Esfera:
            {
                // junta uma esfera de luz na mão e a bate no chão: uma onda rasteira corre pelo chão (pule por cima)
                PisoReal();
                Parar(alvo);
                if (t == 1) { NPC.localAI[0] = dir; Tocar("golpe3", 0.7f, 0.5f); }
                if (t < 30 && t % 2 == 0 && !Main.dedServ) Vfx.Carga(Mao, Clara, 70f, 2);
                if (t == 32)
                {
                    int lado = NPC.localAI[0] >= 0 ? 1 : -1;
                    Tremor(9f);
                    Tocar("golpe1", 1.1f, -0.2f);
                    Explosao(new Vector2(Mao.X, NPC.Bottom.Y - 30f), 110f, 26);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (Fase != 3 && s != lado) continue;
                        for (int h = 0; h < 2; h++)
                            Atirar(new Vector2(NPC.Center.X + s * NPC.width * 0.45f, NPC.Bottom.Y - 16f - h * 28f), new Vector2(s * 8.5f * Rt, 0f), 26, 97,
                                ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5), 1.5f);
                    }
                }
                if (t > 80) Mudar(Andar);
                break;
            }
            case Garras:
            {
                // quatro botes rasteiros, cada um avisado por um grito: agacha, salta baixo e cai rasgando o chão em chamas
                PisoReal();
                int k = t % CicloGarras;
                if (k == 1)
                {
                    pousou = false;
                    NPC.localAI[0] = dir;
                    NPC.spriteDirection = -dir;
                    Tocar("golpe4", 0.9f, 0.6f);
                    if (!Main.dedServ) Vfx.Choque(NPC.Center, new Color(255, 200, 140), 320f, 16);
                    Aviso(NPC.Center + new Vector2(0f, NPC.height * 0.2f), 900f, dir > 0 ? 0f : MathHelper.Pi, 4);
                    NPC.netUpdate = true;
                }
                int lado = NPC.localAI[0] >= 0 ? 1 : -1;
                if (k < 16) NPC.velocity.X *= 0.75f;
                if (k == 16 && NoPiso)
                {
                    float alcance = MathHelper.Clamp(distX + 180f, 380f, 900f);
                    NPC.velocity = new Vector2(lado * Math.Min(alcance / 22.5f, 30f) * Rt, -9f);
                    NoPiso = false;
                    Tocar("golpe2", 1f, Main.rand.NextFloat(-0.1f, 0.2f));
                    Corte(NPC.Center, 200f, lado > 0 ? 0f : MathHelper.Pi, 0, k % 2 == 0 ? 1 : -1, NPC.whoAmI, 22);
                }
                if (k > 16 && !NoPiso && k % 4 == 0)
                    Atirar(NPC.Center, new Vector2(Main.rand.NextFloat(-1f, 1f), 1f), 16, 104 + Main.rand.Next(8), Brasa, 1.1f);
                if (k > 18 && NoPiso && !pousou)
                {
                    pousou = true;
                    tPouso = t;
                    Tremor(6f);
                    Tocar("golpe1", 0.9f, -0.3f);
                    if (!Main.dedServ) Vfx.Estouro(NPC.Bottom, Vfx.Fogo, 110f, 12);
                    for (int c = 1; c <= 3 + Extra; c++)
                        Coluna(NPC.Center.X + lado * (NPC.width * 0.3f + c * 90f), NPC.Bottom.Y, 220f, 6 + c * 5, 4, 20);
                }
                if (pousou) NPC.velocity.X *= 0.8f;
                if (t >= CicloGarras * 4) Mudar(Andar);
                break;
            }
            case Cambalear:
            {
                // acertou o quebra-cabeça: cambaleia e fica exposta (leva mais dano)
                PisoReal();
                NPC.velocity.X *= 0.9f;
                NPC.rotation = (float)Math.Sin(t * 0.2f) * 0.13f;
                if (!Main.dedServ && t % 5 == 0)
                    Dust.NewDustPerfect(NPC.Top + new Vector2((float)Math.Cos(t * 0.3f) * 40f, 0f), DustID.YellowStarDust, Vector2.Zero, 0, default, 1.5f).noGravity = true;
                if (t > 60) { NPC.rotation = 0f; AcenderTodas(); Mudar(Andar); }
                break;
            }
            case Trevas:
            {
                // a luz some: intocável no escuro até o jogador acertar as lanternas do peito na ordem em que piscaram
                PisoReal();
                if (t < TrevasAbre) Parar(alvo);
                else Caminhar(alvo, 1.4f * Rt, 200f);
                if (t == 1 && Servidor)
                {
                    for (int i = 0; i < NPeito; i++) { ordem[i] = i; DefinirLuz(NLuzes + i, Acesa); }
                    for (int i = NPeito - 1; i > 0; i--)
                    {
                        int j = Main.rand.Next(i + 1), tmp = ordem[i];
                        ordem[i] = ordem[j];
                        ordem[j] = tmp;
                    }
                    passo = 0;
                }
                if (t == 2) Tocar("golpe4", 1f, -0.5f);
                if (t == 30 && Servidor && Aux != Escuro) { Aux = Escuro; NPC.netUpdate = true; }
                if (Servidor && t >= TrevasIni && t < TrevasIni + NPeito * TrevasPasso)
                {
                    int i = (t - TrevasIni) / TrevasPasso, k = (t - TrevasIni) % TrevasPasso;
                    if (k == 0) DefinirLuz(NLuzes + ordem[i], Branca);
                    if (k == TrevasPasso - 8) DefinirLuz(NLuzes + ordem[i], Acesa);
                }
                if (Servidor && t > TrevasAbre + TrevasJanela) TrevasErrada();
                break;
            }
            case Contra:
            {
                // dano demais de uma vez: responde na hora com dardos prismáticos e um corte para os dois lados
                PisoReal();
                Parar(alvo, 0.7f);
                if (t == 1)
                {
                    Tocar("golpe4", 1.1f, 0.5f);
                    if (!Main.dedServ) Vfx.Estouro(NPC.Center, Main.DiscoColor, 160f, 16);
                }
                if (t == 6)
                {
                    Tremor(9f);
                    Corte(NPC.Center, 260f, 0f, 9, 1, NPC.whoAmI, 30);
                    Corte(NPC.Center, 260f, MathHelper.Pi, 9, -1, NPC.whoAmI, 30);
                    for (int i = 0; i < 16; i++)
                        Atirar(NPC.Center, (MathHelper.TwoPi * i / 16f + 0.2f).ToRotationVector2() * 9f * Rt, 18, ProjChefe.SpriteFeixe, Luz | ProjChefe.Cor(CorPrisma(i)), 1.2f);
                }
                if (t > 36) Mudar(Andar);
                break;
            }
            case Roxas:
            {
                // chama três lanternas roxas que a curam até serem quebradas
                PisoReal();
                Parar(alvo);
                if (t == 2) Tocar("golpe3", 1f, -0.4f);
                if (t < 20 && t % 2 == 0 && !Main.dedServ) Vfx.Carga(NPC.Top, new Color(190, 90, 255), 120f, 2);
                if (t == 20 && Servidor)
                {
                    int tipo = ModContent.NPCType<LanternaRoxa>();
                    for (int i = 0; i < 3; i++)
                        NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Top.Y, tipo, 0, NPC.whoAmI, i);
                }
                if (t > 50) Mudar(Andar);
                break;
            }
            case Sumir:
            {
                // some na fumaça, marca o lugar no chão perto do jogador e reaparece ali com um anel de luz
                if (t < 20)
                {
                    PisoReal();
                    NPC.velocity.X *= 0.9f;
                    NPC.alpha = Math.Min(255, NPC.alpha + 14);
                    if (t == 2) Tocar("golpe4", 0.8f, 0.3f);
                }
                else if (t == 20)
                {
                    int lado = alvo.direction == 0 ? 1 : alvo.direction;
                    NPC.localAI[0] = alvo.Center.X - lado * 340f;
                    NPC.localAI[1] = UtilV2.Chao(new Vector2(NPC.localAI[0], alvo.Center.Y - 100f));
                    NPC.netUpdate = true;
                }
                if (t >= 20 && t < 34)
                {
                    NPC.alpha = 255;
                    NPC.dontTakeDamage = true;
                    NPC.velocity = Vector2.Zero;
                    if (!Main.dedServ)
                    {
                        Vector2 dest = new(NPC.localAI[0], NPC.localAI[1] - NPC.height * 0.5f);
                        for (int i = 0; i < 3; i++)
                        {
                            Vector2 off = Main.rand.NextVector2CircularEdge(90f, 90f);
                            Dust.NewDustPerfect(dest + off, DustID.BlueTorch, -off * 0.05f, 0, default, 1.8f).noGravity = true;
                        }
                    }
                }
                if (t == 34)
                {
                    NPC.Bottom = new Vector2(NPC.localAI[0], NPC.localAI[1]);
                    NPC.alpha = 120;
                    Tocar("golpe2");
                    Tremor(6f);
                    int n = 8 + Fase * 4 + Extra * 2;
                    for (int i = 0; i < n; i++)
                        Atirar(NPC.Center, (MathHelper.TwoPi * i / n).ToRotationVector2() * 5.5f, 18, ProjChefe.SpriteFeixe, Luz | ProjChefe.Cor(CorProj[i % NLuzes]), 1.2f);
                    Olhar(alvo.Center);
                }
                if (t > 34) { PisoReal(); NPC.velocity.X *= 0.9f; }
                if (t > 58) Mudar(Andar);
                break;
            }
            case Derreter:
            {
                // derrete numa poça, escorre rente ao chão até o jogador e se levanta de novo numa erupção de cera
                PisoReal();
                if (t < 32)
                {
                    NPC.velocity.X *= 0.8f;
                    if (t == 2) Tocar("golpe4", 0.9f, -0.4f);
                    if (t == 31) { NPC.localAI[0] = alvo.Center.X + alvo.velocity.X * 18f; tChegada = 0; NPC.netUpdate = true; }
                }
                else if (tChegada == 0)
                {
                    NPC.dontTakeDamage = true;
                    float falta = NPC.localAI[0] - NPC.Center.X;
                    NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, Math.Sign(falta) * 15f * Rt, 0.2f);
                    if (t % 5 == 0)
                        Atirar(NPC.Bottom + new Vector2(0f, -12f), Vector2.Zero, 14, 104 + Main.rand.Next(8), ProjChefe.Curto | ProjChefe.Queima | ProjChefe.Brilho | ProjChefe.Cor(0), 1f);
                    if (!Main.dedServ)
                        Dust.NewDustPerfect(NPC.Bottom + new Vector2(Main.rand.NextFloat(-40f, 40f), -6f), DustID.Torch, new Vector2(0f, -2f), 0, default, 1.6f).noGravity = true;
                    if (Math.Abs(falta) < 24f || t > 110 || Escalando)
                    {
                        tChegada = t;
                        NPC.velocity.X = 0f;
                        Coluna(NPC.Center.X, NPC.Bottom.Y, 460f, 20, 4, 30);
                        Tocar("golpe3", 1f, -0.3f);
                    }
                }
                else
                {
                    NPC.velocity.X = 0f;
                    int k = t - tChegada;
                    if (k < 12) NPC.dontTakeDamage = true;
                    if (k == 20)
                    {
                        Tremor(10f);
                        Explosao(NPC.Bottom - new Vector2(0f, 60f), 190f, 26);
                        for (int i = 0; i < 10 + Extra * 2; i++)
                            Atirar(NPC.Bottom - new Vector2(0f, 40f), new Vector2(Main.rand.NextFloat(-7f, 7f), Main.rand.NextFloat(-12f, -6f)), 18, 185 + Main.rand.Next(7), Brasa, 1.2f);
                    }
                    Olhar(alvo.Center);
                    if (k > 44) { tChegada = 0; Mudar(Andar); }
                }
                break;
            }
            default:
                Mudar(Andar);
                break;
        }
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Estado == Cambalear) modifiers.FinalDamage *= 1.3f;
        else if (Tem(Escudo)) modifiers.FinalDamage *= 0.65f;
    }

    // fase 3: tom prismático; no escuro ela quase some
    protected override Color CorDesenho(Color luz)
    {
        Color c = base.CorDesenho(luz);
        if (Fase == 3 && Estado != Transicao)
        {
            Color d = Main.DiscoColor;
            c = new Color((c.R * 7 + d.R * 3) / 10, (c.G * 7 + d.G * 3) / 10, (c.B * 7 + d.B * 3) / 10, c.A);
        }
        if (Aux == Escuro) c = new Color(c.R * 30 / 100, c.G * 28 / 100, c.B * 40 / 100, c.A);
        return c;
    }

    // aura dos poderes, aviso do Poder das Lanternas, esfera na mão e as lanternas do peito (na frente do corpo)
    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (Aux != Escuro)
            for (int k = 0; k < NLuzes; k++)
                if (Tem(k)) UtilV2.Brilho(NPC.Center, NPC.width * (0.62f + k * 0.07f), CorLuz[k] * 0.1f);
        if (Estado == Poder && Timer < PoderEstoura)
        {
            float raio = NPC.localAI[0] > 0 ? NPC.localAI[0] : RaioPoder;
            float k = Timer / (float)PoderEstoura;
            Vfx.Anel(NPC.Center, Clara, raio, 0.35f + 0.45f * k);
            Vfx.Anel(NPC.Center, Clara, raio * k, 0.6f);
        }
        if (Estado == Esfera && Timer < 34)
        {
            float k = Math.Min(1f, Timer / 30f);
            UtilV2.Brilho(Mao, 20f + 40f * k, Clara * 0.8f);
        }
        if (Fase == 3)
        {
            int tipo = TipoLanterna;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n.active && n.type == tipo && (int)n.ai[0] == NPC.whoAmI && (int)n.ai[1] >= NLuzes && n.ModNPC is LanternaDaCoroa lc)
                    lc.Desenhar(spriteBatch, screenPos, drawColor);
            }
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaLanterneira>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in SaqueCatalogo.Regras(Origem.Lanterneira, 1.2f)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(Lanterneira));
}

// Lanterna da Lanterneira: flutua em arco por cima dela (0 a 4: fúria, escudo, vigor, pressa e mira) ou fica presa no peito
// (5 a 7, só na fase 3). Não morre: a vida volta a encher e cada golpe é contado pela Lanterneira (apaga a lanterna, ou
// vale como acerto nos quebra-cabeças). ai[0] = chefe, ai[1] = qual, ai[3] = luz (0 acesa, 1 apagada, 2 vermelha,
// 3 verde, 4 branca).
public class LanternaDaCoroa : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/Lanterneira/LanterneiraLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<Lanterneira>();
    protected override int Poeira => DustID.Torch;
    protected override float EscalaArte => Peito ? 1.05f : 1.6f;
    int Qual => Math.Clamp((int)NPC.ai[1], 0, Lanterneira.NLuzes + Lanterneira.NPeito - 1);
    bool Peito => Qual >= Lanterneira.NLuzes;
    int Luz => (int)NPC.ai[3];
    public int Brilhar;
    int luzAntes = -1;
    const int VidaFixa = 30000;

    public override void SetDefaults()
    {
        NPC.width = 50; NPC.height = 64;
        NPC.lifeMax = VidaFixa; NPC.damage = 0; NPC.defense = 0;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.Item27;
        NPC.aiStyle = -1;
        NPC.npcSlots = 0f;
        NPC.chaseable = false;   // lacaios e projéteis teleguiados não perseguem as lanternas
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = VidaFixa;
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

    // lacaios e sentinelas não contam (senão estragariam a ordem); chicotes contam
    public override bool? CanBeHitByProjectile(Projectile projectile) => projectile.minion || projectile.sentry ? false : null;

    static void Som(string nome, Vector2 onde, float volume, float tom)
    {
        if (Main.dedServ) return;
        SoundEngine.PlaySound(new SoundStyle("Ruptura/Assets/Sons/Itens/" + nome) { Volume = volume, Pitch = tom, MaxInstances = 4 }, onde);
    }

    Color CorAtual(Lanterneira l)
    {
        switch (Luz)
        {
            case Lanterneira.Apagada: return new Color(70, 60, 60);
            case Lanterneira.Vermelha: return new Color(255, 40, 40);
            case Lanterneira.Verde: return new Color(60, 255, 90);
            case Lanterneira.Branca: return Color.White;
        }
        if (Peito) return new Color(255, 200, 120);
        Color c = Lanterneira.CorLuz[Qual];
        return l.Fase == 3 ? Color.Lerp(c, Main.DiscoColor, 0.35f) : c;
    }

    public override Color? GetAlpha(Color drawColor)
    {
        NPC c = Chefe;
        Color cor = !c.IsNull && c.ModNPC is Lanterneira l ? CorAtual(l) : Color.White;
        Color baseC = Luz == Lanterneira.Apagada ? ArteChefe.Mult(drawColor, new Color(110, 100, 100)) : drawColor;
        return Color.Lerp(baseC, cor, Luz == Lanterneira.Apagada ? 0.25f : 0.55f) * (1f - NPC.alpha / 255f);
    }

    public override void AI()
    {
        NPC c = Chefe;
        if (c.IsNull || !c.active) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        if (c.ModNPC is not Lanterneira l) { NPC.active = false; return; }
        NPC.ai[2]++;
        if (Brilhar > 0) Brilhar--;
        Vector2 quer = l.VagaLanterna(Qual, NPC.ai[2]);
        if (Peito) { NPC.Center = quer; NPC.velocity = Vector2.Zero; }
        else NPC.velocity = (quer - NPC.Center) * 0.35f;
        NPC.spriteDirection = c.spriteDirection;
        NPC.alpha = c.alpha;
        int luz = Luz;
        NPC.dontTakeDamage = l.LanternaProtegida(Qual, luz);
        // golpes: a vida volta a encher e o dano vai para a Lanterneira
        if (NPC.life > NPC.lifeMax) NPC.life = NPC.lifeMax;
        if (Main.netMode != NetmodeID.MultiplayerClient && NPC.life < NPC.lifeMax)
        {
            int dano = NPC.lifeMax - NPC.life;
            NPC.life = NPC.lifeMax;
            NPC.netUpdate = true;
            l.Acertou(Qual, dano);
        }
        if (luzAntes >= 0 && luz != luzAntes) MudouLuz(luzAntes, luz);
        luzAntes = luz;
        Color cor = CorAtual(l);
        float forca = luz == Lanterneira.Apagada ? 0.15f : l.NoEscuro ? 0.5f : 1.1f;
        Lighting.AddLight(NPC.Center, cor.R / 255f * forca, cor.G / 255f * forca, cor.B / 255f * forca);
        if (Main.dedServ) return;
        if (luz != Lanterneira.Apagada && Main.rand.NextBool(Peito ? 7 : 4))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.TintableDustLighted, 0, -1.5f, 0, cor, 1.2f).noGravity = true;
        if (luz == Lanterneira.Apagada && Main.rand.NextBool(9))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height / 2, DustID.Smoke, 0, -1f, 120, default, 1.1f).noGravity = true;
    }

    // efeitos de cada troca de luz (em toda máquina: a troca chega do servidor)
    void MudouLuz(int de, int para)
    {
        if (Main.dedServ) return;
        Color cor = para == Lanterneira.Apagada ? new Color(120, 110, 100) : para == Lanterneira.Vermelha ? new Color(255, 40, 40)
            : para == Lanterneira.Verde ? new Color(60, 255, 90) : para == Lanterneira.Branca ? Color.White : new Color(255, 220, 150);
        int i = Peito ? Qual - Lanterneira.NLuzes : Qual;
        switch (para)
        {
            case Lanterneira.Apagada:
                SoundEngine.PlaySound(SoundID.Item27, NPC.Center);
                for (int k = 0; k < 18; k++)
                    Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Smoke, Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-3f, 0f), 100, default, 1.5f);
                break;
            case Lanterneira.Vermelha:
            case Lanterneira.Branca:
                Som("essencia_pega", NPC.Center, 0.75f, -0.5f + i * 0.25f);
                Vfx.Estouro(NPC.Center, cor, 70f, 8, false);
                break;
            case Lanterneira.Verde:
                Som("aparar_perfeito", NPC.Center, 0.8f, -0.2f + i * 0.12f);
                Vfx.Estouro(NPC.Center, cor, 80f, 10, false);
                break;
            default:
                if (de == Lanterneira.Apagada) Vfx.Estouro(NPC.Center, cor, 50f, 6, false);
                break;
        }
    }

    void DesenharBrilho()
    {
        NPC c = Chefe;
        if (c.IsNull || c.ModNPC is not Lanterneira l || Luz == Lanterneira.Apagada) return;
        Color cor = CorAtual(l);
        float a = 1f - NPC.alpha / 255f;
        bool sinal = Luz == Lanterneira.Vermelha || Luz == Lanterneira.Verde || Luz == Lanterneira.Branca;
        float pulso = 0.8f + 0.2f * (float)Math.Sin(NPC.ai[2] * 0.12f) + (Brilhar > 0 ? 0.7f : 0f) + (sinal ? 0.6f : 0f);
        float tam = Peito ? 34f : 58f;
        UtilV2.Brilho(NPC.Center, tam * pulso, cor * (0.45f * a));
        if (sinal) Vfx.Anel(NPC.Center, cor, tam * 1.2f, 0.7f * a);
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (Peito) return false;   // as do peito são desenhadas pela Lanterneira, na frente do corpo
        DesenharBrilho();
        return base.PreDraw(spriteBatch, screenPos, drawColor);
    }

    public void Desenhar(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        DesenharBrilho();
        base.PreDraw(spriteBatch, screenPos, drawColor);
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < 5; i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Torch, hit.HitDirection * 3f, -2f, 0, default, 1.6f).noGravity = true;
    }
}

// Lanterna roxa (fase 3, duas vezes na luta): flutua perto da Lanterneira e a cura por um fio de luz até ser quebrada.
// ai[0] = chefe, ai[1] = qual (0 a 2).
public class LanternaRoxa : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/Lanterneira/LanterneiraLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<Lanterneira>();
    protected override int Poeira => DustID.PurpleTorch;
    protected override float EscalaArte => 1.3f;
    static readonly Color Roxo = new(190, 90, 255);

    public override void SetDefaults()
    {
        NPC.width = 40; NPC.height = 52;
        NPC.lifeMax = 520; NPC.damage = 0; NPC.defense = 6;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.Item27;
        NPC.aiStyle = -1;
        NPC.npcSlots = 0f;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(520 * Escala.Vida);
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

    public override Color? GetAlpha(Color drawColor) => Color.Lerp(drawColor, Roxo, 0.6f) * (1f - NPC.alpha / 255f);

    public override void AI()
    {
        NPC c = Chefe;
        if (c.IsNull || !c.active) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.ai[2]++;
        int q = (int)NPC.ai[1];
        float ang = -MathHelper.PiOver2 + (q - 1) * 0.9f + (float)Math.Sin(NPC.ai[2] * 0.02f + q) * 0.25f;
        Vector2 quer = c.Center + new Vector2((float)Math.Cos(ang) * 380f, (float)Math.Sin(ang) * 300f);
        NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.08f, 0.2f);
        NPC.spriteDirection = c.Center.X > NPC.Center.X ? -1 : 1;
        Lighting.AddLight(NPC.Center, 0.7f, 0.3f, 1f);
        if (Main.netMode != NetmodeID.MultiplayerClient && NPC.ai[2] % 30 == 0 && c.life < c.lifeMax && c.ai[0] != ChefeBase.Morrendo)
        {
            int cura = Math.Max(1, c.lifeMax / 500);
            c.life = Math.Min(c.lifeMax, c.life + cura);
            c.HealEffect(cura);
            c.netUpdate = true;
        }
        if (!Main.dedServ && Main.rand.NextBool(3))
        {
            Vector2 p = Vector2.Lerp(NPC.Center, c.Center, Main.rand.NextFloat());
            Dust.NewDustPerfect(p, DustID.PurpleTorch, Vector2.Zero, 0, default, 1.2f).noGravity = true;
        }
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        NPC c = Chefe;
        float a = 1f - NPC.alpha / 255f;
        if (!c.IsNull)
        {
            float onda = 0.5f + 0.5f * (float)Math.Sin(NPC.ai[2] * 0.2f);
            ArteChefe.Linha(NPC.Center, c.Center, Vfx.Soma(Roxo, (0.25f + 0.2f * onda) * a), 6f);
            ArteChefe.Linha(NPC.Center, c.Center, Vfx.Soma(new Color(240, 200, 255), 0.4f * a), 2f);
        }
        UtilV2.Brilho(NPC.Center, 50f, Roxo * (0.5f * a));
        return base.PreDraw(spriteBatch, screenPos, drawColor);
    }
}

// Lanterna errante: gira em volta do jogador, ilumina o escuro e cospe chamas fantasmas.
public class LanternaErrante : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/Lanterneira/LanterneiraLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<Lanterneira>();
    protected override int Poeira => DustID.Torch;

    public override void SetDefaults()
    {
        NPC.width = 30; NPC.height = 40;
        NPC.lifeMax = 220; NPC.damage = 20; NPC.defense = 8;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.2f;
        NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.NPCDeath6;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        float ang = NPC.ai[1] + NPC.ai[2] * 0.012f;
        Vector2 quer = p.Center + ang.ToRotationVector2() * (270f + 40f * (float)Math.Sin(NPC.ai[2] * 0.03f));
        NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.06f, 0.15f);
        NPC.spriteDirection = p.Center.X > NPC.Center.X ? -1 : 1;
        if ((NPC.ai[2] + (int)(NPC.ai[1] * 40)) % 150 == 0)
        {
            Atacando = true;
            quadroAtaque = 0;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * 5f,
                    ModContent.ProjectileType<ProjChefe>(), Escala.Proj(16), 0f, Main.myPlayer, 97 + Main.rand.Next(7),
                    ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Teleguiado | ProjChefe.Cor(0), 1f);
        }
        Lighting.AddLight(NPC.Center, 1.2f, 0.9f, 0.5f);
        if (!Main.dedServ && Main.rand.NextBool(5))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Torch, 0, -1.5f).noGravity = true;
    }
}

// Lanterna arremessada: voa em arco e explode ao bater no chão, espalhando chamas.
public class ProjLanternaBomba : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 24;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 110;
        Projectile.tileCollide = true;
    }

    public override void AI()
    {
        Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + 0.3f, 14f);
        Projectile.rotation = (float)Math.Sin(Projectile.timeLeft * 0.3f) * 0.4f;
        Lighting.AddLight(Projectile.Center, 1f, 0.6f, 0.2f);
        // não atravessa o chão no começo do arco se nasceu dentro de bloco
        if (Projectile.timeLeft > 104) Projectile.tileCollide = false;
        else Projectile.tileCollide = true;
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Torch, 0, -1f).noGravity = true;
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        var src = Projectile.GetSource_FromThis();
        Projectile.NewProjectile(src, Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ProjExplosao>(), Projectile.damage, 0f, Main.myPlayer, 80f);
        for (int i = 0; i < 6; i++)
        {
            Vector2 v = new(Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-7f, -3f));
            Projectile.NewProjectile(src, Projectile.Center - new Vector2(0, 8), v, ModContent.ProjectileType<ProjChefe>(), (int)(Projectile.damage * 0.7f), 0f,
                Main.myPlayer, 104 + i, ProjChefe.Gravidade | ProjChefe.Queima | ProjChefe.Brilho | ProjChefe.Cor(0), 1.1f);
        }
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        Texture2D t = ArteChefe.P(96);
        Main.spriteBatch.Draw(t, Projectile.Center - Main.screenPosition, null, Color.White, Projectile.rotation, t.Size() / 2f, 1.7f, SpriteEffects.None, 0f);
        return false;
    }
}
