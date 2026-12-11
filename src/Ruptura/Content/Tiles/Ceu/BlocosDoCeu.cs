using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Tiles.Ceu;

// Bloco do mod desenhado sem folha de recortes: textura-base de 32 px repetida no mundo e uma borda
// escura nos lados sem vizinho (tools/bordas.py). Blocos inclinados ou meio-blocos usam a folha provisória.
public abstract class BlocoComBordas : ModTile
{
    protected abstract Color CorNoMapa { get; }
    protected virtual int Poeira => DustID.Cloud;

    private Asset<Texture2D> _base, _bordas;

    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = true;
        Main.tileBlockLight[Type] = true;
        Main.tileMergeDirt[Type] = false;
        DustType = Poeira;
        AddMapEntry(CorNoMapa);
    }

    private bool Liga(int i, int j)
    {
        if (!WorldGen.InWorld(i, j)) return true;
        Tile t = Main.tile[i, j];
        return t.HasTile && (t.TileType == Type || (Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType]));
    }

    public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
    {
        Tile tile = Main.tile[i, j];
        if (tile.Slope != SlopeType.Solid || tile.IsHalfBlock) return true;
        _base ??= ModContent.Request<Texture2D>(Texture + "_base");
        _bordas ??= ModContent.Request<Texture2D>(Texture + "_bordas");
        Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
        Vector2 pos = new Vector2(i * 16, j * 16) - Main.screenPosition + zero;
        Color luz = Lighting.GetColor(i, j);
        spriteBatch.Draw(_base.Value, pos, new Rectangle((i & 1) * 16, (j & 1) * 16, 16, 16), luz);
        if (!Liga(i, j - 1)) spriteBatch.Draw(_bordas.Value, pos, new Rectangle(0, 0, 16, 16), luz);
        if (!Liga(i, j + 1)) spriteBatch.Draw(_bordas.Value, pos, new Rectangle(16, 0, 16, 16), luz);
        if (!Liga(i - 1, j)) spriteBatch.Draw(_bordas.Value, pos, new Rectangle(32, 0, 16, 16), luz);
        if (!Liga(i + 1, j)) spriteBatch.Draw(_bordas.Value, pos, new Rectangle(48, 0, 16, 16), luz);
        return false;
    }
}

public class NuvemCosturada : BlocoComBordas
{
    protected override Color CorNoMapa => new(214, 222, 230);
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileBlockLight[Type] = false;
        HitSound = SoundID.Dig;
    }
}

public class MarmoreCeleste : BlocoComBordas
{
    protected override Color CorNoMapa => new(170, 196, 218);
    protected override int Poeira => DustID.Marble;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = SoundID.Tink;
        MineResist = 1.5f;
    }
}

public class NuvemDoVeu : BlocoComBordas
{
    protected override Color CorNoMapa => new(200, 206, 196);
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileBlockLight[Type] = false;
        HitSound = SoundID.Dig;
    }
}

// Fio dourado esticado entre ilhas: plataforma (as Pontes de Fio).
public class FioDourado : ModTile
{
    public override void SetStaticDefaults()
    {
        Main.tileLighted[Type] = true;
        Main.tileFrameImportant[Type] = true;
        Main.tileSolidTop[Type] = true;
        Main.tileSolid[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileTable[Type] = true;
        Main.tileLavaDeath[Type] = false;
        TileID.Sets.Platforms[Type] = true;
        TileID.Sets.DisableSmartCursor[Type] = true;
        AdjTiles = new int[] { TileID.Platforms };
        DustType = DustID.GoldCoin;
        AddMapEntry(new Color(230, 190, 90));
        Terraria.ObjectData.TileObjectData.newTile.CoordinateHeights = new[] { 16 };
        Terraria.ObjectData.TileObjectData.newTile.CoordinateWidth = 16;
        Terraria.ObjectData.TileObjectData.newTile.CoordinatePadding = 2;
        Terraria.ObjectData.TileObjectData.newTile.StyleHorizontal = true;
        Terraria.ObjectData.TileObjectData.newTile.StyleMultiplier = 27;
        Terraria.ObjectData.TileObjectData.newTile.StyleWrapLimit = 27;
        Terraria.ObjectData.TileObjectData.newTile.UsesCustomCanPlace = false;
        Terraria.ObjectData.TileObjectData.newTile.LavaDeath = false;
        Terraria.ObjectData.TileObjectData.addTile(Type);
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.22f; g = 0.17f; b = 0.06f;
    }
}
