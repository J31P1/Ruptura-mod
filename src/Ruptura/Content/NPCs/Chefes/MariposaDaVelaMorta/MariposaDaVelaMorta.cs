using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaMariposaDaVelaMorta;

namespace Ruptura.Content.NPCs.Chefes.MariposaDaVelaMorta;

// Mariposa da Vela Morta (chefe 17, depois do Rei Slime, superfície à noite): apaga as tochas em volta e fica mais
// forte perto da luz. As larvas de cera que ela solta viram velas acesas se ninguém matar, e cada vela acesa
// deixa a mariposa mais rápida e mais forte. Fase 1: poeira de mariposa e mergulhos. Fase 2: asas em chamas.
[AutoloadBossHead]
public class MariposaDaVelaMorta : ChefeBase
{
    const int Voar = 0, Poeira = 1, Mergulho = 2, Larvas = 3, Chamas = 4;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaMariposaDaVelaMorta.Colunas;
    protected override int TotalFases => 2;
    protected override float[] Limiares => new[] { 0.5f };
    protected override Anim AnimTransicao(int deFase) => Trans12;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 2600;
    protected override int DanoBase => 20;
    protected override int DefesaBase => 6;
    protected override string NomeTrilha => "chefe17_mariposa";
    protected override int MusicaReserva => MusicID.Boss1;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/MariposaDaVelaMorta/MariposaDaVelaMorta_Fundo";
    public override Color CorTema => new(255, 200, 120);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraNatureza>();
    protected override int PoeiraTema => DustID.Torch;
    protected override float Rastro => Estado == Mergulho ? 0.8f : 0f;

    // velas acesas por perto: cada uma dá 12% de força e velocidade
    int velas;
    float Forca => (1f + 0.12f * velas + (Fase == 2 ? 0.15f : 0f)) * (Furiosa ? 1.6f : 1f);

    // um pouco maior que o Olho de Cthulhu (pedido do jogador)
    public const float Esc = 1.5f;
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => 1.2f;
    protected override float NucleoContato => 0.6f;

    // como a Abelha Rainha fora da selva: longe da superfície ou de dia, ela se enfurece
    int fora;
    bool Furiosa => fora > 120;
    public override float PulsoBarra => Math.Min(1f, velas * 0.25f);

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = (int)(CaixaL1 * 0.6f * Esc);
        NPC.height = (int)(CaixaA1 * 0.5f * Esc);
        NPC.HitSound = SoundID.NPCHit32;
        NPC.DeathSound = SoundID.NPCDeath35;
        NPC.value = Item.buyPrice(gold: 3);
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : F2Idle;
        return (int)Estado switch
        {
            Poeira => (F1Poeira, 5, false),
            Chamas => (F2Chamas, 4, false),
            _ => (idle, Estado == Mergulho ? 3 : 5, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(8f);
        Tocar("golpe3", 1f, -0.3f);
    }

    protected override void AoTransicionar(int t)
    {
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Torch, 0, -3f, 0, default, 1.6f).noGravity = true;
    }

