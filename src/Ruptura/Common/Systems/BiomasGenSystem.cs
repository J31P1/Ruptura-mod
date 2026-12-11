using System;
using System.Collections.Generic;
using Ruptura.Content.Biomas;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace Ruptura.Common.Systems;

// Geração do Pântano de Ferrugem (superfície, perto de um dos oceanos) e do Geodo Uivante (bolsões ocos no subterrâneo).
// As funções públicas também servem ao comando "/ruptura gerar" em mundos já criados.
public class BiomasGenSystem : ModSystem
{
    private static readonly int[] Geodos = { 4, 6, 8, 11, 14 };

    public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
    {
        int i = tasks.FindIndex(p => p.Name == "Final Cleanup");
        if (i < 0) i = tasks.Count;
        tasks.Insert(i, new PassLegacy("Ruptura: Pântano de Ferrugem e Geodo Uivante", Gerar, 30f));
    }

    private static void Gerar(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Enferrujando o pântano e abrindo geodos";
        try
        {
            var rng = WorldGen.genRand;
            bool esquerda = rng.NextBool();
            int w = Math.Max(180, (int)(Main.maxTilesX * 0.045));
            int cx = esquerda ? 300 + w / 2 : Main.maxTilesX - 300 - w / 2;
            GerarPantano(cx, w);
            progress.Set(0.5f);
            int k = EstruturasDoCeuSystem.IndiceDoTamanho(), feitos = 0;
            for (int tent = 0; tent < 400 && feitos < Geodos[k]; tent++)
            {
                int x = rng.Next(250, Main.maxTilesX - 250);
                int y0 = (int)Main.rockLayer + 40;
                int y1 = (int)(Main.rockLayer + (Main.maxTilesY - 220 - Main.rockLayer) * 0.55);
                if (y1 <= y0 || Math.Abs(x - Main.spawnTileX) < 150) continue;
                int gy = rng.Next(y0, y1);
                if (GerarGeodo(x, gy, false))
                {
                    feitos++;
                    if (feitos == 1) global::Ruptura.Common.Historia.EstruturasHistoria.CapelaDoCoro(x, gy);   // capela do Coro (caderno 5)
                }
                progress.Set(0.5f + 0.5f * feitos / Geodos[k]);
            }
            Ruptura.Instance.Logger.Info($"Biomas: pântano em x={cx} ({w} de largura), {feitos} geodos");
        }
        catch (Exception e) { Ruptura.Instance.Logger.Error("Biomas: " + e); }
    }

    static bool Natural(ushort t) =>
        t == TileID.Dirt || t == TileID.Grass || t == TileID.Stone || t == TileID.Mud || t == TileID.JungleGrass || t == TileID.ClayBlock
        || t == TileID.Sand || t == TileID.HardenedSand || t == TileID.Sandstone || t == TileID.Silt || t == TileID.Slush
        || t == TileID.CorruptGrass || t == TileID.CrimsonGrass || t == TileID.Ebonstone || t == TileID.Crimstone
        || t == TileID.SnowBlock || t == TileID.IceBlock || t == TileID.MushroomGrass || t == TileID.Copper || t == TileID.Tin
        || t == TileID.Iron || t == TileID.Lead;

    static bool Enfeite(ushort t) =>
        t == TileID.Trees || t == TileID.Plants || t == TileID.Plants2 || t == TileID.Vines || t == TileID.Sunflower
        || t == TileID.SmallPiles || t == TileID.LargePiles || t == TileID.LargePiles2 || t == TileID.CorruptPlants
        || t == TileID.CrimsonPlants || t == TileID.JunglePlants || t == TileID.JunglePlants2 || t == TileID.Pots;

    static void Por(int x, int y, int tipo)
    {
        Tile t = Main.tile[x, y];
        t.HasTile = true;
        t.TileType = (ushort)tipo;
        t.Slope = SlopeType.Solid;
        t.IsHalfBlock = false;
    }

