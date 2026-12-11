using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Ruptura.Content.Items.Ceu;
using Ruptura.Content.Tiles.Ceu;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace Ruptura.Common.Systems;

// Estruturas no céu: ilhas de nuvem costurada com o Observatório, as Gaiolas de Luz, o Tear Suspenso e o Ninho do Arauto,
// estandartes nas ilhas do jogo base e Pontes de Fio entre ilhas vizinhas. A quantidade cresce com o tamanho do mundo.
public class EstruturasDoCeuSystem : ModSystem
{
    // Pequeno / Médio / Grande / Enorme / Colossal
    private static readonly int[] Observatorios = { 1, 1, 2, 3, 4 };
    private static readonly int[] Gaiolas = { 2, 3, 4, 6, 8 };
    private static readonly int[] Teares = { 1, 1, 2, 2, 3 };
    private static readonly int[] Ninhos = { 1, 2, 2, 3, 4 };

    private record struct Ilha(int X0, int X1, int Topo, bool Nova);

    public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
    {
        int i = tasks.FindIndex(p => p.Name == "Floating Island Houses");
        if (i < 0) i = tasks.FindIndex(p => p.Name == "Final Cleanup") - 1;
        if (i < 0) i = tasks.Count - 1;
        tasks.Insert(i + 1, new PassLegacy("Ruptura: Estruturas do Céu", Gerar, 40f));
    }

    public static int IndiceDoTamanho()
    {
        int x = Main.maxTilesX;
        return x <= 4200 ? 0 : x <= 6400 ? 1 : x <= 8400 ? 2 : x <= 12600 ? 3 : 4;
    }

    private static void Gerar(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Costurando ilhas no céu";
        try { GerarSeguro(progress); }
        catch (Exception e) { Ruptura.Instance.Logger.Error("Estruturas do céu: " + e); }
    }

    private static void GerarSeguro(GenerationProgress progress)
    {
        var rng = WorldGen.genRand;
        int k = IndiceDoTamanho();
        int ceuTopo = Math.Max(60, (int)(Main.worldSurface * 0.14));
        int ceuFundo = Math.Max(ceuTopo + 40, (int)(Main.worldSurface * 0.42));

        List<Ilha> ilhas = AcharIlhasDoJogo(ceuTopo - 30, ceuFundo + 60);
        foreach (var v in ilhas) Estandarte(v.X0 + 3 + rng.Next(Math.Max(1, v.X1 - v.X0 - 14)), v.Topo);
        // 0.8.0j: os templos das dimensões não nascem com o mundo: cada um surge no céu num marco da progressão
        // (Content/Templos/TemplosDoCeu.cs, TemplosSystem). A lista fica vazia aqui.
        var templos = new List<(int x0, int x1)>();

        var pedidos = new List<int>();
        for (int n = 0; n < Observatorios[k]; n++) pedidos.Add(ModContent.TileType<Observatorio>());
        for (int n = 0; n < Gaiolas[k]; n++) pedidos.Add(ModContent.TileType<GaiolaDeLuz>());
        for (int n = 0; n < Teares[k]; n++) pedidos.Add(ModContent.TileType<TearSuspenso>());
        for (int n = 0; n < Ninhos[k]; n++) pedidos.Add(ModContent.TileType<NinhoDoArauto>());
        // embaralha para espalhar os tipos pelo mapa
        for (int n = pedidos.Count - 1; n > 0; n--) { int m = rng.Next(n + 1); (pedidos[n], pedidos[m]) = (pedidos[m], pedidos[n]); }

        int feitos = 0;
        foreach (int tipo in pedidos)
        {
            progress.Set(feitos / (float)Math.Max(1, pedidos.Count) * 0.8f);
            for (int tent = 0; tent < 200; tent++)
            {
                int w = rng.Next(30, 44), h = rng.Next(9, 14);
                int cx = rng.Next(220, Main.maxTilesX - 220);
                int cy = rng.Next(ceuTopo + 16, ceuFundo);
                if (Math.Abs(cx - Main.spawnTileX) < 120) continue;
                if (!Livre(cx - w / 2 - 8, cy - 26, w + 16, h + 40)) continue;
                if (ilhas.Exists(o => cx + w / 2 + 50 > o.X0 && cx - w / 2 - 50 < o.X1)) continue;
                if (templos.Exists(o => cx + w / 2 + 40 > o.x0 && cx - w / 2 - 40 < o.x1)) continue;
                int topo = CriarIlha(cx, cy, w, h);
                ilhas.Add(new Ilha(cx - w / 2, cx + w / 2, topo, true));
                Enfeitar(tipo, cx, topo, w);
                feitos++;
                break;
            }
        }
        progress.Set(0.85f);
        PontesDeFio(ilhas);
        Ruptura.Instance.Logger.Info($"Estruturas do céu: {feitos} de {pedidos.Count} ilhas novas, {ilhas.Count} ilhas no total");
    }

