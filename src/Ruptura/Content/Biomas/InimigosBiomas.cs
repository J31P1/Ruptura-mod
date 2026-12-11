using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Biomas;

// Inimigos dos biomas da V1. Cada folha tem 18 quadros em tira vertical: 9 andando e 9 atacando, desenhados virados
// para a direita. A IA vem do jogo base (aiStyle) e cada um soma o seu detalhe por cima.
public abstract class InimigoBioma : ModNPC
{
    public override string Texture => "Ruptura/Content/Biomas/Inimigos/" + Name;
    protected abstract bool DoGeodo { get; }
    protected virtual float Chance => 0.35f;
    protected virtual bool NaAgua => false;
    protected virtual int Debuff => DoGeodo ? ModContent.BuffType<Estilhaco>() : ModContent.BuffType<AcidoDoBrejo>();
    protected virtual int TempoDebuff => 240;
    protected int Ataque;   // tiques restantes da animação de ataque

    public override void SetStaticDefaults() => Main.npcFrameCount[Type] = 18;

    protected void Base(int vida, int dano, int defesa, float recuo, int ai, int tipoIA, int largura, int altura)
    {
        NPC.lifeMax = vida;
        NPC.damage = dano;
        NPC.defense = defesa;
        NPC.knockBackResist = recuo;
        NPC.aiStyle = ai;
        AIType = tipoIA;
        NPC.width = largura;
        NPC.height = altura;
        NPC.value = DoGeodo ? 220 : 120;
        NPC.HitSound = DoGeodo ? SoundID.NPCHit5 : SoundID.NPCHit4;
        NPC.DeathSound = DoGeodo ? SoundID.Item27 : SoundID.NPCDeath14;
    }

    public override float SpawnChance(NPCSpawnInfo info)
    {
        if (NaAgua != info.Water)
            return 0f;
        bool bioma = DoGeodo ? info.Player.InModBiome<GeodoUivante>() : info.Player.InModBiome<PantanoDeFerrugem>();
        return bioma ? Chance : 0f;
    }

    public override void FindFrame(int frameHeight)
    {
        Player alvo = Main.player[NPC.target];
        bool ataca = Ataque > 0 || (alvo.active && !alvo.dead && NPC.Distance(alvo.Center) < 110f);
        NPC.frameCounter += 1 + Math.Min(2f, Math.Abs(NPC.velocity.X) * 0.25f);
        int q = (int)(NPC.frameCounter / 6) % 9;
        NPC.frame.Y = (q + (ataca ? 9 : 0)) * frameHeight;
        if (NPC.velocity.X != 0f)
            NPC.direction = NPC.velocity.X > 0 ? 1 : -1;
        NPC.spriteDirection = -NPC.direction;
    }

    public override void AI()
    {
        if (Ataque > 0)
            Ataque--;
        Extra();
    }

    protected virtual void Extra() { }

    protected void Atirar(int sprite, float vel, int flags, float escala = 1f)
    {
        Ataque = 40;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        Player alvo = Main.player[NPC.target];
        Vector2 v = (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * vel;
        if ((flags & ProjChefe.Gravidade) != 0)
            v.Y -= 3f;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, v, ModContent.ProjectileType<ProjChefe>(),
            Math.Max(1, NPC.damage / 3), 0f, Main.myPlayer, sprite, flags, escala);
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {
        Ataque = 30;
        if (Debuff == ModContent.BuffType<Ferrugem>())
            target.GetModPlayer<BiomaPlayer>().SomarFerrugem(2);
        else
            target.AddBuff(Debuff, TempoDebuff);
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        int po = DoGeodo ? DustID.PurpleCrystalShard : DustID.Iron;
        for (int i = 0; i < (NPC.life <= 0 ? 20 : 4); i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, po, hit.HitDirection * 2f, -2f, 0, default, 1.1f);
    }

    public override void ModifyNPCLoot(NPCLoot loot)
    {
        Origem o = DoGeodo ? Origem.GeodoUivante : Origem.PantanoDeFerrugem;
        global::Ruptura.Content.NPCs.Chefes.SaqueCatalogo.DeInimigo(loot, o, 3, 2, 5, 3, 1, 2);
    }
}

// ---------------------------------------------------------------- Pântano de Ferrugem
public class MoscaFerrugem : InimigoBioma
{
    protected override bool DoGeodo => false;
    protected override int Debuff => ModContent.BuffType<Ferrugem>();
    public override void SetDefaults()
    {
        Base(45, 18, 6, 0.6f, 5, NPCID.Hornet, 40, 40);
        NPC.noGravity = true;
    }
}

public class SlimeAcido : InimigoBioma
{
    protected override bool DoGeodo => false;
    protected override float Chance => 0.45f;
    public override void SetDefaults()
    {
        Base(60, 20, 4, 0.5f, 1, NPCID.BlueSlime, 40, 30);
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
    }
}

public class SapoFerrugem : InimigoBioma
{
    protected override bool DoGeodo => false;
    public override void SetDefaults() => Base(85, 22, 8, 0.4f, 1, NPCID.BlueSlime, 44, 40);

