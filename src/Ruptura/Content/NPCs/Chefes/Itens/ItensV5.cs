using System.Collections.Generic;
using Ruptura.Common.Systems;
using Ruptura.Content.Biomas;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes.Itens;

// ------------------------------------------------------------------ invocações dos chefes finais
// A ordem é a da história: a Estrela desce pela cicatriz antes do Senhor da Lua; depois dele o Tear Vazio aparece no
// alto do céu, e lá se sobe degrau por degrau: os Fiandeiros, o Juiz, a Tecelã e, por último, o Primeiro Fio.
public abstract class InvocacaoV5 : InvocacaoChefe
{
    // no Tear Vazio. Se o Tear ainda não tiver sido tecido neste mundo, vale o alto do céu, para ninguém ficar travado.
    protected static bool NoTear(Player p) => TearVazio.NoTear(p) || p.ZoneSkyHeight;

    protected static void Junta(Recipe r, Origem o, Tipo t, int n)
    {
        int item = Registro.ItemDaOrigem(o, t);
        if (item > 0) r.AddIngredient(item, n);
    }
}

// Estrela Devoradora: no céu ou na Cicatriz Celeste, depois do Cultista Lunático
public class EstrelaMordida : InvocacaoV5
{
    protected override int TipoChefe => ModContent.NPCType<EstrelaDevoradora.EstrelaDevoradora>();
    protected override int Raridade => ItemRarityID.Cyan;
    protected override bool LugarCerto(Player p) => Main.hardMode && NPC.downedAncientCultist && (p.ZoneSkyHeight || BiomasV3.NaCicatriz(p));
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.FallenStar, 15).AddIngredient(ItemID.Ectoplasm, 8)
        .AddIngredient(ItemID.SoulofFlight, 10).AddTile(TileID.MythrilAnvil).Register();
}

// Os Fiandeiros: no Tear Vazio, depois do Senhor da Lua
public class FusoGemeo : InvocacaoV5
{
    protected override int TipoChefe => ModContent.NPCType<Fiandeiros.Fiandeiros>();
    protected override int Raridade => ItemRarityID.Red;
    protected override bool LugarCerto(Player p) => NPC.downedMoonlord && NoTear(p);
    public override void AddRecipes()
    {
        Recipe r = CreateRecipe().AddIngredient(ItemID.LunarBar, 6).AddIngredient(ItemID.Silk, 20);
        Junta(r, Origem.TearVazio, Tipo.Material, 8);
        r.AddTile(TileID.LunarCraftingStation).Register();
    }
}

// O Juiz Sem Fio: no Tear Vazio, depois dos Fiandeiros
public class IntimacaoDePorcelana : InvocacaoV5
{
    protected override int TipoChefe => ModContent.NPCType<JuizSemFio.JuizSemFio>();
    protected override int Raridade => ItemRarityID.Red;
    protected override bool LugarCerto(Player p) => NPC.downedMoonlord && RupturaWorldSystem.Derrotado("Fiandeiros") && NoTear(p);
    public override void AddRecipes()
    {
        Recipe r = CreateRecipe().AddIngredient(ItemID.LunarBar, 6);
        Junta(r, Origem.Fiandeiros, Tipo.Material, 6);
        Junta(r, Origem.TearVazio, Tipo.Material, 8);
        r.AddTile(TileID.LunarCraftingStation).Register();
    }
}

// A Tecelã Sem Rosto: no Tear Vazio, depois do Juiz. O item é o rosto que ela tirou.
public class RostoDeIlvane : InvocacaoV5
{
    protected override int TipoChefe => ModContent.NPCType<TeceloaSemRosto.TeceloaSemRosto>();
    protected override int Raridade => ItemRarityID.Purple;
    protected override bool LugarCerto(Player p) => NPC.downedMoonlord && RupturaWorldSystem.Derrotado("JuizSemFio") && NoTear(p);
    public override void AddRecipes()
    {
        Recipe r = CreateRecipe();
        Junta(r, Origem.TearVazio, Tipo.Barra, 10);
        Junta(r, Origem.Fiandeiros, Tipo.Material, 6);
        Junta(r, Origem.TearVazio, Tipo.Material, 12);
        r.AddIngredient(ItemID.LunarBar, 8).AddTile(TileID.LunarCraftingStation).Register();
    }
}

