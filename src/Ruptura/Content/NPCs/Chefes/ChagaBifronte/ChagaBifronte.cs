using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Historia;
using Ruptura.Common.Systems;
using Ruptura.Common.UI;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaChagaBifronte;

namespace Ruptura.Content.NPCs.Chefes.ChagaBifronte;

// A Chaga Bifronte (chefe 23): na Corrupção ou no Carmesim, depois dos três chefes mecânicos. Uma fera com duas cabeças, uma
// de cada mal do mundo: a roxa (Corrupção) e a rubra (Carmesim). O corpo não sente nada: a vida dele é a soma das cabeças.
// Fase 1: mordidas e saltos. Fase 2: as cabeças cospem e fecham a tesoura.
// Cada cabeça pode ser cortada. A cortada pula fora e vira a metade dela da bola da fase 3 (a roxa ou a rubra), que luta
// sozinha. O corpo fica com a outra cabeça, que se irrita e muda de jeito: a roxa sozinha fica rápida e morde sem parar,
// a rubra sozinha fica pesada, salta e faz o sangue jorrar do chão. Quando a cabeça que sobrou cai, o corpo vira a outra
// metade. Se as duas metades estiverem vivas, elas se procuram e se juntam na bola inteira (a fase 3 completa), que rola
// pelo chão fazendo a tela tremer e deixando rastro rubro e roxo. Se uma metade morrer antes de a outra chegar, a que
// sobrar é a última fase. Os golpes são rubros, roxos ou do misto dos dois; não há feixes.
// 0.7.5 (golpes só dela): o salto que esmaga virou o Pisoteio (a rubra pesada avança pisando e cada pisada abre uma poça de
// sangue que gruda, Sangue Grudento); o rugido de anéis com brecha virou a Gangrena (as duas cores se espalham pelo chão: o
// roxo drena, o rubro sangra); a chuva de faixas saiu; o gêiser de sangue virou coágulos que caem e viram poças grudentas.
// O salto ainda serve para alcançar o jogador quando ele foge longe.
[AutoloadBossHead]
public class ChagaBifronte : ChefeV4
{
    const int Andar = 0, Mordida = 1, Salto = 2, Cuspe = 3, Tesoura = 4, Rolar = 5, Rugido = 6, Chuva = 7,
        Irritada = 8, Geiser = 9, Enxame = 10, Brotar = 11, Pisoteio = 12, Gangrena = 13, Coagulos = 14;
    public const int Roxa = 0, Rubra = 1;
    public const float Esc = Porte.Chaga;
    public const float MarcaMetade = 8800f;            // ai[2] ao nascer: 8800 metade roxa, 8801 metade rubra
    const float ParteCabecas = 0.68f, ParteMetade = 0.16f;   // da vida total: as duas cabeças e cada metade

    int cortada = -1;    // corpo: a cabeça que já foi cortada
    int metade = -1;     // -1 corpo; 0 metade roxa; 1 metade rubra; 2 a bola inteira
    bool viuMarca, nasceuCortada;
    bool Corpo => metade < 0;
    bool EhMetade => metade == Roxa || metade == Rubra;
    public int Metade => metade;   // -1 corpo, 0 roxa, 1 rubra, 2 bola (para o comando de teste)
    bool Bola => metade == 2;
    int Sobrou => cortada < 0 ? -1 : 1 - cortada;

