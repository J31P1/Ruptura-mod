using Ruptura.Content.Tiles.Ceu;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Items.Ceu;

// Itens que colocam os blocos e as peças das estruturas do céu.
public abstract class ItemDeBloco<T> : ModItem where T : ModTile
{
    protected virtual int Valor => Item.sellPrice(copper: 20);
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 100;
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<T>());
        Item.value = Valor;
    }
}

public class NuvemCosturadaItem : ItemDeBloco<NuvemCosturada> { public override string Texture => "Ruptura/Content/Items/Ceu/NuvemCosturada"; }
public class MarmoreCelesteItem : ItemDeBloco<MarmoreCeleste> { public override string Texture => "Ruptura/Content/Items/Ceu/MarmoreCeleste"; }
public class NuvemDoVeuItem : ItemDeBloco<NuvemDoVeu> { public override string Texture => "Ruptura/Content/Items/Ceu/NuvemDoVeu"; }
public class FioDouradoItem : ItemDeBloco<FioDourado>
{
    public override string Texture => "Ruptura/Content/Items/Ceu/FioDourado";
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 200;
}

public abstract class ItemDePeca<T> : ModItem where T : ModTile
{
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<T>());
        Item.width = 32; Item.height = 32;
        Item.maxStack = 99;
        Item.rare = ItemRarityID.Orange;
        Item.value = Item.sellPrice(gold: 1);
    }
}

public class ObservatorioItem : ItemDePeca<Observatorio> { public override string Texture => "Ruptura/Content/Items/Ceu/Observatorio"; }
public class GaiolaDeLuzItem : ItemDePeca<GaiolaDeLuz> { public override string Texture => "Ruptura/Content/Items/Ceu/GaiolaDeLuz"; }
public class TearSuspensoItem : ItemDePeca<TearSuspenso> { public override string Texture => "Ruptura/Content/Items/Ceu/TearSuspenso"; }
public class NinhoDoArautoItem : ItemDePeca<NinhoDoArauto> { public override string Texture => "Ruptura/Content/Items/Ceu/NinhoDoArauto"; }
public class EstandarteCosturadoItem : ItemDePeca<EstandarteCosturado> { public override string Texture => "Ruptura/Content/Items/Ceu/EstandarteCosturado"; }