    protected override void AoMorrerAnim(int t)
    {
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Smoke, 0, -1.5f, 100, default, 1.4f);
    }

    void ContarVelas()
    {
        velas = 0;
        int tipo = ModContent.NPCType<LarvaDeCera>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == tipo && n.ai[1] == 1f && n.Distance(NPC.Center) < 1400f) velas++;
        }
    }

    // apaga tochas em volta do alvo (só servidor; manda os blocos no multiplayer)
    void ApagarTochas(Player alvo, int raio)
    {
        if (!Servidor) return;
        int cx = (int)(alvo.Center.X / 16f), cy = (int)(alvo.Center.Y / 16f);
        int apagadas = 0;
        for (int x = cx - raio; x <= cx + raio; x++)
            for (int y = cy - raio; y <= cy + raio; y++)
            {
                if (!WorldGen.InWorld(x, y, 2)) continue;
                ref Tile t = ref Main.tile[x, y];
                if (!t.HasTile || t.TileType != TileID.Torches || t.TileFrameX >= 66) continue;
                t.TileFrameX = (short)(t.TileFrameX + 66);
                apagadas++;
                if (Main.netMode == NetmodeID.Server) NetMessage.SendTileSquare(-1, x, y, 1);
                if (!Main.dedServ)
                    for (int k = 0; k < 4; k++) Dust.NewDust(new Vector2(x * 16, y * 16), 16, 16, DustID.Smoke, 0, -1f);
            }
        if (apagadas > 0) Tocar("golpe1", 0.6f, -0.4f);
    }

    protected override void IA(Player alvo)
    {
        if (Timer % 30 == 1) ContarVelas();
        int t = (int)Timer;
        bool noBioma = alvo.ZoneOverworldHeight && !Main.dayTime;
        if (!noBioma) fora++; else fora = Math.Max(0, fora - 3);
        if (fora == 121 && Main.netMode != NetmodeID.Server)
            Main.NewText("A Mariposa da Vela Morta se enfurece!", 255, 120, 60);
        if (Furiosa && !Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.RedTorch, 0, -2f, 0, default, 1.8f).noGravity = true;
        float f = Forca * Escala.Ritmo;
        if (Fase == 1 && t % 360 == 180) ApagarTochas(alvo, 28);
        if (!Main.dedServ && velas > 0 && Main.rand.NextBool(3))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Torch, 0, -2f).noGravity = true;
        Lighting.AddLight(NPC.Center, 0.6f * Forca, 0.4f * Forca, 0.15f);

        switch ((int)Estado)
        {
            case Voar:
            {
                // circula em volta do jogador, como mariposa em volta da chama
                float ang = Main.GameUpdateCount * 0.025f * f;
                Vector2 quer = alvo.Center + new Vector2((float)Math.Cos(ang) * 400f, -240f + (float)Math.Sin(ang * 2f) * 90f);
                Vector2 d = quer - NPC.Center;
                NPC.velocity = Vector2.Lerp(NPC.velocity, d.SafeNormalize(Vector2.Zero) * Math.Min(9f * f, d.Length() / 10f), 0.07f);
                NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
                NPC.rotation = NPC.velocity.X * 0.03f;
                if (t > (Furiosa ? 60 : 110) / f && Servidor)
                {
                    int[] op = Fase == 1 ? new[] { Poeira, Mergulho, Larvas, Poeira } : new[] { Chamas, Mergulho, Larvas, Chamas, Poeira };
                    int esc = op[Main.rand.Next(op.Length)];
                    if (esc == Larvas && ContarLarvas() >= 6) esc = Mergulho;
                    Mudar(esc);
                }
                break;
            }
            case Poeira:
            {
                NPC.velocity *= 0.93f;
                if (t == 20 || t == 40 || (Fase == 2 && t == 60))
                {
                    Tocar("golpe2", 0.8f, Main.rand.NextFloat(-0.2f, 0.2f));
                    int np = Furiosa ? 11 : 7;
                    for (int i = 0; i < np; i++)
                    {
                        Vector2 v = (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitY).RotatedBy(MathHelper.ToRadians(-45 + 90f * i / (np - 1))) * Main.rand.NextFloat(3f, 5f);
                        Atirar(NPC.Center, v, 14, 80 + Main.rand.Next(8), ProjChefe.Fumaca | ProjChefe.Atravessa | ProjChefe.Confunde | ProjChefe.Cor(5), 1.3f);
                    }
                }
                if (t > 14 * 5 + 10) Mudar(Voar);
                break;
            }
            case Mergulho:
            {
                int k = t % 70;
                if (k == 1)
                {
                    NPC.velocity *= 0.3f;
                    if (Servidor)
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjAviso>(), 0, 0, Main.myPlayer, 1100f, (alvo.Center - NPC.Center).ToRotation(), 4);
                }
                else if (k == 30)
                {
                    Tocar("golpe3", 0.9f, 0.2f);
                    NPC.velocity = (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * 16f * f;
                }
                else if (k > 30 && Fase == 2 && k % 4 == 0)
                    Atirar(NPC.Center, new Vector2(0, 1.5f), 16, 64 + Main.rand.Next(4), ProjChefe.Gravidade | ProjChefe.Brilho | ProjChefe.Queima | ProjChefe.Cor(4), 0.9f);
                else if (k < 30)
                    NPC.velocity *= 0.92f;
                NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
                NPC.rotation = NPC.velocity.X * 0.03f;
                if (t > 70 * (Fase == 2 ? 3 : 2)) Mudar(Voar);
                break;
            }
            case Larvas:
            {
                NPC.velocity *= 0.9f;
                if (t == 25 && Servidor)
                {
                    int n = Fase == 2 ? 3 : 2;
                    int tipo = ModContent.NPCType<LarvaDeCera>();
                    for (int i = 0; i < n; i++)
                    {
                        int id = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y + 50, tipo, 0, NPC.whoAmI);
                        if (id < Main.maxNPCs) { Main.npc[id].velocity = new Vector2(Main.rand.NextFloat(-4f, 4f), -2f); Main.npc[id].netUpdate = true; }
                    }
                    Tocar("golpe1", 0.7f, 0.3f);
                }
                if (t > 50) Mudar(Voar);
                break;
            }
            case Chamas:
            {
                NPC.velocity *= 0.92f;
                if (t % 12 == 0 && t >= 12 && t <= 60)
                {
                    Tocar("golpe2", 0.9f, 0.3f);
                    float base0 = (alvo.Center - NPC.Center).ToRotation();
                    int n = 5;
                    for (int i = 0; i < n; i++)
                    {
                        float a = base0 + MathHelper.ToRadians(-40 + 80f * i / (n - 1)) + (t / 12 % 2) * MathHelper.ToRadians(8);
                        Atirar(NPC.Center, a.ToRotationVector2() * 7.5f * Math.Min(1.3f, f), 18, 68 + i % 4, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Queima | ProjChefe.Cor(4));
                    }
                }
                if (t == 40)
                    for (int i = 0; i < 10; i++)
                        Atirar(alvo.Center + new Vector2(Main.rand.NextFloat(-500, 500), -520f), new Vector2(0, 2f), 16, 64 + Main.rand.Next(4), ProjChefe.Gravidade | ProjChefe.Brilho | ProjChefe.Queima | ProjChefe.Atravessa | ProjChefe.Cor(4));
                if (t > 17 * 4 + 6) Mudar(Voar);
                break;
            }
        }
    }

    int ContarLarvas()
    {
        int n = 0, tipo = ModContent.NPCType<LarvaDeCera>();
        for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == tipo) n++;
        return n;
    }

    public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers)
    {
        modifiers.SourceDamage *= Forca;
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaMariposa>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Mariposa()) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => NPC.SetEventFlagCleared(ref RupturaWorldSystem.DownedMariposa, -1);
}