    public override void SendExtraAI(System.IO.BinaryWriter writer) { writer.Write((sbyte)cortada); writer.Write((sbyte)metade); }
    public override void ReceiveExtraAI(System.IO.BinaryReader reader) { cortada = reader.ReadSByte(); metade = reader.ReadSByte(); }

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaChagaBifronte.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => Corpo && cortada < 0 ? new[] { 0.5f, -1f } : new[] { -1f, -1f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 64000;
    protected override int DanoBase => 95;
    protected override int DefesaBase => 40;
    protected override string NomeTrilha => "chefe23_chaga";
    protected override int MusicaReserva => MusicID.Boss2;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/ChagaBifronte/ChagaBifronte_Fundo";
    public override Color CorTema => metade == Roxa || Sobrou == Roxa ? new(170, 90, 255) : metade == Rubra || Sobrou == Rubra ? new(245, 60, 80) : new(215, 84, 200);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraCarne>();
    protected override int PoeiraTema => metade == Roxa || Sobrou == Roxa ? DustID.Shadowflame : DustID.Blood;
    protected override bool VoaSempre => false;
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => Porte.Tiro(Esc);
    protected override float NucleoContato => 0.5f;
    protected override bool PisaNoAr => true;
    protected override bool TemApresentacao => Corpo;
    // a metade roxa olha para o outro lado na folha (na bola, a boca roxa fica virada para trás)
    protected override bool ArteParaEsquerda => metade == Roxa;
    protected override bool GolpeDeCorpo => Estado == Rolar || Estado == Salto && Timer > 16 || Estado == Mordida && Math.Abs(NPC.velocity.X) > 12f;
    protected override float Rastro => Estado == Rolar ? 0.8f : Estado == Mordida ? 0.5f : 0f;
    protected override Vector2 Desvio => DesvioDe(NPC) + DesvioMetade + Sacode;
    // o centro de cada metade no quadro está fora do centro: o desenho anda para a caixa ficar em cima dele
    Vector2 DesvioMetade => EhMetade ? new Vector2((metade == Roxa ? 21f : -18.4f) * Esc * (Virado ? -1f : 1f), 0f) : Vector2.Zero;
    Vector2 Sacode => Estado == Irritada && Timer < 70 || Estado == Brotar && Timer < 30
        ? new Vector2((float)Math.Sin(Timer * 2.3f), (float)Math.Cos(Timer * 3.1f)) * 2.5f * Esc : Vector2.Zero;

    // as cores dos golpes: roxo, rubro e o misto dos dois
    static readonly int Roxo = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(6);
    static readonly int Rubro = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(8);
    static readonly int Misto = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(9);
    static readonly int Sangue = ProjChefe.Gravidade | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(8);
    const int CorRoxa = 6, CorRubra = 8, CorMista = 9;
    static int SpRoxo(int k) => (k & 1) == 0 ? 218 : 221;
    static int SpMisto(int k) => (k & 1) == 0 ? 219 : 222;
    static int SpRubro(int k) => 185 + (k & 3);
    static int Flags(int lado) => lado == Roxa ? Roxo : Rubro;
    static int Sp(int lado, int k) => lado == Roxa ? SpRoxo(k) : SpRubro(k);
    static int CorDe(int lado) => lado == Roxa ? CorRoxa : CorRubra;

    static Vector2 DesvioDe(NPC n)
    {
        int fase = Math.Max(1, (int)n.ai[3]);
        var (a, dy) = fase == 1 ? (CaixaA1, CaixaDy1) : fase == 2 ? (CaixaA2, CaixaDy2) : (CaixaA3, CaixaDy3);
        return new Vector2(0f, n.height / 2f - (dy + a / 2f) * Esc);
    }

    // onde fica cada cabeça no quadro (pixels da folha, olhando para a direita, a partir do centro do quadro)
    public static Vector2 PosCabeca(NPC chaga, int lado)
    {
        int fase = Math.Max(1, (int)chaga.ai[3]);
        int face = chaga.spriteDirection == -1 ? 1 : -1;
        Vector2 o = fase >= 3 ? new Vector2(lado == Roxa ? -22f : 28f, 4f)
            : fase == 2 ? (lado == Roxa ? new Vector2(34f, -24f) : new Vector2(36f, 14f))
            : lado == Roxa ? new Vector2(35f, -33f) : new Vector2(42f, 12f);
        return chaga.Center + DesvioDe(chaga) + new Vector2(o.X * face, o.Y) * Esc;
    }

    // a boca de cada cabeça, medida na folha. Na fase 3 (a bola) a boca roxa fica virada para trás.
    public static Vector2 PosBoca(NPC chaga, int lado)
    {
        int fase = Math.Max(1, (int)chaga.ai[3]);
        int face = chaga.spriteDirection == -1 ? 1 : -1;
        Vector2 o = fase >= 3 ? new Vector2(lado == Roxa ? -32f : 35f, 12f)
            : fase == 2 ? (lado == Roxa ? new Vector2(45f, -18f) : new Vector2(42f, 25f))
            : lado == Roxa ? new Vector2(47f, -27f) : new Vector2(47f, 23f);
        return chaga.Center + DesvioDe(chaga) + new Vector2(o.X * face, o.Y) * Esc;
    }

    // numa metade a boca é a dela, medida no desenho que já foi deslocado e virado para o jogador
    Vector2 Boca(int lado) => EhMetade ? Ponto(metade == Roxa ? -32f : 35f, 12f) : PosBoca(NPC, lado);
    protected override Vector2[] PontosDeAtaque => EhMetade ? new[] { Boca(metade) } : new[] { Boca(Roxa), Boca(Rubra) };
    // quem ainda morde: no corpo, as cabeças que não foram cortadas; numa metade, a dela; na bola, as duas
    bool Tem(int lado) => EhMetade ? metade == lado : cortada != lado;

    // ---- as folhas: a original, o corpo sem uma cabeça e a bola partida ao meio (tools/chaga_cortes.py)
    const int QuadrosCortada = 35, QuadrosMetade = 23;
    static Texture2D Folha(string n) => ModContent.Request<Texture2D>("Ruptura/Content/NPCs/Chefes/ChagaBifronte/" + n, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
    protected override Texture2D FolhaTex => Corpo && cortada >= 0 ? Folha("ChagaBifronteCortada") : EhMetade ? Folha("ChagaBifronteMetades") : base.FolhaTex;

    public override void FindFrame(int frameHeight)
    {
        base.FindFrame(frameHeight);
        if (!(Corpo && cortada >= 0) && !EhMetade) return;
        int i = NPC.frame.Y / QA * Colunas + NPC.frame.X / QL;
        int k, j;
        if (EhMetade)
        {
            if (i >= F3Idle.Ini && i < F3Idle.Ini + F3Idle.N) k = i - F3Idle.Ini;
            else if (i >= F3Rugido.Ini && i < F3Rugido.Ini + F3Rugido.N) k = F3Idle.N + i - F3Rugido.Ini;
            else k = (int)(Main.GameUpdateCount / 6 % (uint)F3Idle.N);
            j = metade * QuadrosMetade + k;
        }
        else
        {
            if (i >= F1Andar.Ini && i < F1Mordida.Ini + F1Mordida.N) k = i;                        // F1Andar e F1Mordida
            else if (i >= F2Andar.Ini && i < F2Andar.Ini + F2Andar.N) k = 26 + i - F2Andar.Ini;     // F2Andar
            else k = (Fase >= 2 ? 26 : 0) + (int)(Main.GameUpdateCount / 6 % 9u);
            j = cortada * QuadrosCortada + k;
        }
        NPC.frame = new Rectangle(j % Colunas * QL, j / Colunas * QA, QL, QA);
    }

    public override void SetDefaults()
    {
        base.SetDefaults();
        Caixa(1);
        NPC.HitSound = SoundID.NPCHit9;
        NPC.DeathSound = SoundID.NPCDeath12;
        NPC.value = Item.buyPrice(gold: 22);
    }

    void Caixa(int fase)
    {
        Vector2 pe = NPC.Bottom;
        float l = fase == 1 ? CaixaL1 : fase == 2 ? CaixaL2 : CaixaL3;
        float a = fase == 1 ? CaixaA1 : fase == 2 ? CaixaA2 : CaixaA3;
        NPC.width = (int)(l * 0.6f * Esc * (EhMetade ? 0.55f : 1f));
        NPC.height = (int)(a * 0.75f * Esc);
        if (pe != Vector2.Zero) NPC.Bottom = pe;
    }

    public override void AI()
    {
        if (!viuMarca)
        {
            viuMarca = true;
            int m = (int)Math.Round(NPC.ai[2] - MarcaMetade);
            if (m == Roxa || m == Rubra)
            {
                // nasci como metade: a cabeça cortada que pulou para a fase 3
                metade = m;
                nasceuCortada = true;
                NPC.ai[2] = 1f;
                NPC.ai[3] = 3f;
                NPC.lifeMax = Math.Max(1, (int)(NPC.lifeMax * ParteMetade));
                NPC.life = NPC.lifeMax;
                NPC.defense = DefesaBase - 8;
                Caixa(3);
                Nomear();
                Mudar(Brotar);
            }
        }
        base.AI();
    }

    protected override string ChaveFala => EhMetade && OutraParte() ? (metade == Roxa ? "ChagaRoxaCai" : "ChagaRubraCai") : "ChagaBifronte";

    void Falar(string chave) => Dialogo.Iniciar(NPC, NPC.TypeName, CorTema, FalasChefes.Momento(chave));

    void Nomear()
    {
        try
        {
            NPC.GivenName = Bola ? "" : Language.GetTextValue(metade == Roxa ? "Mods.Ruptura.Efeitos.ChagaRoxa" : "Mods.Ruptura.Efeitos.ChagaRubra");
        }
        catch (Exception) { }
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        if (Fase >= 3)
            return (int)Estado switch
            {
                Rugido or Chuva or Tesoura or Geiser or Enxame or Cuspe or Gangrena or Coagulos => (F3Rugido, 5, true),
                Brotar => (F3Rugido, 3, true),
                Rolar => (F3Idle, 2, true),
                _ => (F3Idle, 5, true),
            };
        Anim andar = Fase == 1 ? F1Andar : F2Andar;
        return (int)Estado switch
        {
            Mordida => (F1Mordida, 3, false),
            Irritada => (F1Mordida, 5, false),
            Geiser or Enxame or Coagulos => (F1Mordida, 4, true),
            Gangrena => (F1Mordida, 5, false),
            Cuspe or Tesoura or Chuva => (cortada >= 0 ? F1Mordida : Fase == 1 ? F1Mordida : F2Cuspe, 4, false),
            _ => (andar, Math.Abs(NPC.velocity.X) > 0.6f ? 5 : 9, true),
        };
    }

    // ---- cabeças
    bool PegarCabeca(int lado, out NPC n)
    {
        int tipo = ModContent.NPCType<CabecaDaChaga>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            n = Main.npc[i];
            if (n.active && n.type == tipo && (int)n.ai[0] == NPC.whoAmI && (int)n.ai[1] == lado) return true;
        }
        n = default;
        return false;
    }

    float FracaoDe(int lado) => PegarCabeca(lado, out NPC n) ? n.life / (float)Math.Max(1, n.lifeMax) : 0f;

    // a cabeça mais ferida fica furiosa (com as duas no corpo)
    bool Furiosa(int lado) => cortada < 0 && FracaoDe(lado) < FracaoDe(1 - lado) - 0.04f;
    public bool Irritou => cortada >= 0;

    void ChamarCabecas()
    {
        if (!Servidor) return;
        int tipo = ModContent.NPCType<CabecaDaChaga>();
        for (int lado = 0; lado < 2; lado++)
        {
            Vector2 p = PosCabeca(NPC, lado);
            NPC.NewNPC(NPC.GetSource_FromAI(), (int)p.X, (int)p.Y, tipo, 0, NPC.whoAmI, lado);
        }
    }

    // a vida do corpo é a soma das cabeças que ainda estão nele
    void SomarCabecas()
    {
        if (!Servidor || !Corpo) return;
        int soma = 0;
        bool achou = false;
        if (PegarCabeca(Roxa, out NPC a)) { soma += a.life; achou = true; }
        if (PegarCabeca(Rubra, out NPC b)) { soma += b.life; achou = true; }
        if (achou) teveCabecas = true;
        else if (teveCabecas && Estado != Morrendo)
        {
            // a última cabeça sumiu sem passar pelo corte (não deveria): o corpo vira a metade dela mesmo assim
            Cortar(cortada >= 0 ? 1 - cortada : Roxa);
            return;
        }
        NPC.life = Math.Clamp(soma, 1, NPC.lifeMax);
    }

    bool teveCabecas;

    // chamado pela cabeça quando a vida dela acaba (no servidor)
    public void Cortar(int lado)
    {
        if (!Corpo || !Servidor) return;
        bool outra = PegarCabeca(1 - lado, out NPC n) && n.life > 0 && cortada != 1 - lado;
        if (outra)
        {
            cortada = lado;
            NovaMetade(lado, PosCabeca(NPC, lado));
            Mudar(Irritada);
        }
        else
        {
            // a última cabeça caiu: o corpo vira a metade dela
            int total = (int)(NPC.lifeMax / ParteCabecas);
            metade = lado;
            cortada = -1;
            NPC.ai[3] = 3f;
            NPC.lifeMax = Math.Max(1, (int)(total * ParteMetade));
            NPC.life = NPC.lifeMax;
            NPC.defense = DefesaBase - 8;
            Caixa(3);
            Nomear();
            Mudar(Brotar);
        }
        NPC.netUpdate = true;
    }

    void NovaMetade(int lado, Vector2 p)
    {
        int id = NPC.NewNPC(NPC.GetSource_FromAI(), (int)p.X, (int)p.Y, Type, 0, 0f, 0f, MarcaMetade + lado, 3f);
        if (id < 0 || id >= Main.maxNPCs) return;
        Main.npc[id].velocity = new Vector2((NPC.spriteDirection == -1 ? 1f : -1f) * 7f, -10f);
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: id);
    }

