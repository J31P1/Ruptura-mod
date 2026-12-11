using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Ruptura.Content.Tiles.Ceu;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Ruptura.Content.Tiles.Moveis;

// Blocos e móveis da V1, feitos a partir dos ícones do catálogo (tools/moveis_v1.py). Uma linha de DadosMoveis vira
// um bloco ou objeto de 2x2 e o item que o coloca. Luzes contam como tocha para casas; cadeira, mesa, forno e bigornas
// contam como o objeto do jogo base.
public enum TipoMovel { Bloco, Luz, LuzTeto, Enfeite, EnfeiteTeto, Forno, Bigorna, Cadeira, Mesa }

public sealed class DefMovel
{
    public readonly string Id;
    public readonly Origem Origem;
    public readonly TipoMovel Tipo;
    public readonly Color Mapa;
    public readonly Vector3 Luz;
    public readonly int Poeira;

    public DefMovel(string id, Origem origem, TipoMovel tipo, Color mapa, Vector3 luz, int poeira)
    {
        Id = id; Origem = origem; Tipo = tipo; Mapa = mapa; Luz = luz; Poeira = poeira;
    }

    public string Caminho => "Ruptura/Content/Tiles/Moveis/" + Id;
    public bool Ilumina => Luz != Vector3.Zero;
}

public static class RegistroMoveis
{
    public static void Carregar(Mod mod)
    {
        int n = 0;
        foreach (DefMovel d in DadosMoveis.Todos)
        {
            mod.AddContent(d.Tipo == TipoMovel.Bloco ? new BlocoMovel(d) : new ObjetoMovel(d));
            mod.AddContent(new ItemMovel(d));
            n++;
        }
        mod.Logger.Info($"Blocos e móveis: {n}");
    }

    public static int Tile(DefMovel d) => ModContent.TryFind<ModTile>("Ruptura", "T" + d.Id, out var t) ? t.Type : 0;
    public static int Item(string id) => ModContent.TryFind<ModItem>("Ruptura", id, out var i) ? i.Type : 0;

    // primeiro bloco da mesma origem (os móveis são feitos dele)
    public static int BlocoDaOrigem(Origem o)
    {
        foreach (DefMovel d in DadosMoveis.Todos)
            if (d.Origem == o && d.Tipo == TipoMovel.Bloco)
                return Item(d.Id);
        return 0;
    }
}

[Autoload(false)]
public class BlocoMovel : BlocoComBordas
{
    readonly DefMovel d;
    public BlocoMovel(DefMovel def) => d = def;

    public override string Name => "T" + d.Id;
    public override string Texture => d.Caminho;
    protected override Color CorNoMapa => d.Mapa;
    protected override int Poeira => d.Poeira;

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = d.Poeira is DustID.Mud or DustID.Grass ? SoundID.Dig : SoundID.Tink;
        MineResist = 1.2f;
        try { RegisterItemDrop(RegistroMoveis.Item(d.Id)); } catch (Exception) { }
    }
}

[Autoload(false)]
public class ObjetoMovel : ModTile
{
    readonly DefMovel d;
    public ObjetoMovel(DefMovel def) => d = def;

    public override string Name => "T" + d.Id;
    public override string Texture => d.Caminho;

