using Ruptura.Content.NPCs.Ferromandibula;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Items.Consumables;

// Invoca a Ferromandíbula. No teste, funciona em qualquer lugar e não é gasta.
public class IscaDeSucata : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        ItemID.Sets.SortingPriorityMiscImportants[Type] = 12;
    }

    public override void SetDefaults()
    {
        Item.width = 22;
        Item.height = 22;
        Item.rare = ItemRarityID.Blue;
        Item.useAnimation = Item.useTime = 30;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.consumable = false;
    }

    public override bool CanUseItem(Player player) => !NPC.AnyNPCs(ModContent.NPCType<Ferromandibula>());

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer)
        {
            SoundEngine.PlaySound(SoundID.Roar, player.position);
            int type = ModContent.NPCType<Ferromandibula>();
            if (Main.netMode != NetmodeID.MultiplayerClient)
                NPC.SpawnOnPlayer(player.whoAmI, type);
            else
                NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: player.whoAmI, number2: type);
        }
        return true;
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroups.IronBar, 3)
            .AddIngredient(ItemID.Gel, 5)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}
