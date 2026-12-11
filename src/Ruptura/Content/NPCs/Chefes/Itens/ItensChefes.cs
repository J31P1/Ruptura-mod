using System.Collections.Generic;
using Ruptura.Common.Systems;
using Ruptura.Content.Biomas;
using Ruptura.Content.Gerados;
using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes.Itens;

// ------------------------------------------------------------------ invocações
public abstract class InvocacaoChefe : ModItem
{
    protected abstract int TipoChefe { get; }
    // 0.8.0j: a Fiandeira Velha vende a invocação depois que o chefe dela cai
    public int Chefe => TipoChefe;
    protected abstract bool LugarCerto(Player p);
    protected virtual int Raridade => ItemRarityID.Blue;

    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 3;
    }

    public override void SetDefaults()
    {
        Item.width = Item.height = 28;
        Item.maxStack = 20;
        Item.rare = Raridade;
        Item.useAnimation = Item.useTime = 45;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.consumable = true;
    }

    public override bool CanUseItem(Player player) => LugarCerto(player) && !NPC.AnyNPCs(TipoChefe);

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer)
        {
            SoundEngine.PlaySound(SoundID.Roar, player.position);
            if (Main.netMode != NetmodeID.MultiplayerClient)
                NPC.SpawnOnPlayer(player.whoAmI, TipoChefe);
            else
                NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: TipoChefe);
        }
        return true;
    }
}

// Coro de Quartzo: debaixo da terra (no Geodo Uivante, quando o bioma chegar)
public class SinoDeQuartzo : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<CoroDeQuartzo.CoroDeQuartzo>();
    protected override bool LugarCerto(Player p) => p.ZoneDirtLayerHeight || p.ZoneRockLayerHeight;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.Amethyst, 3).AddRecipeGroup(RecipeGroups.IronBar, 4).AddTile(TileID.Anvils).Register();
}

// Mãe das Marés Paradas: só na praia, debaixo d'água no mar (pedido do jogador)
public class OlhoDaMareParada : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<MaeDasMares.MaeDasMares>();
    protected override int Raridade => ItemRarityID.Green;
    protected override bool LugarCerto(Player p) => p.ZoneBeach && p.wet && !p.lavaWet && !p.honeyWet && !p.shimmerWet;
    public override void AddRecipes()
    {
        // depois do Devorador de Mundos ou do Cérebro de Cthulhu: pede a escama ou o tecido deles
        CreateRecipe().AddIngredient(ItemID.Seashell, 3).AddIngredient(ItemID.Coral, 5).AddIngredient(ItemID.ShadowScale, 5).AddTile(TileID.Anvils).Register();
        CreateRecipe().AddIngredient(ItemID.Seashell, 3).AddIngredient(ItemID.Coral, 5).AddIngredient(ItemID.TissueSample, 5).AddTile(TileID.Anvils).Register();
    }
}

// Mariposa da Vela Morta: na superfície, à noite
public class VelaApagada : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<MariposaDaVelaMorta.MariposaDaVelaMorta>();
    protected override bool LugarCerto(Player p) => !Main.dayTime && p.ZoneOverworldHeight;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.Torch, 5).AddIngredient(ItemID.Gel, 10).AddIngredient(ItemID.Cobweb, 15).AddTile(TileID.WorkBenches).Register();
}

// Escaravelho das Areias Tecidas: no deserto subterrâneo
public class OvoDeEscaravelho : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<EscaravelhoDasAreias.EscaravelhoDasAreias>();
    protected override bool LugarCerto(Player p) => p.ZoneUndergroundDesert;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.SandBlock, 20).AddIngredient(ItemID.AntlionMandible, 3).AddIngredient(ItemID.Lens, 2).AddTile(TileID.Anvils).Register();
}

// Lanterneira: na Masmorra
public class LanternaChifruda : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<Lanterneira.Lanterneira>();
    protected override int Raridade => ItemRarityID.Orange;
    protected override bool LugarCerto(Player p) => p.ZoneDungeon;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.Bone, 15).AddIngredient(ItemID.Torch, 10).AddIngredient(ItemID.Glass, 5).AddTile(TileID.Anvils).Register();
}

