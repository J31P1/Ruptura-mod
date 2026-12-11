using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Biomas;

// Blocos do Pântano de Ferrugem e do Geodo Uivante. Desenho igual ao dos blocos do céu (base de 32 px e bordas),
// texturas em Content/Biomas/Blocos (tools/biomas_assets.py).
public abstract class BlocoBioma : ModTile
{
    public override string Texture => "Ruptura/Content/Biomas/Blocos/" + Name;
    protected abstract Color CorNoMapa { get; }
    protected virtual int Poeira => DustID.Stone;

    // item que o bloco solta; 0 usa o item próprio (Nome + "Item")
    protected virtual int ItemSolto => ModContent.TryFind<ModItem>("Ruptura", Name + "Item", out var i) ? i.Type : 0;

    // A folha segue o formato do jogo base (tools/blocos_vanilla.py), então o jogo cuida dos recortes, cantos e junções.
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = true;
        Main.tileBlockLight[Type] = true;
        Main.tileMergeDirt[Type] = true;
        Main.tileMerge[Type][TileID.Stone] = true;
        Main.tileMerge[TileID.Stone][Type] = true;
        DustType = Poeira;
        AddMapEntry(CorNoMapa);
        try
        {
            int it = ItemSolto;
            if (it > 0)
                RegisterItemDrop(it);
        }
        catch (Exception) { }
    }

    public override void NumDust(int i, int j, bool fail, ref int num) => num = fail ? 1 : 3;
}

public abstract class MinerioBioma : BlocoBioma
{
    protected abstract Origem Origem { get; }
    protected abstract int Picareta { get; }
    protected override int ItemSolto => Registro.ItemDaOrigem(Origem, Tipo.Minerio);

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileSpelunker[Type] = true;
        Main.tileOreFinderPriority[Type] = (short)(300 + Picareta);
        Main.tileShine2[Type] = true;
        Main.tileShine[Type] = 900;
        MinPick = Picareta;
        MineResist = 2f;
        HitSound = SoundID.Tink;
    }
}

// ---------------------------------------------------------------- Pântano de Ferrugem
public class LamaEnferrujada : BlocoBioma
{
    protected override Color CorNoMapa => new(122, 84, 56);
    protected override int Poeira => DustID.Mud;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileMergeDirt[Type] = true;
        HitSound = SoundID.Dig;
    }
}

public class PedraAcida : BlocoBioma
{
    protected override Color CorNoMapa => new(92, 108, 70);
    protected override int Poeira => DustID.CursedTorch;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = SoundID.Tink;
        MineResist = 1.3f;
    }
}

public class ChapaEnferrujada : BlocoBioma
{
    protected override Color CorNoMapa => new(150, 88, 50);
    protected override int Poeira => DustID.Iron;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = SoundID.Tink;
        MineResist = 1.6f;
    }
}

public class MinerioFerrugita : MinerioBioma
{
    protected override Color CorNoMapa => new(214, 120, 60);
    protected override int Poeira => DustID.Iron;
    protected override Origem Origem => Origem.PantanoDeFerrugem;
    protected override int Picareta => 40;
}

// ---------------------------------------------------------------- Geodo Uivante
public class PedraDoGeodo : BlocoBioma
{
    protected override Color CorNoMapa => new(84, 70, 110);
    protected override int Poeira => DustID.Stone;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = SoundID.Tink;
        MineResist = 1.4f;
    }
}

public class VidroDoGeodo : BlocoBioma
{
    protected override Color CorNoMapa => new(170, 130, 240);
    protected override int Poeira => DustID.PurpleCrystalShard;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileBlockLight[Type] = false;
        Main.tileLighted[Type] = true;
        HitSound = SoundID.Item27;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.16f; g = 0.08f; b = 0.26f;
    }
}

public class NoduloDeGeodo : BlocoBioma
{
    protected override Color CorNoMapa => new(120, 96, 140);
    protected override int Poeira => DustID.Stone;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = SoundID.Tink;
        MineResist = 1.8f;
    }

    // às vezes o nódulo quebra mostrando uma ametista
    public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem)
    {
        if (!fail && !effectOnly && Main.netMode != NetmodeID.MultiplayerClient && Main.rand.NextBool(12))
            Item.NewItem(new Terraria.DataStructures.EntitySource_TileBreak(i, j), new Rectangle(i * 16, j * 16, 16, 16), ItemID.Amethyst);
    }
}

public class MinerioQuartzoVivo : MinerioBioma
{
    protected override Color CorNoMapa => new(255, 150, 230);
    protected override int Poeira => DustID.PinkCrystalShard;
    protected override Origem Origem => Origem.GeodoUivante;
    protected override int Picareta => 55;

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileLighted[Type] = true;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.3f; g = 0.12f; b = 0.3f;
    }
}

// ---------------------------------------------------------------- itens dos blocos (os minérios usam os itens do catálogo)
public abstract class ItemBlocoBioma : ModItem
{
    protected abstract int Bloco { get; }
    public override string Texture => "Ruptura/Content/Biomas/Blocos/" + Name.Replace("Item", "") + "_Item";

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 100;

    public override void SetDefaults()
    {
        Item.width = Item.height = 16;
        Item.maxStack = Item.CommonMaxStack;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTurn = true;
        Item.useAnimation = 15;
        Item.useTime = 10;
        Item.autoReuse = true;
        Item.consumable = true;
        Item.createTile = Bloco;
    }
}

public class LamaEnferrujadaItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<LamaEnferrujada>(); }
public class PedraAcidaItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<PedraAcida>(); }
public class ChapaEnferrujadaItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<ChapaEnferrujada>(); }
public class PedraDoGeodoItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<PedraDoGeodo>(); }
public class VidroDoGeodoItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<VidroDoGeodo>(); }
public class NoduloDeGeodoItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<NoduloDeGeodo>(); }

public static class BlocosBiomas
{
    // bloco que o minério do catálogo coloca
    public static int TileDoMinerio(Origem o) => o switch
    {
        Origem.PantanoDeFerrugem => ModContent.TileType<MinerioFerrugita>(),
        Origem.GeodoUivante => ModContent.TileType<MinerioQuartzoVivo>(),
        Origem.CicatrizCeleste => ModContent.TileType<MinerioCelestita>(),
        Origem.ForjaSemSol => ModContent.TileType<MinerioAcoSemSol>(),
        Origem.FlorestaPetrificada => ModContent.TileType<MinerioAmbarFossil>(),
        _ => MineriosChefes.Tile(o),
    };

    // poder de picareta que o veio do minério pede (0 = o minério não tem veio: só cai de inimigos)
    public static int PicaretaDoMinerio(Origem o) => o switch
    {
        Origem.PantanoDeFerrugem => 40,
        Origem.GeodoUivante => 55,
        Origem.CicatrizCeleste => 100,
        Origem.ForjaSemSol => 110,
        Origem.FlorestaPetrificada => 200,
        _ => MineriosChefes.Def(o)?.Picareta ?? 0,
    };
}
