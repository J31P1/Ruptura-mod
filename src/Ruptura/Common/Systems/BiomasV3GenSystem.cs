using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Biomas;
using Ruptura.Content.Gerados;
using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.Chat;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.IO;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.WorldBuilding;

namespace Ruptura.Common.Systems;

// Cicatriz Celeste: quando a Parede de Carne cai (ou ao abrir um mundo que já está no hardmode), o céu racha e surge
// um arquipélago de ilhas partidas, com o Observatório Rachado. A Bigorna Rachada (entrada da Forja Sem Sol) é posta
// nas cavernas profundas na criação do mundo, ou na primeira vez que um mundo antigo é aberto.
public class BiomasV3GenSystem : ModSystem
{
    public static bool CicatrizGerada, BigornaColocada;
    static readonly int[] Ilhas = { 6, 8, 10, 12, 14 };
    static readonly int[] Larguras = { 340, 420, 500, 600, 700 };
    static readonly int[] Observatorios = { 1, 1, 2, 3, 3 };

    public override void ClearWorld() => CicatrizGerada = BigornaColocada = false;

    public override void SaveWorldData(TagCompound tag)
    {
        if (CicatrizGerada) tag["cicatrizGerada"] = true;
        if (BigornaColocada) tag["bigornaColocada"] = true;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        CicatrizGerada = tag.ContainsKey("cicatrizGerada");
        BigornaColocada = tag.ContainsKey("bigornaColocada");
    }

    public override void NetSend(BinaryWriter writer) => writer.Write((byte)((CicatrizGerada ? 1 : 0) | (BigornaColocada ? 2 : 0)));

    public override void NetReceive(BinaryReader reader)
    {
        byte b = reader.ReadByte();
        CicatrizGerada = (b & 1) != 0;
        BigornaColocada = (b & 2) != 0;
    }

    public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
    {
        int i = tasks.FindIndex(p => p.Name == "Final Cleanup");
        if (i < 0) i = tasks.Count;
        tasks.Insert(i, new PassLegacy("Ruptura: Bigorna Rachada", (progress, config) =>
        {
            progress.Message = "Esfriando a Bigorna Rachada";
            try { BigornaColocada = ColocarBigorna(); }
            catch (Exception e) { Ruptura.Instance.Logger.Error("Bigorna: " + e); }
        }, 2f));
    }

    static bool Subdimensao()
    {
        try { return SubworldLoader.InSubworld; }
        catch (Exception) { return false; }
    }