    private static bool Livre(int x, int y, int w, int h)
    {
        for (int i = x; i < x + w; i++)
            for (int j = y; j < y + h; j++)
                if (!WorldGen.InWorld(i, j, 10) || Main.tile[i, j].HasTile) return false;
        return true;
    }

    // Ilhas do jogo base: colunas com nuvem no alto do mundo, juntadas quando estão a menos de 30 blocos.
    private static List<Ilha> AcharIlhasDoJogo(int y0, int y1)
    {
        var lista = new List<Ilha>();
        int ini = -1, fim = -1, topo = int.MaxValue;
        for (int x = 50; x < Main.maxTilesX - 50; x++)
        {
            int t = -1;
            for (int y = Math.Max(10, y0); y < y1; y++)
            {
                Tile tile = Main.tile[x, y];
                if (tile.HasTile && (tile.TileType == TileID.Cloud || tile.TileType == TileID.RainCloud || tile.TileType == TileID.SnowCloud))
                {
                    t = y; break;
                }
            }
            if (t >= 0)
            {
                if (ini < 0 || x - fim > 30) { if (ini >= 0) lista.Add(new Ilha(ini, fim, topo, false)); ini = x; topo = int.MaxValue; }
                fim = x; topo = Math.Min(topo, t);
            }
        }
        if (ini >= 0) lista.Add(new Ilha(ini, fim, topo, false));
        return lista;
    }

    // Ilha em forma de gota achatada: casca de nuvem costurada, miolo de nuvem do Véu e ruínas de mármore celeste.
    private static int CriarIlha(int cx, int cy, int w, int h)
    {
        var rng = WorldGen.genRand;
        int costurada = ModContent.TileType<NuvemCosturada>(), veu = ModContent.TileType<NuvemDoVeu>(), marmore = ModContent.TileType<MarmoreCeleste>();
        int topoMin = cy;
        double fase = rng.NextDouble() * 6.28;
        for (int x = cx - w / 2; x <= cx + w / 2; x++)
        {
            double u = (x - cx) / (w / 2.0);
            int topo = cy - (int)Math.Round(1.5 * Math.Sin(u * 2.5 + fase)) + (Math.Abs(u) > 0.85 ? 1 : 0);
            int fundo = cy + (int)(h * Math.Sqrt(Math.Max(0, 1 - u * u))) + rng.Next(-1, 2);
            topoMin = Math.Min(topoMin, topo);
            for (int y = topo; y <= fundo; y++)
            {
                if (!WorldGen.InWorld(x, y, 10)) continue;
                ref Tile t = ref Main.tile[x, y];
                bool casca = y - topo < 2 || fundo - y < 2 || Math.Abs(u) > 0.92;
                t.ResetToType((ushort)(casca ? costurada : veu));
            }
        }
        // duas colunas quebradas de mármore nas pontas
        foreach (int lado in new[] { -1, 1 })
        {
            int x = cx + lado * (w / 2 - 4);
            int alt = rng.Next(3, 7);
            int baseY = AcharChao(x, cy - 6, cy + 4);
            for (int y = baseY - alt; y < baseY; y++)
                if (WorldGen.InWorld(x, y, 10)) Main.tile[x, y].ResetToType((ushort)marmore);
        }
        return topoMin;
    }

    private static int AcharChao(int x, int y0, int y1)
    {
        for (int y = y0; y <= y1; y++)
            if (WorldGen.InWorld(x, y, 10) && Main.tile[x, y].HasTile && Main.tileSolid[Main.tile[x, y].TileType]) return y;
        return y1;
    }

    // Aplaina o chão sob uma peça de 8 de largura e devolve a linha onde ela pousa.
    private static int Aplainar(int x0, int chao)
    {
        int costurada = ModContent.TileType<NuvemCosturada>();
        for (int x = x0 - 1; x < x0 + PecaDoCeu.Lado + 1; x++)
        {
            for (int y = chao - PecaDoCeu.Lado - 3; y < chao; y++)
                if (WorldGen.InWorld(x, y, 10)) Main.tile[x, y].ClearTile();
            if (WorldGen.InWorld(x, chao, 10)) Main.tile[x, chao].ResetToType((ushort)costurada);
        }
        return chao;
    }

