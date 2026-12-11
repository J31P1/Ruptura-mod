using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Ruptura.Common.Systems;
using Ruptura.Content.Biomas;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.IO;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.WorldBuilding;

namespace Ruptura.Content.Subworlds;

// A Forja Sem Sol, dimensão do hardmode: a fundição onde os Tecelões forjavam as agulhas do Véu, ainda ligada.
// 0.8.0n: fixa por mundo e maior. Uma fábrica em quatro andares cavada na escória, ligados por elevadores (poços com
// cordas) e cortados por rios de metal com esteiras por cima: o salão da chegada com a câmara do Ferreiro no fim,
// a linha de montagem, a fundição e os poços de fundição. Entre os andares ficam as oficinas. Embaixo, as Minas do
// Ferro Cego (abertas), o Fundo da Escória (atrás do Selo dos Mecânicos) e a Câmara da Engrenagem (Selo da Plantera).
public class ForjaSemSol : ModSubworld
{
    public static LocalizedText Boasvindas { get; private set; }

    public override int Width => 1600;
    public override int Height => 700;
    public override bool Persistent => true;
    public override bool ShowLoadingScreen => true;

    public override List<GenPass> GenerationTasks => new()
    {
        new PassLegacy("Escoria", Escoria),
        new PassLegacy("Tuneis de Escoria", Tuneis),
        new PassLegacy("Andares da Fabrica", Andares),
        new PassLegacy("Rios de Metal", Rios),
        new PassLegacy("Maquinas", Maquinas),
        new PassLegacy("Pocos de Fundicao", PocosDeFundicao),
        new PassLegacy("Oficinas", Oficinas),
        new PassLegacy("Minas do Ferro Cego", CamadaMinas),
        new PassLegacy("Fundo da Escoria", CamadaFundo),
        new PassLegacy("Selos do Veu", Selos),
        new PassLegacy("Elevadores", Elevadores),
        new PassLegacy("Camara do Ferreiro", Camara),
        new PassLegacy("Camara da Engrenagem", CamaraDaEngrenagem),
        new PassLegacy("Bolsoes do Veu", Bolsoes),
        new PassLegacy("Minas do Ferro Cego (bioma)", BiomasSubGen.Minas),
        new PassLegacy("Fundo da Escoria (bioma)", BiomasSubGen.Fundo),
        new PassLegacy("Chegada", Chegada),
        new PassLegacy("Tesouros", Tesouros),
    };

    public override void SetStaticDefaults() => Boasvindas = this.GetLocalization("Boasvindas");

    // ---- mapa (1600x700)
    const int ChegadaX = 70;
    static int ArenaX0 => Main.maxTilesX - 210;
    static int ArenaX1 => Main.maxTilesX - 50;

    // os quatro andares: linha do chão e altura de cada um (o 0 é o salão da chegada)
    // O jogador não alcança as 41 linhas e colunas da borda do mapa: tudo que se pisa fica entre y 45 e y 655.
    static readonly int[] BaseAndar = { 120, 182, 244, 308 };
    static readonly int[] AlturaAndar = { 40, 32, 32, 34 };
    public static Rectangle Minas => new(50, 330, Main.maxTilesX - 100, 100);         // Minas do Ferro Cego (abertas)
    public const int FaixaM0 = 435, FaixaM1 = 440;                                    // Selo dos Mecânicos
    public static Rectangle FundoEscoria => new(50, 446, Main.maxTilesX - 100, 84);   // Fundo da Escória
    public const int FaixaP0 = 535, FaixaP1 = 540;                                    // Selo da Plantera

    static readonly List<int> passagens = new();

    // linha do chão e do teto de cada andar: ondulações suaves, sem degraus
    static double Ruido(int x, double f) => Math.Sin(x / (37.0 * f)) * 0.6 + Math.Sin(x / (13.0 * f) + 1.3) * 0.3 + Math.Sin(x / (91.0 * f) + 4.1);
    static int ChaoAndar(int k, int x) => BaseAndar[k] + (int)(Ruido(x + k * 300, 1.0) * 4);
    static int TetoAndar(int k, int x) => BaseAndar[k] - AlturaAndar[k] + (int)(Ruido(x + 500 + k * 200, 1.3) * 5);
    static int Chao(int x) => ChaoAndar(0, x);
    static int Teto(int x) => TetoAndar(0, x);

    static void Por(int x, int y, int tipo)
    {
        if (!WorldGen.InWorld(x, y, 2)) return;
        Main.tile[x, y].ResetToType((ushort)tipo);
    }

    static void Limpar(int x, int y)
    {
        if (!WorldGen.InWorld(x, y, 2)) return;
        Tile t = Main.tile[x, y];
        t.ClearTile();
        t.LiquidAmount = 0;
    }

    static bool Lava(int x, int y) => WorldGen.InWorld(x, y, 2) && Main.tile[x, y].LiquidAmount > 0;

