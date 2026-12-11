using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.IO;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.WorldBuilding;

namespace Ruptura.Content.Subworlds;

// O Sonho Afogado, dimensão do pré-hardmode, onde os Tecelões dormem para sonhar o Véu.
// 0.8.0n: fixa por mundo e maior. Na superfície, a margem seca da chegada, o lago de fundo variável com a cidade afogada
// (quarteirões de casas mobiliadas e torres de sino que dá para escalar) e, sob a margem direita, os dormitórios.
// Embaixo, duas camadas: o Leito dos Pesadelos (aberto) e as Raízes do Sono, atrás do Selo do Hardmode. Bolsões com
// Fio do Véu ficam fechados pelo Selo da Lua. Cavernas afogadas ligam a superfície ao Leito.
public class SonhoAfogado : ModSubworld
{
    public static LocalizedText Boasvindas { get; private set; }

    public override int Width => 1400;
    public override int Height => 600;
    public override bool Persistent => true;
    public override bool ShowLoadingScreen => true;

    public override List<GenPass> GenerationTasks => new()
    {
        new PassLegacy("Leito do Lago", Base),
        new PassLegacy("Cavernas Rasas", CavernasRasas),
        new PassLegacy("Leito dos Pesadelos", CamadaLeito),
        new PassLegacy("Raizes do Sono", CamadaRaizes),
        new PassLegacy("Selo do Hardmode", Selo),
        new PassLegacy("Cavernas Afogadas", CavernasAfogadas),
        new PassLegacy("Cidade Afogada", Cidade),
        new PassLegacy("Dormitorios", ErguerDormitorios),
        new PassLegacy("Cripta dos Teceloes", Cripta),
        new PassLegacy("Agua Parada", Agua),
        new PassLegacy("Bolsoes do Veu", Bolsoes),
        new PassLegacy("Leito dos Pesadelos (bioma)", BiomasSubGen.Leito),
        new PassLegacy("Raizes do Sono (bioma)", BiomasSubGen.Raizes),
        new PassLegacy("Ponto de Chegada", Chegada),
        new PassLegacy("Tesouros", Tesouros),
    };

    public override void SetStaticDefaults() => Boasvindas = this.GetLocalization("Boasvindas");

    // ---- mapa (1400x600)
    const int ChegadaX = 90;
    const int NivelAgua = 196;                 // primeira linha de água do lago; as margens ficam acima dela
    const int LagoX0 = 250, LagoX1 = 1150;
    const int CidadeX0 = 330, CidadeX1 = 1010;
    // O jogador não alcança as 41 linhas e colunas da borda do mapa: as camadas ficam entre x 45 e x 1355, acima de y 556.
    public static Rectangle Leito => new(45, 300, Main.maxTilesX - 90, 122);      // Leito dos Pesadelos (aberto)
    public const int FaixaA0 = 428, FaixaA1 = 433;                                // Selo do Hardmode
    public static Rectangle Raizes => new(45, 440, Main.maxTilesX - 90, 112);     // Raízes do Sono
    public static Rectangle Dormitorios => new(1156, 210, 190, 80);

    static double[] fossas = Array.Empty<double>();
    static readonly List<int> passagens = new();
    public static IReadOnlyList<int> Passagens => passagens;

    static int Superficie(int x) => (int)(188 + Math.Sin(x / 37.0) * 3 + Math.Sin(x / 11.0));

    // fundo do lago: raso perto das margens, fundo variável no meio e algumas fossas
    static int Fundo(int x)
    {
        int s = Superficie(x);
        if (x <= LagoX0 || x >= LagoX1) return s;
        double e = Math.Min(x - LagoX0, LagoX1 - x) / 50.0;
        double k = e >= 1 ? 1 : e * e * (3 - 2 * e);
        double prof = 22 + 16 * Math.Sin(x / 97.0 + 1.1) + 6 * Math.Sin(x / 31.0 + 0.4);
        foreach (double f in fossas) prof += 22 * Math.Exp(-Math.Pow((x - f) / 14.0, 2));
        int alvo = NivelAgua + 4 + (int)prof;
        return s + (int)Math.Round((alvo - s) * k);
    }

    static bool NosDormitorios(int x, int y)
    {
        Rectangle d = Dormitorios;
        return x >= d.Left - 8 && x <= d.Right + 8 && y >= d.Top - 30 && y <= d.Bottom + 8;
    }

    static readonly GeracaoDimensoes.Estilo EstiloTeceloes = new()
    {
        Tijolo = TileID.BlueDungeonBrick, Detalhe = TileID.CobaltBrick, Parede = WallID.BlueDungeonUnsafe,
        Plataforma = 6, Bau = 17, Vaso0 = 9, Tocha = 9,
        Premios = new() { (ItemID.Flipper, 1, 1), (ItemID.BreathingReed, 1, 1), (ItemID.WaterWalkingBoots, 1, 1), (ItemID.FloatingTube, 1, 1), (ItemID.Trident, 1, 1) },
        Saque = new()
        {
            (ItemID.HealingPotion, 2, 5), (ItemID.GillsPotion, 1, 3), (ItemID.WaterWalkingPotion, 1, 2), (ItemID.FlipperPotion, 1, 2),
            (ItemID.GoldBar, 4, 9), (ItemID.SilverBar, 6, 12), (ItemID.GoldCoin, 1, 4), (ItemID.Seashell, 1, 3), (ItemID.Coral, 2, 6),
            (ItemID.BlueTorch, 10, 25), (ItemID.Glowstick, 8, 20),
        },
    };

