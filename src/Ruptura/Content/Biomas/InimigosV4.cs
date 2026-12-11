using System;
using Microsoft.Xna.Framework;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Biomas;

// Inimigos da Floresta Petrificada (hardmode, depois da Plantera).
// Mesma folha dos outros biomas: 9 quadros andando e 9 atacando, virados para a direita.
public abstract class InimigoV4 : InimigoBioma
{
    protected override bool DoGeodo => true;
    protected override int Debuff => BuffID.Slow;
    protected override int TempoDebuff => 180;
    protected virtual int PoeiraCorpo => DustID.Stone;

    protected void BaseV4(int vida, int dano, int defesa, float recuo, int ai, int tipoIA, int largura, int altura)
    {
        Base(vida, dano, defesa, recuo, ai, tipoIA, largura, altura);
        NPC.value = 2400;
        NPC.HitSound = SoundID.NPCHit41;
        NPC.DeathSound = SoundID.NPCDeath43;
        NPC.buffImmune[BuffID.Poisoned] = true;
        NPC.buffImmune[BuffID.Venom] = true;
        NPC.buffImmune[BuffID.Confused] = true;
    }

    public override float SpawnChance(NPCSpawnInfo info)
    {
        if (NaAgua != info.Water)
            return 0f;
        return Main.hardMode && NPC.downedPlantBoss && BiomasV4.NaFloresta(info.Player) ? Chance : 0f;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {
        Ataque = 30;
        target.AddBuff(Debuff, TempoDebuff);
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        for (int i = 0; i < (NPC.life <= 0 ? 26 : 5); i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, PoeiraCorpo, hit.HitDirection * 2f, -2f, 0, default, 1.2f);
    }

    public override void ModifyNPCLoot(NPCLoot loot)
    {
        global::Ruptura.Content.NPCs.Chefes.SaqueCatalogo.DeInimigo(loot, Origem.FlorestaPetrificada, 3, 2, 6, 3, 1, 3);
        loot.Add(ItemDropRule.Common(ItemID.Amber, 8));
    }

    protected Player Alvo => Main.player[NPC.target];
    protected bool AlvoValido(float dist) => Alvo.active && !Alvo.dead && NPC.Distance(Alvo.Center) < dist;
    protected bool Ve => Collision.CanHitLine(NPC.Center, 1, 1, Alvo.Center, 1, 1);

    // tiro com desvio de ângulo (o Atirar da base mira reto no alvo)
    protected void TiroAberto(int sprite, float vel, int flags, float desvio)
    {
        Ataque = 40;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        Vector2 v = (Alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitX).RotatedBy(desvio) * vel;
        if ((flags & ProjChefe.Gravidade) != 0)
            v.Y -= 4f;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, v, ModContent.ProjectileType<ProjChefe>(),
            Math.Max(1, NPC.damage / 3), 0f, Main.myPlayer, sprite, flags, 1f);
    }
}

// Golem de pedra: uma estátua parada no meio da floresta. Só acorda com alguém por perto ou quando apanha;
// acordado, anda devagar e arremessa pedras.
public class GolemPedra : InimigoV4
{
    protected override float Chance => 0.3f;
    bool Dormindo => NPC.localAI[1] == 0f;

    public override void SetDefaults() => BaseV4(1400, 110, 46, 0.05f, 3, NPCID.Mummy, 38, 56);

    protected override void Extra()
    {
        if (Dormindo)
        {
            NPC.velocity.X = 0f;
            NPC.defense = NPC.defDefense + 60;
            if (AlvoValido(230f) || NPC.life < NPC.lifeMax)
            {
                NPC.localAI[1] = 1f;
                NPC.defense = NPC.defDefense;
                NPC.netUpdate = true;
                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item70, NPC.Center);
                    for (int i = 0; i < 24; i++)
                        Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Stone, Main.rand.NextFloat(-3f, 3f), -3f, 0, default, 1.4f);
                }
            }
            return;
        }
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 170 && AlvoValido(520f) && Ve)
        {
            NPC.localAI[0] = 0;
            for (int k = -1; k <= 1; k++)
                TiroAberto(272 + Main.rand.Next(3), 9.5f, ProjChefe.Gravidade | ProjChefe.Cor(1), k * 0.16f);
        }
    }

    public override void FindFrame(int frameHeight)
    {
        if (Dormindo)
        {
            NPC.frame.Y = 0;
            NPC.spriteDirection = -NPC.direction;
            return;
        }
        base.FindFrame(frameHeight);
    }
}