    static GeracaoDimensoes.Estilo EstiloForja => new()
    {
        Tijolo = (ushort)ModContent.TileType<TijoloDaForja>(), Detalhe = (ushort)ModContent.TileType<ChapaDeAco>(), Parede = WallID.ObsidianBackUnsafe,
        Plataforma = 13, Bau = 3, Vaso0 = 12, Tocha = 7,
        Premios = new() { (ItemID.LavaCharm, 1, 1), (ItemID.ObsidianRose, 1, 1), (ItemID.MagmaStone, 1, 1), (ItemID.FlameWakerBoots, 1, 1), (ItemID.Sunfury, 1, 1) },
        Saque = new()
        {
            (ItemID.GreaterHealingPotion, 2, 5), (ItemID.InfernoPotion, 1, 2), (ItemID.ObsidianSkinPotion, 1, 3), (ItemID.WrathPotion, 1, 2),
            (ItemID.HellstoneBar, 5, 12), (ItemID.CobaltBar, 5, 10), (ItemID.MythrilBar, 4, 9), (ItemID.AdamantiteBar, 3, 7),
            (ItemID.GoldCoin, 3, 9), (ItemID.SoulofNight, 2, 5), (ItemID.SoulofLight, 2, 5), (ItemID.Wire, 30, 80),
        },
    };

    // baús do Fundo da Escória: só se alcançam depois dos três mecânicos
    static GeracaoDimensoes.Estilo EstiloFundo => new()
    {
        Tijolo = (ushort)ModContent.TileType<TijoloDaForja>(), Detalhe = (ushort)ModContent.TileType<ChapaDeAco>(), Parede = WallID.ObsidianBackUnsafe,
        Plataforma = 13, Bau = 3, Vaso0 = 12, Tocha = 7,
        Premios = new() { (ItemID.HelFire, 1, 1), (ItemID.FireGauntlet, 1, 1), (ItemID.LavaWaders, 1, 1), (ItemID.MoltenQuiver, 1, 1), (ItemID.InfernoFork, 1, 1) },
        Saque = new()
        {
            (ItemID.GreaterHealingPotion, 3, 6), (ItemID.HallowedBar, 3, 8), (ItemID.SoulofMight, 2, 5), (ItemID.SoulofSight, 2, 5),
            (ItemID.SoulofFright, 2, 5), (ItemID.AdamantiteBar, 4, 8), (ItemID.TitaniumBar, 4, 8), (ItemID.InfernoPotion, 1, 3),
            (ItemID.ObsidianSkinPotion, 2, 4), (ItemID.GoldCoin, 5, 12), (ItemID.Wire, 40, 100),
        },
    };

    static List<(int, int, int)> Montar(GeracaoDimensoes.Estilo e)
    {
        var l = new List<(int, int, int)> { e.Premios[WorldGen.genRand.Next(e.Premios.Count)] };
        l.AddRange(e.Saque);
        return l;
    }

    // ---------------------------------------------------------------- escória e túneis
    static void Escoria(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Assentando a escória";
        Main.worldSurface = 40;
        Main.rockLayer = 60;
        int rocha = ModContent.TileType<RochaDeEscoria>();
        for (int x = 0; x < Main.maxTilesX; x++)
        {
            for (int y = 0; y < Main.maxTilesY; y++)
            {
                Tile t = Main.tile[x, y];
                t.ResetToType((ushort)rocha);
                t.WallType = WallID.ObsidianBackUnsafe;
            }
            if (x % 100 == 0) progress.Set(x / (float)Main.maxTilesX);
        }
    }

    // túneis de escória por cima do salão e entre os andares, e as galerias de cima com poços até o salão
    static void Tuneis(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Rachando a escória";
        var rng = WorldGen.genRand;
        GeracaoDimensoes.Cavernas(new Rectangle(50, 48, ArenaX0 - 100, 26), 24, 6);
        for (int k = 0; k < 3; k++)
            GeracaoDimensoes.Cavernas(new Rectangle(60, BaseAndar[k] + 8, Main.maxTilesX - 120, BaseAndar[k + 1] - AlturaAndar[k + 1] - BaseAndar[k] - 16), 10, 0);
        for (int g = 0; g < 7; g++)
        {
            int x0 = 120 + g * (Main.maxTilesX - 420) / 7 + rng.Next(-10, 10);
            int w = rng.Next(60, 110);
            int y0 = Teto(x0) - rng.Next(17, 24);
            for (int x = x0; x < x0 + w; x++)
            {
                int alt = 10 + (int)(Math.Sin((x - x0) / (double)w * Math.PI) * 4) + (int)(Ruido(x, 0.6) * 1.5);
                for (int y = y0 - alt / 2; y < y0 + alt / 2; y++) Limpar(x, y);
            }
            int px = x0 + w / 2;
            for (int y = y0; y < Teto(px) + 2; y++)
                for (int x = px - 3; x <= px + 3; x++) Limpar(x, y);
            for (int y = y0 + 4; y < Teto(px); y += 6)
                for (int x = px - 3; x <= px + 3; x++) WorldGen.PlaceTile(x, y, TileID.Platforms, true, true, -1, 13);
        }
    }

