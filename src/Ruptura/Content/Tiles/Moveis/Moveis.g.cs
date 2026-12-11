// Gerado por tools/moveis_v1.py: não editar à mão.
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Terraria.ID;

namespace Ruptura.Content.Tiles.Moveis;

public static partial class DadosMoveis
{
    public static readonly DefMovel[] Todos =
    {
        new("I0109", Origem.CoroDeQuartzo, TipoMovel.Bloco, new Color(220, 120, 170), Vector3.Zero, DustID.PinkCrystalShard),
        new("I0227", Origem.Ferromandibula, TipoMovel.Bloco, new Color(120, 116, 112), Vector3.Zero, DustID.Iron),
        new("I0382", Origem.GeodoUivante, TipoMovel.Bloco, new Color(120, 112, 132), Vector3.Zero, DustID.Stone),
        new("I0384", Origem.GeodoUivante, TipoMovel.Bloco, new Color(170, 220, 240), Vector3.Zero, DustID.IceTorch),
        new("I0386", Origem.GeodoUivante, TipoMovel.Bloco, new Color(140, 80, 200), Vector3.Zero, DustID.PurpleCrystalShard),
        new("I0388", Origem.GeodoUivante, TipoMovel.Bloco, new Color(60, 40, 80), Vector3.Zero, DustID.PurpleCrystalShard),
        new("I0485", Origem.MaeDasMaresParadas, TipoMovel.Bloco, new Color(90, 200, 220), Vector3.Zero, DustID.IceTorch),
        new("I0487", Origem.MaeDasMaresParadas, TipoMovel.Bloco, new Color(70, 170, 200), Vector3.Zero, DustID.IceTorch),
        new("I0641", Origem.PantanoDeFerrugem, TipoMovel.Bloco, new Color(140, 90, 60), Vector3.Zero, DustID.Mud),
        new("I0643", Origem.PantanoDeFerrugem, TipoMovel.Bloco, new Color(110, 90, 60), Vector3.Zero, DustID.Iron),
        new("I0788", Origem.SonhoAfogado, TipoMovel.Bloco, new Color(50, 90, 130), Vector3.Zero, DustID.BlueTorch),
        new("I0790", Origem.SonhoAfogado, TipoMovel.Bloco, new Color(210, 220, 230), Vector3.Zero, DustID.Marble),
        new("I0112", Origem.CoroDeQuartzo, TipoMovel.Luz, new Color(230, 130, 190), new Vector3(0.9f, 0.5f, 0.8f), DustID.PinkTorch),
        new("I0113", Origem.CoroDeQuartzo, TipoMovel.LuzTeto, new Color(230, 130, 190), new Vector3(0.9f, 0.5f, 0.8f), DustID.PinkTorch),
        new("I0114", Origem.CoroDeQuartzo, TipoMovel.Luz, new Color(230, 130, 190), new Vector3(0.9f, 0.5f, 0.8f), DustID.PinkTorch),
        new("I0385", Origem.GeodoUivante, TipoMovel.LuzTeto, new Color(160, 100, 230), new Vector3(0.6f, 0.4f, 1.0f), DustID.PurpleTorch),
        new("I0387", Origem.GeodoUivante, TipoMovel.Luz, new Color(160, 100, 230), new Vector3(0.6f, 0.4f, 1.0f), DustID.PurpleTorch),
        new("I0488", Origem.MaeDasMaresParadas, TipoMovel.Luz, new Color(110, 220, 230), new Vector3(0.4f, 0.9f, 1.0f), DustID.IceTorch),
        new("I0489", Origem.MaeDasMaresParadas, TipoMovel.Luz, new Color(110, 220, 230), new Vector3(0.4f, 0.9f, 1.0f), DustID.IceTorch),
        new("I0792", Origem.SonhoAfogado, TipoMovel.Luz, new Color(90, 130, 200), new Vector3(0.4f, 0.6f, 1.0f), DustID.BlueTorch),
        new("I0794", Origem.SonhoAfogado, TipoMovel.Luz, new Color(90, 130, 200), new Vector3(0.4f, 0.6f, 1.0f), DustID.BlueTorch),
        new("I0110", Origem.CoroDeQuartzo, TipoMovel.Enfeite, new Color(220, 140, 180), Vector3.Zero, DustID.PinkCrystalShard),
        new("I0111", Origem.CoroDeQuartzo, TipoMovel.Enfeite, new Color(220, 140, 180), Vector3.Zero, DustID.PinkCrystalShard),
        new("I0228", Origem.Ferromandibula, TipoMovel.Enfeite, new Color(100, 90, 80), Vector3.Zero, DustID.Iron),
        new("I0229", Origem.Ferromandibula, TipoMovel.Enfeite, new Color(110, 90, 80), Vector3.Zero, DustID.Iron),
        new("I0230", Origem.Ferromandibula, TipoMovel.Enfeite, new Color(120, 90, 60), Vector3.Zero, DustID.Iron),
        new("I0389", Origem.GeodoUivante, TipoMovel.Enfeite, new Color(180, 200, 220), Vector3.Zero, DustID.Stone),
        new("I0490", Origem.MaeDasMaresParadas, TipoMovel.Enfeite, new Color(120, 210, 220), Vector3.Zero, DustID.IceTorch),
        new("I0642", Origem.PantanoDeFerrugem, TipoMovel.Enfeite, new Color(110, 90, 70), Vector3.Zero, DustID.Iron),
        new("I0644", Origem.PantanoDeFerrugem, TipoMovel.Enfeite, new Color(130, 90, 60), Vector3.Zero, DustID.Iron),
        new("I0645", Origem.PantanoDeFerrugem, TipoMovel.Enfeite, new Color(110, 120, 60), Vector3.Zero, DustID.Grass),
        new("I0793", Origem.SonhoAfogado, TipoMovel.EnfeiteTeto, new Color(90, 150, 220), Vector3.Zero, DustID.BlueTorch),
        new("I0795", Origem.SonhoAfogado, TipoMovel.Enfeite, new Color(130, 200, 230), Vector3.Zero, DustID.BlueTorch),
        new("I0391", Origem.GeodoUivante, TipoMovel.Forno, new Color(120, 110, 130), new Vector3(1.0f, 0.6f, 0.3f), DustID.Stone),
        new("I0646", Origem.PantanoDeFerrugem, TipoMovel.Bigorna, new Color(90, 80, 80), Vector3.Zero, DustID.Iron),
        new("I0647", Origem.PantanoDeFerrugem, TipoMovel.Bigorna, new Color(90, 80, 80), Vector3.Zero, DustID.Iron),
        new("I0789", Origem.SonhoAfogado, TipoMovel.Cadeira, new Color(80, 160, 200), Vector3.Zero, DustID.BlueTorch),
        new("I0791", Origem.SonhoAfogado, TipoMovel.Mesa, new Color(80, 160, 200), Vector3.Zero, DustID.BlueTorch),
    };
}