    // baús das Raízes: só se alcançam depois do hardmode, então o saque já é do hardmode
    static readonly GeracaoDimensoes.Estilo EstiloRaizes = new()
    {
        Tijolo = TileID.BlueDungeonBrick, Detalhe = TileID.CobaltBrick, Parede = WallID.BlueDungeonUnsafe,
        Plataforma = 6, Bau = 17, Vaso0 = 9, Tocha = 9,
        Premios = new() { (ItemID.NeptunesShell, 1, 1), (ItemID.MagicQuiver, 1, 1), (ItemID.TitanGlove, 1, 1), (ItemID.PhilosophersStone, 1, 1), (ItemID.CrossNecklace, 1, 1), (ItemID.StarCloak, 1, 1) },
        Saque = new()
        {
            (ItemID.GreaterHealingPotion, 2, 5), (ItemID.SoulofLight, 3, 7), (ItemID.SoulofNight, 3, 7), (ItemID.CobaltBar, 4, 9),
            (ItemID.MythrilBar, 3, 7), (ItemID.CrystalShard, 4, 10), (ItemID.GoldCoin, 3, 8), (ItemID.GillsPotion, 2, 4),
            (ItemID.FlipperPotion, 1, 3), (ItemID.SpelunkerPotion, 1, 2), (ItemID.BlueTorch, 15, 30),
        },
    };

    static List<(int, int, int)> Montar(GeracaoDimensoes.Estilo e)
    {
        var l = new List<(int, int, int)> { e.Premios[WorldGen.genRand.Next(e.Premios.Count)] };
        l.AddRange(e.Saque);
        return l;
    }

    // ---------------------------------------------------------------- terreno
    static void Base(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Afundando o leito do lago";
        Main.worldSurface = 202;
        Main.rockLayer = 262;
        var rng = WorldGen.genRand;
        fossas = new double[] { rng.Next(LagoX0 + 110, LagoX0 + 300), rng.Next(560, 820), rng.Next(880, LagoX1 - 90) };
        for (int x = 0; x < Main.maxTilesX; x++)
        {
            int fundo = Fundo(x);
            for (int y = fundo; y < Main.maxTilesY; y++)
            {
                Tile t = Main.tile[x, y];
                t.ResetToType(y < fundo + 6 ? TileID.Mud : TileID.Stone);
                if (y > fundo + 1) t.WallType = y < Leito.Top - 8 ? WallID.MudUnsafe : WallID.Cave2Unsafe;
            }
            if (fundo == Superficie(x))
                Main.tile[x, fundo].ResetToType(TileID.MushroomGrass);
            if (x % 100 == 0) progress.Set(x / (float)Main.maxTilesX);
        }
    }

    static void Enfeitar(Rectangle area, int vezes)
    {
        var rng = WorldGen.genRand;
        for (int n = 0; n < vezes; n++)
        {
            int x = rng.Next(area.Left, area.Right), y = rng.Next(area.Top, area.Bottom);
            if (!GeracaoDimensoes.Solido(x, y) || GeracaoDimensoes.Solido(x, y - 1)) continue;
            if (Main.tile[x, y].TileType == TileID.Mud) Main.tile[x, y].ResetToType(TileID.MushroomGrass);
            else if (Main.tile[x, y].TileType == TileID.Stone && rng.Next(100) < 40) Main.tile[x, y].ResetToType(TileID.BlueMoss);
        }
    }

    static void Pocas(Rectangle area, int quantas, int alturaAgua)
    {
        var rng = WorldGen.genRand;
        for (int n = 0; n < quantas; n++)
        {
            int x = rng.Next(area.Left, area.Right), y = rng.Next(area.Top + 10, area.Bottom);
            if (GeracaoDimensoes.Solido(x, y)) continue;
            for (int dy = 0; dy < alturaAgua; dy++)
                for (int dx = -6; dx <= 6; dx++)
                {
                    if (!GeracaoDimensoes.Dentro(x + dx, y + dy, 6)) continue;
                    Tile t = Main.tile[x + dx, y + dy];
                    if (!t.HasTile) { t.LiquidType = LiquidID.Water; t.LiquidAmount = 255; }
                }
        }
    }

