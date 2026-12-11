using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Historia;
using Ruptura.Common.Systems;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Ruptura.Common.Modos;

// Modo Ruptura e Modo Impossível. Os chefes do mod já seguem a tabela de Escala (ChefeBase); aqui fica o resto do mundo:
// inimigos comuns e chefes do jogo base mais fortes, elites do Modo Impossível, a barra de Tensão do jogador e a troca
// de modo pelas Agulhas (Content/Items/Tools/Agulhas.cs). Os modos ficam em cima de um mundo Expert ou Mestre.
public static class Modos
{
    public static int Modo => RupturaWorldSystem.ModoDificuldade;
    public static bool MundoServe => Main.expertMode || Main.masterMode;
    public static string T(string pt, string en) => Language.ActiveCulture.Name.StartsWith("pt") ? pt : en;

    // quanto os inimigos comuns ganham em cima da dificuldade do mundo
    public static float VidaInimigo => Modo == 2 ? (Main.masterMode ? 1.25f : 1.5f) : Modo == 1 ? (Main.masterMode ? 1.15f : 1.25f) : 1f;
    public static float DanoInimigo => Modo == 2 ? (Main.masterMode ? 1.15f : 1.25f) : Modo == 1 ? (Main.masterMode ? 1.1f : 1.15f) : 1f;
    // chefes do jogo base (os do mod usam Escala)
    public static float VidaChefe => Modo == 2 ? (Main.masterMode ? 1.5f : 1.8f) : Modo == 1 ? (Main.masterMode ? 1.2f : 1.35f) : 1f;
    public static float DanoChefe => Modo == 2 ? (Main.masterMode ? 1.3f : 1.45f) : Modo == 1 ? (Main.masterMode ? 1.15f : 1.25f) : 1f;

    // chefes, partes e lacaios do mod: a vida e o dano já saem da tabela de Escala
    public static bool JaEscalado(NPC n)
    {
        ModNPC m = n.ModNPC;
        if (m == null) return false;
        if (m is ChefeBase || m is LacaioBase) return true;
        string ns = m.GetType().Namespace ?? "";
        return ns.StartsWith("Ruptura.Content.NPCs.Chefes");
    }

    public static bool AlgumChefeVivo()
    {
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && (n.boss || n.type == NPCID.EaterofWorldsHead)) return true;
        }
        return false;
    }

    // "começo do mundo": nenhum chefe caiu ainda
    public static bool MundoNovo =>
        !Main.hardMode && !NPC.downedBoss1 && !NPC.downedBoss2 && !NPC.downedBoss3 && !NPC.downedSlimeKing && !NPC.downedQueenBee
        && !NPC.downedDeerclops && FalasChefes.Vencidos() == 0;

    public static void Definir(int novo)
    {
        RupturaWorldSystem.ModoDificuldade = novo;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }
}

public enum Elite { Nenhum, Veloz, Explosivo, Vampirico, Blindado }

// Escala dos inimigos nos modos e elites do Modo Impossível.
public class ModosNPC : GlobalNPC
{
    public override bool InstancePerEntity => true;

    bool visto;
    public Elite Elite;
    int relogio;

    static bool Comum(NPC n) =>
        !n.friendly && !n.townNPC && !n.CountsAsACritter && n.lifeMax > 5 && n.damage > 0 && !n.immortal && n.type != NPCID.TargetDummy;

    public override bool PreAI(NPC npc)
    {
        if (!visto)
        {
            visto = true;
            try { Preparar(npc); } catch (Exception) { }
        }
        return true;
    }