    static int Superficie(int x)
    {
        for (int y = 40; y < Main.worldSurface + 60; y++)
        {
            Tile t = Main.tile[x, y];
            if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType] && t.TileType != TileID.Cloud && t.TileType != TileID.RainCloud
                && !(t.TileType >= TileID.Count && y < Main.worldSurface * 0.45))
                return y;
        }
        return -1;
    }

    // ---------------------------------------------------------------- Pântano de Ferrugem
    public static void GerarPantano(int cx, int largura)
    {
        var rng = WorldGen.genRand;
        int lama = ModContent.TileType<LamaEnferrujada>(), pedra = ModContent.TileType<PedraAcida>();
        int chapa = ModContent.TileType<ChapaEnferrujada>(), minerio = ModContent.TileType<MinerioFerrugita>();
        int x0 = Math.Max(40, cx - largura / 2), x1 = Math.Min(Main.maxTilesX - 40, cx + largura / 2);
        var topo = new int[x1 - x0 + 1];

        for (int x = x0; x <= x1; x++)
        {
            int s = Superficie(x);
            topo[x - x0] = s;
            if (s < 0) continue;
            // bordas mais rasas, para o bioma se misturar ao redor
            float borda = Math.Min(1f, Math.Min(x - x0, x1 - x) / 25f);
            int fundo = s + (int)((38 + rng.Next(10)) * borda) + 4;
            for (int y = s - 40; y < s; y++)
            {
                Tile t = Main.tile[x, y];
                if (t.HasTile && Enfeite(t.TileType)) t.HasTile = false;
            }
            for (int y = s; y < fundo && y < Main.maxTilesY - 10; y++)
            {
                Tile t = Main.tile[x, y];
                if (!t.HasTile || Main.tileFrameImportant[t.TileType] || !Natural(t.TileType)) continue;
                Por(x, y, y < s + 10 + rng.Next(3) ? lama : pedra);
            }
        }

        // poças de água ácida
        int poças = Math.Max(4, largura / 40);
        for (int n = 0; n < poças; n++)
        {
            int px = rng.Next(x0 + 15, x1 - 15), meia = rng.Next(7, 15), prof = rng.Next(5, 9);
            int s = topo[px - x0];
            if (s < 0) continue;
            for (int x = px - meia; x <= px + meia; x++)
            {
                float f = 1f - (float)Math.Pow((x - px) / (float)meia, 2);
                int d = (int)(prof * f);
                for (int y = s - 3; y < s + d; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (t.HasTile && Main.tileFrameImportant[t.TileType]) continue;
                    t.HasTile = false;
                    if (y >= s)
                    {
                        t.LiquidType = LiquidID.Water;
                        t.LiquidAmount = 255;
                    }
                }
                Tile chao = Main.tile[x, s + d];
                if (!chao.HasTile) Por(x, s + d, lama);
            }
        }

        // torres de sucata afundando
        int torres = Math.Max(3, largura / 55);
        for (int n = 0; n < torres; n++)
        {
            int tx = rng.Next(x0 + 12, x1 - 12), lw = rng.Next(5, 9), alt = rng.Next(12, 26);
            int s = topo[tx - x0];
            if (s < 0) continue;
            int base0 = s + rng.Next(3, 7);
            int inclina = rng.Next(-1, 2);
            for (int h = 0; h < alt; h++)
            {
                int y = base0 - h;
                int desl = inclina * h / 6;
                int quebra = h > alt - 4 ? rng.Next(0, 3) : 0;
                for (int dx = quebra; dx < lw - quebra; dx++)
                {
                    bool parede = dx == 0 || dx == lw - 1 || h % 6 == 0;
                    if (!parede && h > 1) { Tile t = Main.tile[tx + dx + desl, y]; if (t.HasTile && t.TileType == chapa) t.HasTile = false; continue; }
                    if (rng.NextBool(12)) continue;   // furos de ferrugem
                    Por(tx + dx + desl, y, chapa);
                }
            }
        }

        // veios de Ferrugita
        int veios = largura / 3;
        for (int n = 0; n < veios; n++)
        {
            int vx = rng.Next(x0 + 4, x1 - 4);
            int s = topo[vx - x0];
            if (s < 0) continue;
            WorldGen.TileRunner(vx, s + rng.Next(8, 44), rng.Next(3, 6), rng.Next(3, 7), minerio);
        }
        // casa de palafita do Remendeiro e navio encalhado (cadernos 1 a 3)
        global::Ruptura.Common.Historia.EstruturasHistoria.Pantano(x0, x1);
        Moldar(x0 - 2, 30, x1 + 2, (int)Main.worldSurface + 70);
    }

    // ---------------------------------------------------------------- Geodo Uivante
    // forcar: ignora as checagens de estruturas (usado pelo comando)
    public static bool GerarGeodo(int cx, int cy, bool forcar)
    {
        var rng = WorldGen.genRand;
        int rx = rng.Next(36, 58), ry = rng.Next(24, 38);
        if (!WorldGen.InWorld(cx - rx - 4, cy - ry - 4, 20) || !WorldGen.InWorld(cx + rx + 4, cy + ry + 4, 20))
            return false;
        if (!forcar)
            for (int x = cx - rx; x <= cx + rx; x += 3)
                for (int y = cy - ry; y <= cy + ry; y += 3)
                {
                    Tile t = Main.tile[x, y];
                    if (t.WallType == WallID.LihzahrdBrickUnsafe || Main.wallDungeon[t.WallType]
                        || t.HasTile && (t.TileType == TileID.LihzahrdBrick || Main.tileDungeon[t.TileType] || t.TileType >= TileID.Count))
                        return false;
                }
        int casca = ModContent.TileType<PedraDoGeodo>(), vidro = ModContent.TileType<VidroDoGeodo>();
        int nodulo = ModContent.TileType<NoduloDeGeodo>(), quartzo = ModContent.TileType<MinerioQuartzoVivo>();
        float ruido = rng.NextFloat(100f);
        for (int x = cx - rx - 4; x <= cx + rx + 4; x++)
            for (int y = cy - ry - 4; y <= cy + ry + 4; y++)
            {
                float dx = (x - cx) / (float)rx, dy = (y - cy) / (float)ry;
                float ang = (float)Math.Atan2(dy, dx);
                float d = (float)Math.Sqrt(dx * dx + dy * dy) * (1f + 0.07f * (float)Math.Sin(ang * 5f + ruido) + 0.04f * (float)Math.Sin(ang * 11f - ruido));
                if (d > 1.08f) continue;
                Tile t = Main.tile[x, y];
                if (t.HasTile && Main.tileFrameImportant[t.TileType]) continue;
                if (d < 0.62f)
                {
                    t.HasTile = false;
                    t.WallType = 0;
                    t.LiquidAmount = 0;
                }
                else if (d < 0.76f)
                    Por(x, y, rng.NextBool(14) ? quartzo : vidro);
                else
                    Por(x, y, rng.NextBool(10) ? nodulo : casca);
            }
        // espinhos de cristal apontando para o centro
        int espinhos = rng.Next(20, 34);
        for (int n = 0; n < espinhos; n++)
        {
            float a = rng.NextFloat(MathF.Tau);
            float px = cx + (float)Math.Cos(a) * rx * 0.62f, py = cy + (float)Math.Sin(a) * ry * 0.62f;
            int comp = rng.Next(3, 9);
            int tipo = rng.NextBool(3) ? quartzo : vidro;
            for (int k = 0; k < comp; k++)
            {
                int x = (int)(px - Math.Cos(a) * k), y = (int)(py - Math.Sin(a) * k);
                Por(x, y, tipo);
                if (k < comp / 2) Por(x + 1, y, tipo);
            }
        }
        // chão firme no fundo da cavidade
        for (int x = cx - (int)(rx * 0.5f); x <= cx + (int)(rx * 0.5f); x++)
            for (int y = cy + (int)(ry * 0.42f); y < cy + ry; y++)
                if (!Main.tile[x, y].HasTile) Por(x, y, casca);
        Moldar(cx - rx - 6, cy - ry - 6, cx + rx + 6, cy + ry + 6);
        return true;
    }

    static void Moldar(int x0, int y0, int x1, int y1)
    {
        x0 = Math.Max(1, x0); y0 = Math.Max(1, y0); x1 = Math.Min(Main.maxTilesX - 2, x1); y1 = Math.Min(Main.maxTilesY - 2, y1);
        if (!WorldGen.generatingWorldOnThisThread)
        {
            WorldGen.RangeFrame(x0, y0, x1, y1);
        }
    }
}