    private static void Enfeitar(int tipo, int cx, int topo, int w)
    {
        var rng = WorldGen.genRand;
        if (tipo == ModContent.TileType<GaiolaDeLuz>())
        {
            // A gaiola fica pendurada sob um teto de nuvem, acima da ilha, com o baú trancado no chão embaixo dela.
            int tetoY = topo - 18;
            for (int x = cx - 7; x <= cx + 7; x++)
                for (int y = tetoY - 2; y <= tetoY; y++)
                    if (WorldGen.InWorld(x, y, 10) && (Math.Abs(x - cx) < 6 || y == tetoY - 1))
                        Main.tile[x, y].ResetToType((ushort)ModContent.TileType<NuvemCosturada>());
            PecaDoCeu.ColocarDireto(tipo, cx - 4, tetoY + 1);
            Bau(cx + 7, topo, gaiola: true);
            return;
        }
        int chao = Aplainar(cx - 4, AcharChao(cx, topo - 2, topo + 4));
        PecaDoCeu.ColocarDireto(tipo, cx - 4, chao - PecaDoCeu.Lado);
        if (tipo == ModContent.TileType<Observatorio>()) Bau(cx - 9, topo, gaiola: false);
    }

    private static void Bau(int x, int topo, bool gaiola)
    {
        int chao = AcharChao(x, topo - 3, topo + 5);
        for (int i = x; i < x + 2; i++)
        {
            for (int j = chao - 3; j < chao; j++) if (WorldGen.InWorld(i, j, 10)) Main.tile[i, j].ClearTile();
            if (WorldGen.InWorld(i, chao, 10)) Main.tile[i, chao].ResetToType((ushort)ModContent.TileType<MarmoreCeleste>());
        }
        int c = WorldGen.PlaceChest(x, chao - 1, TileID.Containers, false, gaiola ? 4 : 13);   // 4 = dourado trancado, 13 = celeste
        if (c < 0) return;
        Chest bau = Main.chest[c];
        var rng = WorldGen.genRand;
        int s = 0;
        void Por(int item, int qtd = 1)
        {
            if (s >= bau.item.Length) return;
            try { bau.SetItem(s, new Item(item, qtd)); s++; }
            catch (Exception e) { Ruptura.Instance.Logger.Warn("Baú do céu: " + e.Message); }
        }
        if (gaiola)
        {
            int[] acessorios = { ItemID.LuckyHorseshoe, ItemID.ShinyRedBalloon, ItemID.CloudinaBottle, ItemID.Aglet, ItemID.BandofRegeneration };
            Por(acessorios[rng.Next(acessorios.Length)]);
            Por(ItemID.GoldCoin, rng.Next(2, 5));
        }
        else
        {
            int[] celestes = { ItemID.Starfury, ItemID.CelestialMagnet, ItemID.LuckyHorseshoe, ItemID.ShinyRedBalloon };
            Por(celestes[rng.Next(celestes.Length)]);
            Por(ItemID.FallenStar, rng.Next(3, 8));
        }
        Por(ModContent.ItemType<NuvemCosturadaItem>(), rng.Next(30, 60));
        Por(ModContent.ItemType<FioDouradoItem>(), rng.Next(20, 40));
    }

    private static void Estandarte(int x0, int topo)
    {
        int chao = AcharChao(x0 + 4, topo - 2, topo + 6);
        for (int x = x0; x < x0 + PecaDoCeu.Lado; x++)
        {
            Tile baixo = Main.tile[x, chao];
            if (!baixo.HasTile || !Main.tileSolid[baixo.TileType]) return;
            for (int y = chao - PecaDoCeu.Lado; y < chao; y++) if (Main.tile[x, y].HasTile) return;
        }
        PecaDoCeu.ColocarDireto(ModContent.TileType<EstandarteCosturado>(), x0, chao - PecaDoCeu.Lado);
    }

    // Fios dourados esticados entre ilhas vizinhas, com a curva de um fio pendurado.
    private static void PontesDeFio(List<Ilha> ilhas)
    {
        ilhas.Sort((a, b) => a.X0.CompareTo(b.X0));
        int fio = ModContent.TileType<FioDourado>();
        for (int n = 0; n + 1 < ilhas.Count; n++)
        {
            Ilha a = ilhas[n], b = ilhas[n + 1];
            int vao = b.X0 - a.X1;
            if (vao < 8 || vao > 150 || Math.Abs(a.Topo - b.Topo) > 45) continue;
            int ya = AcharChao(a.X1 - 1, a.Topo - 2, a.Topo + 8) - 1, yb = AcharChao(b.X0 + 1, b.Topo - 2, b.Topo + 8) - 1;
            double queda = vao * 0.08;
            for (int x = a.X1; x <= b.X0; x++)
            {
                double t = (x - a.X1) / (double)vao;
                int y = (int)Math.Round(ya + (yb - ya) * t + queda * Math.Sin(Math.PI * t));
                if (WorldGen.InWorld(x, y, 10) && !Main.tile[x, y].HasTile)
                    WorldGen.PlaceTile(x, y, fio, true, true);
            }
        }
    }
}