    // ---------------------------------------------------------------- os andares
    static void Andares(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Abrindo os andares da fábrica";
        var rng = WorldGen.genRand;
        int minerio = ModContent.TileType<MinerioAcoSemSol>();
        for (int k = 0; k < 4; k++)
        {
            int x0 = 45, x1 = Main.maxTilesX - 45;
            for (int x = x0; x < x1; x++)
            {
                int c = ChaoAndar(k, x), t = TetoAndar(k, x);
                float borda = Math.Min(1f, Math.Min(x - x0, x1 - x) / 12f);
                int meio = (c + t) / 2;
                int c2 = meio + (int)((c - meio) * borda), t2 = meio - (int)((meio - t) * borda);
                for (int y = t2; y < c2; y++) Limpar(x, y);
            }
            // veios de Aço Sem Sol no chão e no teto de cada andar
            for (int n = 0; n < 50; n++)
            {
                int x = rng.Next(40, Main.maxTilesX - 40);
                int y = rng.NextBool() ? ChaoAndar(k, x) + rng.Next(4, 20) : TetoAndar(k, x) - rng.Next(4, 20);
                WorldGen.TileRunner(x, y, rng.Next(3, 6), rng.Next(4, 9), minerio);
            }
            progress.Set((k + 1) / 4f);
        }
    }

    // trechos do chão de cada andar viram canais de metal derretido, com basalto nas margens e esteiras por cima
    static void Rios(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Derretendo os rios de metal";
        var rng = WorldGen.genRand;
        int basalto = ModContent.TileType<BasaltoRachado>();
        for (int k = 0; k < 4; k++)
        {
            int x = 180 + rng.Next(0, 40);
            int fim = k == 0 ? ArenaX0 - 80 : Main.maxTilesX - 120;
            while (x < fim)
            {
                int w = rng.Next(16, 30) + (k == 2 ? 10 : 0);   // a fundição tem os rios mais largos
                int prof = rng.Next(6, 10);
                for (int dx = 0; dx < w; dx++)
                {
                    int cx = x + dx;
                    int c = ChaoAndar(k, cx);
                    float f = (float)Math.Sin(dx / (float)(w - 1) * Math.PI);
                    int d = Math.Max(2, (int)(prof * Math.Sqrt(f)));
                    for (int y = c; y < c + d; y++)
                    {
                        Limpar(cx, y);
                        Tile t = Main.tile[cx, y];
                        t.LiquidType = LiquidID.Lava;
                        t.LiquidAmount = 255;
                    }
                    for (int y = c + d; y < c + d + 3; y++) Por(cx, y, basalto);
                }
                for (int dx = -3; dx <= w + 2; dx++)
                    if (dx < 0 || dx >= w)
                        for (int y = ChaoAndar(k, x + dx); y < ChaoAndar(k, x + dx) + 4; y++) Por(x + dx, y, basalto);
                // esteira atravessando o rio, um pouco acima da lava
                int ponte = Math.Min(ChaoAndar(k, x - 1), ChaoAndar(k, x + w)) - 1;
                bool direita = rng.NextBool();
                for (int dx = -1; dx <= w; dx++)
                {
                    int bx = x + dx;
                    for (int y = ponte - 4; y < ponte; y++)
                        if (Main.tile[bx, y].LiquidAmount == 0) Limpar(bx, y);
                    Por(bx, ponte, direita ? TileID.ConveyorBeltRight : TileID.ConveyorBeltLeft);
                }
                x += w + rng.Next(60, 110);
            }
        }
    }

    // pilares, grades de vapor, correntes e, na linha de montagem, esteiras compridas no chão
    static void Maquinas(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Ligando as máquinas";
        var rng = WorldGen.genRand;
        int tijolo = ModContent.TileType<TijoloDaForja>(), aco = ModContent.TileType<ChapaDeAco>(), grade = ModContent.TileType<GradeDeVapor>();
        for (int k = 0; k < 4; k++)
        {
            int fim = k == 0 ? ArenaX0 - 20 : Main.maxTilesX - 60;
            for (int x = 110; x < fim; x += rng.Next(34, 52))
            {
                if (Lava(x, ChaoAndar(k, x) - 1) || Lava(x + 3, ChaoAndar(k, x + 3) - 1)) continue;
                int c = Math.Min(ChaoAndar(k, x), ChaoAndar(k, x + 3)), t = Math.Max(TetoAndar(k, x), TetoAndar(k, x + 3));
                for (int y = t; y < c; y++)
                    for (int dx = 0; dx < 4; dx++)
                        Por(x + dx, y, (y == t || y == c - 1 || y == t + 1) ? aco : tijolo);
                for (int y = c - 7; y < c - 1; y++)
                    for (int dx = 0; dx < 4; dx++) Limpar(x + dx, y);
            }
            for (int x = 90; x < fim; x += rng.Next(20, 32))
            {
                int c = ChaoAndar(k, x);
                if (Lava(x, c - 1) || !Main.tile[x, c].HasTile) continue;
                ushort tt = Main.tile[x, c].TileType;
                if (tt == TileID.ConveyorBeltLeft || tt == TileID.ConveyorBeltRight) continue;
                Por(x, c, grade);
                Por(x + 1, c, grade);
            }
            for (int x = 60; x < fim; x += rng.Next(9, 18))
            {
                int t = TetoAndar(k, x);
                int comp = rng.Next(4, 14);
                for (int y = t; y < t + comp; y++)
                    if (!Main.tile[x, y].HasTile) WorldGen.PlaceTile(x, y, TileID.Chain, true, true);
            }
            // linha de montagem (andar 1): esteiras longas trocando o chão, alternando o sentido
            if (k == 1)
                for (int x = 140; x < Main.maxTilesX - 160; x += rng.Next(90, 140))
                {
                    int w = rng.Next(36, 70);
                    bool dir = rng.NextBool();
                    for (int dx = 0; dx < w; dx++)
                    {
                        int bx = x + dx, c = ChaoAndar(k, bx);
                        if (Lava(bx, c - 1) || Lava(bx, c)) break;
                        Por(bx, c, dir ? TileID.ConveyorBeltRight : TileID.ConveyorBeltLeft);
                    }
                }
        }
    }

