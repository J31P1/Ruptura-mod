using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaMaeDasMares;

namespace Ruptura.Content.NPCs.Chefes.MaeDasMares;

// Mãe das Marés Paradas (chefe 3): para a água no tempo. Enquanto o tempo está parado, os projéteis dela ficam
// suspensos no ar e a água vira chão: dá para andar sobre as ondas paradas. Quando o tempo volta, tudo cai de uma vez.
// Fase 1: gotas suspensas e maré. Fase 2: parada do tempo. Fase 3: aceleração do tempo.
// 0.7.3 (golpes só dela): a parede de gelo com vão virou o Rebobinar (as gotas voltam pelo mesmo caminho até ela) e
// as investidas viraram a Aceleração (o tempo corre rápido e depois lento para tudo, o jogador também).
[AutoloadBossHead]
public class MaeDasMares : ChefeBase
{
    const int Pairar = 0, Gotas = 1, Rebobinar = 2, Tempo = 3, Aceleracao = 4;
    public const int InicioParada = 34, DuracaoParada = 170;

    // ligado pelo sistema abaixo enquanto qualquer Mãe está com o tempo parado
    public static bool TempoParado;
    // ritmo do tempo na Aceleração (1 = normal): os tiros dela, os filhos e o jogador andam nesse ritmo
    public static float TempoRitmo = 1f;

    // Aceleração: rápido de 20 a 140, lento de 150 a 270
    public const int AcelIni = 20, AcelFim = 140, LentoIni = 150, LentoFim = 270;
    public const float Rapido = 1.6f, Lento = 0.55f;
    public float RitmoDoTempo => Estado != Aceleracao ? 1f
        : Timer >= AcelIni && Timer < AcelFim ? Rapido : Timer >= LentoIni && Timer < LentoFim ? Lento : 1f;

    // Rebobinar: gotas lançadas (índice e tique em que saíram), só no servidor
    readonly System.Collections.Generic.List<(int id, int nasceu)> fitas = new();

    void VirarFitas(int t, bool voltar)
    {
        if (!Servidor) return;
        int tipo = ModContent.ProjectileType<ProjChefe>();
        foreach (var (id, nasceu) in fitas)
        {
            Projectile pr = Main.projectile[id];
            if (!pr.active || pr.type != tipo) continue;
            pr.velocity = -pr.velocity;
            // na volta, a gota some quando chega de novo onde saiu
            pr.timeLeft = voltar ? Math.Max(2, t - nasceu) : 220;
            pr.netUpdate = true;
        }
    }

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaMaeDasMares.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.7f, 0.35f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 5600;
    protected override int DanoBase => 30;
    protected override int DefesaBase => 12;
    protected override string NomeTrilha => "chefe03_mae";
    protected override int MusicaReserva => MusicID.Boss3;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/MaeDasMares/MaeDasMares_Fundo";
    public override Color CorTema => new(150, 235, 255);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraMarGelo>();
    protected override int PoeiraTema => DustID.IceTorch;
    protected override float Rastro => Estado == Aceleracao && RitmoDoTempo > 1f ? 0.9f : 0.15f;
    public bool Parando => Estado == Tempo && Timer >= InicioParada && Timer < InicioParada + DuracaoParada;
    public override float PulsoFundo => Parando ? 1f : 0f;
    public const float Esc = 3f;   // do tamanho da Imperatriz da Luz (pedido do jogador)
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => 1.5f;
    protected override float NucleoContato => 0.5f;
    protected override float Folga => NPC.height * 0.5f + 120f;