    void Preparar(NPC npc)
    {
        if (Modos.Modo == 0 || !Modos.MundoServe || Modos.JaEscalado(npc) || !Comum(npc))
            return;
        bool chefe = npc.boss || npc.type == NPCID.EaterofWorldsHead || npc.type == NPCID.EaterofWorldsBody || npc.type == NPCID.EaterofWorldsTail;
        float vida = chefe ? Modos.VidaChefe : Modos.VidaInimigo;
        float dano = chefe ? Modos.DanoChefe : Modos.DanoInimigo;
        // chefe do mod fora da tabela de Escala (Ferromandíbula): segue a tabela dos chefes do mod
        if (chefe && npc.ModNPC != null) { vida = Modos.Modo == 2 ? 2f : 1.5f; dano = Modos.Modo == 2 ? 1.56f : 1.5f; }
        bool cheio = npc.life >= npc.lifeMax;
        npc.lifeMax = Math.Max(1, (int)(npc.lifeMax * vida));
        npc.life = cheio ? npc.lifeMax : Math.Min(npc.lifeMax, (int)(npc.life * vida));
        npc.damage = (int)(npc.damage * dano);
        npc.defDamage = npc.damage;

        // elites: só no Modo Impossível, decididas por quem manda no mundo
        if (Modos.Modo != 2 || chefe || Main.netMode == NetmodeID.MultiplayerClient) return;
        if (npc.realLife >= 0 || npc.SpawnedFromStatue || npc.lifeMax < 40 || !Main.rand.NextBool(8)) return;
        Elite = (Elite)Main.rand.Next(1, 5);
        npc.lifeMax = (int)(npc.lifeMax * 1.6f);
        npc.life = npc.lifeMax;
        npc.value *= 3f;
        npc.scale *= 1.15f;
        if (Elite == Elite.Blindado) { npc.defense += 10 + npc.defense / 2; npc.knockBackResist = 0f; }
        try
        {
            string nome = Elite switch
            {
                Elite.Veloz => Modos.T("Veloz", "Swift"),
                Elite.Explosivo => Modos.T("Explosivo", "Volatile"),
                Elite.Vampirico => Modos.T("Vampírico", "Vampiric"),
                _ => Modos.T("Blindado", "Armored"),
            };
            string tipo = npc.TypeName ?? "";
            npc.GivenName = Language.ActiveCulture.Name.StartsWith("pt") ? tipo + " " + nome : nome + " " + tipo;
        }
        catch (Exception) { }
    }

    public override void PostAI(NPC npc)
    {
        if (Elite == Elite.Nenhum) return;
        relogio++;
        if (Elite == Elite.Veloz && !npc.noTileCollide)
        {
            // meio passo a mais por quadro, respeitando o terreno
            Vector2 extra = Collision.TileCollision(npc.position, npc.velocity * 0.45f, npc.width, npc.height);
            npc.position += extra;
        }
        else if (Elite == Elite.Veloz) npc.position += npc.velocity * 0.45f;
        if (Main.dedServ || relogio % 5 != 0) return;
        int poeira = Elite switch { Elite.Veloz => DustID.Electric, Elite.Explosivo => DustID.Torch, Elite.Vampirico => DustID.Blood, _ => DustID.Iron };
        Dust d = Dust.NewDustDirect(npc.position, npc.width, npc.height, poeira, 0f, -1.2f, 80, default, Elite == Elite.Explosivo ? 1.5f : 1.1f);
        d.noGravity = true;
        if (Elite == Elite.Explosivo) Lighting.AddLight(npc.Center, 0.5f, 0.22f, 0.05f);
    }

    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        if (Elite == Elite.Blindado) modifiers.FinalDamage *= 0.6f;
    }

    public override void OnKill(NPC npc)
    {
        if (Elite != Elite.Explosivo) return;
        // estoura ao morrer: quem estiver a 5 blocos leva o dano do inimigo
        if (!Main.dedServ)
        {
            SoundEngine.PlaySound(SoundID.Item14, npc.Center);
            for (int i = 0; i < 26; i++)
            {
                Dust d = Dust.NewDustDirect(npc.Center - new Vector2(40), 80, 80, i % 3 == 0 ? DustID.Smoke : DustID.Torch, 0f, 0f, 60, default, 1.8f);
                d.velocity = Main.rand.NextVector2Circular(6f, 6f);
                d.noGravity = i % 3 != 0;
            }
        }
        Player p = Main.LocalPlayer;
        if (Main.netMode != NetmodeID.Server && p.active && !p.dead && p.Distance(npc.Center) < 84f)
            p.Hurt(PlayerDeathReason.ByNPC(npc.whoAmI), Math.Max(20, (int)(npc.damage * 1.1f)), p.Center.X < npc.Center.X ? -1 : 1);
    }
}