// Sineiro Afogado: na praia ou no Sonho Afogado
public class SinoSubmerso : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<SineiroAfogado.SineiroAfogado>();
    protected override int Raridade => ItemRarityID.Orange;
    protected override bool LugarCerto(Player p)
    {
        bool sonho = false;
        try { sonho = SubworldLoader.IsActive<SonhoAfogado>(); } catch (System.Exception) { }
        return sonho || p.ZoneBeach;
    }
    public override void AddRecipes()
    {
        // depois da Lanterneira: pede um material dela
        Recipe r = CreateRecipe().AddIngredient(ItemID.Seashell, 4).AddIngredient(ItemID.Bone, 10);
        int mat = Registro.ItemDaOrigem(Origem.Lanterneira, Tipo.Material);
        if (mat > 0) r.AddIngredient(mat, 3);
        else r.AddIngredient(ItemID.Coral, 3);
        r.AddTile(TileID.Anvils).Register();
    }
}

// Cavaleiro do Limiar: na superfície, à noite
public class FechaduraDoLimiar : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<CavaleiroDoLimiar.CavaleiroDoLimiar>();
    protected override int Raridade => ItemRarityID.Orange;
    protected override bool LugarCerto(Player p) => !Main.dayTime && p.ZoneOverworldHeight;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.GoldenKey).AddIngredient(ItemID.Bone, 20).AddIngredient(ItemID.Obsidian, 10).AddTile(TileID.Anvils).Register();
}

// Matriarca da Geada Muda: na neve
public class CristalDoSilencio : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<MatriarcaDaGeada.MatriarcaDaGeada>();
    protected override int Raridade => ItemRarityID.Orange;
    protected override bool LugarCerto(Player p) => p.ZoneSnow;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.IceBlock, 30).AddIngredient(ItemID.Shiverthorn, 3).AddIngredient(ItemID.Bone, 10).AddTile(TileID.Anvils).Register();
}

// Leviatã de Cordas: no oceano
public class AnzolDeCordas : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<LeviataDeCordas.LeviataDeCordas>();
    protected override int Raridade => ItemRarityID.Orange;
    protected override bool LugarCerto(Player p) => p.ZoneBeach;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.BeeWax, 5).AddIngredient(ItemID.Seashell, 3).AddIngredient(ItemID.Silk, 5).AddTile(TileID.Anvils).Register();
}

// ---- V3 (hardmode)
// Hidra de Fuligem: no céu (na Cicatriz Celeste), depois de um mecânico
public class OvoDeFuligem : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<HidraDeFuligem.HidraDeFuligem>();
    protected override int Raridade => ItemRarityID.Pink;
    protected override bool LugarCerto(Player p) => Main.hardMode && NPC.downedMechBossAny && (p.ZoneSkyHeight || BiomasV3.NaCicatriz(p));
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.SoulofFlight, 8).AddIngredient(ItemID.SoulofNight, 5)
        .AddIngredient(ItemID.HellstoneBar, 5).AddTile(TileID.MythrilAnvil).Register();
}

// O Ferreiro Cego: na Forja Sem Sol (ou no Submundo), depois dos três mecânicos
public class BrasaCega : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<FerreiroCego.FerreiroCego>();
    protected override int Raridade => ItemRarityID.Lime;
    protected override bool LugarCerto(Player p) => Main.hardMode && NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3
        && (BiomasV3.NaForja() || p.ZoneUnderworldHeight);
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.HallowedBar, 10).AddIngredient(ItemID.SoulofMight, 3)
        .AddIngredient(ItemID.SoulofSight, 3).AddIngredient(ItemID.SoulofFright, 3).AddTile(TileID.MythrilAnvil).Register();
}

// ---- V4: medalhões (ícones montados com o rosto de cada chefe)
// Arauto da Cicatriz: no céu ou na Cicatriz Celeste, depois da Plantera
public class MedalhaoArauto : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<ArautoDaCicatriz.ArautoDaCicatriz>();
    protected override int Raridade => ItemRarityID.Lime;
    protected override bool LugarCerto(Player p) => Main.hardMode && NPC.downedPlantBoss && (p.ZoneSkyHeight || BiomasV3.NaCicatriz(p));
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.SoulofFlight, 12).AddIngredient(ItemID.Ectoplasm, 5)
        .AddIngredient(ItemID.Feather, 10).AddTile(TileID.MythrilAnvil).Register();
}

