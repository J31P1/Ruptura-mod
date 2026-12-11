using System;
using Microsoft.Xna.Framework;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Biomas;

// Inimigos da Cicatriz Celeste (hardmode, ilhas no céu) e da Forja Sem Sol (dentro da dimensão).
// Mesma folha dos inimigos da V1: 9 quadros andando e 9 atacando, virados para a direita.
public abstract class InimigoV3 : InimigoBioma
{
    protected override bool DoGeodo => true;
    protected abstract bool DaForja { get; }
    protected override int Debuff => DaForja ? ModContent.BuffType<MetalDerretido>() : ModContent.BuffType<Estilhaco>();
    protected override int TempoDebuff => DaForja ? 180 : 300;

    protected void BaseV3(int vida, int dano, int defesa, float recuo, int ai, int tipoIA, int largura, int altura)
    {
        Base(vida, dano, defesa, recuo, ai, tipoIA, largura, altura);
        NPC.value = DaForja ? 1400 : 900;
        if (DaForja)
        {
            NPC.lavaImmune = true;
            NPC.buffImmune[BuffID.OnFire] = true;
            NPC.buffImmune[BuffID.OnFire3] = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
        }
    }

    public override float SpawnChance(NPCSpawnInfo info)
    {
        if (NaAgua != info.Water)
            return 0f;
        if (DaForja)
            return BiomasV3.NaForja() ? Chance : 0f;
        return Main.hardMode && BiomasV3.NaCicatriz(info.Player) ? Chance : 0f;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {
        Ataque = 30;
        target.AddBuff(Debuff, TempoDebuff);
        if (DaForja)
            target.GetModPlayer<ForjaPlayer>().SomarCalor(8f);
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        int po = DaForja ? DustID.Torch : DustID.BlueCrystalShard;
        for (int i = 0; i < (NPC.life <= 0 ? 24 : 5); i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, po, hit.HitDirection * 2f, -2f, 0, default, 1.2f);
    }

    public override void ModifyNPCLoot(NPCLoot loot)
    {
        Origem o = DaForja ? Origem.ForjaSemSol : Origem.CicatrizCeleste;
        global::Ruptura.Content.NPCs.Chefes.SaqueCatalogo.DeInimigo(loot, o, 3, 2, 6, 3, 1, 3);
        if (!DaForja) loot.Add(ItemDropRule.Common(ItemID.SoulofFlight, 6));
    }

    protected Player Alvo => Main.player[NPC.target];
    protected bool AlvoValido(float dist) => Alvo.active && !Alvo.dead && NPC.Distance(Alvo.Center) < dist;
    protected bool Ve => Collision.CanHitLine(NPC.Center, 1, 1, Alvo.Center, 1, 1);
}

// ---------------------------------------------------------------- Cicatriz Celeste
// Ave estelar: voa em círculos e solta um leque de penas de luz.
public class AveEstelar : InimigoV3
{
    protected override bool DaForja => false;
    protected override float Chance => 0.4f;
    public override void SetDefaults()
    {
        BaseV3(320, 62, 18, 0.5f, 14, NPCID.Harpy, 44, 44);
        NPC.noGravity = true;
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.NPCDeath7;
    }

    protected override void Extra()
    {
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 140 && AlvoValido(560f))
        {
            NPC.localAI[0] = 0;
            for (int k = -1; k <= 1; k++)
                Atirar(240 + Main.rand.Next(4), 9f + Math.Abs(k), ProjChefe.Brilho | ProjChefe.Cor(2));
        }
    }
}

// Olho de celestita: vaga como os olhos do jogo base e dispara lascas de gelo.
public class OlhoCelestita : InimigoV3
{
    protected override bool DaForja => false;
    protected override float Chance => 0.4f;
    public override void SetDefaults()
    {
        BaseV3(380, 58, 22, 0.6f, 2, NPCID.WanderingEye, 36, 36);
        NPC.noGravity = true;
    }

    protected override void Extra()
    {
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 110 && AlvoValido(620f) && Ve)
        {
            NPC.localAI[0] = 0;
            Atirar(168 + Main.rand.Next(8), 11f, ProjChefe.Brilho | ProjChefe.Gela | ProjChefe.Cor(2));
        }
    }
}

