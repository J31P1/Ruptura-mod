using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Biomas;

// Blocos da Floresta Petrificada. As folhas seguem o formato do jogo base (tools/biomas_v4_assets.py).

public class TerraPetrificada : BlocoBioma
{
    protected override Color CorNoMapa => new(68, 59, 55);
    protected override int Poeira => DustID.Stone;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = SoundID.Dig;
        MineResist = 1.2f;
    }
}

public class PedraPetrificada : BlocoBioma
{
    protected override Color CorNoMapa => new(84, 75, 66);
    protected override int Poeira => DustID.Stone;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = SoundID.Tink;
        MineResist = 1.8f;
        MinPick = 100;
    }
}

// A capa da superfície: pedra coberta de musgo, no lugar da grama.
public class MusgoPetrificado : BlocoBioma
{
    protected override Color CorNoMapa => new(61, 96, 71);
    protected override int Poeira => DustID.GreenMoss;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = SoundID.Dig;
        MineResist = 1.3f;
    }
}

public class TijoloRunico : BlocoBioma
{
    protected override Color CorNoMapa => new(105, 93, 80);
    protected override int Poeira => DustID.Stone;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileMergeDirt[Type] = false;
        HitSound = SoundID.Tink;
        MineResist = 2.2f;
        MinPick = 150;
    }
}

public class MinerioAmbarFossil : MinerioBioma
{
    protected override Color CorNoMapa => new(227, 146, 57);
    protected override int Poeira => DustID.GemAmber;
    protected override Origem Origem => Origem.FlorestaPetrificada;
    protected override int Picareta => 200;

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileLighted[Type] = true;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.42f; g = 0.25f; b = 0.05f;
    }
}

// Tronco e copa das árvores de pedra: blocos que não são sólidos, o jogador passa na frente como passa por uma árvore.
public abstract class ArvoreDePedra : BlocoBioma
{
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileSolid[Type] = false;
        Main.tileBlockLight[Type] = false;
        Main.tileMergeDirt[Type] = false;
        Main.tileMerge[Type][TileID.Stone] = false;
        Main.tileMerge[TileID.Stone][Type] = false;
        HitSound = SoundID.Tink;
        MineResist = 1.5f;
    }
}

public class TroncoPetrificado : ArvoreDePedra
{
    protected override Color CorNoMapa => new(100, 93, 92);
    protected override int Poeira => DustID.Stone;
}

public class CopaPetrificada : ArvoreDePedra
{
    protected override Color CorNoMapa => new(54, 85, 62);
    protected override int Poeira => DustID.GreenMoss;
}

public class TerraPetrificadaItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<TerraPetrificada>(); }
public class PedraPetrificadaItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<PedraPetrificada>(); }
public class MusgoPetrificadoItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<MusgoPetrificado>(); }
public class TijoloRunicoItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<TijoloRunico>(); }
public class TroncoPetrificadoItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<TroncoPetrificado>(); }
public class CopaPetrificadaItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<CopaPetrificada>(); }

// Os blocos da Floresta se juntam uns aos outros sem borda, como terra e pedra no jogo base.
public class JuncoesV4 : ModSystem
{
    public override void PostSetupContent()
    {
        int[] chao =
        {
            ModContent.TileType<TerraPetrificada>(), ModContent.TileType<PedraPetrificada>(), ModContent.TileType<MusgoPetrificado>(),
            ModContent.TileType<MinerioAmbarFossil>(), ModContent.TileType<TijoloRunico>(),
        };
        foreach (int a in chao)
            foreach (int b in chao)
                if (a != b) Main.tileMerge[a][b] = true;
        int tronco = ModContent.TileType<TroncoPetrificado>(), copa = ModContent.TileType<CopaPetrificada>();
        Main.tileMerge[tronco][copa] = true;
        Main.tileMerge[copa][tronco] = true;
    }
}