    // cavernas rasas debaixo das margens e do leito do lago (sem furar o lago)
    static void CavernasRasas(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Cavando as cavernas rasas";
        var area = new Rectangle(45, 206, Main.maxTilesX - 90, Leito.Top - 214);
        GeracaoDimensoes.Cavernas(area, 40, 14, (x, y) => y > Fundo(x) + 10 && !NosDormitorios(x, y));
        Enfeitar(area, 700);
        Pocas(area, 18, 6);
        var rng = WorldGen.genRand;
        for (int n = 0; n < 45; n++)
        {
            int x = rng.Next(area.Left, area.Right), y = rng.Next(area.Top, area.Bottom);
            if (y > Fundo(x) + 8) WorldGen.TileRunner(x, y, rng.Next(3, 6), rng.Next(3, 8), rng.NextBool() ? TileID.Gold : TileID.Silver);
        }
        try
        {
            global::Ruptura.Content.Biomas.VeiosSystem.VeiosNaGeracao(global::Ruptura.Content.Gerados.Origem.SonhoAfogado, area, 30);
            global::Ruptura.Content.Biomas.VeiosSystem.VeiosNaGeracao(global::Ruptura.Content.Gerados.Origem.Ferromandibula, area, 25);
        }
        catch (Exception e) { Ruptura.Instance?.Logger.Warn("Veios do Sonho (rasas): " + e.Message); }
    }

    // ---- as duas camadas. Aqui ficam as cavernas e os minérios; o tema de cada bioma vem por cima delas.
    static void CamadaLeito(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Abrindo o Leito dos Pesadelos";
        Rectangle r = Leito;
        GeracaoDimensoes.Cavernas(r, 70, 24);
        Enfeitar(r, 900);
        Pocas(r, 14, 5);
        var rng = WorldGen.genRand;
        for (int n = 0; n < 55; n++)
            WorldGen.TileRunner(rng.Next(r.Left, r.Right), rng.Next(r.Top, r.Bottom), rng.Next(3, 6), rng.Next(3, 8), rng.NextBool() ? TileID.Gold : TileID.Silver);
        try
        {
            global::Ruptura.Content.Biomas.VeiosSystem.VeiosNaGeracao(global::Ruptura.Content.Gerados.Origem.SonhoAfogado, r, 45);
            global::Ruptura.Content.Biomas.VeiosSystem.VeiosNaGeracao(global::Ruptura.Content.Gerados.Origem.Ferromandibula, r, 25);
        }
        catch (Exception e) { Ruptura.Instance?.Logger.Warn("Veios do Leito: " + e.Message); }
    }

    static void CamadaRaizes(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Enraizando as Raízes do Sono";
        Rectangle r = Raizes;
        GeracaoDimensoes.Cavernas(r, 70, 24);
        Enfeitar(r, 700);
        Pocas(r, 16, 6);
        var rng = WorldGen.genRand;
        // os minérios do hardmode: só se chega a eles depois que o selo se desfaz
        int[] hm = { TileID.Cobalt, TileID.Palladium, TileID.Mythril, TileID.Orichalcum, TileID.Adamantite, TileID.Titanium };
        for (int n = 0; n < 96; n++)
            WorldGen.TileRunner(rng.Next(r.Left, r.Right), rng.Next(r.Top, r.Bottom), rng.Next(3, 6), rng.Next(4, 8), hm[n % hm.Length]);
        try { global::Ruptura.Content.Biomas.VeiosSystem.VeiosNaGeracao(global::Ruptura.Content.Gerados.Origem.SonhoAfogado, r, 40); }
        catch (Exception e) { Ruptura.Instance?.Logger.Warn("Veios das Raízes: " + e.Message); }
    }

    static void Selo(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Costurando o véu entre as camadas";
        ushort selo = (ushort)ModContent.TileType<SeloDoHardmode>();
        GeracaoDimensoes.Faixa(FaixaA0, FaixaA1, selo);
        var rng = WorldGen.genRand;
        passagens.Clear();
        foreach (int x0 in new[] { 190, 540, 880, 1210 })
        {
            int x = x0 + rng.Next(-30, 31);
            passagens.Add(x);
            GeracaoDimensoes.Passagem(x, Leito.Bottom - 14, Raizes.Top + 14, FaixaA0, FaixaA1, 4, selo, WallID.Cave2Unsafe, true);
        }
    }

    // túneis cheios d'água que descem das cavernas rasas até o Leito
    static void CavernasAfogadas(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Ligando as camadas por cavernas afogadas";
        var rng = WorldGen.genRand;
        foreach (int x0 in new[] { 235, 470, 760, 1080 })
        {
            double x = x0 + rng.Next(-25, 26);
            double y = Math.Max(Fundo((int)x) + 13, 222);
            int alvo = Leito.Top + 30;
            double fase = rng.NextDouble() * 10;
            for (int p = 0; p < 500 && y < alvo; p++)
            {
                double ang = Math.PI / 2 + Math.Sin(p * 0.09 + fase) * 0.9;
                x += Math.Cos(ang) * 1.3;
                y += Math.Sin(ang) * 0.9 + 0.15;
                double r = 2.6 + Math.Sin(p * 0.2) * 0.8;
                for (int dx = (int)-r; dx <= r; dx++)
                    for (int dy = (int)-r; dy <= r; dy++)
                    {
                        int tx = (int)x + dx, ty = (int)y + dy;
                        if (dx * dx + dy * dy > r * r || NosDormitorios(tx, ty) || !GeracaoDimensoes.Dentro(tx, ty, 6)) continue;
                        if (ty <= Fundo(tx) + 8) continue;
                        Tile t = Main.tile[tx, ty];
                        t.ClearTile();
                        t.WallType = WallID.Cave2Unsafe;
                        t.LiquidType = LiquidID.Water;
                        t.LiquidAmount = 255;
                    }
            }
            GeracaoDimensoes.Oco((int)x, (int)y, 9, 5, WallID.Cave2Unsafe, true);
        }
    }