    // poços de fundição no andar de baixo: buracos fundos de lava com borda de aço e um cadinho pendurado em cima
    static void PocosDeFundicao(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Enchendo os poços de fundição";
        var rng = WorldGen.genRand;
        int aco = ModContent.TileType<ChapaDeAco>(), basalto = ModContent.TileType<BasaltoRachado>();
        for (int x = 160, feitos = 0; x < Main.maxTilesX - 180 && feitos < 6; x += rng.Next(150, 230))
        {
            int w = rng.Next(10, 15);
            bool livre = true;
            for (int dx = -2; dx < w + 2; dx++) if (Lava(x + dx, ChaoAndar(3, x + dx) - 1) || Lava(x + dx, ChaoAndar(3, x + dx))) livre = false;
            if (!livre) continue;
            int c = ChaoAndar(3, x + w / 2);
            for (int dx = -1; dx <= w; dx++)
                for (int y = c - 2; y < c + 14; y++)
                {
                    bool borda = dx == -1 || dx == w || y == c + 13;
                    if (borda) { Por(x + dx, y, y < c + 1 ? aco : basalto); continue; }
                    Limpar(x + dx, y);
                    if (y >= c + 2) { Tile t = Main.tile[x + dx, y]; t.LiquidType = LiquidID.Lava; t.LiquidAmount = 255; }
                }
            // cadinho: um bloco de aço preso por duas correntes
            int cy = TetoAndar(3, x + w / 2) + rng.Next(8, 14);
            for (int y = TetoAndar(3, x + w / 2); y < cy; y++)
            {
                if (!Main.tile[x + 2, y].HasTile) WorldGen.PlaceTile(x + 2, y, TileID.Chain, true, true);
                if (!Main.tile[x + w - 3, y].HasTile) WorldGen.PlaceTile(x + w - 3, y, TileID.Chain, true, true);
            }
            for (int dx = 2; dx <= w - 3; dx++) { Por(x + dx, cy, aco); Por(x + dx, cy + 1, dx == 2 || dx == w - 3 ? aco : basalto); }
            feitos++;
        }
    }

    // oficinas: salas entre os andares, com alçapão de plataforma no chão do andar de cima, móveis, plantas e baú
    static void Oficinas(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Montando as oficinas";
        var rng = WorldGen.genRand;
        int aco = ModContent.TileType<ChapaDeAco>(), tijolo = ModContent.TileType<TijoloDaForja>();
        for (int k = 0; k < 3; k++)
            for (int i = 0; i < 4; i++)
            {
                int xc = 180 + i * (Main.maxTilesX - 420) / 4 + k * 70 + rng.Next(-20, 21);
                for (int t = 0; t < 30 && (Lava(xc, ChaoAndar(k, xc) - 1) || Lava(xc + 2, ChaoAndar(k, xc + 2) - 1)); t++) xc += 4;
                int w = rng.Next(18, 27), h = 10;
                int topo = ChaoAndar(k, xc) + 7;
                if (topo + h + 4 > TetoAndar(k + 1, xc)) continue;
                int x0 = xc - w / 2;
                for (int x = x0 - 1; x <= x0 + w; x++)
                    for (int y = topo - 1; y <= topo + h; y++)
                    {
                        bool borda = x == x0 - 1 || x == x0 + w || y == topo - 1 || y == topo + h;
                        if (borda) { Por(x, y, y == topo + h ? aco : tijolo); continue; }
                        Limpar(x, y);
                        Main.tile[x, y].WallType = WallID.TinPlating;
                    }
                // alçapão: poço curto com plataformas, do chão do andar até a sala
                int c = ChaoAndar(k, xc);
                for (int y = c - 1; y < topo; y++)
                    for (int dx = 0; dx < 3; dx++) { Limpar(xc + dx, y); Main.tile[xc + dx, y].WallType = WallID.TinPlating; }
                for (int dx = 0; dx < 3; dx++)
                {
                    WorldGen.PlaceTile(xc + dx, c, TileID.Platforms, true, true, -1, 13);
                    WorldGen.PlaceTile(xc + dx, c + 4, TileID.Platforms, true, true, -1, 13);
                }
                Por(xc - 1, c, aco);
                Por(xc + 3, c, aco);
                // móveis: bancada, cadeira, estante com as plantas da agulha, bigorna e fornalha
                int piso = topo + h - 1;
                WorldGen.PlaceTile(x0 + 3, piso, TileID.Tables, true, false, -1, 0);
                WorldGen.PlaceTile(x0 + 5, piso, TileID.Chairs, true, false, -1, 0);
                WorldGen.PlaceTile(x0 + w - 4, piso, TileID.Bookcases, true, false, -1, 0);
                WorldGen.PlaceTile(x0 + w / 2 + 2, piso, TileID.Anvils, true, false, -1, 0);
                if (rng.Next(100) < 60) WorldGen.PlaceTile(x0 + w / 2 - 3, piso, TileID.Furnaces, true, false, -1, 0);
                WorldGen.PlaceTile(x0 + 1, topo + 2, TileID.Torches, true, false, -1, 7);
                WorldGen.PlaceTile(x0 + w - 2, topo + 2, TileID.Torches, true, false, -1, 7);
                if (rng.Next(100) < 65) GeracaoDimensoes.Bau(x0 + w / 2 - 1, piso, 3, Montar(EstiloForja), rng.Next(5, 8));
                WorldGen.PlacePot(x0 + 1, piso, 28, 12 + rng.Next(3));
            }
    }

