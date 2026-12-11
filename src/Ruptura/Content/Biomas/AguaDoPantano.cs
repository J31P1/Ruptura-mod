using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Biomas;

// A água do Pântano de Ferrugem é ácida e radioativa, e precisa parecer: dentro do bioma ela fica verde (a água verde
// do próprio jogo no lugar da azul), acende sozinha com uma luz que pulsa e solta fagulhas e esporos pela tona.
// Tudo só no cliente e só com o que já existe no jogo: troca de estilo de água, luz e poeira.
[Autoload(Side = ModSide.Client)]
public class AguaDoPantano : ModSystem
{
    const int EstiloVerde = 3;          // a água da selva
    const int MaxPontos = 180;

    // pontos de luz dentro da água perto da tela: (x, y, fundo) — fundo = 0 na tona, 1 nas camadas de baixo
    static readonly List<(int x, int y, int fundo)> pontos = new();
    static int relogio;
    static bool ativo;

    public override void Load()
    {
        try { On_Main.CalculateWaterStyle += Estilo; }
        catch (Exception e) { Mod.Logger.Warn("Água do Pântano (estilo): " + e.Message); }
    }

    static int Estilo(On_Main.orig_CalculateWaterStyle orig, bool ignorarFontes)
    {
        int s = orig(ignorarFontes);
        return ativo ? EstiloVerde : s;
    }

    public override void OnWorldUnload()
    {
        ativo = false;
        pontos.Clear();
    }

    public override void PostUpdateEverything()
    {
        if (Main.gameMenu || Main.dedServ) { ativo = false; return; }
        Player p = Main.LocalPlayer;
        ativo = p.active && p.InModBiome<PantanoDeFerrugem>();
        if (!ativo)
        {
            if (pontos.Count > 0) pontos.Clear();
            return;
        }
        try
        {
            if (--relogio <= 0) { relogio = 30; Procurar(); }
            float tempo = Main.GlobalTimeWrappedHourly;
            for (int i = 0; i < pontos.Count; i++)
            {
                var (x, y, fundo) = pontos[i];
                float pulso = 0.82f + 0.18f * MathF.Sin(tempo * 2.2f + x * 0.37f);
                if (fundo == 0)
                {
                    Lighting.AddLight(x, y, 0.22f * pulso, 0.80f * pulso, 0.10f * pulso);
                    if (Main.rand.NextBool(110))
                    {
                        // esporo que sobe devagar da tona
                        Dust d = Dust.NewDustPerfect(new Vector2(x * 16 + Main.rand.Next(16), y * 16 + 6), DustID.JungleSpore,
                            new Vector2(Main.rand.NextFloat(-0.25f, 0.25f), Main.rand.NextFloat(-0.9f, -0.35f)), 60, default, Main.rand.NextFloat(0.8f, 1.2f));
                        d.noGravity = true;
                    }
                    else if (Main.rand.NextBool(240))
                    {
                        // fagulha verde que estala
                        Dust d = Dust.NewDustPerfect(new Vector2(x * 16 + Main.rand.Next(16), y * 16 + 4), DustID.GreenFairy,
                            new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), Main.rand.NextFloat(-1.6f, -0.8f)), 0, default, Main.rand.NextFloat(0.7f, 1.0f));
                        d.noGravity = true;
                    }
                }
                else Lighting.AddLight(x, y, 0.10f * pulso, 0.42f * pulso, 0.05f * pulso);
            }
        }
        catch (Exception)
        {
            pontos.Clear();
        }
    }

    // acha a tona (e um ponto a cada 5 blocos de fundo) em uma coluna sim, outra não, na área da tela
    static void Procurar()
    {
        pontos.Clear();
        int x0 = Math.Max(5, (int)(Main.screenPosition.X / 16f) - 4), x1 = Math.Min(Main.maxTilesX - 6, (int)((Main.screenPosition.X + Main.screenWidth) / 16f) + 4);
        int y0 = Math.Max(5, (int)(Main.screenPosition.Y / 16f) - 4), y1 = Math.Min(Main.maxTilesY - 6, (int)((Main.screenPosition.Y + Main.screenHeight) / 16f) + 4);
        for (int x = x0; x <= x1 && pontos.Count < MaxPontos; x += 2)
        {
            int fundo = -1;     // -1 = fora da água
            for (int y = y0; y <= y1; y++)
            {
                Tile t = Main.tile[x, y];
                bool agua = t.LiquidAmount > 0 && t.LiquidType == LiquidID.Water && !(t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType]);
                if (!agua) { fundo = -1; continue; }
                fundo++;
                if (fundo == 0) pontos.Add((x, y, 0));
                else if (fundo % 5 == 0 && (x & 3) == 0) pontos.Add((x, y, 1));
            }
        }
    }
}
