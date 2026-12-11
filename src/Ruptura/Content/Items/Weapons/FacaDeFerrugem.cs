using Microsoft.Xna.Framework;
using Ruptura.Common.Classes;
using Ruptura.Common.Players;
using Ruptura.Content.Items.Materials;
using Ruptura.Content.Projectiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Items.Weapons;

// Primeira arma de Ladino. Golpe de Ímpeto: três facas em leque que ricocheteiam.
public class FacaDeFerrugem : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 24;
        Item.height = 24;
        Item.damage = 14;
        Item.DamageType = ModContent.GetInstance<LadinoDamageClass>();
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTime = Item.useAnimation = 18;
        Item.noMelee = true;
        Item.noUseGraphic = true;
        Item.autoReuse = true;
        Item.knockBack = 2.5f;
        Item.UseSound = SoundID.Item1;
        Item.shoot = ModContent.ProjectileType<FacaDeFerrugemProj>();
        Item.shootSpeed = 13f;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(silver: 40);
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.GetModPlayer<ImpetoPlayer>().ConsumirGolpe())
        {
            for (int i = -1; i <= 1; i++)
                Projectile.NewProjectile(source, position, velocity.RotatedBy(MathHelper.ToRadians(12 * i)), type, (int)(damage * 1.6f), knockback, player.whoAmI, ai0: 1f);
            return false;
        }
        return true;
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<SucataViva>(6)
            .AddRecipeGroup(RecipeGroups.IronBar, 4)
            .AddTile(TileID.Anvils)
            .Register();
    }
}