    // ---- as camadas de baixo. Aqui ficam as cavernas e os minérios; o tema de cada bioma vem por cima delas.
    static void CamadaMinas(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Escavando as Minas do Ferro Cego";
        var rng = WorldGen.genRand;
        Rectangle r = Minas;
        GeracaoDimensoes.Cavernas(r, 60, 20);
        int minerio = ModContent.TileType<MinerioAcoSemSol>();
        for (int n = 0; n < 70; n++)
            WorldGen.TileRunner(rng.Next(r.Left, r.Right), rng.Next(r.Top, r.Bottom), rng.Next(3, 6), rng.Next(4, 9), n % 3 == 0 ? TileID.Iron : n % 3 == 1 ? TileID.Lead : minerio);
        // do andar de baixo para as minas: três poços abertos com corda
        foreach (int x0 in new[] { 300, 800, 1250 })
        {
            int x = x0 + rng.Next(-30, 31);
            for (int t = 0; t < 30 && Lava(x, ChaoAndar(3, x) - 1); t++) x += 5;
            int c = ChaoAndar(3, x);
            for (int y = c; y < r.Top + 16; y++)
                for (int dx = 0; dx < 4; dx++) Limpar(x + dx, y);
            GeracaoDimensoes.Corda(x + 1, c, r.Top + 16);
            GeracaoDimensoes.Oco(x + 2, r.Top + 18, 9, 5, WallID.ObsidianBackUnsafe, false);
            for (int dx = 0; dx < 4; dx++) WorldGen.PlaceTile(x + dx, c, TileID.Platforms, true, true, -1, 13);
        }
    }

    static void CamadaFundo(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Afundando o Fundo da Escória";
        var rng = WorldGen.genRand;
        Rectangle r = FundoEscoria;
        GeracaoDimensoes.Cavernas(r, 50, 18);
        int basalto = ModContent.TileType<BasaltoRachado>();
        for (int n = 0; n < 34; n++)
        {
            int x = rng.Next(r.Left, r.Right), y = rng.Next(r.Top + 10, r.Bottom);
            if (GeracaoDimensoes.Solido(x, y)) continue;
            for (int dy = 0; dy < 5; dy++)
                for (int dx = -5; dx <= 5; dx++)
                {
                    if (!GeracaoDimensoes.Dentro(x + dx, y + dy, 6)) continue;
                    Tile t = Main.tile[x + dx, y + dy];
                    if (!t.HasTile) { t.LiquidType = LiquidID.Lava; t.LiquidAmount = 255; }
                    else t.ResetToType((ushort)basalto);
                }
        }
        for (int n = 0; n < 60; n++)
            WorldGen.TileRunner(rng.Next(r.Left, r.Right), rng.Next(r.Top, r.Bottom), rng.Next(3, 6), rng.Next(4, 8), n % 2 == 0 ? TileID.Hellstone : ModContent.TileType<MinerioAcoSemSol>());
    }

    // o véu entre as camadas: dos Mecânicos sob as Minas e da Plantera sobre a Câmara da Engrenagem
    static void Selos(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Costurando o véu entre as camadas";
        var rng = WorldGen.genRand;
        ushort mec = (ushort)ModContent.TileType<SeloDosMecanicos>();
        GeracaoDimensoes.Faixa(FaixaM0, FaixaM1, mec);
        passagens.Clear();
        foreach (int x0 in new[] { 240, 620, 1000, 1360 })
        {
            int x = x0 + rng.Next(-30, 31);
            passagens.Add(x);
            GeracaoDimensoes.Passagem(x, Minas.Bottom - 14, FundoEscoria.Top + 14, FaixaM0, FaixaM1, 4, mec, WallID.ObsidianBackUnsafe, false);
        }
        GeracaoDimensoes.Faixa(FaixaP0, FaixaP1, (ushort)ModContent.TileType<SeloDaPlantera>());
    }

