using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Cajados;

// 0.7.3: os grimórios de Necromante. Cada leitura chama um fantasma translúcido de um chefe, do tamanho do lacaio do cajado.
// 0.8.0k: o fantasma virou lacaio: ocupa 1 espaço, fica 30 s, mira sozinho o inimigo mais perto (ou o marcado) e repete
// o golpe dele: o terrestre aparece no chão perto do alvo, o que voa aparece no ar; entre um golpe e outro ele volta para
// perto do dono. Cada grimório tem um golpe só dele (tabela em FantasmaGolpes.cs) e só cabe um fantasma de cada chefe.
// Roda como um modo do ProjEfeito (EstiloProj.Fantasma): nenhum tipo novo de projétil. ai[1] = item, ai[2] = golpe.
// O estado fica em ProjEfeito.MExtra. Os tiros do golpe são "balas" desenhadas e movidas aqui dentro, e o acerto passa
// pelo Colliding do projétil (formas da vez: círculos e cápsulas), então crítico, classe e gatilhos da arma valem.
public static partial class FantasmaChefe
{
    // ------------------------------------------------------------------ tabelas
    public static readonly string[] GolpePt =
    {
        "Lança-chamas da Sucata", "Mergulho na Chama", "Cânone de Cristal", "Duna", "Rebobinar", "Procissão das Lanternas",
        "Badalada Submersa", "Investida da Nevasca", "Marionete do Véu", "Estocada do Limiar", "Prisma dos Espelhos", "Prisão de Luz",
        "Reação das Três Goelas", "Chuva da Forja", "Rolar das Duas Chagas", "Anel das Fadas", "Sombra do Abutre", "Totalidade",
        "Prisma Vivo", "Abalo", "Bordada Fantasma", "Serras Primevas", "Buraco Negro", "Raio do Olho Verdadeiro", "Bote da Irmã",
        "Martelo de Porcelana", "Ponto Cruz", "Laço do Primeiro Fio",
    };
    public static readonly string[] GolpeEn =
    {
        "Scrap Flamethrower", "Flame Dive", "Crystal Canon", "Dune", "Rewind", "Lantern Procession", "Sunken Toll", "Blizzard Charge",
        "Puppet of the Veil", "Threshold Thrust", "Mirror Prism", "Prison of Light", "Three-Throat Reaction", "Forge Rain",
        "Twin Plague Roll", "Fairy Ring", "Vulture's Shadow", "Totality", "Living Prism", "Upheaval", "Ghost Broadside",
        "Primeval Saws", "Black Hole", "True Eye Ray", "Sister's Pounce", "Porcelain Gavel", "Cross-Stitch", "First Thread Lasso",
    };
    public static readonly string[] DescPt =
    {
        "cospe fogo em cone por quase um segundo", "mergulha em chamas até o alvo e estoura em mariposas de fogo",
        "três notas no compasso e uma coluna de cristal", "uma onda de areia corre pelo chão",
        "pérolas param no tempo e voltam pelo mesmo caminho", "lanternas caem em fila e soltam almas que perseguem",
        "bate o sino no chão e gêiseres perseguem o inimigo", "investe rente ao chão, empurra e congela",
        "é puxado pelas cordas em três trancos, mordendo", "uma estocada de fogo que deixa a linha acesa",
        "três espelhos cruzam feixes no alvo", "uma gaiola de luz prende e esmaga", "fogo, gelo e raio se juntam e reagem",
        "três marteladas lançam metal derretido", "rola pelo chão deixando rastro rubro e roxo", "um anel de cogumelos e esporos se abre",
        "chovem penas só dentro da sombra dele", "o eclipse cobre o alvo, queima e explode", "um feixe se parte num leque de arco-íris",
        "um pisão abre o chão e joga os inimigos para cima", "quatro balas de canhão e uma bala encadeada",
        "serras de latão que quicam pelo terreno", "puxa os inimigos e estoura em supernova", "um raio que varre e deixa brasas",
        "a irmã salta no alvo e fecha um casulo", "um martelo gigante bate no alvo", "agulhas cruzam em X e deixam fios",
        "um laço de ouro aperta e os nós explodem",
    };
    public static readonly string[] DescEn =
    {
        "breathes a cone of fire for almost a second", "dives in flames to the target and bursts into fire moths",
        "three notes on the beat and a crystal column", "a wave of sand runs along the ground",
        "pearls freeze in time and fly back the same way", "lanterns fall in a row and release homing souls",
        "strikes its bell on the ground and geysers chase the enemy", "charges along the ground, pushing and freezing",
        "is jerked by its strings in three lunges, biting", "a fiery thrust that leaves the line burning",
        "three mirrors cross beams at the target", "a cage of light traps and crushes", "fire, ice and lightning meet and react",
        "three hammer blows hurl molten metal", "rolls along the ground leaving a red and purple trail", "a ring of mushrooms and spores spreads out",
        "feathers rain only inside its shadow", "the eclipse covers the target, burns and explodes", "a beam splits into a rainbow fan",
        "a stomp splits the ground and launches enemies upward", "four cannonballs and a chain shot",
        "brass saws that bounce across the terrain", "pulls enemies in and bursts into a supernova", "a sweeping ray that leaves embers",
        "the sister pounces on the target and closes a cocoon", "a giant gavel slams the cursor", "needles cross in an X and leave threads",
        "a golden lasso tightens and its knots explode",
    };
    static readonly string[] NomePt =
    {
        "Ferromandíbula", "Mariposa da Vela Morta", "Coro de Quartzo", "Escaravelho das Areias Tecidas", "Mãe das Marés Paradas",
        "Lanterneira", "Sineiro Afogado", "Matriarca da Geada Muda", "Leviatã de Cordas", "Cavaleiro do Limiar", "Rainha Espelho",
        "Carcereiro do Véu", "Hidra de Fuligem", "Ferreiro Cego", "Chaga Bifronte", "Rainha Micélia", "Arauto da Cicatriz",
        "Eclipse Vivo", "Serpente de Vidro", "Colosso Petrificado", "Almirante Afogado", "Engrenagem Primeva", "Estrela Devoradora",
        "Senhor da Lua Restaurado", "Fiandeiros", "Juiz Sem Fio", "Tecelã Sem Rosto", "Primeiro Fio",
    };

    // recarga do acerto (ticks) e quantos acertos o golpe dá num alvo só, para o total da leitura ficar em 125% do dano
    static readonly int[] Recarga = { 8, 10, 8, 12, 9, 9, 8, 12, 6, 10, 8, 12, 10, 10, 10, 12, 8, 12, 9, 10, 9, 8, 10, 8, 10, 10, 10, 10 };
    static readonly float[] Acertos = { 6f, 3f, 5f, 2.5f, 3.5f, 4f, 4f, 1.6f, 3f, 4f, 4f, 5f, 6f, 5f, 3f, 6f, 6f, 6f, 3f, 2.5f, 5f, 4f, 7f, 3f, 3f, 3f, 4f, 4f };

    // o chefe de cada origem; as origens de bioma usam o chefe do mesmo lugar
    public static int ChefeDe(Origem o) => o switch
    {
        Origem.Ferromandibula or Origem.PantanoDeFerrugem => 0,
        Origem.MariposaDaVelaMorta => 1,
        Origem.CoroDeQuartzo or Origem.GeodoUivante => 2,
        Origem.EscaravelhoDasAreias => 3,
        Origem.MaeDasMaresParadas or Origem.SonhoAfogado => 4,
        Origem.Lanterneira or Origem.MasmorraESonhoPreHardmodeTardio => 5,
        Origem.SineiroAfogado => 6,
        Origem.MatriarcaDaGeada => 7,
        Origem.LeviataDeCordas => 8,
        Origem.CavaleiroDoLimiar => 9,
        Origem.RainhaEspelho => 10,
        Origem.CarcereiroDoVeu => 11,
        Origem.HidraDeFuligem => 12,
        Origem.FerreiroCego or Origem.ForjaSemSol => 13,
        Origem.ChagaBifronte => 14,
        Origem.RainhaMicelia => 15,
        Origem.ArautoDaCicatriz => 16,
        Origem.EclipseVivo => 17,
        Origem.SerpenteDeVidro => 18,
        Origem.ColossoPetrificado or Origem.FlorestaPetrificada => 19,
        Origem.AlmiranteAfogado => 20,
        Origem.EngrenagemPrimeva => 21,
        Origem.CicatrizCeleste => 22,
        Origem.SenhorDaLuaRestaurado => 23,
        Origem.Fiandeiros => 24,
        Origem.TearVazio => 25,
        Origem.TeceloaSemRosto => 26,
        Origem.PrimeiroFio => 27,
        _ => 0,
    };

    // a leitura é lenta e pesada: o tempo de uso dobra (48 a 66 ticks) e o dano sobe na mesma conta
    public static int Uso(DefItem d) => Math.Clamp(d.Uso * 2, 48, 66);

    public static string Nome(int c)
    {
        DefCajado d = Cajados.Def(c);
        try
        {
            if (d != null && ModContent.TryFind("Ruptura", d.Chefe, out ModNPC m))
            {
                string s = m.DisplayName.Value;
                if (!string.IsNullOrEmpty(s) && !s.StartsWith("Mods.")) return s;
            }
        }
        catch (Exception) { }
        return NomePt[Math.Clamp(c, 0, NomePt.Length - 1)];
    }

    // ------------------------------------------------------------------ estado
    sealed class Bala
    {
        public Vector2 Pos, Vel, Ini;
        public float R, Esc = 1f, Rot, Giro, Grav, K, Cresce, Arrasto = 1f;
        public int Spr, Vida, Tipo, Q, Batidas, N2;
        public Color Cor = Color.White;
        public bool Viva = true, Quica, Bateu, Parada;
        public Bala Ligada;
    }

    struct Forma { public Vector2 A, B; public float R; }

    sealed class Fan
    {
        public int C, G, T, AtkT = -1, FimCorpo = 60, Duracao = 80, Lado = 1, N, Vida, Fase, Cd = 20, AlvoN = -1;
        public bool Irma, Voltou = true;
        public Bala Ref, Ref2;
        public DefCajado D;
        public bool Terr, AtkLoop, Andando;
        public float Esc, Hc, Ang, Alfa, Rot, Pulo, A, B;
        public Vector2 Pos, Alvo, Mira, Perp, P1, P2, P3;
        public Vector2[] Pts;
        public float[] Fs;
        public readonly List<Bala> Balas = new();
        public readonly List<Forma> Formas = new();
        public Vector2 Pe => Pos + new Vector2(0f, Hc * 0.46f);
        public void PorPe(Vector2 pe) => Pos = pe - new Vector2(0f, Hc * 0.46f);
    }

    static Fan Estado(ProjEfeito e) => e.MExtra as Fan;

    // ------------------------------------------------------------------ invocar (do item)
    public const int VidaLacaio = 1800;   // 30 s

    static bool EhFantasma(Projectile q) => q.active && q.type == Estilo.TipoEfeito && (int)q.ai[0] == EstiloProj.Fantasma;

