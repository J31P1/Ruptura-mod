using System;
using Microsoft.Xna.Framework;
using Ruptura.Content.Biomas;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Noturnos;

// 0.8.0: mobs noturnos dos biomas do jogo base. Só aparecem de noite, na superfície do mundo principal, e ficam mais
// fortes no hardmode. Mesma folha dos inimigos dos biomas do mod: 9 quadros andando e 9 atacando, virados para a direita.
// Os tiros são projéteis do próprio jogo (flecha, bola de neve, ferrão), sem tipo de projétil novo.
public abstract class InimigoNoturno : InimigoBioma
{
    public override string Texture => "Ruptura/Content/Noturnos/" + Name;
    protected override bool DoGeodo => false;
    protected abstract bool NoBioma(Player p);
    protected virtual int DebuffNoturno => -1;
    protected virtual int TempoNoturno => 180;
    protected virtual int Poeira => DustID.Bone;
    protected virtual bool PedeOlho => false;   // só depois do Olho de Cthulhu

    protected void BaseNoturno(int vida, int dano, int defesa, float recuo, int ai, int tipoIA, int largura, int altura)
    {
        Base(vida, dano, defesa, recuo, ai, tipoIA, largura, altura);
        NPC.value = 90;
        NPC.HitSound = SoundID.NPCHit2;
        NPC.DeathSound = SoundID.NPCDeath2;
        if (Main.hardMode)
        {
            NPC.lifeMax *= 3;
            NPC.damage *= 2;
            NPC.defense += 14;
            NPC.value *= 4;
        }
    }

    // floresta: superfície sem nenhum dos biomas marcados do jogo base
    public static bool Floresta(Player p) =>
        !p.ZoneDesert && !p.ZoneSnow && !p.ZoneJungle && !p.ZoneCorrupt && !p.ZoneCrimson && !p.ZoneBeach && !p.ZoneGlowshroom
        && !p.ZoneDungeon && !p.ZoneMeteor;

    static bool Subdimensao()
    {
        try { return SubworldLoader.InSubworld; }
        catch (Exception) { return false; }
    }

    public override float SpawnChance(NPCSpawnInfo info)
    {
        if (Main.dayTime || info.Water != NaAgua || info.Invasion || info.PlayerInTown || Subdimensao())
            return 0f;
        Player p = info.Player;
        if (!p.ZoneOverworldHeight || p.ZoneTowerSolar || p.ZoneTowerNebula || p.ZoneTowerStardust || p.ZoneTowerVortex)
            return 0f;
        if (PedeOlho && !NPC.downedBoss1)
            return 0f;
        return NoBioma(p) ? Chance : 0f;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {
        Ataque = 30;
        if (DebuffNoturno > 0)
            target.AddBuff(DebuffNoturno, TempoNoturno);
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        for (int i = 0; i < (NPC.life <= 0 ? 18 : 4); i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, Poeira, hit.HitDirection * 2f, -2f, 0, default, 1.1f);
    }

    public override void ModifyNPCLoot(NPCLoot loot) => Saque(loot);
    protected abstract void Saque(NPCLoot loot);

    protected Player Alvo => Main.player[NPC.target];
    protected bool AlvoValido(float dist) => Alvo.active && !Alvo.dead && NPC.Distance(Alvo.Center) < dist;
    protected bool Ve => Collision.CanHitLine(NPC.Center, 1, 1, Alvo.Center, 1, 1);
    protected bool NoChao => NPC.velocity.Y == 0f && NPC.collideY;

    // tiro de projétil do jogo base; com "arco", sobe um pouco para compensar a queda pela distância
    protected void TiroVanilla(int tipo, float vel, int dano, bool arco, float desvio = 0f)
    {
        Ataque = 36;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        Vector2 dif = Alvo.Center - NPC.Center;
        Vector2 v = dif.SafeNormalize(Vector2.UnitX).RotatedBy(desvio) * vel;
        if (arco)
            v.Y -= Math.Abs(dif.X) * 0.0105f;
        int p = Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, v, tipo, dano, 1f, Main.myPlayer);
        if (p >= 0 && p < Main.maxProjectiles)
        {
            Main.projectile[p].hostile = true;
            Main.projectile[p].friendly = false;
        }
    }

