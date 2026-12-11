using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaAlmiranteAfogado;

namespace Ruptura.Content.NPCs.Chefes.AlmiranteAfogado;

// O Almirante Afogado (chefe 25): no Oceano, depois do Golem e de uma Invasão Pirata. Um navio fantasma inteiro.
// Fase 1: o navio dispara bordadas pelos quatro canhões do casco (no compasso do clarão do desenho), a tripulação atira
// de mosquete da amurada, o Almirante solta o lamento em feixe pela boca, fantasmas e piratas descem do convés, e barris de
// pólvora descem boiando e estouram (um tiro estoura antes). Fase 2: a tripulação aborda, fogos-fátuos perseguem e os
// canhões disparam balas encadeadas que giram. Fase 3: o navio afunda e o Almirante se ergue gigante: o Grito do afogado
// (o fôlego acaba mesmo fora da água), mãos que cortam, o Farol que revela a tripulação invisível e o Naufrágio, com os
// mastros caindo por cima da arena. Quem leva âncora fica com Âncora Fantasma: mais lento e caindo mais rápido.
[AutoloadBossHead]
public class AlmiranteAfogado : ChefeV4
{
    const int Pairar = 0, Canhoes = 1, Abalroar = 2, Ancoras = 3, Mare = 4, Abordagem = 5, Fatuos = 6, Redemoinho = 7,
        Grito = 8, Maos = 9, Farol = 10, Maremoto = 11, Mosquetes = 12, Lamento = 13, Tripulacao = 14;
    public const float Esc = Porte.Almirante;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaAlmiranteAfogado.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.66f, 0.33f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 110000;
    protected override int DanoBase => 120;
    protected override int DefesaBase => 46;
    protected override string NomeTrilha => "chefe25_almirante";
    protected override int MusicaReserva => MusicID.PirateInvasion;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/AlmiranteAfogado/AlmiranteAfogado_Fundo";
    public override Color CorTema => new(110, 255, 170);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraMarGelo>();
    protected override int PoeiraTema => DustID.GreenFairy;
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => Porte.Tiro(Esc);
    protected override float NucleoContato => 0.5f;
    protected override float Folga => NPC.height * 0.5f + 190f;
    protected override bool GolpeDeCorpo => NPC.velocity.Length() > 17f;
    protected override float Rastro => Estado == Abalroar ? 0.8f : 0f;
    protected override Color CorDesenho(Color luz) => NPC.GetAlpha(Color.Lerp(luz, Color.White, 0.7f));

