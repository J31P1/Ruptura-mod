using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Ruptura.Content.Fendas;

// 0.8.0i: o altar dourado (desenho do João) é o ponto de ancoragem de cada dimensão, como o Suporte do Cristal de
// Etéria do jogo-base: um bloco que se coloca, se quebra e se fabrica. Cada mundo já nasce com um de cada num templo
// no céu (Content/Templos). Segurando a Fenda da mesma dimensão e tocando no altar, a Fenda pousa flutuando em cima
// dele. Os pontos antigos (Poço Afogado, Bigorna Rachada e Pedestal do Rasgo) continuam valendo nos mundos antigos.
public abstract class AltarDaFenda : ModTile
{
    public const int Largura = 6, Altura = 4;
    public abstract Destino Destino { get; }
    protected abstract Color Cor { get; }
    protected abstract int Poeira { get; }
    public abstract int ItemDoAltar { get; }
    public abstract int ItemDaFenda { get; }
    public abstract int TileDaFenda { get; }
    // cada altar tem a sua textura (AltarDoSonho.png, AltarDaForja.png, AltarDoTear.png): o mármore ganha a cor da dimensão

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileLavaDeath[Type] = false;
        Main.tileLighted[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x2);
        TileObjectData.newTile.Width = Largura;
        TileObjectData.newTile.Height = Altura;
        TileObjectData.newTile.Origin = new Point16(Largura / 2, Altura - 1);
        TileObjectData.newTile.CoordinateWidth = 16;
        TileObjectData.newTile.CoordinatePadding = 2;
        TileObjectData.newTile.CoordinateHeights = FendaBase.Alturas(Altura);
        TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide, Largura, 0);
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.addTile(Type);
        AddMapEntry(Cor, CreateMapEntryName());
        DustType = Poeira;
    }

    // o drop é feito à mão, uma vez só por altar
    public override bool CanDrop(int i, int j) => false;

    public override void KillMultiTile(int i, int j, int frameX, int frameY)
    {
        int idx = Item.NewItem(new EntitySource_TileBreak(i, j), new Rectangle(i * 16, j * 16, Largura * 16, Altura * 16), ItemDoAltar);
        if (Main.netMode == NetmodeID.Server && idx >= 0) NetMessage.SendData(MessageID.SyncItem, number: idx, number2: 1f);
    }

    public override bool CanExplode(int i, int j) => false;

    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        float p = 0.35f + 0.1f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 2f + i);
        r = Cor.R / 255f * p; g = Cor.G / 255f * p; b = Cor.B / 255f * p;
    }

    public override void NearbyEffects(int i, int j, bool closer)
    {
        if (Main.dedServ || !closer || !Main.rand.NextBool(14) || Main.tile[i, j].TileFrameY != 0) return;
        Dust d = Dust.NewDustDirect(new Vector2(i * 16, j * 16 - 6), 16, 8, Poeira, 0f, -1f, 100, default, 1f);
        d.noGravity = true;
    }

    public override void MouseOver(int i, int j)
    {
        Player p = Main.LocalPlayer;
        p.noThrow = 2;
        p.cursorItemIconEnabled = true;
        p.cursorItemIconID = ItemDaFenda;
    }

    // canto de cima à esquerda do altar que contém (i, j)
    public static Point16 Origem(int i, int j)
    {
        Tile t = Main.tile[i, j];
        return new Point16(i - t.TileFrameX % (Largura * 18) / 18, j - t.TileFrameY / 18);
    }

    // tocar no altar segurando a Fenda da mesma dimensão pousa a Fenda em cima dele
    public override bool RightClick(int i, int j)
    {
        Player p = Main.LocalPlayer;
        Point16 o = Origem(i, j);
        // a mesma ordem de ConsumeItem (do primeiro espaço ao último), para ler se a Fenda gasta já estava ativada
        int slot = -1;
        for (int s = 0; s < 58; s++)
            if (!p.inventory[s].IsAir && p.inventory[s].type == ItemDaFenda) { slot = s; break; }
        if (slot < 0)
        {
            Falar("AltarSemFenda" + Destino);
            return true;
        }
        int x0 = o.X, y0 = o.Y - FendaBase.Altura;
        if (!EspacoLivre(x0, y0))
        {
            Falar("AltarOcupado");
            return true;
        }
        bool ativada = p.inventory[slot].ModItem is FendaItemBase f && f.Ativada;
        if (!p.ConsumeItem(ItemDaFenda)) return true;
        FendaBase.ColocarSobre(TileDaFenda, x0, y0);
        if (ativada) FendasSystem.Abrir(new Point16(x0, y0));
        SoundEngine.PlaySound(SoundID.Item4, new Vector2(x0 * 16 + Largura * 8, y0 * 16 + 48));
        for (int n = 0; n < 30; n++)
        {
            Dust d = Dust.NewDustDirect(new Vector2(x0 * 16, y0 * 16), Largura * 16, FendaBase.Altura * 16, Poeira, 0f, -2f, 80, default, 1.3f);
            d.noGravity = true;
        }
        if (Main.netMode == NetmodeID.MultiplayerClient) NetMessage.SendTileSquare(-1, x0, y0, Largura, FendaBase.Altura);
        return true;
    }

    static bool EspacoLivre(int x0, int y0)
    {
        for (int x = x0; x < x0 + Largura; x++)
            for (int y = y0; y < y0 + FendaBase.Altura; y++)
            {
                if (!WorldGen.InWorld(x, y, 10)) return false;
                if (Main.tile[x, y].HasTile) return false;
            }
        return true;
    }

    void Falar(string chave) => Main.NewText(Language.GetTextValue("Mods.Ruptura.Efeitos." + chave), Cor.R, Cor.G, Cor.B);

    // põe o altar direto nos blocos (templos do céu); o chão embaixo vira o bloco pedido se não for firme
    public static void Colocar(int tipo, int x0, int y0, int chao)
    {
        for (int x = 0; x < Largura; x++)
        {
            for (int y = 0; y < Altura; y++)
            {
                Tile t = Main.tile[x0 + x, y0 + y];
                t.ClearTile();
                t.HasTile = true;
                t.TileType = (ushort)tipo;
                t.TileFrameX = (short)(x * 18);
                t.TileFrameY = (short)(y * 18);
                t.LiquidAmount = 0;
            }
            Tile baixo = Main.tile[x0 + x, y0 + Altura];
            if (!baixo.HasTile || !Main.tileSolid[baixo.TileType])
                baixo.ResetToType((ushort)chao);
        }
    }
}