    // só luta no mar da praia: longe dele por 3 segundos, ela se enfurece (como o Duque Peixe-Dragão fora do oceano)
    int foraDoMar;
    bool Furia => foraDoMar > 180;

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = (int)(CaixaL1 * 0.55f * Esc);
        NPC.height = (int)(CaixaA1 * 0.6f * Esc);
        NPC.HitSound = SoundID.NPCHit25;
        NPC.DeathSound = SoundID.NPCDeath28;
        NPC.value = Item.buyPrice(gold: 8);
    }

    protected override bool QuadroRuim(int i) => Em(i, F1Gotas, 7, 7) || Em(i, F2Tempo, 12, 14);

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : Fase == 2 ? F2Idle : F3Idle;
        return (int)Estado switch
        {
            Gotas => Fase == 1 ? (F1Gotas, 6, true) : Fase == 2 ? (F2Tempo, 4, true) : (F3Investida, 4, true),
            Rebobinar => Fase == 1 ? (F1Onda, 5, false) : Fase == 2 ? (F2Tempo, 5, false) : (F3Investida, 5, false),
            Tempo => (F2Tempo, Timer < InicioParada + DuracaoParada ? 3 : 6, false),
            Aceleracao => (F3Investida, RitmoDoTempo > 1f ? 2 : RitmoDoTempo < 1f ? 6 : 3, true),
            _ => (idle, 7, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(8f);
        Lacaios(nova == 2 ? 2 : 3);
    }

    protected override void AoTransicionar(int t)
    {
        if (t == 1) Tocar("golpe4", 1f, -0.4f);
        if (!Main.dedServ && Main.rand.NextBool(2))
        {
            Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.IceTorch, 0, -3f, 0, default, 1.4f);
            d.noGravity = true;
        }
    }

    protected override void AoMorrerAnim(int t)
    {
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Water, Main.rand.NextFloat(-3, 3), -2f).noGravity = true;
        if (t == 50) Tocar("golpe2", 1f, -0.5f);
    }

    void Lacaios(int n)
    {
        if (!Servidor) return;
        int tipo = ModContent.NPCType<FilhoDaMare>();
        for (int k = 0; k < n; k++)
            NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X + Main.rand.Next(-80, 80), (int)NPC.Center.Y, tipo, NPC.whoAmI, NPC.whoAmI);
    }

    void Nadar(Player alvo, Vector2 desvio, float vel)
    {
        Vector2 quer = alvo.Center + desvio;
        Vector2 d = quer - NPC.Center;
        NPC.velocity = Vector2.Lerp(NPC.velocity, d.SafeNormalize(Vector2.Zero) * Math.Min(vel, d.Length() / 14f), 0.05f);
        NPC.spriteDirection = alvo.Center.X > NPC.Center.X ? -1 : 1;
        NPC.rotation = NPC.velocity.X * 0.02f;
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        bool noMar = alvo.ZoneBeach;
        if (!noMar) foraDoMar++; else foraDoMar = Math.Max(0, foraDoMar - 4);
        if (foraDoMar == 181 && Main.netMode != NetmodeID.Server)
            Main.NewText("A Mãe das Marés se enfurece longe do mar!", 90, 200, 255);
        NPC.damage = (int)(DanoBase * Escala.Dano * (Furia ? 1.7f : 1f));
        float ritmo = Escala.Ritmo * (Furia ? 1.5f : 1f);
        if (Furia && !Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.RedTorch, 0, -2f, 0, default, 2f).noGravity = true;
        Lighting.AddLight(NPC.Center, 0.3f, 0.6f, 0.8f);
        switch ((int)Estado)
        {
            case Pairar:
            {
                float lado = (float)Math.Sin(Main.GameUpdateCount * 0.015f) * 320f;
                Nadar(alvo, new Vector2(lado * 1.3f, -NPC.height * 0.5f - 160f), (Fase == 3 ? 10f : 7f) * (Furia ? 1.6f : 1f));
                if (t > 100 / ritmo && Servidor)
                {
                    int[] op = Fase switch
                    {
                        1 => new[] { Gotas, Rebobinar },
                        2 => new[] { Gotas, Rebobinar, Tempo, Tempo },
                        _ => new[] { Rebobinar, Tempo, Aceleracao, Aceleracao },
                    };
                    Mudar(op[Main.rand.Next(op.Length)]);
                }
                break;
            }
            case Gotas:
            {
                // gotas suspensas sobre o jogador: param, apontam e caem
                Nadar(alvo, new Vector2(0, -NPC.height * 0.5f - 220f), 5f);
                if (t % (int)(14 / ritmo) == 0 && t < 120)
                {
                    Tocar("golpe1", 0.6f, Main.rand.NextFloat(-0.2f, 0.3f));
                    Vector2 pos = alvo.Center + new Vector2(Main.rand.NextFloat(-520f, 520f), -360f + Main.rand.NextFloat(-40f, 40f));
                    if (Fase >= 2) Atirar(alvo.Center + new Vector2(Main.rand.NextFloat(-520f, 520f), 360f), new Vector2(0, -3f), 22, 48 + Main.rand.Next(8),
                        ProjChefe.Para | ProjChefe.Congela | ProjChefe.Atravessa | ProjChefe.Brilho | ProjChefe.Cor(2), 1.1f);
                    Atirar(pos, new Vector2(0, 3f), 22, 48 + Main.rand.Next(8), ProjChefe.Para | ProjChefe.Congela | ProjChefe.Atravessa | ProjChefe.Brilho | ProjChefe.Cor(2), 1.1f);
                }
                if (t > 150) Mudar(Pairar);
                break;
            }
            case Rebobinar:
            {
                // Rebobinar: lança leques de gotas que seguem reto; no tique do relógio o tempo volta e todas fazem o
                // mesmo caminho de volta até ela (desvie na ida e na volta). Na fase 3 o tempo anda de novo e elas saem outra vez.
                NPC.velocity *= 0.92f;
                int leques = Fase == 1 ? 3 : 4;
                if (t == 1) fitas.Clear();
                if (t >= 16 && t < 16 + leques * 18 && (t - 16) % 18 == 0)
                {
                    Tocar("golpe1", 0.8f, 0.1f + (t - 16) / 18 * 0.1f);
                    int n = 5 + Fase;
                    Vector2 dir = (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                    float abre = MathHelper.ToRadians(Fase == 1 ? 60 : 80);
                    float giro = (t - 16) / 18 % 2 == 0 ? 0f : abre / n / 2f;
                    for (int i = 0; i < n; i++)
                    {
                        float a = -abre / 2 + abre * i / (n - 1) + giro;
                        int id = Atirar(NPC.Center, dir.RotatedBy(a) * (7.5f + Fase * 0.5f) * ritmo, 22, 56 + i % 8,
                            ProjChefe.Atravessa | ProjChefe.Brilho | ProjChefe.Congela | ProjChefe.Cor(2), 1.15f);
                        if (id >= 0) fitas.Add((id, t));
                    }
                }
                int volta = 16 + leques * 18 + 26;
                // o relógio avisa: tique-taque e o brilho juntando nela
                if (t == volta - 24) Tocar("golpe4", 0.9f, 0.5f);
                if (t > volta - 24 && t < volta) Vfx.Carga(NPC.Center, CorTema, 240f, 2);
                if (t == volta)
                {
                    Tocar("golpe4", 1f, -0.5f);
                    Tremor(6f);
                    Vfx.Choque(NPC.Center, CorTema, 300f, 30, 2);
                    Vfx.Clarao(CorTema, 0.12f);
                    VirarFitas(t, true);
                }
                if (Fase == 3 && t == volta + 36)
                {
                    Tocar("golpe4", 1f, 0.6f);
                    Vfx.Choque(NPC.Center, CorTema, 220f, 24, 1);
                    VirarFitas(t, false);
                }
                if (t > volta + (Fase == 3 ? 110 : 80)) { fitas.Clear(); Mudar(Pairar); }
                break;
            }
            case Tempo:
            {
                NPC.velocity *= 0.9f;
                if (t == 10) Tocar("golpe4");
                if (t == InicioParada)
                {
                    Tremor(10f);
                    // anel de pérolas paradas em volta do jogador: quando o tempo voltar, fecham no centro
                    int n = Fase == 3 ? 14 : 10;
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 pos = alvo.Center + (MathHelper.TwoPi * i / n).ToRotationVector2() * 300f;
                        Atirar(pos, (alvo.Center - pos).SafeNormalize(Vector2.Zero) * 7.5f, 22, 48 + i % 8, ProjChefe.Congela | ProjChefe.Atravessa | ProjChefe.Brilho | ProjChefe.Cor(2), 1.1f);
                    }
                }
                if (Parando && t % 24 == 0)
                {
                    // durante a parada, a Mãe se move livre e deixa mais gotas no ar
                    NPC.Center = Vector2.Lerp(NPC.Center, alvo.Center + new Vector2(Main.rand.NextFloat(-400, 400), -NPC.height * 0.5f - 160f), 0.25f);
                    Atirar(NPC.Center, (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * 9f, 22, 40 + Main.rand.Next(8), ProjChefe.Congela | ProjChefe.Atravessa | ProjChefe.Cor(2));
                }
                if (t == InicioParada + DuracaoParada) { Tocar("golpe2"); Tremor(8f); }
                if (t > InicioParada + DuracaoParada + 40) Mudar(Fase == 3 ? Aceleracao : Pairar);
                break;
            }
            case Aceleracao:
            {
                // Aceleração: o tempo corre rápido (tiros, filhos e jogador 60% mais rápidos) e depois lento (45% mais
                // lentos). Ela não muda de ritmo: no rápido metralha gotas, no lento cerca o jogador de gotas que vêm devagar.
                float r = RitmoDoTempo;
                Nadar(alvo, new Vector2((float)Math.Sin(Main.GameUpdateCount * 0.02f) * 360f, -NPC.height * 0.5f - 170f), 7f);
                if (t == 4) { Tocar("golpe4", 1f, 0.7f); Vfx.Choque(NPC.Center, CorTema, 260f, 26, 2); }
                if (t == AcelIni) { Tocar("golpe4", 1f, 0.9f); Vfx.Clarao(new Color(255, 245, 220), 0.12f); }
                if (t == LentoIni) { Tocar("golpe4", 1f, -0.8f); Vfx.Clarao(CorTema, 0.15f); }
                if (t == LentoFim) Tocar("golpe2", 0.8f, 0f);
                if (r > 1f && t % 10 == 0)
                    Atirar(NPC.Center, (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitY).RotatedByRandom(0.25) * 8f, 20, 40 + Main.rand.Next(8),
                        ProjChefe.Congela | ProjChefe.Atravessa | ProjChefe.Brilho | ProjChefe.Cor(2), 0.9f);
                if (r < 1f && (t - LentoIni) % 26 == 0)
                {
                    float giro = Main.rand.NextFloat(MathHelper.TwoPi);
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 pos = alvo.Center + (giro + MathHelper.TwoPi * i / 3f).ToRotationVector2() * 340f;
                        Atirar(pos, (alvo.Center - pos).SafeNormalize(Vector2.Zero) * 7f, 22, 48 + Main.rand.Next(8),
                            ProjChefe.Congela | ProjChefe.Atravessa | ProjChefe.Brilho | ProjChefe.Cor(2), 1.1f);
                    }
                }
                // o que o jogador vê: riscos de velocidade no rápido, ondas lentas no lento
                if (!Main.dedServ)
                {
                    if (r > 1f && Main.rand.NextBool(2))
                    {
                        Dust d = Dust.NewDustDirect(alvo.position, alvo.width, alvo.height, DustID.IceTorch, -alvo.velocity.X * 1.5f, 0f, 0, default, 1.3f);
                        d.noGravity = true;
                    }
                    if (r < 1f && t % 30 == 0) Vfx.Choque(alvo.Center, CorTema, 90f, 44, 1);
                }
                if (t > LentoFim + 30) Mudar(Pairar);
                break;
            }
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaMae>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in SaqueCatalogo.Regras(Origem.MaeDasMaresParadas)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => NPC.SetEventFlagCleared(ref RupturaWorldSystem.DownedMae, -1);
}

// Liga a parada do tempo antes de jogadores e projéteis andarem.
public class TempoParadoSystem : ModSystem
{
    public override void PreUpdatePlayers()
    {
        bool parado = false;
        float ritmo = 1f;
        int tipo = ModContent.NPCType<MaeDasMares>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (!n.active || n.type != tipo || n.ModNPC is not MaeDasMares m) continue;
            if (m.Parando) parado = true;
            if (m.RitmoDoTempo != 1f) ritmo = m.RitmoDoTempo;
        }
        MaeDasMares.TempoParado = parado;
        MaeDasMares.TempoRitmo = ritmo;
    }
}