    // ---------------------------------------------------------------- a cidade afogada
    static void Cidade(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Afogando a cidade dos Tecelões";
        var rng = WorldGen.genRand;
        int x = CidadeX0, q = 0, torres = 0;
        while (x < CidadeX1 - 30)
        {
            int largura = Math.Min(rng.Next(44, 76), CidadeX1 - x);
            if (largura < 30) break;
            bool torre = torres < 4 && (q % 3 == 1 || (q > 6 && torres < 2));
            if (torre) torres++;
            Quarteirao(x, largura, torre);
            int rua = rng.Next(8, 13);
            Rua(x + largura, rua);
            x += largura + rua;
            q++;
            progress.Set(Math.Min(1f, (x - CidadeX0) / (float)(CidadeX1 - CidadeX0)));
        }
        Ruptura.Instance?.Logger.Info($"Sonho Afogado: {q} quarteirões, {torres} torres de sino");
    }

    // calçamento de tijolo no fundo, entre dois quarteirões
    static void Rua(int x0, int w)
    {
        for (int x = x0; x < x0 + w; x++)
            GeracaoDimensoes.Por(x, Fundo(x), WorldGen.genRand.Next(100) < 25 ? TileID.CobaltBrick : TileID.BlueDungeonBrick);
    }

    static void Quarteirao(int x0, int w, bool comTorre)
    {
        var rng = WorldGen.genRand;
        // chão do quarteirão: a média do fundo, com alicerce de tijolo até o leito
        int soma = 0;
        for (int x = x0; x < x0 + w; x++) soma += Fundo(x);
        int chao = soma / w;
        for (int x = x0; x < x0 + w; x++)
        {
            int f = Fundo(x);
            for (int y = Math.Min(f, chao) - 1; y < Math.Max(f, chao) + 3; y++)
            {
                if (y < chao) GeracaoDimensoes.Limpar(x, y);
                else GeracaoDimensoes.Por(x, y, y == chao ? TileID.BlueDungeonBrick : TileID.Stone);
            }
        }
        // casas lado a lado (a torre ocupa o lugar de uma delas)
        int torreEm = comTorre ? rng.Next(0, 3) : -1;
        int hx = x0, i = 0;
        while (hx < x0 + w - 10)
        {
            int hw = Math.Min(rng.Next(12, 21), x0 + w - hx);
            if (hw < 10) break;
            if (i == torreEm && hw >= 11) TorreDeSino(hx + (hw - 11) / 2, chao);
            else Casa(hx, chao, hw, rng.Next(1, 4));
            hx += hw - 1;    // casas vizinhas dividem a parede
            i++;
        }
    }