    // um fantasma de cada chefe por vez (o grimório não lê se o chefe dele já estiver invocado)
    public static bool Invocado(Player p, int chefe)
    {
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == p.whoAmI && EhFantasma(q) && ChefeDoGolpe((int)q.ai[2]) == chefe) return true;
        return false;
    }

    public static bool PodeLer(Player p, DefItem d) => !Invocado(p, ChefeDoGolpe(GolpeDe(d)));

    // ocupa 1 espaço de lacaio: sem espaço, o fantasma mais antigo vai embora (depois os servos de meio espaço)
    static void AbrirEspaco(Player p)
    {
        float usado = 0f;
        foreach (Projectile q in Main.ActiveProjectiles) if (q.owner == p.whoAmI && q.minion) usado += q.minionSlots;
        for (int guarda = 0; guarda < 20 && usado + 1f > p.maxMinions + 0.01f; guarda++)
        {
            Projectile velho = default;
            int idade = -1;
            foreach (Projectile q in Main.ActiveProjectiles)
                if (q.owner == p.whoAmI && EhFantasma(q) && q.ModProjectile is ProjEfeito pe && pe.MExtra is Fan fv && fv.Vida > idade) { velho = q; idade = fv.Vida; }
            if (velho.IsNull) break;
            usado -= velho.minionSlots;
            velho.Kill();
        }
        if (usado + 1f > p.maxMinions + 0.01f) ProjServo.AbrirEspaco(p, 1f);
    }

    public static void Invocar(Player p, DefItem d, int item, int dano, float recuo)
    {
        if (p.whoAmI != Main.myPlayer) return;
        int g = GolpeDe(d);
        DefG dg = Golpes[g];
        if (Cajados.Def(dg.C) == null || Invocado(p, dg.C)) return;
        AbrirEspaco(p);
        int lado = p.direction < 0 ? -1 : 1;
        Vector2 pos = p.Center + new Vector2(-lado * 70f, -70f);
        int k = (int)Math.Max(1f, dano * 1.25f / dg.Ac);
        Estilo.Novo(p, EstiloProj.Fantasma, pos, Vector2.Zero, k, item, g, ItemGerado.Classe(d.Grupo, d.Familia), true, recuo);
        SonsItens.Classe("servo_erguido", pos, 0.55f, -0.2f);
    }

    // ------------------------------------------------------------------ nascer
    public static void Nascer(ProjEfeito e)
    {
        Projectile pr = e.Projectile;
        int g = Math.Clamp((int)pr.ai[2], 0, Golpes.Count - 1);
        pr.timeLeft = VidaLacaio + 300;
        pr.Resize(40, 40);
        pr.friendly = true;
        pr.penetrate = -1;
        pr.tileCollide = false;
        pr.usesLocalNPCImmunity = true;
        pr.localNPCHitCooldown = Golpes[g].Rec;
        pr.minion = true;
        pr.minionSlots = 1f;
    }

    static Fan Iniciar(ProjEfeito e)
    {
        Projectile pr = e.Projectile;
        int g = Math.Clamp((int)pr.ai[2], 0, Golpes.Count - 1);
        int c = Golpes[g].C;
        DefCajado d = Cajados.Def(c);
        if (d == null) return null;
        var f = new Fan { G = g, C = c, D = d, Terr = d.Terrestre };
        f.Esc = d.Tam / Math.Max(d.L, d.A) * 1.1f;
        f.Hc = d.A * f.Esc;
        f.Pos = pr.Center;
        f.Lado = Main.player[pr.owner].direction < 0 ? -1 : 1;
        f.Alvo = f.Pos + new Vector2(f.Lado * 100f, 0f);
        f.Mira = new Vector2(f.Lado, 0f);
        f.Perp = f.Mira.RotatedBy(MathHelper.PiOver2);
        pr.timeLeft = VidaLacaio + 300;
        pr.usesLocalNPCImmunity = true;
        pr.localNPCHitCooldown = Golpes[g].Rec;
        pr.friendly = true;
        pr.penetrate = -1;
        pr.minion = true;
        pr.minionSlots = 1f;
        return f;
    }

    // zera o que os golpes guardam antes de cada repetição
    static void Recomecar(Fan f)
    {
        f.T = 0; f.AtkT = -1; f.AtkLoop = false; f.FimCorpo = 60; f.Duracao = 80; f.N = 0;
        f.Andando = false; f.Irma = false; f.Rot = 0f; f.Pulo = 0f; f.A = 0f; f.B = 0f;
        f.P1 = f.P2 = f.P3 = Vector2.Zero; f.Fs = null; f.Ref = null; f.Ref2 = null;
        if (f.C != 18) f.Pts = null;
    }

    static NPC AlvoDe(Player dono)
    {
        if (dono.HasMinionAttackTargetNPC)
        {
            NPC m = Main.npc[dono.MinionAttackTargetNPC];
            if (m.CanBeChasedBy() && Vector2.Distance(m.Center, dono.Center) < 1400f) return m;
        }
        return Motor.MaisPerto(dono.Center, 820f, -1);
    }

    // começa uma repetição: o fantasma some de perto do dono e aparece perto do alvo
    static void Comecar(Fan f, NPC alvo, Player dono)
    {
        Vector2 a = alvo.Center + alvo.velocity * 6f;
        if (f.Alfa > 0.2f && !Main.dedServ) Vfx.Estouro(f.Pos, CorFantasma(f), 18f, 5, false);
        Recomecar(f);
        int lado = a.X >= dono.Center.X ? 1 : -1;
        Vector2 pos;
        if (f.Terr)
        {
            float dist = 120f + f.Hc * 0.35f;
            float x = a.X - lado * dist;
            if (Solido(new Vector2(x, a.Y - 20f))) x = a.X - lado * dist * 0.5f;
            float y = ChaoY(x, Math.Min(a.Y, dono.Center.Y) - 40f, -1f);
            if (y < 0f)
            {
                x = dono.Center.X - lado * 60f;
                y = ChaoY(x, dono.Center.Y - 40f, dono.Bottom.Y);
            }
            pos = new Vector2(x, y - f.Hc * 0.46f);
        }
        else
        {
            Vector2 o = f.C switch
            {
                17 => new Vector2(-lado * 200f, -200f),
                23 => new Vector2(-lado * 170f, -150f),
                20 or 21 or 22 => new Vector2(-lado * 160f, -140f),
                _ => new Vector2(-lado * 140f, -110f),
            };
            pos = a + o;
        }
        f.Pos = pos;
        f.Alvo = a;
        f.AlvoN = alvo.whoAmI;
        f.Lado = a.X >= pos.X ? 1 : -1;
        f.Mira = (a - pos).SafeNormalize(new Vector2(f.Lado, 0f));
        f.Ang = f.Mira.ToRotation();
        f.Perp = f.Mira.RotatedBy(MathHelper.PiOver2);
        if (f.C == 18)
        {
            f.Pts = new Vector2[7];
            for (int i = 0; i < 7; i++) f.Pts[i] = f.Pos - f.Mira * (i + 1) * f.Hc * 0.5f;
        }
        f.Alfa = 0f;
        f.Fase = 1;
    }

    // entre os golpes: volta para perto do dono, aparece devagar e espera o próximo alvo
    static void Seguir(Fan f, Projectile pr, Player dono, bool acabou)
    {
        f.Andando = false; f.AtkT = -1; f.Pulo = 0f; f.Rot = 0f; f.Irma = false;
        int idx = 0;
        foreach (Projectile q in Main.ActiveProjectiles) if (q.owner == pr.owner && EhFantasma(q) && q.whoAmI < pr.whoAmI) idx++;
        Vector2 casa = dono.Center + new Vector2(-dono.direction * (46f + f.Hc * 0.35f + idx * 58f), -54f - f.Hc * 0.2f + MathF.Sin(f.Vida * 0.05f + idx) * 6f);
        if (!f.Voltou) { f.Voltou = true; f.Pos = casa; f.Alfa = 0f; }
        if (Vector2.Distance(f.Pos, casa) > 1200f) f.Pos = casa;
        Vector2 antes = f.Pos;
        f.Pos = Vector2.Lerp(f.Pos, casa, 0.1f);
        if (Math.Abs(f.Pos.X - antes.X) > 0.6f) f.Lado = f.Pos.X > antes.X ? 1 : -1;
        else f.Lado = dono.direction < 0 ? -1 : 1;
        if (f.C == 18)
        {
            if (f.Pts == null) { f.Pts = new Vector2[7]; for (int i = 0; i < 7; i++) f.Pts[i] = f.Pos; }
            f.Ang = f.Lado > 0 ? 0f : MathHelper.Pi;
            Vector2 ant = f.Pos;
            for (int i = 0; i < f.Pts.Length; i++)
            {
                Vector2 alvoG = ant + new Vector2(-f.Lado * f.Hc * 0.45f, MathF.Sin(f.Vida * 0.1f - i * 0.8f) * 8f);
                f.Pts[i] = Vector2.Lerp(f.Pts[i], alvoG, 0.35f);
                ant = f.Pts[i];
            }
        }
        f.Alfa = acabou ? Math.Max(0f, f.Alfa - 1f / 16f) : Math.Min(1f, f.Alfa + 1f / 14f);
        f.T++;
        if (acabou) return;
        if (f.Cd > 0) { f.Cd--; return; }
        if (f.Balas.Count > 0) return;
        NPC alvo = AlvoDe(dono);
        if (alvo.IsNull) return;
        Comecar(f, alvo, dono);
    }

    // ------------------------------------------------------------------ IA
    public static void AI(ProjEfeito e)
    {
        Projectile pr = e.Projectile;
        float antes = Regua.Abrir(1f);
        try
        {
            Fan f = Estado(e);
            if (f == null)
            {
                f = Iniciar(e);
                if (f == null) { pr.Kill(); return; }
                e.MExtra = f;
                Chegada(f);
            }
            Player dono = Main.player[pr.owner];
            if (!dono.active || dono.dead) { pr.Kill(); return; }
            pr.minion = true;
            pr.minionSlots = 1f;
            pr.velocity = Vector2.Zero;
            f.Formas.Clear();
            f.Vida++;
            bool acabou = f.Vida >= VidaLacaio;
            if (f.Fase == 1)
            {
                int t = f.T;
                f.Alfa = t < 14 ? t / 14f : t >= f.FimCorpo ? Math.Max(0f, 1f - (t - f.FimCorpo) / 16f) : 1f;
                if (t == 0) Chegada(f);
                Executar(f, t);
                f.T++;
                if (f.T >= f.Duracao || f.T > 400)
                {
                    f.Fase = 0; f.T = 0; f.Cd = 26; f.Voltou = false;
                    f.Andando = false; f.AtkT = -1; f.Pulo = 0f; f.Rot = 0f;
                }
            }
            else Seguir(f, pr, dono, acabou);
            MoverBalas(f);
            pr.Center = f.Pos;
            if (f.Alfa > 0.05f)
            {
                Lighting.AddLight(f.Pos, CorFantasma(f).ToVector3() * 0.5f * f.Alfa);
                if (Main.rand.NextBool(3))
                    Vfx.Soltar(Vfx.PFumaca, f.Pos + Main.rand.NextVector2Circular(f.Hc * 0.3f, f.Hc * 0.3f), new Vector2(0f, -1.1f),
                        CorFantasma(f) * (0.22f * f.Alfa), 30f, 32, 1f, 0.96f);
            }
            if (acabou && f.Fase == 0 && f.Alfa <= 0.01f && f.Balas.Count == 0) { pr.Kill(); return; }
            if (f.Vida > VidaLacaio + 420) { pr.Kill(); return; }
            pr.timeLeft = Math.Max(pr.timeLeft, 5);
        }
        finally { Regua.Fechar(antes); }
    }

    static void Executar(Fan f, int t)
    {
        if (f.G >= 28) { Golpes[f.G].Fn?.Invoke(f, t); return; }
        switch (f.G)
        {
            case 0: Ferro(f, t); break;
            case 1: Mariposa(f, t); break;
            case 2: Coro(f, t); break;
            case 3: Escaravelho(f, t); break;
            case 4: Mae(f, t); break;
            case 5: Lanterneira(f, t); break;
            case 6: Sineiro(f, t); break;
            case 7: Matriarca(f, t); break;
            case 8: Leviata(f, t); break;
            case 9: Cavaleiro(f, t); break;
            case 10: Espelho(f, t); break;
            case 11: Carcereiro(f, t); break;
            case 12: Hidra(f, t); break;
            case 13: Ferreiro(f, t); break;
            case 14: Chaga(f, t); break;
            case 15: Micelia(f, t); break;
            case 16: Arauto(f, t); break;
            case 17: Eclipse(f, t); break;
            case 18: Serpente(f, t); break;
            case 19: Colosso(f, t); break;
            case 20: Almirante(f, t); break;
            case 21: Engrenagem(f, t); break;
            case 22: Estrela(f, t); break;
            case 23: Lua(f, t); break;
            case 24: Fiandeiros(f, t); break;
            case 25: Juiz(f, t); break;
            case 26: Teceloa(f, t); break;
            default: PrimeiroFio(f, t); break;
        }
    }

    static void Chegada(Fan f)
    {
        Color c = CorFantasma(f);
        Vfx.Estouro(f.Pos, c, 30f, 10);
        Vfx.Choque(f.Pos, c, f.Hc * 0.6f, 22);
        for (int i = 0; i < 10; i++)
            Vfx.Soltar(Vfx.PFumaca, f.Pos + Main.rand.NextVector2Circular(f.Hc * 0.4f, f.Hc * 0.4f), Main.rand.NextVector2Circular(1.5f, 1.5f) + new Vector2(0f, -1f),
                c * 0.35f, 44f, 40, 1.2f, 0.95f);
    }

    // ------------------------------------------------------------------ utilidades
    static Color CorFantasma(Fan f) => Color.Lerp(f.D.Cor, new Color(170, 255, 230), 0.45f);

    static bool Solido(Vector2 p)
    {
        int x = (int)(p.X / 16f), y = (int)(p.Y / 16f);
        return x > 1 && y > 1 && x < Main.maxTilesX - 2 && y < Main.maxTilesY - 2 && WorldGen.SolidTile(x, y);
    }

    // o chão abaixo de (x, y); dentro da rocha, sobe até achar o topo. Sem chão perto: devolve `sem`
    static float ChaoY(float x, float y, float sem)
    {
        int tx = (int)(x / 16f), ty = (int)(y / 16f);
        if (tx < 2 || tx > Main.maxTilesX - 3) return sem;
        if (Solido(new Vector2(x, y)))
        {
            for (int i = 0; i < 12 && ty > 2; i++) { ty--; if (!WorldGen.SolidTile(tx, ty)) return (ty + 1) * 16f; }
            return sem;
        }
        for (int i = 0; i < 45 && ty < Main.maxTilesY - 10; i++, ty++)
            if (ty > 1 && WorldGen.SolidTile(tx, ty)) return ty * 16f;
        return sem;
    }

    static float ChaoY(float x, float y) => ChaoY(x, y, y);
    static Vector2 NoChao(Vector2 p) => new Vector2(p.X, ChaoY(p.X, p.Y - 40f, p.Y));

    static void Area(Fan f, Vector2 c, float r) => f.Formas.Add(new Forma { A = c, B = c, R = r });
    static void Linha(Fan f, Vector2 a, Vector2 b, float r) => f.Formas.Add(new Forma { A = a, B = b, R = r });

    static Bala Tiro(Fan f, Vector2 pos, Vector2 vel, int spr, float esc, float r, int vida, int tipo = 0)
    {
        var b = new Bala { Pos = pos, Ini = pos, Vel = vel, Spr = spr, Esc = esc, R = r, Vida = vida, Tipo = tipo, Rot = vel.ToRotation() };
        f.Balas.Add(b);
        return b;
    }

    // área de dano curta, sem desenho
    static void Golpe(Fan f, Vector2 c, float r, int vida = 3) => Tiro(f, c, Vector2.Zero, -1, 1f, r, vida, -1);

    static void Ataca(Fan f, bool loop = false) { f.AtkT = f.T; f.AtkLoop = loop; }

    static void Tremor(Fan f, float k) { if (Vfx.Perto(f.Pos, 1300f)) TremorTela.Somar(k); }

    static float Suave(float p) { p = Math.Clamp(p, 0f, 1f); return p * p * (3f - 2f * p); }

    // velocidade para cair em `para` em `t` ticks com a gravidade `g`
    static Vector2 Arco(Vector2 de, Vector2 para, float t, float g)
    {
        Vector2 d = para - de;
        return new Vector2(d.X / t, d.Y / t - 0.5f * g * t);
    }

    static void Empurrar(NPC n, Vector2 de, float forca, float cima = 0f)
    {
        if (n.boss || n.knockBackResist <= 0f) return;
        Vector2 fora = (n.Center - de).SafeNormalize(Vector2.UnitX);
        n.velocity = fora * forca * Math.Max(0.35f, n.knockBackResist) + new Vector2(0f, -cima);
        n.netUpdate = true;
    }

    static void Puxar(Fan f, Vector2 c, float raio, float forca)
    {
        if (f.D == null || Main.myPlayer < 0) return;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy() || n.boss || n.knockBackResist <= 0f) continue;
            float d = Vector2.Distance(n.Center, c);
            if (d > raio || d < 10f) continue;
            n.velocity = Vector2.Lerp(n.velocity, (c - n.Center).SafeNormalize(Vector2.Zero) * forca, 0.12f);
        }
    }

    static int MaxGolpes(int c) => c switch { 26 or 27 => 8, 4 or 5 or 6 or 9 or 12 or 13 or 15 or 16 or 17 or 19 or 21 or 24 => 4, _ => 3 };

    static void Som(Fan f, int n, float vol = 0.5f, float tom = 0.15f, Vector2? onde = null)
    {
        Vector2 p = onde ?? f.Pos;
        if (Main.dedServ || !Vfx.Perto(p)) return;
        string nome = f.C switch
        {
            2 => n == 1 ? "nota" : n == 2 ? "canto_onda" : "explosao_nucleo",
            23 => n == 1 ? "rugido" : n == 2 ? "raio_peito" : "lua_cai",
            _ => "golpe" + Math.Clamp(n, 1, MaxGolpes(f.C)),
        };
        string caminho = f.D.Sons != null ? $"Ruptura/Assets/Sons/Chefes/{f.D.Sons}/{nome}"
            : "Ruptura/Assets/Sons/Armas/" + SonsItens.Pasta(f.D.Origem) + "/" + (n == 2 ? "melee" : "paladino");
        SoundEngine.PlaySound(new SoundStyle(caminho) { Volume = vol, Pitch = Math.Clamp(tom, -1f, 1f), PitchVariance = 0.1f, MaxInstances = 4 }, p);
    }

    // o terrestre anda no eixo x sem atravessar parede: devolve false se bateu
    static bool Passo(Fan f, float dx, float subir = 40f)
    {
        Vector2 pe = f.Pe;
        float nx = pe.X + dx;
        float frente = nx + Math.Sign(dx) * f.Hc * 0.22f;
        if (Solido(new Vector2(frente, pe.Y - f.Hc * 0.45f)) || Solido(new Vector2(frente, pe.Y - f.Hc * 0.8f))) return false;
        float gy = ChaoY(nx, pe.Y - subir, pe.Y + 400f);
        if (gy < pe.Y - subir) return false;
        float ny = gy <= pe.Y + 14f ? gy : Math.Min(gy, pe.Y + 14f);
        f.PorPe(new Vector2(nx, ny));
        return true;
    }

    static NPC Perto(Vector2 de, float raio) => Motor.MaisPerto(de, raio, -1);

    // ------------------------------------------------------------------ balas
    static void MoverBalas(Fan f)
    {
        for (int i = f.Balas.Count - 1; i >= 0; i--)
        {
            Bala b = f.Balas[i];
            b.Q++;
            b.Bateu = false;
            if (!b.Parada)
            {
                if (b.K > 0f)
                {
                    NPC n = Perto(b.Pos, 520f);
                    if (!n.IsNull) b.Vel = Vector2.Lerp(b.Vel, (n.Center - b.Pos).SafeNormalize(b.Vel) * Math.Max(9f, b.Vel.Length()), b.K);
                }
                b.Vel.Y += b.Grav;
                if (b.Arrasto != 1f) b.Vel *= b.Arrasto;
                if (b.Quica)
                {
                    int lado = (int)Math.Max(8f, b.R);
                    Vector2 nova = Collision.TileCollision(b.Pos - new Vector2(lado / 2f), b.Vel, lado, lado, false, false, 1);
                    if (nova.X != b.Vel.X) { b.Vel.X = -b.Vel.X * 0.85f; b.Bateu = true; }
                    if (nova.Y != b.Vel.Y) { b.Vel.Y = -b.Vel.Y * 0.7f; b.Bateu = true; }
                    if (b.Bateu) b.Batidas++;
                }
                b.Pos += b.Vel;
                b.Rot = b.Giro != 0f ? b.Rot + b.Giro : b.Vel.LengthSquared() > 0.04f ? b.Vel.ToRotation() : b.Rot;
            }
            if (b.Cresce != 0f) b.R = Math.Max(0f, b.R + b.Cresce);
            if (--b.Vida <= 0) b.Viva = false;
            if (!b.Viva) { f.Balas.RemoveAt(i); continue; }
            if (b.R > 0f)
            {
                if (b.Tipo == 19) Linha(f, b.Ini, b.Pos, b.R);
                else Area(f, b.Pos, b.R);
            }
        }
    }

    // ------------------------------------------------------------------ os 28 golpes
    //  0 Ferromandíbula: pula, a tela treme na queda, e abre a mandíbula num lança-chamas
    static void Ferro(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 86; f.Duracao = 102; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t >= 14 && t < 26) f.Pulo = MathF.Sin((t - 14) / 12f * MathHelper.Pi) * 46f;
        if (t == 26)
        {
            f.Pulo = 0f;
            Tremor(f, 5f);
            Ataca(f, true);
            for (int i = 0; i < 12; i++)
                Vfx.Soltar(Vfx.PFumaca, f.Pe + new Vector2(Main.rand.NextFloat(-f.Hc * 0.45f, f.Hc * 0.45f), -6f), new Vector2(Main.rand.NextFloat(-2.5f, 2.5f), -1.4f),
                    new Color(120, 90, 60) * 0.55f, 40f, 42, 1.4f, 0.94f);
        }
        if (t < 26 || t >= 82) return;
        Vector2 boca = f.Pos + new Vector2(f.Lado * f.Hc * 0.36f, -f.Hc * 0.02f);
        float mira = (f.Alvo - boca).ToRotation();
        float rel = MathHelper.WrapAngle(mira - (f.Lado > 0 ? 0f : MathHelper.Pi));
        float ang = Math.Clamp(rel, -1f, 1f) + (f.Lado > 0 ? 0f : MathHelper.Pi);
        f.P1 = boca; f.A = ang;
        float comp = 440f * Math.Min(1f, (t - 26) / 8f);
        f.B = comp;
        Vector2 dir = ang.ToRotationVector2();
        for (int k = 1; k <= 4; k++) Area(f, boca + dir * (comp * k / 4.5f), 24f + 20f * k);
        for (int i = 0; i < 3; i++)
            Vfx.Soltar(Vfx.PChama, boca, dir.RotatedBy(Main.rand.NextFloat(-0.26f, 0.26f)) * Main.rand.NextFloat(12f, 17f),
                Main.rand.Next(3) switch { 0 => Vfx.Fogo, 1 => Vfx.Brasa, _ => new Color(255, 220, 120) }, Main.rand.NextFloat(22f, 34f), 26, 1.2f, 0.95f);
        if (t % 2 == 0)
            Vfx.Soltar(Vfx.PFumaca, boca + dir * comp * 0.8f, dir * 2f + new Vector2(0f, -1.5f), new Color(60, 50, 50) * 0.4f, 44f, 40, 1.5f, 0.95f);
        if (t % 8 == 2) Som(f, 2, 0.35f, 0.1f);
    }

    //  1 Mariposa: sobe acesa e mergulha no alvo, pingando cera, e estoura em mariposas de fogo
    static void Mariposa(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 64; f.Duracao = 80; f.P1 = f.Pos; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t >= 14 && t < 30)
        {
            f.Pos = f.P1 + new Vector2(0f, -26f * MathF.Sin((t - 14) / 16f * MathHelper.PiOver2));
            Vfx.Carga(f.Pos, Vfx.Fogo, 70f, 2);
        }
        if (t == 30) { f.P2 = f.Pos; Som(f, 2); Ataca(f); }
        if (t >= 30 && t < 44)
        {
            float e = MathF.Pow((t - 29) / 14f, 1.6f);
            Vector2 nova = Vector2.Lerp(f.P2, f.Alvo, Math.Min(1f, e));
            Linha(f, f.Pos, nova, f.Hc * 0.32f);
            Vector2 dir = (f.Alvo - f.P2).SafeNormalize(Vector2.UnitY);
            f.Pos = nova;
            float rel = MathHelper.WrapAngle(dir.ToRotation() - (f.Lado > 0 ? 0f : MathHelper.Pi));
            f.Rot = Math.Clamp(rel, -1.1f, 1.1f);
            Vfx.Labareda(f.Pos, -dir * 2f, Vfx.Fogo, 26f);
            if (t % 3 == 0)
            {
                Bala b = Tiro(f, f.Pos, new Vector2(Main.rand.NextFloat(-1.5f, 1.5f), 1f), 104 + t % 2, 1.1f, 14f, 50, 1);
                b.Grav = 0.3f;
            }
        }
        if (t == 44)
        {
            f.Rot = 0f;
            Golpe(f, f.Alvo, 160f, 4);
            Vfx.Estouro(f.Alvo, Vfx.Fogo, 70f, 18);
            Vfx.Choque(f.Alvo, Vfx.Fogo, 180f, 22);
            Tremor(f, 4f);
            Som(f, 3);
            for (int k = 0; k < 8; k++)
            {
                Bala b = Tiro(f, f.Alvo, (k * MathHelper.TwoPi / 8f).ToRotationVector2() * 7f, 66 + k % 6, 1.1f, 18f, 60, 2);
                b.K = 0.1f;
            }
        }
        // a cera que cai fica acesa no chão um pouco
        foreach (Bala b in f.Balas)
            if (b.Tipo == 1 && !b.Parada && Solido(b.Pos)) { b.Parada = true; b.Vida = Math.Min(b.Vida, 24); b.Rot = 0f; }
    }

    //  2 Coro de Quartzo: três notas no compasso, cada uma de um lado (o cânone), e a coluna de cristal na quarta batida
    static void Coro(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 80; f.Duracao = 96; f.Pts = new Vector2[3]; f.Fs = new float[] { -99f, -99f, -99f }; }
        for (int k = 0; k < 3; k++)
        {
            int bt = 18 + k * 14;
            if (t == bt)
            {
                Vector2 p = k == 0 ? f.Alvo + f.Perp * 100f : k == 1 ? f.Alvo - f.Perp * 100f : f.Alvo + f.Mira * 70f;
                f.Pts[k] = p; f.Fs[k] = t;
                Ataca(f);
                Som(f, 1, 0.5f, 0.2f + k * 0.15f);
                Vfx.Choque(f.Pos, f.D.Cor, 90f, 16);
                for (int i = 0; i < 6; i++)
                    Tiro(f, p, (i * MathHelper.TwoPi / 6f + k).ToRotationVector2() * 6f, 24 + (i + k) % 8, 1.2f, 16f, 26);
            }
            float dt = t - f.Fs[k];
            if (dt >= 0f && dt < 12f) Area(f, f.Pts[k], 20f + dt * 13f);
        }
        if (t == 60) { Som(f, 3, 0.7f); Tremor(f, 5f); Ataca(f); }
        if (t >= 60 && t < 74)
        {
            float k = Math.Min(1f, (t - 60) / 3f);
            Linha(f, f.Alvo + new Vector2(0f, -520f), f.Alvo + new Vector2(0f, 220f), 46f * k);
            Vfx.Soltar(Vfx.PEstrela, f.Alvo + new Vector2(Main.rand.NextFloat(-30f, 30f), Main.rand.NextFloat(-500f, 200f)), new Vector2(0f, -4f),
                Main.rand.NextBool() ? f.D.Cor : Color.White, 12f, 20);
        }
    }

    //  3 Escaravelho: bate no chão e uma onda de areia corre rente ao terreno
    static void Escaravelho(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 62; f.Duracao = 92; f.N = f.Alvo.X >= f.Pos.X ? 1 : -1; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t >= 14 && t < 22) f.Pulo = MathF.Sin((t - 14) / 8f * MathHelper.Pi) * 22f;
        if (t == 22)
        {
            f.Pulo = 0f;
            Tremor(f, 4f);
            Som(f, 2);
            f.A = f.Pe.X + f.N * 50f;
            f.B = ChaoY(f.A, f.Pe.Y - 40f, f.Pe.Y);
            for (int i = 0; i < 14; i++)
                Vfx.Soltar(Vfx.PFumaca, f.Pe + new Vector2(Main.rand.NextFloat(-60f, 60f), -10f), new Vector2(Main.rand.NextFloat(-3f, 3f), -Main.rand.NextFloat(1f, 3f)),
                    new Color(220, 190, 120) * 0.55f, 52f, 46, 1.4f, 0.94f);
        }
        if (t < 22 || t >= 74 || f.A == 0f) return;
        float nx = f.A + f.N * 11f;
        float gy = ChaoY(nx, f.B - 48f, f.B);
        if (Solido(new Vector2(nx + f.N * 20f, gy - 40f)) || Math.Abs(gy - f.B) > 80f)
        {
            Vfx.Estouro(new Vector2(f.A, f.B - 50f), new Color(220, 190, 120), 50f, 12);
            Golpe(f, new Vector2(f.A, f.B - 50f), 90f, 3);
            f.A = 0f;
            return;
        }
        f.A = nx; f.B = gy;
        float h = 125f * Math.Min(1f, (t - 22) / 6f) * Math.Min(1f, (74 - t) / 8f);
        f.P1 = new Vector2(f.A, f.B); f.P2 = new Vector2(h, 0f);
        Linha(f, new Vector2(f.A, f.B - 10f), new Vector2(f.A, f.B - h), 42f);
        for (int i = 0; i < 3; i++)
            Vfx.Soltar(Vfx.PFumaca, new Vector2(f.A + Main.rand.NextFloat(-30f, 30f), f.B - Main.rand.NextFloat(0f, h)), new Vector2(f.N * 2f, -1.5f),
                new Color(220, 190, 120) * 0.45f, 46f, 34, 1.2f, 0.94f);
        if (t % 4 == 0)
        {
            Bala b = Tiro(f, new Vector2(f.A, f.B - h), new Vector2(f.N * Main.rand.NextFloat(2f, 5f), -Main.rand.NextFloat(6f, 9f)), 226 + t % 2, 1.4f, 12f, 40);
            b.Grav = 0.35f;
        }
    }

    //  4 Mãe das Marés: oito pérolas, o tempo para, e elas voltam pelo mesmo caminho até ela
    static void Mae(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 92; f.Duracao = 110; }
        if (t == 16) { Ataca(f); Som(f, 1); }
        if (t >= 16 && t < 40 && (t - 16) % 3 == 0)
        {
            int k = (t - 16) / 3;
            Tiro(f, f.Pos + f.Mira * 30f, f.Mira.RotatedBy((k - 3.5f) * 0.06f) * 15f, 48 + k % 8, 1.25f, 20f, 100, 1);
        }
        if (t == 44)
        {
            Som(f, 2, 0.55f, -0.4f);
            Vfx.Choque(f.Pos, Vfx.Gelo, 260f, 30);
            foreach (Bala b in f.Balas) if (b.Tipo == 1) { b.K = 0f; b.Vel = Vector2.Zero; b.Parada = true; }
        }
        if (t == 58)
        {
            Som(f, 3, 0.55f, -0.2f);
            foreach (Bala b in f.Balas) if (b.Tipo == 1) { b.Tipo = 2; b.Parada = false; }
        }
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo != 2) continue;
            Vector2 ate = f.Pos - b.Pos;
            if (ate.Length() < 30f) { b.Viva = false; Vfx.Soltar(Vfx.PEstrela, b.Pos, Vector2.Zero, Vfx.Gelo, 20f, 14); continue; }
            b.Vel = ate.SafeNormalize(Vector2.Zero) * Math.Min(22f, 6f + (t - 58) * 0.8f);
            b.Vida = Math.Max(b.Vida, 10);
        }
    }

    //  5 Lanterneira: lanternas caem em fila, do pé dela em direção ao cursor, e cada uma solta almas que perseguem
    static void Lanterneira(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 72; f.Duracao = 110; f.N = f.Alvo.X >= f.Pos.X ? 1 : -1; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t >= 20 && t < 68 && (t - 20) % 6 == 0)
        {
            int k = (t - 20) / 6;
            float x = f.Pos.X + f.N * (90f + k * 72f);
            float gy = ChaoY(x, Math.Min(f.Pos.Y, f.Alvo.Y) - 200f, f.Alvo.Y + 40f);
            Bala b = Tiro(f, new Vector2(x, gy - 560f), new Vector2(0f, 19f), 96, 1.6f, 22f, 60, 3);
            b.Ini = new Vector2(x, gy);
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 3 || b.Pos.Y < b.Ini.Y - 14f) continue;
            b.Viva = false;
            Vector2 c = b.Ini - new Vector2(0f, 14f);
            Golpe(f, c, 90f, 3);
            Vfx.Estouro(c, new Color(255, 190, 90), 60f, 12);
            Vfx.Choque(c, new Color(255, 190, 90), 100f, 18);
            Som(f, 2, 0.35f, 0.1f, c);
            for (int i = 0; i < 2; i++)
            {
                Bala a = Tiro(f, c, new Vector2(Main.rand.NextFloat(-3f, 3f), -4f), 97 + Main.rand.Next(7), 1.2f, 18f, 70, 4);
                a.K = 0.1f;
            }
        }
    }

    //  6 Sineiro: bate o sino no chão (anel de água) e gêiseres sobem um atrás do outro perseguindo o inimigo
    static void Sineiro(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 82; f.Duracao = 100; f.Pts = new Vector2[6]; f.Fs = new float[6]; for (int i = 0; i < 6; i++) f.Fs[i] = -99f; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t == 24)
        {
            Tremor(f, 7f);
            Som(f, 2, 0.75f, -0.2f);
            f.P1 = f.Pe + new Vector2(f.Lado * f.Hc * 0.35f, -10f);
            Vfx.Choque(f.P1, Vfx.Agua, 220f, 26, 2);
            f.P2 = f.Pe + new Vector2(f.Lado * 90f, 0f);
            for (int i = 0; i < 16; i++)
                Vfx.Soltar(Vfx.PGlow, f.P1, new Vector2(Main.rand.NextFloat(-6f, 6f), -Main.rand.NextFloat(3f, 9f)), Vfx.Agua, 12f, 30, 0f, 0.97f, 0.25f);
        }
        if (t >= 24 && t < 36) Area(f, f.P1, 30f + (t - 24) * 20f);
        for (int k = 0; k < 6; k++)
        {
            int ini = 32 + k * 7;
            if (t == ini)
            {
                NPC n = Perto(f.Alvo, 520f);
                Vector2 quer = !n.IsNull ? n.Center : f.Alvo;
                float dx = Math.Clamp(quer.X - f.P2.X, -120f, 120f);
                float nx = f.P2.X + (k == 0 ? 0f : dx);
                f.P2 = new Vector2(nx, ChaoY(nx, Math.Min(f.P2.Y, quer.Y) - 120f, f.P2.Y));
                f.Pts[k] = f.P2; f.Fs[k] = t;
                Som(f, 3, 0.35f, 0.1f * k, f.P2);
            }
            float dt = t - f.Fs[k];
            if (dt < 0f || dt >= 12f) continue;
            float h = 280f * Math.Min(1f, dt / 4f);
            Linha(f, f.Pts[k], f.Pts[k] - new Vector2(0f, h), 40f);
            Vfx.Soltar(Vfx.PGlow, f.Pts[k] - new Vector2(Main.rand.NextFloat(-20f, 20f), Main.rand.NextFloat(0f, h)), new Vector2(0f, -6f), Vfx.Agua, 14f, 16);
        }
    }

    //  7 Matriarca: abaixa, sopra a geada e investe rente ao chão; nunca atravessa bloco e escorrega no fim
    static void Matriarca(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 74; f.Duracao = 86; f.N = f.Lado; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t >= 14 && t < 26)
            Vfx.Soltar(Vfx.PFumaca, f.Pos + new Vector2(f.Lado * f.Hc * 0.4f, -f.Hc * 0.05f), new Vector2(f.Lado * 3f, -0.5f), Vfx.Gelo * 0.5f, 30f, 30, 1f);
        if (t == 26) { Som(f, 2); Vfx.Choque(f.Pos, Vfx.Gelo, 90f, 16); f.A = 24f; f.Andando = true; }
        if (t >= 26 && t < 64 && f.A > 0.5f)
        {
            if (t >= 48) f.A *= 0.86f;
            Vector2 antes = f.Pos;
            if (!Passo(f, f.N * f.A)) { f.A = 0f; Tremor(f, 3f); }
            Linha(f, antes, f.Pos, f.Hc * 0.36f);
            for (int i = 0; i < 2; i++)
                Vfx.Soltar(Vfx.PFumaca, f.Pe + new Vector2(Main.rand.NextFloat(-30f, 30f), -8f), new Vector2(-f.N * 3f, -1f), Color.White * 0.4f, 34f, 30, 1.2f);
            Vfx.Soltar(Vfx.PEstrela, f.Pos + Main.rand.NextVector2Circular(f.Hc * 0.4f, f.Hc * 0.4f), new Vector2(-f.N * 4f, 1f), Vfx.Gelo, 10f, 20);
        }
        if (t == 64)
        {
            f.Andando = false;
            Golpe(f, f.Pos, 150f, 3);
            Vfx.Estouro(f.Pos, Vfx.Gelo, 60f, 16);
            Vfx.Choque(f.Pos, Vfx.Gelo, 200f, 24);
            Som(f, 3);
        }
        // nevasca em volta enquanto investe
        if (t >= 20 && t < 70 && Main.rand.NextBool(2))
            Vfx.Soltar(Vfx.PGlow, f.Pos + new Vector2(Main.rand.NextFloat(-500f, 500f), -300f), new Vector2(-f.N * 5f, 6f), Color.White * 0.6f, 6f, 60);
    }

    //  8 Leviatã: as cordas marcam três linhas e ele é arrancado por elas em trancos, mordendo em cada parada
    static void Leviata(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 84; f.Duracao = 94;
            f.Pts = new[] { f.Pos, f.Alvo + f.Perp * 150f - f.Mira * 80f, f.Alvo - f.Perp * 150f + f.Mira * 20f, f.Alvo + f.Mira * 220f };
        }
        if (t == 14) Som(f, 1);
        if (t == 24) Ataca(f);
        for (int s = 0; s < 3; s++)
        {
            int ts = 26 + s * 10;
            if (t >= ts && t < ts + 6)
            {
                float e = Suave((t - ts + 1) / 6f);
                Vector2 nova = Vector2.Lerp(f.Pts[s], f.Pts[s + 1], e);
                Linha(f, f.Pos, nova, f.Hc * 0.32f);
                Vector2 d = f.Pts[s + 1] - f.Pts[s];
                if (Math.Abs(d.X) > 4f) f.Lado = d.X > 0f ? 1 : -1;
                f.Rot = Math.Clamp(MathHelper.WrapAngle(d.ToRotation() - (f.Lado > 0 ? 0f : MathHelper.Pi)), -0.9f, 0.9f);
                f.Pos = nova;
                Vfx.Soltar(Vfx.PGlow, f.Pos, -d.SafeNormalize(Vector2.Zero) * 3f, Vfx.Agua, 16f, 18);
            }
            if (t == ts + 6)
            {
                Golpe(f, f.Pos, 110f, 3);
                Som(f, 2, 0.5f, 0.1f * s);
                Vfx.Estouro(f.Pos, new Color(140, 200, 255), 40f, 10);
                Tremor(f, 2f);
            }
        }
        if (t > 56) f.Rot *= 0.85f;
    }

    //  9 Cavaleiro: postura com o brilho de preparo e uma estocada de fogo que deixa a linha acesa
    static void Cavaleiro(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 72; f.Duracao = 96; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        Vector2 ponta = f.Pos + new Vector2(f.Lado * f.Hc * 0.45f, -f.Hc * 0.1f);
        if (t == 26) Vfx.Soltar(Vfx.PEstrela, ponta, Vector2.Zero, Color.White, 60f, 14, 0f, 1f, 0f, 0.1f);
        if (t == 30)
        {
            f.P1 = ponta;
            f.P2 = ponta + (f.Alvo - ponta).SafeNormalize(new Vector2(f.Lado, 0f)) * 720f;
            Tremor(f, 3f);
            Som(f, 2, 0.7f);
        }
        if (t >= 30 && t < 36) { Passo(f, f.Lado * 18f); Linha(f, f.P1, f.P2, 34f); }
        if (t >= 36 && t < 80)
        {
            Linha(f, f.P1, f.P2, 20f);
            if (Main.rand.NextBool(2)) Vfx.Labareda(Vector2.Lerp(f.P1, f.P2, Main.rand.NextFloat()), new Vector2(0f, -1.5f), Vfx.Fogo, 18f);
        }
    }

    // 10 Rainha Espelho: três espelhos grandes em volta do cursor cruzam feixes nele, girando, e se estilhaçam
    static Vector2 PosEspelho(Fan f, int k) => f.Alvo + (f.A + k * MathHelper.TwoPi / 3f + f.B).ToRotationVector2() * 270f;

    static void Espelho(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 86; f.Duracao = 96; f.A = f.Ang + MathHelper.PiOver2; f.B = 0f; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t == 30) Som(f, 2);
        if (t >= 30 && t < 56)
        {
            f.B += 0.022f;
            for (int k = 0; k < 3; k++)
            {
                Vector2 m = PosEspelho(f, k);
                Linha(f, m, m + (f.Alvo - m).SafeNormalize(Vector2.UnitX) * 560f, 24f);
            }
        }
        if (t == 56)
        {
            Som(f, 3);
            for (int k = 0; k < 3; k++)
            {
                Vector2 m = PosEspelho(f, k);
                Vfx.Estouro(m, Color.White, 40f, 10);
                for (int i = 0; i < 6; i++) Tiro(f, m, (i * MathHelper.TwoPi / 6f + k).ToRotationVector2() * 9f, 320 + (i + k) % 8, 1.2f, 14f, 30);
            }
        }
    }

    // 11 Carcereiro: grades de luz descem em volta do cursor, prendem quem está dentro e se fecham esmagando
    static void Carcereiro(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 64; f.Duracao = 96; f.A = 150f; f.P1 = f.Alvo; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t == 26) { Som(f, 2); Tremor(f, 3f); }
        if (t >= 26 && t < 70)
        {
            f.A = 150f - 80f * (t - 26) / 44f;
            Area(f, f.P1, f.A);
            foreach (NPC n in Main.ActiveNPCs)
            {
                if (!n.CanBeChasedBy() || n.boss || n.knockBackResist <= 0f || Vector2.Distance(n.Center, f.P1) > f.A + 20f) continue;
                n.velocity = Vector2.Lerp(n.velocity, (f.P1 - n.Center) * 0.05f, 0.5f);
            }
        }
        if (t == 70)
        {
            Golpe(f, f.P1, 130f, 4);
            Som(f, 3);
            Tremor(f, 4f);
            Vfx.Estouro(f.P1, new Color(200, 230, 255), 60f, 16);
            for (int k = 0; k < 8; k++) Tiro(f, f.P1, (k * MathHelper.TwoPi / 8f).ToRotationVector2() * 10f, 136 + k, 1.3f, 16f, 26);
        }
    }

    // 12 Hidra: as três goelas cospem fogo, gelo e raio; tudo se junta no alvo e reage (vapor, plasma e fuligem)
    static Vector2 Goela(Fan f, int h) => f.Pos + new Vector2(f.Lado * f.Hc * (0.14f + h * 0.15f), -f.Hc * (0.42f - h * 0.1f));

    static void Hidra(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 66; f.Duracao = 110; f.N = 0; f.Pts = new Vector2[6]; }
        if (t == 14) { Ataca(f, true); Som(f, 1); }
        if (t >= 18 && t < 46 && (t - 18) % 4 == 0)
            for (int h = 0; h < 3; h++)
            {
                Vector2 m = Goela(f, h);
                float vel = Math.Max(13f, Vector2.Distance(m, f.Alvo) / 24f);
                int spr = h == 0 ? 160 + Main.rand.Next(8) : h == 1 ? 168 + Main.rand.Next(8) : 176 + Main.rand.Next(8);
                Tiro(f, m, (f.Alvo - m).SafeNormalize(Vector2.UnitX).RotatedBy(MathF.Sin(t * 0.5f + h) * 0.04f) * vel, spr, 1.2f, 18f, 90, 6);
            }
        foreach (Bala b in f.Balas)
            if (b.Tipo == 6 && Vector2.Distance(b.Pos, f.Alvo) < 40f)
            {
                b.Viva = false; f.N++;
                Vfx.Soltar(Vfx.PEstrela, f.Alvo, Main.rand.NextVector2Circular(3f, 3f), Color.White, 14f, 12);
            }
        if (t == 52)
        {
            foreach (Bala b in f.Balas) if (b.Tipo == 6) b.Viva = false;
            Som(f, 3, 0.8f);
            Tremor(f, 6f);
            Golpe(f, f.Alvo, 210f, 5);
            Vfx.Estouro(f.Alvo, Color.White, 90f, 20);
            for (int i = 0; i < 14; i++)
                Vfx.Soltar(Vfx.PFumaca, f.Alvo + Main.rand.NextVector2Circular(80f, 80f), Main.rand.NextVector2Circular(3f, 3f), Color.White * 0.45f, 70f, 50, 1.5f, 0.95f);
            for (int k = 0; k < 6; k++)
                f.Pts[k] = f.Alvo + (k * MathHelper.TwoPi / 6f + Main.rand.NextFloat(-0.3f, 0.3f)).ToRotationVector2() * Main.rand.NextFloat(180f, 320f);
        }
        if (t >= 52 && t < 64) for (int k = 0; k < 6; k++) Linha(f, f.Alvo, f.Pts[k], 16f);
        if (t >= 52 && t < 98)
        {
            Area(f, f.Alvo, 140f);
            if (Main.rand.NextBool(2))
                Vfx.Soltar(Vfx.PFumacaEscura, f.Alvo + Main.rand.NextVector2Circular(120f, 120f), new Vector2(0f, -0.8f), Vfx.Fuligem * 0.6f, 60f, 40, 1f, 0.96f);
        }
    }

    // 13 Ferreiro Cego: três marteladas na bigorna; cada uma lança metal derretido em arco, que vira poça no chão
    static void Ferreiro(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 80; f.Duracao = 130; }
        for (int k = 0; k < 3; k++)
        {
            int bt = 22 + k * 16;
            if (t == bt - 6) Ataca(f);
            if (t != bt) continue;
            Vector2 martelo = f.Pe + new Vector2(f.Lado * f.Hc * 0.42f, -8f);
            Tremor(f, 3f);
            Som(f, 1 + k);
            Vfx.Estouro(martelo, Vfx.Brasa, 40f, 16, false);
            for (int i = 0; i < 5; i++)
            {
                Vector2 alvo = f.Alvo + new Vector2((i - 2) * 55f + Main.rand.NextFloat(-15f, 15f), 0f);
                Vector2 de = martelo - new Vector2(0f, 30f);
                Bala b = Tiro(f, de, Arco(de, alvo, 28f + i * 2f, 0.2f), 185 + Main.rand.Next(6), 1.3f, 18f, 90, 7);
                b.Grav = 0.2f;
            }
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 7 || b.Q < 6 || (!Solido(b.Pos) && b.Q < 70)) continue;
            b.Viva = false;
            Golpe(f, b.Pos, 70f, 3);
            Vfx.Estouro(b.Pos, Vfx.Brasa, 34f, 8, false);
            Bala p = Tiro(f, new Vector2(b.Pos.X, ChaoY(b.Pos.X, b.Pos.Y - 24f, b.Pos.Y)), Vector2.Zero, -2, 1f, 34f, 40, 8);
            p.Parada = true;
        }
        foreach (Bala b in f.Balas)
            if (b.Tipo == 8 && Main.rand.NextBool(6)) Vfx.Labareda(b.Pos + new Vector2(Main.rand.NextFloat(-30f, 30f), -4f), new Vector2(0f, -1.2f), Vfx.Brasa, 14f);
    }

    // 14 Chaga Bifronte: enrola e rola pelo chão, a tela tremendo, deixando poças rubras e roxas; bate na parede e volta
    static void Chaga(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 76; f.Duracao = 112; f.N = f.Lado; f.A = 0f; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t >= 14 && t < 24) f.Rot += (t - 14) * 0.02f * f.N;
        if (t >= 24 && t < 66)
        {
            f.A = Math.Min(18f, f.A + 1.2f);
            if (!Passo(f, f.N * f.A, 48f))
            {
                f.N = -f.N; f.Lado = f.N; f.A *= 0.6f;
                Tremor(f, 4f); Som(f, 2);
                Vfx.Estouro(f.Pos + new Vector2(-f.N * f.Hc * 0.3f, 0f), Vfx.Sangue, 40f, 10);
            }
            f.Rot += f.A / Math.Max(20f, f.Hc * 0.4f) * f.N;
            Area(f, f.Pos, f.Hc * 0.38f);
            if (t % 4 == 0) Tremor(f, 1.2f);
            if (t % 5 == 0)
            {
                Bala p = Tiro(f, f.Pe - new Vector2(0f, 8f), Vector2.Zero, -3, 1f, 30f, 36, 9);
                p.Parada = true;
                p.Cor = (t / 5) % 2 == 0 ? new Color(240, 60, 76) : new Color(170, 80, 220);
            }
            Vfx.Labareda(f.Pe - new Vector2(f.N * f.Hc * 0.3f, 10f), new Vector2(-f.N * 2f, -1f), Main.rand.NextBool() ? new Color(240, 60, 76) : new Color(170, 80, 220), 18f);
        }
        if (t == 66)
        {
            Golpe(f, f.Pos, 150f, 4);
            Vfx.Estouro(f.Pos + new Vector2(-30f, 0f), new Color(170, 80, 220), 60f, 14);
            Vfx.Estouro(f.Pos + new Vector2(30f, 0f), new Color(240, 60, 76), 60f, 14);
            Som(f, 3);
        }
        if (t > 66) f.Rot *= 0.8f;
    }

    // 15 Rainha Micélia: joga um cogumelo-bomba no chão do cursor; dali o anel das fadas se abre e a nuvem de esporos fica
    static void Micelia(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 62; f.Duracao = 124; f.P1 = NoChao(f.Alvo); f.A = -1f; }
        if (t == 14)
        {
            Ataca(f); Som(f, 1);
            Bala b = Tiro(f, f.Pos, Arco(f.Pos, f.P1 - new Vector2(0f, 10f), 20f, 0.2f), 228, 1.6f, 20f, 40, 10);
            b.Grav = 0.2f; b.Giro = 0.2f;
        }
        foreach (Bala b in f.Balas.ToArray())
            if (b.Tipo == 10 && b.Q >= 20)
            {
                b.Viva = false;
                f.A = t;
                Som(f, 2, 0.55f, 0f, f.P1);
                Golpe(f, f.P1, 90f, 3);
                Vfx.Estouro(f.P1, new Color(150, 255, 120), 50f, 12);
            }
        if (f.A < 0f) return;
        float dt = t - f.A;
        if (dt < 40f)
        {
            float r = dt * 8f;
            for (int k = 0; k < 16; k++) Area(f, f.P1 + (k * MathHelper.TwoPi / 16f).ToRotationVector2() * r, 28f);
            if ((int)dt % 4 == 0)
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = f.P1.X + s * r;
                    Bala m = Tiro(f, new Vector2(x, ChaoY(x, f.P1.Y - 60f, f.P1.Y) - 10f), new Vector2(0f, -3f), (dt % 8 < 4 ? 228 : 236) + Main.rand.Next(4), 1.3f, 18f, 40);
                    m.Grav = 0.25f;
                }
        }
        if (dt < 60f)
        {
            Area(f, f.P1 - new Vector2(0f, 40f), 110f);
            if (Main.rand.NextBool(2))
                Vfx.Soltar(Vfx.PFumaca, f.P1 + new Vector2(Main.rand.NextFloat(-100f, 100f), -Main.rand.NextFloat(0f, 110f)), new Vector2(0f, -0.7f),
                    new Color(150, 255, 120) * 0.4f, 50f, 40, 1f, 0.96f);
        }
    }

    // 16 Arauto: plana até em cima do cursor, rodando como abutre, e chove pena só dentro da sombra dele; as penas
    // cravam no chão e depois sobem de novo
    static void Arauto(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 82; f.Duracao = 112;
            f.P1 = f.Pos; f.P2 = new Vector2(f.Alvo.X, f.Alvo.Y - 320f);
            f.P3 = NoChao(f.Alvo);
            if (f.P3.Y <= f.Alvo.Y + 1f) f.P3 = f.Alvo + new Vector2(0f, 120f);
        }
        if (t == 14) { Ataca(f, true); Som(f, 1); }
        if (t >= 14 && t < 32)
        {
            float e = Suave((t - 14) / 18f);
            f.Pos = Vector2.Lerp(f.P1, f.P2, e) + new Vector2(0f, -MathF.Sin(e * MathHelper.Pi) * 60f);
        }
        if (t >= 32 && t < 80)
        {
            f.Pos = f.P2 + new Vector2(MathF.Cos(t * 0.08f) * 60f, MathF.Sin(t * 0.16f) * 14f);
            if (t % 2 == 0)
                for (int i = 0; i < 2; i++)
                    Tiro(f, new Vector2(f.Pos.X + Main.rand.NextFloat(-140f, 140f), f.Pos.Y + 20f), new Vector2(Main.rand.NextFloat(-1f, 1f), 15f),
                        Main.rand.Next(3) switch { 0 => 242, 1 => 250, _ => 252 }, 1.3f, 14f, 60, 11);
            if (t % 16 == 0) Som(f, 2, 0.35f, 0.2f);
        }
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo == 11 && (Solido(b.Pos) || b.Pos.Y >= f.P3.Y)) { b.Tipo = 12; b.Parada = true; b.Q = 0; b.Vida = 30; }
            else if (b.Tipo == 12 && b.Q >= 12) { b.Tipo = 13; b.Parada = false; b.Vel = new Vector2(0f, -18f); b.Vida = 22; }
        }
    }

    // 17 Eclipse Vivo: a totalidade. O sol negro cobre o alvo: tudo escurece, só a coroa queima, o calor sobe, e no
    // fim a coroa estoura empurrando tudo para longe
    static void Eclipse(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 112; f.P1 = f.Alvo; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t >= 30 && t < 80)
        {
            Area(f, f.P1, 175f);
            if (Main.rand.NextBool(2))
            {
                float a = Main.rand.NextFloat(MathHelper.TwoPi);
                Vfx.Soltar(Vfx.PChama, f.P1 + a.ToRotationVector2() * Main.rand.NextFloat(100f, 170f), new Vector2(0f, -2.5f), Main.rand.NextBool() ? Vfx.Fogo : Vfx.Brasa, 18f, 24);
            }
            if (t % 12 == 6) Som(f, 2, 0.3f, -0.1f);
        }
        if (t == 80)
        {
            Golpe(f, f.P1, 260f, 4);
            Vfx.Estouro(f.P1, Vfx.Fogo, 90f, 22);
            Vfx.Choque(f.P1, Vfx.Fogo, 280f, 28, 2);
            Som(f, 3, 0.8f);
            Tremor(f, 5f);
            for (int k = 0; k < 12; k++) Tiro(f, f.P1, (k * MathHelper.TwoPi / 12f).ToRotationVector2() * 9f, 192 + k % 8, 1.2f, 16f, 30);
        }
    }

    // 18 Serpente de Vidro: um prisma aparece no meio do caminho; o feixe dela entra nele e sai em leque de arco-íris
    static readonly Color[] arcoiris =
    {
        new(255, 90, 90), new(255, 170, 70), new(255, 240, 110), new(110, 255, 140), new(100, 200, 255), new(130, 120, 255), new(220, 120, 255),
    };

    static Vector2 BocaSerpente(Fan f) => f.Pos + f.Mira * f.Hc * 0.3f;

    static void Serpente(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 72; f.Duracao = 86;
            f.Pts = new Vector2[7];
            for (int i = 0; i < 7; i++) f.Pts[i] = f.Pos - f.Mira * (i + 1) * f.Hc * 0.5f;
            f.P1 = f.Pos + f.Mira * Math.Min(240f, Vector2.Distance(f.Pos, f.Alvo) * 0.5f);
        }
        // a cabeça ondula e os gomos seguem
        Vector2 cabeca = f.Pos + f.Perp * MathF.Sin(t * 0.12f) * 1.5f;
        f.Pos = cabeca;
        Vector2 ant = f.Pos;
        float passo = f.Hc * 0.5f;
        for (int i = 0; i < f.Pts.Length; i++)
        {
            Vector2 alvo = ant - f.Mira * passo + f.Perp * MathF.Sin(t * 0.12f - i * 0.8f) * 18f;
            f.Pts[i] = Vector2.Lerp(f.Pts[i], alvo, 0.3f);
            ant = f.Pts[i];
        }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t == 30) Som(f, 2);
        if (t == 44) Som(f, 3);
        if (t < 30 || t >= 58) return;
        Linha(f, BocaSerpente(f), f.P1, 18f);
        for (int j = 0; j < 7; j++)
        {
            float a = f.Ang + (j - 3) * 0.15f + MathF.Sin(t * 0.1f) * 0.05f;
            Linha(f, f.P1, f.P1 + a.ToRotationVector2() * 640f, 15f);
        }
    }

    // 19 Colosso: ergue a perna e pisa; o chão racha em linha e colunas de pedra sobem jogando os inimigos para cima
    static void Colosso(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 76; f.Duracao = 104; f.N = f.Lado; f.Pts = new Vector2[10]; f.A = 0f; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t == 30)
        {
            Tremor(f, 10f);
            Som(f, 2, 0.8f, -0.3f);
            Vfx.Choque(f.Pe, Vfx.Ambar, 200f, 24, 2);
            for (int i = 0; i < 16; i++)
                Vfx.Soltar(Vfx.PFumaca, f.Pe + new Vector2(Main.rand.NextFloat(-90f, 90f), -10f), new Vector2(Main.rand.NextFloat(-4f, 4f), -Main.rand.NextFloat(1f, 3f)),
                    new Color(150, 130, 110) * 0.55f, 56f, 50, 1.4f, 0.94f);
            float y = f.Pe.Y;
            int n = 0;
            for (int k = 0; k < 10; k++)
            {
                float x = f.Pe.X + f.N * (70f + k * 62f);
                float gy = ChaoY(x, y - 80f, y + 400f);
                if (Math.Abs(gy - y) > 100f || Solido(new Vector2(x, gy - 40f))) break;
                f.Pts[k] = new Vector2(x, gy); y = gy; n++;
            }
            f.A = n;
        }
        for (int k = 0; k < (int)f.A; k++)
        {
            int ini = 32 + k * 2;
            float dt = t - ini;
            if (dt < 0f || dt >= 14f) continue;
            float h = 150f * Math.Min(1f, (dt + 1f) / 5f) * Math.Min(1f, (14f - dt) / 4f);
            Linha(f, f.Pts[k], f.Pts[k] - new Vector2(0f, h), 34f);
            if (dt == 0f)
            {
                if (k % 3 == 0) Som(f, 3, 0.3f, 0.1f, f.Pts[k]);
                Bala r = Tiro(f, f.Pts[k] - new Vector2(0f, 60f), new Vector2(Main.rand.NextFloat(-2f, 2f), -Main.rand.NextFloat(7f, 10f)), 272 + Main.rand.Next(3), 1.4f, 16f, 50);
                r.Grav = 0.35f; r.Giro = 0.15f;
            }
        }
    }

    // 20 Almirante: o navio fantasma dispara uma bordada de quatro canhões e fecha com a bala encadeada girando
    static Vector2 Canhao(Fan f, int k) => f.Pos + new Vector2(f.Lado * f.Hc * 0.3f, -f.Hc * 0.15f + k * f.Hc * 0.1f);

    static void Almirante(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 86; f.Duracao = 124; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        for (int k = 0; k < 4; k++)
        {
            if (t != 18 + k * 7) continue;
            Vector2 m = Canhao(f, k);
            Bala b = Tiro(f, m, (f.Alvo - m).SafeNormalize(Vector2.UnitX).RotatedBy((k - 1.5f) * 0.03f) * 17f, 353, 1.4f, 20f, 80, 14);
            b.Grav = 0.08f; b.K = 0f;
            b.Ini = new Vector2(Vector2.Distance(m, f.Alvo) / 17f + 20f, 0f);
            Vfx.Soltar(Vfx.PFumaca, m, f.Mira * 2f, new Color(200, 200, 200) * 0.5f, 60f, 40, 1.5f, 0.94f);
            Vfx.Estouro(m, Vfx.Fogo, 20f, 6, false);
            Som(f, 2, 0.5f, 0.1f * k);
            Tremor(f, 1.5f);
        }
        foreach (Bala b in f.Balas.ToArray())
            if (b.Tipo == 14 && b.Q > 3 && (Solido(b.Pos) || b.Q > b.Ini.X))
            {
                b.Viva = false;
                Golpe(f, b.Pos, 110f, 3);
                Vfx.Estouro(b.Pos, Vfx.Fogo, 50f, 14);
            }
        if (t == 50)
        {
            Som(f, 3);
            Bala c = Tiro(f, Canhao(f, 1), f.Mira * 12f, -4, 1f, 0f, 70, 15);
            c.Giro = 0.35f;
        }
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo != 15) continue;
            Vector2 o = b.Rot.ToRotationVector2() * 70f;
            Linha(f, b.Pos - o, b.Pos + o, 18f);
            Area(f, b.Pos - o, 26f);
            Area(f, b.Pos + o, 26f);
        }
    }

    // 21 Engrenagem: atira três serras de latão que quicam pelo chão e pelas paredes
    static void Engrenagem(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 62; f.Duracao = 120; }
        if (t == 14) { Ataca(f, true); Som(f, 1); }
        for (int k = 0; k < 3; k++)
        {
            if (t != 20 + k * 8) continue;
            Bala b = Tiro(f, f.Pos + f.Mira * f.Hc * 0.3f, f.Mira.RotatedBy((k - 1) * 0.12f) * 15f, 288 + k * 2, 2.4f, 44f, 90, 16);
            b.Quica = true; b.Grav = 0.3f; b.Giro = 0.3f * f.Lado;
            Som(f, 2, 0.5f, 0.1f * k);
        }
        foreach (Bala b in f.Balas)
            if (b.Tipo == 16 && b.Bateu)
            {
                Vfx.Estouro(b.Pos, Vfx.Latao, 24f, 8, false);
                if (b.Batidas <= 3) Som(f, 3, 0.3f, 0.2f, b.Pos);
                if (b.Batidas > 5) b.Vida = Math.Min(b.Vida, 8);
            }
    }

    // 22 Estrela Devoradora: um buraco negro no alvo puxa os inimigos e estoura em supernova
    static void Estrela(Fan f, int t)
    {
        // a boca fica sempre virada para o cursor (o corpo gira, como o do chefe)
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 112; f.P1 = f.Alvo; f.Rot = MathHelper.WrapAngle(f.Ang - (f.Lado > 0 ? 0f : MathHelper.Pi)); }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t == 20) Som(f, 2, 0.6f, -0.4f);
        if (t >= 20 && t < 70)
        {
            float r = Math.Min(95f, (t - 20) * 6f);
            f.A = r;
            Area(f, f.P1, r + 10f);
            Puxar(f, f.P1, 460f, 9f);
            for (int i = 0; i < 2; i++)
            {
                float a = Main.rand.NextFloat(MathHelper.TwoPi), d = Main.rand.NextFloat(200f, 420f);
                Vector2 p = f.P1 + a.ToRotationVector2() * d;
                Vfx.Soltar(Vfx.PEstrela, p, (f.P1 - p).SafeNormalize(Vector2.Zero).RotatedBy(0.6f) * 8f, Main.rand.NextBool() ? Vfx.Fogo : new Color(190, 130, 255), 10f, 30, 0f, 1f);
            }
        }
        if (t == 70)
        {
            f.A = 0f;
            Golpe(f, f.P1, 260f, 4);
            Vfx.Estouro(f.P1, Color.White, 120f, 24);
            Vfx.Choque(f.P1, Vfx.Fogo, 300f, 30, 2);
            Tremor(f, 8f);
            Som(f, 3, 0.9f);
            for (int k = 0; k < 10; k++) Tiro(f, f.P1, (k * MathHelper.TwoPi / 10f).ToRotationVector2() * 10f, 200 + k % 8, 1.3f, 18f, 34);
        }
    }

    // 23 Senhor da Lua: o Olho Verdadeiro carrega e varre um raio pelo cursor, deixando brasas onde ele bate no chão
    static Vector2 OlhoLua(Fan f) => f.Pos + new Vector2(f.Lado * f.Hc * 0.02f, -f.Hc * 0.18f);

    static void Lua(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 92; f.Duracao = 112; }
        if (t == 14) { Ataca(f); Som(f, 1, 0.6f); }
        if (t >= 14 && t < 34) Vfx.Carga(OlhoLua(f), new Color(120, 255, 230), 90f, 3);
        if (t == 34) Som(f, 2, 0.7f);
        if (t < 34 || t >= 70) return;
        Vector2 olho = OlhoLua(f);
        float a = f.Ang - 0.5f + (t - 34) / 36f;
        f.A = a;
        Vector2 dir = a.ToRotationVector2();
        Linha(f, olho, olho + dir * 1150f, 34f);
        Tremor(f, 0.6f);
        if (t % 3 == 0)
            for (float d = 60f; d < 1150f; d += 16f)
            {
                Vector2 q = olho + dir * d;
                if (!Solido(q)) continue;
                Bala b = Tiro(f, q - dir * 8f, new Vector2(0f, -0.4f), 106 + Main.rand.Next(6), 1.2f, 22f, 40);
                b.Parada = true; b.Rot = 0f;
                break;
            }
    }

    // 24 Fiandeiros: a irmã salta em arco até o alvo e pousa com força; agulhas fecham um casulo em volta. O irmão
    // fica onde apareceu, ligado a ela pelo fio
    static void Fiandeiros(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 82; f.Duracao = 104;
            f.P1 = f.Pe; f.P3 = f.Pos;
            f.P2 = NoChao(f.Alvo);
        }
        f.Irma = t >= 22;
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t >= 22 && t < 46)
        {
            float p = (t - 21) / 24f;
            Vector2 antes = f.Pos;
            Vector2 pe = Vector2.Lerp(f.P1, f.P2, p) + new Vector2(0f, -MathF.Sin(p * MathHelper.Pi) * (220f + Math.Abs(f.P2.X - f.P1.X) * 0.15f));
            f.PorPe(pe);
            if (Math.Abs(f.P2.X - f.P1.X) > 4f) f.Lado = f.P2.X > f.P1.X ? 1 : -1;
            Linha(f, antes, f.Pos, f.Hc * 0.3f);
        }
        if (t == 46)
        {
            Tremor(f, 6f);
            Som(f, 2);
            Golpe(f, f.Pos, 150f, 3);
            Vfx.Choque(f.P2, Color.White, 160f, 22);
            Vector2 c = f.P2 - new Vector2(0f, 40f);
            for (int k = 0; k < 10; k++)
            {
                Vector2 de = c + (k * MathHelper.TwoPi / 10f).ToRotationVector2() * 260f;
                Tiro(f, de, (c - de) / 16f, 304 + k % 8, 1.4f, 14f, 16, 17);
            }
        }
        if (t == 62)
        {
            Vector2 c = f.P2 - new Vector2(0f, 40f);
            Golpe(f, c, 100f, 4);
            Vfx.Estouro(c, Color.White, 50f, 14);
            Som(f, 3);
        }
    }

    // 25 Juiz Sem Fio: um martelo de porcelana gigante se ergue e bate no alvo; cacos voam e o anel do veredito abre
    static Vector2 PivoJuiz(Fan f) => f.Alvo + new Vector2(-f.Lado * 280f, -60f);

    static float AngJuiz(Fan f, int t)
    {
        float fim = (f.Alvo - PivoJuiz(f)).ToRotation();
        float ini = fim - f.Lado * 1.9f;
        return t < 26 ? ini : t < 34 ? MathHelper.Lerp(ini, fim, MathF.Pow((t - 25) / 9f, 2f)) : fim;
    }

    static void Juiz(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 86; f.Duracao = 112; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t >= 26 && t < 34) Area(f, PivoJuiz(f) + AngJuiz(f, t).ToRotationVector2() * 300f, 80f);
        if (t == 34)
        {
            Tremor(f, 9f);
            Som(f, 2, 0.8f);
            Golpe(f, f.Alvo, 180f, 4);
            Vfx.Choque(f.Alvo, Color.White, 220f, 26, 2);
            for (int k = 0; k < 10; k++)
            {
                float a = -MathHelper.Pi + k * MathHelper.Pi / 9f;
                Bala b = Tiro(f, f.Alvo, a.ToRotationVector2() * 10f, 320 + k % 8, 1.2f, 14f, 40);
                b.Grav = 0.3f;
            }
        }
        if (t >= 34 && t < 48)
        {
            float r = 60f + (t - 34) * 17f;
            for (int k = 0; k < 16; k++) Area(f, f.Alvo + (k * MathHelper.TwoPi / 16f).ToRotationVector2() * r, 26f);
        }
        if (t == 40) Som(f, 3, 0.5f);
    }

    // 26 Tecelã: marca quatro pontos perto do cursor e em cada um duas agulhas cruzam em X, deixando fios que ferem
    static void Teceloa(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 88; f.Duracao = 112;
            f.Pts = new[] { f.Alvo, f.Alvo + f.Perp * 130f - f.Mira * 40f, f.Alvo - f.Perp * 130f - f.Mira * 20f, f.Alvo + f.Mira * 100f };
        }
        if (t == 14) { Ataca(f, true); Som(f, 1); }
        for (int k = 0; k < 4; k++)
        {
            int tk = 24 + k * 9;
            Vector2 p = f.Pts[k];
            if (t == tk)
            {
                for (int s = 0; s < 2; s++)
                {
                    Vector2 d = new Vector2(1f, s == 0 ? 1f : -1f).SafeNormalize(Vector2.UnitX).RotatedBy(k * 0.3f);
                    Bala a = Tiro(f, p - d * 260f, d * 26f, 304 + (k * 2 + s) % 8, 1.5f, 14f, 20, 18);
                    Bala fio = Tiro(f, a.Pos, Vector2.Zero, -5, 1f, 10f, 44, 19);
                    fio.Parada = true; fio.Ligada = a; fio.Ini = a.Pos;
                }
            }
            if (t == tk + 10)
            {
                Golpe(f, p, 70f, 3);
                Vfx.Estouro(p, f.D.Cor, 30f, 10);
                Som(f, 2 + k, 0.45f, 0f, p);
            }
        }
        foreach (Bala b in f.Balas)
            if (b.Tipo == 19 && b.Ligada != null && b.Ligada.Viva) b.Pos = b.Ligada.Pos;
    }

    // 27 Primeiro Fio: um laço de ouro de cinco pontas se desenha em volta do cursor, aperta puxando os inimigos e os nós
    // estouram em cadeia até o estouro do meio
    static Vector2 NoPrimeiro(Fan f, int i) => f.Alvo + (f.B + i * MathHelper.TwoPi / 5f).ToRotationVector2() * f.A;

    static void PrimeiroFio(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 92; f.Duracao = 112; f.A = 260f; f.B = f.Ang; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t >= 26 && t < 50)
        {
            f.A = 260f - 190f * (t - 26) / 24f;
            f.B += 0.02f;
            for (int i = 0; i < 5; i++) Linha(f, NoPrimeiro(f, i), NoPrimeiro(f, (i + 1) % 5), 14f);
            Puxar(f, f.Alvo, f.A + 30f, 7f);
        }
        for (int i = 0; i < 5; i++)
            if (t == 50 + i * 4)
            {
                Vector2 p = NoPrimeiro(f, i);
                Golpe(f, p, 110f, 3);
                Vfx.Estouro(p, new Color(255, 215, 120), 40f, 12);
                Som(f, 2 + i, 0.45f, 0f, p);
            }
        if (t == 70)
        {
            Golpe(f, f.Alvo, 150f, 4);
            Vfx.Choque(f.Alvo, new Color(255, 215, 120), 200f, 24, 2);
            Tremor(f, 5f);
            Som(f, 8, 0.7f);
        }
    }

    // ------------------------------------------------------------------ acerto
    public static bool Colide(ProjEfeito e, Rectangle alvo)
    {
        Fan f = Estado(e);
        if (f == null || f.Formas.Count == 0) return false;
        Vector2 c = new Vector2(alvo.Center.X, alvo.Center.Y);
        foreach (Forma fm in f.Formas)
        {
            Vector2 ab = fm.B - fm.A;
            float l = ab.LengthSquared();
            float k = l < 0.01f ? 0f : Math.Clamp(Vector2.Dot(c - fm.A, ab) / l, 0f, 1f);
            Vector2 q = fm.A + ab * k;
            float rx = Math.Clamp(q.X, alvo.Left, alvo.Right), ry = Math.Clamp(q.Y, alvo.Top, alvo.Bottom);
            float dx = q.X - rx, dy = q.Y - ry;
            if (dx * dx + dy * dy <= fm.R * fm.R) return true;
        }
        return false;
    }

    public static void Acertou(ProjEfeito e, NPC n)
    {
        Fan f = Estado(e);
        if (f == null) return;
        int db = f.D.Tema.Debuff;
        if (db > 0) n.AddBuff(db, 150);
        if (!Main.dedServ) Vfx.Estouro(n.Center, CorFantasma(f), 14f, 5, false);
        if (e.Projectile.owner != Main.myPlayer) return;
        DefG dg = Golpes[f.G];
        if (dg.Buff > 0) n.AddBuff(dg.Buff, dg.BuffT);
        if (dg.Buff2 > 0) n.AddBuff(dg.Buff2, dg.BuffT2);
        if (dg.Empurra > 0f) Empurrar(n, f.Pos, dg.Empurra, dg.Ergue);
        else if (dg.Ergue > 0f && !n.boss && n.knockBackResist > 0f) { n.velocity.Y = -dg.Ergue * Math.Max(0.4f, n.knockBackResist); n.netUpdate = true; }
        if (f.G >= 28) return;
        switch (f.G)
        {
            case 0: n.AddBuff(BuffID.OnFire, 240); break;
            case 1: n.AddBuff(BuffID.OnFire, 180); break;
            case 3: Empurrar(n, f.Pos, 9f, 3f); break;
            case 7: n.AddBuff(BuffID.Frostburn2, 240); n.AddBuff(BuffID.Slow, 120); if (f.T < 66) Empurrar(n, f.Pos, 14f, 4f); break;
            case 11: n.AddBuff(BuffID.Slow, 120); break;
            case 12: n.AddBuff(BuffID.Frostburn, 180); n.AddBuff(BuffID.Electrified, 120); break;
            case 13: n.AddBuff(BuffID.OnFire3, 180); break;
            case 14: n.AddBuff(Main.rand.NextBool() ? BuffID.Ichor : BuffID.CursedInferno, 180); break;
            case 15: n.AddBuff(BuffID.Poisoned, 300); break;
            case 17: n.AddBuff(BuffID.OnFire3, 300); if (f.T >= 80) Empurrar(n, f.P1, 13f, 3f); break;
            case 19: if (!n.boss && n.knockBackResist > 0f) { n.velocity.Y = -15f * Math.Max(0.4f, n.knockBackResist); n.netUpdate = true; } break;
            case 22: n.AddBuff(BuffID.Daybreak, 120); break;
            case 23: n.AddBuff(BuffID.Daybreak, 180); break;
            case 24: n.AddBuff(BuffID.Slow, 180); break;
            case 25: Empurrar(n, f.Alvo, 8f, 5f); break;
        }
    }

    // ------------------------------------------------------------------ desenho
    static Texture2D Tex(string caminho) => ModContent.Request<Texture2D>(caminho, AssetRequestMode.ImmediateLoad).Value;

    public static void Desenhar(ProjEfeito e, Color luz)
    {
        float antes = Regua.Abrir(1f);
        try
        {
            Fan f = Estado(e);
            if (f == null) return;
            Fundo(f);
            foreach (Bala b in f.Balas) DesenharBala(f, b);
            if (f.Alfa > 0.01f)
            {
                if (f.C == 18) CorpoSerpente(f);
                else
                {
                    if (f.C == 24 && f.Irma) CorpoQuadro(f, f.P3, f.T / 5 % 9, f.Alfa * 0.45f, f.P2.X >= f.P3.X ? 1 : -1, 0f);
                    CorpoQuadro(f, f.Pos + new Vector2(0f, -f.Pulo + (f.Terr ? 0f : MathF.Sin(f.T * 0.12f) * 4f)), Quadro(f), f.Alfa, f.Lado, f.Rot);
                }
            }
            Frente(f);
        }
        finally { Regua.Fechar(antes); }
    }

    static int Quadro(Fan f)
    {
        DefCajado d = f.D;
        Anim par = d.Parado, atk = d.Ataque;
        if (f.C == 24) { par = new Anim(86, 9); atk = new Anim(95, 17); }
        if (f.AtkT >= 0)
        {
            int prog = (f.T - f.AtkT) / 3;
            if (prog < atk.N) return atk.Ini + prog;
            if (f.AtkLoop && f.T < f.FimCorpo)
            {
                int meio = atk.N / 2, resto = Math.Max(1, atk.N - meio);
                return atk.Ini + meio + (prog - atk.N) % resto;
            }
        }
        if (f.Terr && f.Andando && f.C != 24)
        {
            Anim a = d.Andar.N > 0 ? d.Andar : d.Parado;
            return a.Ini + f.T / 4 % a.N;
        }
        return par.Ini + f.T / (f.Terr ? 7 : 5) % par.N;
    }

    // o chefe translúcido: um contorno de brilho, o corpo meio apagado e um véu de luz por cima
    static void CorpoQuadro(Fan f, Vector2 pos, int q, float alfa, int lado, float rot)
    {
        DefCajado d = f.D;
        Texture2D t = Tex(d.Folha);
        Rectangle r = new Rectangle(q % d.Colunas * d.L, q / d.Colunas * d.A, d.L, d.A);
        Vector2 tela = pos - Main.screenPosition, origem = new Vector2(d.L / 2f, d.A / 2f);
        bool direita = lado > 0;
        SpriteEffects fx = direita != d.ArteEsq ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
        Color cg = CorFantasma(f);
        float giro = Main.GameUpdateCount * 0.05f;
        for (int k = 0; k < 4; k++)
        {
            Vector2 o = (k * MathHelper.PiOver2 + giro).ToRotationVector2() * 3f;
            Main.spriteBatch.Draw(t, tela + o, r, Vfx.Soma(cg, 0.32f * alfa), rot, origem, f.Esc, fx, 0f);
        }
        Main.spriteBatch.Draw(t, tela, r, Color.Lerp(Color.White, cg, 0.55f) * (0.42f * alfa), rot, origem, f.Esc, fx, 0f);
        Main.spriteBatch.Draw(t, tela, r, Vfx.Soma(cg, 0.45f * alfa), rot, origem, f.Esc, fx, 0f);
    }

    static void CorpoSerpente(Fan f)
    {
        if (f.Pts == null) return;
        const string pasta = "Ruptura/Content/NPCs/Chefes/SerpenteDeVidro/";
        Texture2D corpo = Tex(pasta + "SerpenteDeVidroCorpo"), cauda = Tex(pasta + "SerpenteDeVidroCauda");
        float esc = f.D.Tam * 1.1f / 64f;
        Color cg = CorFantasma(f);
        Color c1 = Color.Lerp(Color.White, cg, 0.55f) * (0.42f * f.Alfa), c2 = Vfx.Soma(cg, 0.45f * f.Alfa);
        for (int i = f.Pts.Length - 1; i >= 0; i--)
        {
            Vector2 p = f.Pts[i], frente = i == 0 ? f.Pos : f.Pts[i - 1];
            float rot = (frente - p).LengthSquared() > 0.01f ? (frente - p).ToRotation() : f.Ang;
            Vector2 tela = p - Main.screenPosition;
            if (i == f.Pts.Length - 1)
            {
                Main.spriteBatch.Draw(cauda, tela, null, c1, rot + MathHelper.Pi + MathHelper.PiOver4, cauda.Size() / 2f, esc, SpriteEffects.None, 0f);
                Main.spriteBatch.Draw(cauda, tela, null, c2, rot + MathHelper.Pi + MathHelper.PiOver4, cauda.Size() / 2f, esc, SpriteEffects.None, 0f);
            }
            else
            {
                Rectangle r = new Rectangle(i * 3 % 16 * 64, 0, 64, 64);
                SpriteEffects fx = MathF.Cos(rot) < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
                Main.spriteBatch.Draw(corpo, tela, r, c1, rot, new Vector2(32f, 32f), esc, fx, 0f);
                Main.spriteBatch.Draw(corpo, tela, r, c2, rot, new Vector2(32f, 32f), esc, fx, 0f);
            }
        }
        DefCajado d = f.D;
        int q = d.Parado.Ini + f.T / 5 % d.Parado.N;
        Rectangle rc = new Rectangle(q % d.Colunas * d.L, q / d.Colunas * d.A, d.L, d.A);
        SpriteEffects fc = MathF.Cos(f.Ang) < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Texture2D folha = Tex(d.Folha);
        Main.spriteBatch.Draw(folha, f.Pos - Main.screenPosition, rc, c1, f.Ang, new Vector2(d.L / 2f, d.A / 2f), esc, fc, 0f);
        Main.spriteBatch.Draw(folha, f.Pos - Main.screenPosition, rc, c2, f.Ang, new Vector2(d.L / 2f, d.A / 2f), esc, fc, 0f);
    }

    static void DesenharBala(Fan f, Bala b)
    {
        float vida = Math.Min(1f, b.Vida / 8f);
        switch (b.Spr)
        {
            case -1: return;
            case -2:
                Vfx.Tex(Vfx.BrilhoT, b.Pos, Vfx.Brasa, 100f, 26f, 0f, 0.8f * vida);
                Vfx.Tex(Vfx.BrilhoT, b.Pos, new Color(255, 230, 160), 50f, 10f, 0f, 0.6f * vida);
                return;
            case -3:
                Vfx.Tex(Vfx.BrilhoT, b.Pos, b.Cor, 90f, 26f, 0f, 0.75f * vida);
                return;
            case -4:
            {
                Vector2 o = b.Rot.ToRotationVector2() * 70f;
                for (int i = 0; i <= 8; i++) Vfx.Glow(Vector2.Lerp(b.Pos - o, b.Pos + o, i / 8f), new Color(90, 90, 100), 5f, 0.6f);
                ArteChefe.Linha(b.Pos - o, b.Pos + o, new Color(60, 60, 70) * vida, 4f);
                Texture2D bola = ArteChefe.P(353);
                Main.spriteBatch.Draw(bola, b.Pos - o - Main.screenPosition, null, Color.White * vida, b.Rot, bola.Size() / 2f, 1.8f, SpriteEffects.None, 0f);
                Main.spriteBatch.Draw(bola, b.Pos + o - Main.screenPosition, null, Color.White * vida, b.Rot + MathHelper.Pi, bola.Size() / 2f, 1.8f, SpriteEffects.None, 0f);
                Vfx.Glow(b.Pos, new Color(120, 255, 170), 50f, 0.3f * vida);
                return;
            }
            case -5:
                Vfx.Feixe(b.Ini, b.Pos, f.D.Cor, 6f, 0.45f * vida);
                Vfx.Feixe(b.Ini, b.Pos, Color.White, 2f, 0.85f * vida);
                return;
            case -6:   // feixe largo na cor da bala (Ini até Pos)
                Vfx.Feixe(b.Ini, b.Pos, b.Cor, 16f * b.Esc, 0.5f * vida);
                Vfx.Feixe(b.Ini, b.Pos, Color.White, 5f * b.Esc, 0.85f * vida);
                return;
            case -7:   // orbe de luz
                Vfx.Glow(b.Pos, b.Cor, 26f * b.Esc, 0.8f * vida);
                Vfx.Tex(Vfx.BrilhoT, b.Pos, Color.Lerp(b.Cor, Color.White, 0.5f), 34f * b.Esc, 34f * b.Esc, 0f, 0.7f * vida);
                return;
            case -8:   // aviso: anel que pisca onde o golpe vai cair (sem dano)
            {
                float pis = 0.55f + 0.45f * MathF.Sin(b.Q * 0.5f);
                Vfx.Anel(b.Pos, b.Cor, b.Esc, 0.55f * pis * vida);
                Vfx.Glow(b.Pos, b.Cor, b.Esc * 0.6f, 0.18f * pis * vida);
                return;
            }
            case -9:   // fio, corrente ou corda (Ini até Pos)
                ArteChefe.Linha(b.Ini, b.Pos, b.Cor * (0.9f * vida), 2.5f * b.Esc);
                Vfx.Feixe(b.Ini, b.Pos, b.Cor, 5f * b.Esc, 0.25f * vida);
                return;
            case -10:   // onda de choque que abre (raio = raio do acerto)
                Vfx.Anel(b.Pos, b.Cor, Math.Max(8f, b.R), 0.75f * vida, false);
                Vfx.Anel(b.Pos, Color.White, Math.Max(8f, b.R) * 0.92f, 0.4f * vida);
                return;
            case -11:   // zona acesa no chão ou no ar
                Vfx.Glow(b.Pos, b.Cor, b.R * 1.25f, 0.32f * vida);
                Vfx.Anel(b.Pos, b.Cor, b.R, 0.35f * vida);
                return;
            case -13:   // raio elétrico (Ini até Pos)
                Vfx.Relampago(b.Ini, b.Pos, b.Cor, 5f * b.Esc, b.Batidas + (int)(b.Ini.X * 7f), 12, vida);
                Vfx.Relampago(b.Ini, b.Pos, Color.White, 2f * b.Esc, b.Batidas + (int)(b.Ini.X * 7f), 12, vida);
                return;
            case -12:   // labareda presa (fogo que fica)
                if (Main.rand.NextBool(2)) Vfx.Labareda(b.Pos, new Vector2(0f, -1.2f), b.Cor, 18f * b.Esc);
                Vfx.Glow(b.Pos, b.Cor, 22f * b.Esc, 0.4f * vida);
                return;
        }
        Texture2D t = ArteChefe.P(b.Spr);
        float rot = ArteChefe.EmPe(b.Spr) && b.Giro == 0f ? 0f : b.Rot + ArteChefe.Giro(b.Spr);
        if (b.Tipo == 12) rot = MathHelper.PiOver2 + ArteChefe.Giro(b.Spr);
        float s = b.Esc * 1.4f;
        Vfx.Glow(b.Pos, ProjChefeCor(f, b), 22f * b.Esc, 0.45f * vida);
        Main.spriteBatch.Draw(t, b.Pos - Main.screenPosition, null, b.Cor * vida, rot, t.Size() / 2f, s, SpriteEffects.None, 0f);
    }

    static Color ProjChefeCor(Fan f, Bala b) => b.Spr switch
    {
        >= 40 and <= 63 => Vfx.Gelo,
        >= 64 and <= 71 or >= 104 and <= 111 or >= 160 and <= 167 or >= 184 and <= 199 => Vfx.Fogo,
        >= 96 and <= 103 => new Color(140, 230, 255),
        >= 176 and <= 183 => Vfx.Raio,
        >= 304 and <= 351 => new Color(255, 230, 170),
        _ => f.D.Cor,
    };

    // efeitos de cada golpe por baixo do corpo
    static void Fundo(Fan f)
    {
        int t = f.T;
        if (f.Fase != 1) return;
        if (f.G >= 28) { Golpes[f.G].Fundo?.Invoke(f); return; }
        switch (f.G)
        {
            case 0:
                if (t >= 26 && t < 82)
                {
                    Vfx.Cone(f.P1, f.A, Vfx.Fogo, f.B, f.B * 0.55f, 0.35f);
                    Vfx.Glow(f.P1, Vfx.Fogo, 50f, 0.6f);
                }
                break;
            case 2:
                if (f.Fs != null)
                    for (int k = 0; k < 3; k++)
                    {
                        float dt = t - f.Fs[k];
                        if (dt < 0f || dt >= 12f) continue;
                        float r = 20f + dt * 13f, a = 1f - dt / 12f;
                        Vfx.Anel(f.Pts[k], f.D.Cor, r, 0.9f * a, false);
                        Vfx.Anel(f.Pts[k], Color.White, r, 0.5f * a);
                        Vfx.Feixe(f.Pos, f.Pts[k], f.D.Cor, 4f, 0.3f * a);
                    }
                if (t >= 60 && t < 74)
                {
                    float k = Math.Min(1f, (t - 60) / 3f) * Math.Min(1f, (74 - t) / 4f);
                    Vector2 cima = f.Alvo + new Vector2(0f, -520f), baixo = f.Alvo + new Vector2(0f, 220f);
                    Vfx.Feixe(cima, baixo, f.D.Cor, 110f, 0.5f * k);
                    Vfx.Feixe(cima, baixo, Color.White, 34f, 0.9f * k);
                    for (int i = 0; i < 5; i++)
                    {
                        Texture2D cr = ArteChefe.P(32 + i);
                        Main.spriteBatch.Draw(cr, f.Alvo + new Vector2((i - 2) * 26f, 180f - Math.Abs(i - 2) * 12f) - Main.screenPosition, null, Color.White * k,
                            -MathHelper.PiOver2 + (i - 2) * 0.25f, cr.Size() / 2f, 2.2f, SpriteEffects.None, 0f);
                    }
                }
                break;
            case 3:
                if (f.A != 0f && t >= 22 && t < 74)
                {
                    Texture2D fm = Vfx.FumacaT;
                    float h = f.P2.X;
                    for (int i = 0; i < 6; i++)
                    {
                        Vector2 p = new Vector2(f.A - f.N * i * 6f, f.P1.Y - h * i / 6f - 10f);
                        Main.spriteBatch.Draw(fm, p - Main.screenPosition, null, new Color(214, 184, 120) * 0.55f, i * 0.7f + t * 0.05f, fm.Size() / 2f,
                            (110f - i * 10f) / fm.Width, SpriteEffects.None, 0f);
                    }
                    Vfx.Glow(new Vector2(f.A, f.P1.Y - h * 0.5f), new Color(255, 220, 150), 70f, 0.2f);
                }
                break;
            case 4:
                if (t >= 44 && t < 58)
                {
                    Vfx.Anel(f.Pos, Vfx.Gelo, 90f, 0.8f, false);
                    for (int i = 0; i < 12; i++)
                    {
                        Vector2 d = (i * MathHelper.TwoPi / 12f).ToRotationVector2();
                        Vfx.Feixe(f.Pos + d * 78f, f.Pos + d * 90f, Color.White, 3f, 0.8f);
                    }
                    Vfx.Feixe(f.Pos, f.Pos + (t * 0.05f - MathHelper.PiOver2).ToRotationVector2() * 70f, Color.White, 4f, 0.9f);
                    foreach (Bala b in f.Balas) if (b.Tipo == 1) Vfx.Feixe(b.Ini, b.Pos, Vfx.Gelo, 3f, 0.3f);
                }
                break;
            case 5:
                foreach (Bala b in f.Balas)
                    if (b.Tipo == 3) Vfx.Feixe(b.Pos - new Vector2(0f, 70f), b.Pos, new Color(255, 190, 90), 10f, 0.35f);
                break;
            case 6:
                if (t >= 24 && t < 36) Vfx.Anel(f.P1, Vfx.Agua, 30f + (t - 24) * 20f, 0.9f * (1f - (t - 24) / 12f), false);
                if (f.Fs != null)
                    for (int k = 0; k < 6; k++)
                    {
                        float dt = t - f.Fs[k];
                        if (dt < 0f || dt >= 12f) continue;
                        float h = 280f * Math.Min(1f, dt / 4f), a = Math.Min(1f, (12f - dt) / 4f);
                        Vector2 topo = f.Pts[k] - new Vector2(0f, h);
                        Vfx.Feixe(f.Pts[k], topo, Vfx.Agua, 70f, 0.55f * a);
                        Vfx.Feixe(f.Pts[k], topo, Color.White, 22f, 0.8f * a);
                        Vfx.Glow(topo, Vfx.Agua, 50f, 0.5f * a);
                    }
                break;
            case 8:
                if (t >= 14 && t < 56 && f.Pts != null)
                {
                    float a = t < 26 ? (t - 14) / 12f : 1f - (t - 26) / 30f;
                    for (int s = 0; s < 3; s++)
                    {
                        Vfx.Feixe(f.Pts[s], f.Pts[s + 1], Color.White, 2f, 0.6f * a);
                        Vfx.Feixe(f.Pts[s], f.Pts[s + 1], f.D.Cor, 6f, 0.3f * a);
                    }
                    for (int k = -1; k <= 1; k++)
                        Vfx.Feixe(f.Pos + new Vector2(k * 24f, -f.Hc * 0.3f), f.Pos + new Vector2(k * 60f, -800f), Color.White, 1.6f, 0.55f);
                }
                break;
            case 9:
                if (t >= 30 && t < 36)
                {
                    float k = 1f - (t - 30) / 6f;
                    Vfx.Feixe(f.P1, f.P2, Vfx.Fogo, 70f * k + 10f, 0.6f);
                    Vfx.Feixe(f.P1, f.P2, Color.White, 20f * k + 4f, 0.9f);
                }
                else if (t >= 36 && t < 80)
                {
                    float a = Math.Min(1f, (80 - t) / 10f) * (0.8f + 0.2f * MathF.Sin(t * 0.7f));
                    Vfx.Feixe(f.P1, f.P2, Vfx.Brasa, 18f, 0.45f * a);
                    Vfx.Feixe(f.P1, f.P2, new Color(255, 220, 150), 5f, 0.7f * a);
                }
                break;
            case 10:
                if (t >= 14 && t < 56)
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 m = PosEspelho(f, k);
                        Color c = k == 0 ? new Color(255, 120, 200) : k == 1 ? new Color(130, 220, 255) : new Color(255, 240, 140);
                        if (t >= 30)
                        {
                            Vector2 fim = m + (f.Alvo - m).SafeNormalize(Vector2.UnitX) * 560f;
                            Vfx.Feixe(m, fim, c, 50f, 0.45f);
                            Vfx.Feixe(m, fim, Color.White, 14f, 0.85f);
                        }
                        Espelho(m, (f.Alvo - m).ToRotation() + MathHelper.PiOver2, Math.Min(1f, (t - 14) / 8f), c);
                    }
                break;
            case 11:
                if (t >= 14 && t < 72)
                {
                    float cai = t < 26 ? 1f - (t - 14) / 12f : 0f;
                    float r = t < 26 ? 150f : f.A;
                    for (int k = 0; k < 8; k++)
                    {
                        float x = f.P1.X - r + 2f * r * k / 7f;
                        Vector2 a = new Vector2(x, f.P1.Y - 190f - cai * 400f), b = new Vector2(x, f.P1.Y + 150f - cai * 400f);
                        Vfx.Feixe(a, b, new Color(200, 230, 255), 16f, 0.6f);
                        Vfx.Feixe(a, b, Color.White, 5f, 0.9f);
                    }
                    Vfx.Feixe(new Vector2(f.P1.X - r, f.P1.Y - 190f - cai * 400f), new Vector2(f.P1.X + r, f.P1.Y - 190f - cai * 400f), new Color(200, 230, 255), 10f, 0.6f);
                    Vfx.Feixe(new Vector2(f.P1.X - r, f.P1.Y + 150f - cai * 400f), new Vector2(f.P1.X + r, f.P1.Y + 150f - cai * 400f), new Color(200, 230, 255), 10f, 0.6f);
                    if (t >= 26)
                        foreach (NPC n in Main.ActiveNPCs)
                            if (n.CanBeChasedBy() && Vector2.Distance(n.Center, f.P1) < f.A + 20f)
                            {
                                Vfx.Feixe(f.Pos, n.Center, new Color(200, 230, 255), 4f, 0.5f);
                                Vfx.Feixe(f.Pos, n.Center, Color.White, 1.5f, 0.8f);
                            }
                }
                break;
            case 12:
                if (t >= 18 && t < 52) Vfx.Glow(f.Alvo, Color.Lerp(Vfx.Fogo, Vfx.Gelo, 0.5f + 0.5f * MathF.Sin(t * 0.4f)), 14f + f.N * 3f, 0.7f);
                if (t >= 52 && t < 64 && f.Pts != null)
                    for (int k = 0; k < 6; k++) Vfx.Relampago(f.Alvo, f.Pts[k], Vfx.Raio, 6f, t / 2 + k * 31, 10, 0.8f);
                break;
            case 13:
                break;
            case 15:
                if (f.A >= 0f && t - f.A < 40f)
                {
                    float r = (t - f.A) * 8f;
                    Vfx.Anel(f.P1, new Color(150, 255, 120), r, 0.7f, false);
                    Vfx.Anel(f.P1, Color.White, r, 0.35f);
                }
                break;
            case 16:
                if (t >= 14 && t < 82 && f.P3 != Vector2.Zero)
                {
                    Texture2D bt = Vfx.BrilhoT;
                    Main.spriteBatch.Draw(bt, f.P3 - Main.screenPosition, null, new Color(0, 0, 0, 120) * Math.Min(1f, (t - 14) / 10f), 0f, bt.Size() / 2f,
                        new Vector2(320f / bt.Width, 46f / bt.Height), SpriteEffects.None, 0f);
                }
                break;
            case 17:
                if (t >= 14 && t < 82)
                {
                    float k = Math.Min(1f, (t - 14) / 16f) * Math.Min(1f, (82 - t) / 4f);
                    Texture2D bt = Vfx.BrilhoT;
                    Main.spriteBatch.Draw(bt, f.P1 - Main.screenPosition, null, new Color(0, 0, 0, 150) * k, 0f, bt.Size() / 2f, 1200f / bt.Width, SpriteEffects.None, 0f);
                    for (int i = 0; i < 3; i++)
                        Main.spriteBatch.Draw(bt, f.P1 - Main.screenPosition, null, new Color(0, 0, 0, 255) * k, 0f, bt.Size() / 2f, 260f / bt.Width, SpriteEffects.None, 0f);
                    float pulso = 1f + 0.06f * MathF.Sin(t * 0.5f);
                    Vfx.Anel(f.P1, Vfx.Fogo, 120f * pulso, 0.9f * k, false);
                    Vfx.Anel(f.P1, new Color(255, 236, 190), 112f * pulso, 0.8f * k);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * MathHelper.TwoPi / 10f + t * 0.02f;
                        float l = 40f + 30f * MathF.Sin(t * 0.3f + i * 1.7f);
                        Vector2 d = a.ToRotationVector2();
                        Vfx.Feixe(f.P1 + d * 118f, f.P1 + d * (118f + l), Vfx.Fogo, 10f, 0.6f * k);
                    }
                    Vfx.Glow(f.P1, Vfx.Fogo, 200f, 0.18f * k);
                }
                break;
            case 18:
                if (t >= 14 && t < 60)
                {
                    float k = Math.Min(1f, (t - 14) / 10f);
                    if (t >= 30 && t < 58)
                    {
                        Vfx.Feixe(BocaSerpente(f), f.P1, Color.White, 26f, 0.5f);
                        Vfx.Feixe(BocaSerpente(f), f.P1, Color.White, 8f, 0.95f);
                        for (int j = 0; j < 7; j++)
                        {
                            float a = f.Ang + (j - 3) * 0.15f + MathF.Sin(t * 0.1f) * 0.05f;
                            Vector2 fim = f.P1 + a.ToRotationVector2() * 640f;
                            Vfx.Feixe(f.P1, fim, arcoiris[j], 22f, 0.5f);
                            Vfx.Feixe(f.P1, fim, Color.White, 5f, 0.6f);
                        }
                    }
                    Texture2D pr = ArteChefe.P(281);
                    Vfx.Glow(f.P1, Color.White, 50f * k, 0.5f);
                    Main.spriteBatch.Draw(pr, f.P1 - Main.screenPosition, null, Color.White * k, t * 0.05f, pr.Size() / 2f, 2.6f * k, SpriteEffects.None, 0f);
                }
                break;
            case 19:
                if (t >= 30 && t < 90 && f.A > 0f)
                {
                    float a = Math.Min(1f, (90 - t) / 14f);
                    for (int k = 0; k < (int)f.A; k++)
                    {
                        Vector2 de = k == 0 ? f.Pe : f.Pts[k - 1];
                        ArteChefe.Linha(de + new Vector2(0f, -2f), f.Pts[k] + new Vector2(0f, -2f), new Color(40, 30, 25) * a, 6f);
                        Vfx.Feixe(de, f.Pts[k], Vfx.Ambar, 3f, 0.8f * a);
                        float dt = t - (32 + k * 2);
                        if (dt < 0f || dt >= 14f) continue;
                        float h = 150f * Math.Min(1f, (dt + 1f) / 5f) * Math.Min(1f, (14f - dt) / 4f);
                        Vector2 b = f.Pts[k];
                        Main.spriteBatch.Draw(ArteChefe.Pixel, b - Main.screenPosition, new Rectangle(0, 0, 1, 1), new Color(120, 105, 90), 0f, new Vector2(0.5f, 1f),
                            new Vector2(44f, h), SpriteEffects.None, 0f);
                        Vfx.Feixe(b, b - new Vector2(0f, h), Vfx.Ambar, 4f, 0.7f);
                        Texture2D pd = ArteChefe.P(279);
                        Main.spriteBatch.Draw(pd, b - new Vector2(0f, h) - Main.screenPosition, null, Color.White, k * 0.7f, pd.Size() / 2f, 1.8f, SpriteEffects.None, 0f);
                    }
                }
                break;
            case 20:
                break;
            case 22:
                if (t >= 20 && t < 70)
                {
                    float r = f.A;
                    Texture2D bt = Vfx.BrilhoT;
                    for (int i = 0; i < 3; i++)
                        Main.spriteBatch.Draw(bt, f.P1 - Main.screenPosition, null, new Color(0, 0, 0, 255), 0f, bt.Size() / 2f, r * 2.6f / bt.Width, SpriteEffects.None, 0f);
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * MathHelper.TwoPi / 16f + t * 0.12f;
                        Vector2 d = a.ToRotationVector2();
                        Vfx.Feixe(f.P1 + d * r * 1.3f, f.P1 + d.RotatedBy(0.3f) * r * 1.55f, i % 2 == 0 ? Vfx.Fogo : new Color(190, 130, 255), 6f, 0.7f);
                    }
                    Vfx.Anel(f.P1, Vfx.Fogo, r * 1.2f, 0.8f, false);
                    Texture2D bn = ArteChefe.P(256);
                    Main.spriteBatch.Draw(bn, f.P1 - Main.screenPosition, null, Color.White, t * 0.04f, bn.Size() / 2f, r / 14f, SpriteEffects.None, 0f);
                }
                break;
            case 23:
                if (t >= 34 && t < 70)
                {
                    Vector2 olho = OlhoLua(f), fim = olho + f.A.ToRotationVector2() * 1150f;
                    Vfx.Feixe(olho, fim, new Color(120, 255, 230), 90f, 0.5f);
                    Vfx.Feixe(olho, fim, Color.White, 30f, 0.9f);
                    Vfx.Glow(olho, new Color(120, 255, 230), 70f, 0.7f);
                }
                break;
            case 24:
                if (t >= 22 && t < f.FimCorpo + 16)
                {
                    float a = f.Alfa;
                    Vfx.Feixe(f.P3, f.Pos, f.D.Cor, 5f, 0.4f * a);
                    Vfx.Feixe(f.P3, f.Pos, Color.White, 1.6f, 0.8f * a);
                }
                foreach (Bala b in f.Balas)
                    if (b.Tipo == 17) Vfx.Feixe(b.Ini, b.Pos, Color.White, 2f, 0.7f);
                break;
            case 25:
                if (t >= 14 && t < 70)
                {
                    float a = Math.Min(1f, (t - 14) / 12f) * Math.Min(1f, (70 - t) / 10f);
                    Vector2 pivo = PivoJuiz(f), cabeca = pivo + AngJuiz(f, t).ToRotationVector2() * 300f;
                    float rot = AngJuiz(f, t);
                    Color porcelana = new Color(235, 230, 220);
                    ArteChefe.Linha(pivo, cabeca, porcelana * (0.85f * a), 16f);
                    Vfx.Feixe(pivo, cabeca, new Color(255, 215, 120), 4f, 0.6f * a);
                    Main.spriteBatch.Draw(ArteChefe.Pixel, cabeca - Main.screenPosition, new Rectangle(0, 0, 1, 1), porcelana * (0.9f * a), rot + MathHelper.PiOver2,
                        new Vector2(0.5f, 0.5f), new Vector2(130f, 70f), SpriteEffects.None, 0f);
                    Vfx.Glow(cabeca, Color.White, 90f, 0.35f * a);
                    if (t >= 34 && t < 48) Vfx.Anel(f.Alvo, new Color(255, 215, 120), 60f + (t - 34) * 17f, 0.8f * (1f - (t - 34) / 14f), false);
                }
                break;
            case 26:
                if (f.Pts != null)
                    for (int k = 0; k < 4; k++)
                    {
                        int ap = 14 + k * 6, tk = 24 + k * 9;
                        if (t < ap || t >= tk + 10) continue;
                        Vector2 p = f.Pts[k];
                        float a = Math.Min(1f, (t - ap) / 6f);
                        Vfx.Feixe(p + new Vector2(-16f, -16f), p + new Vector2(16f, 16f), new Color(255, 80, 90), 4f, 0.8f * a);
                        Vfx.Feixe(p + new Vector2(-16f, 16f), p + new Vector2(16f, -16f), new Color(255, 80, 90), 4f, 0.8f * a);
                    }
                break;
            case 27:
                if (t >= 14 && t < 70)
                {
                    float desenhado = Math.Min(5f, (t - 14) / 12f * 5f);
                    Color ouro = new Color(255, 215, 120);
                    for (int i = 0; i < 5; i++)
                    {
                        if (i >= desenhado) break;
                        Vector2 a = NoPrimeiro(f, i), b = NoPrimeiro(f, (i + 1) % 5);
                        Vector2 fim = Vector2.Lerp(a, b, Math.Min(1f, desenhado - i));
                        Vfx.Feixe(a, fim, ouro, 8f, 0.55f);
                        Vfx.Feixe(a, fim, Color.White, 2f, 0.9f);
                    }
                    if (t < 26)
                    {
                        int i = Math.Min(4, (int)desenhado);
                        Vector2 ponta = Vector2.Lerp(NoPrimeiro(f, i), NoPrimeiro(f, (i + 1) % 5), desenhado - i);
                        Vfx.Feixe(f.Pos, ponta, ouro, 2f, 0.6f);
                    }
                    for (int i = 0; i < 5; i++)
                        if (t < 50 + i * 4)
                        {
                            Vfx.Glow(NoPrimeiro(f, i), ouro, 18f, 0.7f);
                            Vfx.Estrela(NoPrimeiro(f, i), Color.White, 9f, t * 0.1f, 0.8f);
                        }
                }
                break;
        }
    }

    // um espelho alto de moldura dourada e vidro claro, virado para o cursor (1,8x o dos lacaios)
    static void Espelho(Vector2 c, float rot, float k, Color brilho)
    {
        Texture2D px = ArteChefe.Pixel;
        Vector2 tela = c - Main.screenPosition;
        Rectangle um = new Rectangle(0, 0, 1, 1);
        Main.spriteBatch.Draw(px, tela, um, new Color(230, 190, 110) * (0.9f * k), rot, new Vector2(0.5f, 0.5f), new Vector2(78f, 150f) * k, SpriteEffects.None, 0f);
        Main.spriteBatch.Draw(px, tela, um, new Color(190, 230, 255) * (0.75f * k), rot, new Vector2(0.5f, 0.5f), new Vector2(64f, 136f) * k, SpriteEffects.None, 0f);
        Vector2 eixo = rot.ToRotationVector2();
        Vfx.Feixe(c - eixo * 30f * k + eixo.RotatedBy(MathHelper.PiOver2) * 40f * k, c + eixo * 10f * k - eixo.RotatedBy(MathHelper.PiOver2) * 50f * k, Color.White, 6f, 0.6f * k);
        Vfx.Glow(c, brilho, 70f * k, 0.35f);
    }

    // efeitos por cima do corpo
    static void Frente(Fan f)
    {
        int t = f.T;
        if (f.Fase != 1) return;
        if (f.G >= 28) { Golpes[f.G].Frente?.Invoke(f); return; }
        switch (f.G)
        {
            case 9:
                if (t >= 14 && t < 30)
                {
                    Vector2 ponta = f.Pos + new Vector2(f.Lado * f.Hc * 0.45f, -f.Hc * 0.1f);
                    float pis = 0.5f + 0.5f * MathF.Sin(t * 0.8f);
                    Vfx.Estrela(ponta, Color.White, 14f + pis * 10f, t * 0.2f, 0.9f);
                    Vfx.Glow(ponta, Vfx.Fogo, 30f, 0.5f);
                }
                break;
            case 1:
                if (t >= 14 && t < 44) Vfx.Glow(f.Pos, Vfx.Fogo, f.Hc * 0.5f, 0.35f);
                break;
            case 23:
                if (t >= 14 && t < 70) Vfx.Glow(OlhoLua(f), new Color(120, 255, 230), 30f, 0.8f);
                break;
        }
    }
}
