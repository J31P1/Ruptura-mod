using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.NPCs.Chefes.Itens;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes.LuaRestaurada;

// Saque da fase Restaurada (além do saque normal do Senhor da Lua): Fio Lunar, armas lunares das classes,
// +50% de Luminita e fragmentos das 4 torres. No Expert vem na bolsa, com o Coração da Lua Restaurada.
public static class SaqueLua
{
    public static readonly string[] Armas = { "L0101", "L0102", "L0103", "L0104", "L0105", "L0106", "L0107", "L0108", "L0109", "L0110" };

    static int[] TiposArmas()
    {
        var l = new List<int>();
        foreach (var id in Armas)
            if (ModContent.TryFind<ModItem>("Ruptura", id, out var mi))
                l.Add(mi.Type);
        return l.ToArray();
    }

    public static List<IItemDropRule> Regras(bool bolsa)
    {
        var r = new List<IItemDropRule>();
        int[] armas = TiposArmas();
        if (armas.Length > 0)
        {
            r.Add(ItemDropRule.OneFromOptions(1, armas));
            if (bolsa)
            {
                // a bolsa dá 2 armas no Expert e 3 no Mestre
                r.Add(ItemDropRule.OneFromOptions(1, armas));
                var mestre = new LeadingConditionRule(new Conditions.IsMasterMode());
                mestre.OnSuccess(ItemDropRule.OneFromOptions(1, armas));
                r.Add(mestre);
            }
        }
        r.Add(ItemDropRule.Common(ModContent.ItemType<FioLunar>(), 1, bolsa ? 16 : 12, bolsa ? 24 : 18));
        r.Add(ItemDropRule.Common(ItemID.LunarOre, 1, bolsa ? 45 : 30, bolsa ? 70 : 50));
        foreach (int frag in new[] { ItemID.FragmentSolar, ItemID.FragmentVortex, ItemID.FragmentNebula, ItemID.FragmentStardust })
            r.Add(ItemDropRule.Common(frag, 1, bolsa ? 10 : 6, bolsa ? 18 : 12));
        if (bolsa)
            r.Add(ItemDropRule.Common(ModContent.ItemType<CoracaoDaLuaRestaurada>()));
        return r;
    }
}

public class BolsaLuaRestaurada : BolsaChefe
{
    protected override int Raridade => ItemRarityID.Purple;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueLua.Regras(true);

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        ItemID.Sets.PreHardmodeLikeBossBag[Type] = false;
    }
}

// Fio Lunar: o Fio do Senhor da Lua, que entra na Trama de cada classe.
public class FioLunar : ModItem
{
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 25;

    public override void SetDefaults()
    {
        Item.width = 22;
        Item.height = 28;
        Item.maxStack = 9999;
        Item.rare = ItemRarityID.Red;
        Item.value = Item.sellPrice(gold: 2);
    }
}

// Coração da Lua Restaurada (Expert): segunda chance uma vez por luta e +10% de dano para todas as classes.
public class CoracaoDaLuaRestaurada : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 26;
        Item.height = 28;
        Item.accessory = true;
        Item.rare = ItemRarityID.Expert;
        Item.expert = true;
        Item.value = Item.sellPrice(gold: 25);
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        player.GetDamage(DamageClass.Generic) += 0.10f;
        player.GetModPlayer<CoracaoPlayer>().Coracao = true;
        Lighting.AddLight(player.Center, 0.1f, 0.35f, 0.28f);
    }
}

public class CoracaoPlayer : ModPlayer
{
    public bool Coracao;
    bool usado;

    public override void ResetEffects() => Coracao = false;

    public override void PostUpdate()
    {
        // "por luta": a chance volta quando não há chefe vivo
        if (usado && Main.GameUpdateCount % 60 == 0)
        {
            bool chefe = false;
            for (int i = 0; i < Main.maxNPCs; i++)
                if (Main.npc[i].active && Main.npc[i].boss)
                {
                    chefe = true;
                    break;
                }
            if (!chefe)
                usado = false;
        }
    }

    public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref PlayerDeathReason damageSource)
    {
        if (!Coracao || usado)
            return true;
        usado = true;
        Player.statLife = Player.statLifeMax2 / 2;
        Player.HealEffect(Player.statLifeMax2 / 2);
        Player.SetImmuneTimeForAllTypes(150);
        SoundEngine.PlaySound(SoundID.Item29, Player.Center);
        for (int i = 0; i < 40; i++)
            Dust.NewDustPerfect(Player.Center, DustID.Vortex, Main.rand.NextVector2Circular(7f, 7f), 0, default, 1.8f).noGravity = true;
        CombatText.NewText(Player.getRect(), new Color(120, 255, 210), SenhorDaLuaRestaurado.TextoSegunda.Value, true);
        return false;
    }
}