    static void Casa(int x0, int chao, int w, int andares)
    {
        var rng = WorldGen.genRand;
        int h = andares * 8;
        int topo = chao - h;
        for (int x = x0; x < x0 + w; x++)
            for (int y = topo; y < chao; y++)
            {
                if (!GeracaoDimensoes.Dentro(x, y, 6)) continue;
                Tile t = Main.tile[x, y];
                bool lado = x == x0 || x == x0 + w - 1;
                bool borda = lado || y == topo;
                bool porta = lado && y >= chao - 4;
                bool janela = !borda && (y - topo) % 8 >= 3 && (y - topo) % 8 <= 4 && (x - x0) % 5 == 2;
                if (borda && !porta)
                    t.ResetToType(rng.Next(100) < 8 ? TileID.CobaltBrick : TileID.BlueDungeonBrick);
                else
                {
                    t.ClearTile();
                    t.LiquidAmount = 0;
                    t.WallType = janela ? WallID.Glass : WallID.BlueDungeonUnsafe;
                }
            }
        // andares de plataforma com um vão para subir
        for (int a = 1; a < andares; a++)
        {
            int y = chao - a * 8;
            int vao = rng.Next(x0 + 2, Math.Max(x0 + 3, x0 + w - 5));
            for (int x = x0 + 1; x < x0 + w - 1; x++)
                if (x < vao || x > vao + 2) WorldGen.PlaceTile(x, y, TileID.Platforms, true, true, -1, 6);
        }
        // telhado: em ponta ou reto com ameias
        if (rng.Next(100) < 60)
        {
            for (int k = 0; k <= w / 2; k++)
                for (int x = x0 + k; x <= x0 + w - 1 - k; x++)
                    if (x == x0 + k || x == x0 + w - 1 - k || rng.Next(100) < 92)
                        GeracaoDimensoes.Por(x, topo - 1 - k, TileID.BlueDungeonBrick);
        }
        else
            for (int x = x0; x < x0 + w; x += 2) GeracaoDimensoes.Por(x, topo - 1, TileID.BlueDungeonBrick);
        // móveis por andar
        for (int a = 0; a < andares; a++)
        {
            int piso = chao - a * 8 - 1;             // linha logo acima do chão do andar
            bool seco = piso < NivelAgua;
            int meio = x0 + w / 2;
            WorldGen.PlaceTile(meio, piso, TileID.Tables, true, false, -1, 0);
            WorldGen.PlaceTile(meio + 2, piso, TileID.Chairs, true, false, -1, 0);
            if (w >= 15 && rng.Next(100) < 55) WorldGen.PlaceTile(x0 + 3, piso, TileID.Bookcases, true, false, -1, 0);
            if (rng.Next(100) < 40) WorldGen.PlaceTile(x0 + w - 5, piso, TileID.Beds, true, false, -1, 0);
            else if (rng.Next(100) < 40) WorldGen.PlaceTile(x0 + w - 4, piso, TileID.Dressers, true, false, -1, 0);
            if (a == andares - 1 && rng.Next(100) < 30) WorldGen.PlaceTile(x0 + 2, piso, TileID.GrandfatherClocks, true, false, -1, 0);
            if (seco)
            {
                WorldGen.PlaceTile(meio, piso - 2, TileID.Candles, true, false, -1, 0);
                if (rng.Next(100) < 40) WorldGen.PlaceTile(meio, chao - (a + 1) * 8 + 1, TileID.Chandeliers, true, false, -1, 0);
            }
            if (rng.Next(100) < 50) WorldGen.PlaceTile(x0 + 1 + rng.Next(Math.Max(1, w - 2)), chao - (a + 1) * 8 + 1, TileID.Cobweb, true, false);
        }
        if (rng.Next(100) < 30) GeracaoDimensoes.Bau(x0 + 2, chao - 1, 17, Montar(EstiloTeceloes), 6);
        WorldGen.PlacePot(x0 + w - 3, chao - 1, 28, 9 + rng.Next(3));
        // ruína: um rombo no telhado ou numa parede
        if (rng.Next(100) < 35)
        {
            int bx = rng.Next(x0 + 1, Math.Max(x0 + 2, x0 + w - 4)), by = topo - 2 + rng.Next(0, Math.Max(1, h / 2));
            for (int x = bx; x < bx + 3; x++)
                for (int y = by; y < by + 4; y++)
                    if (Main.tile[x, y].HasTile && !Main.tileFrameImportant[Main.tile[x, y].TileType]) GeracaoDimensoes.Limpar(x, y);
        }
    }

    // torre de sino: 11 de largura, sobe bem acima da água; por dentro, plataformas com vãos alternados e cordas
    static void TorreDeSino(int x0, int chao)
    {
        var rng = WorldGen.genRand;
        const int W = 11;
        int topo = NivelAgua - rng.Next(40, 63);
        for (int x = x0; x < x0 + W; x++)
            for (int y = topo; y < chao; y++)
            {
                if (!GeracaoDimensoes.Dentro(x, y, 6)) continue;
                Tile t = Main.tile[x, y];
                bool lado = x == x0 || x == x0 + W - 1;
                bool sino = y < topo + 9;                                   // campanário: arcos abertos
                bool arco = sino && lado && y > topo + 2 && y < topo + 7;
                bool porta = lado && y >= chao - 4;
                bool janela = !lado && (y - topo) % 9 == 4 && (x - x0) % 4 == 1 && !sino;
                if ((lado || y == topo) && !porta && !arco)
                    t.ResetToType(rng.Next(100) < 10 ? TileID.CobaltBrick : TileID.BlueDungeonBrick);
                else
                {
                    t.ClearTile();
                    t.LiquidAmount = 0;
                    t.WallType = janela ? WallID.Glass : (sino ? (ushort)0 : WallID.BlueDungeonUnsafe);
                }
            }
        // plataformas a cada 7 com vão alternado e corda passando pelo vão até a plataforma de cima
        bool esquerda = true;
        for (int y = chao - 7; y > topo + 9; y -= 7)
        {
            int vao = esquerda ? x0 + 1 : x0 + W - 4;
            for (int x = x0 + 1; x < x0 + W - 1; x++)
                if (x < vao || x > vao + 2) WorldGen.PlaceTile(x, y, TileID.Platforms, true, true, -1, 6);
            GeracaoDimensoes.Corda(vao + 1, y - 6, y + 6);
            esquerda = !esquerda;
        }
        // o piso do campanário e o "sino" (um lustre no meio)
        for (int x = x0 + 1; x < x0 + W - 1; x++) WorldGen.PlaceTile(x, topo + 9, TileID.Platforms, true, true, -1, 6);
        WorldGen.PlaceTile(x0 + W / 2, topo + 1, TileID.Chandeliers, true, false, -1, 0);
        // telhado em ponta com agulha de cobalto
        for (int k = 0; k <= W / 2 + 1; k++)
            for (int x = x0 - 1 + k; x <= x0 + W - k; x++)
                GeracaoDimensoes.Por(x, topo - 1 - k, TileID.BlueDungeonBrick);
        for (int y = topo - W / 2 - 6; y < topo - W / 2 - 1; y++) GeracaoDimensoes.Por(x0 + W / 2, y, TileID.CobaltBrick);
    }