// Larva de cera: rasteja no chão e, depois de 8 segundos viva, vira uma vela acesa parada (ai[1] = 1).
// Cada vela acesa fortalece a Mariposa; quebrar a vela é a resposta.
public class LarvaDeCera : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/MariposaDaVelaMorta/MariposaDaVelaMortaLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<MariposaDaVelaMorta>();
    protected override int Poeira => DustID.Torch;

    public override void SetDefaults()
    {
        NPC.width = 30; NPC.height = 24;
        NPC.lifeMax = 90; NPC.damage = 14; NPC.defense = 2;
        NPC.knockBackResist = 0.5f;
        NPC.HitSound = SoundID.NPCHit1; NPC.DeathSound = SoundID.NPCDeath1;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        bool vela = NPC.ai[1] == 1f;
        NPC.ai[2]++;
        if (!ChefeVivo && NPC.ai[2] > 60) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        if (vela)
        {
            NPC.velocity.X *= 0.8f;
            NPC.damage = 0;
            Lighting.AddLight(NPC.Top, 1.0f, 0.75f, 0.35f);
            if (!Main.dedServ && Main.rand.NextBool(3))
                Dust.NewDustDirect(NPC.Top - new Vector2(4, 10), 8, 6, DustID.Torch, 0, -1.5f).noGravity = true;
            return;
        }
        NPC.TargetClosest();
        Player p = Main.player[NPC.target];
        float dir = p.Center.X > NPC.Center.X ? 1 : -1;
        if (NPC.velocity.Y == 0f) NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * 1.6f, 0.1f);
        NPC.spriteDirection = dir > 0 ? -1 : 1;
        if (NPC.collideX && NPC.velocity.Y == 0f) NPC.velocity.Y = -5f;
        if (NPC.ai[2] > 480 && Main.netMode != NetmodeID.MultiplayerClient)
        {
            NPC.ai[1] = 1f;
            NPC.netUpdate = true;
            if (!Main.dedServ)
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item45, NPC.Center);
        }
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (NPC.ai[1] == 1f)
        {
            // vela acesa: a larva endurece em cera clara, com chama em cima
            Texture2D tex = TextureAssets.Npc[Type].Value;
            spriteBatch.Draw(tex, NPC.Center - screenPos, NPC.frame, new Color(255, 240, 210), 0f, new Vector2(LL / 2f, LA / 2f), 1f, SpriteEffects.None, 0f);
            Texture2D chama = ArteChefe.P(64 + (int)(Main.GameUpdateCount / 6 % 4));
            spriteBatch.Draw(chama, NPC.Top - screenPos - new Vector2(0, 8), null, Color.White, 0f, chama.Size() / 2f, 1f, SpriteEffects.None, 0f);
            return false;
        }
        return base.PreDraw(spriteBatch, screenPos, drawColor);
    }
}