    protected int DanoTiro => Math.Max(1, NPC.damage / 2);
}

// 1. Esqueleto Arqueiro (floresta): esqueleto com roupa de caçadora e capuz verde. Mantém distância, recua de quem
// chega perto e atira flechas em arco, como os esqueletos de outros jogos de bloco.
public class EsqueletoArqueiro : InimigoNoturno
{
    protected override float Chance => 0.22f;
    protected override bool NoBioma(Player p) => Floresta(p) || p.ZoneHallow;
    public override void SetDefaults()
    {
        BaseNoturno(70, 16, 8, 0.4f, 3, NPCID.Skeleton, 18, 40);
        NPC.HitSound = SoundID.NPCHit2;
        NPC.DeathSound = SoundID.NPCDeath2;
    }

    protected override void Extra()
    {
        if (!AlvoValido(560f)) return;
        float dist = NPC.Distance(Alvo.Center);
        int lado = Alvo.Center.X > NPC.Center.X ? 1 : -1;
        bool ve = Ve;
        if (dist < 150f && NoChao)
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, -lado * 1.8f, 0.2f);   // recua
        else if (dist < 430f && ve)
            NPC.velocity.X *= 0.82f;                                                   // para e mira
        NPC.localAI[0]++;
        if (ve && dist < 470f && NPC.localAI[0] >= (Main.hardMode ? 75 : 105))
        {
            NPC.localAI[0] = 0;
            SoundEngine.PlaySound(SoundID.Item5, NPC.Center);
            TiroVanilla(ProjectileID.WoodenArrowHostile, Main.hardMode ? 12f : 10f, DanoTiro, true);
        }
    }

    public override void FindFrame(int frameHeight)
    {
        base.FindFrame(frameHeight);
        if (AlvoValido(560f))   // olha para o alvo mesmo recuando
            NPC.spriteDirection = Alvo.Center.X > NPC.Center.X ? -1 : 1;
    }

    protected override void Saque(NPCLoot loot)
    {
        loot.Add(ItemDropRule.Common(ItemID.Bone, 2, 1, 3));
        loot.Add(ItemDropRule.Common(ItemID.WoodenArrow, 2, 8, 20));
        loot.Add(ItemDropRule.Common(ItemID.WoodenBow, 25));
    }
}

// 2. Coruja Agourenta (floresta): voa em zigue-zague e, de vez em quando, mergulha em linha reta no alvo.
public class CorujaAgourenta : InimigoNoturno
{
    protected override float Chance => 0.16f;
    protected override int Poeira => DustID.Dirt;
    protected override int DebuffNoturno => BuffID.Confused;
    protected override int TempoNoturno => 60;
    protected override bool NoBioma(Player p) => Floresta(p);
    public override void SetDefaults()
    {
        BaseNoturno(45, 15, 4, 0.7f, 14, NPCID.CaveBat, 30, 24);
        NPC.noGravity = true;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath4;
    }

    protected override void Extra()
    {
        if (!AlvoValido(600f)) return;
        NPC.localAI[0]++;
        if (NPC.localAI[0] == 170)
        {
            SoundEngine.PlaySound(SoundID.Zombie15, NPC.Center);
        }
        if (NPC.localAI[0] >= 180 && NPC.localAI[0] < 205)
        {
            Ataque = 10;
            if (NPC.localAI[0] == 180)
                NPC.velocity = (Alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * (Main.hardMode ? 11f : 9f);
        }
        else if (NPC.localAI[0] >= 205)
            NPC.localAI[0] = 0;
    }

    protected override void Saque(NPCLoot loot) => loot.Add(ItemDropRule.Common(ItemID.Feather, 2, 1, 2));
}

// 3. Lanterneiro Perdido (floresta, depois do Olho): um vulto com lanterna que atravessa os blocos e apaga a vista.
public class LanterneiroPerdido : InimigoNoturno
{
    protected override float Chance => 0.12f;
    protected override bool PedeOlho => true;
    protected override int Poeira => DustID.YellowTorch;
    protected override int DebuffNoturno => BuffID.Darkness;
    protected override int TempoNoturno => 240;
    protected override bool NoBioma(Player p) => Floresta(p);
    public override void SetDefaults()
    {
        BaseNoturno(90, 20, 10, 0.5f, 22, NPCID.Wraith, 24, 40);
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.alpha = 60;
        NPC.HitSound = SoundID.NPCHit54;
        NPC.DeathSound = SoundID.NPCDeath52;
    }