    // elevadores: poços largos entre um andar e o de baixo, com duas cordas, moldura de aço e plataforma na boca
    static void Elevadores(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Instalando os elevadores";
        var rng = WorldGen.genRand;
        int aco = ModContent.TileType<ChapaDeAco>();
        for (int k = 0; k < 3; k++)
            for (int j = 0; j < 3; j++)
            {
                int x = 210 + j * 460 + k * 140 + rng.Next(-20, 21);
                if (k == 0 && x > ArenaX0 - 60) continue;
                for (int t = 0; t < 40; t++)
                {
                    bool seco = true;
                    for (int dx = -1; dx < 7; dx++)
                        if (Lava(x + dx, ChaoAndar(k, x + dx) - 1) || Lava(x + dx, ChaoAndar(k, x + dx)) || Lava(x + dx, ChaoAndar(k + 1, x + dx) - 1)) seco = false;
                    if (seco) break;
                    x += 6;
                }
                int topo = ChaoAndar(k, x + 3), fundo = TetoAndar(k + 1, x + 3) + 1;
                for (int y = topo - 1; y <= fundo + 1; y++)
                    for (int dx = 0; dx < 6; dx++) { Limpar(x + dx, y); Main.tile[x + dx, y].WallType = WallID.TinPlating; }
                for (int y = topo + 1; y <= fundo; y++) { Por(x - 1, y, aco); Por(x + 6, y, aco); }
                for (int dx = 0; dx < 6; dx++) WorldGen.PlaceTile(x + dx, topo, TileID.Platforms, true, true, -1, 13);
                // as cordas descem até o chão do andar de baixo, para ninguém cair do teto
                GeracaoDimensoes.Corda(x + 1, topo + 1, ChaoAndar(k + 1, x + 1) - 1);
                GeracaoDimensoes.Corda(x + 4, topo + 1, ChaoAndar(k + 1, x + 4) - 1);
                for (int y = topo + 1; y < topo + 8; y++)
                    if (!Main.tile[x + 2, y].HasTile) WorldGen.PlaceTile(x + 2, y, TileID.Chain, true, true);
            }
    }

    // câmara larga e plana para a luta com o Ferreiro, no fim do salão da chegada
    static void Camara(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Acendendo a câmara do Ferreiro";
        int aco = ModContent.TileType<ChapaDeAco>(), tijolo = ModContent.TileType<TijoloDaForja>(), grade = ModContent.TileType<GradeDeVapor>();
        int chao = Chao(ArenaX0), teto = chao - 70;
        for (int x = ArenaX0 - 4; x <= ArenaX1; x++)
        {
            for (int y = teto; y < chao; y++) Limpar(x, y);
            for (int y = chao; y < chao + 4; y++) Por(x, y, (x - ArenaX0) % 30 == 0 ? grade : aco);
            Por(x, teto - 1, tijolo);
            Main.tile[x, teto - 1].WallType = WallID.ObsidianBackUnsafe;
        }
        for (int x = ArenaX0 - 40; x < ArenaX0; x++)
        {
            int c = Chao(x), alvo = chao;
            int y0 = Math.Min(c, alvo) - 12;
            for (int y = y0; y < Math.Max(c, alvo); y++) Limpar(x, y);
            int yy = c + (alvo - c) * (x - (ArenaX0 - 40)) / 40;
            for (int y = yy; y < yy + 3; y++) Por(x, y, aco);
        }
        for (int fila = 1; fila <= 2; fila++)
        {
            int y = chao - fila * 16;
            for (int x = ArenaX0 + 8; x < ArenaX1 - 8; x++)
                if ((x - ArenaX0) % 26 < 18) WorldGen.PlaceTile(x, y, TileID.Platforms, true, true, -1, 13);
        }
    }

    // ---- câmara da Engrenagem Primeva: um salão enorme no fundo da Forja, onde a máquina fica presa no eixo.
    // Tem que caber a esfera inteira com os dentes girando e sobrar chão e plataformas para a luta.
    public static Rectangle CamaraEng => new(Main.maxTilesX / 2 - 96, 552, 192, 88);   // chão em y 640, dentro da área alcançável
    public static Vector2 CentroEngrenagem => new(CamaraEng.Center.X * 16f + 8f, (CamaraEng.Y + CamaraEng.Height * 0.47f) * 16f);
    public static bool NaCamaraDaEngrenagem(Player p)
    {
        Rectangle r = CamaraEng;
        return new Rectangle(r.X * 16, r.Y * 16, r.Width * 16, r.Height * 16).Contains(p.Center.ToPoint());
    }

