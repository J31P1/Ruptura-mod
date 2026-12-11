using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Items.Materials;

// Material que a Ferromandíbula deixa cair.
public class SucataViva : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 25;
    }

    public override void SetDefaults()
    {
        Item.width = 20;
        Item.height = 20;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver: 5);
    }
}