    // ---------------------------------------------------------------- dormitórios
    // três salões compridos sob a margem direita, ligados por escadas; o de baixo é largo e alto (arena)
    static void ErguerDormitorios(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Arrumando os dormitórios dos Tecelões";
        var rng = WorldGen.genRand;
        Rectangle d = Dormitorios;
        var saloes = new[]
        {
            new Rectangle(d.Left + 6, d.Top + 4, d.Width - 12, 15),
            new Rectangle(d.Left + 6, d.Top + 26, d.Width - 12, 15),
            new Rectangle(d.Left + 2, d.Top + 48, d.Width - 4, 27),
        };
        // bloco de tijolo em volta de tudo
        for (int x = d.Left; x < d.Right; x++)
            for (int y = d.Top; y < d.Bottom; y++)
            {
                GeracaoDimensoes.Por(x, y, TileID.BlueDungeonBrick);
                Main.tile[x, y].WallType = WallID.BlueDungeonUnsafe;
                Main.tile[x, y].LiquidAmount = 0;
            }
        for (int s = 0; s < saloes.Length; s++)
        {
            Rectangle r = saloes[s];
            for (int x = r.Left; x < r.Right; x++)
                for (int y = r.Top; y < r.Bottom; y++)
                    GeracaoDimensoes.Limpar(x, y);
            int chao = r.Bottom;
            // pilares (o salão de baixo só tem nas pontas, para a luta)
            for (int x = r.Left + 14; x < r.Right - 14; x += 30)
            {
                if (s == 2 && x > r.Left + 30 && x < r.Right - 30) continue;
                for (int y = r.Top; y < r.Bottom; y++) { GeracaoDimensoes.Por(x, y, TileID.CobaltBrick); GeracaoDimensoes.Por(x + 1, y, TileID.CobaltBrick); }
            }
            // fileiras de camas de pedra
            for (int x = r.Left + 3; x < r.Right - 7; x += 8)
            {
                if (s == 2 && x > r.Left + 28 && x < r.Right - 34) continue;
                bool livre = true;
                for (int k = 0; k < 5; k++) if (GeracaoDimensoes.Solido(x + k, chao - 1) || GeracaoDimensoes.Solido(x + k, chao - 3)) livre = false;
                if (!livre) continue;
                GeracaoDimensoes.CamaDePedra(x, chao, 6);
                if (rng.Next(100) < 25 && !Main.tile[x + 2, chao - 3].HasTile) WorldGen.PlaceTile(x + 2, chao - 3, TileID.Candles, true, false, -1, 0);
            }
            GeracaoDimensoes.Teias(r, s == 2 ? 70 : 55);
            for (int x = r.Left; x < r.Right; x++)
                if (rng.Next(100) < 30 && !Main.tile[x, r.Top].HasTile) WorldGen.PlaceTile(x, r.Top, TileID.Cobweb, true, false);
            for (int x = r.Left + 20; x < r.Right - 20; x += 40)
                WorldGen.PlaceTile(x, r.Top, TileID.Chandeliers, true, false, -1, 0);
            if (s < 2) GeracaoDimensoes.Bau(rng.NextBool() ? r.Left + 2 : r.Right - 4, chao - 1, 17, Montar(EstiloTeceloes), 6);
        }
        // escadas: salão 1 → 2 na ponta direita, 2 → 3 na esquerda
        Escada(saloes[0].Right - 8, saloes[0].Bottom - 1, saloes[1].Top + 1);
        Escada(saloes[1].Left + 4, saloes[1].Bottom - 1, saloes[2].Top + 1);
        // entrada pela margem: uma portaria com telhado e um poço com plataformas até o primeiro salão
        int px = d.Left + 26;
        int sup = Superficie(px);
        for (int x = px - 8; x <= px + 8; x++)
            for (int y = sup - 12; y < sup; y++)
            {
                bool borda = x == px - 8 || x == px + 8 || y == sup - 12;
                bool porta = (x == px - 8 || x == px + 8) && y >= sup - 4;
                if (borda && !porta) GeracaoDimensoes.Por(x, y, TileID.BlueDungeonBrick);
                else { GeracaoDimensoes.Limpar(x, y); Main.tile[x, y].WallType = WallID.BlueDungeonUnsafe; }
            }
        for (int k = 0; k <= 9; k++)
            for (int x = px - 9 + k; x <= px + 9 - k; x++)
                GeracaoDimensoes.Por(x, sup - 13 - k, TileID.BlueDungeonBrick);
        GeracaoDimensoes.Poco(px - 1, sup, saloes[0].Top + 1, 6);
        WorldGen.PlaceTile(px - 5, sup - 1, TileID.Candles, true, false, -1, 0);
        WorldGen.PlaceTile(px + 5, sup - 1, TileID.Candles, true, false, -1, 0);
        // do salão de baixo, um poço seco com corda até o Leito dos Pesadelos
        int cx = d.Right - 40;
        for (int y = saloes[2].Bottom; y < Leito.Top + 20; y++)
            for (int dx = -1; dx <= 2; dx++)
            {
                GeracaoDimensoes.Limpar(cx + dx, y);
                Main.tile[cx + dx, y].WallType = WallID.Cave2Unsafe;
            }
        GeracaoDimensoes.Corda(cx, saloes[2].Bottom, Leito.Top + 20);
        GeracaoDimensoes.Oco(cx, Leito.Top + 22, 10, 5, WallID.Cave2Unsafe, false);
    }