// O Primeiro Fio: no Tear Vazio, depois da Tecelã
public class PontaDoPrimeiroFio : InvocacaoV5
{
    protected override int TipoChefe => ModContent.NPCType<PrimeiroFio.PrimeiroFio>();
    protected override int Raridade => ItemRarityID.Purple;
    protected override bool LugarCerto(Player p) => NPC.downedMoonlord && RupturaWorldSystem.Derrotado("TeceloaSemRosto") && NoTear(p);
    public override void AddRecipes()
    {
        Recipe r = CreateRecipe();
        Junta(r, Origem.TeceloaSemRosto, Tipo.Material, 10);
        Junta(r, Origem.TeceloaSemRosto, Tipo.Barra, 10);
        Junta(r, Origem.Fiandeiros, Tipo.Barra, 10);
        r.AddIngredient(ItemID.LunarBar, 10).AddTile(TileID.LunarCraftingStation).Register();
    }
}

// ------------------------------------------------------------------ bolsas
public class BolsaEstrela : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Cyan;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueV5.Estrela(true);
}

public class BolsaFiandeiros : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Red;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueV5.Fiandeiros(true);
}

public class BolsaJuiz : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Red;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueV5.Juiz(true);
}

public class BolsaTecela : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Purple;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueV5.Tecela(true);
}

public class BolsaPrimeiroFio : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Purple;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueV5.PrimeiroFio(true);
}

// ------------------------------------------------------------------ saque
// As armas, armaduras, minérios e materiais vêm do catálogo da origem de cada chefe; os três míticos de cada um caem
// à parte (MiticosNPC). Aqui entra só o que é próprio do chefe além disso.
public static class SaqueV5
{
    static void Junta(List<IItemDropRule> r, Origem o, Tipo t, int min, int max)
    {
        int item = Registro.ItemDaOrigem(o, t);
        if (item > 0) r.Add(ItemDropRule.Common(item, 1, min, max));
    }

    // a Estrela não tem origem própria no catálogo: devolve o que comeu do céu
    public static List<IItemDropRule> Estrela(bool bolsa = false)
    {
        int a = bolsa ? 12 : 8, b = bolsa ? 20 : 14;
        var r = new List<IItemDropRule>
        {
            ItemDropRule.Common(ItemID.FragmentSolar, 1, a, b),
            ItemDropRule.Common(ItemID.FragmentVortex, 1, a, b),
            ItemDropRule.Common(ItemID.FragmentNebula, 1, a, b),
            ItemDropRule.Common(ItemID.FragmentStardust, 1, a, b),
            ItemDropRule.Common(ItemID.FallenStar, 1, 30, 60),
            ItemDropRule.Common(ItemID.SoulofFlight, 1, 15, 25),
            ItemDropRule.Common(ItemID.GoldCoin, 1, 25, 40),
        };
        Junta(r, Origem.CicatrizCeleste, Tipo.Minerio, 25, 40);
        Junta(r, Origem.CicatrizCeleste, Tipo.Material, 8, 14);
        return r;
    }

    public static List<IItemDropRule> Fiandeiros(bool bolsa = false)
    {
        var r = SaqueCatalogo.Regras(Origem.Fiandeiros, bolsa ? 1.6f : 1.3f, bolsa);
        r.Add(ItemDropRule.Common(ItemID.LunarOre, 1, 20, 40));
        r.Add(ItemDropRule.Common(ItemID.Silk, 1, 20, 40));
        r.Add(ItemDropRule.Common(ItemID.PlatinumCoin, 1, 1, 2));
        return r;
    }

    // o Juiz paga com o que há no Tear: o catálogo do bioma, em dobro
    public static List<IItemDropRule> Juiz(bool bolsa = false)
    {
        var r = SaqueCatalogo.Regras(Origem.TearVazio, bolsa ? 2.2f : 1.8f, bolsa);
        Junta(r, Origem.Fiandeiros, Tipo.Material, 4, 8);
        r.Add(ItemDropRule.Common(ItemID.LunarOre, 1, 25, 45));
        r.Add(ItemDropRule.Common(ItemID.PlatinumCoin, 1, 1, 3));
        return r;
    }

    public static List<IItemDropRule> Tecela(bool bolsa = false)
    {
        var r = SaqueCatalogo.Regras(Origem.TeceloaSemRosto, bolsa ? 1.6f : 1.3f, bolsa);
        Junta(r, Origem.TearVazio, Tipo.Material, 10, 18);
        r.Add(ItemDropRule.Common(ItemID.PlatinumCoin, 1, 2, 4));
        return r;
    }

    public static List<IItemDropRule> PrimeiroFio(bool bolsa = false)
    {
        var r = SaqueCatalogo.Regras(Origem.PrimeiroFio, bolsa ? 1.8f : 1.5f, bolsa);
        Junta(r, Origem.TeceloaSemRosto, Tipo.Material, 8, 14);
        r.Add(ItemDropRule.Common(ItemID.PlatinumCoin, 1, 4, 8));
        return r;
    }
}