// Fragmento vivo: um pedaço do céu que gira como as espadas encantadas e investe.
public class FragmentoVivo : InimigoV3
{
    protected override bool DaForja => false;
    protected override float Chance => 0.3f;
    public override void SetDefaults()
    {
        BaseV3(300, 70, 26, 0.4f, 23, NPCID.EnchantedSword, 40, 40);
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.Item27;
    }
}

// Espectro da fenda: atravessa blocos e puxa o jogador para perto.
public class EspectroFenda : InimigoV3
{
    protected override bool DaForja => false;
    protected override float Chance => 0.25f;
    public override void SetDefaults()
    {
        BaseV3(420, 66, 20, 0.3f, 22, NPCID.Wraith, 40, 52);
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.HitSound = SoundID.NPCHit36;
        NPC.DeathSound = SoundID.NPCDeath39;
    }

    protected override void Extra()
    {
        if (!AlvoValido(360f))
            return;
        Ataque = Math.Max(Ataque, 6);
        float d = NPC.Distance(Alvo.Center);
        Alvo.velocity += (NPC.Center - Alvo.Center).SafeNormalize(Vector2.Zero) * (1f - d / 360f) * 0.35f;
        if (!Main.dedServ && Main.rand.NextBool(2))
        {
            Vector2 p = NPC.Center + Main.rand.NextVector2Circular(140f, 140f);
            Dust.NewDustPerfect(p, DustID.PurpleTorch, (NPC.Center - p) * 0.05f, 100, default, 1.3f).noGravity = true;
        }
    }
}

// Fera de rocha celeste: anda pelas ilhas e salta em cima do jogador.
public class FeraRochaCeleste : InimigoV3
{
    protected override bool DaForja => false;
    protected override float Chance => 0.3f;
    public override void SetDefaults() => BaseV3(650, 75, 34, 0.2f, 3, NPCID.Wolf, 56, 48);

    protected override void Extra()
    {
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 180 && NPC.velocity.Y == 0f && AlvoValido(320f))
        {
            NPC.localAI[0] = 0;
            Ataque = 40;
            NPC.velocity = new Vector2(Math.Sign(Alvo.Center.X - NPC.Center.X) * 9f, -9f);
            NPC.netUpdate = true;
        }
    }
}

// ---------------------------------------------------------------- Forja Sem Sol
// Sentinela andante: máquina de vigia que atira bolas de fogo quando vê o jogador.
public class SentinelaAndante : InimigoV3
{
    protected override bool DaForja => true;
    protected override float Chance => 0.4f;
    public override void SetDefaults() => BaseV3(700, 80, 38, 0.25f, 3, NPCID.PossessedArmor, 44, 50);

    protected override void Extra()
    {
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 120 && AlvoValido(640f) && Ve)
        {
            NPC.localAI[0] = 0;
            Atirar(192 + Main.rand.Next(8), 10f, ProjChefe.Brilho | ProjChefe.Queima | ProjChefe.Cor(0));
        }
    }
}

// Torreta de tripé: parada no chão, mira e dispara rajadas de três tiros.
public class TorretaTripe : InimigoV3
{
    protected override bool DaForja => true;
    protected override float Chance => 0.3f;
    public override void SetDefaults()
    {
        BaseV3(600, 70, 40, 0f, -1, 0, 44, 48);
        NPC.HitSound = SoundID.NPCHit4;
    }

    protected override void Extra()
    {
        NPC.TargetClosest();
        NPC.velocity.X = 0f;
        if (AlvoValido(720f))
            NPC.direction = Alvo.Center.X > NPC.Center.X ? 1 : -1;
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 100 && AlvoValido(720f) && Ve)
        {
            int k = (int)NPC.localAI[0] - 100;
            if (k % 8 == 0)
                Atirar(184 + Main.rand.Next(8), 13f, ProjChefe.Brilho | ProjChefe.Metal | ProjChefe.Cor(0));
            if (k >= 16)
                NPC.localAI[0] = 0;
        }
    }
}

// Slime derretido: deixa gotas de metal quente ao pular.
public class SlimeDerretido : InimigoV3
{
    protected override bool DaForja => true;
    protected override float Chance => 0.45f;
    public override void SetDefaults()
    {
        BaseV3(520, 72, 24, 0.4f, 1, NPCID.LavaSlime, 48, 40);
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
    }