    // a outra metade viva (para se juntarem)
    bool Par(out NPC outra)
    {
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.whoAmI != NPC.whoAmI && n.type == NPC.type && n.ModNPC is ChagaBifronte cb && !cb.Lacaio
                && cb.EhMetade && cb.metade == 1 - metade && n.ai[0] != Morrendo) { outra = n; return true; }
        }
        outra = default;
        return false;
    }

    // ainda há outra parte da Chaga lutando (o corpo ou uma metade)
    bool OutraParte()
    {
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.whoAmI != NPC.whoAmI && n.type == NPC.type && n.ModNPC is ChagaBifronte cb && !cb.Lacaio && n.ai[0] != Morrendo) return true;
        }
        return false;
    }

    void Juntar(NPC outra)
    {
        if (!Servidor || NPC.whoAmI > outra.whoAmI) return;   // quem fica é a de índice menor
        metade = 2;
        NPC.lifeMax += outra.lifeMax;
        NPC.life = Math.Min(NPC.lifeMax, NPC.life + outra.life);
        NPC.Center = (NPC.Center + outra.Center) / 2f;
        outra.active = false;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: outra.whoAmI);
        Caixa(3);
        Nomear();
        Mudar(Brotar);
        NPC.netUpdate = true;
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        // o corpo não sente: só as cabeças. As metades e a bola sentem tudo.
        if (Corpo) modifiers.FinalDamage *= 0.02f;
    }

    public override bool CheckDead()
    {
        if (Corpo && (PegarCabeca(Roxa, out _) || PegarCabeca(Rubra, out _))) { NPC.life = 1; return false; }
        return base.CheckDead();
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(14f);
        Caixa(nova);
        for (int k = 0; k < 2; k++) Chamar(ModContent.NPCType<ParasitaDaChaga>(), 5, Main.rand.NextFloat(MathHelper.TwoPi));
    }

    protected override void AoTransicionar(int t)
    {
        PisoVirtual(Alvo);
        NPC.velocity.X *= 0.9f;
        if (t == 1) Tocar("golpe3", 1.2f, -0.3f);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(12f);
            Anel(Boca(Roxa), 12, 7f, 28, SpRoxo(0), Roxo, 0f, 1.4f);
            Anel(Boca(Rubra), 12, 6f, 28, SpRubro(0), Rubro, MathHelper.Pi / 12f, 1.4f);
        }
        Poeira(DustID.Blood, 2, 6f, 1.8f);
    }

    protected override void AoMorrerAnim(int t)
    {
        PisoVirtual(Alvo);
        bool outra = OutraParte();
        if (t == 1)
        {
            // só as cabeças presas a este corpo: a outra parte da Chaga continua com a dela
            if (Corpo)
            {
                if (PegarCabeca(Roxa, out NPC a)) a.active = false;
                if (PegarCabeca(Rubra, out NPC b)) b.active = false;
            }
            if (!outra) LimparTipo(ModContent.NPCType<ParasitaDaChaga>());
        }
        Poeira(DustID.Blood, 4, 8f, 2f);
        if (EhMetade) Poeira(DustID.Shadowflame, 2, 6f, 1.6f);
        if (t % 18 == 0) { Tocar("dano", 0.9f, -0.4f); Tremor(6f); }
        if (EhMetade) NPC.alpha = Math.Min(255, t * 255 / Math.Max(1, DuracaoMorte));
        // a primeira metade a cair some sem saque: a luta só acaba quando não sobra nenhuma parte
        if (outra && t >= DuracaoMorte - 1 && Servidor)
        {
            if (!Main.dedServ) Vfx.Estouro(NPC.Center, CorTema, NPC.width * 0.6f, 30);
            NPC.active = false;
            if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
            return;
        }
        if (t == DuracaoMorte - 8) { Tremor(20f); Explosao(NPC.Center, 110f * Esc, 0); }
    }

    // aviso de golpe no chão: um borrifo de sangue e sombra (no lugar das linhas de aviso)
    void Marca(Vector2 chao, float largura)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < 4; i++)
        {
            int tipo = i % 2 == 0 ? DustID.Blood : DustID.Shadowflame;
            Dust d = Dust.NewDustDirect(new Vector2(chao.X - largura / 2f, chao.Y - 8f), (int)largura, 8, tipo, Main.rand.NextFloat(-1.5f, 1.5f), Main.rand.NextFloat(-6f, -2f), 0, default, 1.6f);
            d.noGravity = tipo == DustID.Shadowflame;
        }
    }

    // o toco do pescoço cortado sangra o resto da luta
    void Toco()
    {
        if (Main.dedServ || cortada < 0 || !Corpo) return;
        Vector2 p = PosCabeca(NPC, cortada);
        if (Main.GameUpdateCount % 3 == 0)
            Dust.NewDustDirect(p - new Vector2(10f), 20, 20, DustID.Blood, (NPC.spriteDirection == -1 ? 1f : -1f) * Main.rand.NextFloat(1f, 3f), Main.rand.NextFloat(-3f, 0f), 0, default, 1.5f);
    }

    void Chao() => PisoVirtual(Alvo);

    // ---- 0.7.5: poças grudentas (pisadas e coágulos) e as cores da Gangrena espalhadas pelo chão.
    // Cada poça vive só no cliente (desenho e efeito no jogador local); as posições saem de dados iguais em todos.
    const int PocaGrudenta = 0, GangrenaRoxa = 1, GangrenaRubra = 2;
    const float VelGangrena = 9f;
    struct Poca
    {
        public float X0, X1, Y, Max;
        public int Tipo, Dir;
        public uint Nasce, Fim;
    }
    readonly List<Poca> pocas = new();
    readonly List<(Vector2 pos, uint quando)> pendentes = new();
    bool pisou;
    static readonly int CoaguloF = ProjChefe.Gravidade | ProjChefe.Brilho | ProjChefe.Cor(8);

    // ruído fixo (igual no servidor e nos clientes) para espalhar os coágulos
    static float Ruido(int k)
    {
        uint h = (uint)k * 2654435761u;
        h ^= h >> 13;
        h *= 1274126177u;
        h ^= h >> 16;
        return (h & 0xFFFF) / 32767.5f - 1f;
    }

    void NovaPoca(Vector2 chao, float largura, int ticks, int tipo)
    {
        if (pocas.Count >= 16) pocas.RemoveAt(0);
        uint agora = Main.GameUpdateCount;
        pocas.Add(new Poca { X0 = chao.X - largura / 2f, X1 = chao.X + largura / 2f, Y = chao.Y, Tipo = tipo, Nasce = agora, Fim = agora + (uint)ticks });
    }

    void NovaGangrena(Vector2 de, int dir, float max, int tipo, int ticks)
    {
        if (pocas.Count >= 16) pocas.RemoveAt(0);
        uint agora = Main.GameUpdateCount;
        pocas.Add(new Poca { X0 = de.X, X1 = de.X, Y = de.Y, Max = max, Dir = dir, Tipo = tipo, Nasce = agora,
            Fim = agora + (uint)(max / VelGangrena) + (uint)ticks });
    }

    static (float a, float b) Extensao(Poca p, uint agora)
    {
        if (p.Tipo == PocaGrudenta) return (p.X0, p.X1);
        float ext = Math.Min(p.Max, (agora - p.Nasce) * VelGangrena);
        return p.Dir > 0 ? (p.X0, p.X0 + ext) : (p.X0 - ext, p.X0);
    }

    // todo tique: vence as poças, cria as dos coágulos que caíram e aplica o efeito no jogador local que pisa nelas
    void Pocas()
    {
        uint agora = Main.GameUpdateCount;
        for (int i = pendentes.Count - 1; i >= 0; i--)
        {
            var (pos, quando) = pendentes[i];
            if (agora >= quando)
            {
                NovaPoca(pos, 170f, 480, PocaGrudenta);
                if (!Main.dedServ)
                    for (int j = 0; j < 12; j++)
                        Dust.NewDustPerfect(pos + new Vector2(Main.rand.NextFloat(-60f, 60f), -6f), DustID.Blood,
                            new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-5f, -1f)), 0, default, 1.7f);
                pendentes.RemoveAt(i);
            }
            else if ((quando - agora) % 6 == 0) Marca(pos, 110f);
        }
        pocas.RemoveAll(p => agora > p.Fim);
        if (Main.dedServ) return;
        Player lp = Main.LocalPlayer;
        foreach (var p in pocas)
        {
            var (a, b) = Extensao(p, agora);
            if (Main.rand.NextBool(8))
            {
                float x = Main.rand.NextFloat(a, Math.Max(a + 1f, b));
                Dust.NewDustPerfect(new Vector2(x, p.Y - 4f), p.Tipo == GangrenaRoxa ? DustID.Shadowflame : DustID.Blood, new Vector2(0f, -1.2f), 0, default, 1.2f).noGravity = true;
            }
            if (lp.dead || lp.Center.X < a || lp.Center.X > b) continue;
            float dy = lp.Bottom.Y - p.Y;
            if (dy < -36f || dy > (p.Tipo == PocaGrudenta ? 20f : 140f)) continue;
            if (p.Tipo == PocaGrudenta) lp.AddBuff(ModContent.BuffType<SangueGrudento>(), 45);
            else if (p.Tipo == GangrenaRoxa)
            {
                lp.AddBuff(BuffID.Venom, 60);
                // o roxo drena: fiapos saem do jogador e voltam para a fera
                if (Main.rand.NextBool(3))
                    Vfx.Soltar(Vfx.PGlow, lp.Center, (NPC.Center - lp.Center).SafeNormalize(Vector2.Zero) * 9f, new Color(170, 90, 255), 26f, 30, 0f, 1f);
            }
            else lp.AddBuff(BuffID.Bleeding, 240);
        }
    }

    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        uint agora = Main.GameUpdateCount;
        foreach (var p in pocas)
        {
            var (a, b) = Extensao(p, agora);
            if (b - a < 2f) continue;
            float vida = Math.Min(1f, (agora - p.Nasce) / 10f) * Math.Min(1f, (p.Fim - agora) / 40f);
            Color fundo = p.Tipo == GangrenaRoxa ? new Color(70, 20, 120) : new Color(110, 0, 15);
            Color topo = p.Tipo == GangrenaRoxa ? new Color(170, 90, 255) : p.Tipo == GangrenaRubra ? new Color(240, 60, 76) : new Color(200, 20, 40);
            for (float x = a; x < b; x += 20f)
            {
                float x1 = Math.Min(b, x + 20f);
                float y = p.Y;
                if (p.Tipo != PocaGrudenta)
                {
                    float c = UtilV2.Chao(new Vector2(x + 10f, p.Y - 80f), 14);
                    if (Math.Abs(c - p.Y) < 200f) y = c;
                }
                // a poça afina nas pontas
                float borda = Math.Min(1f, Math.Min(x - a, b - x1) / 30f + 0.35f);
                ArteChefe.Linha(new Vector2(x, y - 4f * borda), new Vector2(x1, y - 4f * borda), fundo * (0.9f * vida), 9f * borda);
                ArteChefe.Linha(new Vector2(x, y - 7f * borda), new Vector2(x1, y - 7f * borda), topo * (0.8f * vida), 2.5f * borda);
                if (p.Tipo != PocaGrudenta && ((int)(x / 20f) & 1) == 0) Vfx.Glow(new Vector2(x + 10f, y - 6f), topo, 26f, 0.25f * vida);
            }
        }
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        if (Corpo && Aux == 0 && Servidor)
        {
            // as duas cabeças levam 68% da vida; o resto fica para as metades da fase 3
            Aux = 1;
            NPC.lifeMax = Math.Max(2, (int)(NPC.lifeMax * ParteCabecas));
            NPC.life = NPC.lifeMax;
            ChamarCabecas();
            NPC.netUpdate = true;
        }
        SomarCabecas();
        Toco();
        Pocas();
        if (Estado == Morrendo) return;
        int dir = alvo.Center.X > NPC.Center.X ? 1 : -1;
        bool noChao = NoPiso;
        float dist = Math.Abs(alvo.Center.X - NPC.Center.X);
        bool furiaRoxa = Furiosa(Roxa) || Sobrou == Roxa, furiaRubra = Furiosa(Rubra) || Sobrou == Rubra;
        Color luz = CorTema;
        Lighting.AddLight(NPC.Center, luz.R / 360f, luz.G / 360f, luz.B / 360f);

        // as duas metades se procuram e se juntam na bola inteira
        NPC par = default;
        bool temPar = EhMetade && Par(out par);
        if (temPar && Estado != Brotar && Vector2.Distance(par.Center, NPC.Center) < NPC.width * 0.6f + 90f)
        {
            Juntar(par);
            return;
        }

        if (Servidor && Estado == Andar && t > 40 && Vector2.Distance(alvo.Center, NPC.Center) > 1800f)
        {
            NPC.localAI[2] = 9;
            Mudar(Bola ? Rolar : Salto, 6);
            return;
        }

        switch ((int)Estado)
        {
            case Andar:
            {
                Chao();
                // a metade que tem par anda na direção da outra; as outras, na do jogador
                float ax = temPar ? par.Center.X : alvo.Center.X;
                int rumo = ax > NPC.Center.X ? 1 : -1;
                float vel = (Fase == 1 ? 3.6f : Fase == 2 ? 4.4f : 5.4f) * R;
                if (Sobrou == Roxa || metade == Roxa) vel *= 1.35f;
                if (Sobrou == Rubra || metade == Rubra) vel *= 0.85f;
                if (!temPar && dist < NPC.width * 0.3f) vel *= 0.25f;
                NPC.direction = rumo;
                NPC.spriteDirection = -dir;
                if (EhMetade)
                {
                    // meia bola não anda: pula. A roxa dá pulinhos rápidos, a rubra pulos pesados.
                    if (noChao)
                    {
                        NPC.velocity.X *= 0.8f;
                        int cad = metade == Roxa ? 26 : 40;
                        if (t % cad == cad - 1)
                        {
                            NPC.velocity = new Vector2(rumo * vel * (metade == Roxa ? 1.9f : 1.6f), metade == Roxa ? -8f : -11f);
                            if (metade == Rubra) { Tremor(4f); Poeira(DustID.Blood, 10, 4f, 1.5f); }
                        }
                    }
                }
                else NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, rumo * vel, 0.06f);
                int espera = Fase == 1 ? 66 : Fase == 2 ? 50 : 36;
                if (Sobrou == Roxa || metade == Roxa) espera = espera * 7 / 10;
                if (temPar) espera += 40;   // indo encontrar a outra, ataca menos
                if (Servidor && noChao && t > espera / R)
                {
                    bool longe = dist > NPC.width * 0.5f + 480f;
                    NPC.localAI[2] = 0;
                    int g;
                    if (EhMetade) g = metade == Roxa ? Sortear(Mordida, Enxame, Cuspe, Mordida) : Sortear(Pisoteio, Coagulos, Cuspe, Pisoteio);
                    else if (Bola) g = Sortear(Rolar, Gangrena, Tesoura, Rolar);
                    else if (Sobrou == Roxa) g = Sortear(Mordida, Enxame, Mordida, Cuspe, Gangrena, Enxame);
                    else if (Sobrou == Rubra) g = Sortear(Pisoteio, Coagulos, Cuspe, Gangrena, Pisoteio, Coagulos);
                    else g = Fase switch
                    {
                        1 => longe ? Sortear(Pisoteio, Cuspe, Mordida) : Sortear(Mordida, Pisoteio, Cuspe),
                        _ => longe ? Sortear(Cuspe, Tesoura, Pisoteio, Gangrena) : Sortear(Mordida, Tesoura, Cuspe, Gangrena),
                    };
                    Mudar(g);
                }
                break;
            }
            case Irritada:
            {
                // a cabeça que sobrou se irrita: ruge, treme, o toco jorra sangue e uma onda da cor dela estoura em volta
                Chao();
                NPC.velocity.X *= 0.8f;
                int lado = Sobrou < 0 ? Rubra : Sobrou;
                if (t == 1)
                {
                    Falar(cortada == Roxa ? "ChagaCortaRoxa" : "ChagaCortaRubra");
                    Tocar("golpe3", 1.3f, lado == Roxa ? 0.2f : -0.5f);
                    if (!Main.dedServ) Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                    Tremor(16f);
                    if (!Main.dedServ)
                    {
                        Vector2 p = PosCabeca(NPC, cortada < 0 ? 1 - lado : cortada);
                        for (int i = 0; i < 60; i++)
                            Dust.NewDustDirect(p - new Vector2(20f), 40, 40, DustID.Blood, Main.rand.NextFloat(-7f, 7f), Main.rand.NextFloat(-9f, 2f), 0, default, 2f);
                        Vfx.Estouro(p, new Color(240, 60, 76), 90f * Esc * 0.3f, 24);
                    }
                }
                if (t % 5 == 0 && !Main.dedServ)
                {
                    Vector2 b = Boca(lado);
                    Vfx.Soltar(Vfx.PGlow, b, Main.rand.NextVector2Circular(3f, 3f), CorTema, 80f, 18);
                    Dust.NewDustDirect(b - new Vector2(16f), 32, 32, lado == Roxa ? DustID.Shadowflame : DustID.Blood, 0f, -3f, 0, default, 1.6f).noGravity = true;
                }
                if (t % 10 == 0) Tremor(3f);
                if (t == 44)
                {
                    Tremor(10f);
                    Anel(Boca(lado), 18, 7f * R, 30, Sp(lado, 0), Flags(lado), Main.rand.NextFloat(), 1.4f);
                    Vfx.Choque(NPC.Center, CorTema, 320f * EscalaFeixe, 24);
                }
                if (t > 90) Mudar(Andar);
                break;
            }
            case Brotar:
            {
                // a metade acabou de nascer (ou a bola acabou de se juntar): treme, espirra carne e não leva dano um instante
                Chao();
                NPC.velocity.X *= 0.9f;
                NPC.dontTakeDamage = t < 30;
                if (t == 1)
                {
                    if (Bola) Falar("ChagaJunta");
                    else if (!nasceuCortada) Falar((Par(out _) ? "ChagaChama" : "ChagaSozinha") + (metade == Roxa ? "Roxa" : "Rubra"));
                    Tocar("golpe3", 1.2f, Bola ? -0.4f : metade == Roxa ? 0.3f : -0.2f);
                    Tremor(Bola ? 20f : 12f);
                    if (!Main.dedServ)
                    {
                        Vfx.Estouro(NPC.Center, new Color(170, 90, 255), NPC.width * 0.6f, 26);
                        Vfx.Estouro(NPC.Center, new Color(240, 60, 76), NPC.width * 0.5f, 26);
                        for (int i = 0; i < 50; i++)
                            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, i % 2 == 0 ? DustID.Blood : DustID.Shadowflame, Main.rand.NextFloat(-8f, 8f), Main.rand.NextFloat(-9f, 1f), 0, default, 2f);
                    }
                    if (Bola)
                        for (int i = 0; i < 24; i++)
                            Atirar(NPC.Center, (MathHelper.TwoPi * i / 24f).ToRotationVector2() * 7f * R, 30, i % 3 == 0 ? SpMisto(i) : i % 3 == 1 ? SpRoxo(i) : SpRubro(i),
                                i % 3 == 0 ? Misto : i % 3 == 1 ? Roxo : Rubro, 1.4f);
                }
                if (t > 50) { NPC.dontTakeDamage = false; Mudar(Andar); }
                break;
            }
            case Mordida:
            {
                // bote: avança rasteiro e fecha os dentes em arco; quem está perto fica com a Chaga Aberta.
                // A roxa sozinha (ou a metade roxa) dá mais botes e mais rápidos.
                Chao();
                bool feroz = Sobrou == Roxa || metade == Roxa;
                int ciclo = (int)((feroz ? 36 : 48) / R);
                int k = t % ciclo;
                if (k == 1)
                {
                    NPC.velocity.X *= 0.2f;
                    NPC.spriteDirection = -dir;
                    NPC.localAI[0] = dir;
                    Tocar("golpe1", 1f, feroz ? 0.2f : -0.1f);
                    NPC.netUpdate = true;
                }
                else if (k < 14) { if (k % 3 == 0) Marca(new Vector2(NPC.Center.X + dir * (NPC.width * 0.5f + 160f), NPC.Bottom.Y), 120f); }
                else if (k == 14)
                {
                    NPC.velocity.X = NPC.localAI[0] * (22f + Fase * 2f + (feroz ? 4f : 0f)) * R;
                    NPC.velocity.Y = EhMetade ? -7f : -4f;
                }
                else if (k == 22)
                {
                    float ang = NPC.localAI[0] > 0 ? 0f : MathHelper.Pi;
                    if (Tem(Rubra)) Corte(Boca(Rubra), NPC.width * 0.3f + 260f, ang, CorRubra, 1, -1, 40);
                    if (Tem(Roxa)) Corte(Boca(Roxa), NPC.width * 0.3f + 260f, ang, CorRoxa, -1, -1, 40);
                    Debuff(ModContent.BuffType<ChagaAberta>(), 300, NPC.width * 0.5f + 240f);
                    Tremor(6f);
                }
                else if (k > 28) NPC.velocity.X *= 0.82f;
                int botes = feroz ? 4 : Fase == 1 ? 2 : 3;
                if (t >= ciclo * botes) Mudar(Andar);
                break;
            }
            case Salto:
            {
                // salta sobre o jogador e esmaga: onda no chão e espinhos de carne dos dois lados.
                // A rubra sozinha (ou a metade rubra) salta mais vezes e o chão jorra sangue no pouso.
                bool pesada = Sobrou == Rubra || metade == Rubra;
                if (t < 16)
                {
                    Chao();
                    NPC.velocity.X *= 0.8f;
                    NPC.spriteDirection = -dir;
                    if (t % 3 == 0) Marca(new Vector2(alvo.Center.X, UtilV2.Chao(alvo.Center - new Vector2(0, 40f))), 160f);
                }
                else if (t == 16)
                {
                    float dx = alvo.Center.X + alvo.velocity.X * 20f - NPC.Center.X;
                    NPC.velocity = new Vector2(MathHelper.Clamp(dx / 48f, -24f, 24f), pesada ? -21f : -19f);
                    Tocar("golpe2", 1f, -0.3f);
                    NPC.netUpdate = true;
                }
                else
                {
                    bool pousou = PisoVirtual(alvo);
                    if (t > 22 && pousou)
                    {
                        Tocar("golpe1", 1.2f, -0.4f);
                        Tremor(pesada ? 22f : 18f);
                        NPC.velocity.X = 0f;
                        Explosao(NPC.Bottom - new Vector2(0f, 50f), NPC.width * 0.6f, 46);
                        Onda(NPC.Bottom - new Vector2(0f, 20f), 6.5f, 24, CorMista, 32);
                        int n = EhMetade ? 3 : Fase == 1 ? 4 : 6;
                        for (int c = 1; c <= n; c++)
                            for (int s = -1; s <= 1; s += 2)
                                Coluna(NPC.Center.X + s * (NPC.width * 0.45f + c * 105f), NPC.Bottom.Y, 340f, 6 + c * 5, Tem(Rubra) && (s > 0 || !Tem(Roxa)) ? CorRubra : CorRoxa, 36);
                        if (pesada)
                            for (int i = 0; i < 8; i++)
                                Atirar(NPC.Top, new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-13f, -8f)), 30, SpRubro(i), Sangue, 1.5f);
                        NPC.localAI[2]++;
                        int saltos = pesada ? 3 : Fase == 1 ? 1 : 2;
                        if (NPC.localAI[2] >= saltos) Mudar(Andar);
                        else Mudar(Salto, 6);
                    }
                    else if (t > 200) Mudar(Andar);
                }
                break;
            }
            case Cuspe:
            {
                // a cabeça roxa cospe espíritos que perseguem; a rubra cospe sangue em arco que chove onde o jogador vai estar
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t == 1) { NPC.spriteDirection = -dir; Tocar("golpe2", 0.9f, 0.2f); }
                int cadRoxa = furiaRoxa ? 9 : 14, cadRubra = furiaRubra ? 8 : 12;
                if (t >= 14 && t < 86)
                {
                    if (Tem(Roxa) && t % cadRoxa == 0)
                        Leque(Boca(Roxa), alvo.Center, furiaRoxa ? 4 : 3, 0.7f, 8f * R, 30, SpRoxo(t), Roxo | ProjChefe.Teleguiado, 1.4f);
                    if (Tem(Rubra) && t % cadRubra == 0)
                    {
                        Vector2 b = Boca(Rubra);
                        Vector2 para = alvo.Center + alvo.velocity * 26f + new Vector2(Main.rand.NextFloat(-120f, 120f), 0f);
                        Atirar(b, Arco(b, para, 46f), 30, SpRubro(t), Sangue, 1.6f);
                        if (furiaRubra) Atirar(b, Arco(b, para + new Vector2(dir * 180f, 0f), 56f), 30, SpRubro(t + 1), Sangue, 1.4f);
                    }
                    // com as duas cabeças, os jatos se cruzam no meio e viram o misto dos dois
                    if (Tem(Roxa) && Tem(Rubra) && !EhMetade && t % 24 == 0)
                        Atirar((Boca(Roxa) + Boca(Rubra)) / 2f, (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 9f * R, 30, SpMisto(t), Misto, 1.5f);
                }
                if (t > 100) Mudar(Andar);
                break;
            }
            case Tesoura:
            {
                // as duas bocas soltam uma fileira de bolas cada uma, que varrem e se fecham como tesoura sobre o jogador;
                // onde as lâminas se cruzam estoura o misto das duas cores
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t == 1) { NPC.spriteDirection = -dir; Aux = 1; }
                for (int corte = 0; corte < 2; corte++)
                {
                    int ini = corte == 0 ? 10 : 80;
                    if (t == ini)
                    {
                        Tocar("golpe3", 1f, corte * 0.2f);
                        NPC.localAI[0] = (alvo.Center - NPC.Center).ToRotation();
                        NPC.netUpdate = true;
                    }
                    if (t >= ini && t < ini + 36 && (t - ini) % 3 == 0)
                    {
                        float abre = (corte == 0 ? 0.75f : 0.6f) * (1f - (t - ini) / 36f);
                        float mira = NPC.localAI[0];
                        Atirar(Boca(Roxa), (mira - abre).ToRotationVector2() * 10f * R, 30, SpRoxo(t), Roxo, 1.3f);
                        Atirar(Boca(Rubra), (mira + abre).ToRotationVector2() * 10f * R, 30, SpRubro(t), Rubro, 1.3f);
                    }
                    if (t == ini + 36)
                    {
                        Tremor(6f);
                        Anel(alvo.Center + (NPC.Center - alvo.Center).SafeNormalize(Vector2.UnitX) * 260f, 10, 5f * R, 28, SpMisto(t), Misto, t * 0.1f, 1.3f);
                    }
                }
                if (t > 150) Mudar(Andar);
                break;
            }
            case Chuva:
            {
                // chuva de sangue e de espíritos em faixas alternadas (só da cor que sobrou, se uma cabeça foi cortada)
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t == 1) { NPC.spriteDirection = -dir; Tocar("golpe3", 1.1f, -0.2f); Tremor(8f); }
                if (t >= 16 && t < 120 && t % 4 == 0)
                {
                    bool roxo = Tem(Roxa) && (!Tem(Rubra) || t / 30 % 2 == 0);
                    bool misto = Tem(Roxa) && Tem(Rubra) && t % 20 == 0;
                    float x = alvo.Center.X + Main.rand.NextFloat(-900f, 900f);
                    Atirar(new Vector2(x, alvo.Center.Y - 720f), new Vector2(Main.rand.NextFloat(-1.5f, 1.5f), 8f * R), 28,
                        misto ? SpMisto(t) : roxo ? SpRoxo(t) : SpRubro(t), (misto ? Misto : roxo ? Roxo : Rubro) | ProjChefe.Acelera, 1.4f);
                }
                // no lugar dos raios: espinhos de carne brotam embaixo do jogador
                if (t == 60 || t == 100)
                    for (int c = -1; c <= 1; c++)
                        Coluna(alvo.Center.X + alvo.velocity.X * 18f + c * 90f, alvo.Bottom.Y, 320f, 22 + Math.Abs(c) * 6, c == 0 ? CorMista : t == 60 ? CorRoxa : CorRubra, 38);
                if (t > 134) Mudar(Andar);
                break;
            }
            case Geiser:
            {
                // a rubra: o chão jorra sangue embaixo do jogador, gêiser atrás de gêiser, e a boca cospe sangue em arco
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t == 1) { NPC.spriteDirection = -dir; Tocar("golpe3", 1f, -0.4f); }
                int n = EhMetade ? 4 : 6;
                if (t >= 16 && (t - 16) % 18 == 0 && (t - 16) / 18 < n)
                {
                    float x = alvo.Center.X + alvo.velocity.X * 14f;
                    Coluna(x, alvo.Bottom.Y, 380f, 20, CorRubra, 40);
                    Marca(new Vector2(x, alvo.Bottom.Y), 90f);
                    Tremor(4f);
                    Vector2 b = Boca(Rubra);
                    Atirar(b, Arco(b, alvo.Center + new Vector2(Main.rand.NextFloat(-200f, 200f), 0f), 44f), 30, SpRubro(t), Sangue, 1.5f);
                }
                if (t > 30 + n * 18) Mudar(Andar);
                break;
            }
            case Enxame:
            {
                // a roxa: um enxame de espíritos sai em espiral da boca e vai atrás do jogador
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t == 1) { NPC.spriteDirection = -dir; Tocar("golpe2", 1f, 0.4f); NPC.localAI[0] = Main.rand.NextFloat(MathHelper.TwoPi); NPC.netUpdate = true; }
                if (t >= 14 && t < 84 && t % 5 == 0)
                {
                    float a = NPC.localAI[0] + t * 0.45f;
                    Atirar(Boca(Roxa), a.ToRotationVector2() * 6.5f * R, 28, SpRoxo(t), Roxo | ProjChefe.Teleguiado, 1.3f);
                    if (t % 15 == 0) Atirar(Boca(Roxa), (a + MathHelper.Pi).ToRotationVector2() * 6.5f * R, 28, SpMisto(t), Misto | ProjChefe.Teleguiado, 1.3f);
                }
                if (t > 100) Mudar(Andar);
                break;
            }
            case Pisoteio:
            {
                // a rubra pesada avança pisando: pulinhos curtos e pesados na direção do jogador, e cada pisada abre uma poça
                // de sangue que gruda os pés (Sangue Grudento) e fica no chão por um bom tempo
                int ciclo = (int)(32 / R);
                int k = t % ciclo, i = t / ciclo;
                int pisadas = EhMetade ? 3 : Fase == 1 ? 4 : 5;
                bool pousou = PisoVirtual(alvo);
                if (k == 1 && i < pisadas)
                {
                    NPC.direction = dir;
                    NPC.spriteDirection = -dir;
                    NPC.velocity = new Vector2(dir * (7f + Fase) * R, -7.5f);
                    pisou = false;
                    Tocar("golpe2", 0.9f, -0.4f);
                    NPC.netUpdate = true;
                }
                else if (k > 6 && pousou && !pisou && i < pisadas)
                {
                    pisou = true;
                    NPC.velocity.X = 0f;
                    Tocar("golpe1", 1.1f, -0.5f);
                    Tremor(12f);
                    Vector2 pe = new(NPC.Center.X + Face * NPC.width * 0.28f, NPC.Bottom.Y);
                    float chao = UtilV2.Chao(pe - new Vector2(0f, 60f), 10);
                    if (Math.Abs(chao - pe.Y) < 140f) pe.Y = chao;
                    Explosao(pe - new Vector2(0f, 30f), 90f, 36);
                    NovaPoca(pe, 210f, 480, PocaGrudenta);
                    if (!Main.dedServ)
                        for (int j = 0; j < 18; j++)
                            Dust.NewDustPerfect(pe + new Vector2(Main.rand.NextFloat(-90f, 90f), -6f), DustID.Blood,
                                new Vector2(Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-7f, -2f)), 0, default, 1.8f);
                    if (Fase >= 2)
                        for (int j = 0; j < 3; j++)
                            Atirar(pe - new Vector2(0f, 20f), new Vector2((j - 1) * 4f, -Main.rand.NextFloat(8f, 11f)), 28, SpRubro(j), Sangue, 1.4f);
                }
                if (t >= ciclo * pisadas + 10) Mudar(Andar);
                break;
            }
            case Gangrena:
            {
                // Gangrena: ela crava as patas e as duas cores se espalham pelo chão a partir dela, uma para cada lado (ou a cor
                // que sobrou, para os dois); quem pisa no roxo é drenado (veneno), no rubro sangra. Três ondas, cada uma mais
                // longa, e na ponta de cada uma brota um espinho quando a cor chega.
                Chao();
                NPC.velocity.X *= 0.8f;
                if (t == 1) { NPC.spriteDirection = -dir; Tocar("golpe3", 1.2f, -0.5f); Tremor(12f); }
                bool rx = Tem(Roxa) || Bola, ru = Tem(Rubra) || Bola;
                for (int onda = 0; onda < 3; onda++)
                {
                    int ini = 16 + onda * 40;
                    if (t == ini)
                    {
                        Tremor(8f);
                        Tocar("golpe2", 0.9f, -0.3f + onda * 0.15f);
                        int ladoRoxo = onda % 2 == 0 ? -dir : dir;
                        float max = 420f + onda * 220f;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            int tipo = rx && ru ? (s == ladoRoxo ? GangrenaRoxa : GangrenaRubra) : rx ? GangrenaRoxa : GangrenaRubra;
                            Vector2 de = new(NPC.Center.X + s * NPC.width * 0.35f, NPC.Bottom.Y);
                            NovaGangrena(de, s, max, tipo, 260);
                            Coluna(de.X + s * max, de.Y, 300f, (int)(max / VelGangrena), tipo == GangrenaRoxa ? CorRoxa : CorRubra, 34);
                        }
                    }
                }
                if (t % 50 == 25) Debuff(ModContent.BuffType<ChagaAberta>(), 160, NPC.width * 0.5f + 200f);
                if (t > 16 + 3 * 40 + 40) Mudar(Andar);
                break;
            }
            case Coagulos:
            {
                // coágulos: a boca rubra cospe coágulos grossos em arco alto que caem em volta do jogador; onde cada um bate vira
                // uma poça grudenta. O ponto de queda borbulha antes.
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t == 1) { NPC.spriteDirection = -dir; Tocar("golpe3", 1f, -0.4f); }
                int n = EhMetade ? 4 : 6;
                if (t >= 16 && (t - 16) % 16 == 0 && (t - 16) / 16 < n)
                {
                    Vector2 b = Tem(Rubra) || Bola ? Boca(Rubra) : NPC.Top;
                    Tocar("golpe2", 0.8f, -0.5f);
                    Tremor(4f);
                    for (int j = 0; j < 2; j++)
                    {
                        float x = alvo.Center.X + alvo.velocity.X * 20f + Ruido(t * 13 + j * 101 + NPC.whoAmI * 7) * 240f;
                        float chao = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 80f), 30);
                        float tempo = 44f + j * 8f;
                        Atirar(b, Arco(b, new Vector2(x, chao - 18f), tempo), 30, SpRubro(t + j), CoaguloF, 2f);
                        pendentes.Add((new Vector2(x, chao), Main.GameUpdateCount + (uint)tempo));
                    }
                }
                if (t > 30 + n * 16 + 40) Mudar(Andar);
                break;
            }
            case Rolar:
            {
                // a bola inteira rola pelo chão três vezes, sem sair dele: a tela treme a cada volta e fica um rastro
                // rubro e roxo, com espinhos das duas cores brotando por onde ela passa
                int ciclo = (int)(70 / R);
                int k = t % ciclo;
                PisoVirtual(alvo);
                if (k == 1)
                {
                    NPC.velocity.X *= 0.3f;
                    NPC.localAI[0] = dir;
                    NPC.spriteDirection = -dir;
                    Tocar("golpe1", 1f, 0.2f);
                    NPC.netUpdate = true;
                }
                else if (k < 18) { if (k % 3 == 0) Marca(new Vector2(NPC.Center.X + dir * (NPC.width * 0.5f + 200f), NPC.Bottom.Y), 160f); }
                else if (k < 56)
                {
                    NPC.velocity.X = NPC.localAI[0] * 27f * R;
                    NPC.rotation += NPC.localAI[0] * 0.3f;
                    if (k % 6 == 0) Tremor(4f);
                    if (k % 5 == 0) Coluna(NPC.Center.X - NPC.localAI[0] * NPC.width * 0.3f, NPC.Bottom.Y, 260f, 14, k % 10 == 0 ? CorRubra : CorRoxa, 34);
                    if (!Main.dedServ)
                        for (int i = 0; i < 2; i++)
                        {
                            Color c = (k + i) % 2 == 0 ? new Color(240, 60, 76) : new Color(170, 90, 255);
                            Vector2 p = new(NPC.Center.X - NPC.localAI[0] * NPC.width * 0.4f, NPC.Bottom.Y - Main.rand.NextFloat(10f, NPC.height * 0.6f));
                            Vfx.Soltar(Vfx.PGlow, p, new Vector2(-NPC.localAI[0] * 2f, Main.rand.NextFloat(-1f, 0f)), c, 70f, 34, -0.5f, 0.95f);
                            Dust.NewDustDirect(new Vector2(p.X - 20f, NPC.Bottom.Y - 12f), 40, 10, (k + i) % 2 == 0 ? DustID.Blood : DustID.Shadowflame,
                                -NPC.localAI[0] * 3f, -2f, 0, default, 1.6f).noGravity = (k + i) % 2 == 1;
                        }
                }
                else
                {
                    NPC.velocity.X *= 0.85f;
                    NPC.rotation *= 0.8f;
                }
                if (t >= ciclo * (NPC.localAI[2] >= 9 ? 1 : 3)) { NPC.rotation = 0f; Mudar(Andar); }
                break;
            }
            case Rugido:
            {
                // ruge: anéis alternados das duas cores com brechas e dois braços de bolas girando em volta dela
                Chao();
                NPC.velocity.X *= 0.8f;
                if (t == 1)
                {
                    Tocar("golpe3", 1.3f, -0.4f);
                    Tremor(16f);
                    NPC.localAI[0] = Main.rand.NextFloat(MathHelper.TwoPi);
                    NPC.localAI[1] = Main.rand.NextBool() ? 1f : -1f;
                    NPC.netUpdate = true;
                }
                if (t >= 16 && t < 146 && t % 4 == 0)
                {
                    float a = NPC.localAI[0] + NPC.localAI[1] * t * 0.05f * R;
                    Atirar(NPC.Center, a.ToRotationVector2() * 7.5f * R, 30, SpRoxo(t), Roxo, 1.3f);
                    Atirar(NPC.Center, (a + MathHelper.Pi).ToRotationVector2() * 7.5f * R, 30, SpRubro(t), Rubro, 1.3f);
                }
                if (t >= 30 && t < 170 && t % 22 == 0)
                {
                    int k = t / 22;
                    Tocar("golpe2", 0.8f, k * 0.05f);
                    int n = 22;
                    for (int i = 0; i < n; i++)
                        if (i % 6 != k % 6)
                        {
                            int tipo = k % 3;   // roxo, rubro, misto
                            Atirar(NPC.Center, (k * 0.19f + MathHelper.TwoPi * i / n).ToRotationVector2() * (6f + k % 3) * R, 30,
                                tipo == 0 ? SpRoxo(i) : tipo == 1 ? SpRubro(i) : SpMisto(i), tipo == 0 ? Roxo : tipo == 1 ? Rubro : Misto, 1.4f);
                        }
                }
                if (t % 50 == 25) Debuff(ModContent.BuffType<ChagaAberta>(), 200, NPC.width * 0.5f + 260f);
                if (t > 190) Mudar(Andar);
                break;
            }
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaChaga>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Chaga(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(ChagaBifronte));
}