    static void CamaraDaEngrenagem(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Montando a Engrenagem Primeva";
        int aco = ModContent.TileType<ChapaDeAco>(), tijolo = ModContent.TileType<TijoloDaForja>(), grade = ModContent.TileType<GradeDeVapor>();
        Rectangle r = CamaraEng;
        const int casca = 5;
        for (int x = r.Left - casca; x < r.Right + casca; x++)
            for (int y = r.Top - casca; y < r.Bottom + casca; y++)
            {
                if (!WorldGen.InWorld(x, y, 2)) continue;
                if (r.Contains(x, y))
                {
                    int dx = Math.Min(x - r.Left, r.Right - 1 - x), dy = Math.Min(y - r.Top, r.Bottom - 1 - y);
                    if (dx + dy < 12) { Por(x, y, tijolo); continue; }
                    Limpar(x, y);
                    Main.tile[x, y].WallType = (x / 6 + y / 6) % 2 == 0 ? WallID.ObsidianBackUnsafe : WallID.TinPlating;
                }
                else
                {
                    bool borda = x == r.Left - 1 || x == r.Right || y == r.Top - 1 || y == r.Bottom;
                    Por(x, y, borda ? aco : tijolo);
                }
            }
        for (int x = r.Left + 12; x < r.Right - 12; x++)
            Por(x, r.Bottom, (x - r.Left) % 24 < 2 ? grade : aco);
        for (int fila = 1; fila <= 5; fila++)
        {
            int y = r.Bottom - fila * 14;
            for (int x = r.Left + 8; x < r.Right - 8; x++)
            {
                if (Math.Abs(x - r.Center.X) < 34 + (fila == 3 ? 6 : 0)) continue;
                if ((x - r.Left + fila * 7) % 34 < 22 && !Main.tile[x, y].HasTile)
                    WorldGen.PlaceTile(x, y, TileID.Platforms, true, true, -1, 13);
            }
        }
        int cy = (int)(CentroEngrenagem.Y / 16f);
        for (int s = -1; s <= 1; s += 2)
            for (int k = 0; k < 14; k++)
                for (int dy = -2; dy <= 2; dy++)
                {
                    int x = s < 0 ? r.Left + k : r.Right - 1 - k;
                    if (Math.Abs(dy) == 2 && k > 9) continue;
                    Por(x, cy + dy, Math.Abs(dy) == 2 || k == 13 ? aco : tijolo);
                }
        for (int dx = -26; dx <= 26; dx += 13)
        {
            int comp = 6 + Math.Abs(dx) / 4;
            for (int y = r.Top; y < r.Top + comp; y++)
                if (!Main.tile[r.Center.X + dx, y].HasTile) WorldGen.PlaceTile(r.Center.X + dx, y, TileID.Chain, true, true);
        }
        for (int fila = 1; fila <= 5; fila += 2)
            for (int x = r.Left + 14; x < r.Right - 14; x += 22)
            {
                int y = r.Bottom - fila * 14;
                if (Main.tile[x, y].HasTile && Main.tile[x, y].TileType == TileID.Platforms && !Main.tile[x, y - 1].HasTile)
                    WorldGen.PlaceTile(x, y - 1, TileID.Torches, true, true, -1, 7);
            }
        // entrada: um poço revestido que desce do Fundo da Escória, atravessa o Selo da Plantera e chega no canto de cima
        ushort selo = (ushort)ModContent.TileType<SeloDaPlantera>();
        int px = r.Left + 22;
        int topo = FundoEscoria.Bottom - 12;
        GeracaoDimensoes.Oco(px + 1, topo - 2, 10, 5, WallID.ObsidianBackUnsafe, false);
        for (int y = topo; y <= r.Top + 12; y++)
            for (int dx = -4; dx <= 5; dx++)
            {
                int x = px + dx;
                if (r.Contains(x, y) && !Main.tile[x, y].HasTile) continue;
                bool miolo = dx >= -1 && dx <= 2;
                if (y >= FaixaP0 && y <= FaixaP1)
                {
                    // dentro da faixa: o miolo é selo com parede (vira vão), a borda é selo comum
                    Tile t = Main.tile[x, y];
                    t.ResetToType(selo);
                    t.WallType = miolo ? WallID.ObsidianBackUnsafe : (ushort)0;
                    continue;
                }
                if (miolo) { Limpar(x, y); Main.tile[x, y].WallType = WallID.ObsidianBackUnsafe; }
                else if (y > topo + 1) Por(x, y, tijolo);
            }
        for (int y = topo + 4; y <= r.Top + 12; y += 6)
        {
            if (y >= FaixaP0 - 1 && y <= FaixaP1 + 1) continue;
            for (int dx = -1; dx <= 2; dx++)
                if (!Main.tile[px + dx, y].HasTile) WorldGen.PlaceTile(px + dx, y, TileID.Platforms, true, true, -1, 13);
        }
        passagens.Add(px);
    }

    // bolsões com Fio do Véu, fechados pelo Selo da Lua, nas Minas e no Fundo
    static void Bolsoes(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Escondendo fios do Véu";
        var rng = WorldGen.genRand;
        ushort selo = (ushort)ModContent.TileType<SeloDaLua>();
        int fio = MineriosChefes.Tile(MineriosChefes.Def(global::Ruptura.Content.Gerados.Origem.TearVazio));
        ushort pedra = (ushort)ModContent.TileType<PedraDoTear>();
        foreach (Rectangle r in new[] { Minas, FundoEscoria })
            for (int n = 0, feitos = 0; n < 40 && feitos < 3; n++)
            {
                int cx = rng.Next(r.Left + 60, r.Right - 60), cy = rng.Next(r.Top + 14, r.Bottom - 14);
                if (Math.Abs(cy - FaixaM0) < 18 || Math.Abs(cy - FaixaP0) < 18 || passagens.Exists(px => Math.Abs(px - cx) < 30)) continue;
                GeracaoDimensoes.Bolsao(cx, cy, rng.Next(9, 13), rng.Next(6, 9), selo, fio, pedra, WallID.Cave7Unsafe);
                feitos++;
            }
    }