    static void Escada(int x, int yTopo, int yFundo)
    {
        for (int y = yTopo; y <= yFundo; y++)
            for (int dx = 0; dx < 4; dx++) GeracaoDimensoes.Limpar(x + dx, y);
        for (int y = yTopo + 1; y < yFundo; y += 5)
            for (int dx = 0; dx < 4; dx++) WorldGen.PlaceTile(x + dx, y, TileID.Platforms, true, true, -1, 6);
    }

    // Cripta dos Tecelões: uma masmorra de tijolo azul debaixo da margem esquerda, com poço de entrada
    static void Cripta(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Selando a cripta dos Tecelões";
        int cx = 150;
        int sup = Superficie(cx);
        GeracaoDimensoes.Masmorra(cx - 50, sup + 36, 4, 3, EstiloTeceloes, out Point entrada);
        GeracaoDimensoes.Poco(entrada.X, sup - 6, entrada.Y + 1, 6);
        for (int dx = -3; dx <= 4; dx++)
        {
            GeracaoDimensoes.Por(entrada.X + dx, sup - 7, TileID.BlueDungeonBrick);
            if (dx == -3 || dx == 4) for (int y = sup - 7; y < sup; y++) GeracaoDimensoes.Por(entrada.X + dx, y, TileID.BlueDungeonBrick);
        }
        WorldGen.PlaceTile(entrada.X - 2, sup - 1, TileID.Torches, true, false, -1, 9);
        WorldGen.PlaceTile(entrada.X + 3, sup - 1, TileID.Torches, true, false, -1, 9);
    }

    // a água do lago entra em tudo que está aberto para ele (casas pelas portas e janelas, torres, ruas)
    static void Agua(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Enchendo a água parada";
        int yMax = NivelAgua + 90;
        var fila = new Queue<Point>();
        var visto = new HashSet<int>();
        for (int x = LagoX0; x <= LagoX1; x++)
            if (!Main.tile[x, NivelAgua].HasTile || !Main.tileSolid[Main.tile[x, NivelAgua].TileType])
            {
                fila.Enqueue(new Point(x, NivelAgua));
                visto.Add(x * 1000 + NivelAgua);
            }
        int[] dxs = { 1, -1, 0, 0 }, dys = { 0, 0, 1, -1 };
        while (fila.Count > 0)
        {
            Point p = fila.Dequeue();
            Tile t = Main.tile[p.X, p.Y];
            t.LiquidType = LiquidID.Water;
            t.LiquidAmount = 255;
            for (int k = 0; k < 4; k++)
            {
                int nx = p.X + dxs[k], ny = p.Y + dys[k];
                if (nx < LagoX0 - 40 || nx > LagoX1 + 40 || ny < NivelAgua || ny > yMax) continue;
                if (!visto.Add(nx * 1000 + ny)) continue;
                Tile n = Main.tile[nx, ny];
                if (n.HasTile && Main.tileSolid[n.TileType] && !Main.tileSolidTop[n.TileType]) continue;
                fila.Enqueue(new Point(nx, ny));
            }
        }
    }

    // bolsões com Fio do Véu, fechados pelo Selo da Lua, no Leito e nas Raízes
    static void Bolsoes(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Escondendo fios do Véu";
        var rng = WorldGen.genRand;
        ushort selo = (ushort)ModContent.TileType<SeloDaLua>();
        int fio = global::Ruptura.Content.Biomas.MineriosChefes.Tile(global::Ruptura.Content.Biomas.MineriosChefes.Def(global::Ruptura.Content.Gerados.Origem.TearVazio));
        ushort pedra = (ushort)ModContent.TileType<global::Ruptura.Content.Biomas.PedraDoTear>();
        foreach (Rectangle r in new[] { Leito, Raizes })
            for (int n = 0, feitos = 0; n < 40 && feitos < 3; n++)
            {
                int cx = rng.Next(r.Left + 60, r.Right - 60), cy = rng.Next(r.Top + 14, r.Bottom - 14);
                if (Math.Abs(cy - FaixaA0) < 18 || passagens.Exists(px => Math.Abs(px - cx) < 30)) continue;
                GeracaoDimensoes.Bolsao(cx, cy, rng.Next(9, 13), rng.Next(6, 9), selo, fio, pedra, WallID.Cave7Unsafe);
                feitos++;
            }
    }

    static void Chegada(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Preparando a margem";
        int chao = Superficie(ChegadaX);
        for (int x = ChegadaX - 6; x <= ChegadaX + 6; x++)
        {
            for (int y = chao - 12; y < chao; y++)
                Main.tile[x, y].ClearEverything();
            for (int y = chao; y < chao + 8; y++)
                Main.tile[x, y].ResetToType(y == chao ? TileID.MushroomGrass : TileID.Mud);
        }
        Main.spawnTileX = ChegadaX;
        Main.spawnTileY = chao - 1;
    }