// O Eclipse Vivo: durante um eclipse solar, depois da Plantera
public class MedalhaoEclipse : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<EclipseVivo.EclipseVivo>();
    protected override int Raridade => ItemRarityID.Lime;
    protected override bool LugarCerto(Player p) => Main.hardMode && NPC.downedPlantBoss && Main.eclipse;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.SoulofNight, 8).AddIngredient(ItemID.SoulofLight, 8)
        .AddIngredient(ItemID.Ectoplasm, 5).AddTile(TileID.MythrilAnvil).Register();
}

// Colosso Petrificado: na selva (na Floresta Petrificada, quando o bioma chegar), depois do Golem
public class MedalhaoColosso : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<ColossoPetrificado.ColossoPetrificado>();
    protected override int Raridade => ItemRarityID.Yellow;
    protected override bool LugarCerto(Player p) => Main.hardMode && NPC.downedGolemBoss
        && (BiomasV4.NaFloresta(p) || (!BiomasV4GenSystem.FlorestaExiste && p.ZoneJungle));
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.LihzahrdBrick, 20).AddIngredient(ItemID.Amber, 8)
        .AddIngredient(ItemID.BeetleHusk, 4).AddTile(TileID.MythrilAnvil).Register();
}

// A Engrenagem Primeva: na Forja Sem Sol ou no Submundo, depois do Colosso Petrificado
public class MedalhaoEngrenagem : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<EngrenagemPrimeva.EngrenagemPrimeva>();
    protected override int Raridade => ItemRarityID.Yellow;
    protected override bool LugarCerto(Player p) => Main.hardMode && RupturaWorldSystem.Derrotado(nameof(ColossoPetrificado.ColossoPetrificado))
        && (BiomasV3.NaForja() ? ForjaSemSol.NaCamaraDaEngrenagem(p) : p.ZoneUnderworldHeight);
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.Cog, 40).AddIngredient(ItemID.HallowedBar, 10)
        .AddIngredient(ItemID.BeetleHusk, 4).AddTile(TileID.MythrilAnvil).Register();
}

// A Chaga Bifronte: na Corrupção ou no Carmesim, depois dos três mecânicos
public class MedalhaoChaga : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<ChagaBifronte.ChagaBifronte>();
    protected override int Raridade => ItemRarityID.Pink;
    protected override bool LugarCerto(Player p) => Main.hardMode && NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3
        && (p.ZoneCorrupt || p.ZoneCrimson);
    // um mundo costuma ter só um dos dois males: qualquer um deles serve (ou os dois misturados, na receita antiga)
    public override void AddRecipes()
    {
        CreateRecipe().AddIngredient(ItemID.RottenChunk, 15).AddIngredient(ItemID.SoulofNight, 8).AddTile(TileID.MythrilAnvil).Register();
        CreateRecipe().AddIngredient(ItemID.Vertebrae, 15).AddIngredient(ItemID.SoulofNight, 8).AddTile(TileID.MythrilAnvil).Register();
        CreateRecipe().AddIngredient(ItemID.RottenChunk, 10).AddIngredient(ItemID.Vertebrae, 10)
            .AddIngredient(ItemID.SoulofNight, 8).AddTile(TileID.MythrilAnvil).Register();
    }
}

// A Serpente de Vidro: no Sagrado subterrâneo, depois da Plantera
public class MedalhaoSerpente : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<SerpenteDeVidro.SerpenteDeVidro>();
    protected override int Raridade => ItemRarityID.Lime;
    protected override bool LugarCerto(Player p) => Main.hardMode && NPC.downedPlantBoss && p.ZoneHallow && (p.ZoneDirtLayerHeight || p.ZoneRockLayerHeight);
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.CrystalShard, 20).AddIngredient(ItemID.SoulofLight, 10)
        .AddIngredient(ItemID.Glass, 30).AddTile(TileID.MythrilAnvil).Register();
}

// O Almirante Afogado: na praia, depois do Golem e de uma Invasão Pirata
public class MedalhaoAlmirante : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<AlmiranteAfogado.AlmiranteAfogado>();
    protected override int Raridade => ItemRarityID.Yellow;
    protected override bool LugarCerto(Player p) => Main.hardMode && NPC.downedGolemBoss && NPC.downedPirates && p.ZoneBeach;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.Ectoplasm, 10).AddIngredient(ItemID.GoldCoin, 5)
        .AddIngredient(ItemID.Coral, 10).AddTile(TileID.MythrilAnvil).Register();
}