public class AltarDoSonho : AltarDaFenda
{
    public override Destino Destino => Destino.Sonho;
    protected override Color Cor => new(120, 170, 255);
    protected override int Poeira => DustID.BlueTorch;
    public override int ItemDoAltar => ModContent.ItemType<AltarDoSonhoItem>();
    public override int ItemDaFenda => ModContent.ItemType<FendaDoSonhoItem>();
    public override int TileDaFenda => ModContent.TileType<FendaDoSonho>();
}

public class AltarDaForja : AltarDaFenda
{
    public override Destino Destino => Destino.Forja;
    protected override Color Cor => new(255, 140, 60);
    protected override int Poeira => DustID.Torch;
    public override int ItemDoAltar => ModContent.ItemType<AltarDaForjaItem>();
    public override int ItemDaFenda => ModContent.ItemType<FendaDaForjaItem>();
    public override int TileDaFenda => ModContent.TileType<FendaDaForja>();
}

public class AltarDoTear : AltarDaFenda
{
    public override Destino Destino => Destino.Tear;
    protected override Color Cor => new(255, 230, 160);
    protected override int Poeira => DustID.GoldFlame;
    public override int ItemDoAltar => ModContent.ItemType<AltarDoTearItem>();
    public override int ItemDaFenda => ModContent.ItemType<FendaDoTearItem>();
    public override int TileDaFenda => ModContent.TileType<FendaDoTear>();
}

// ---------------------------------------------------------------- itens dos altares (fabricáveis)
public abstract class AltarItemBase : ModItem
{
    protected abstract int Bloco { get; }
    protected abstract int Raridade { get; }

    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(Bloco);
        Item.width = 32;
        Item.height = 18;
        Item.maxStack = 9999;
        Item.rare = Raridade;
        Item.value = Item.sellPrice(gold: 1);
    }

    // ouro ou platina, conforme o mundo
    protected void Receitas(int extra, int qtdExtra, int gema, int estacao)
    {
        foreach (int barra in new[] { ItemID.GoldBar, ItemID.PlatinumBar })
            CreateRecipe()
                .AddIngredient(ItemID.MarbleBlock, 30)
                .AddIngredient(barra, 8)
                .AddIngredient(extra, qtdExtra)
                .AddIngredient(gema, 5)
                .AddTile(estacao)
                .Register();
    }
}

public class AltarDoSonhoItem : AltarItemBase
{
    protected override int Bloco => ModContent.TileType<AltarDoSonho>();
    protected override int Raridade => ItemRarityID.Blue;
    public override void AddRecipes() => Receitas(ItemID.Glass, 10, ItemID.Sapphire, TileID.Anvils);
}

public class AltarDaForjaItem : AltarItemBase
{
    protected override int Bloco => ModContent.TileType<AltarDaForja>();
    protected override int Raridade => ItemRarityID.LightRed;
    public override void AddRecipes() => Receitas(ItemID.HellstoneBar, 10, ItemID.Ruby, TileID.MythrilAnvil);
}

public class AltarDoTearItem : AltarItemBase
{
    protected override int Bloco => ModContent.TileType<AltarDoTear>();
    protected override int Raridade => ItemRarityID.Red;
    public override void AddRecipes() => Receitas(ItemID.LunarBar, 5, ItemID.Diamond, TileID.LunarCraftingStation);
}
