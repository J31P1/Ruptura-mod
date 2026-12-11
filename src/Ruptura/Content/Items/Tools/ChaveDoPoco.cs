using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Ruptura.Content.Items.Tools;

// Abre a Fenda do Sonho (perto do Poço Afogado) e traz de volta do Sonho Afogado. No multiplayer, só o anfitrião pode iniciar a viagem.
public class ChaveDoPoco : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 22;
        Item.height = 30;
        Item.useTime = Item.useAnimation = 30;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.rare = ItemRarityID.Blue;
        Item.UseSound = SoundID.Item6;
    }

    public override bool CanUseItem(Player player) => !SubworldLoader.Traveling;

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer)
        {
            // 0.8.0: a chave agora abre a Fenda do Sonho; usada direto, só traz de volta do Sonho
            if (SubworldLoader.IsActive<SonhoAfogado>()) SubworldLoader.Exit();
            // 0.8.0g: perto de uma Fenda, usar a chave abre ou entra nela (no celular o toque usa o item)
            else if (!global::Ruptura.Content.Fendas.FendaBase.UsarPerto(player))
                Main.NewText(Language.GetTextValue("Mods.Ruptura.Efeitos.ChavePocoDica"), 120, 170, 255);
        }
        return true;
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient(ItemID.StoneBlock, 10)
            .AddIngredient(ItemID.Bottle)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}
