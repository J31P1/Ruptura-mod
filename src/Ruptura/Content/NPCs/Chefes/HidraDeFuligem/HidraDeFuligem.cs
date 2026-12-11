using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaHidraDeFuligem;

namespace Ruptura.Content.NPCs.Chefes.HidraDeFuligem;

// Hidra de Fuligem (chefe 7): na Cicatriz Celeste, depois de um mecânico. Três cabeças (raio, gelo e fogo) com vida própria.
// Enquanto elas vivem, o corpo leva menos dano. Cortar uma muda os ataques das outras: sem a de gelo o fogo vira fuligem preta,
// sem a de fogo o gelo para no ar e se fecha, sem a de raio as outras aceleram. Cada cabeça cortada solta dois filhotes.
// Fase 2: as cabeças crescem de novo e a de raio volta como cabeça de fuligem. Fase 3: uma cabeça só, tempestade de fuligem
// e um sopro que varre a arena de cima a baixo.
// 0.7.5 (golpes só dela): o lança-chamas virou bolas de magma que estouram em erupção onde caem; o salto virou a Chaminé
// (nuvens de fuligem que tapam a visão, com as cabeças atacando de dentro); os lasers das bocas viraram a Reação (orbes de
// fogo, gelo e raio que se cruzam e reagem: vapor, cristais condutores, plasma); a mordida do corpo virou o rabo que varre
// quem está atrás; a varredura de laser virou o sopro de fuligem que cega; os três anéis viraram a Fornalha. A gaiola e a
// fileira de raios saíram; os raios que perseguem ficaram. O salto ainda serve para alcançar o jogador quando ele foge longe.
[AutoloadBossHead]
public class HidraDeFuligem : ChefeV4
{
    const int Andar = 0, Sopro = 1, Gelo = 2, Raios = 3, Coro = 4, Salto = 5, Mordida = 6, Fumaca = 7, Tempestade = 8, Varredura = 9,
        Tranca = 10, Nova = 11, Magma = 12, Chamine = 13, Reacao = 14, Rabo = 15, SoproFuligem = 16, Fornalha = 17;
    public const int ERaio = 0, EGelo = 1, EFogo = 2, EFuligem = 3, EFinal = 4;
    public const float Esc = Porte.Hidra;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaHidraDeFuligem.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.66f, 0.33f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 42000;
    protected override int DanoBase => 80;
    protected override int DefesaBase => 34;
    protected override string NomeTrilha => "chefe07_hidra";
    protected override int MusicaReserva => MusicID.Boss2;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/HidraDeFuligem/HidraDeFuligem_Fundo";
    public override Color CorTema => new(255, 120, 60);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraCeleste>();
    protected override int PoeiraTema => DustID.Torch;
    protected override bool VoaSempre => false;
    protected override float EscalaArte => Esc;
    protected override float Rastro => Estado == Mordida ? 0.7f : Estado == Salto ? 0.35f : 0f;
    protected override Vector2 Desvio => DesvioDe(NPC);
    protected override float EscalaTiro => Porte.Tiro(Esc);
    protected override float NucleoContato => 0.8f;
    protected override bool PisaNoAr => true;
    protected override bool GolpeDeCorpo => Estado == Salto && Timer > 16 || Estado == Mordida && NoBote;
    bool NoBote { get { int k = (int)Timer % Math.Max(1, (int)(46 / R)); return k > 15 && k < 36; } }
    int vivasAntes = 3;

    // ---- medidas tiradas da folha, em pixels da arte a partir do centro do quadro, com a Hidra virada para a direita
    // tronco (a caixa de acerto do corpo): centro em x, largura e altura; os pés ficam na base da caixa
    static (float cx, float l, float a) Tronco(int fase) => fase == 1 ? (-7.5f, 95f, 58f) : fase == 2 ? (-7.5f, 100f, 56f) : (-5f, 90f, 62f);
    // centro de cada cabeça
    static Vector2 OffCabeca(int fase, int e) => fase switch
    {
        1 => e == ERaio ? new Vector2(22, -36) : e == EGelo ? new Vector2(44, -6) : new Vector2(30, 25),
        2 => e == EFuligem ? new Vector2(25, -28) : e == EGelo ? new Vector2(48, 3) : new Vector2(30, 32),
        _ => new Vector2(35, -14),
    };
    // tamanho da caixa de acerto de cada cabeça
    public static Vector2 TamCabeca(int fase, int e) => fase switch
    {
        1 => e == ERaio ? new Vector2(28, 22) : e == EGelo ? new Vector2(38, 28) : new Vector2(26, 18),
        2 => e == EFuligem ? new Vector2(30, 26) : e == EGelo ? new Vector2(38, 28) : new Vector2(26, 18),
        _ => new Vector2(42, 34),
    };
    // a boca de cada cabeça: é daqui que saem o sopro, as agulhas, os raios e os lasers
    static Vector2 OffBoca(int fase, int e) => fase switch
    {
        1 => e == ERaio ? new Vector2(33, -34) : e == EGelo ? new Vector2(58, -2) : new Vector2(40, 27),
        2 => e == EFuligem ? new Vector2(38, -22) : e == EGelo ? new Vector2(59, 8) : new Vector2(42, 35),
        _ => new Vector2(50, -8),
    };

    static float BaseDaArte(int fase) => fase == 1 ? CaixaDy1 + CaixaA1 / 2f : fase == 2 ? CaixaDy2 + CaixaA2 / 2f : CaixaDy3 + CaixaA3 / 2f;
    static Vector2 DesvioDe(NPC n)
    {
        int fase = Math.Max(1, (int)n.ai[3]);
        int face = n.spriteDirection == -1 ? 1 : -1;
        return new Vector2(-Tronco(fase).cx * face * Esc, n.height / 2f - BaseDaArte(fase) * Esc);
    }
    static Vector2 NoMundo(NPC hidra, Vector2 o)
    {
        int face = hidra.spriteDirection == -1 ? 1 : -1;
        return hidra.Center + DesvioDe(hidra) + new Vector2(o.X * face, o.Y) * Esc;
    }
    public static Vector2 PosCabeca(NPC hidra, int e) => NoMundo(hidra, OffCabeca(Math.Max(1, (int)hidra.ai[3]), e));
    public static Vector2 PosBoca(NPC hidra, int e) => NoMundo(hidra, OffBoca(Math.Max(1, (int)hidra.ai[3]), e));

    // ---- cabeças soltas, no estilo da Devoradora de Homens: cada cabeça é um NPC preso ao corpo pelo pescoço, que
    // ronda, mira e dá botes até onde o pescoço alcança. O corpo da folha já vem com os pescoços cortados; enquanto a
    // cabeça vive, o pescoço dela é desenhado por cima do toco. Medidas em pixels da arte dentro da célula de cada
    // cabeça (camada 0 = a de cima, 1 = gelo, 2 = fogo), com a Hidra virada para a direita.
    public const int Recorte0 = 60;   // a célula da cabeça de cima só é usada de x = 60 em diante (antes disso era a nuvem pintada)
    public static readonly Rectangle[] CelulaCabeca = { new(2, 2, 126, 78), new(93, 44, 49, 56), new(100, 60, 52, 70) };
    public static int Camada(int e) => e == EGelo ? 1 : e == EFogo ? 2 : 0;
    // a nuca: o ponto da célula que fica em cima do toco quando a cabeça está recolhida, e em volta do qual ela gira
    public static Vector2 Pivo(int fase, int c) => fase <= 1
        ? (c == 0 ? new Vector2(83f, 54f) : c == 1 ? new Vector2(8f, 34f) : new Vector2(0f, 32.5f))
        : (c == 0 ? new Vector2(85f, 64.5f) : c == 1 ? new Vector2(8f, 41.5f) : new Vector2(0f, 40.5f));
    public static Vector2 MeioCabeca(int fase, int c) => fase <= 1
        ? (c == 0 ? new Vector2(96f, 31.5f) : c == 1 ? new Vector2(27f, 19.5f) : new Vector2(20f, 33f))
        : (c == 0 ? new Vector2(99f, 39.5f) : c == 1 ? new Vector2(31f, 28.5f) : new Vector2(20f, 41f));
    public static Vector2 BocaCabeca(int fase, int c) => fase <= 1
        ? (c == 0 ? new Vector2(107f, 33.5f) : c == 1 ? new Vector2(41f, 23.5f) : new Vector2(34f, 36f))
        : (c == 0 ? new Vector2(112f, 45.5f) : c == 1 ? new Vector2(42f, 33.5f) : new Vector2(34f, 44f));
    // para onde o pescoço sai do corpo
    public static Vector2 RumoPescoco(int c) => c == 0 ? new Vector2(0f, -1f) : c == 1 ? new Vector2(0.45f, -0.89f) : new Vector2(1f, 0f);
    // quanto o pescoço estica
    public static float Alcance(int c) => (c == 0 ? 64f : c == 1 ? 56f : 60f) * Esc;
    // a chaminé de fuligem nas costas (fase 2): a nuvem que antes era pintada agora é fumaça de verdade
    public static Vector2 PosChamine(NPC hidra) => NoMundo(hidra, new Vector2(-12f, 2.5f));
    // o toco no mundo
    public static Vector2 PosToco(NPC hidra, int c)
    {
        int fase = Math.Clamp((int)hidra.ai[3], 1, 2);
        Rectangle cel = CelulaCabeca[c];
        Vector2 piv = Pivo(fase, c);
        return NoMundo(hidra, new Vector2(cel.X + piv.X - L / 2f, cel.Y + piv.Y - A / 2f));
    }

    // a boca de onde saem os golpes: a da cabeça solta enquanto ela vive, senão o ponto fixo da arte
    Vector2 Boca(int e)
    {
        if (Fase <= 2 && e != EFinal)
        {
            int i = IndiceCabeca(e);
            if (i >= 0 && Main.npc[i].ModNPC is CabecaHidra cab) return cab.BocaMundo(NPC);
        }
        return PosBoca(NPC, e);
    }
    public override Vector2 OrigemDoLaser => Boca(EFinal);
    protected override Vector2[] PontosDeAtaque
    {
        get
        {
            if (Fase >= 3) return new[] { Boca(EFinal) };
            var l = new List<Vector2>();
            foreach (int e in Atuais) if (Viva(e)) l.Add(Boca(e));
            return l.ToArray();
        }
    }

    public override void SetDefaults()
    {
        base.SetDefaults();
        Caixa(1);
        NPC.HitSound = SoundID.NPCHit7;
        NPC.DeathSound = SoundID.NPCDeath8;
        NPC.value = Item.buyPrice(gold: 15);
    }

    // a caixa do corpo cobre só o tronco; pescoços e cabeças têm as caixas delas (CabecaHidra)
    void Caixa(int fase)
    {
        Vector2 pe = NPC.Bottom;
        var (_, l, a) = Tronco(fase);
        NPC.width = (int)(l * Esc);
        NPC.height = (int)(a * Esc);
        if (pe != Vector2.Zero) NPC.Bottom = pe;
    }

    // ---- cabeças
    int[] Atuais => Fase == 1 ? new[] { ERaio, EGelo, EFogo } : new[] { EFuligem, EGelo, EFogo };

