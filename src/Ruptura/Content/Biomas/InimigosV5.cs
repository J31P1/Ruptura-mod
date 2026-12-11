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

// Inimigos do Tear Vazio (depois do Senhor da Lua): sobras do tecido novo de Ilvane, feitas de fio, seda e porcelana.
// Mesma folha dos outros biomas: 9 quadros andando e 9 atacando, virados para a direita.
// Quem é tocado por eles sai Desfiado (as asas rendem a metade e os golpes saem mais fracos).
public abstract class InimigoV5 : InimigoBioma
{
    protected override bool DoGeodo => true;
    protected override int Debuff => ModContent.BuffType<Desfiado>();
    protected override int TempoDebuff => 240;
    protected virtual int PoeiraCorpo => DustID.PurpleTorch;

    protected void BaseV5(int vida, int dano, int defesa, float recuo, int ai, int tipoIA, int largura, int altura)
    {
        Base(vida, dano, defesa, recuo, ai, tipoIA, largura, altura);
        NPC.value = 30000;
        NPC.HitSound = SoundID.NPCHit54;
        NPC.DeathSound = SoundID.NPCDeath52;
        NPC.buffImmune[BuffID.Poisoned] = true;
        NPC.buffImmune[BuffID.Venom] = true;
        NPC.buffImmune[BuffID.Confused] = true;
        NPC.buffImmune[BuffID.OnFire] = true;
    }

    public override float SpawnChance(NPCSpawnInfo info)
    {
        if (NaAgua != info.Water)
            return 0f;
        return NPC.downedMoonlord && TearVazio.NoTear(info.Player) ? Chance : 0f;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {
        Ataque = 30;
        target.AddBuff(Debuff, TempoDebuff);
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < (NPC.life <= 0 ? 26 : 5); i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, PoeiraCorpo, hit.HitDirection * 2f, -2f, 0, default, 1.2f).noGravity = true;
    }

    public override void ModifyNPCLoot(NPCLoot loot)
    {
        global::Ruptura.Content.NPCs.Chefes.SaqueCatalogo.DeInimigo(loot, Origem.TearVazio, 3, 2, 6, 3, 1, 3);
        loot.Add(ItemDropRule.Common(ItemID.Silk, 3, 2, 5));
    }

    protected Player Alvo => Main.player[NPC.target];
    protected bool AlvoValido(float dist) => Alvo.active && !Alvo.dead && NPC.Distance(Alvo.Center) < dist;
    protected bool Ve => Collision.CanHitLine(NPC.Center, 1, 1, Alvo.Center, 1, 1);

    protected void TiroAberto(int sprite, float vel, int flags, float desvio, float escala = 1f)
    {
        Ataque = 40;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        Vector2 v = (Alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitX).RotatedBy(desvio) * vel;
        if ((flags & ProjChefe.Gravidade) != 0)
            v.Y -= 4f;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, v, ModContent.ProjectileType<ProjChefe>(),
            Math.Max(1, NPC.damage / 3), 0f, Main.myPlayer, sprite, flags, escala);
    }

    // quem voa: atravessa blocos e não cai
    protected void Fantasma()
    {
        NPC.noGravity = true;
        NPC.noTileCollide = true;
    }
}

// Marionete de fio: um boneco de linha que anda aos trancos e arremessa agulhas.
public class MarioneteFio : InimigoV5
{
    protected override float Chance => 0.4f;
    public override void SetDefaults() => BaseV5(30000, 140, 56, 0.2f, 3, NPCID.Mummy, 34, 56);

    protected override void Extra()
    {
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 140 && AlvoValido(620f) && Ve)
        {
            NPC.localAI[0] = 0;
            for (int k = -1; k <= 1; k++)
                TiroAberto(304 + Main.rand.Next(16), 12f, ProjChefe.Brilho | ProjChefe.Cor(0), k * 0.12f);
        }
    }
}

// Ceifador de agulha: um capuz vazio que atravessa as paredes com uma agulha do tamanho de uma lança.
public class CeifadorAgulha : InimigoV5
{
    protected override float Chance => 0.3f;
    protected override int PoeiraCorpo => DustID.Shadowflame;

    public override void SetDefaults()
    {
        BaseV5(36000, 160, 50, 0.1f, 22, NPCID.Wraith, 40, 54);
        Fantasma();
    }