    // vasos e baús pelas cavernas, as estruturas da história e os cadernos nos baús de cima
    static void Tesouros(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Escondendo tesouros";
        var rasas = new Rectangle(45, 206, Main.maxTilesX - 90, Leito.Top - 214);
        GeracaoDimensoes.VasosNasCavernas(rasas, 50, 9, 3);
        GeracaoDimensoes.VasosNasCavernas(Leito, 60, 9, 3);
        GeracaoDimensoes.VasosNasCavernas(Raizes, 50, 9, 3);
        Baus(rasas, 7, EstiloTeceloes);
        Baus(Leito, 8, EstiloTeceloes);
        Baus(Raizes, 7, EstiloRaizes);
        int cx = ChegadaX + 115;
        global::Ruptura.Common.Historia.EstruturasHistoria.Campanario(cx, Superficie(cx));
        int dx = 1075;
        global::Ruptura.Common.Historia.EstruturasHistoria.CupulaDosDormentes(dx, Fundo(dx));
        // os cadernos só vão para baús da superfície e do Leito (as Raízes ficam fechadas até o hardmode)
        global::Ruptura.Common.Historia.EstruturasHistoria.CadernosNosBaus(new Rectangle(0, 0, Main.maxTilesX, Leito.Bottom), 11, 4, 7);
    }

    static void Baus(Rectangle area, int quantos, GeracaoDimensoes.Estilo e)
    {
        var rng = WorldGen.genRand;
        for (int tent = 0, feitos = 0; tent < 900 && feitos < quantos; tent++)
        {
            int x = rng.Next(area.Left, area.Right), y = rng.Next(area.Top, area.Bottom);
            if (GeracaoDimensoes.Solido(x, y) || !GeracaoDimensoes.Solido(x, y + 1) || !GeracaoDimensoes.Solido(x + 1, y + 1)) continue;
            if (Main.tile[x, y].LiquidAmount > 0 || TileLoader.GetTile(Main.tile[x, y + 1].TileType) is SeloDoVeu) continue;
            if (GeracaoDimensoes.Bau(x, y, 17, Montar(e), 6)) feitos++;
        }
    }

    // O progresso vale dos dois lados da Fenda (a Ferromandíbula e os chefes do mod, a etapa do jogo e o modo)
    public override void SaveCarriedData(TagCompound tag)
    {
        tag["downedFerromandibula"] = RupturaWorldSystem.DownedFerromandibula;
        tag["derrotados"] = new List<string>(RupturaWorldSystem.Derrotados);
        tag["boss1"] = NPC.downedBoss1;
        tag["boss2"] = NPC.downedBoss2;
        tag["boss3"] = NPC.downedBoss3;
        tag["hardMode"] = Main.hardMode;
        tag["plantera"] = NPC.downedPlantBoss;
        tag["moonlord"] = NPC.downedMoonlord;
        tag["modo"] = RupturaWorldSystem.ModoDificuldade;
    }

    public override void LoadCarriedData(TagCompound tag)
    {
        RupturaWorldSystem.DownedFerromandibula |= tag.GetBool("downedFerromandibula");
        if (tag.ContainsKey("derrotados"))
            foreach (string c in tag.GetList<string>("derrotados")) RupturaWorldSystem.Derrotados.Add(c);
        NPC.downedBoss1 |= tag.GetBool("boss1");
        NPC.downedBoss2 |= tag.GetBool("boss2");
        NPC.downedBoss3 |= tag.GetBool("boss3");
        Main.hardMode |= tag.GetBool("hardMode");
        NPC.downedPlantBoss |= tag.GetBool("plantera");
        NPC.downedMoonlord |= tag.GetBool("moonlord");
        if (tag.ContainsKey("modo")) RupturaWorldSystem.ModoDificuldade = tag.GetInt("modo");
    }

    public override void Update()
    {
        Main.dayTime = false;
        Main.time = 16200.0;
    }

    public override void PostWorldReady() => Main.NewText(Boasvindas.Value, 120, 160, 255);
}

// No Sonho, a chuva cai para cima: gotas sobem do chão até o céu enquanto o jogador está perto da superfície.
public class SonhoAfogadoPlayer : ModPlayer
{
    public override void PostUpdate()
    {
        if (Main.dedServ || Player.whoAmI != Main.myPlayer || Main.gameMenu) return;
        bool aqui;
        try { aqui = SubworldLoader.IsActive<SonhoAfogado>(); } catch (Exception) { aqui = false; }
        if (!aqui || Player.Center.Y > SonhoAfogado.Leito.Top * 16f) return;
        if (!Main.rand.NextBool(2)) return;
        Vector2 o = Main.screenPosition + new Vector2(Main.rand.NextFloat(-60f, Main.screenWidth + 60f), Main.screenHeight + Main.rand.NextFloat(0f, 40f));
        Vfx.Soltar(Vfx.PFaisca, o, new Vector2(0f, -Main.rand.NextFloat(8f, 13f)), new Color(140, 180, 255) * 0.6f,
            Main.rand.NextFloat(9f, 14f), Main.rand.Next(60, 90), 0f, 1f);
    }
}