    static readonly Color Verde = new(110, 255, 170), Mar = new(90, 200, 255);
    static readonly int Fantasma = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);
    static readonly int Bala = ProjChefe.Gravidade | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(7);
    static readonly int BalaReta = ProjChefe.Gira | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(7);
    static readonly int Fatuo = ProjChefe.Teleguiado | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(7);

    // ---- pontos medidos na folha (pixels da arte a partir do centro do quadro, com a proa para a direita)
    static readonly float[] Portas = { -45.5f, -33.5f, -20f, -4.5f };    // os quatro canhões do casco que acendem no desenho
    Vector2 Canhao(int i) => Ponto(Portas[((i % Portas.Length) + Portas.Length) % Portas.Length], 31f);
    Vector2 Proa => Fase == 1 ? Ponto(52, 12) : Ponto(48, 7);            // o Almirante debruçado na proa
    Vector2 BocaProa => Fase == 1 ? Ponto(53, 17) : Ponto(49, 11);       // a boca do fantasma da proa (fases 1 e 2)
    Vector2 Amurada(int i, int n) => Ponto(-48f + 62f * i / Math.Max(1, n - 1), 13f);   // os atiradores ao longo da amurada
    Vector2 Conves => Ponto(-8, 4);                                       // de onde a tripulação salta
    Vector2 Boca => Ponto(22, -34);                                       // fase 3: a boca do fantasma gigante
    Vector2 MaoDeTras => Ponto(-34, 26);
    Vector2 MaoDaFrente => Ponto(55, -20);
    public override Vector2 OrigemDoLaser => Fase == 3 ? Boca : BocaProa;   // feixe só pela boca do fantasma
    protected override Vector2[] PontosDeAtaque => Fase < 3
        ? new[] { Canhao(0), Canhao(1), Canhao(2), Canhao(3), BocaProa, Conves, Amurada(0, 5), Amurada(4, 5) }
        : new[] { Boca, MaoDeTras, MaoDaFrente };

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = (int)(CaixaL1 * 0.6f * Esc);
        NPC.height = (int)(CaixaA1 * 0.45f * Esc);
        NPC.HitSound = SoundID.NPCHit54;
        NPC.DeathSound = SoundID.NPCDeath52;
        NPC.value = Item.buyPrice(gold: 40);
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : Fase == 2 ? F2Idle : F3Idle;
        return (int)Estado switch
        {
            Canhoes => Fase == 3 ? (F3Grito, 5, true) : (F1Canhoes, 4, true),   // 17 quadros x 4 ticks = o ciclo de 68 ticks da bordada
            Ancoras => Fase == 3 ? (F3Grito, 5, true) : (F1Canhoes, 5, true),
            Abordagem or Fatuos or Redemoinho or Tripulacao or Mosquetes => Fase == 3 ? (F3Grito, 5, true) : Fase == 2 ? (F2Abordagem, 4, true) : (idle, 5, true),
            Grito or Farol or Maremoto or Maos => (F3Grito, 5, true),
            _ => (idle, 6, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(18f);
        if (nova == 3)
        {
            NPC.defense = DefesaBase - 10;
            Vector2 c = NPC.Center;
            NPC.width = (int)(CaixaL3 * 0.55f * Esc);
            NPC.height = (int)(CaixaA3 * 0.6f * Esc);
            NPC.Center = c;
        }
        for (int i = 0; i < 2; i++) Chamar(ModContent.NPCType<MarujoAfogado>(), 5, i);
        if (nova == 2) { SoltarPirata(Alvo); SoltarPirata(Alvo); }
    }

    // ---- lacaios: os fantasmas da tripulação (MarujoAfogado) e piratas de carne e osso que saltam do convés
    static readonly int[] Piratas1 = { NPCID.PirateDeckhand, NPCID.PirateCorsair, NPCID.PirateDeadeye };
    static readonly int[] Piratas2 = { NPCID.PirateDeckhand, NPCID.PirateCorsair, NPCID.PirateDeadeye, NPCID.PirateCrossbower, NPCID.PirateGhost };
    int golpes;

    // ---- Barris de pólvora: descem boiando e estouram no fim do pavio, ou antes, se alguém encosta ou acerta um tiro.
    // Todos (servidor e clientes) acompanham os barris pela mesma conta; só o servidor solta a explosão.
    struct Barril { public Vector2 De; public uint Nasce; public float Balanco; }
    readonly List<Barril> barris = new();
    const int Pavio = 160;
    static Vector2 PosBarril(Barril b, uint agora)
    {
        float a = agora - b.Nasce;
        return b.De + new Vector2((float)Math.Sin(a * 0.05f + b.Balanco) * 34f, Math.Min(a, 40f) * 3f + Math.Max(0f, a - 40f) * 1.1f);
    }

    void CuidarDosBarris()
    {
        if (barris.Count == 0) return;
        uint agora = Main.GameUpdateCount;
        for (int i = barris.Count - 1; i >= 0; i--)
        {
            Barril b = barris[i];
            Vector2 p = PosBarril(b, agora);
            uint idade = agora - b.Nasce;
            bool estoura = idade >= Pavio;
            if (!estoura && idade > 20)
            {
                for (int k = 0; k < Main.maxPlayers && !estoura; k++)
                {
                    Player pl = Main.player[k];
                    if (pl.active && !pl.dead && pl.Distance(p) < 46f) estoura = true;
                }
                if (!estoura && (agora & 1) == 0)
                    for (int k = 0; k < Main.maxProjectiles && !estoura; k++)
                    {
                        Projectile pr = Main.projectile[k];
                        if (pr.active && pr.friendly && !pr.hostile && pr.damage > 0 && Vector2.Distance(pr.Center, p) < 30f) estoura = true;
                    }
            }
            if (!estoura) continue;
            barris.RemoveAt(i);
            Explosao(p, 130f, 40);
            Tremor(6f);
            if (!Main.dedServ) Vfx.Estouro(p, new Color(255, 170, 80), 150f, 18);
            for (int k = 0; k < 6; k++)
                Atirar(p, (MathHelper.TwoPi * k / 6f + b.Balanco).ToRotationVector2() * 6f * R, 24, ProjChefe.SpriteDestroco, ProjChefe.Gravidade, 1f);
        }
    }

    // ---- Bala encadeada: duas balas presas numa corrente, girando enquanto atravessam a arena. Cada cliente confere
    // se o próprio jogador encostou nas balas ou na corrente.
    struct Encadeada { public Vector2 De, Vel; public uint Nasce; public float Giro0; }
    readonly List<Encadeada> correntes = new();
    const float MeiaCorrente = 80f;
    const int VidaCorrente = 230;
    static void PontasCorrente(Encadeada e, uint agora, out Vector2 a, out Vector2 b, out Vector2 c, out float giro)
    {
        float idade = agora - e.Nasce;
        c = e.De + e.Vel * idade;
        giro = e.Giro0 + idade * 0.2f;
        Vector2 o = giro.ToRotationVector2() * MeiaCorrente;
        a = c - o;
        b = c + o;
    }

    static float DistSegmento(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float u = MathHelper.Clamp(Vector2.Dot(p - a, ab) / Math.Max(1f, ab.LengthSquared()), 0f, 1f);
        return Vector2.Distance(p, a + ab * u);
    }

    void CuidarDasCorrentes()
    {
        if (correntes.Count == 0) return;
        uint agora = Main.GameUpdateCount;
        for (int i = correntes.Count - 1; i >= 0; i--)
        {
            Encadeada e = correntes[i];
            if (agora - e.Nasce > VidaCorrente) { correntes.RemoveAt(i); continue; }
            if (Main.dedServ) continue;
            PontasCorrente(e, agora, out Vector2 a, out Vector2 b, out Vector2 c, out _);
            Player lp = Main.LocalPlayer;
            if (lp.active && !lp.dead && !lp.immune && (Vector2.Distance(lp.Center, a) < 30f || Vector2.Distance(lp.Center, b) < 30f || DistSegmento(lp.Center, a, b) < 16f))
                lp.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), Math.Max(70, (int)(NPC.damage * 0.75f)), lp.Center.X < c.X ? -1 : 1);
            if ((agora & 3) == 0) Vfx.Soltar(Vfx.PFaisca, Main.rand.NextBool() ? a : b, Main.rand.NextVector2Circular(2f, 2f), Verde, 14f, 14);
        }
    }

    // ---- Naufrágio: mastros sobem do mar e tombam por cima da arena. Sobem, balançam (o arco da queda fica marcado) e caem.
    struct Mastro { public Vector2 Base; public int Lado; public uint Nasce; public float Comp; public bool Bateu; }
    readonly List<Mastro> mastros = new();
    const int SobeMastro = 30, BalancaMastro = 26, DeitadoMastro = 50;
    const float AcelMastro = 0.00095f;
    static int QuedaMastro => (int)Math.Ceiling(Math.Sqrt(MathHelper.PiOver2 / AcelMastro));
    static float AnguloMastro(Mastro m, float idade)
    {
        float k = idade - SobeMastro - BalancaMastro;
        if (k < 0f) return -MathHelper.PiOver2 + (idade > SobeMastro ? m.Lado * 0.05f * (float)Math.Sin(idade * 0.5f) : 0f);
        return -MathHelper.PiOver2 + m.Lado * Math.Min(MathHelper.PiOver2, AcelMastro * k * k);
    }

    void CuidarDosMastros()
    {
        if (mastros.Count == 0) return;
        uint agora = Main.GameUpdateCount;
        int fim = SobeMastro + BalancaMastro + QuedaMastro;
        for (int i = mastros.Count - 1; i >= 0; i--)
        {
            Mastro m = mastros[i];
            float idade = agora - m.Nasce;
            if (idade > fim + DeitadoMastro + 20) { mastros.RemoveAt(i); continue; }
            float ang = AnguloMastro(m, idade);
            Vector2 ponta = m.Base + ang.ToRotationVector2() * m.Comp;
            bool caindo = idade >= SobeMastro + BalancaMastro && idade <= fim;
            if (caindo && !Main.dedServ)
            {
                Player lp = Main.LocalPlayer;
                if (lp.active && !lp.dead && !lp.immune && DistSegmento(lp.Center, m.Base, ponta) < 24f)
                    lp.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), Math.Max(90, NPC.damage), lp.Center.X < m.Base.X ? -1 : 1);
            }
            if (!m.Bateu && idade > fim)
            {
                m.Bateu = true;
                Tremor(16f);
                Tocar("golpe1", 1.2f, -0.5f);
                for (int k = 1; k <= 6; k++)
                {
                    Vector2 q = Vector2.Lerp(m.Base, ponta, k / 6f);
                    Atirar(q, new Vector2(Main.rand.NextFloat(-4f, 4f), -Main.rand.NextFloat(6f, 11f)), 24, ProjChefe.SpriteDestroco, ProjChefe.Gravidade, 1.1f);
                    if (!Main.dedServ)
                        for (int d = 0; d < 6; d++)
                            Dust.NewDustPerfect(q + new Vector2(Main.rand.NextFloat(-30f, 30f), 0f), DustID.Water, new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-8f, -2f)), 0, default, 1.6f);
                }
            }
            mastros[i] = m;
        }
    }

    // ---- Farol que revela: enquanto o farol está aceso, a tripulação (MarujoAfogado) fica invisível e sem levar dano,
    // menos dentro da luz. Fica estático para os marujos saberem onde a luz está.
    public const float ComprimentoFarol = 2300f;
    public static Vector2 FarolOrigem;
    public static float FarolAng, FarolMeia = 0.24f;
    public static int FarolDono = -1;
    public static uint FarolAte;
    public static bool FarolAceso => FarolDono >= 0 && FarolDono < Main.maxNPCs && Main.npc[FarolDono].active && Main.GameUpdateCount <= FarolAte;
    public static bool NaLuz(Vector2 w)
    {
        Vector2 d = w - FarolOrigem;
        float len = d.Length();
        if (len > ComprimentoFarol) return false;
        return len < 60f || Math.Abs(MathHelper.WrapAngle(d.ToRotation() - FarolAng)) < FarolMeia;
    }

    static int PiratasVivos()
    {
        int c = 0;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && (n.type >= NPCID.PirateDeckhand && n.type <= NPCID.PirateCrossbower || n.type == NPCID.PirateGhost)) c++;
        }
        return c;
    }

    void SoltarPirata(Player alvo)
    {
        Vector2 de = Conves;
        Vfx.Estouro(de, Verde, 90f, 8, false);
        if (!Servidor || PiratasVivos() >= (Fase == 1 ? 3 : 5)) return;
        int[] lista = Fase == 1 ? Piratas1 : Piratas2;
        int id = NPC.NewNPC(NPC.GetSource_FromAI(), (int)de.X, (int)de.Y, lista[Main.rand.Next(lista.Length)]);
        if (id < 0 || id >= Main.maxNPCs) return;
        // salta da amurada na direção do jogador
        Main.npc[id].velocity = new Vector2(MathHelper.Clamp((alvo.Center.X - de.X) / 48f, -11f, 11f), -8f);
        Main.npc[id].netUpdate = true;
    }

    // tiro de canhão: clarão e fumaça na boca da peça, recuo no navio e a bala
    void TiroDeCanhao(Vector2 c, Vector2 vel, int sprite, int flags, float escala = 1.5f, int dano = 34)
    {
        if (!Main.dedServ)
        {
            Vector2 d = vel.SafeNormalize(Vector2.UnitX);
            Vfx.Estouro(c, Verde, 90f, 10);
            for (int k = 0; k < 4; k++)
                Vfx.Soltar(Vfx.PFumaca, c + d * (10f + k * 12f), d * (2.5f + k) + Main.rand.NextVector2Circular(1f, 1f), new Color(200, 235, 215) * 0.5f, 60f + k * 16f, 34, 1.2f, 0.93f);
            for (int k = 0; k < 6; k++)
                Vfx.Soltar(Vfx.PFaisca, c, d.RotatedByRandom(0.5f) * Main.rand.NextFloat(5f, 12f), Verde, 26f, 14, 0f, 0.9f);
        }
        Tremor(3f);
        NPC.velocity -= new Vector2(Face * 0.5f, 0f);   // recuo
        Atirar(c, vel, dano, sprite, flags, escala);
    }

    protected override void AoTransicionar(int t)
    {
        if (t == 1) Tocar("golpe3", 1.2f, -0.4f);
        if (t % 6 == 0) Geiser(NPC.Center.X + Main.rand.NextFloat(-NPC.width, NPC.width) * 0.6f, Alvo, 500f, 16, 0);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(14f);
            Anel(NPC.Center, 26, 7f, 30, 216, Fantasma, Main.rand.NextFloat(), 1.5f);
        }
        Poeira(DustID.GreenFairy, 2, 7f, 1.6f);
    }

    protected override void AoMorrerAnim(int t)
    {
        Poeira(DustID.GreenFairy, 3, 9f, 1.8f);
        NPC.velocity.Y += 0.12f;   // afunda
        if (t % 14 == 0) { Tocar("dano", 0.8f, -0.3f + t / 140f); Tremor(5f); }
        if (t % 5 == 0) Vfx.Soltar(Vfx.PFumaca, NPC.Center + Main.rand.NextVector2Circular(NPC.width, NPC.height) * 0.5f, new Vector2(0, -4f), Verde * 0.5f, 160f, 40, 2f);
        if (t == DuracaoMorte - 8) { Tremor(22f); Anel(NPC.Center, 34, 11f, 0, 217, Fantasma, 0f, 1.7f); }
    }

    // gêiser: coluna d'água que sobe de baixo do jogador (no mar não há chão por perto)
    void Geiser(float x, Player alvo, float altura, int aviso, int dano = 34)
    {
        if (!Servidor) return;
        float chao = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 60f), 30);
        float y = Math.Min(chao, alvo.Bottom.Y + 300f);
        Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(x, y), Vector2.Zero, ModContent.ProjectileType<ProjColuna>(),
            dano <= 0 ? 0 : Escala.Proj(dano), 0f, Main.myPlayer, altura, aviso, 2);
    }

    // âncora fantasma: cai reto no ponto marcado
    void Ancora(float x, Player alvo)
    {
        Aviso(new Vector2(x, alvo.Center.Y - 760f), 1500f, MathHelper.PiOver2, 7);
        Atirar(new Vector2(x, alvo.Center.Y - 1150f), new Vector2(0f, 23f), 36, 352, ProjChefe.Ancora | Fantasma | ProjChefe.Cor(7), 2.1f);
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        int dir = alvo.Center.X > NPC.Center.X ? 1 : -1;
        Lighting.AddLight(NPC.Center, 0.3f, 0.9f, 0.6f);
        // brilho fantasma permanente: fumaça verde saindo do casco e fogos nas velas
        if (!Main.dedServ && t % 3 == 0)
        {
            Vfx.Soltar(Vfx.PFumaca, NPC.Center + Main.rand.NextVector2Circular(NPC.width, NPC.height) * 0.5f, new Vector2(0, -1.5f), Verde * 0.3f, 130f, 34, 1.5f);
            if (Fase < 3) Vfx.Labareda(Ponto(Main.rand.NextFloat(-40f, 30f), -30f), new Vector2(0, -2f), Verde, 50f);
            else Vfx.Labareda(Boca, new Vector2(Face * 2f, -1f), Verde, 60f);
        }

        CuidarDosBarris();
        CuidarDasCorrentes();
        CuidarDosMastros();
        if (Estado != Farol && FarolDono == NPC.whoAmI) FarolDono = -1;

        switch ((int)Estado)
        {
            case Pairar:
            {
                Pairando(alvo, Fase == 3 ? 240f : 300f, Fase == 1 ? 9f : Fase == 2 ? 11f : 12.5f, 460f, 0.018f);
                int espera = Fase == 1 ? 50 : Fase == 2 ? 36 : 26;
                if (Servidor && t > espera / R)
                {
                    NPC.localAI[2] = 0;
                    golpes++;
                    // a cada quatro golpes das fases de navio, "todos ao convés": chama fantasmas e piratas
                    if (Fase < 3 && golpes % 4 == 2) Mudar(Tripulacao);
                    else Mudar(Fase switch
                    {
                        1 => Sortear(Canhoes, Mosquetes, Lamento, Abalroar, Ancoras, Mare),
                        2 => Sortear(Canhoes, Mosquetes, Lamento, Abordagem, Fatuos, Redemoinho, Abalroar, Ancoras),
                        _ => Sortear(Grito, Maos, Farol, Maremoto, Fatuos, Redemoinho),
                    });
                }
                break;
            }
            case Canhoes:
            {
                // bordada no compasso do desenho: os quatro canhões acendem (quadros 2 a 5) e disparam no clarão branco (quadros 6 a 8).
                // Salva par: balas em arco. Salva ímpar: balas encadeadas retas, girando. Só bala sai dos canhões.
                NPC.velocity *= 0.9f;
                const int Ciclo = 68;
                int tt = t % Ciclo, sv = t / Ciclo;
                if (t == 1) { Olhar(alvo.Center); Tocar("golpe1", 1f, -0.2f); }
                if (tt >= 8 && tt < 24 && tt % 4 == 0)
                    for (int i = 0; i < Portas.Length; i++) Vfx.Carga(Canhao(i), Verde, 56f, 1);
                int salvas = Fase == 1 ? 2 : 3;
                for (int i = 0; i < Portas.Length; i++)
                {
                    if (tt != 24 + i * 3) continue;
                    Vector2 c = Canhao(sv % 2 == 0 ? i : Portas.Length - 1 - i);
                    if (i == 0) Tocar("golpe2", 0.9f, -0.5f + sv * 0.1f);
                    if (sv % 2 == 0)
                    {
                        Vector2 para = alvo.Center + alvo.velocity * 26f + new Vector2((i - 1.5f) * 130f, 0f);
                        TiroDeCanhao(c, Arco(c, para, 46f), 353, Bala);
                    }
                    else
                    {
                        Vector2 d = (alvo.Center + alvo.velocity * 14f - c).SafeNormalize(Vector2.UnitY).RotatedBy((i - 1.5f) * 0.16f);
                        TiroDeCanhao(c, d * 12.5f * R, 354, BalaReta, 1.4f, 32);
                    }
                }
                if (t >= Ciclo * salvas - 8) Mudar(Pairar);
                break;
            }
            case Abalroar:
            {
                // recua para um lado, mira e atravessa a tela com a proa, largando balas pelo caminho
                int ciclo = (int)(84 / R);
                int tt = t % ciclo;
                if (tt == 1) { NPC.localAI[0] = dir; NPC.netUpdate = true; Tocar("golpe2", 1f, -0.3f); }
                int lado = NPC.localAI[0] >= 0 ? 1 : -1;
                if (tt < 30)
                {
                    Voar(alvo.Center + new Vector2(-lado * 760f, -30f), 22f, 0.12f);
                    NPC.spriteDirection = -lado;
                    if (tt == 16) Aviso(NPC.Center, 1900f, lado > 0 ? 0f : MathHelper.Pi, 7);
                    Vfx.Carga(Proa, Verde, 140f, 2);
                }
                else if (tt == 30)
                {
                    NPC.velocity = new Vector2(lado * 31f * R, (alvo.Center.Y - NPC.Center.Y) / 40f);
                    Tremor(10f);
                }
                else if (tt < 62)
                {
                    // os canhões largam balas pelo caminho, uma porta de cada vez
                    if (tt % 6 == 0)
                    {
                        Vector2 c = Canhao(tt / 6);
                        TiroDeCanhao(c, new Vector2(-lado * 2f, -9.5f), 353, Bala, 1.3f, 30);
                    }
                }
                else NPC.velocity *= 0.88f;
                if (t >= ciclo * (Fase == 1 ? 1 : 2)) Mudar(Pairar);
                break;
            }
            case Ancoras:
            {
                // âncoras caem nos pontos marcados
                Pairando(alvo, 340f, 7f, 300f);
                if (t == 1) Tocar("golpe3", 1f, 0f);
                int n = Fase == 1 ? 6 : 9;
                if (t >= 12 && (t - 12) % 9 == 0 && (t - 12) / 9 < n)
                    Ancora(alvo.Center.X + alvo.velocity.X * 26f + Main.rand.NextFloat(-280f, 280f), alvo);
                if (t > 12 + n * 9 + 40) Mudar(Pairar);
                break;
            }
            case Mare:
            {
                // Barris de pólvora: o navio larga barris que descem boiando devagar e estouram no fim do pavio, ou antes, se
                // alguém encosta ou acerta um tiro neles. Atirar nos barris limpa o caminho.
                Pairando(alvo, 330f, 6f, 360f);
                if (t == 1) { Olhar(alvo.Center); Tocar("golpe2", 0.9f, 0.2f); }
                int n = Fase == 1 ? 7 : 10;
                if (t >= 12 && (t - 12) % 9 == 0 && (t - 12) / 9 < n && barris.Count < 14)
                {
                    int k = (t - 12) / 9;
                    float x = alvo.Center.X + (k * 0.618f % 1f - 0.5f) * 1300f;   // espalhados sem sorteio: todos veem o mesmo
                    barris.Add(new Barril { De = new Vector2(x, Math.Min(NPC.Center.Y, alvo.Center.Y - 260f) - 60f), Nasce = Main.GameUpdateCount, Balanco = k * 1.7f });
                    if (!Main.dedServ) Vfx.Estouro(Canhao(k), Verde, 60f, 6, false);
                    Tocar("golpe1", 0.6f, 0.4f);
                }
                if (t % 24 == 12) Leque(BocaProa, alvo.Center, 3, 0.5f, 10f * R, 30, 216, Fantasma, 1.2f);
                if (t > 12 + n * 9 + 60) Mudar(Pairar);
                break;
            }
            case Abordagem:
            {
                // a tripulação salta do convés e o Almirante corta da proa, avançando a cada golpe
                if (t == 1)
                {
                    Tocar("golpe1", 1.1f, 0.2f);
                    for (int i = 0; i < 2; i++)
                    {
                        int id = Chamar(ModContent.NPCType<MarujoAfogado>(), 4, Main.rand.Next(4));
                        if (id >= 0) Main.npc[id].Center = Conves;
                    }
                    Vfx.Estouro(Conves, Verde, 160f, 16);
                }
                int tt = t % 34;
                if (tt < 14) { Voar(alvo.Center + new Vector2(-dir * 420f, -60f), 20f, 0.12f); Olhar(alvo.Center); }
                else NPC.velocity *= 0.85f;
                if (tt == 6) Aviso(Proa, 700f, (alvo.Center - Proa).ToRotation(), 7);
                if (tt == 16)
                {
                    Tocar("golpe2", 1f, 0.3f);
                    float ang = (alvo.Center - Proa).ToRotation();
                    Corte(Proa, 480f, ang, 7, t / 34 % 2 == 0 ? 1 : -1, -1, 44);
                    Leque(Proa, alvo.Center, 5, 0.9f, 11f * R, 30, 240, Fantasma, 1.3f);
                }
                if (t > 34 * 4) Mudar(Pairar);
                break;
            }
            case Fatuos:
            {
                // fogos-fátuos sobem das velas (ou da boca) e perseguem; no fim, um anel fecha o cerco
                Pairando(alvo, 320f, 8f, 380f);
                if (t == 1) Tocar("golpe3", 1f, 0.4f);
                if (t >= 10 && t < 90 && t % 6 == 0)
                {
                    Vector2 de = Fase == 3 ? Boca : Ponto(Main.rand.NextFloat(-45f, 30f), -32f);
                    Atirar(de, new Vector2(Main.rand.NextFloat(-5f, 5f), -Main.rand.NextFloat(4f, 8f)), 28, 220, Fatuo, 1.3f);
                }
                if (t == 100)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        float a = MathHelper.TwoPi * i / 12f;
                        Atirar(alvo.Center + a.ToRotationVector2() * 520f, -a.ToRotationVector2() * 2f, 28, 216 + i % 2, Fantasma | ProjChefe.Para, 1.3f);
                    }
                }
                if (t > 130) Mudar(Pairar);
                break;
            }
            case Redemoinho:
            {
                // Bala encadeada: os canhões (na fase 3, a mão) disparam duas balas presas numa corrente que giram enquanto
                // atravessam a arena. A corrente machuca como as balas: passe por fora do giro.
                Pairando(alvo, 340f, 7f, 420f);
                if (t == 1) Tocar("golpe2", 1.1f, -0.4f);
                int tiros = Fase == 3 ? 6 : 5;
                const int Ritmo = 30;
                if (t >= 20 && (t - 20) % Ritmo == 0 && (t - 20) / Ritmo < tiros)
                {
                    int k = (t - 20) / Ritmo;
                    Vector2 c = Fase == 3 ? MaoDaFrente : Canhao(k);
                    Vector2 vel = (alvo.Center + alvo.velocity * 20f - c).SafeNormalize(Vector2.UnitX) * 8.5f * R;
                    correntes.Add(new Encadeada { De = c, Vel = vel, Nasce = Main.GameUpdateCount, Giro0 = k * 1.1f });
                    Aviso(c, 1400f, vel.ToRotation(), 7);
                    if (!Main.dedServ) Vfx.Estouro(c, Verde, 90f, 10);
                    Tocar("golpe2", 0.9f, -0.3f + k * 0.08f);
                    Tremor(4f);
                }
                if (t >= 60 && t < 200 && t % 34 == 0) Leque(Fase == 3 ? Boca : BocaProa, alvo.Center, 5, 0.8f, 10f * R, 30, 217, Fantasma, 1.2f);
                if (t > 20 + tiros * Ritmo + 40) Mudar(Pairar);
                break;
            }
            case Mosquetes:
            {
                // a tripulação atira de mosquete da amurada: primeiro as linhas de mira, depois a rajada de chumbo.
                // Cada rajada mira onde o jogador estava: quem continua andando sai da linha.
                NPC.velocity *= 0.92f;
                int ciclo = (int)(46 / R);
                int tt = t % ciclo, rj = t / ciclo;
                int n = Fase == 1 ? 5 : 6;
                if (tt == 1)
                {
                    Olhar(alvo.Center);
                    Vector2 m = alvo.Center + alvo.velocity * (rj % 2 == 0 ? 0f : 22f);
                    NPC.localAI[0] = m.X; NPC.localAI[1] = m.Y; NPC.netUpdate = true;
                    Tocar("golpe1", 0.7f, 0.5f);
                }
                Vector2 mira = new(NPC.localAI[0], NPC.localAI[1]);
                float abre = rj % 2 == 0 ? 0.05f : -0.035f;   // leque que fecha ou cruza no alvo
                if (tt == 3)
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 de = Amurada(i, n);
                        Aviso(de, 1500f, (mira - de).ToRotation() + (i - (n - 1) / 2f) * abre, 5);
                    }
                if (tt > 3 && tt < 30 && tt % 6 == 0)
                    for (int i = 0; i < n; i++) Vfx.Carga(Amurada(i, n), new Color(255, 230, 150), 26f, 1);
                if (tt >= 30 && tt < 30 + n * 2 && (tt - 30) % 2 == 0)
                {
                    int i = (tt - 30) / 2;
                    Vector2 de = Amurada(i, n);
                    Vector2 d = ((mira - de).ToRotation() + (i - (n - 1) / 2f) * abre).ToRotationVector2();
                    if (!Main.dedServ)
                    {
                        Vfx.Estouro(de, new Color(255, 230, 150), 44f, 5, false);
                        Vfx.Soltar(Vfx.PFumaca, de + d * 14f, d * 2f, new Color(220, 220, 210) * 0.5f, 46f, 26, 1f, 0.92f);
                    }
                    if (i == 0) Tocar("golpe2", 0.8f, 0.7f);
                    Atirar(de, d * 17f * R, 30, 154, ProjChefe.Brilho | ProjChefe.Cor(5), 1f);
                }
                if (t >= ciclo * (Fase == 1 ? 3 : 4)) Mudar(Pairar);
                break;
            }
            case Lamento:
            {
                // o lamento do Almirante: o fantasma da proa abre a boca e o feixe sai só dali, varrendo por cima do jogador.
                // A linha fina mostra onde a varredura termina; almas escapam da boca enquanto ele grita.
                NPC.velocity *= 0.88f;
                Vector2 b = BocaProa;
                const int Dur = 62;
                int varridas = Fase == 1 ? 1 : 2;
                int ciclo = (int)((42 + Dur + 16) / R);
                int tt = t % ciclo, k = t / ciclo;
                if (tt == 1)
                {
                    Olhar(alvo.Center);
                    b = BocaProa;
                    float centro = (alvo.Center - b).ToRotation();
                    int sentido = (k % 2 == 0) == (Face > 0) ? 1 : -1;
                    float a0 = centro - sentido * 0.62f;
                    Laser(b, a0, sentido * 1.24f / Dur * R, 42, 7, (int)(Dur / R), NPC.whoAmI, 2300f, 42);
                    Aviso(b, 1500f, centro + sentido * 0.62f, 7);
                    Tocar("golpe3", 1.1f, 0.3f - k * 0.2f);
                }
                if (tt < 42) Vfx.Carga(b, Verde, 150f, 3);
                if (tt == 43) { Tremor(10f); Vfx.Estouro(b, Verde, 130f, 14); }
                if (tt > 46 && tt < 42 + Dur / R && tt % 12 == 0)
                    Leque(b, alvo.Center, Fase == 1 ? 2 : 3, 0.9f, 8.5f * R, 28, 216 + tt % 2, Fantasma, 1.1f);
                if (t >= ciclo * varridas) Mudar(Pairar);
                break;
            }
            case Tripulacao:
            {
                // "todos ao convés": os fantasmas da tripulação sobem do porão e os piratas saltam da amurada
                Pairando(alvo, 280f, 6f, 260f);
                if (t == 1) Tocar("golpe1", 1.1f, 0.2f);
                if (t < 30 && t % 4 == 0) Vfx.Carga(Conves, Verde, 170f, 3);
                if (t == 30)
                {
                    Tremor(6f);
                    Vfx.Estouro(Conves, Verde, 170f, 18);
                    Vfx.Choque(Conves, Verde, 300f, 22);
                    int nf = Fase == 1 ? 2 : 3;
                    for (int i = 0; i < nf; i++)
                    {
                        int id = Chamar(ModContent.NPCType<MarujoAfogado>(), Fase == 1 ? 3 : 5, Main.rand.Next(4));
                        if (id >= 0) { Main.npc[id].Center = Conves + new Vector2((i - 1) * 40f, -20f); Main.npc[id].netUpdate = true; }
                    }
                }
                if (t == 44 || t == 58 || (Fase >= 2 && t == 72)) { Tocar("golpe2", 0.7f, 0.4f); SoltarPirata(alvo); }
                if (t > 96) Mudar(Pairar);
                break;
            }
            case Grito:
            {
                // Grito do afogado: três gritos pela boca. Quem ouve fica Afogando: o fôlego acaba mesmo fora da água e,
                // sem fôlego, a vida escorre. Cada grito também solta almas em leque. Longe dele o grito não alcança.
                NPC.velocity *= 0.9f;
                Vector2 b = Boca;
                if (t == 1) { Olhar(alvo.Center); Tocar("golpe3", 1.3f, -0.5f); }
                if (t < 24) Vfx.Carga(b, Verde, 260f, 4);
                for (int k = 0; k < 3; k++)
                {
                    if (t != 26 + k * 30) continue;
                    Tocar("golpe1", 1.2f, -0.3f + k * 0.2f);
                    Tremor(16f);
                    Vfx.Estouro(b, Verde, 220f, 26);
                    if (!Main.dedServ)
                    {
                        Vfx.Choque(b, Mar, 1900f, 34, 2);
                        for (int d = 0; d < 20; d++)
                            Dust.NewDustPerfect(b + Main.rand.NextVector2Circular(60f, 60f), DustID.BreatheBubble, Main.rand.NextVector2Circular(5f, 5f), 0, default, 1.4f);
                    }
                    Debuff(ModContent.BuffType<Afogando>(), 150 + k * 60, 950f);
                    Leque(b, alvo.Center, 5 + k, 0.9f, 8.5f * R, 30, 216 + k % 2, Fantasma, 1.3f);
                }
                if (t > 130) Mudar(Pairar);
                break;
            }
            case Maos:
            {
                // as duas mãos golpeiam em arco, uma de cada vez, soltando almas em leque
                int tt = t % 36;
                bool frente = t / 36 % 2 == 0;
                Vector2 mao = frente ? MaoDaFrente : MaoDeTras;
                if (tt < 16) { Voar(alvo.Center + new Vector2(-dir * 380f, -160f), 19f, 0.12f); Olhar(alvo.Center); Vfx.Carga(mao, Verde, 120f, 2); }
                else NPC.velocity *= 0.85f;
                if (tt == 8) Aviso(mao, 760f, (alvo.Center - mao).ToRotation(), 7);
                if (tt == 18)
                {
                    Tocar("golpe2", 1.1f, frente ? 0.2f : -0.2f);
                    Tremor(10f);
                    Corte(mao, 560f, (alvo.Center - mao).ToRotation(), 7, frente ? 1 : -1, -1, 46);
                    Leque(mao, alvo.Center, 5, 1f, 10.5f * R, 30, 217, Fantasma, 1.2f);
                }
                if (t > 36 * 4) Mudar(Pairar);
                break;
            }
            case Farol:
            {
                // Farol que revela: a luz sai da boca e varre devagar de um lado ao outro do jogador. Enquanto ela está acesa,
                // a tripulação fica invisível e não leva dano, menos dentro da luz: use o farol para achar os marujos.
                Vector2 b = Boca;
                Pairando(alvo, 300f, 4f, 260f);
                const int Dur = 330;
                if (t == 1) { Olhar(alvo.Center); Tocar("golpe3", 1.2f, 0.3f); }
                if (t < 30) Vfx.Carga(b, new Color(220, 255, 230), 200f, 3);
                if (t == 30)
                {
                    Vfx.Clarao(Verde, 0.25f);
                    for (int i = 0; i < 3; i++)
                    {
                        int id = Chamar(ModContent.NPCType<MarujoAfogado>(), 5, i);
                        if (id >= 0) { Main.npc[id].Center = b + new Vector2((i - 1) * 60f, 40f); Main.npc[id].alpha = 255; Main.npc[id].netUpdate = true; }
                    }
                }
                if (t >= 30 && t < Dur)
                {
                    FarolOrigem = b;
                    FarolAng = (alvo.Center - b).ToRotation() + (float)Math.Sin((t - 30) * 0.022f * R) * 0.75f;
                    FarolDono = NPC.whoAmI;
                    FarolAte = Main.GameUpdateCount + 2;
                    Vector2 eixo = FarolAng.ToRotationVector2();
                    for (int k = 1; k <= 10; k++) Lighting.AddLight(b + eixo * k * 180f, 0.5f, 0.9f, 0.7f);
                }
                if (t > 46 && t < Dur - 20 && t % 16 == 0)
                    Atirar(t % 32 == 0 ? MaoDaFrente : MaoDeTras, new Vector2(Main.rand.NextFloat(-6f, 6f), -Main.rand.NextFloat(7f, 12f)), 28, 216 + t % 2,
                        ProjChefe.Gravidade | Fantasma, 1.2f);
                if (t > Dur + 10) Mudar(Pairar);
                break;
            }
            case Maremoto:
            {
                // Naufrágio: os mastros do navio afundado sobem do mar ao lado do jogador e tombam por cima da arena. O arco
                // da queda fica marcado enquanto o mastro balança: corra para trás da base ou para além da ponta.
                Pairando(alvo, 380f, 6f, 200f);
                if (t == 1) { Tocar("golpe2", 1.3f, -0.5f); Tremor(12f); }
                for (int onda = 0; onda < 3; onda++)
                {
                    if (t != 12 + onda * 50) continue;
                    int lado = (onda % 2 == 0 ? 1 : -1) * (alvo.Center.X > NPC.Center.X ? 1 : -1);
                    float x = alvo.Center.X - lado * (260f + 60f * (onda % 2));
                    float chao = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 60f), 30);
                    float y = Math.Min(chao, alvo.Bottom.Y + 200f);
                    mastros.Add(new Mastro { Base = new Vector2(x, y), Lado = lado, Nasce = Main.GameUpdateCount, Comp = 1050f });
                    Tocar("golpe3", 0.9f, -0.4f);
                    if (!Main.dedServ)
                        for (int d = 0; d < 20; d++)
                            Dust.NewDustPerfect(new Vector2(x + Main.rand.NextFloat(-30f, 30f), y), DustID.Water, new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-9f, -3f)), 0, default, 1.6f);
                }
                if (t % 30 == 20) Leque(Boca, alvo.Center, 3, 0.4f, 9f * R, 28, 216, Fantasma, 1.2f);
                if (t > 12 + 2 * 50 + SobeMastro + BalancaMastro + QuedaMastro + 30) Mudar(Pairar);
                break;
            }
        }
    }

    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        uint agora = Main.GameUpdateCount;
        // Farol que revela: o cone de luz
        if (Estado == Farol && FarolAceso)
        {
            Vector2 eixo = FarolAng.ToRotationVector2(), lado = eixo.RotatedBy(MathHelper.PiOver2);
            float tg = (float)Math.Tan(FarolMeia);
            for (float d = 30f; d < ComprimentoFarol; d += 24f)
            {
                Vector2 c = FarolOrigem + eixo * (d + 12f);
                float w = d * tg;
                ArteChefe.Linha(c - lado * w, c + lado * w, new Color(210, 255, 225) * (0.13f * (1f - d / ComprimentoFarol * 0.6f)), 24f);
            }
            Vfx.Glow(FarolOrigem, new Color(220, 255, 230), 120f, 0.8f);
        }
        // Barris de pólvora
        foreach (var b in barris)
        {
            float idade = agora - b.Nasce;
            DesenharBarril(PosBarril(b, agora), (float)Math.Sin(idade * 0.05f + b.Balanco + 1.2f) * 0.25f, idade / Pavio);
        }
        // Balas encadeadas
        Texture2D bola = ArteChefe.P(354);
        foreach (var e in correntes)
        {
            PontasCorrente(e, agora, out Vector2 a, out Vector2 b, out Vector2 c, out float giro);
            for (int k = 0; k < 10; k++)
            {
                Vector2 q0 = Vector2.Lerp(a, b, k / 10f), q1 = Vector2.Lerp(a, b, (k + 1) / 10f);
                ArteChefe.Linha(q0, q1, (k % 2 == 0 ? new Color(150, 160, 155) : new Color(90, 100, 95)), k % 2 == 0 ? 5f : 3f);
            }
            foreach (var q in new[] { a, b })
            {
                Vfx.Glow(q, Verde, 46f, 0.5f);
                spriteBatch.Draw(bola, q - screenPos, null, Color.White, giro, bola.Size() / 2f, 1.4f, SpriteEffects.None, 0f);
            }
        }
        // Mastros do Naufrágio
        foreach (var m in mastros) DesenharMastro(m, agora);
    }

    void DesenharBarril(Vector2 p, float rot, float pavio)
    {
        Vector2 up = (rot - MathHelper.PiOver2).ToRotationVector2(), lado = rot.ToRotationVector2();
        Color luz = Color.Lerp(Lighting.GetColor((int)(p.X / 16f), (int)(p.Y / 16f)), Color.White, 0.35f);
        Color madeira = ArteChefe.Mult(new Color(130, 82, 44), luz), clara = ArteChefe.Mult(new Color(170, 112, 62), luz), ferro = ArteChefe.Mult(new Color(70, 70, 76), luz);
        ArteChefe.Linha(p - up * 21f, p + up * 21f, ArteChefe.Mult(new Color(60, 36, 20), luz), 32f);
        ArteChefe.Linha(p - up * 20f, p + up * 20f, madeira, 28f);
        ArteChefe.Linha(p - up * 15f, p + up * 15f, clara, 32f);
        for (int s = -1; s <= 1; s += 2)
            ArteChefe.Linha(p + up * (s * 12f) - lado * 17f, p + up * (s * 12f) + lado * 17f, ferro, 4f);
        // a marca de pólvora e o pavio aceso, que encurta e pisca mais rápido no fim
        ArteChefe.Linha(p - lado * 6f - up * 4f, p + lado * 6f + up * 4f, Verde * 0.8f, 2f);
        ArteChefe.Linha(p + lado * 6f - up * 4f, p - lado * 6f + up * 4f, Verde * 0.8f, 2f);
        float resto = Math.Max(0f, 1f - pavio);
        Vector2 topo = p + up * 21f, ponta = topo + up * (4f + 12f * resto);
        ArteChefe.Linha(topo, ponta, new Color(60, 50, 40), 2f);
        float pisca = 0.6f + 0.4f * (float)Math.Sin(Main.GameUpdateCount * (0.3f + 0.9f * pavio));
        Vfx.Glow(ponta, new Color(255, 190, 80), 14f + 10f * pisca, 0.9f);
        if (pavio > 0.75f) ArteChefe.Linha(p - up * 20f, p + up * 20f, Color.Red * (0.35f * pisca), 30f);
    }

    void DesenharMastro(Mastro m, uint agora)
    {
        float idade = agora - m.Nasce;
        int fim = SobeMastro + BalancaMastro + QuedaMastro;
        float sobe = Math.Min(1f, idade / SobeMastro);
        float alfa = idade > fim + DeitadoMastro ? Math.Max(0f, 1f - (idade - fim - DeitadoMastro) / 20f) : 1f;
        float ang = AnguloMastro(m, idade);
        Vector2 dir = ang.ToRotationVector2(), perp = dir.RotatedBy(MathHelper.PiOver2);
        float comp = m.Comp * sobe;
        Vector2 ponta = m.Base + dir * comp;
        // o arco da queda, marcado enquanto ele sobe e balança
        if (idade < SobeMastro + BalancaMastro)
        {
            float k = Math.Min(1f, idade / 20f);
            Vector2 antes = m.Base + new Vector2(0f, -m.Comp);
            for (int s = 1; s <= 12; s++)
            {
                float a = -MathHelper.PiOver2 + m.Lado * MathHelper.PiOver2 * s / 12f;
                Vector2 q = m.Base + a.ToRotationVector2() * m.Comp;
                ArteChefe.Linha(antes, q, Color.Red * (0.3f * k), 3f);
                antes = q;
            }
            ArteChefe.Linha(m.Base, m.Base + new Vector2(m.Lado * m.Comp, 0f), Color.Red * (0.35f * k), 4f);
        }
        Color luz = Color.Lerp(Lighting.GetColor((int)(m.Base.X / 16f), (int)(m.Base.Y / 16f) - 4), Color.White, 0.4f);
        ArteChefe.Linha(m.Base, ponta, ArteChefe.Mult(new Color(50, 34, 22), luz) * alfa, 24f);
        ArteChefe.Linha(m.Base, ponta, ArteChefe.Mult(new Color(112, 78, 48), luz) * alfa, 18f);
        if (sobe < 0.5f) return;
        // a verga com o pano rasgado, em verde de fantasma
        Vector2 verga = m.Base + dir * comp * 0.72f, verga2 = m.Base + dir * comp * 0.42f;
        ArteChefe.Linha(verga - perp * 130f, verga + perp * 130f, ArteChefe.Mult(new Color(90, 62, 40), luz) * alfa, 9f);
        for (int s = 0; s < 6; s++)
        {
            float u = s / 6f;
            Vector2 q = Vector2.Lerp(verga, verga2, u + 0.08f);
            float w = 120f - 25f * u + (float)Math.Sin(idade * 0.2f + s) * 8f;
            ArteChefe.Linha(q - perp * w, q + perp * w, Verde * (0.18f * alfa), 16f);
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaAlmirante>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Almirante(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(AlmiranteAfogado));
}

// Marujo afogado: fantasma da tripulação que ronda o jogador, investe com o sabre e atira uma alma de vez em quando.
public class MarujoAfogado : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/AlmiranteAfogado/AlmiranteAfogadoLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<AlmiranteAfogado>();
    protected override int Poeira => DustID.GreenFairy;
    protected override float EscalaArte => Porte.Lacaio(AlmiranteAfogado.Esc);

    public override void SetDefaults()
    {
        NPC.width = 56; NPC.height = 60;
        NPC.lifeMax = 2400; NPC.damage = 84; NPC.defense = 24;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.3f;
        NPC.HitSound = SoundID.NPCHit54; NPC.DeathSound = SoundID.NPCDeath52;
        NPC.aiStyle = -1;
        NPC.alpha = 40;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        // Farol que revela: com o farol do Almirante aceso, o marujo só aparece (e só leva dano) dentro da luz
        bool escondido = false;
        if (AlmiranteAfogado.FarolAceso)
        {
            bool luz = AlmiranteAfogado.NaLuz(NPC.Center);
            NPC.alpha = luz ? Math.Max(40, NPC.alpha - 50) : Math.Min(255, NPC.alpha + 30);
            NPC.dontTakeDamage = !luz;
            escondido = !luz;
        }
        else if (NPC.dontTakeDamage || NPC.alpha > 40)
        {
            NPC.dontTakeDamage = false;
            NPC.alpha = Math.Max(40, NPC.alpha - 20);
        }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        int ciclo = 150;
        int k = ((int)NPC.ai[2] + (int)NPC.ai[1] * 37) % ciclo;
        if (k < 96)
        {
            // ronda em volta do jogador
            float ang = NPC.ai[1] * 1.6f + NPC.ai[2] * 0.02f;
            Vector2 quer = p.Center + ang.ToRotationVector2() * 330f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.05f, 0.1f);
            if (k == 50 && Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * 9f,
                    ModContent.ProjectileType<ProjChefe>(), Escala.Proj(28), 0f, Main.myPlayer, 216, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.2f);
        }
        else if (k < 112)
        {
            NPC.velocity *= 0.85f;   // para e mira
            if (k == 96) { Atacando = true; quadroAtaque = 0; }
        }
        else if (k == 112)
            NPC.velocity = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * 17f * Escala.Ritmo;   // investida de sabre
        NPC.spriteDirection = (NPC.velocity.X != 0 ? NPC.velocity.X : p.Center.X - NPC.Center.X) > 0 ? -1 : 1;
        if (escondido) return;
        Lighting.AddLight(NPC.Center, 0.2f, 0.7f, 0.5f);
        if (!Main.dedServ && Main.rand.NextBool(5))
            Vfx.Soltar(Vfx.PGlow, NPC.Center + Main.rand.NextVector2Circular(20f, 30f), new Vector2(0, -1f), new Color(110, 255, 170), 40f, 16);
    }
}
