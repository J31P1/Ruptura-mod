using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Biomas;

// Inimigos próprios do Sonho Afogado (0.8.0n). Folha de 18 quadros como os outros biomas.
// Cada um diz em que zona aparece (superfície, Leito, Raízes). Nas Raízes, que só abrem no hardmode,
// eles nascem mais fortes: vida x3, dano x2 e mais defesa.
public abstract class InimigoSonho : InimigoBioma
{
    protected override bool DoGeodo => false;
    protected override int Debuff => BuffID.Slow;
    protected override int TempoDebuff => 180;
    protected abstract int Zonas { get; }
    protected virtual int PoeiraCorpo => DustID.BlueTorch;

    protected void BaseSonho(int vida, int dano, int defesa, float recuo, int ai, int tipoIA, int largura, int altura)
    {
        Base(vida, dano, defesa, recuo, ai, tipoIA, largura, altura);
        NPC.value = 260;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
    }

    public override float SpawnChance(NPCSpawnInfo info)
    {
        if (NaAgua != info.Water || !BiomasSub.NoSonho()) return 0f;
        return (BiomasSub.ZonaSonho(info.SpawnTileX, info.SpawnTileY) & Zonas) != 0 ? Chance : 0f;
    }

    public override void AI()
    {
        if (NPC.localAI[1] == 0f)
        {
            NPC.localAI[1] = 1f;
            Point t = NPC.Center.ToTileCoordinates();
            if ((BiomasSub.ZonaSonho(t.X, t.Y) & BiomasSub.ZRaizes) != 0 && BiomasSub.NoSonho())
            {
                NPC.damage *= 2;
                NPC.defense += NPC.defense / 2 + 10;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    NPC.lifeMax *= 3;
                    NPC.life = NPC.lifeMax;
                    NPC.netUpdate = true;
                }
            }
        }
        base.AI();
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {
        Ataque = 30;
        target.AddBuff(Debuff, TempoDebuff);
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < (NPC.life <= 0 ? 20 : 4); i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, PoeiraCorpo, hit.HitDirection * 2f, -2f, 0, default, 1.1f).noGravity = true;
    }

    public override void ModifyNPCLoot(NPCLoot loot)
    {
        global::Ruptura.Content.NPCs.Chefes.SaqueCatalogo.DeInimigo(loot, Origem.SonhoAfogado, 3, 2, 5, 3, 1, 2);
    }
}

// Afogado com lanterna: anda pela margem e deixa lento quem toca.
public class AfogadoLanterna : InimigoSonho
{
    protected override int Zonas => BiomasSub.ZRasa;
    protected override float Chance => 0.4f;
    public override void SetDefaults() => BaseSonho(70, 22, 8, 0.5f, 3, NPCID.Zombie, 30, 50);
    protected override void Extra() => Lighting.AddLight(NPC.Center, 0.35f, 0.3f, 0.12f);
}

// Água-viva sino: boia na água e confunde.
public class AguaVivaSino : InimigoSonho
{
    protected override int Zonas => BiomasSub.ZRasa | BiomasSub.ZLeito;
    protected override bool NaAgua => true;
    protected override float Chance => 0.5f;
    protected override int Debuff => BuffID.Confused;
    protected override int TempoDebuff => 120;
    public override void SetDefaults()
    {
        BaseSonho(55, 24, 6, 0.4f, 18, NPCID.BlueJellyfish, 30, 36);
        NPC.noGravity = true;
    }
    protected override void Extra() => Lighting.AddLight(NPC.Center, 0.15f, 0.25f, 0.55f);
}

// Enguia onírica: corta e faz sangrar.
public class EnguiaOnirica : InimigoSonho
{
    protected override int Zonas => BiomasSub.ZRasa;
    protected override bool NaAgua => true;
    protected override float Chance => 0.45f;
    protected override int Debuff => BuffID.Bleeding;
    protected override int TempoDebuff => 300;
    public override void SetDefaults()
    {
        BaseSonho(60, 26, 6, 0.3f, 16, NPCID.Piranha, 40, 24);
        NPC.noGravity = true;
    }
}

// Peixe abissal: a água funda do Leito e das Raízes.
public class PeixeAbissal : InimigoSonho
{
    protected override int Zonas => BiomasSub.ZLeito | BiomasSub.ZRaizes;
    protected override bool NaAgua => true;
    protected override float Chance => 0.5f;
    protected override int Debuff => BuffID.Bleeding;
    protected override int TempoDebuff => 300;
    public override void SetDefaults()
    {
        BaseSonho(90, 30, 10, 0.2f, 16, NPCID.Piranha, 44, 28);
        NPC.noGravity = true;
    }
    protected override void Extra() => Lighting.AddLight(NPC.Center + new Vector2(NPC.direction * 18f, -8f), 0.1f, 0.3f, 0.3f);
}