// Com o tempo parado, a água vira chão: o jogador anda sobre as ondas paradas.
// Na Aceleração o jogador corre e usa os itens no ritmo do tempo.
public class MareParadaPlayer : ModPlayer
{
    public override void PostUpdateRunSpeeds()
    {
        float r = MaeDasMares.TempoRitmo;
        if (r == 1f) return;
        Player.maxRunSpeed *= r;
        Player.accRunSpeed *= r;
        Player.runAcceleration *= r;
    }

    public override float UseSpeedMultiplier(Item item) => MaeDasMares.TempoRitmo;

    public override void PostUpdateEquips()
    {
        if (!MaeDasMares.TempoParado) return;
        Player.waterWalk = true;
        Player.waterWalk2 = true;
        if (Player.whoAmI == Main.myPlayer && !Main.dedServ && Main.rand.NextBool(4))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.IceTorch, 0, 0, 120, default, 0.8f).noGravity = true;
    }
}

// Filho da maré: nada atrás do jogador e para junto com o tempo.
public class FilhoDaMare : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/MaeDasMares/MaeDasMaresLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<MaeDasMares>();
    protected override int Poeira => DustID.IceTorch;

    public override void SetDefaults()
    {
        NPC.width = 34; NPC.height = 28;
        NPC.lifeMax = 220; NPC.damage = 22; NPC.defense = 8;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.4f;
        NPC.HitSound = SoundID.NPCHit25; NPC.DeathSound = SoundID.NPCDeath28;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        if (MaeDasMares.TempoParado) { NPC.velocity = Vector2.Zero; return; }
        NPC.TargetClosest();
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        Vector2 d = p.Center - NPC.Center;
        NPC.velocity = Vector2.Lerp(NPC.velocity, d.SafeNormalize(Vector2.Zero) * 5.5f * MaeDasMares.TempoRitmo, 0.04f);
        NPC.spriteDirection = d.X > 0 ? -1 : 1;
        if (d.Length() < 120f && NPC.ai[2] % 50 == 0) { Atacando = true; quadroAtaque = 0; NPC.velocity = d.SafeNormalize(Vector2.Zero) * 10f; }
        Lighting.AddLight(NPC.Center, 0.2f, 0.45f, 0.55f);
    }
}