    int IndiceCabeca(int e)
    {
        int tipo = ModContent.NPCType<CabecaHidra>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == tipo && (int)n.ai[0] == NPC.whoAmI && (int)n.ai[1] == e) return i;
        }
        return -1;
    }

    bool Viva(int e) => IndiceCabeca(e) >= 0;

    int Vivas
    {
        get
        {
            if (Fase >= 3) return 0;
            int tipo = ModContent.NPCType<CabecaHidra>(), c = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n.active && n.type == tipo && (int)n.ai[0] == NPC.whoAmI && (int)n.ai[1] != EFinal) c++;
            }
            return c;
        }
    }

    int Furia => Fase <= 2 ? 3 - Vivas : 3;

    void ChamarCabecas()
    {
        if (!Servidor) return;
        int tipo = ModContent.NPCType<CabecaHidra>();
        if (Fase >= 3)
        {
            Vector2 p = PosCabeca(NPC, EFinal);
            NPC.NewNPC(NPC.GetSource_FromAI(), (int)p.X, (int)p.Y, tipo, NPC.whoAmI, NPC.whoAmI, EFinal);
            return;
        }
        foreach (int e in Atuais)
        {
            Vector2 p = PosToco(NPC, Camada(e));
            NPC.NewNPC(NPC.GetSource_FromAI(), (int)p.X, (int)p.Y, tipo, NPC.whoAmI, NPC.whoAmI, e);
        }
        vivasAntes = 3;
    }

    // as cabeças já nascem na apresentação, para o corpo não aparecer sem elas
    protected override void PoseDeApresentacao(Player alvo)
    {
        base.PoseDeApresentacao(alvo);
        if (Aux == 0 && Servidor)
        {
            Aux = 1;
            ChamarCabecas();
            NPC.netUpdate = true;
        }
    }

    void MatarCabecas()
    {
        if (!Servidor) return;
        LimparTipo(ModContent.NPCType<CabecaHidra>());
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Fase <= 2) modifiers.FinalDamage *= 0.4f + 0.2f * (3 - Vivas);
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : Fase == 2 ? F2Idle : F3Idle;
        bool anda = Math.Abs(NPC.velocity.X) > 0.6f;
        Anim boca = Fase == 1 ? F1Sopro : Fase == 2 ? F2Mordida : F3Tempestade;
        return (int)Estado switch
        {
            Sopro or Gelo or Raios or Tranca or Magma or Reacao or Chamine => (boca, 4, false),
            Rabo => (idle, 5, true),
            SoproFuligem or Fornalha => (F3Tempestade, 6, false),
            Coro => Fase == 1 ? (F1Sopro2, 5, false) : (boca, 4, false),
            Mordida => Fase == 1 ? (F1Andar, 3, true) : (boca, 3, true),
            Fumaca => (F2Mordida, 5, false),
            Tempestade or Varredura or Nova => (F3Tempestade, 6, false),
            Salto => (idle, 5, true),
            _ => Fase == 1 && anda ? (F1Andar, 5, true) : (idle, anda ? 4 : 6, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(18f);
        Caixa(nova);
        // da fase 1 para a 2 as cabeças são as mesmas (a de cima troca o raio pela fuligem): cabeça cortada continua
        // cortada. Só a fase 3 nasce com a cabeça única.
        if (nova >= 3) ChamarCabecas();
        Vfx.Estouro(NPC.Center, Vfx.Fogo, 360f, 40);
        Vfx.Choque(NPC.Center, nova == 3 ? Vfx.Fuligem : Vfx.Fogo, 1100f, 34, 3);
        Vfx.Clarao(CorTema, 0.4f);
        if (nova == 3)
        {
            NPC.defense = DefesaBase - 8;
            for (int k = 0; k < 3; k++) Chamar(ModContent.NPCType<FilhoteDeFuligem>(), 6, Main.rand.NextFloat(MathHelper.TwoPi));
        }
    }

    protected override void AoTransicionar(int t)
    {
        PisoVirtual(Alvo);
        NPC.velocity.X *= 0.9f;
        if (t == 1) Tocar("golpe4", 1.2f, -0.3f);
        // 2 para 3: as cabeças que sobraram somem dentro da explosão, e a fera nasce dela
        if (Fase == 2 && t == CorteFinal)
        {
            MatarCabecas();
            Tremor(20f);
            Vfx.Estouro(NPC.Center - new Vector2(0f, NPC.height * 0.5f), Vfx.Fogo, 520f, 46);
            Vfx.Clarao(Vfx.Fogo, 0.45f);
            for (int k = 0; k < 16 && !Main.dedServ; k++)
                Vfx.Soltar(Vfx.PFumacaEscura, NPC.Center + Main.rand.NextVector2Circular(NPC.width * 0.6f, NPC.height * 0.8f) - new Vector2(0f, NPC.height * 0.3f),
                    Main.rand.NextVector2Circular(3f, 3f) + new Vector2(0f, -2f), new Color(30, 20, 40) * 0.9f, 260f, 46, 4f);
        }
        if (t < DuracaoTransicao / 2) Vfx.Carga(NPC.Center - new Vector2(0, NPC.height * 0.3f), Vfx.Fogo, 420f, 3);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(16f);
            Vfx.Choque(NPC.Center, Vfx.Fogo, 800f, 30, 2);
            Anel(NPC.Center, 14, 7f, 30, 192, FogoF, 0f, 1.5f);
            Anel(NPC.Center, 14, 5f, 30, 168, GeloF, MathHelper.Pi / 14f, 1.4f);
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, Main.rand.NextBool() ? DustID.Smoke : DustID.Torch, 0, -3f, 100, default, 1.8f).noGravity = true;
        if (t % 3 == 0)
            Vfx.Soltar(Vfx.PFumacaEscura, NPC.Center + Main.rand.NextVector2Circular(NPC.width, NPC.height) * 0.5f, new Vector2(0, -3f),
                new Color(30, 20, 40) * 0.8f, 160f, 40, 3f);
    }

    protected override void AoMorrerAnim(int t)
    {
        PisoVirtual(Alvo);
        if (t == 1) MatarCabecas();
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, Main.rand.NextBool() ? DustID.Smoke : DustID.Torch,
                Main.rand.NextFloat(-4, 4), Main.rand.NextFloat(-5, 1), 100, default, 2f).noGravity = true;
        if (t % 6 == 0)
            Vfx.Estouro(NPC.Center + Main.rand.NextVector2Circular(NPC.width, NPC.height) * 0.5f, Main.rand.NextBool() ? Vfx.Fogo : Vfx.Fuligem, 140f, 10);
        if (t % 20 == 0) { Tocar("golpe3", 0.7f, -0.5f + t / 200f); Tremor(8f); }
        if (t == DuracaoMorte - 10)
        {
            Tremor(24f);
            Explosao(NPC.Center, 120f * Esc, 0);
            Vfx.Choque(NPC.Center, Vfx.Fogo, 1500f, 40, 3);
            Vfx.Clarao(Color.White, 0.7f);
        }
    }

    // gigante: pisa no chão imaginário do ChefeBase em vez de colidir com os blocos
    void Chao() => PisoVirtual(Alvo);

    static float Virar(float de, float para, float k) => de + MathHelper.WrapAngle(para - de) * k;

    void Raio(float x, float yRef, int aviso, int bits) => RaioCeu(x, yRef, aviso, 5, bits, 32);

    // meteoro de fuligem que cai num ponto marcado no chão
    void Meteoro(float x, Player alvo, int sprite, int flags, float escala = 1.6f)
    {
        float chao = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 60f), 60);
        Aviso(new Vector2(x, chao), 900f, -MathHelper.PiOver2, 6);
        Atirar(new Vector2(x - 190f, chao - 1050f), new Vector2(3.4f, 18f), 30, sprite, flags, escala);
    }

    void VirarPara(int dir) { NPC.direction = dir; NPC.spriteDirection = -dir; }

    static readonly int FogoF = ProjChefe.Queima | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);
    static readonly int NegroF = ProjChefe.Fuligem | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);
    static readonly int GeloF = ProjChefe.Gela | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);

    // ---- 0.7.5: golpes só da Hidra
    static readonly int MagmaF = ProjChefe.Metal | ProjChefe.Brilho | ProjChefe.Cor(4);
    static readonly int MagmaNegroF = ProjChefe.Fuligem | ProjChefe.Brilho | ProjChefe.Cor(0);
    // as nuvens da Chaminé (posições guardadas para os golpes que saem de dentro delas)
    readonly Vector2[] nuvens = new Vector2[8];
    // a Reação em curso: os dois elementos e o ponto onde os orbes se cruzam
    int reacaoA = -1, reacaoB = -1;
    Vector2 reacaoPonto;
    float soproIni, soproFim;

    static Color CorElemento(int e) => e == EFogo ? Vfx.Fogo : e == EGelo ? Vfx.Gelo : e == ERaio ? Vfx.Raio : Vfx.Fuligem;
    static int SpriteElemento(int e) => e == EFogo ? 192 : e == EGelo ? 168 : e == ERaio ? 176 : 208;
    static int FlagsElemento(int e) => e == EFogo ? FogoF : e == EGelo ? GeloF
        : e == ERaio ? ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5) : NegroF;

    // de que cabeça é o golpe da vez na Chaminé: as vivas em rodízio; na fase 3 a boca única faz de todas
    int ElementoDaVez(int k)
    {
        var l = new List<int>();
        if (Fase <= 2) foreach (int e in Atuais) if (Viva(e)) l.Add(e);
        if (l.Count == 0) l.AddRange(new[] { EFogo, EGelo, ERaio, EFuligem });
        return l[k % l.Count];
    }

    // onde os orbes da Reação se cruzam, os dois elementos reagem
    void Reagir(Vector2 m, int a, int b)
    {
        bool Par(int x, int y) => (a == x && b == y) || (a == y && b == x);
        if (Servidor)
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr.active && pr.type == ModContent.ProjectileType<ProjChefe>() && pr.Distance(m) < 90f) pr.Kill();
            }
        Tremor(10f);
        Tocar("golpe2", 1f, 0.2f);
        if (Par(EFogo, EGelo))
        {
            // vapor: escalda e esconde
            Vfx.Estouro(m, Color.White, 170f, 16);
            for (int i = 0; i < 10; i++)
                Atirar(m, Main.rand.NextVector2Circular(5f, 5f), 22, 208 + i % 8, ProjChefe.Fumaca | ProjChefe.Queima | ProjChefe.Atravessa | ProjChefe.Cor(2), 2.2f);
            if (!Main.dedServ)
                for (int i = 0; i < 14; i++)
                    Vfx.Soltar(Vfx.PFumaca, m + Main.rand.NextVector2Circular(120f, 120f), Main.rand.NextVector2Circular(2f, 2f) + new Vector2(0f, -1f),
                        new Color(230, 240, 255) * 0.6f, Main.rand.NextFloat(120f, 200f), 80, 1f, 0.97f);
        }
        else if (Par(EGelo, ERaio))
        {
            // cristais condutores: quatro cristais ficam no ar e o raio corre de um para o outro, primeiro pelas bordas e depois em X
            Vfx.Estouro(m, Vfx.Gelo, 130f, 12, false);
            float g = Main.rand.NextFloat(MathHelper.TwoPi);
            var cs = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                cs[i] = m + (g + MathHelper.PiOver2 * i).ToRotationVector2() * 170f;
                Atirar(cs[i], Vector2.Zero, 24, 281, GeloF | ProjChefe.Curto, 1.8f);
            }
            for (int i = 0; i < 4; i++)
            {
                Vector2 de = cs[i], para = cs[(i + 1) % 4];
                Laser(de, (para - de).ToRotation(), 0f, 34, 5, 24, -1, Vector2.Distance(de, para), 30);
            }
            for (int i = 0; i < 2; i++)
                Laser(cs[i], (cs[i + 2] - cs[i]).ToRotation(), 0f, 64, 5, 24, -1, Vector2.Distance(cs[i], cs[i + 2]), 30);
        }
        else if (Par(EFogo, ERaio))
        {
            // plasma: explode e abre em dois anéis
            Explosao(m, 120f, 34);
            Vfx.Estouro(m, new Color(200, 120, 255), 160f, 18);
            Vfx.Choque(m, new Color(200, 120, 255), 500f, 22, 2);
            Anel(m, 12, 8f * R, 26, 176, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(6), Main.rand.NextFloat(), 1.4f);
            Anel(m, 12, 5f * R, 26, 176, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Acelera | ProjChefe.Cor(3), Main.rand.NextFloat(), 1.2f);
        }
        else if (Par(EFuligem, EFogo))
        {
            // brasa negra: a fuligem pega fogo de uma vez
            Explosao(m, 100f, 30);
            Vfx.Estouro(m, Vfx.Fuligem, 150f, 16);
            Anel(m, 14, 7f * R, 24, 160, NegroF | ProjChefe.Queima, Main.rand.NextFloat(), 1.3f);
            for (int i = 0; i < 6; i++)
                Atirar(m, new Vector2(Main.rand.NextFloat(-6f, 6f), -Main.rand.NextFloat(5f, 10f)), 22, 184 + i, ProjChefe.Gravidade | FogoF, 1.2f);
        }
        else if (Par(EFuligem, EGelo))
        {
            // granizo negro: pedras de gelo sujo caem em volta do ponto
            Vfx.Estouro(m, Vfx.Gelo, 120f, 12, false);
            for (int i = 0; i < 10; i++)
                Atirar(m + new Vector2(Main.rand.NextFloat(-260f, 260f), -520f - Main.rand.NextFloat(120f)), new Vector2(Main.rand.NextFloat(-1f, 1f), 9f) * R,
                    24, 168 + i % 8, GeloF | ProjChefe.Fuligem, 1.4f);
        }
        else
        {
            Explosao(m, 100f, 30);
            Vfx.Estouro(m, CorElemento(a), 140f, 14);
        }
    }

    // as bocas ficam acesas o tempo todo: brasa, geada e faísca
    void BocasAcesas()
    {
        if (Main.dedServ || Main.GameUpdateCount % 3 != 0) return;
        if (Fase >= 3)
        {
            Vfx.Labareda(Boca(EFinal), new Vector2(Face * 2f, -2f), Main.rand.NextBool() ? Vfx.Fogo : Vfx.Fuligem, 60f);
            return;
        }
        foreach (int e in Atuais)
        {
            if (!Viva(e)) continue;
            Vector2 b = Boca(e);
            switch (e)
            {
                case EFogo: Vfx.Labareda(b, new Vector2(Face * 2f, -2f), Vfx.Fogo, 46f); break;
                case EGelo: Vfx.Soltar(Vfx.PEstrela, b + Main.rand.NextVector2Circular(20f, 20f), new Vector2(Face, 1f), Vfx.Gelo, 34f, 18, 0f, 0.95f, 0.05f, 0.1f); break;
                case ERaio: Vfx.Soltar(Vfx.PFaisca, b, Main.rand.NextVector2CircularEdge(5f, 5f), Vfx.Raio, 50f, 10, 0f, 0.9f); break;
                default: Vfx.Soltar(Vfx.PFumacaEscura, b, new Vector2(Face, -2f), new Color(40, 20, 60) * 0.8f, 70f, 30, 2f); break;
            }
        }
    }

    protected override void IA(Player alvo)
    {
        if (Aux == 0 && Servidor)
        {
            Aux = 1;
            ChamarCabecas();
            NPC.netUpdate = true;
        }
        int t = (int)Timer;
        int dir = alvo.Center.X > NPC.Center.X ? 1 : -1;
        bool noChao = NoPiso;
        float dist = Vector2.Distance(alvo.Center, NPC.Center);
        Lighting.AddLight(NPC.Center, 0.9f, 0.5f, 0.3f);
        BocasAcesas();

        // uma cabeça caiu: ruge e espalha fuligem
        int vivas = Vivas;
        if (Fase <= 2 && vivas < vivasAntes)
        {
            vivasAntes = vivas;
            Tocar("golpe4", 1.1f, 0.1f);
            Tremor(14f);
            Vfx.Choque(NPC.Center, Vfx.Fuligem, 900f, 30, 2);
            Vfx.Clarao(Vfx.Fuligem, 0.25f);
            Anel(NPC.Center, 16, 6f, 26, 208, ProjChefe.Fumaca | ProjChefe.Fuligem | ProjChefe.Atravessa | ProjChefe.Cor(0), Main.rand.NextFloat(), 1.4f);
        }

        // longe demais ou preso embaixo de uma ilha: salta por cima de tudo
        if (Servidor && Estado == Andar && t > 40 && dist > 1900f)
        {
            NPC.localAI[2] = 9;
            Mudar(Salto, 8);
            return;
        }

        switch ((int)Estado)
        {
            case Andar:
            {
                Chao();
                float vel = (Fase == 1 ? 4.4f : Fase == 2 ? 5.4f : 6.4f) * R;
                if (Math.Abs(alvo.Center.X - NPC.Center.X) < NPC.width * 0.3f) vel *= 0.25f;   // não fica sambando em cima do jogador
                VirarPara(dir);
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * vel, 0.06f);
                int espera = (Fase == 1 ? 62 : Fase == 2 ? 46 : 32) - Furia * 5;
                if (Servidor && noChao && t > espera / R)
                {
                    var op = new List<int>();
                    if (Fase == 1)
                    {
                        if (Viva(EFogo)) op.Add(Magma);
                        if (Viva(EGelo)) op.Add(Gelo);
                        if (Viva(ERaio)) op.Add(Raios);
                        if (vivas >= 2) { op.Add(Coro); op.Add(Reacao); }
                        if (vivas == 0) op.Add(Rabo);
                        op.Add(Chamine);
                    }
                    else if (Fase == 2)
                    {
                        if (Viva(EFuligem)) op.Add(Fumaca);
                        if (Viva(EFogo)) op.Add(Magma);
                        if (Viva(EGelo)) op.Add(Gelo);
                        if (vivas >= 2) { op.Add(Coro); op.Add(Reacao); }
                        op.Add(Rabo);
                        op.Add(Chamine);
                    }
                    else
                    {
                        op.AddRange(new[] { Tempestade, SoproFuligem, Rabo, Chamine, Raios, Magma, Fornalha });
                    }
                    NPC.localAI[2] = 0;
                    Mudar(Sortear(op.ToArray()));
                }
                break;
            }
            case Sopro:
            {
                // lança-chamas de verdade: um jorro grosso que sai da boca de fogo, persegue o jogador e ondula.
                // Sem a cabeça de gelo vira fuligem preta; sem a de raio, o jorro solta faíscas que aceleram.
                Chao();
                NPC.velocity.X *= 0.85f;
                int ef = Fase == 3 ? EFinal : EFogo;
                Vector2 boca = Boca(ef);
                bool negro = Fase == 3 || !Viva(EGelo);
                Color cor = negro ? Vfx.Fuligem : Vfx.Fogo;
                if (t == 1)
                {
                    VirarPara(dir);
                    NPC.localAI[0] = (alvo.Center - boca).ToRotation() - dir * 0.5f;   // começa acima do jogador e desce até ele
                    Aviso(boca, 1100f, (alvo.Center - boca).ToRotation(), 4);
                    Tocar("golpe1", 1f, -0.1f);
                }
                if (t < 22) Vfx.Carga(boca, cor, 150f, 3);
                if (t == 22) { Vfx.Estouro(boca, cor, 130f, 16); Tremor(6f); }
                int fim = Fase == 3 ? 96 : 84;
                if (t >= 22 && t < fim)
                {
                    float mira = (alvo.Center + alvo.velocity * 10f - boca).ToRotation();
                    NPC.localAI[0] = Virar(NPC.localAI[0], mira, 0.05f + 0.008f * Furia);
                    float ang = NPC.localAI[0] + (float)Math.Sin(t * 0.21f) * 0.13f;
                    Vfx.Labareda(boca, ang.ToRotationVector2() * 14f, cor, 90f, 2);
                    if (t % 2 == 0)
                    {
                        int spr = negro ? 160 + t / 2 % 8 : 192 + t / 2 % 8;
                        Atirar(boca, (ang + Main.rand.NextFloat(-0.07f, 0.07f)).ToRotationVector2() * Main.rand.NextFloat(14f, 18f) * R,
                            28, spr, negro ? NegroF : FogoF, 1.5f);
                    }
                    // brasas que caem do jorro e ficam pelo caminho
                    if (t % 9 == 0)
                        Atirar(boca, (ang + Main.rand.NextFloat(-0.3f, 0.3f)).ToRotationVector2() * Main.rand.NextFloat(8f, 12f), 24, 184 + t % 8,
                            ProjChefe.Gravidade | (negro ? NegroF : FogoF), 1.1f);
                    if (Fase != 2 && !Viva(ERaio) && t % 10 == 0)
                        Leque(boca, boca + ang.ToRotationVector2() * 100f, 3, 1.2f, 9f, 22, 176,
                            ProjChefe.Acelera | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5), 1.1f);
                    if (t % 10 == 0) Tremor(2f);
                }
                if (t > fim + 12) Mudar(Andar);
                break;
            }
            case Gelo:
            {
                // rajadas de agulhas pela boca de gelo e uma trilha de espinhos que corre pelo chão até o jogador.
                // Sem a cabeça de fogo as agulhas param no ar e voltam, e um anel se fecha no jogador.
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t == 1) { VirarPara(dir); Tocar("golpe2", 0.9f, 0.1f); }
                Vector2 boca = Boca(EGelo);
                bool semFogo = !Viva(EFogo);
                bool semTerceira = Fase == 1 ? !Viva(ERaio) : !Viva(EFuligem);
                if (t < 14) Vfx.Carga(boca, Vfx.Gelo, 130f, 2);
                if (t == 14 || t == 32 || t == 50 || (Furia >= 1 && t == 68))
                {
                    Tocar("golpe2", 0.9f, 0.3f);
                    Vfx.Estouro(boca, Vfx.Gelo, 100f, 12, false);
                    int n = 7 + Furia + (Fase - 1);
                    int fl = GeloF | (semFogo ? ProjChefe.Para : 0) | (semTerceira ? ProjChefe.Acelera : 0);
                    Vector2 mira = alvo.Center + alvo.velocity * 14f + new Vector2(0f, t % 36 == 14 ? -60f : 60f);
                    Leque(boca, mira, n, MathHelper.ToRadians(56 + n * 3), 12f * R, 26, 168 + t % 8, fl, 1.4f);
                    Leque(boca, mira, n - 1, MathHelper.ToRadians(50 + n * 3), 8.5f * R, 26, 170 + t % 6, fl, 1.1f);
                }
                // espinhos de gelo: nascem debaixo da Hidra e correm até passar do jogador
                if (t >= 20 && t < 68 && t % 6 == 2)
                {
                    int k = (t - 20) / 6;
                    float x = NPC.Center.X + dir * (NPC.width * 0.5f + 60f + k * 170f);
                    Coluna(x, alvo.Center.Y, 300f + k * 20f, 26, 2, 30);
                }
                if (semFogo && t == 50)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        float a = MathHelper.TwoPi * i / 12f;
                        Atirar(alvo.Center + a.ToRotationVector2() * 460f, -a.ToRotationVector2() * 2f, 24, 168 + i % 8, GeloF | ProjChefe.Para, 1.3f);
                    }
                }
                if (t > (Furia >= 1 ? 92 : 76)) Mudar(Andar);
                break;
            }
            case Raios:
            {
                // a cabeça de raio chama a tempestade: raios perseguem o jogador (a gaiola e a fileira saíram na 0.7.5).
                // Sem fogo ou gelo, cada impacto solta brasas ou estilhaços.
                Chao();
                NPC.velocity.X *= 0.85f;
                Vector2 boca = Boca(Fase == 3 ? EFinal : ERaio);
                if (t == 1) { VirarPara(dir); Tocar("golpe3", 1f, 0.2f); }
                if (t < 12) Vfx.Carga(boca, Vfx.Raio, 140f, 3);
                if (t == 12) { Vfx.Estouro(boca, Vfx.Raio, 110f, 16, false); Vfx.Clarao(Vfx.Raio, 0.15f); }
                if (!Main.dedServ && t % 2 == 0)
                    Vfx.Soltar(Vfx.PFaisca, boca, new Vector2(Main.rand.NextFloat(-4f, 4f), -Main.rand.NextFloat(10f, 22f)), Vfx.Raio, 80f, 12, 0f, 0.94f);
                int bits = Fase == 3 ? 1 : (!Viva(EFogo) ? 1 : 0) | (!Viva(EGelo) ? 2 : 0);
                int cad = Furia >= 2 || Fase == 3 ? 8 : 11;
                if (t >= 12 && t < 60 && t % cad == 0)
                    Raio(alvo.Center.X + alvo.velocity.X * 24f + Main.rand.NextFloat(-60f, 60f), alvo.Center.Y, 28, bits);
                if (t > 84) Mudar(Andar);
                break;
            }
            case Coro:
            {
                // todas as cabeças juntas: duas vezes, três com fúria
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t == 1) { VirarPara(dir); Tocar("golpe4", 1f, 0f); Tremor(8f); }
                if (t < 20)
                    foreach (int e in Atuais)
                        if (Viva(e)) Vfx.Carga(Boca(e), e == EFogo ? Vfx.Fogo : e == EGelo ? Vfx.Gelo : e == ERaio ? Vfx.Raio : Vfx.Fuligem, 110f, 1);
                bool terceira = Furia >= 1 && t == 70;
                if (t == 22 || t == 46 || terceira)
                {
                    float giro = t == 22 ? 0f : 0.26f;
                    Tremor(6f);
                    foreach (int e in Atuais)
                    {
                        if (!Viva(e)) continue;
                        Vector2 b = Boca(e);
                        switch (e)
                        {
                            case EFogo:
                                Vfx.Estouro(b, Vfx.Fogo, 110f, 10, false);
                                Leque(b, alvo.Center, 9, MathHelper.ToRadians(80), 13f * R, 28, 192 + t % 8, FogoF, 1.5f);
                                Leque(b, alvo.Center, 6, MathHelper.ToRadians(50), 9f * R, 28, 194 + t % 6, FogoF | ProjChefe.Gravidade, 1.2f);
                                break;
                            case EGelo:
                                Vfx.Estouro(b, Vfx.Gelo, 110f, 10, false);
                                Anel(b, 16, 9f * R, 26, 168 + t % 8, GeloF, giro, 1.3f);
                                break;
                            case ERaio:
                                Vfx.Estouro(b, Vfx.Raio, 110f, 10, false);
                                for (int k = -2; k <= 2; k++) Raio(alvo.Center.X + k * 170f + alvo.velocity.X * 15f, alvo.Center.Y, 28 + Math.Abs(k) * 4, 0);
                                break;
                            case EFuligem:
                                Vfx.Estouro(b, Vfx.Fuligem, 110f, 10, false);
                                for (int k = 0; k < 8; k++)
                                {
                                    float a = (alvo.Center - b).ToRotation() + Main.rand.NextFloat(-0.5f, 0.5f);
                                    Atirar(b, a.ToRotationVector2() * Main.rand.NextFloat(6f, 10f), 24, 208 + k, ProjChefe.Fumaca | NegroF, 1.6f);
                                }
                                break;
                        }
                    }
                }
                if (t > (Furia >= 1 ? 92 : 70)) Mudar(Andar);
                break;
            }
            case Tranca:
            {
                // cada cabeça viva dispara um laser reto pela boca; os feixes abrem em leque e deixam corredores.
                // Duas salvas: a segunda mira nos corredores da primeira.
                Chao();
                NPC.velocity.X *= 0.8f;
                if (t == 1) { VirarPara(dir); Tocar("golpe4", 1.1f, 0.2f); }
                if (t == 6 || t == 66)
                {
                    bool segunda = t == 66;
                    int k = 0;
                    float abre = 0.34f;
                    foreach (int e in Atuais)
                    {
                        int idx = IndiceCabeca(e);
                        if (idx < 0) continue;
                        Vector2 b = Boca(e);
                        float mira = (alvo.Center + alvo.velocity * 20f - b).ToRotation();
                        float desv = (k - 1) * abre + (segunda ? abre * 0.5f : 0f);
                        int cor = e == EFogo ? 4 : e == EGelo ? 2 : e == ERaio ? 5 : 6;
                        Laser(b, mira + desv, 0f, 36, cor, 34, idx, 2200f, 36);
                        k++;
                    }
                    Tremor(5f);
                }
                if (t == 42 || t == 102) { Tremor(12f); Vfx.Clarao(CorTema, 0.2f); }
                // enquanto os feixes queimam, agulhas e brasas pingam das bocas
                if ((t > 44 && t < 70 || t > 104 && t < 130) && t % 7 == 0)
                    foreach (int e in Atuais)
                        if (Viva(e) && e != ERaio)
                            Atirar(Boca(e), new Vector2(dir * Main.rand.NextFloat(4f, 9f), -Main.rand.NextFloat(5f, 10f)), 24,
                                e == EGelo ? 168 + t % 8 : e == EFogo ? 184 + t % 8 : 160 + t % 8,
                                ProjChefe.Gravidade | (e == EGelo ? GeloF : e == EFogo ? FogoF : NegroF), 1.1f);
                if (t > 146) Mudar(Andar);
                break;
            }
            case Salto:
            {
                // salta por cima das ilhas e esmaga o chão: onda de choque, fogo preto rasteiro e erupções dos dois lados
                if (t < 16)
                {
                    Chao();
                    NPC.velocity.X *= 0.8f;
                    VirarPara(dir);
                    if (t == 9) Aviso(new Vector2(alvo.Center.X, UtilV2.Chao(alvo.Center - new Vector2(0, 40f))), 400f, -MathHelper.PiOver2, 4);
                }
                else if (t == 16)
                {
                    float dx = alvo.Center.X + alvo.velocity.X * 20f - NPC.Center.X;
                    NPC.velocity = new Vector2(MathHelper.Clamp(dx / 50f, -24f, 24f), -20f);
                    Tocar("golpe1", 1f, -0.3f);
                    Vfx.Choque(NPC.Bottom, Vfx.Fogo, 420f, 20);
                    NPC.netUpdate = true;
                }
                else
                {
                    bool pousou = PisoVirtual(alvo);
                    if (t > 22 && pousou)
                    {
                        Tocar("golpe2");
                        Tremor(24f);
                        NPC.velocity.X = 0f;
                        Vector2 pe = NPC.Bottom;
                        Vfx.Estouro(pe, Vfx.Fogo, 300f, 36);
                        Vfx.Choque(pe, Vfx.Fogo, 1000f, 30, 3);
                        Vfx.Clarao(Vfx.Fogo, 0.22f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Atirar(new Vector2(NPC.Center.X + s * NPC.width * 0.4f, pe.Y - 30f), new Vector2(s * (10f + Fase), 0f), 28, 163, NegroF, 1.8f);
                            for (int k = 0; k < 2 + Fase; k++)
                                Coluna(NPC.Center.X + s * (NPC.width * 0.5f + 90f + k * 190f), pe.Y - 40f, 340f, 12 + k * 7, 4, 30);
                        }
                        Anel(NPC.Center, 12 + Fase * 2, 7f, 24, 208, ProjChefe.Fumaca | NegroF, Main.rand.NextFloat(), 1.2f);
                        Explosao(pe - new Vector2(0f, 40f), NPC.width * 0.55f, 34);
                        int voltas = Fase == 1 ? 1 : Fase == 2 ? 2 : 3;
                        if (NPC.localAI[2] + 1 < voltas && Servidor) { NPC.localAI[2]++; Mudar(Salto, 6); }
                        else Mudar(Andar);
                    }
                    else if (t > 200) Mudar(Andar);
                }
                break;
            }
            case Mordida:
            {
                // bote rasteiro com a boca aberta, deixando fogo preto no chão e estilhaços para cima
                Chao();
                int ciclo = (int)(46 / R);
                int k = t % ciclo;
                if (k == 1)
                {
                    NPC.velocity.X *= 0.2f;
                    VirarPara(dir);
                    NPC.localAI[0] = dir;
                    Aviso(NPC.Center, 1500f, dir > 0 ? 0f : MathHelper.Pi, 4);
                    Tocar("golpe3", 0.9f, -0.2f);
                    NPC.netUpdate = true;
                }
                else if (k < 16)
                {
                    NPC.velocity.X *= 0.85f;
                    Vfx.Carga(Boca(Fase == 3 ? EFinal : EFogo), Vfx.Fogo, 120f, 2);
                }
                else if (k == 16)
                {
                    NPC.velocity.X = NPC.localAI[0] * (25f + Fase * 3f) * R;
                    NPC.velocity.Y = -4f;
                    Tremor(6f);
                    Vfx.Choque(NPC.Center, Vfx.Fogo, 500f, 18);
                }
                else if (k > 16 && k < 34)
                {
                    if (k % 3 == 0) Atirar(NPC.Bottom - new Vector2(0, 40f), new Vector2(0f, -1.5f), 20, 160 + k % 8, NegroF, 1.3f);
                    if (k % 6 == 0) Atirar(NPC.Center, new Vector2(-NPC.localAI[0] * 3f, -Main.rand.NextFloat(9f, 14f)), 24, 168 + k % 8, ProjChefe.Gravidade | GeloF, 1.1f);
                    if (Fase == 3 && k == 26) Leque(Boca(EFinal), alvo.Center, 7, 0.8f, 12f, 26, 192, FogoF, 1.4f);
                    Vfx.Labareda(NPC.Bottom - new Vector2(Main.rand.NextFloat(-NPC.width, NPC.width) * 0.4f, 20f), new Vector2(0, -3f), Vfx.Fuligem, 80f);
                }
                else NPC.velocity.X *= 0.8f;
                if (t >= ciclo * (Fase == 3 ? 3 : 2)) Mudar(Andar);
                break;
            }
            case Fumaca:
            {
                // a cabeça de fuligem cospe nuvens que ficam no ar e chama meteoros de fuligem com o ponto de queda marcado.
                // Sem a cabeça de fogo, as nuvens pegam fogo.
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t == 1) { VirarPara(dir); Tocar("golpe1", 0.9f, -0.5f); }
                Vector2 b = Boca(EFuligem);
                if (t < 14) Vfx.Carga(b, Vfx.Fuligem, 130f, 2);
                bool acesa = !Viva(EFogo);
                if (t >= 14 && t < 64 && t % 4 == 0)
                {
                    float a = (alvo.Center - b).ToRotation() + Main.rand.NextFloat(-0.35f, 0.35f);
                    int fl = ProjChefe.Fumaca | ProjChefe.Fuligem | ProjChefe.Atravessa | ProjChefe.Cor(0) | (acesa ? ProjChefe.Queima | ProjChefe.Brilho : 0);
                    Atirar(b, a.ToRotationVector2() * Main.rand.NextFloat(7f, 11f), 24, acesa ? 160 + t % 8 : 208 + t % 8, fl, 1.6f);
                }
                if (t >= 24 && t < 84 && t % 10 == 4)
                    Meteoro(alvo.Center.X + alvo.velocity.X * 30f + Main.rand.NextFloat(-380f, 380f), alvo, 160 + t % 8, NegroF);
                if (t == 40 && !Main.dedServ && Main.LocalPlayer.Distance(NPC.Center) < 1100f)
                    Main.LocalPlayer.AddBuff(BuffID.Darkness, 150);
                if (t > 100) Mudar(Andar);
                break;
            }
            case Tempestade:
            {
                // tempestade de fuligem: meteoros marcados, raios e anéis de fogo saindo da boca
                Chao();
                NPC.velocity.X *= 0.85f;
                Vector2 b = Boca(EFinal);
                if (t == 1) { VirarPara(dir); Tocar("golpe4", 1.2f, -0.3f); Tremor(16f); Vfx.Clarao(Vfx.Fuligem, 0.25f); }
                if (t < 12) Vfx.Carga(b, Vfx.Fuligem, 200f, 3);
                if (t >= 10 && t < 110 && t % 3 == 0)
                    Atirar(alvo.Center + new Vector2(Main.rand.NextFloat(-950f, 950f), -760f), new Vector2(Main.rand.NextFloat(1f, 3f), 10f) * R,
                        26, 160 + t % 8, NegroF, 1.3f);
                if (t >= 16 && t < 110 && t % 12 == 4)
                    Meteoro(alvo.Center.X + alvo.velocity.X * 30f + Main.rand.NextFloat(-300f, 300f), alvo, 164 + t % 4, NegroF | ProjChefe.Queima, 1.9f);
                if (t >= 20 && t < 110 && t % 13 == 0)
                    Raio(alvo.Center.X + Main.rand.NextFloat(-500f, 500f), alvo.Center.Y, 26, 1);
                if (t == 12 || t == 50 || t == 88)
                {
                    Vfx.Estouro(b, Vfx.Fogo, 140f, 14, false);
                    Anel(b, 20, 8f * R, 26, 192, FogoF, t * 0.1f, 1.5f);
                }
                if (t > 132) Mudar(Andar);
                break;
            }
            case Varredura:
            {
                // dois sopros de laser enormes. O primeiro nasce rente ao chão e sobe: fuja para o alto ou para trás dela.
                // O segundo desce do alto e para pouco acima do chão: abaixe-se. As duas linhas do aviso mostram até onde ele vai.
                Chao();
                NPC.velocity.X *= 0.8f;
                Vector2 b = Boca(EFinal);
                const int Dur = 64;
                if (t == 1 || t == 120)
                {
                    if (t == 1) VirarPara(dir);
                    int d = Face;
                    bool sobe = t == 1;
                    float frente = d > 0 ? 0f : MathHelper.Pi;
                    float a0 = sobe ? frente + d * 0.2f : frente - d * 1.15f;
                    float a1 = sobe ? frente - d * 0.95f : frente - d * 0.12f;
                    float giro = MathHelper.WrapAngle(a1 - a0) / Dur * R;
                    Laser(b, a0, giro, 40, sobe ? 4 : 6, (int)(Dur / R), NPC.whoAmI, 2400f, 40);
                    Aviso(b, 1400f, a1, sobe ? 4 : 6);
                    Tocar("golpe1", 1.2f, -0.4f);
                }
                if (t < 40 || t > 120 && t < 160) Vfx.Carga(b, t < 100 ? Vfx.Fogo : Vfx.Fuligem, 220f, 4);
                if (t == 41 || t == 160) { Tremor(18f); Vfx.Clarao(t == 41 ? Vfx.Fogo : Vfx.Fuligem, 0.35f); }
                if ((t > 44 && t < 104 || t > 164 && t < 224) && t % 8 == 0)
                {
                    int spr = (t / 8 % 3) switch { 0 => 168, 1 => 176, _ => 192 };
                    Atirar(b, new Vector2(Face * Main.rand.NextFloat(5f, 13f), -Main.rand.NextFloat(6f, 13f)), 22, spr,
                        ProjChefe.Gravidade | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.2f);
                    Tremor(3f);
                }
                if (t > 236) Mudar(Andar);
                break;
            }
            case Magma:
            {
                // bolas de magma: a boca de fogo cospe bolas enormes em arco alto; onde cada uma vai cair o chão já brilha
                // e estoura numa erupção quando ela bate. Sem a cabeça de gelo o magma vem negro; na fase 3 sai da boca única.
                Chao();
                NPC.velocity.X *= 0.85f;
                Vector2 boca = Boca(Fase == 3 ? EFinal : EFogo);
                bool negro = Fase == 3 || !Viva(EGelo);
                Color cor = negro ? Vfx.Fuligem : Vfx.Fogo;
                if (t == 1) { VirarPara(dir); Tocar("golpe1", 1f, -0.3f); }
                if (t < 20) Vfx.Carga(boca, cor, 140f, 3);
                int salvas = Fase == 3 ? 4 : 3;
                int cad = (int)(28 / R);
                if (t >= 20 && (t - 20) % cad == 0 && (t - 20) / cad < salvas)
                {
                    int n = Fase == 1 ? 3 : 4;
                    Tocar("golpe2", 0.9f, -0.4f);
                    Tremor(5f);
                    Vfx.Estouro(boca, cor, 120f, 14);
                    for (int i = 0; i < n; i++)
                    {
                        float x = alvo.Center.X + alvo.velocity.X * 25f + (i - (n - 1) / 2f) * 210f + Main.rand.NextFloat(-50f, 50f);
                        float chao = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 60f), 60);
                        float tempo = 44f + i * 6f;
                        Atirar(boca, Arco(boca, new Vector2(x, chao - 24f), tempo), 30, 185 + i % 7, ProjChefe.Gravidade | (negro ? MagmaNegroF : MagmaF), 2.4f);
                        Coluna(x, chao, 300f, (int)tempo, negro ? 0 : 4, 32);
                    }
                }
                if (t > 20 + cad * salvas + 34) Mudar(Andar);
                break;
            }
            case Chamine:
            {
                // Chaminé: ela bate as patas e a fuligem sobe do chão em nuvens grossas que enchem a arena e tapam a visão.
                // As cabeças atacam de dentro da fumaça: um brilho na cor da cabeça avisa de que nuvem vai sair o golpe.
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t == 1) { VirarPara(dir); Tocar("golpe4", 1.1f, -0.4f); Tremor(12f); }
                if (t == 12)
                {
                    Tremor(16f);
                    Vfx.Choque(NPC.Bottom, Vfx.Fuligem, 1100f, 30, 2);
                    float b0 = Main.rand.NextFloat(MathHelper.TwoPi);
                    for (int i = 0; i < nuvens.Length; i++)
                    {
                        float x = alvo.Center.X + (i - (nuvens.Length - 1) / 2f) * 190f + (float)Math.Sin(b0 + i * 2.1f) * 60f;
                        float chao = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 60f), 50);
                        nuvens[i] = new Vector2(x, chao - 90f - (i % 3) * 140f);
                    }
                    if (!Main.dedServ && Main.LocalPlayer.Distance(NPC.Center) < 1800f) Main.LocalPlayer.AddBuff(BuffID.Darkness, 200);
                }
                if (t > 12 && t < 230 && !Main.dedServ)
                {
                    // as nuvens em si: fumaça grossa que se renova o tempo todo
                    Vector2 c = nuvens[t % nuvens.Length];
                    if (c != Vector2.Zero)
                    {
                        Vfx.Soltar(Vfx.PFumacaEscura, c + Main.rand.NextVector2Circular(70f, 50f), new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), -0.3f),
                            new Color(28, 20, 22) * 0.85f, Main.rand.NextFloat(150f, 220f), 70, 0.6f, 0.98f);
                        if (t % 3 == 0) Vfx.Soltar(Vfx.PFumaca, c + Main.rand.NextVector2Circular(90f, 60f), new Vector2(0f, -0.5f), Vfx.Fuligem * 0.5f, 160f, 60, 0.5f, 0.98f);
                    }
                }
                // um golpe de dentro de uma nuvem a cada pouco; o elemento é o de uma cabeça viva
                int passo = (int)(26 / R);
                if (t >= 40 && t < 220)
                {
                    int k = (t - 40) / passo, f = (t - 40) % passo;
                    Vector2 c = nuvens[(k * 3 + 1) % nuvens.Length];
                    int e = ElementoDaVez(k);
                    Color ce = e == EFogo ? Vfx.Fogo : e == EGelo ? Vfx.Gelo : e == ERaio ? Vfx.Raio : Vfx.Fuligem;
                    if (f < 16 && !Main.dedServ)
                    {
                        // os olhos acendem dentro da fumaça
                        Vfx.Soltar(Vfx.PGlow, c + new Vector2(-14f, 0f), Vector2.Zero, ce, 34f, 3);
                        Vfx.Soltar(Vfx.PGlow, c + new Vector2(14f, 0f), Vector2.Zero, ce, 34f, 3);
                        Vfx.Carga(c, ce, 80f, 1);
                    }
                    if (f == 16)
                    {
                        Vfx.Estouro(c, ce, 90f, 10, false);
                        Vector2 mira = alvo.Center + alvo.velocity * 12f;
                        switch (e)
                        {
                            case EFogo: Leque(c, mira, 5, 0.6f, 12f * R, 26, 192 + k % 8, FogoF, 1.5f); break;
                            case EGelo: Leque(c, mira, 7, 0.9f, 10f * R, 24, 168 + k % 8, GeloF, 1.3f); break;
                            case ERaio: Laser(c, (mira - c).ToRotation(), 0f, 14, 5, 16, -1, 1200f, 30); break;
                            default:
                                for (int i = 0; i < 4; i++)
                                    Atirar(c, ((mira - c).ToRotation() + Main.rand.NextFloat(-0.4f, 0.4f)).ToRotationVector2() * Main.rand.NextFloat(6f, 9f),
                                        24, 208 + i, ProjChefe.Fumaca | NegroF, 1.6f);
                                break;
                        }
                    }
                }
                if (t > 240) Mudar(Andar);
                break;
            }
            case Reacao:
            {
                // Reação: duas cabeças cospem orbes do seu elemento que se cruzam num ponto perto do jogador, e lá eles reagem:
                // fogo + gelo = vapor que escalda e esconde; gelo + raio = cristais condutores que dão choque uns nos outros;
                // fogo + raio = plasma que explode em anel; com a fuligem (fase 2): brasa negra com o fogo, granizo negro com o gelo.
                Chao();
                NPC.velocity.X *= 0.8f;
                if (t == 1) { VirarPara(dir); Tocar("golpe4", 1.1f, 0.2f); }
                const int Voo = 40;
                int rodadas = Furia >= 1 ? 3 : 2;
                for (int r = 0; r < rodadas; r++)
                {
                    int ini = 10 + r * 50;
                    if (t == ini)
                    {
                        var vivasL = new List<int>();
                        foreach (int e in Atuais) if (Viva(e)) vivasL.Add(e);
                        if (vivasL.Count < 2) { reacaoA = reacaoB = -1; continue; }
                        reacaoA = vivasL[r % vivasL.Count];
                        reacaoB = vivasL[(r + 1) % vivasL.Count];
                        reacaoPonto = alvo.Center + alvo.velocity * 18f;
                        Tocar("golpe3", 0.9f, 0.1f * r);
                        foreach (int e in new[] { reacaoA, reacaoB })
                        {
                            Vector2 b = Boca(e);
                            Vfx.Estouro(b, CorElemento(e), 90f, 8, false);
                            Atirar(b, (reacaoPonto - b) / Voo, 26, SpriteElemento(e), FlagsElemento(e), 2f);
                        }
                    }
                    if (t > ini && t < ini + Voo && reacaoA >= 0 && !Main.dedServ)
                        Vfx.Carga(reacaoPonto, Color.Lerp(CorElemento(reacaoA), CorElemento(reacaoB), 0.5f), 90f, 1);
                    if (t == ini + Voo && reacaoA >= 0) Reagir(reacaoPonto, reacaoA, reacaoB);
                }
                if (t > 10 + rodadas * 50 + 60) Mudar(Andar);
                break;
            }
            case Rabo:
            {
                // Rabo: quem fica atrás dela leva uma varrida do rabo, do alto até rente ao chão, com uma onda e cascalho.
                // Na primeira ela vira de costas para o jogador; depois gira o corpo e varre o outro lado (três vezes na fase 3).
                Chao();
                NPC.velocity.X *= 0.85f;
                int ciclo = (int)(52 / R);
                int k = t % ciclo, i = t / ciclo;
                int varridas = Fase == 3 ? 3 : 2;
                if (k == 1 && i < varridas)
                {
                    if (i == 0) VirarPara(-dir);
                    else VirarPara(-NPC.direction);
                }
                Vector2 quadril = new(NPC.Center.X - Face * NPC.width * 0.36f, NPC.Bottom.Y - NPC.height * 0.3f);
                float atras = Face > 0 ? MathHelper.Pi : 0f;
                if (k == 1 && i < varridas)
                {
                    Aviso(new Vector2(quadril.X, NPC.Bottom.Y - 8f), 520f, atras, 4);
                    Tocar("golpe3", 1f, -0.5f);
                }
                if (k > 1 && k < 16 && i < varridas) Vfx.Carga(quadril, Vfx.Fuligem, 160f, 2);
                if (k == 16 && i < varridas)
                {
                    // varre de cima para baixo pelas costas
                    Corte(quadril, 360f, atras, 4, Face > 0 ? -1 : 1, -1, 38);
                    Onda(new Vector2(quadril.X, NPC.Bottom.Y - 10f), -Face * 10f * R, 0, 4, 28);
                    for (int s = 0; s < 5; s++)
                        Atirar(quadril, new Vector2(-Face * Main.rand.NextFloat(6f, 11f), -Main.rand.NextFloat(2f, 7f)), 22, 160 + s,
                            ProjChefe.Gravidade | NegroF, 1.2f);
                    Tremor(10f);
                    Vfx.Choque(quadril, Vfx.Fuligem, 600f, 20);
                }
                if (t >= ciclo * varridas + 6) Mudar(Andar);
                break;
            }
            case SoproFuligem:
            {
                // Sopro de fuligem: a boca única varre a arena com um sopro negro e grosso que fica no ar; quem fica dentro
                // do jato é cegado. O aviso mostra para onde ele começa.
                Chao();
                NPC.velocity.X *= 0.8f;
                Vector2 b = Boca(EFinal);
                if (t == 1)
                {
                    VirarPara(dir);
                    float mira = (alvo.Center - b).ToRotation();
                    soproIni = mira - Face * 0.8f;
                    soproFim = mira + Face * 0.5f;
                    Aviso(b, 1300f, soproIni, 6);
                    Tocar("golpe1", 1.2f, -0.6f);
                }
                if (t < 30) Vfx.Carga(b, Vfx.Fuligem, 200f, 4);
                if (t == 30) { Tremor(14f); Vfx.Estouro(b, Vfx.Fuligem, 160f, 18); }
                if (t >= 30 && t < 110)
                {
                    float s = (t - 30) / 80f;
                    float ang = soproIni + MathHelper.WrapAngle(soproFim - soproIni) * s;
                    Vfx.Labareda(b, ang.ToRotationVector2() * 15f, Vfx.Fuligem, 110f, 2);
                    if (t % 2 == 0)
                        Atirar(b, (ang + Main.rand.NextFloat(-0.08f, 0.08f)).ToRotationVector2() * Main.rand.NextFloat(11f, 15f) * R, 26, 208 + t % 8,
                            ProjChefe.Fumaca | NegroF, 2f);
                    if (!Main.dedServ)
                    {
                        Player lp = Main.LocalPlayer;
                        Vector2 d = lp.Center - b;
                        if (!lp.dead && d.Length() < 1150f && Math.Abs(MathHelper.WrapAngle(d.ToRotation() - ang)) < 0.22f)
                        {
                            lp.AddBuff(BuffID.Blackout, 90);
                            lp.AddBuff(ModContent.BuffType<FuligemNegra>(), 180);
                        }
                    }
                    if (t % 10 == 0) Tremor(3f);
                }
                if (t > 140) Mudar(Andar);
                break;
            }
            case Fornalha:
            {
                // Fornalha: puxa a fumaça de toda a arena para a boca (e o jogador junto, de leve) e depois sopra tudo de uma
                // vez numa nuvem enorme e quente que se espalha para todos os lados. Longe o bastante, a nuvem não alcança.
                Chao();
                NPC.velocity.X *= 0.8f;
                Vector2 b = Boca(EFinal);
                const int Puxa = 84;
                if (t == 1) { VirarPara(dir); Tocar("golpe4", 1.3f, -0.6f); }
                if (t < Puxa)
                {
                    if (!Main.dedServ)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            Vector2 o = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(500f, 950f);
                            Vfx.Soltar(Vfx.PFumacaEscura, b + o, -o / 32f, new Color(30, 22, 24) * 0.75f, Main.rand.NextFloat(70f, 120f), 32, -1.5f, 1f);
                        }
                        Player lp = Main.LocalPlayer;
                        float d = lp.Distance(b);
                        if (!lp.dead && d < 1500f && d > 60f)
                            lp.velocity += (b - lp.Center).SafeNormalize(Vector2.Zero) * 0.32f * (1f - d / 1500f);
                    }
                    if (t % 10 == 0) Tremor(2f + t / 20f);
                }
                if (t == Puxa)
                {
                    Tremor(24f);
                    Vfx.Clarao(Vfx.Fuligem, 0.4f);
                    Vfx.Estouro(b, Vfx.Fogo, 300f, 30);
                    Vfx.Choque(b, Vfx.Fuligem, 1300f, 40, 3);
                    Tocar("golpe2", 1.2f, -0.5f);
                    Explosao(b, 190f, 36);
                    // a nuvem enorme: dezenas de nuvens em todas as direções, umas rápidas e outras lentas, algumas em brasa
                    for (int i = 0; i < 40; i++)
                    {
                        float a = Main.rand.NextFloat(MathHelper.TwoPi);
                        int fl = ProjChefe.Fumaca | NegroF | (i % 4 == 0 ? ProjChefe.Queima : 0);
                        Atirar(b, a.ToRotationVector2() * Main.rand.NextFloat(2.5f, 9f) * R, 26, 208 + i % 8, fl, Main.rand.NextFloat(1.8f, 2.6f));
                    }
                    if (!Main.dedServ && Main.LocalPlayer.Distance(b) < 1600f) Main.LocalPlayer.AddBuff(BuffID.Darkness, 240);
                }
                if (t > Puxa && t < Puxa + 50 && t % 6 == 0)
                    Atirar(b, new Vector2(Main.rand.NextFloat(-7f, 7f), -Main.rand.NextFloat(6f, 12f)), 22, 184 + t % 8, ProjChefe.Gravidade | FogoF, 1.2f);
                if (t > Puxa + 70) Mudar(Andar);
                break;
            }
            case Nova:
            {
                // junta tudo na boca e solta três ondas: fogo, gelo e fuligem. Cada anel tem uma brecha, e a brecha gira.
                Chao();
                NPC.velocity.X *= 0.8f;
                Vector2 b = Boca(EFinal);
                if (t == 1) { VirarPara(dir); Tocar("golpe4", 1.3f, -0.5f); NPC.localAI[0] = Main.rand.NextFloat(MathHelper.TwoPi); NPC.netUpdate = true; }
                if (t < 44)
                {
                    Vfx.Carga(b, t % 3 == 0 ? Vfx.Fogo : t % 3 == 1 ? Vfx.Gelo : Vfx.Fuligem, 320f, 5);
                    if (t % 10 == 0) Tremor(3f + t / 8f);
                }
                for (int onda = 0; onda < 3; onda++)
                {
                    if (t != 46 + onda * 26) continue;
                    Color cor = onda == 0 ? Vfx.Fogo : onda == 1 ? Vfx.Gelo : Vfx.Fuligem;
                    Tremor(16f);
                    Tocar("golpe2", 1f, onda * 0.2f);
                    Vfx.Estouro(b, cor, 260f, 30);
                    Vfx.Choque(b, cor, 1300f, 36, 3);
                    Vfx.Clarao(cor, 0.3f);
                    int n = 26;
                    float brecha = NPC.localAI[0] + onda * 1.1f;
                    for (int i = 0; i < n; i++)
                    {
                        float a = MathHelper.TwoPi * i / n;
                        if (Math.Abs(MathHelper.WrapAngle(a - brecha)) < 0.42f) continue;   // a brecha por onde se passa
                        int spr = onda == 0 ? 192 + i % 8 : onda == 1 ? 168 + i % 8 : 160 + i % 8;
                        Atirar(b, a.ToRotationVector2() * (7.5f + onda) * R, 30, spr, onda == 0 ? FogoF : onda == 1 ? GeloF : NegroF, 1.7f);
                    }
                }
                if (t > 130) Mudar(Andar);
                break;
            }
        }
    }

    // ---- cabeças em camadas (tools/hidra_cabecas.py e tools/hidra_pescoco.py): nos quadros das fases 1 e 2 a folha
    // principal tem só o corpo, com os tocos dos pescoços. Cada cabeça tem a folha dela e é desenhada por cima do corpo,
    // na ponta do pescoço, enquanto vive. Cortar uma cabeça é só deixar de desenhar: fica o toco.
    const string Pasta = "Ruptura/Content/NPCs/Chefes/HidraDeFuligem/";
    // os quadros com camadas são os das fases 1 (0 a 46) e 2 (64 a 89), nessa ordem dentro das folhas das cabeças
    static int IndiceCamada(int quadro) => quadro < 47 ? quadro : quadro >= 64 && quadro < 90 ? quadro - 17 : -1;
    bool cabecasVistas;

    protected override bool QuadroRuim(int i) => i == 46;   // último quadro do segundo sopro: a arte muda de cor e de forma

    // Os quadros de transformação da folha têm as três cabeças pintadas. Para cabeça cortada não reaparecer, a troca
    // de fase usa o corpo sem cabeças (as vivas continuam soltas por cima) e só o fim da 2 para 3 usa a explosão pintada.
    int CorteFinal => DuracaoTransicao * 6 / 10;
    public override void FindFrame(int frameHeight)
    {
        if (Estado == Transicao && Fase <= 2)
        {
            int t = (int)Timer;
            int i;
            if (Fase == 1) i = F1Idle.Ini + t / 6 % F1Idle.N;
            else if (t < CorteFinal) i = F2Idle.Ini + t / 6 % F2Idle.N;
            else i = Trans23.Ini + 12 + Math.Min(4, (t - CorteFinal) * 5 / Math.Max(1, DuracaoTransicao - CorteFinal));
            NPC.frame = new Rectangle(i % Colunas * QL, i / Colunas * QA, QL, QA);
            return;
        }
        base.FindFrame(frameHeight);
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        base.PreDraw(spriteBatch, screenPos, drawColor);
        int quadro = NPC.frame.X / QL + NPC.frame.Y / QA * Colunas;
        int k = IndiceCamada(quadro);
        if (k < 0) return false;   // explosão da última transformação, fase 3 e morte: a arte é inteira
        int faseArte = quadro < 47 ? 1 : 2;
        int[] atuais = Atuais;
        foreach (int e in atuais) if (Viva(e)) cabecasVistas = true;

        float esc = NPC.scale * EscalaArte;
        Color cor = CorDesenho(drawColor);
        int face = Virado ? -1 : 1;
        Texture2D pesc = ModContent.Request<Texture2D>(Pasta + "HidraPescoco", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
        // de trás para a frente: a de cima, a de gelo e a de fogo
        foreach (int e in atuais)
        {
            int c = Camada(e);
            Vector2 toco = PosToco(NPC, c) + new Vector2(0f, NPC.gfxOffY);
            int idx = IndiceCabeca(e);
            Vector2 pivo = toco;
            float giro = 0f;
            if (idx >= 0 && Main.npc[idx].ModNPC is CabecaHidra cab && cab.Pronta) { pivo = cab.Pivo + new Vector2(0f, NPC.gfxOffY); giro = cab.Giro; }
            else if (idx < 0 && cabecasVistas)
            {
                // cortada: o toco fica em brasa da cor da cabeça, com fumaça e faíscas
                Color brasa = e == EGelo ? new Color(140, 220, 255) : e == EFogo ? new Color(255, 140, 50) : e == EFuligem ? new Color(170, 90, 255) : new Color(255, 230, 120);
                Vfx.Glow(toco, brasa, 14f * esc, 0.55f);
                if (!Main.gamePaused && Main.rand.NextBool(4))
                    Vfx.Soltar(Vfx.PFumacaEscura, toco, new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), -1.6f), new Color(40, 30, 30), 14f * esc, 40, 1.2f);
                if (!Main.gamePaused && Main.rand.NextBool(6))
                    Vfx.Soltar(Vfx.PFaisca, toco, Main.rand.NextVector2Circular(3f, 3f) + new Vector2(0, -1f), brasa, 6f * esc, 18);
                continue;
            }

            // pescoço: faixa de escamas numa curva que sai do toco no rumo do corpo e chega na nuca no rumo da cabeça
            Vector2 rumo = RumoPescoco(c);
            Vector2 dS = new(rumo.X * face, rumo.Y);
            Vector2 dP = dS.RotatedBy(giro);
            float dist = Vector2.Distance(toco, pivo);
            // mesmo recolhida há um palmo de pescoço: é ele que cobre o corte do toco
            {
                Vector2 a = toco - dS * 6f * esc, d = pivo + dP * 3f * esc;
                Vector2 b = a + dS * dist * 0.42f, cc = d - dP * dist * 0.42f;
                float comp = (Vector2.Distance(a, b) + Vector2.Distance(b, cc) + Vector2.Distance(cc, d) + Vector2.Distance(a, d)) * 0.5f;
                int n = Math.Max(2, (int)(comp / (2f * esc)) + 1);
                SpriteEffects fp = face == -1 ? SpriteEffects.FlipVertically : SpriteEffects.None;
                for (int i = 0; i < n; i++)
                {
                    float t = (i + 0.5f) / n, it = 1f - t;
                    Vector2 pos = it * it * it * a + 3f * it * it * t * b + 3f * it * t * t * cc + t * t * t * d;
                    Vector2 tg = 3f * it * it * (b - a) + 6f * it * t * (cc - b) + 3f * t * t * (d - cc);
                    if (tg.LengthSquared() < 0.001f) tg = dS;
                    spriteBatch.Draw(pesc, pos - screenPos, new Rectangle(i * 2 % 10, c * 24, 4, 24), cor, tg.ToRotation(), new Vector2(2f, 12f), esc, fp, 0f);
                }
            }

            // cabeça: a célula gira em volta da nuca
            Rectangle cel = CelulaCabeca[c];
            int x0 = c == 0 ? Recorte0 : 0;
            Texture2D tex = ModContent.Request<Texture2D>(Pasta + "HidraCabeca" + c, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
            Rectangle src = new(k % 13 * cel.Width + x0, k / 13 * cel.Height, cel.Width - x0, cel.Height);
            Vector2 piv = Pivo(faseArte, c) - new Vector2(x0, 0f);
            Vector2 origem = face == -1 ? new Vector2(src.Width - piv.X, piv.Y) : piv;
            spriteBatch.Draw(tex, pivo - screenPos, src, cor, giro, origem, esc, face == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }
        return false;
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaHidra>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in SaqueCatalogo.Regras(Origem.HidraDeFuligem, 1.5f)) normal.OnSuccess(r);
        normal.OnSuccess(ItemDropRule.Common(ItemID.SoulofFlight, 1, 10, 20));
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(HidraDeFuligem));
}