    static void Chegada(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Preparando a bigorna";
        int chao = Chao(ChegadaX);
        int aco = ModContent.TileType<ChapaDeAco>();
        for (int x = ChegadaX - 8; x <= ChegadaX + 8; x++)
        {
            for (int y = chao - 14; y < chao; y++) Limpar(x, y);
            for (int y = chao; y < chao + 4; y++) Por(x, y, aco);
        }
        BigornaRachada.Colocar(ChegadaX + 3, chao - 2);
        Main.spawnTileX = ChegadaX;
        Main.spawnTileY = chao - 1;
    }

    static void Tesouros(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Escondendo tesouros";
        var rng = WorldGen.genRand;
        GeracaoDimensoes.VasosNasCavernas(Minas, 50, 12, 3);
        GeracaoDimensoes.VasosNasCavernas(FundoEscoria, 40, 12, 3);
        GeracaoDimensoes.VasosNasCavernas(new Rectangle(60, 45, Main.maxTilesX - 120, BaseAndar[3] - 45), 60, 12, 3);
        Baus(Minas, 7, EstiloForja);
        Baus(FundoEscoria, 6, EstiloFundo);
        // armadilhas nos andares: dardos e pedregulhos pelo caminho
        for (int k = 0; k < 4; k++)
            for (int x = 160; x < (k == 0 ? ArenaX0 - 60 : Main.maxTilesX - 100); x += rng.Next(80, 130))
                if (!Lava(x, ChaoAndar(k, x) - 1)) WorldGen.placeTrap(x, ChaoAndar(k, x) - 2, rng.Next(100) < 70 ? 0 : 1);
        // alto-forno com chaminé e ponte rolante (cadernos 6 e 14), e uma cópia do 14 num baú das oficinas
        int fx = ChegadaX + 140;
        global::Ruptura.Common.Historia.EstruturasHistoria.AltoForno(fx, Chao(fx), Teto(fx));
        global::Ruptura.Common.Historia.EstruturasHistoria.CadernosNosBaus(new Rectangle(0, BaseAndar[0], Main.maxTilesX, BaseAndar[3] - BaseAndar[0]), 14);
    }

    static void Baus(Rectangle area, int quantos, GeracaoDimensoes.Estilo e)
    {
        var rng = WorldGen.genRand;
        for (int tent = 0, feitos = 0; tent < 900 && feitos < quantos; tent++)
        {
            int x = rng.Next(area.Left, area.Right), y = rng.Next(area.Top, area.Bottom);
            if (GeracaoDimensoes.Solido(x, y) || !GeracaoDimensoes.Solido(x, y + 1) || !GeracaoDimensoes.Solido(x + 1, y + 1)) continue;
            if (Main.tile[x, y].LiquidAmount > 0 || TileLoader.GetTile(Main.tile[x, y + 1].TileType) is SeloDoVeu) continue;
            if (GeracaoDimensoes.Bau(x, y, 3, Montar(e), 6)) feitos++;
        }
    }

    // Os chefes derrotados e o progresso do jogo base valem dos dois lados da Fenda.
    public override void SaveCarriedData(TagCompound tag)
    {
        tag["derrotados"] = new List<string>(RupturaWorldSystem.Derrotados);
        tag["hardMode"] = Main.hardMode;
        tag["mech1"] = NPC.downedMechBoss1;
        tag["mech2"] = NPC.downedMechBoss2;
        tag["mech3"] = NPC.downedMechBoss3;
        tag["mechAny"] = NPC.downedMechBossAny;
        tag["plantera"] = NPC.downedPlantBoss;
        tag["golem"] = NPC.downedGolemBoss;
        tag["modo"] = RupturaWorldSystem.ModoDificuldade;
    }

    public override void LoadCarriedData(TagCompound tag)
    {
        if (tag.ContainsKey("derrotados"))
            foreach (string c in tag.GetList<string>("derrotados")) RupturaWorldSystem.Derrotados.Add(c);
        Main.hardMode |= tag.GetBool("hardMode");
        NPC.downedMechBoss1 |= tag.GetBool("mech1");
        NPC.downedMechBoss2 |= tag.GetBool("mech2");
        NPC.downedMechBoss3 |= tag.GetBool("mech3");
        NPC.downedMechBossAny |= tag.GetBool("mechAny");
        NPC.downedPlantBoss |= tag.GetBool("plantera");
        NPC.downedGolemBoss |= tag.GetBool("golem");
        if (tag.ContainsKey("modo")) RupturaWorldSystem.ModoDificuldade = tag.GetInt("modo");
    }

    public override void Update()
    {
        Main.dayTime = false;
        Main.time = 16200.0;
    }

    public override void PostWorldReady() => Main.NewText(Boasvindas.Value, 255, 150, 80);

    // a crosta rachada do Fundo volta antes de a dimensão ser salva
    public override void OnExit() => CrostaSistema.RestaurarTudo();
}