// Cabeça da Chaga: alvo preso no desenho do corpo. Quando a vida dela acaba, ela é cortada: avisa o corpo, que solta a
// metade dela na fase 3 (ou vira a própria metade, se era a última cabeça). ai[0] = Chaga, ai[1] = lado (0 roxa, 1 rubra).
public class CabecaDaChaga : ModNPC
{
    public override string Texture => ArteChefe.Vazio;
    static readonly Color[] Cores = { new(190, 110, 255), new(255, 90, 110) };
    int Lado => Math.Clamp((int)NPC.ai[1], 0, 1);

    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = NPC.height = (int)(30 * ChagaBifronte.Esc);
        NPC.lifeMax = 32000;
        NPC.damage = 0;
        NPC.defense = 40;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit9;
        NPC.DeathSound = SoundID.NPCDeath12;
        NPC.aiStyle = -1;
        NPC.dontCountMe = true;
        NPC.npcSlots = 0f;
        NPC.value = 0;
        NPC.lavaImmune = true;
    }

    bool Pegar(out NPC c)
    {
        c = default;
        int i = (int)NPC.ai[0];
        if (i < 0 || i >= Main.maxNPCs) return false;
        c = Main.npc[i];
        return c.active && c.type == ModContent.NPCType<ChagaBifronte>();
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

    public override void AI()
    {
        if (!Pegar(out NPC c)) { NPC.active = false; return; }
        // metade da vida do corpo para cada cabeça (o corpo já ficou com a parte das cabeças), com a dificuldade aplicada
        if (NPC.localAI[1] == 0f)
        {
            NPC.localAI[1] = 1f;
            NPC.lifeMax = Math.Max(10, c.lifeMax / 2);
            NPC.life = NPC.lifeMax;
            NPC.defense = c.defense;
        }
        NPC.Center = ChagaBifronte.PosCabeca(c, Lado);
        NPC.velocity = Vector2.Zero;
        NPC.dontTakeDamage = c.dontTakeDamage;
        NPC.ai[2]++;
        // sozinha no corpo, ela está irritada: brilha mais e solta faíscas da cor dela
        irritada = c.ModNPC is ChagaBifronte cb && cb.Irritou;
        if (irritada && !Main.dedServ && Main.rand.NextBool(4))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, Lado == 0 ? DustID.Shadowflame : DustID.Blood, 0f, -2.5f, 0, default, 1.5f).noGravity = Lado == 0;
        Color cor = Cores[Lado];
        Lighting.AddLight(NPC.Center, cor.R / 300f, cor.G / 300f, cor.B / 300f);
    }

    bool irritada;

    public override void OnKill()
    {
        // cortada: o corpo decide o que vira
        if (Pegar(out NPC c) && c.ModNPC is ChagaBifronte cb) cb.Cortar(Lado);
    }

    public override void HitEffect(NPC.HitInfo hit) => Respingos(hit.HitDirection, NPC.life <= 0 ? 40 : 4);

    void Respingos(int lado, int n)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < n; i++)
        {
            Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, Lado == 0 && i % 3 != 0 ? DustID.Shadowflame : DustID.Blood,
                lado * Main.rand.NextFloat(1f, 5f), Main.rand.NextFloat(-5f, 1f), 0, default, n > 10 ? 2f : 1.4f);
            d.noGravity = Lado == 0 && i % 3 != 0;
        }
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        // brilho da cor da cabeça para o jogador saber onde bater; irritada, pulsa mais forte e mais rápido
        float pulso = irritada ? 0.8f + 0.35f * (float)Math.Sin(NPC.ai[2] * 0.3f) : 0.6f + 0.25f * (float)Math.Sin(NPC.ai[2] * 0.12f);
        UtilV2.Brilho(NPC.Center, (irritada ? 26f : 20f) * ChagaBifronte.Esc, Cores[Lado] * (0.45f * pulso));
        return false;
    }
}

// Parasita da Chaga: voa em volta do jogador e dá o bote; a mordida abre a Chaga.
public class ParasitaDaChaga : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/ChagaBifronte/ChagaBifronteLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<ChagaBifronte>();
    protected override int Poeira => DustID.Blood;
    protected override float EscalaArte => Porte.Lacaio(ChagaBifronte.Esc);

    public override void SetDefaults()
    {
        NPC.width = 56; NPC.height = 42;
        NPC.lifeMax = 1300; NPC.damage = 66; NPC.defense = 22;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.35f;
        NPC.HitSound = SoundID.NPCHit9; NPC.DeathSound = SoundID.NPCDeath12;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        int k = (int)(NPC.ai[2] + NPC.ai[1] * 20) % 150;
        if (k < 110)
        {
            float ang = NPC.ai[1] + NPC.ai[2] * 0.02f;
            Vector2 quer = p.Center + ang.ToRotationVector2() * 300f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.06f, 0.12f);
        }
        else if (k == 110)
        {
            Atacando = true;
            quadroAtaque = 0;
            NPC.velocity = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * 15f * Escala.Ritmo;
        }
        NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {
        target.AddBuff(ModContent.BuffType<ChagaAberta>(), 240);
    }
}