    // cospe ácido em arco quando o jogador está perto
    protected override void Extra()
    {
        NPC.localAI[0]++;
        Player alvo = Main.player[NPC.target];
        if (NPC.localAI[0] > 170 && NPC.velocity.Y == 0f && alvo.active && NPC.Distance(alvo.Center) < 520f)
        {
            NPC.localAI[0] = 0;
            Atirar(8, 8f, ProjChefe.Gravidade | ProjChefe.Brilho | ProjChefe.Cor(3));
        }
    }
}

public class GolemSucata : InimigoBioma
{
    protected override bool DoGeodo => false;
    protected override float Chance => 0.25f;
    protected override int Debuff => ModContent.BuffType<Ferrugem>();
    public override void SetDefaults() => Base(150, 26, 14, 0.3f, 3, NPCID.Zombie, 36, 56);
}

public class EnguiaFerrugem : InimigoBioma
{
    protected override bool DoGeodo => false;
    protected override bool NaAgua => true;
    protected override float Chance => 0.6f;
    public override void SetDefaults()
    {
        Base(70, 24, 6, 0.5f, 16, NPCID.Piranha, 48, 30);
        NPC.noGravity = true;
    }
}

public class RastejadorEngrenagem : InimigoBioma
{
    protected override bool DoGeodo => false;
    protected override int Debuff => ModContent.BuffType<Ferrugem>();
    public override void SetDefaults() => Base(55, 20, 10, 0.5f, 3, NPCID.Skeleton, 40, 34);
}

// ---------------------------------------------------------------- Geodo Uivante
public class MorcegoVidro : InimigoBioma
{
    protected override bool DoGeodo => true;
    protected override float Chance => 0.45f;
    public override void SetDefaults()
    {
        Base(50, 24, 8, 0.6f, 14, NPCID.CaveBat, 40, 30);
        NPC.noGravity = true;
    }
}

// Redemoinho: flutua até o jogador e o empurra com rajadas de vento.
public class RedemoinhoUivante : InimigoBioma
{
    protected override bool DoGeodo => true;
    protected override float Chance => 0.25f;
    public override void SetDefaults()
    {
        Base(75, 18, 10, 0f, -1, 0, 38, 46);
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.HitSound = SoundID.NPCHit30;
        NPC.DeathSound = SoundID.NPCDeath6;
    }

    protected override void Extra()
    {
        NPC.TargetClosest();
        Player alvo = Main.player[NPC.target];
        Vector2 quer = (alvo.Center - NPC.Center).SafeNormalize(Vector2.Zero) * 3.2f;
        NPC.velocity = Vector2.Lerp(NPC.velocity, quer, 0.03f);
        NPC.localAI[0]++;
        float d = NPC.Distance(alvo.Center);
        if (d < 300f && alvo.active && !alvo.dead)
        {
            Ataque = 10;
            float forca = (1f - d / 300f) * 0.6f;
            alvo.velocity += (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * forca;
            if (!Main.dedServ && Main.rand.NextBool(2))
            {
                Vector2 p = NPC.Center + Main.rand.NextVector2Circular(120f, 120f);
                Dust.NewDustPerfect(p, DustID.Cloud, (p - NPC.Center).RotatedBy(1.2f) * 0.05f, 150, new Color(200, 180, 255), 1.2f).noGravity = true;
            }
        }
        NPC.rotation = (float)Math.Sin(NPC.localAI[0] * 0.1f) * 0.1f;
    }
}

public class GolemQuartzo : InimigoBioma
{
    protected override bool DoGeodo => true;
    protected override float Chance => 0.2f;
    public override void SetDefaults() => Base(230, 32, 20, 0.2f, 3, NPCID.Zombie, 38, 58);
}

public class AranhaCristal : InimigoBioma
{
    protected override bool DoGeodo => true;
    public override void SetDefaults() => Base(90, 28, 12, 0.45f, 3, NPCID.Skeleton, 46, 36);
}

public class TartarugaGeodo : InimigoBioma
{
    protected override bool DoGeodo => true;
    protected override float Chance => 0.2f;
    public override void SetDefaults() => Base(270, 30, 30, 0.1f, 3, NPCID.Zombie, 48, 40);
}

public class LoboCristal : InimigoBioma
{
    protected override bool DoGeodo => true;
    protected override float Chance => 0.3f;
    public override void SetDefaults() => Base(115, 34, 12, 0.4f, 3, NPCID.Wolf, 50, 40);
}

// Escorpião: lança lascas de quartzo de longe.
public class EscorpiaoCristal : InimigoBioma
{
    protected override bool DoGeodo => true;
    protected override float Chance => 0.3f;
    public override void SetDefaults() => Base(100, 28, 14, 0.4f, 3, NPCID.Skeleton, 46, 40);

    protected override void Extra()
    {
        NPC.localAI[0]++;
        Player alvo = Main.player[NPC.target];
        if (NPC.localAI[0] > 150 && alvo.active && NPC.Distance(alvo.Center) < 600f && Collision.CanHitLine(NPC.Center, 1, 1, alvo.Center, 1, 1))
        {
            NPC.localAI[0] = 0;
            for (int k = -1; k <= 1; k++)
                Atirar(34, 9f + k, ProjChefe.Brilho | ProjChefe.Cor(4));
        }
    }
}