    protected override void Extra()
    {
        float p = 0.8f + 0.2f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 5f + NPC.whoAmI);
        Lighting.AddLight(NPC.Center + new Vector2(NPC.direction * 10, 4), 0.7f * p, 0.55f * p, 0.2f * p);
    }

    protected override void Saque(NPCLoot loot)
    {
        loot.Add(ItemDropRule.Common(ItemID.Torch, 1, 3, 8));
        loot.Add(ItemDropRule.Common(ItemID.FallenStar, 4));
    }
}

// 4. Andarilho das Dunas (deserto): anda devagar e, quando o alvo se afasta, mergulha na areia e sai embaixo dele.
public class AndarilhoDasDunas : InimigoNoturno
{
    protected override float Chance => 0.2f;
    protected override int Poeira => DustID.Sand;
    protected override bool NoBioma(Player p) => p.ZoneDesert;
    public override void SetDefaults() => BaseNoturno(85, 20, 10, 0.4f, 3, NPCID.Mummy, 22, 44);

    protected override void Extra()
    {
        if (!AlvoValido(700f)) return;
        NPC.localAI[0]++;
        float dist = NPC.Distance(Alvo.Center);
        if (NPC.localAI[0] < 300 || dist < 140f || !NoChao || !Alvo.velocity.Y.Equals(0f))
            return;
        NPC.localAI[0] = 0;
        // procura chão ao lado do alvo
        int bx = (int)(Alvo.Center.X / 16) + Main.rand.Next(-3, 4);
        int by = (int)(Alvo.Bottom.Y / 16) - 2;
        for (int y = by; y < by + 12; y++)
        {
            if (!WorldGen.InWorld(bx, y, 10)) return;
            Tile t = Main.tile[bx, y];
            if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tile[bx, y - 1].HasTile && !Main.tile[bx, y - 2].HasTile && !Main.tile[bx, y - 3].HasTile)
            {
                Afundar();
                NPC.position = new Vector2(bx * 16 + 8 - NPC.width / 2f, y * 16 - NPC.height);
                NPC.velocity = new Vector2(0f, -5f);
                NPC.netUpdate = true;
                Afundar();
                SoundEngine.PlaySound(SoundID.Item74, NPC.Center);
                Ataque = 30;
                return;
            }
        }
    }

    void Afundar()
    {
        if (Main.dedServ) return;
        for (int i = 0; i < 24; i++)
            Dust.NewDustDirect(NPC.BottomLeft - new Vector2(4, 6), NPC.width + 8, 10, DustID.Sand, Main.rand.NextFloat(-2f, 2f), -3f, 0, default, 1.3f);
    }

    protected override void Saque(NPCLoot loot)
    {
        loot.Add(ItemDropRule.Common(ItemID.SandBlock, 1, 5, 12));
        loot.Add(ItemDropRule.Common(ItemID.AntlionMandible, 3));
    }
}

// 5. Esqueleto Gélido (neve): anda devagar e arremessa bolas de neve (no hardmode, rajadas de gelo); deixa com frio.
public class EsqueletoGelido : InimigoNoturno
{
    protected override float Chance => 0.2f;
    protected override int Poeira => DustID.Ice;
    protected override int DebuffNoturno => BuffID.Chilled;
    protected override bool NoBioma(Player p) => p.ZoneSnow;
    public override void SetDefaults() => BaseNoturno(75, 18, 10, 0.4f, 3, NPCID.Skeleton, 18, 40);