    public override void PostUpdateWorld()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Subdimensao())
            return;
        if (!BigornaColocada)
        {
            BigornaColocada = true;
            try { ColocarBigorna(); } catch (Exception e) { Ruptura.Instance.Logger.Error("Bigorna: " + e); }
        }
        if (Main.hardMode && !CicatrizGerada)
        {
            CicatrizGerada = true;
            try
            {
                Rectangle r = GerarCicatriz();
                Avisar("Mods.Ruptura.Efeitos.CeuRachou", new Color(140, 180, 255));
                if (Main.netMode == NetmodeID.Server)
                    for (int x = r.X; x < r.Right; x += 40)
                        for (int y = r.Y; y < r.Bottom; y += 40)
                            NetMessage.SendTileSquare(-1, x, y, 40, 40);
            }
            catch (Exception e) { Ruptura.Instance.Logger.Error("Cicatriz: " + e); }
            if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
        }
    }

    static void Avisar(string chave, Color cor)
    {
        if (Main.netMode == NetmodeID.Server) ChatHelper.BroadcastChatMessage(NetworkText.FromKey(chave), cor);
        else Main.NewText(Language.GetTextValue(chave), cor);
    }

    static void Por(int x, int y, int tipo)
    {
        if (!WorldGen.InWorld(x, y, 10)) return;
        Tile t = Main.tile[x, y];
        t.HasTile = true;
        t.TileType = (ushort)tipo;
        t.Slope = SlopeType.Solid;
        t.IsHalfBlock = false;
    }

    static void Limpar(int x, int y)
    {
        if (!WorldGen.InWorld(x, y, 10)) return;
        Tile t = Main.tile[x, y];
        if (t.HasTile && Main.tileFrameImportant[t.TileType]) return;
        t.HasTile = false;
    }

    static void Moldar(int x0, int y0, int x1, int y1)
    {
        x0 = Math.Max(1, x0); y0 = Math.Max(1, y0); x1 = Math.Min(Main.maxTilesX - 2, x1); y1 = Math.Min(Main.maxTilesY - 2, y1);
        if (!WorldGen.generatingWorldOnThisThread)
            WorldGen.RangeFrame(x0, y0, x1, y1);
    }

    // ---------------------------------------------------------------- Bigorna Rachada
    public static bool ColocarBigorna()
    {
        var rng = WorldGen.genRand;
        int y0 = (int)(Main.rockLayer + (Main.maxTilesY - 200 - Main.rockLayer) * 0.45);
        int y1 = Main.maxTilesY - 230;
        if (y1 <= y0) y1 = y0 + 20;
        for (int tent = 0; tent < 300; tent++)
        {
            int x = rng.Next(300, Main.maxTilesX - 300);
            int y = rng.Next(y0, y1);
            if (Math.Abs(x - Main.maxTilesX / 2) < 120) continue;
            if (!LugarLivre(x, y)) continue;
            Santuario(x, y);
            Ruptura.Instance.Logger.Info($"Bigorna Rachada em {x},{y}");
            return true;
        }
        int fx = Main.maxTilesX / 3, fy = (y0 + y1) / 2;
        Santuario(fx, fy);
        return true;
    }

    // não pisa em masmorra, templo, colmeia nem em outras estruturas do mod
    static bool LugarLivre(int cx, int cy)
    {
        for (int x = cx - 12; x <= cx + 12; x += 2)
            for (int y = cy - 8; y <= cy + 4; y += 2)
            {
                if (!WorldGen.InWorld(x, y, 20)) return false;
                Tile t = Main.tile[x, y];
                if (Main.wallDungeon[t.WallType] || t.WallType == WallID.LihzahrdBrickUnsafe || t.WallType == WallID.HiveUnsafe)
                    return false;
                if (t.HasTile && (Main.tileDungeon[t.TileType] || t.TileType == TileID.LihzahrdBrick || t.TileType == TileID.Hive
                    || t.TileType == TileID.Containers || t.TileType >= TileID.Count))
                    return false;
            }
        return true;
    }

    // câmara pequena de tijolo da forja, com basalto rachado em volta e a bigorna no meio
    static void Santuario(int cx, int chao)
    {
        int tijolo = ModContent.TileType<TijoloDaForja>(), basalto = ModContent.TileType<BasaltoRachado>();
        for (int x = cx - 10; x <= cx + 10; x++)
            for (int y = chao - 9; y <= chao + 2; y++)
            {
                if (!WorldGen.InWorld(x, y, 10)) continue;
                Tile t = Main.tile[x, y];
                bool casca = x <= cx - 9 || x >= cx + 9 || y <= chao - 8 || y >= chao + 1;
                bool chaoT = y == chao;
                t.LiquidAmount = 0;
                if (casca)
                {
                    if (Math.Abs(x - cx) > 9 || y <= chao - 9 || y >= chao + 2) Por(x, y, basalto);
                    else Por(x, y, tijolo);
                }
                else if (chaoT) Por(x, y, tijolo);
                else
                {
                    t.HasTile = false;
                    t.WallType = WallID.ObsidianBrickUnsafe;
                }
            }
        // aberturas dos lados, para dá para entrar
        for (int y = chao - 4; y < chao; y++)
        {
            Limpar(cx - 9, y); Limpar(cx - 10, y);
            Limpar(cx + 9, y); Limpar(cx + 10, y);
        }
        BigornaRachada.Colocar(cx - 1, chao - 2);
        for (int s = -1; s <= 1; s += 2)
            WorldGen.PlaceTile(cx + s * 6, chao - 1, TileID.Torches, true, true, -1, 7);
        Moldar(cx - 12, chao - 11, cx + 12, chao + 4);
    }

    // ---------------------------------------------------------------- Cicatriz Celeste
    record struct Ilha(int X, int Y, int A, int B);

    public static Rectangle GerarCicatriz()
    {
        var rng = WorldGen.genRand;
        int k = EstruturasDoCeuSystem.IndiceDoTamanho();
        int largura = Larguras[k], n = Ilhas[k];
        int topo = Math.Max(70, (int)(Main.worldSurface * 0.13));
        int fundo = Math.Max(topo + 60, (int)(Main.worldSurface * 0.36));

        // escolhe o trecho de céu mais vazio, longe do spawn
        int melhorX = Main.maxTilesX / 4, melhorN = int.MaxValue;
        for (int tent = 0; tent < 50; tent++)
        {
            int cx = rng.Next(220 + largura / 2, Main.maxTilesX - 220 - largura / 2);
            if (Math.Abs(cx - Main.spawnTileX) < largura / 2 + 160) continue;
            int cont = 0;
            for (int x = cx - largura / 2; x < cx + largura / 2; x += 4)
                for (int y = topo - 10; y < fundo + 20; y += 4)
                    if (Main.tile[x, y].HasTile) cont++;
            if (cont < melhorN) { melhorN = cont; melhorX = cx; }
        }
        int x0 = melhorX - largura / 2;
        var ilhas = new List<Ilha>();
        for (int i = 0; i < n; i++)
        {
            int x = x0 + (int)((i + 0.5f) * largura / n) + rng.Next(-10, 11);
            int y = rng.Next(topo + 18, fundo - 18);
            int a = rng.Next(16, 34), b = rng.Next(9, 17);
            ilhas.Add(new Ilha(x, y, a, b));
            CriarIlha(x, y, a, b);
        }
        // pedrinhas soltas entre as ilhas
        int pedra = ModContent.TileType<PedraCelestePartida>(), vidro = ModContent.TileType<VidroCeleste>();
        for (int i = 0; i < n * 5; i++)
        {
            int x = rng.Next(x0, x0 + largura), y = rng.Next(topo, fundo);
            if (Main.tile[x, y].HasTile) continue;
            int s = rng.Next(1, 3);
            for (int dx = 0; dx <= s; dx++)
                for (int dy = 0; dy <= s; dy++)
                    if (!(dx == s && dy == s)) Por(x + dx, y + dy, rng.NextBool(4) ? vidro : pedra);
        }
        ilhas.Sort((p, q) => q.A.CompareTo(p.A));
        for (int i = 0; i < Math.Min(Observatorios[k], ilhas.Count); i++)
            Observatorio(ilhas[i]);
        // torre suspensa dos Tecelões na maior ilha que sobrou (cadernos 12 e 13)
        if (ilhas.Count > Observatorios[k])
            try { global::Ruptura.Common.Historia.EstruturasHistoria.TorreSuspensa(ilhas[Observatorios[k]].X, ilhas[Observatorios[k]].Y - 1); }
            catch (Exception e) { Ruptura.Instance.Logger.Warn("Torre suspensa: " + e.Message); }
        Moldar(x0 - 40, topo - 30, x0 + largura + 40, fundo + 40);
        return new Rectangle(x0 - 40, topo - 30, largura + 80, fundo - topo + 70);
    }

    static double Onda(int x, double f) => Math.Sin(x / (7.0 * f)) * 0.6 + Math.Sin(x / (3.1 * f) + 2.0) * 0.4;

    static void CriarIlha(int cx, int cy, int a, int b)
    {
        var rng = WorldGen.genRand;
        int pedra = ModContent.TileType<PedraCelestePartida>(), nuvem = ModContent.TileType<NuvemEstrelada>();
        int vidro = ModContent.TileType<VidroCeleste>(), minerio = ModContent.TileType<MinerioCelestita>();
        double fase = rng.NextDouble() * 100;
        for (int dx = -a; dx <= a; dx++)
        {
            double t = dx / (double)a;
            double cheio = 1 - t * t;
            int tp = cy - (int)(3 * cheio + Onda(dx + (int)fase, 1.0));
            int bt = cy + (int)(b * Math.Pow(cheio, 0.75) + Onda(dx + (int)fase, 0.7) * 1.5);
            for (int y = tp; y <= bt; y++)
                Por(cx + dx, y, y <= tp + 1 ? nuvem : pedra);
        }
        // a rachadura: uma fenda torta atravessando a ilha, com vidro do céu nas bordas
        int fx = cx + rng.Next(-a / 3, a / 3 + 1);
        double incl = rng.NextDouble() * 0.6 - 0.3;
        for (int y = cy - 6; y <= cy + b + 2; y++)
        {
            int x = fx + (int)((y - cy) * incl) + rng.Next(-1, 2);
            int w = y < cy + b / 2 ? 2 : 1;
            for (int dx = 0; dx < w; dx++) Limpar(x + dx, y);
            if (rng.NextBool(2) && Main.tile[x - 1, y].HasTile) Por(x - 1, y, vidro);
            if (rng.NextBool(2) && Main.tile[x + w, y].HasTile) Por(x + w, y, vidro);
        }
        // espinhos de vidro pendurados embaixo
        int espinhos = rng.Next(3, 7);
        for (int e = 0; e < espinhos; e++)
        {
            int ex = cx + rng.Next(-a * 2 / 3, a * 2 / 3 + 1);
            int ey = cy;
            while (ey < cy + b + 20 && Main.tile[ex, ey].HasTile) ey++;
            int comp = rng.Next(3, 9);
            for (int j = 0; j < comp; j++)
            {
                Por(ex, ey + j, vidro);
                if (j < comp / 2) Por(ex + 1, ey + j, vidro);
            }
        }
        // veios de Celestita
        for (int v = 0; v < Math.Max(2, a / 4); v++)
            WorldGen.TileRunner(cx + rng.Next(-a / 2, a / 2 + 1), cy + rng.Next(1, Math.Max(2, b - 2)), rng.Next(3, 6), rng.Next(3, 7), minerio);
    }

    // Observatório Rachado: sala de tijolo estelar com o teto partido e um baú celeste
    static void Observatorio(Ilha ilha)
    {
        var rng = WorldGen.genRand;
        int tijolo = ModContent.TileType<TijoloEstelar>(), vidro = ModContent.TileType<VidroCeleste>();
        const int W = 15, H = 10;
        int x0 = ilha.X - W / 2;
        int chao = ilha.Y - 1;
        // aplaina o chão
        for (int x = x0 - 1; x <= x0 + W; x++)
        {
            for (int y = chao - H - 4; y < chao; y++) Limpar(x, y);
            for (int y = chao; y < chao + 3; y++) Por(x, y, tijolo);
        }
        int quebra = rng.Next(3, W - 3);
        for (int x = x0; x < x0 + W; x++)
            for (int y = chao - H; y < chao; y++)
            {
                if (!WorldGen.InWorld(x, y, 10)) continue;
                Tile t = Main.tile[x, y];
                bool parede = x == x0 || x == x0 + W - 1;
                bool teto = y == chao - H;
                bool porta = parede && y >= chao - 4;
                bool janela = parede && (y == chao - 7 || y == chao - 6);
                bool rachado = teto && Math.Abs(x - quebra) <= 1;
                if ((parede || teto) && !porta && !rachado)
                    Por(x, y, janela ? vidro : tijolo);
                else
                    t.HasTile = false;
                if (!parede && !teto) t.WallType = WallID.Glass;
            }
        // cúpula partida em cima
        for (int dx = 2; dx < W - 2; dx++)
        {
            int h = (int)(Math.Sin((dx - 1) / (double)(W - 3) * Math.PI) * 3);
            for (int dy = 1; dy <= h; dy++)
                if (Math.Abs(x0 + dx - quebra) > 2) Por(x0 + dx, chao - H - dy, dy == h ? vidro : tijolo);
        }
        Bau(x0 + W / 2 - 1, chao - 1);
        WorldGen.PlaceTile(x0 + 2, chao - 3, TileID.Torches, true, true, -1, 9);
        WorldGen.PlaceTile(x0 + W - 3, chao - 3, TileID.Torches, true, true, -1, 9);
    }

    static void Bau(int x, int y)
    {
        int c = WorldGen.PlaceChest(x, y, TileID.Containers, false, 13);
        if (c < 0) return;
        Chest bau = Main.chest[c];
        var rng = WorldGen.genRand;
        int s = 0;
        void Dar(int item, int qtd = 1)
        {
            if (item <= 0 || s >= bau.item.Length) return;
            try { bau.SetItem(s, new Item(item, qtd)); s++; }
            catch (Exception e) { Ruptura.Instance.Logger.Warn("Baú da Cicatriz: " + e.Message); }
        }
        var opcoes = new List<int>();
        foreach (ItemGerado it in Registro.Itens)
            if (it.D.Origem == Origem.CicatrizCeleste && (it.D.Tipo == Tipo.Arma || it.D.Tipo == Tipo.Acessorio))
                opcoes.Add(it.Type);
        for (int i = 0; i < 2 && opcoes.Count > 0; i++)
        {
            int k = rng.Next(opcoes.Count);
            Dar(opcoes[k]);
            opcoes.RemoveAt(k);
        }
        Dar(Registro.ItemDaOrigem(Origem.CicatrizCeleste, Tipo.Minerio), rng.Next(12, 25));
        Dar(ItemID.GravitationPotion, rng.Next(1, 3));
        Dar(ItemID.SoulofFlight, rng.Next(4, 9));
        Dar(ItemID.GoldCoin, rng.Next(4, 10));
    }
}
