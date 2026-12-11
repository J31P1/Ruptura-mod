using System;
using Ruptura.Common.Configs;
using Terraria;
using Terraria.ModLoader;

namespace Ruptura.Common.Systems;

// Mundos maiores que o Grande: quando o jogador escolhe Grande e a opção do mod pede Enorme (1,5x) ou Colossal (2x),
// as dimensões do mundo são trocadas antes de a geração alocar os blocos. O registro no log ajuda no teste de memória.
public class TamanhoDoMundoSystem : ModSystem
{
    public static (int x, int y) Dimensoes(TamanhoMundo t) => t switch
    {
        TamanhoMundo.Enorme => (12600, 3600),
        TamanhoMundo.Colossal => (16800, 4800),
        _ => (WorldGen.WorldSizeLargeX, WorldGen.WorldSizeLargeY)
    };

    public override void Load()
    {
        On_WorldGen.SetWorldSize += AoEscolherTamanho;
        On_WorldGen.clearWorld += AntesDeLimpar;
    }

    // 0.8.0: a escolha no menu de criação (Enorme/Colossal embaixo de Grande) vale mais que a opção da configuração
    private static TamanhoMundo Escolha => MenuMundoSystem.TamanhoExtra == 1 ? TamanhoMundo.Enorme : MenuMundoSystem.TamanhoExtra == 2 ? TamanhoMundo.Colossal
        : ModContent.GetInstance<RupturaConfig>()?.MundoGrande ?? TamanhoMundo.Grande;

    private static bool Aplicar(string onde)
    {
        var t = Escolha;
        if (t == TamanhoMundo.Grande) return false;
        if (Main.maxTilesX != WorldGen.WorldSizeLargeX || Main.maxTilesY != WorldGen.WorldSizeLargeY) return false;
        var (x, y) = Dimensoes(t);
        Main.maxTilesX = x;
        Main.maxTilesY = y;
        try { WorldGen.setWorldSize(); }
        catch (Exception e) { Ruptura.Instance.Logger.Warn("setWorldSize: " + e.Message); }
        Ruptura.Instance.Logger.Info($"Mundo {t} ({onde}): {x}x{y}");
        return true;
    }

    private static void AoEscolherTamanho(On_WorldGen.orig_SetWorldSize orig, int size)
    {
        orig(size);
        if (size == 2) Aplicar("SetWorldSize");
    }

    private static void AntesDeLimpar(On_WorldGen.orig_clearWorld orig)
    {
        if (WorldGen.generatingWorld) Aplicar("clearWorld");
        orig();
    }
}
