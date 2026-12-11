using System;
using Terraria;
using Terraria.Map;
using Terraria.ModLoader;

namespace Ruptura.Common.Systems;

// 0.8.0: mapa dos mundos Enorme e Colossal. O mapa do celular guarda os blocos em pedaços dentro de uma área fixa, criada
// no tamanho do maior mundo do jogo base (8400 x 2400). Nos mundos maiores o que passava dessa área saía preto ou
// embaralhado. Aqui a área do mapa cresce para o tamanho do mundo antes de o mapa ser lido ou limpo.
[Autoload(Side = ModSide.Client)]
public class MapaGrandeSystem : ModSystem
{
    static bool avisou;

    public override void Load()
    {
        try
        {
            On_WorldMap.Allocate += AoAlocar;
            On_WorldMap.Load += AoCarregar;
            On_WorldMap.Clear += AoLimpar;
        }
        catch (Exception e) { Mod.Logger.Warn("Mapa grande: " + e.Message); }
    }

    static void AoAlocar(On_WorldMap.orig_Allocate orig, WorldMap self, int largura, int altura)
    {
        orig(self, Math.Max(largura, Main.maxTilesX), Math.Max(altura, Main.maxTilesY));
    }

    static void Garantir(WorldMap mapa, string onde)
    {
        if (Main.maxTilesX <= mapa.MaxWidth && Main.maxTilesY <= mapa.MaxHeight) return;
        int w0 = mapa.MaxWidth, h0 = mapa.MaxHeight;
        mapa.Allocate(Math.Max(Main.maxTilesX, w0), Math.Max(Main.maxTilesY, h0));
        if (!avisou)
        {
            avisou = true;
            Ruptura.Instance.Logger.Info($"Mapa ampliado ({onde}): {w0}x{h0} -> {mapa.MaxWidth}x{mapa.MaxHeight}; alvos {Main.mapTargetX}x{Main.mapTargetY}, textura {Main.textureMaxWidth}x{Main.textureMaxHeight}");
        }
    }

    static void AoCarregar(On_WorldMap.orig_Load orig, WorldMap self)
    {
        try { Garantir(self, "Load"); } catch (Exception e) { Ruptura.Instance.Logger.Warn("Mapa grande (Load): " + e.Message); }
        orig(self);
    }

    static void AoLimpar(On_WorldMap.orig_Clear orig, WorldMap self)
    {
        try { Garantir(self, "Clear"); } catch (Exception e) { Ruptura.Instance.Logger.Warn("Mapa grande (Clear): " + e.Message); }
        orig(self);
    }

    // os pedaços do mapa que o celular desenha também são contados por textura: se o mundo passa do que cabe, aumenta a conta
    public override void OnWorldLoad()
    {
        try
        {
            Garantir(Main.Map, "OnWorldLoad");
            int tx = Main.maxTilesX / Main.textureMaxWidth + 1, ty = Main.maxTilesY / Main.textureMaxHeight + 1;
            int cabeX = Main.instance.mapTarget.IsNull ? 0 : Main.instance.mapTarget.GetLength(0), cabeY = Main.instance.mapTarget.IsNull ? 0 : Main.instance.mapTarget.GetLength(1);
            if (tx > Main.mapTargetX && tx <= cabeX) Main.mapTargetX = tx;
            if (ty > Main.mapTargetY && ty <= cabeY) Main.mapTargetY = ty;
            if (tx > cabeX || ty > cabeY)
                Ruptura.Instance.Logger.Warn($"Mapa grande: precisa de {tx}x{ty} texturas e o jogo tem {cabeX}x{cabeY}");
        }
        catch (Exception e) { Ruptura.Instance.Logger.Warn("Mapa grande (mundo): " + e.Message); }
    }
}