// Rainha Micélia: no bioma de cogumelos, depois dos três mecânicos (a última antes da Plantera)
public class CoroaDeEsporos : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<RainhaMicelia.RainhaMicelia>();
    protected override int Raridade => ItemRarityID.Lime;
    protected override bool LugarCerto(Player p) => Main.hardMode && NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3 && p.ZoneGlowshroom;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.GlowingMushroom, 30).AddIngredient(ItemID.SoulofMight, 2)
        .AddIngredient(ItemID.SoulofSight, 2).AddIngredient(ItemID.SoulofFright, 2).AddTile(TileID.MythrilAnvil).Register();
}

// A Rainha Espelho: no Consagrado, depois da Parede de Carne
public class EspelhoRachado : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<RainhaEspelho.RainhaEspelho>();
    protected override int Raridade => ItemRarityID.Pink;
    protected override bool LugarCerto(Player p) => Main.hardMode && p.ZoneHallow;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.CrystalShard, 15).AddIngredient(ItemID.PixieDust, 10)
        .AddIngredient(ItemID.Glass, 20).AddTile(TileID.MythrilAnvil).Register();
}

// O Carcereiro do Véu: na Masmorra, depois de um mecânico
public class AlgemaDeLuz : InvocacaoChefe
{
    protected override int TipoChefe => ModContent.NPCType<CarcereiroDoVeu.CarcereiroDoVeu>();
    protected override int Raridade => ItemRarityID.Pink;
    protected override bool LugarCerto(Player p) => Main.hardMode && NPC.downedMechBossAny && p.ZoneDungeon;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.Bone, 30).AddIngredient(ItemID.Chain, 10)
        .AddIngredient(ItemID.SoulofLight, 5).AddIngredient(ItemID.SoulofNight, 5).AddTile(TileID.MythrilAnvil).Register();
}

// Cadeado do Véu: ocupa o espaço de acessório trancado pelo Carcereiro; some sozinho quando não há mais tranca
public class CadeadoDoVeu : ModItem
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/Buffs/AcessorioTrancado";

    public override void SetDefaults()
    {
        Item.width = Item.height = 32;
        Item.accessory = true;
        Item.rare = ItemRarityID.Gray;
        Item.value = 0;
        Item.maxStack = 1;
    }

    bool Sobrando(Player p) => p.GetModPlayer<EfeitosV3Player>().Trancados == 0;
    public override void UpdateInventory(Player player) { if (Sobrando(player)) Item.TurnToAir(); }
    public override void UpdateAccessory(Player player, bool hideVisual) { if (Sobrando(player)) Item.TurnToAir(); }
}

// Chave do Véu: cai dos prisioneiros fugitivos; ao entrar no inventário, quebra uma das suas fechaduras e some
public class ChaveDoVeu : ModItem
{
    public override void SetStaticDefaults()
    {
        ItemID.Sets.ItemNoGravity[Type] = true;
    }

    public override void SetDefaults()
    {
        Item.width = Item.height = 24;
        Item.rare = ItemRarityID.Pink;
        Item.maxStack = 1;
    }

    public override void UpdateInventory(Player player)
    {
        if (player.whoAmI != Main.myPlayer) return;
        int tipo = ModContent.NPCType<CarcereiroDoVeu.FechaduraVeu>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == tipo && (int)n.ai[1] == player.whoAmI && n.ai[2] >= 1f)
            {
                n.StrikeInstantKill();
                break;
            }
        }
        SoundEngine.PlaySound(SoundID.Unlock, player.Center);
        Item.TurnToAir();
    }
}

// ------------------------------------------------------------------ bolsas do Expert
public abstract class BolsaChefe : ModItem
{
    protected abstract int Raridade { get; }
    protected abstract IEnumerable<IItemDropRule> Regras();

    protected virtual bool PreHardmode => true;

    public override void SetStaticDefaults()
    {
        ItemID.Sets.BossBag[Type] = true;
        if (PreHardmode) ItemID.Sets.PreHardmodeLikeBossBag[Type] = true;
        Item.ResearchUnlockCount = 3;
    }