    protected override void Extra()
    {
        if (!AlvoValido(480f)) return;
        NPC.localAI[0]++;
        if (NPC.localAI[0] >= 150 && Ve)
        {
            NPC.localAI[0] = 0;
            NPC.velocity.X *= 0.3f;
            SoundEngine.PlaySound(SoundID.Item1, NPC.Center);
            if (Main.hardMode) TiroVanilla(ProjectileID.FrostBlastHostile, 9f, DanoTiro, false);
            else TiroVanilla(ProjectileID.SnowBallHostile, 9f, DanoTiro, true);
        }
    }

    protected override void Saque(NPCLoot loot)
    {
        loot.Add(ItemDropRule.Common(ItemID.Bone, 2, 1, 3));
        loot.Add(ItemDropRule.Common(ItemID.SnowBlock, 1, 4, 10));
        loot.Add(ItemDropRule.Common(ItemID.IceBlock, 2, 3, 8));
    }
}

// 6. Sapo-Lanterna (selva): pula como as gosmas, brilha no escuro e cospe ferrões.
public class SapoLanterna : InimigoNoturno
{
    protected override float Chance => 0.2f;
    protected override int Poeira => DustID.JungleGrass;
    protected override int DebuffNoturno => BuffID.Poisoned;
    protected override bool NoBioma(Player p) => p.ZoneJungle;
    public override void SetDefaults()
    {
        BaseNoturno(60, 18, 6, 0.5f, 1, NPCID.JungleSlime, 30, 24);
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
    }

    protected override void Extra()
    {
        float p = 0.6f + 0.4f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 3f + NPC.whoAmI);
        Lighting.AddLight(NPC.Center, 0.35f * p, 0.6f * p, 0.15f * p);
        if (!AlvoValido(420f)) return;
        NPC.localAI[0]++;
        if (NPC.localAI[0] >= 130 && Ve && NoChao)
        {
            NPC.localAI[0] = 0;
            SoundEngine.PlaySound(SoundID.Item17, NPC.Center);
            TiroVanilla(ProjectileID.Stinger, 8f, DanoTiro, false);
        }
    }

    protected override void Saque(NPCLoot loot)
    {
        loot.Add(ItemDropRule.Common(ItemID.Stinger, 2, 1, 2));
        loot.Add(ItemDropRule.Common(ItemID.JungleSpores, 2, 1, 3));
    }
}

// 7. Caranguejo-Crânio (praia): mora num crânio. Quando apanha se esconde (quase não toma dano) e depois sai correndo de lado.
public class CaranguejoCranio : InimigoNoturno
{
    protected override float Chance => 0.2f;
    protected override bool NoBioma(Player p) => p.ZoneBeach;
    public override void SetDefaults() => BaseNoturno(80, 20, 14, 0.2f, 3, NPCID.Crab, 30, 22);

    public override void HitEffect(NPC.HitInfo hit)
    {
        base.HitEffect(hit);
        if (NPC.life > 0 && NPC.localAI[1] <= 0)
        {
            NPC.localAI[1] = 150;   // 90 escondido + 60 correndo
            NPC.netUpdate = true;
        }
    }

    protected override void Extra()
    {
        if (NPC.localAI[1] <= 0) { NPC.defense = NPC.defDefense; return; }
        NPC.localAI[1]--;
        if (NPC.localAI[1] > 60)
        {
            NPC.defense = NPC.defDefense + 30;
            NPC.velocity.X = 0f;
        }
        else
        {
            NPC.defense = NPC.defDefense;
            Ataque = 10;
            int lado = AlvoValido(800f) && Alvo.Center.X > NPC.Center.X ? 1 : -1;
            NPC.velocity.X = lado * (Main.hardMode ? 8f : 6.5f);
        }
    }

    protected override void Saque(NPCLoot loot)
    {
        loot.Add(ItemDropRule.Common(ItemID.Seashell, 2));
        loot.Add(ItemDropRule.Common(ItemID.Coral, 3));
        loot.Add(ItemDropRule.Common(ItemID.Bone, 2, 1, 2));
    }
}