    bool NoTeto => d.Tipo is TipoMovel.LuzTeto or TipoMovel.EnfeiteTeto;

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileLavaDeath[Type] = true;
        TileID.Sets.DisableSmartCursor[Type] = true;
        DustType = d.Poeira;
        if (d.Ilumina)
        {
            Main.tileLighted[Type] = true;
            TileID.Sets.RoomNeeds.CountsAsTorch[Type] = true;
        }
        switch (d.Tipo)
        {
            case TipoMovel.Cadeira:
                TileID.Sets.RoomNeeds.CountsAsChair[Type] = true;
                AdjTiles = new int[] { TileID.Chairs };
                break;
            case TipoMovel.Mesa:
                Main.tileTable[Type] = true;
                Main.tileSolidTop[Type] = true;
                TileID.Sets.RoomNeeds.CountsAsTable[Type] = true;
                AdjTiles = new int[] { TileID.Tables };
                break;
            case TipoMovel.Bigorna:
                Main.tileTable[Type] = true;
                AdjTiles = new int[] { TileID.Anvils };
                break;
            case TipoMovel.Forno:
                AdjTiles = new int[] { TileID.Furnaces };
                break;
        }

        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
        TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
        TileObjectData.newTile.CoordinateWidth = 16;
        TileObjectData.newTile.CoordinatePadding = 2;
        TileObjectData.newTile.LavaDeath = true;
        if (NoTeto)
        {
            TileObjectData.newTile.Origin = new Point16(1, 0);
            TileObjectData.newTile.AnchorTop = new AnchorData(AnchorType.SolidTile | AnchorType.SolidBottom, 2, 0);
            TileObjectData.newTile.AnchorBottom = AnchorData.Empty;
        }
        else
        {
            TileObjectData.newTile.Origin = new Point16(1, 1);
            TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.Table, 2, 0);
        }
        TileObjectData.addTile(Type);
        AddMapEntry(d.Mapa);
        try { RegisterItemDrop(RegistroMoveis.Item(d.Id)); } catch (Exception) { }
    }

    public override void NumDust(int i, int j, bool fail, ref int num) => num = fail ? 1 : 3;

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        if (!d.Ilumina)
            return;
        // brilho só na metade de cima do objeto (onde está a chama ou o cristal), com uma leve oscilação
        Tile t = Main.tile[i, j];
        float k = (NoTeto ? t.TileFrameY >= 18 : t.TileFrameY < 18) ? 0.9f : 0.45f;
        k *= 0.92f + 0.08f * (float)Math.Sin(Main.GameUpdateCount * 0.07f + i * 0.7f);
        r = d.Luz.X * k; g = d.Luz.Y * k; b = d.Luz.Z * k;
    }
}

[Autoload(false)]
public class ItemMovel : ModItem
{
    readonly DefMovel d;
    public ItemMovel(DefMovel def) => d = def;

    public override string Name => d.Id;
    public override string Texture => d.Caminho + "_Item";
    protected override bool CloneNewInstances => true;

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = d.Tipo == TipoMovel.Bloco ? 100 : 1;

    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(RegistroMoveis.Tile(d));
        if (d.Tipo == TipoMovel.Bloco)
        {
            Item.width = Item.height = 16;
            Item.maxStack = 9999;
            Item.value = Item.sellPrice(copper: 30);
        }
        else
        {
            Item.width = Item.height = 28;
            Item.maxStack = 99;
            Item.value = Item.sellPrice(silver: 30);
            Item.rare = ItemRarityID.Blue;
        }
    }

    public override void AddRecipes()
    {
        int material = Registro.ItemDaOrigem(d.Origem, Tipo.Material);
        int barra = Registro.ItemDaOrigem(d.Origem, Tipo.Barra);
        int bloco = RegistroMoveis.BlocoDaOrigem(d.Origem);
        Recipe r;
        switch (d.Tipo)
        {
            case TipoMovel.Bloco:
                r = CreateRecipe(10).AddIngredient(ItemID.StoneBlock, 10);
                if (material > 0) r.AddIngredient(material);
                r.AddTile(TileID.Furnaces).Register();
                return;
            case TipoMovel.Bigorna:
                r = CreateRecipe();
                if (barra > 0) r.AddIngredient(barra, 5); else r.AddRecipeGroup(RecipeGroups.IronBar, 5);
                r.AddTile(TileID.WorkBenches).Register();
                return;
            case TipoMovel.Forno:
                r = CreateRecipe().AddIngredient(bloco > 0 ? bloco : ItemID.StoneBlock, 20).AddIngredient(ItemID.Torch, 3);
                if (material > 0) r.AddIngredient(material, 2);
                r.AddTile(TileID.WorkBenches).Register();
                return;
            default:
                int qtd = d.Tipo switch { TipoMovel.Mesa => 8, TipoMovel.Cadeira => 4, _ => 6 };
                r = CreateRecipe().AddIngredient(bloco > 0 ? bloco : ItemID.StoneBlock, qtd);
                if (material > 0) r.AddIngredient(material);
                if (d.Ilumina) r.AddIngredient(ItemID.Torch);
                r.AddTile(TileID.WorkBenches).Register();
                return;
        }
    }
}