// Cabeça da Hidra. ai[0] = Hidra, ai[1] = elemento.
// Nas fases 1 e 2 cada cabeça tem vida própria, fica presa ao corpo pelo pescoço e se comporta como uma Devoradora de
// Homens: ronda virada para o jogador, recua e dá o bote até onde o pescoço alcança, e mira parada quando o golpe do
// corpo é o dela. Pode ser cortada, e cortada continua até a fase 3. O desenho (pescoço e cabeça) é feito pela Hidra,
// por cima do corpo. Na fase 3 a cabeça única (EFinal) é o ponto fraco: fica presa na arte e o dano vai para o corpo.
public class CabecaHidra : ModNPC, IOrigemLaser
{
    public override string Texture => ArteChefe.Vazio;
    static readonly Color[] Cores = { new(255, 230, 120), new(150, 230, 255), new(255, 140, 60), new(170, 120, 210), new(255, 120, 60) };
    int Elem => Math.Clamp((int)NPC.ai[1], 0, 4);
    bool Final => Elem == HidraDeFuligem.EFinal;
    public Vector2 OrigemDoLaser => !PegarChefe(out NPC c) ? NPC.Center : Final || !Pronta ? HidraDeFuligem.PosBoca(c, Elem) : BocaMundo(c);

    // estado do pescoço (cada lado calcula o seu a partir do corpo e do alvo)
    public bool Pronta;
    public Vector2 Pivo;      // a nuca no mundo
    public float Giro;        // giro do desenho da cabeça em volta da nuca
    Vector2 tocoVisto, miraBote;
    int faceVista;
    const int BoteRecuo = 20, BoteIda = 11, BoteSegura = 12;