    protected override void Extra()
    {
        if (NPC.velocity.Y < -2f && NPC.localAI[1] == 0f)
        {
            NPC.localAI[1] = 1f;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                for (int i = 0; i < 2; i++)
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, new Vector2(Main.rand.NextFloat(-3f, 3f), -4f), ModContent.ProjectileType<ProjChefe>(),
                        NPC.damage / 3, 0f, Main.myPlayer, 185 + Main.rand.Next(7), ProjChefe.Gravidade | ProjChefe.Metal | ProjChefe.Brilho | ProjChefe.Cor(0), 0.9f);
        }
        if (NPC.velocity.Y == 0f)
            NPC.localAI[1] = 0f;
    }
}

// Autômato de fornalha: lento e pesado; de perto, solta um jato de fogo.
public class AutomatoFornalha : InimigoV3
{
    protected override bool DaForja => true;
    protected override float Chance => 0.2f;
    public override void SetDefaults() => BaseV3(1100, 90, 46, 0.05f, 3, NPCID.Zombie, 46, 60);

    protected override void Extra()
    {
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 200 && AlvoValido(260f))
        {
            int k = (int)NPC.localAI[0] - 200;
            NPC.velocity.X *= 0.8f;
            if (k % 4 == 0 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                Vector2 v = (Alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitX).RotatedByRandom(0.25f) * 9f;
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, v, ProjectileID.EyeFire, NPC.damage / 4, 0f, Main.myPlayer);
            }
            Ataque = 10;
            if (k > 60)
                NPC.localAI[0] = 0;
        }
    }
}

// Anão da broca: corre até o jogador e atravessa paredes finas cavando.
public class AnaoBroca : InimigoV3
{
    protected override bool DaForja => true;
    protected override float Chance => 0.3f;
    public override void SetDefaults() => BaseV3(650, 78, 30, 0.3f, 3, NPCID.Skeleton, 44, 46);

    protected override void Extra()
    {
        if (!AlvoValido(500f))
            return;
        // investida com a broca: acelera e fura um bloco à frente se estiver preso
        if (Math.Abs(NPC.velocity.X) < 0.3f && NPC.velocity.Y == 0f && Main.netMode != NetmodeID.MultiplayerClient && ++NPC.localAI[1] > 40)
        {
            NPC.localAI[1] = 0;
            int x = (int)((NPC.Center.X + NPC.direction * (NPC.width / 2 + 8)) / 16f);
            for (int y = (int)(NPC.position.Y / 16f); y <= (int)((NPC.position.Y + NPC.height - 2) / 16f); y++)
            {
                Tile t = Main.tile[x, y];
                if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileFrameImportant[t.TileType] && t.TileType != ModContent.TileType<BigornaRachada>())
                {
                    WorldGen.KillTile(x, y, false, false, true);
                    if (Main.netMode == NetmodeID.Server) NetMessage.SendTileSquare(-1, x, y);
                }
            }
            Ataque = 30;
        }
    }
}

// Cão de escória: corre em disparada e incendeia quem morde.
public class CaoEscoria : InimigoV3
{
    protected override bool DaForja => true;
    protected override float Chance => 0.35f;
    protected override int Debuff => BuffID.OnFire3;
    public override void SetDefaults() => BaseV3(600, 82, 28, 0.3f, 26, NPCID.Wolf, 56, 44);
}

// Diabrete de fornalha: voa e arremessa brasas que caem em arco.
public class DiabreteFornalha : InimigoV3
{
    protected override bool DaForja => true;
    protected override float Chance => 0.35f;
    public override void SetDefaults()
    {
        BaseV3(450, 70, 22, 0.5f, 14, NPCID.Harpy, 40, 46);
        NPC.noGravity = true;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
    }

    protected override void Extra()
    {
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 100 && AlvoValido(560f))
        {
            NPC.localAI[0] = 0;
            Atirar(192 + Main.rand.Next(8), 8f, ProjChefe.Gravidade | ProjChefe.Brilho | ProjChefe.Queima | ProjChefe.Cor(0));
        }
    }
}
