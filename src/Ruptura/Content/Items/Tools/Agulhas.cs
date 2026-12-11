using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Modos;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Items.Tools;

// As duas agulhas dos modos. A Agulha Partida liga e desliga o Modo Ruptura (não se gasta). A Agulha do Juramento
// liga o Modo Impossível, só num mundo em que nenhum chefe caiu, e não tem volta. As duas pedem mundo Expert ou Mestre.
public abstract class AgulhaDeModo : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 28;
        Item.height = 28;
        Item.useTime = Item.useAnimation = 45;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.UseSound = SoundID.Item4;
        Item.maxStack = 1;
    }

    protected static void Dizer(string pt, string en, Color cor)
    {
        if (Main.netMode == NetmodeID.Server) Terraria.Chat.ChatHelper.BroadcastChatMessage(Terraria.Localization.NetworkText.FromLiteral(Modos.T(pt, en)), cor);
        else Main.NewText(Modos.T(pt, en), cor);
    }

    protected bool Pode(Player player)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            Dizer("Só o anfitrião do mundo pode trocar o modo.", "Only the world host can change the mode.", Color.Gray);
            return false;
        }
        if (!Modos.MundoServe)
        {
            Dizer("A agulha não pega neste mundo: os modos do Ruptura pedem um mundo Expert ou Mestre.", "The needle finds no thread here: Ruptura modes need an Expert or Master world.", Color.Gray);
            return false;
        }
        if (Modos.AlgumChefeVivo())
        {
            Dizer("Não com um chefe vivo.", "Not while a boss is alive.", Color.Gray);
            return false;
        }
        return true;
    }
}

public class AgulhaPartida : AgulhaDeModo
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.rare = ItemRarityID.Orange;
    }

    public override bool? UseItem(Player player)
    {
        if (!Pode(player)) return true;
        if (Modos.Modo == 2)
        {
            Dizer("O Juramento não se desfaz.", "The Oath cannot be undone.", new Color(200, 60, 60));
            return true;
        }
        if (Modos.Modo == 0)
        {
            Modos.Definir(1);
            Dizer("Modo Ruptura ligado. O Véu rasga mais um pouco.", "Ruptura Mode on. The Veil tears a little further.", new Color(255, 170, 80));
        }
        else
        {
            Modos.Definir(0);
            Dizer("Modo Ruptura desligado. Os pontos seguram de novo.", "Ruptura Mode off. The stitches hold again.", new Color(170, 200, 255));
        }
        return true;
    }

    public override void AddRecipes()
    {
        CreateRecipe().AddIngredient(ItemID.IronBar, 2).AddIngredient(ItemID.Cobweb, 10).AddTile(TileID.WorkBenches).Register();
        CreateRecipe().AddIngredient(ItemID.LeadBar, 2).AddIngredient(ItemID.Cobweb, 10).AddTile(TileID.WorkBenches).Register();
    }
}

public class AgulhaDoJuramento : AgulhaDeModo
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.rare = ItemRarityID.Red;
        Item.consumable = true;
    }

    public override bool CanUseItem(Player player) => Modos.Modo != 2;

    public override bool? UseItem(Player player)
    {
        if (!Pode(player)) return false;
        if (!Modos.MundoNovo)
        {
            Dizer("Tarde demais: o Juramento só vale num mundo em que nenhum chefe caiu.", "Too late: the Oath only holds in a world where no boss has fallen.", Color.Gray);
            return false;
        }
        Modos.Definir(2);
        Dizer("Modo Impossível. Você jurou, e o Véu ouviu. Não há volta.", "Impossible Mode. You swore, and the Veil heard. There is no way back.", new Color(220, 50, 50));
        SoundEngine.PlaySound(SoundID.Roar, player.Center);
        return true;
    }

    public override void AddRecipes()
    {
        CreateRecipe().AddIngredient<AgulhaPartida>().AddIngredient(ItemID.FallenStar, 3).AddIngredient(ItemID.LifeCrystal).AddTile(TileID.DemonAltar).Register();
    }
}