// Esqueleto com lanterna: queima quem toca.
public class EsqueletoLanterna : InimigoSonho
{
    protected override int Zonas => BiomasSub.ZLeito;
    protected override float Chance => 0.4f;
    protected override int Debuff => BuffID.OnFire;
    protected override int TempoDebuff => 240;
    protected override int PoeiraCorpo => DustID.Bone;
    public override void SetDefaults()
    {
        BaseSonho(95, 28, 12, 0.4f, 3, NPCID.Skeleton, 30, 50);
        NPC.HitSound = SoundID.NPCHit2;
        NPC.DeathSound = SoundID.NPCDeath2;
    }
    protected override void Extra() => Lighting.AddLight(NPC.Center, 0.45f, 0.3f, 0.1f);
}

// Tecelã sonâmbula: flutua através das paredes e apaga a luz em volta de quem toca.
public class TecelaSonambula : InimigoSonho
{
    protected override int Zonas => BiomasSub.ZLeito | BiomasSub.ZRaizes;
    protected override float Chance => 0.3f;
    protected override int Debuff => BuffID.Darkness;
    protected override int TempoDebuff => 300;
    protected override int PoeiraCorpo => DustID.PurpleTorch;
    public override void SetDefaults()
    {
        BaseSonho(80, 26, 10, 0.3f, 22, NPCID.Ghost, 36, 48);
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.alpha = 60;
    }
}

// Aranha agulha: sobe pelas paredes e envenena.
public class AranhaAgulha : InimigoSonho
{
    protected override int Zonas => BiomasSub.ZLeito | BiomasSub.ZRaizes;
    protected override float Chance => 0.35f;
    protected override int Debuff => BuffID.Poisoned;
    protected override int TempoDebuff => 300;
    protected override int PoeiraCorpo => DustID.Shadowflame;
    public override void SetDefaults()
    {
        BaseSonho(85, 28, 10, 0.3f, 40, NPCID.WallCreeperWall, 40, 40);
        NPC.noGravity = true;
    }
}

// Bolha de pesadelo: flutua pelo Leito e estoura quando alguém chega perto, soltando um ou dois pesadelos.
public class BolhaDePesadelo : ModNPC
{
    public override string Texture => "Ruptura/Content/Biomas/Inimigos/BolhaDePesadelo";

    public override void SetStaticDefaults() => Main.npcFrameCount[Type] = 4;

    public override void SetDefaults()
    {
        NPC.width = NPC.height = 28;
        NPC.lifeMax = 5;
        NPC.damage = 0;
        NPC.defense = 0;
        NPC.knockBackResist = 0.8f;
        NPC.noGravity = true;
        NPC.aiStyle = -1;
        NPC.value = 0;
        NPC.alpha = 40;
        NPC.npcSlots = 0.5f;
        NPC.HitSound = SoundID.Item54;
        NPC.DeathSound = SoundID.Item54;
    }

    public override float SpawnChance(NPCSpawnInfo info)
    {
        if (info.Water || !BiomasSub.NoSonho()) return 0f;
        int z = BiomasSub.ZonaSonho(info.SpawnTileX, info.SpawnTileY);
        return z == BiomasSub.ZLeito ? 0.3f : z == BiomasSub.ZRaizes ? 0.12f : 0f;
    }

    public override void AI()
    {
        NPC.TargetClosest(false);
        float t = ++NPC.ai[0];
        NPC.velocity = new Vector2((float)Math.Sin(t * 0.02f + NPC.whoAmI) * 0.6f, (float)Math.Sin(t * 0.05f) * 0.4f - 0.05f);
        Lighting.AddLight(NPC.Center, 0.35f, 0.15f, 0.45f);
        if (Main.netMode == NetmodeID.MultiplayerClient || NPC.ai[3] != 0f) return;
        Player p = Main.player[NPC.target];
        if (p.active && !p.dead && NPC.Distance(p.Center) < 80f)
        {
            NPC.ai[3] = 1f;
            Soltar();
            SoundEngine.PlaySound(SoundID.Item54, NPC.Center);
            if (!Main.dedServ)
                for (int i = 0; i < 16; i++)
                    Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Shadowflame, 0f, 0f, 0, default, 1.3f).noGravity = true;
            NPC.life = 0;
            NPC.active = false;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, default, NPC.whoAmI);
        }
    }

    public override void OnKill()
    {
        if (NPC.ai[3] != 0f) return;
        NPC.ai[3] = 1f;
        Soltar();
    }

    void Soltar()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        int[] tipos = { ModContent.NPCType<EsqueletoLanterna>(), ModContent.NPCType<TecelaSonambula>(), ModContent.NPCType<AranhaAgulha>() };
        int n = Main.rand.Next(1, 3);
        for (int i = 0; i < n; i++)
            NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X + Main.rand.Next(-20, 21), (int)NPC.Center.Y + 10, tipos[Main.rand.Next(tipos.Length)]);
    }

    public override void FindFrame(int frameHeight)
    {
        NPC.frameCounter++;
        NPC.frame.Y = (int)(NPC.frameCounter / 8 % 4) * frameHeight;
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < (NPC.life <= 0 ? 14 : 3); i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Shadowflame, 0f, 0f, 0, default, 1.1f).noGravity = true;
    }
}