// Lobo fóssil: corre e salta como os lobos do jogo base, em bando.
public class LoboFossil : InimigoV4
{
    protected override float Chance => 0.4f;
    public override void SetDefaults() => BaseV4(700, 95, 30, 0.3f, 26, NPCID.Wolf, 52, 34);
}

// Árvore petrificada: quase não anda e dispara leques de lascas de âmbar.
public class ArvorePetrificada : InimigoV4
{
    protected override float Chance => 0.3f;
    public override void SetDefaults() => BaseV4(1100, 90, 40, 0f, 3, NPCID.Mummy, 38, 60);

    protected override void Extra()
    {
        NPC.velocity.X = MathHelper.Clamp(NPC.velocity.X, -0.9f, 0.9f);
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 130 && AlvoValido(640f) && Ve)
        {
            NPC.localAI[0] = 0;
            for (int k = -2; k <= 2; k++)
                TiroAberto(277 + (k & 1), 9f + Math.Abs(k) * 0.6f, ProjChefe.Brilho | ProjChefe.Cor(5), k * 0.14f);
        }
    }
}

// Besouro de âmbar: casco duro; quando morre, a carapaça estoura em estilhaços.
public class BesouroAmbar : InimigoV4
{
    protected override float Chance => 0.4f;
    protected override int PoeiraCorpo => DustID.GemAmber;
    public override void SetDefaults() => BaseV4(520, 85, 54, 0.35f, 3, NPCID.ArmoredSkeleton, 44, 32);

    public override void OnKill()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        for (int k = 0; k < 6; k++)
        {
            Vector2 v = (-MathHelper.PiOver2 + (k - 2.5f) * 0.42f).ToRotationVector2() * Main.rand.NextFloat(6f, 9f);
            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, v, ModContent.ProjectileType<ProjChefe>(),
                Math.Max(1, NPC.damage / 3), 0f, Main.myPlayer, 281, ProjChefe.Gravidade | ProjChefe.Brilho | ProjChefe.Cor(5), 1f);
        }
    }
}

// Cervo de pedra: investe em linha reta como os unicórnios.
public class CervoPedra : InimigoV4
{
    protected override float Chance => 0.3f;
    public override void SetDefaults() => BaseV4(820, 100, 34, 0.2f, 26, NPCID.Unicorn, 44, 56);
}

// Javali de pedra: mais lento e mais duro que o cervo; a trombada arremessa o jogador.
public class JavaliPedra : InimigoV4
{
    protected override float Chance => 0.3f;
    public override void SetDefaults() => BaseV4(980, 105, 44, 0.08f, 26, NPCID.Unicorn, 56, 40);

    protected override void Extra() => NPC.velocity.X = MathHelper.Clamp(NPC.velocity.X, -6.5f, 6.5f);

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {
        base.OnHitPlayer(target, hurtInfo);
        target.velocity.X += NPC.direction * 7f;
        target.velocity.Y -= 4f;
    }
}

// Vespa de âmbar: voa em volta do jogador e cospe ferrões de resina.
public class VespaAmbar : InimigoV4
{
    protected override float Chance => 0.4f;
    protected override int PoeiraCorpo => DustID.GemAmber;

    public override void SetDefaults()
    {
        BaseV4(480, 80, 28, 0.5f, 5, NPCID.Bee, 40, 38);
        NPC.noGravity = true;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
    }

    protected override void Extra()
    {
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 115 && AlvoValido(560f) && Ve)
        {
            NPC.localAI[0] = 0;
            Atirar(277 + Main.rand.Next(2), 11f, ProjChefe.Brilho | ProjChefe.Cor(5));
        }
    }
}