    int Camada => HidraDeFuligem.Camada(Elem);

    // ponto da célula da cabeça → mundo
    Vector2 NoMundo(NPC c, Vector2 naCelula)
    {
        int fase = Math.Clamp((int)c.ai[3], 1, 2);
        int face = c.spriteDirection == -1 ? 1 : -1;
        Vector2 o = naCelula - HidraDeFuligem.Pivo(fase, Camada);
        return Pivo + new Vector2(o.X * face, o.Y).RotatedBy(Giro) * HidraDeFuligem.Esc;
    }
    public Vector2 BocaMundo(NPC c) => Pronta ? NoMundo(c, HidraDeFuligem.BocaCabeca(Math.Clamp((int)c.ai[3], 1, 2), Camada)) : HidraDeFuligem.PosBoca(c, Elem);

    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = NPC.height = (int)(26 * HidraDeFuligem.Esc);
        NPC.lifeMax = 9000;
        NPC.damage = 60;
        NPC.defense = 30;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit7;
        NPC.DeathSound = SoundID.NPCDeath8;
        NPC.aiStyle = -1;
        NPC.dontCountMe = true;
        NPC.npcSlots = 0f;
        NPC.value = 0;
        NPC.lavaImmune = true;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        float jogadores = 1f + 0.35f * Math.Max(0, numPlayers - 1);
        NPC.lifeMax = (int)(9000 * Escala.Vida * 0.8f * jogadores);
        NPC.damage = (int)(60 * Escala.Dano);
    }

    bool PegarChefe(out NPC c)
    {
        c = default;
        int i = (int)NPC.ai[0];
        if (i < 0 || i >= Main.maxNPCs) return false;
        c = Main.npc[i];
        return c.active && c.type == ModContent.NPCType<HidraDeFuligem>();
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.BossNoCheese;
        return !NPC.dontTakeDamage;
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Final) modifiers.FinalDamage *= 1.25f;   // a cabeça é o ponto fraco da última fase
    }

    public override void AI()
    {
        if (!PegarChefe(out NPC c)) { NPC.active = false; return; }
        int fase = Math.Max(1, (int)c.ai[3]);
        NPC.velocity = Vector2.Zero;
        NPC.dontTakeDamage = c.dontTakeDamage;
        NPC.ai[2]++;
        Color cor = Cores[Elem];
        if (Final)
        {
            Vector2 tamF = HidraDeFuligem.TamCabeca(fase, Elem) * HidraDeFuligem.Esc;
            NPC.width = (int)tamF.X;
            NPC.height = (int)tamF.Y;
            NPC.Center = HidraDeFuligem.PosCabeca(c, Elem);
            // vida emprestada do corpo: todo dano na cabeça vai para a Hidra
            NPC.realLife = c.whoAmI;
            NPC.lifeMax = c.lifeMax;
            NPC.life = Math.Max(1, c.life);
            NPC.defense = c.defense;
            Lighting.AddLight(NPC.Center, cor.R / 300f, cor.G / 300f, cor.B / 300f);
            return;
        }

        // fase 2: a cabeça do raio vira a da fuligem (a mesma cabeça, com a vida que tinha)
        if (Elem == HidraDeFuligem.ERaio && fase == 2)
        {
            NPC.ai[1] = HidraDeFuligem.EFuligem;
            NPC.netUpdate = true;
            Vfx.Estouro(NPC.Center, Vfx.Fuligem, 200f, 24);
            for (int n = 0; n < 8 && !Main.dedServ; n++)
                Vfx.Soltar(Vfx.PFumacaEscura, NPC.Center + Main.rand.NextVector2Circular(60f, 60f), new Vector2(Main.rand.NextFloat(-2f, 2f), -3f),
                    new Color(50, 25, 80) * 0.85f, 150f, 44, 3f);
        }

        int cam = Camada;
        int face = c.spriteDirection == -1 ? 1 : -1;
        float esc = HidraDeFuligem.Esc;
        Vector2 toco = HidraDeFuligem.PosToco(c, cam);
        float alcance = HidraDeFuligem.Alcance(cam);
        if (!Pronta)
        {
            Pronta = true;
            Pivo = toco; Giro = 0f; tocoVisto = toco; faceVista = face;
            NPC.localAI[0] = -(60 + cam * 55);   // os botes das três não saem juntos
        }
        // o corpo andou, pulou ou virou: o pescoço vai junto
        Pivo += toco - tocoVisto;
        tocoVisto = toco;
        if (face != faceVista)
        {
            Pivo = new Vector2(toco.X - (Pivo.X - toco.X), Pivo.Y);
            Giro = -Giro;
            faceVista = face;
        }

        Player alvo = Main.player[Math.Clamp(c.target, 0, Main.maxPlayers - 1)];
        // rumo até o jogador no espaço do corpo (x para a frente): o pescoço só estica para a frente e para cima,
        // nunca por dentro do próprio corpo
        Vector2 local = new((alvo.Center.X - toco.X) * face, alvo.Center.Y - toco.Y);
        float ang = MathF.Atan2(local.Y, local.X);
        float aMin = cam == 0 ? -2.2f : cam == 1 ? -1.35f : -0.65f;
        float aMax = cam == 0 ? 0.45f : cam == 1 ? 0.8f : 1.0f;
        ang = MathHelper.Clamp(ang, aMin, aMax);
        Vector2 dir = new(MathF.Cos(ang) * face, MathF.Sin(ang));
        float distJog = local.Length();

        int est = (int)c.ai[0];
        int tCorpo = (int)c.ai[1];
        bool recolher = est < 0 || est == 5;   // apresentação, troca de fase, morte e salto: fica junto do corpo
        bool minha = est == 4 || est == 10                                  // coro e tranca: todas
            || (est == 1 && Elem == HidraDeFuligem.EFogo) || (est == 2 && Elem == HidraDeFuligem.EGelo)
            || (est == 3 && Elem == HidraDeFuligem.ERaio) || (est == 7 && Elem == HidraDeFuligem.EFuligem);
        bool mordida = est == 6;

        Vector2 quer;
        float k = 0.09f;
        ref float bote = ref NPC.localAI[0];
        if (recolher)
        {
            quer = toco;
            k = 0.2f;
            if (bote > 0f) bote = -40f;
        }
        else if (minha)
        {
            // mira parada, com o pescoço meio esticado, para o golpe sair de onde o jogador vê
            quer = toco + dir * alcance * 0.5f;
            k = 0.14f;
            if (bote > 0f) bote = -30f;
        }
        else
        {
            // ronda: balança e se inclina para o jogador
            float onda = NPC.ai[2] * 0.045f + cam * 2.1f;
            Vector2 lado = new(-dir.Y, dir.X);
            quer = toco + dir * alcance * (0.3f + 0.08f * MathF.Sin(onda * 0.7f)) + lado * MathF.Sin(onda) * 9f * esc;
            bote++;
            int espera = mordida ? 26 : 150 - Math.Min(60, (int)(Escala.Ritmo * 20f));
            if (bote >= espera)
            {
                int tb = (int)bote - espera;
                if (tb == 0)
                {
                    // só dá o bote se o jogador estiver ao alcance
                    if (distJog > alcance + 70f * esc) bote = espera - 30;
                    else
                    {
                        miraBote = dir;
                        if (!Main.dedServ) Terraria.Audio.SoundEngine.PlaySound(SoundID.Item20, NPC.Center);
                    }
                }
                if (tb < BoteRecuo)
                {
                    // recua e treme: é o aviso
                    quer = toco - miraBote * alcance * 0.12f + Main.rand.NextVector2Circular(2f, 2f) * esc;
                    k = 0.22f;
                    if (tb < BoteRecuo - 6) miraBote = Vector2.Lerp(miraBote, dir, 0.2f).SafeNormalize(dir);
                    if (!Main.dedServ && tb % 3 == 0) Vfx.Soltar(Vfx.PGlow, NPC.Center, Vector2.Zero, cor, NPC.width * 1.1f, 8);
                }
                else if (tb < BoteRecuo + BoteIda + BoteSegura)
                {
                    quer = toco + miraBote * alcance;
                    k = 0.42f;
                    if (tb == BoteRecuo && !Main.dedServ)
                        Terraria.Audio.SoundEngine.PlaySound(SoundID.Item71, NPC.Center);
                }
                else bote = mordida ? 8f : -Main.rand.Next(0, 50);
            }
        }
        Pivo = Vector2.Lerp(Pivo, quer, k);
        Vector2 fio = Pivo - toco;
        if (fio.Length() > alcance) Pivo = toco + fio * (alcance / fio.Length());

        // a cabeça olha para o jogador, até onde o pescoço deixa
        Vector2 meio = NoMundo(c, HidraDeFuligem.MeioCabeca(fase, cam));
        Vector2 olhar = new((alvo.Center.X - meio.X) * face, alvo.Center.Y - meio.Y);
        float giroQuer = recolher ? 0f : MathHelper.Clamp(MathF.Atan2(olhar.Y, Math.Max(40f, olhar.X)), -0.85f, 0.85f) * face;
        Giro = MathHelper.Lerp(Giro, giroQuer, 0.12f);

        Vector2 tam = HidraDeFuligem.TamCabeca(fase, Elem) * esc;
        NPC.width = (int)tam.X;
        NPC.height = (int)tam.Y;
        NPC.Center = NoMundo(c, HidraDeFuligem.MeioCabeca(fase, cam));
        Lighting.AddLight(NPC.Center, cor.R / 300f, cor.G / 300f, cor.B / 300f);
        // a cabeça da fuligem solta a fumaça que antes era pintada
        if (Elem == HidraDeFuligem.EFuligem && !Main.dedServ && NPC.ai[2] % 3 == 0)
            Vfx.Soltar(Vfx.PFumacaEscura, HidraDeFuligem.PosChamine(c) + Main.rand.NextVector2Circular(14f, 8f),
                new Vector2(-face * Main.rand.NextFloat(0.8f, 2.2f), -Main.rand.NextFloat(2.6f, 4.2f)), new Color(50, 25, 80) * 0.85f, 90f, 70, 3.6f, 0.985f);
    }

    public override void OnKill()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Final) return;
        int tipo = ModContent.NPCType<FilhoteDeFuligem>();
        for (int k = 0; k < 2; k++)
            if (UtilV2.Contar(tipo) < 6)
                NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, tipo, 0, NPC.ai[0], Main.rand.NextFloat(MathHelper.TwoPi));
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        int poeira = Elem switch { 0 => DustID.Electric, 1 => DustID.IceTorch, 3 => DustID.Smoke, _ => DustID.Torch };
        bool morreu = NPC.life <= 0 && !Final;
        int n = morreu ? 45 : 4;
        for (int i = 0; i < n; i++)
        {
            Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, poeira, hit.HitDirection * 3f, -2f, 0, default, morreu ? 2f : 1.3f);
            d.noGravity = true;
            if (morreu) d.velocity *= 3f;
        }
        Vfx.Soltar(Vfx.PFaisca, NPC.Center + Main.rand.NextVector2Circular(NPC.width, NPC.height) * 0.4f,
            new Vector2(hit.HitDirection * Main.rand.NextFloat(3f, 8f), -Main.rand.NextFloat(2f, 6f)), Cores[Elem], 60f, 12, 0f, 0.92f);
        if (morreu)
        {
            Vfx.Estouro(NPC.Center, Cores[Elem], 220f, 30);
            Vfx.Choque(NPC.Center, Cores[Elem], 700f, 28, 2);
            Vfx.Clarao(Cores[Elem], 0.3f);
        }
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        // brilho do elemento para o jogador saber onde bater
        float pulso = 0.6f + 0.25f * (float)Math.Sin(NPC.ai[2] * 0.12f);
        Vfx.Glow(NPC.Center, Cores[Elem], NPC.width * 0.75f, 0.4f * pulso);
        return false;
    }
}