    public override void SetDefaults()
    {
        Item.maxStack = 999;
        Item.consumable = true;
        Item.width = Item.height = 32;
        Item.rare = ItemRarityID.Expert;
        Item.expert = true;
    }

    public override bool CanRightClick() => true;

    public override void ModifyItemLoot(ItemLoot itemLoot)
    {
        foreach (var r in Regras()) itemLoot.Add(r);
        itemLoot.Add(ItemDropRule.Common(ItemID.GoldCoin, 1, 3, 6));
    }
}

public class BolsaFerromandibula : BolsaChefe
{
    protected override int Raridade => ItemRarityID.Blue;
    protected override IEnumerable<IItemDropRule> Regras() => global::Ruptura.Content.NPCs.Ferromandibula.Ferromandibula.Regras(true);
}

public class BolsaCoro : BolsaChefe
{
    protected override int Raridade => ItemRarityID.Green;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueCatalogo.Regras(Origem.CoroDeQuartzo, 1.4f, true);
}

public class BolsaMae : BolsaChefe
{
    protected override int Raridade => ItemRarityID.Orange;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueCatalogo.Regras(Origem.MaeDasMaresParadas, 1.4f, true);
}

public class BolsaMariposa : BolsaChefe
{
    protected override int Raridade => ItemRarityID.Blue;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Mariposa(true);
}

public class BolsaEscaravelho : BolsaChefe
{
    protected override int Raridade => ItemRarityID.Green;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Escaravelho(true);
}

public class BolsaLanterneira : BolsaChefe
{
    protected override int Raridade => ItemRarityID.Orange;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueCatalogo.Regras(Origem.Lanterneira, 1.4f, true);
}

public class BolsaSineiro : BolsaChefe
{
    protected override int Raridade => ItemRarityID.Orange;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueCatalogo.Regras(Origem.SineiroAfogado, 1.4f, true);
}

public class BolsaCavaleiro : BolsaChefe
{
    protected override int Raridade => ItemRarityID.Orange;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueCatalogo.Regras(Origem.CavaleiroDoLimiar, 1.5f, true);
}

public class BolsaMatriarca : BolsaChefe
{
    protected override int Raridade => ItemRarityID.Orange;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Matriarca(true);
}

public class BolsaLeviata : BolsaChefe
{
    protected override int Raridade => ItemRarityID.Orange;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Leviata(true);
}

public class BolsaHidra : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Pink;
    protected override IEnumerable<IItemDropRule> Regras()
    {
        var r = SaqueCatalogo.Regras(Origem.HidraDeFuligem, 1.6f, true);
        r.Add(ItemDropRule.Common(ItemID.SoulofFlight, 1, 15, 25));
        return r;
    }
}

public class BolsaFerreiro : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Lime;
    protected override IEnumerable<IItemDropRule> Regras()
    {
        var r = SaqueCatalogo.Regras(Origem.FerreiroCego, 1.6f, true);
        r.Add(ItemDropRule.Common(ItemID.HallowedBar, 1, 10, 18));
        return r;
    }
}

public class BolsaMicelia : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Lime;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Micelia(true);
}

public class BolsaRainhaEspelho : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Pink;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.RainhaEspelho(true);
}

public class BolsaCarcereiro : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Pink;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Carcereiro(true);
}

public class BolsaArauto : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Lime;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Arauto(true);
}

public class BolsaEclipse : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Lime;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Eclipse(true);
}

public class BolsaColosso : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Yellow;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Colosso(true);
}

public class BolsaEngrenagem : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Yellow;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Engrenagem(true);
}

public class BolsaChaga : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Lime;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Chaga(true);
}

public class BolsaSerpente : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Lime;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Serpente(true);
}

public class BolsaAlmirante : BolsaChefe
{
    protected override bool PreHardmode => false;
    protected override int Raridade => ItemRarityID.Yellow;
    protected override IEnumerable<IItemDropRule> Regras() => SaqueChefes.Almirante(true);
}

// ------------------------------------------------------------------ saque dos chefes 17 a 27
public static class SaqueChefes
{
    static int T(string id) => ModContent.TryFind<ModItem>("Ruptura", id, out var mi) ? mi.Type : 0;