// Tensão (Modo Ruptura e Impossível): apanhar sem morrer enche a barra; cheia, ela dá 8 s de dano e defesa extras.
// Também é aqui que o dano dos inimigos comuns cresce nos modos e que o elite Vampírico se cura.
public class TensaoPlayer : ModPlayer
{
    public const float Max = 100f;
    public float Tensao;
    public int Ativa;      // quadros restantes do bônus
    int semDano;

    public bool Mostrar => Modos.Modo > 0 && Modos.MundoServe && (Tensao > 0.5f || Ativa > 0);

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (Modos.Modo == 0 || !Modos.MundoServe) return;
        PlayerDeathReason fonte = modifiers.DamageSource;
        if (fonte.IsNull) return;
        int n = fonte._sourceNPCIndex, pr = fonte._sourceProjectileLocalIndex;
        if (n >= 0 && n < Main.maxNPCs) return;      // contato: o dano do inimigo já foi escalado ao nascer
        if (pr < 0 || pr >= Main.maxProjectiles) return;
        Projectile proj = Main.projectile[pr];
        if (!proj.active || !proj.hostile) return;
        if (proj.ModProjectile != null && proj.ModProjectile.Mod.Name == "Ruptura") return;   // projéteis dos chefes do mod usam Escala
        modifiers.SourceDamage *= Modos.DanoInimigo;
    }

    public override void OnHurt(Player.HurtInfo info)
    {
        if (Modos.Modo == 0 || !Modos.MundoServe) return;
        semDano = 0;
        // elite Vampírico: cura-se com o golpe
        PlayerDeathReason fonte = info.DamageSource;
        if (!fonte.IsNull && fonte._sourceNPCIndex >= 0 && fonte._sourceNPCIndex < Main.maxNPCs)
        {
            NPC npc = Main.npc[fonte._sourceNPCIndex];
            if (npc.active && npc.GetGlobalNPC<ModosNPC>().Elite == Elite.Vampirico && Main.netMode != NetmodeID.MultiplayerClient)
            {
                int cura = Math.Max(1, npc.lifeMax / 8);
                npc.life = Math.Min(npc.lifeMax, npc.life + cura);
                CombatText.NewText(new Rectangle((int)npc.position.X, (int)npc.position.Y, npc.width, npc.height), new Color(120, 255, 120), "+" + cura);
            }
        }
        if (Ativa > 0) return;
        Tensao = Math.Min(Max, Tensao + 10f + 120f * info.Damage / Math.Max(1, Player.statLifeMax2));
        if (Tensao >= Max)
        {
            Tensao = 0f;
            Ativa = 60 * 8;
            if (Player.whoAmI == Main.myPlayer)
            {
                CombatText.NewText(Player.getRect(), new Color(255, 90, 70), Modos.T("Tensão!", "Tension!"), true);
                SoundEngine.PlaySound(SoundID.Item74, Player.Center);
            }
        }
    }

    public override void PostUpdateEquips()
    {
        if (Modos.Modo == 0 || !Modos.MundoServe) return;
        if (Ativa > 0)
        {
            Player.GetDamage(DamageClass.Generic) += 0.18f;
            Player.statDefense += 12;
            Player.lifeRegen += 4;
        }
        // Modo Impossível: cura limitada, o enjoo de poção dura 25% mais
        if (Modos.Modo == 2) Player.potionDelayTime = (int)(Player.potionDelayTime * 1.25f);
    }

    public override void PostUpdate()
    {
        if (Ativa > 0)
        {
            Ativa--;
            if (!Main.dedServ && Main.rand.NextBool(3))
                Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.RedTorch, 0f, -1.5f, 100, default, 1.2f).noGravity = true;
            return;
        }
        // 12 s sem apanhar: a tensão escorre
        if (++semDano > 720 && Tensao > 0f) Tensao = Math.Max(0f, Tensao - 0.12f);
    }

    public override void UpdateDead()
    {
        Tensao = 0f;
        Ativa = 0;
        semDano = 0;
    }
}