// Filhote de fuligem: serpente pequena que voa em volta do jogador e cospe fogo preto.
public class FilhoteDeFuligem : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/HidraDeFuligem/HidraDeFuligemLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<HidraDeFuligem>();
    protected override int Poeira => DustID.Torch;
    protected override float EscalaArte => Porte.Lacaio(HidraDeFuligem.Esc);

    public override void SetDefaults()
    {
        NPC.width = (int)(33 * Porte.Lacaio(HidraDeFuligem.Esc)); NPC.height = (int)(28 * Porte.Lacaio(HidraDeFuligem.Esc));
        NPC.lifeMax = 1100; NPC.damage = 54; NPC.defense = 20;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.3f;
        NPC.HitSound = SoundID.NPCHit1; NPC.DeathSound = SoundID.NPCDeath1;
        NPC.aiStyle = -1;
        NPC.lavaImmune = true;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        float ang = NPC.ai[1] + NPC.ai[2] * 0.018f;
        Vector2 quer = p.Center + ang.ToRotationVector2() * (300f + 60f * (float)Math.Sin(NPC.ai[2] * 0.04f));
        NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.05f, 0.12f);
        NPC.spriteDirection = p.Center.X > NPC.Center.X ? -1 : 1;
        if ((NPC.ai[2] + (int)(NPC.ai[1] * 30)) % 130 == 0)
        {
            Atacando = true;
            quadroAtaque = 0;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * 9f,
                    ModContent.ProjectileType<ProjChefe>(), Escala.Proj(24), 0f, Main.myPlayer, 160 + Main.rand.Next(8),
                    ProjChefe.Fuligem | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.3f);
        }
        Lighting.AddLight(NPC.Center, 0.6f, 0.3f, 0.1f);
        if (!Main.dedServ && Main.rand.NextBool(4))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Smoke, 0, -1f, 120, default, 1.1f).noGravity = true;
    }
}
