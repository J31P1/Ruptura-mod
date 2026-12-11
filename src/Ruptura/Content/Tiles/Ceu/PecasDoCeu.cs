using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Ruptura.Content.Tiles.Ceu;

// Peças das estruturas do céu: objetos de 8x8 blocos (arte de 64 px desenhada a 2x).
public abstract class PecaDoCeu : ModTile
{
    public const int Lado = 8;
    protected virtual bool Pendurada => false;
    protected abstract Color CorNoMapa { get; }

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileLavaDeath[Type] = false;
        TileID.Sets.DisableSmartCursor[Type] = true;
        TileObjectData.newTile.Width = Lado;
        TileObjectData.newTile.Height = Lado;
        TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16, 16, 16, 16, 16, 16 };
        TileObjectData.newTile.CoordinateWidth = 16;
        TileObjectData.newTile.CoordinatePadding = 2;
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.newTile.UsesCustomCanPlace = true;
        if (Pendurada)
        {
            TileObjectData.newTile.Origin = new Point16(Lado / 2, 0);
            TileObjectData.newTile.AnchorTop = new AnchorData(AnchorType.SolidTile | AnchorType.SolidBottom, Lado, 0);
            TileObjectData.newTile.AnchorBottom = AnchorData.Empty;
        }
        else
        {
            TileObjectData.newTile.Origin = new Point16(Lado / 2, Lado - 1);
            TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.Table, Lado, 0);
        }
        Configurar();
        TileObjectData.addTile(Type);
        AddMapEntry(CorNoMapa, CreateMapEntryName());
    }

    protected virtual void Configurar() { }

    // Coloca a peça bloco a bloco, sem conferir apoio (usado na geração do mundo). (x, y) é o canto de cima à esquerda.
    public static void ColocarDireto(int tipo, int x, int y)
    {
        for (int cx = 0; cx < Lado; cx++)
            for (int cy = 0; cy < Lado; cy++)
            {
                if (!WorldGen.InWorld(x + cx, y + cy, 2)) continue;
                ref Tile t = ref Main.tile[x + cx, y + cy];
                t.ClearTile();
                t.HasTile = true;
                t.TileType = (ushort)tipo;
                t.TileFrameX = (short)(cx * 18);
                t.TileFrameY = (short)(cy * 18);
            }
    }
}

public class Observatorio : PecaDoCeu
{
    protected override Color CorNoMapa => new(200, 170, 110);
}

public class GaiolaDeLuz : PecaDoCeu
{
    protected override bool Pendurada => true;
    protected override Color CorNoMapa => new(250, 240, 170);
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileLighted[Type] = true;
    }
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.55f; g = 0.5f; b = 0.25f;
    }
}

public class TearSuspenso : PecaDoCeu
{
    protected override Color CorNoMapa => new(230, 180, 70);
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileLighted[Type] = true;
        // Mesa de criação: as receitas de fios e asas do mod pedem o Tear Suspenso por perto.
        AdjTiles = new int[] { TileID.Loom, TileID.SkyMill };
    }
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.3f; g = 0.22f; b = 0.08f;
    }
}

public class NinhoDoArauto : PecaDoCeu
{
    protected override Color CorNoMapa => new(140, 200, 240);
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileLighted[Type] = true;
    }
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.2f; g = 0.35f; b = 0.55f;
    }
}

public class EstandarteCosturado : PecaDoCeu
{
    protected override Color CorNoMapa => new(90, 70, 140);
}