// 8. Carniçal Pútrido (corrupção): anda como um zumbi e, ao morrer, estoura numa nuvem que envenena e enfraquece.
public class CarnicalPutrido : InimigoNoturno
{
    protected override float Chance => 0.22f;
    protected override int Poeira => DustID.CorruptGibs;
    protected override int DebuffNoturno => BuffID.Weak;
    protected override bool NoBioma(Player p) => p.ZoneCorrupt;
    public override void SetDefaults()
    {
        BaseNoturno(90, 22, 8, 0.4f, 3, NPCID.Zombie, 18, 40);
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
    }

    public override void OnKill()
    {
        if (!Main.dedServ)
            for (int i = 0; i < 40; i++)
            {
                Dust d = Dust.NewDustPerfect(NPC.Center, DustID.CursedTorch, Main.rand.NextVector2Circular(5f, 5f), 80, default, 1.6f);
                d.noGravity = true;
            }
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player p = Main.player[i];
            if (p.active && !p.dead && p.Distance(NPC.Center) < 110f)
            {
                p.AddBuff(BuffID.Poisoned, 300);
                p.AddBuff(BuffID.Weak, 300);
            }
        }
    }

    protected override void Saque(NPCLoot loot)
    {
        loot.Add(ItemDropRule.Common(ItemID.RottenChunk, 2, 1, 2));
        loot.Add(ItemDropRule.Common(ItemID.VileMushroom, 4));
    }
}

// 9. Sanguessuga Andante (carmesim): cada mordida faz sangrar e devolve vida a ela.
public class SanguessugaAndante : InimigoNoturno
{
    protected override float Chance => 0.22f;
    protected override int Poeira => DustID.Blood;
    protected override int DebuffNoturno => BuffID.Bleeding;
    protected override int TempoNoturno => 300;
    protected override bool NoBioma(Player p) => p.ZoneCrimson;
    public override void SetDefaults()
    {
        BaseNoturno(85, 20, 6, 0.4f, 3, NPCID.Zombie, 20, 38);
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {
        base.OnHitPlayer(target, hurtInfo);
        int cura = Math.Max(5, hurtInfo.Damage / 2);
        NPC.life = Math.Min(NPC.lifeMax, NPC.life + cura);
        NPC.HealEffect(cura);
        NPC.netUpdate = true;
    }

    protected override void Saque(NPCLoot loot)
    {
        loot.Add(ItemDropRule.Common(ItemID.Vertebrae, 2, 1, 2));
        loot.Add(ItemDropRule.Common(ItemID.ViciousMushroom, 4));
    }
}

// 10. Mariposa de Esporos (campo de cogumelos): voa solta, brilha azul e deixa um rastro de esporos que envenena.
public class MariposaDeEsporos : InimigoNoturno
{
    protected override float Chance => 0.25f;
    protected override int Poeira => DustID.GlowingMushroom;
    protected override int DebuffNoturno => BuffID.Poisoned;
    protected override bool NoBioma(Player p) => p.ZoneGlowshroom;
    public override void SetDefaults()
    {
        BaseNoturno(50, 16, 4, 0.7f, 14, NPCID.CaveBat, 30, 26);
        NPC.noGravity = true;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
    }

    protected override void Extra()
    {
        Lighting.AddLight(NPC.Center, 0.1f, 0.25f, 0.6f);
        if (!Main.dedServ && Main.rand.NextBool(4))
        {
            Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GlowingMushroom, 0f, 0.6f, 120, default, 1f);
            d.noGravity = true;
        }
        NPC.localAI[0]++;
        if (NPC.localAI[0] < 45) return;
        NPC.localAI[0] = 0;
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player p = Main.player[i];
            if (p.active && !p.dead && p.Distance(NPC.Center) < 70f)
                p.AddBuff(BuffID.Poisoned, 120);
        }
    }

    protected override void Saque(NPCLoot loot) => loot.Add(ItemDropRule.Common(ItemID.GlowingMushroom, 1, 2, 5));
}