    static List<IItemDropRule> De(bool bolsa, int ouro, params string[] ids)
    {
        var tipos = new List<int>();
        foreach (var id in ids) { int t = T(id); if (t > 0) tipos.Add(t); }
        var r = new List<IItemDropRule>();
        if (tipos.Count > 0) r.Add(ItemDropRule.OneFromOptions(1, tipos.ToArray()));
        if (bolsa && tipos.Count > 1) r.Add(ItemDropRule.OneFromOptions(3, tipos.ToArray()));
        r.Add(ItemDropRule.Common(ItemID.GoldCoin, 1, ouro, ouro * 2));
        return r;
    }

    // material próprio do chefe: é com ele que as armas do chefe (e a troca entre os míticos) são feitas
    static void Mat(List<IItemDropRule> r, string id, bool bolsa)
    {
        int t = T(id);
        if (t > 0) r.Add(ItemDropRule.Common(t, 1, bolsa ? 12 : 8, bolsa ? 18 : 14));
    }

    public static List<IItemDropRule> Mariposa(bool bolsa = false)
    {
        var r = De(bolsa, 2, "D0101", "D0102", "D0103", "D0104");
        Mat(r, "D0401", bolsa);
        r.Add(ItemDropRule.Common(ItemID.Silk, 1, 4, 9));
        r.Add(ItemDropRule.Common(ItemID.Torch, 1, 15, 30));
        return r;
    }

    public static List<IItemDropRule> Escaravelho(bool bolsa = false)
    {
        var r = De(bolsa, 3, "D0105", "D0106", "D0107", "D0108");
        Mat(r, "D0402", bolsa);
        r.Add(ItemDropRule.Common(ItemID.AntlionMandible, 1, 3, 7));
        r.Add(ItemDropRule.Common(ItemID.FossilOre, 1, 10, 20));
        return r;
    }

    public static List<IItemDropRule> Matriarca(bool bolsa = false)
    {
        var r = De(bolsa, 4, "D0109", "D0110", "D0111", "D0112");
        Mat(r, "D0403", bolsa);
        r.Add(ItemDropRule.Common(ItemID.IceBlock, 1, 20, 40));
        r.Add(ItemDropRule.Common(ItemID.Shiverthorn, 1, 2, 5));
        return r;
    }

    public static List<IItemDropRule> Leviata(bool bolsa = false)
    {
        var r = De(bolsa, 4, "D0201", "D0202", "D0203", "D0204");
        Mat(r, "D0404", bolsa);
        r.Add(ItemDropRule.Common(ItemID.Seashell, 1, 3, 6));
        r.Add(ItemDropRule.Common(ItemID.SharkFin, 1, 2, 4));
        r.Add(ItemDropRule.Common(ItemID.WhiteString, 2));
        return r;
    }

    public static List<IItemDropRule> RainhaEspelho(bool bolsa = false)
    {
        var r = De(bolsa, 8, "D0205", "D0206", "D0207", "D0208");
        Mat(r, "D0405", bolsa);
        r.Add(ItemDropRule.Common(ItemID.CrystalShard, 1, 10, 20));
        r.Add(ItemDropRule.Common(ItemID.SoulofLight, 1, 8, 14));
        return r;
    }

    public static List<IItemDropRule> Carcereiro(bool bolsa = false)
    {
        var r = De(bolsa, 8, "D0209", "D0210", "D0211", "D0212");
        Mat(r, "D0406", bolsa);
        r.Add(ItemDropRule.Common(ItemID.Bone, 1, 20, 40));
        r.Add(ItemDropRule.Common(ItemID.Ectoplasm, 2, 3, 6));
        r.Add(ItemDropRule.Common(ItemID.GoldenKey, 2));
        return r;
    }

    // chefes 10 a 12 (V4): o que o catálogo tiver da origem, mais materiais do jogo base
    public static List<IItemDropRule> Arauto(bool bolsa = false)
    {
        var r = SaqueCatalogo.Regras(Origem.ArautoDaCicatriz, bolsa ? 1.6f : 1.4f, bolsa);
        r.Add(ItemDropRule.Common(ItemID.SoulofFlight, 1, 15, 25));
        r.Add(ItemDropRule.Common(ItemID.FallenStar, 1, 10, 20));
        r.Add(ItemDropRule.Common(ItemID.GoldCoin, 1, 14, 24));
        return r;
    }

