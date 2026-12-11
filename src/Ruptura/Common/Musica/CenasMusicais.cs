using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.ModLoader;

namespace Ruptura.Common.Musica;

// Música das dimensões. Biomas, eventos e modos entram aqui quando forem integrados.
public class CenaSonhoAfogado : ModSceneEffect
{
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;

    public override int Music => Trilha.Slot("dim_sonho");

    public override bool IsSceneEffectActive(Player player) => SubworldLoader.IsActive<SonhoAfogado>() && Trilha.Ativa;
}

// 0.8.0m: as faixas do Modo Ruptura e do Modo Impossível tomam o lugar do tema da superfície (a floresta de dia e de
// noite) nos mundos desses modos. Só ali: biomas do jogo, subsolo, eventos, invasões e chefes continuam com a música
// deles, e os biomas e chefes do Ruptura têm prioridade maior que esta.
public abstract class CenaModo : ModSceneEffect
{
    protected abstract int Modo { get; }
    protected abstract string Faixa { get; }

    public override SceneEffectPriority Priority => SceneEffectPriority.Environment;

    public override int Music => Trilha.Slot(Faixa);

    static bool NaDimensao()
    {
        try
        {
            return SubworldLoader.IsActive<SonhoAfogado>() || SubworldLoader.IsActive<ForjaSemSol>()
                || SubworldLoader.IsActive<TearDimensao>();
        }
        catch (System.Exception) { return false; }
    }

    public override bool IsSceneEffectActive(Player player)
    {
        if (global::Ruptura.Common.Systems.RupturaWorldSystem.ModoDificuldade != Modo || !Trilha.Ativa)
            return false;
        if (NaDimensao())
            return false;
        if (!player.ZoneOverworldHeight || player.ZoneJungle || player.ZoneSnow || player.ZoneDesert || player.ZoneCorrupt
            || player.ZoneCrimson || player.ZoneHallow || player.ZoneBeach || player.ZoneDungeon || player.ZoneMeteor
            || player.ZoneGlowshroom || player.ZoneGraveyard || player.ZoneTowerSolar || player.ZoneTowerVortex
            || player.ZoneTowerNebula || player.ZoneTowerStardust)
            return false;
        if (Main.invasionType != 0 || Main.bloodMoon || Main.eclipse || Main.pumpkinMoon || Main.snowMoon || Main.slimeRain)
            return false;
        for (int i = 0; i < Main.maxNPCs; i++)
            if (Main.npc[i].active && Main.npc[i].boss)
                return false;
        return true;
    }
}

public class CenaModoRuptura : CenaModo
{
    protected override int Modo => 1;
    protected override string Faixa => "modo_ruptura";
}

public class CenaModoImpossivel : CenaModo
{
    protected override int Modo => 2;
    protected override string Faixa => "modo_impossivel";
}
