using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Ruptura.Common.Historia;
using Ruptura.Common.UI;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Ruptura.Content.Items.Cadernos;

// Cadernos do Oren, o Remendeiro. Usar abre a tela de leitura; o último lido fica guardado no jogador
// para o Guia comentar. O ícone muda de cor por era da história.
public abstract class LivroBase : ModItem
{
    public abstract int Numero { get; }   // 1 a 20

    public override string Texture => "Ruptura/Content/Items/Livros/LivroEra" + ((Numero - 1) / 4 + 1);

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

    public override void SetDefaults()
    {
        Item.width = 24;
        Item.height = 30;
        Item.maxStack = 1;
        Item.rare = Numero >= 17 ? ItemRarityID.Yellow : Numero >= 12 ? ItemRarityID.Pink : Numero >= 6 ? ItemRarityID.Orange : ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver: 20);
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 20;
    }

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer)
        {
            LeituraUI.Abrir(Numero - 1);
            Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuOpen);
            player.GetModPlayer<LeitorPlayer>().Leu(Numero);
        }
        return true;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        tooltips.Add(new TooltipLine(Mod, "Titulo", "[c/FFD778:Caderno " + Numero + " de " + Livros.Total + ": " + Livros.Titulos[Numero - 1] + "]"));
        tooltips.Add(new TooltipLine(Mod, "Ler", "Use para ler"));
    }
}

public class Livro01 : LivroBase { public override int Numero => 1; }
public class Livro02 : LivroBase { public override int Numero => 2; }
public class Livro03 : LivroBase { public override int Numero => 3; }
public class Livro04 : LivroBase { public override int Numero => 4; }
public class Livro05 : LivroBase { public override int Numero => 5; }
public class Livro06 : LivroBase { public override int Numero => 6; }
public class Livro07 : LivroBase { public override int Numero => 7; }
public class Livro08 : LivroBase { public override int Numero => 8; }
public class Livro09 : LivroBase { public override int Numero => 9; }
public class Livro10 : LivroBase { public override int Numero => 10; }
public class Livro11 : LivroBase { public override int Numero => 11; }
public class Livro12 : LivroBase { public override int Numero => 12; }
public class Livro13 : LivroBase { public override int Numero => 13; }
public class Livro14 : LivroBase { public override int Numero => 14; }
public class Livro15 : LivroBase { public override int Numero => 15; }
public class Livro16 : LivroBase { public override int Numero => 16; }
public class Livro17 : LivroBase { public override int Numero => 17; }
public class Livro18 : LivroBase { public override int Numero => 18; }
public class Livro19 : LivroBase { public override int Numero => 19; }
public class Livro20 : LivroBase { public override int Numero => 20; }

public static class LivrosTipo
{
    // tipo do item pelo número do caderno (1 a 20)
    public static int De(int n) => n switch
    {
        1 => ModContent.ItemType<Livro01>(), 2 => ModContent.ItemType<Livro02>(), 3 => ModContent.ItemType<Livro03>(),
        4 => ModContent.ItemType<Livro04>(), 5 => ModContent.ItemType<Livro05>(), 6 => ModContent.ItemType<Livro06>(),
        7 => ModContent.ItemType<Livro07>(), 8 => ModContent.ItemType<Livro08>(), 9 => ModContent.ItemType<Livro09>(),
        10 => ModContent.ItemType<Livro10>(), 11 => ModContent.ItemType<Livro11>(), 12 => ModContent.ItemType<Livro12>(),
        13 => ModContent.ItemType<Livro13>(), 14 => ModContent.ItemType<Livro14>(), 15 => ModContent.ItemType<Livro15>(),
        16 => ModContent.ItemType<Livro16>(), 17 => ModContent.ItemType<Livro17>(), 18 => ModContent.ItemType<Livro18>(),
        19 => ModContent.ItemType<Livro19>(), _ => ModContent.ItemType<Livro20>(),
    };
}

// Quais cadernos o jogador já leu e qual foi o último: o Guia comenta o último e aponta o próximo.
public class LeitorPlayer : ModPlayer
{
    public int Ultimo;          // 0 = nenhum
    public int Lidos;           // bits 0..19

    public void Leu(int n)
    {
        Ultimo = n;
        Lidos |= 1 << (n - 1);
    }

    public bool JaLeu(int n) => (Lidos & (1 << (n - 1))) != 0;

    public int Quantos()
    {
        int c = 0;
        for (int i = 0; i < Livros.Total; i++) if ((Lidos & (1 << i)) != 0) c++;
        return c;
    }

    public override void SaveData(TagCompound tag)
    {
        if (Ultimo > 0) tag["ultimoLivro"] = Ultimo;
        if (Lidos != 0) tag["livrosLidos"] = Lidos;
    }

    public override void LoadData(TagCompound tag)
    {
        Ultimo = tag.ContainsKey("ultimoLivro") ? tag.GetInt("ultimoLivro") : 0;
        Lidos = tag.ContainsKey("livrosLidos") ? tag.GetInt("livrosLidos") : 0;
    }
}
