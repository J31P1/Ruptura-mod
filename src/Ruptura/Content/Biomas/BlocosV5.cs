using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Biomas;

// Blocos do Tear Vazio. As folhas seguem o formato do jogo base (tools/biomas_v5_assets.py).
// O minério do bioma, o Fio do Véu, é um minério de chefe sem chefe (MineriosChefes): a geração do Tear o põe nas ilhas.

// O forro das ilhas: tecido roxo no lugar da terra.
public class TecidoDoTear : BlocoBioma
{
    protected override Color CorNoMapa => new(88, 42, 125);
    protected override int Poeira => DustID.PurpleTorch;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = SoundID.Dig;
        MineResist = 1.4f;
    }
}

// O miolo das ilhas: pedra do vazio. Só as picaretas de depois do Senhor da Lua passam por ela.
public class PedraDoTear : BlocoBioma
{
    protected override Color CorNoMapa => new(56, 44, 96);
    protected override int Poeira => DustID.Shadowflame;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = SoundID.Tink;
        MineResist = 2.6f;
        MinPick = 210;
    }
}

// Trama carmesim: os tapetes e cortinas das construções do Tear.
public class TramaCarmesim : BlocoBioma
{
    protected override Color CorNoMapa => new(105, 36, 94);
    protected override int Poeira => DustID.RedTorch;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileMergeDirt[Type] = false;
        HitSound = SoundID.Dig;
        MineResist = 1.4f;
    }
}

public class TijoloDePrata : BlocoBioma
{
    protected override Color CorNoMapa => new(146, 149, 159);
    protected override int Poeira => DustID.Silver;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileMergeDirt[Type] = false;
        HitSound = SoundID.Tink;
        MineResist = 2.6f;
        MinPick = 210;
    }
}

public class PorcelanaDoTear : BlocoBioma
{
    protected override Color CorNoMapa => new(190, 194, 211);
    protected override int Poeira => DustID.Platinum;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileMergeDirt[Type] = false;
        HitSound = SoundID.Shatter;
        MineResist = 2.2f;
        MinPick = 210;
    }
}

public class TecidoDoTearItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<TecidoDoTear>(); }
public class PedraDoTearItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<PedraDoTear>(); }
public class TramaCarmesimItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<TramaCarmesim>(); }
public class TijoloDePrataItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<TijoloDePrata>(); }
public class PorcelanaDoTearItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<PorcelanaDoTear>(); }

// Os blocos do Tear se juntam uns aos outros sem borda, como terra e pedra no jogo base.
public class JuncoesV5 : ModSystem
{
    public override void PostSetupContent()
    {
        var chao = new System.Collections.Generic.List<int>
        {
            ModContent.TileType<TecidoDoTear>(), ModContent.TileType<PedraDoTear>(), ModContent.TileType<TramaCarmesim>(),
            ModContent.TileType<TijoloDePrata>(), ModContent.TileType<PorcelanaDoTear>(),
        };
        int fio = MineriosChefes.Tile(Origem.TearVazio);
        if (fio > 0) chao.Add(fio);
        foreach (int a in chao)
            foreach (int b in chao)
                if (a != b) Main.tileMerge[a][b] = true;
    }
}