    protected override void Extra()
    {
        // de tempos em tempos para, mira e dá uma estocada em linha reta
        NPC.localAI[0]++;
        if (NPC.localAI[0] == 200 && AlvoValido(520f))
        {
            Ataque = 50;
            NPC.velocity = (Alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 15f;
            NPC.netUpdate = true;
        }
        if (NPC.localAI[0] > 230) NPC.localAI[0] = 0;
    }
}

// Espírito de porcelana: um véu com uma máscara. Fica longe e atira cacos em leque.
public class EspiritoPorcelana : InimigoV5
{
    protected override float Chance => 0.35f;
    protected override int PoeiraCorpo => DustID.Platinum;

    public override void SetDefaults()
    {
        BaseV5(28000, 130, 44, 0.3f, 22, NPCID.Wraith, 40, 44);
        Fantasma();
    }

    protected override void Extra()
    {
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 120 && AlvoValido(680f))
        {
            NPC.localAI[0] = 0;
            for (int k = -2; k <= 2; k++)
                TiroAberto(320 + Main.rand.Next(8), 10f + Math.Abs(k) * 0.5f, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), k * 0.15f);
        }
    }
}

// Mariposa de seda: voa em volta e larga pó de seda que deixa lento.
public class MariposaSeda : InimigoV5
{
    protected override float Chance => 0.45f;
    protected override int Debuff => BuffID.Slow;

    public override void SetDefaults()
    {
        BaseV5(18000, 120, 36, 0.5f, 14, NPCID.GiantBat, 44, 40);
        NPC.noGravity = true;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath4;
    }

    protected override void Extra()
    {
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 100 && AlvoValido(420f) && Ve)
        {
            NPC.localAI[0] = 0;
            TiroAberto(228 + Main.rand.Next(4), 5f, ProjChefe.Fumaca | ProjChefe.Atravessa | ProjChefe.Gela | ProjChefe.Cor(6), 0f, 1.3f);
        }
    }
}

// Fiandeira vazia: uma aranha com um novelo nas costas. Cospe nós de fio que param no ar e partem de novo.
public class FiandeiraVazia : InimigoV5
{
    protected override float Chance => 0.35f;
    public override void SetDefaults() => BaseV5(32000, 135, 52, 0.15f, 3, NPCID.ArmoredSkeleton, 50, 44);

    protected override void Extra()
    {
        NPC.localAI[0]++;
        if (NPC.localAI[0] > 150 && AlvoValido(600f) && Ve)
        {
            NPC.localAI[0] = 0;
            for (int k = -1; k <= 1; k += 2)
                TiroAberto(328 + Main.rand.Next(8), 8f, ProjChefe.Brilho | ProjChefe.Para | ProjChefe.Cor(5), k * 0.3f, 1.1f);
        }
    }
}

// Fera de novelo: o maior bicho do Tear, um rolo de fio com uma máscara. Investe em linha reta e arremessa quem acerta.
public class FeraNovelo : InimigoV5
{
    protected override float Chance => 0.2f;
    public override void SetDefaults()
    {
        BaseV5(70000, 170, 70, 0.02f, 26, NPCID.Unicorn, 58, 52);
        NPC.value = 80000;
    }

    protected override void Extra() => NPC.velocity.X = MathHelper.Clamp(NPC.velocity.X, -8f, 8f);

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {
        base.OnHitPlayer(target, hurtInfo);
        target.velocity.X += NPC.direction * 8f;
        target.velocity.Y -= 5f;
    }
}

// Aranha do vazio: rápida e frágil. Quando morre, o buraco no meio dela solta as estrelas que engoliu.
public class AranhaVazio : InimigoV5
{
    protected override float Chance => 0.4f;
    protected override int PoeiraCorpo => DustID.Shadowflame;
    public override void SetDefaults() => BaseV5(26000, 145, 40, 0.3f, 3, NPCID.DesertGhoul, 46, 40);

    public override void OnKill()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        for (int k = 0; k < 6; k++)
        {
            Vector2 v = (MathHelper.TwoPi * k / 6f).ToRotationVector2() * 6f;
            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, v, ModContent.ProjectileType<ProjChefe>(),
                Math.Max(1, NPC.damage / 3), 0f, Main.myPlayer, 336 + k, ProjChefe.Brilho | ProjChefe.Cor(6), 1f);
        }
    }
}