    public static List<IItemDropRule> Eclipse(bool bolsa = false)
    {
        var r = SaqueCatalogo.Regras(Origem.EclipseVivo, bolsa ? 1.6f : 1.4f, bolsa);
        r.Add(ItemDropRule.Common(ItemID.Ectoplasm, 1, 8, 14));
        r.Add(ItemDropRule.Common(ItemID.SoulofNight, 1, 10, 18));
        r.Add(ItemDropRule.Common(ItemID.GoldCoin, 1, 14, 24));
        return r;
    }

    public static List<IItemDropRule> Colosso(bool bolsa = false)
    {
        var r = SaqueCatalogo.Regras(Origem.ColossoPetrificado, bolsa ? 1.6f : 1.4f, bolsa);
        // até a Floresta Petrificada existir como bioma, o guardião dela também entrega os itens de lá
        r.AddRange(SaqueCatalogo.Regras(Origem.FlorestaPetrificada, bolsa ? 1.3f : 1.1f, bolsa));
        r.Add(ItemDropRule.Common(ItemID.LihzahrdBrick, 1, 30, 60));
        r.Add(ItemDropRule.Common(ItemID.Amber, 1, 6, 12));
        r.Add(ItemDropRule.Common(ItemID.GoldCoin, 1, 18, 30));
        return r;
    }

    public static List<IItemDropRule> Engrenagem(bool bolsa = false)
    {
        var r = SaqueCatalogo.Regras(Origem.EngrenagemPrimeva, bolsa ? 1.6f : 1.4f, bolsa);
        r.Add(ItemDropRule.Common(ItemID.Cog, 1, 40, 80));
        r.Add(ItemDropRule.Common(ItemID.HallowedBar, 1, 15, 25));
        r.Add(ItemDropRule.Common(ItemID.Wire, 1, 30, 60));
        r.Add(ItemDropRule.Common(ItemID.GoldCoin, 1, 22, 36));
        return r;
    }

    public static List<IItemDropRule> Chaga(bool bolsa = false)
    {
        var r = De(bolsa, 12, "D0301", "D0302", "D0303", "D0304");
        Mat(r, "D0407", bolsa);
        r.Add(ItemDropRule.Common(ItemID.CursedFlame, 1, 10, 18));
        r.Add(ItemDropRule.Common(ItemID.Ichor, 1, 10, 18));
        r.Add(ItemDropRule.Common(ItemID.SoulofNight, 1, 10, 16));
        return r;
    }

    public static List<IItemDropRule> Serpente(bool bolsa = false)
    {
        var r = De(bolsa, 14, "D0305", "D0306", "D0307", "D0308");
        Mat(r, "D0408", bolsa);
        r.Add(ItemDropRule.Common(ItemID.CrystalShard, 1, 20, 35));
        r.Add(ItemDropRule.Common(ItemID.SoulofLight, 1, 12, 20));
        r.Add(ItemDropRule.Common(ItemID.Glass, 1, 30, 50));
        return r;
    }

    public static List<IItemDropRule> Almirante(bool bolsa = false)
    {
        var r = De(bolsa, 18, "D0309", "D0310", "D0311", "D0312");
        Mat(r, "D0409", bolsa);
        r.Add(ItemDropRule.Common(ItemID.Ectoplasm, 1, 12, 20));
        r.Add(ItemDropRule.Common(ItemID.GoldCoin, 1, 20, 36));
        r.Add(ItemDropRule.Common(ItemID.PirateMap, 3));
        return r;
    }

    // a Micélia chegou na V3, mas os itens dela vêm do catálogo da V4: até lá, cogumelos e o que o catálogo tiver
    public static List<IItemDropRule> Micelia(bool bolsa = false)
    {
        var r = SaqueCatalogo.Regras(Origem.RainhaMicelia, bolsa ? 1.6f : 1.4f, bolsa);
        r.Add(ItemDropRule.Common(ItemID.GlowingMushroom, 1, 30, 60));
        r.Add(ItemDropRule.Common(ItemID.MushroomGrassSeeds, 1, 3, 6));
        r.Add(ItemDropRule.Common(ItemID.SoulofLight, 1, 6, 12));
        r.Add(ItemDropRule.Common(ItemID.GoldCoin, 1, 8, 16));
        return r;
    }
}
