using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Biomas;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes.Itens;
using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Ruptura.Common.Systems;

// Tear Vazio: quando o Senhor da Lua cai (ou ao abrir um mundo em que ele já caiu), o tecido novo de Ilvane encosta
// no céu do mundo. Surge um arquipélago de pedra do vazio forrada de tecido, com as ilhas presas por pontes de trama,
// fios pendurados embaixo, veios de Fio do Véu por dentro e, na ilha do meio, o Tribunal de Porcelana: um salão de
// colunas aberto dos dois lados, com chão plano e largo para as lutas do Tear.
public class TearVazioGenSystem : ModSystem
{
    public static bool TearGerado;
    static readonly int[] Ilhas = { 5, 7, 9, 11, 13 };
    static readonly int[] Larguras = { 340, 420, 520, 620, 720 };

    public override void ClearWorld() => TearGerado = false;

    public override void SaveWorldData(TagCompound tag)
    {
        if (TearGerado) tag["tearGerado"] = true;
    }

    public override void LoadWorldData(TagCompound tag) => TearGerado = tag.ContainsKey("tearGerado");

    public override void NetSend(BinaryWriter writer) => writer.Write(TearGerado);
    public override void NetReceive(BinaryReader reader) => TearGerado = reader.ReadBoolean();

    static bool Subdimensao()
    {
        try { return SubworldLoader.InSubworld; }
        catch (Exception) { return false; }
    }

    public override void PostUpdateWorld()
    {
        if (TearGerado || !NPC.downedMoonlord || Main.netMode == NetmodeID.MultiplayerClient || Subdimensao())
            return;
        TearGerado = true;
        try
        {
            Rectangle r = Gerar();
            const string chave = "Mods.Ruptura.Efeitos.TearSurgiu";
            Color cor = new(200, 160, 255);
            if (Main.netMode == NetmodeID.Server) ChatHelper.BroadcastChatMessage(NetworkText.FromKey(chave), cor);
            else Main.NewText(Language.GetTextValue(chave), cor);
            if (Main.netMode == NetmodeID.Server)
                for (int x = r.X; x < r.Right; x += 40)
                    for (int y = r.Y; y < r.Bottom; y += 40)
                        NetMessage.SendTileSquare(-1, x, y, 40, 40);
        }
        catch (Exception e) { Ruptura.Instance.Logger.Error("Tear Vazio: " + e); }
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }

    // ---------------------------------------------------------------- peças
    static void Por(int x, int y, int tipo)
    {
        if (!WorldGen.InWorld(x, y, 10)) return;
        Tile t = Main.tile[x, y];
        if (t.HasTile && Main.tileFrameImportant[t.TileType]) return;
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

    static void Parede(int x, int y, int parede)
    {
        if (!WorldGen.InWorld(x, y, 10)) return;
        Tile t = Main.tile[x, y];
        t.WallType = (ushort)parede;
    }

    static bool Tem(int x, int y) => WorldGen.InWorld(x, y, 10) && Main.tile[x, y].HasTile;

    static double Onda(int x, double f) => Math.Sin(x / (7.0 * f)) * 0.6 + Math.Sin(x / (3.1 * f) + 2.0) * 0.4;

    internal record struct Ilha(int X, int Y, int A, int B);

    // ---------------------------------------------------------------- o arquipélago
    public static Rectangle Gerar()
    {
        var rng = WorldGen.genRand;
        int k = EstruturasDoCeuSystem.IndiceDoTamanho();
        int largura = Larguras[k], n = Ilhas[k];
        int topo = Math.Max(62, (int)(Main.worldSurface * 0.11));
        int fundo = Math.Max(topo + 70, (int)(Main.worldSurface * 0.40));

        // o trecho de céu mais vazio, longe do ponto de partida (a Cicatriz e as ilhas do jogo base contam como cheio)
        int melhorX = Main.maxTilesX * 3 / 4, melhorN = int.MaxValue;
        for (int tent = 0; tent < 60; tent++)
        {
            int cx = rng.Next(240 + largura / 2, Main.maxTilesX - 240 - largura / 2);
            if (Math.Abs(cx - Main.spawnTileX) < largura / 2 + 180) continue;
            int cont = 0;
            for (int x = cx - largura / 2; x < cx + largura / 2; x += 4)
                for (int y = topo - 10; y < fundo + 20; y += 4)
                    if (Main.tile[x, y].HasTile) cont++;
            if (cont < melhorN) { melhorN = cont; melhorX = cx; }
        }
        int x0 = melhorX - largura / 2;
        int meio = (topo + fundo) / 2 + 6;

        var ilhas = new List<Ilha>();
        var central = new Ilha(melhorX, meio, 48, 15);
        CriarIlha(central, true);
        ilhas.Add(central);
        int lados = n - 1, porLado = Math.Max(1, (lados + 1) / 2);
        int passo = Math.Max(30, (largura / 2 - 84 - 24) / porLado);
        for (int i = 0; i < lados; i++)
        {
            int lado = i % 2 == 0 ? -1 : 1;
            int ordem = i / 2;
            int x = melhorX + lado * (84 + ordem * passo + passo / 2) + rng.Next(-6, 7);
            int y = rng.Next(topo + 16, fundo - 18);
            var il = new Ilha(x, y, rng.Next(15, 27), rng.Next(8, 14));
            CriarIlha(il, false);
            ilhas.Add(il);
        }

        // pontes de trama entre vizinhas, da esquerda para a direita
        var ordemX = new List<Ilha>(ilhas);
        ordemX.Sort((p, q) => p.X.CompareTo(q.X));
        for (int i = 0; i + 1 < ordemX.Count; i++)
            Ponte(ordemX[i], ordemX[i + 1]);

        // fiapos soltos no vazio entre as ilhas
        int tecido = ModContent.TileType<TecidoDoTear>(), trama = ModContent.TileType<TramaCarmesim>();
        for (int i = 0; i < n * 4; i++)
        {
            int x = rng.Next(x0, x0 + largura), y = rng.Next(topo, fundo);
            if (Tem(x, y) || Tem(x, y - 3) || Tem(x, y + 3)) continue;
            int comp = rng.Next(2, 5);
            for (int dx = 0; dx < comp; dx++) Por(x + dx, y, rng.NextBool(3) ? trama : tecido);
            int fio = rng.Next(2, 7);
            for (int j = 1; j <= fio; j++) Por(x + comp / 2, y + j, TileID.SilkRope);
        }

        Tribunal(central);
        // a casa dos Fiandeiros, na maior ilha que não é a do Tribunal
        Ilha maior = default;
        foreach (Ilha il in ilhas)
            if (il.X != central.X && il.A > maior.A) maior = il;
        if (maior.A > 0)
        {
            try { Casa(maior); }
            catch (Exception e) { Ruptura.Instance.Logger.Warn("Casa do Tear: " + e.Message); }
        }

        int rx0 = Math.Max(2, x0 - 40), ry0 = Math.Max(2, topo - 40);
        int rx1 = Math.Min(Main.maxTilesX - 3, x0 + largura + 40), ry1 = Math.Min(Main.maxTilesY - 3, fundo + 50);
        if (!WorldGen.generatingWorldOnThisThread) WorldGen.RangeFrame(rx0, ry0, rx1, ry1);
        Ruptura.Instance.Logger.Info($"Tear Vazio em x {x0}..{x0 + largura}, y {topo}..{fundo}, {ilhas.Count} ilhas");
        return new Rectangle(rx0, ry0, rx1 - rx0, ry1 - ry0);
    }

    internal static void CriarIlha(Ilha il, bool plana)
    {
        var rng = WorldGen.genRand;
        int pedra = ModContent.TileType<PedraDoTear>(), tecido = ModContent.TileType<TecidoDoTear>();
        int fio = MineriosChefes.Tile(Origem.TearVazio);
        int cx = il.X, cy = il.Y, a = il.A, b = il.B;
        double fase = rng.NextDouble() * 100;
        for (int dx = -a; dx <= a; dx++)
        {
            double t = dx / (double)a;
            double cheio = 1 - t * t;
            int tp = plana ? cy : cy - (int)(2 * cheio + Onda(dx + (int)fase, 1.0));
            int bt = cy + (int)(b * Math.Pow(cheio, 0.7) + Onda(dx + (int)fase, 0.7) * 1.5);
            for (int y = tp; y <= bt; y++)
                Por(cx + dx, y, y <= tp + 1 ? tecido : pedra);
        }
        // fios pendurados por baixo
        int fios = rng.Next(4, 9);
        for (int e = 0; e < fios; e++)
        {
            int ex = cx + rng.Next(-a * 3 / 4, a * 3 / 4 + 1);
            int ey = cy;
            while (ey < cy + b + 20 && Tem(ex, ey)) ey++;
            int comp = rng.Next(4, 15);
            for (int j = 0; j < comp; j++) Por(ex, ey + j, TileID.SilkRope);
        }
        // veios de Fio do Véu no miolo
        if (fio > 0)
            for (int v = 0; v < Math.Max(2, a / 5); v++)
                Veio(cx + rng.Next(-a / 2, a / 2 + 1), cy + rng.Next(3, Math.Max(4, b - 1)), fio, pedra, rng.Next(5, 11));
    }

    // um veio pequeno: uma mancha que anda torta, trocando só a pedra do vazio
    static void Veio(int x, int y, int minerio, int pedra, int passos)
    {
        var rng = WorldGen.genRand;
        double px = x, py = y, ang = rng.NextDouble() * Math.PI * 2;
        for (int s = 0; s < passos; s++)
        {
            int cx = (int)Math.Round(px), cy = (int)Math.Round(py);
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx != 0 && dy != 0 && rng.NextBool(2)) continue;
                    int tx = cx + dx, ty = cy + dy;
                    if (!WorldGen.InWorld(tx, ty, 10)) continue;
                    Tile t = Main.tile[tx, ty];
                    if (t.HasTile && t.TileType == pedra) t.TileType = (ushort)minerio;
                }
            ang += (rng.NextDouble() - 0.5) * 1.6;
            px += Math.Cos(ang) * 1.3;
            py += Math.Sin(ang) * 0.8;
        }
    }

    // ponte de trama: uma linha que afunda no meio, da beira de uma ilha até a beira da outra
    internal static void Ponte(Ilha e, Ilha d)
    {
        int trama = ModContent.TileType<TramaCarmesim>();
        int xa = e.X + e.A - 3, xb = d.X - d.A + 3;
        if (xb - xa < 4) return;
        int ya = e.Y - 1, yb = d.Y - 1;
        double barriga = Math.Min(10.0, (xb - xa) * 0.12);
        int antes = ya;
        for (int x = xa; x <= xb; x++)
        {
            double t = (x - xa) / (double)(xb - xa);
            int y = (int)Math.Round(ya + (yb - ya) * t + Math.Sin(t * Math.PI) * barriga);
            // sem degraus de mais de um bloco, para dar para atravessar andando
            if (y > antes + 1) y = antes + 1;
            if (y < antes - 1) y = antes - 1;
            antes = y;
            if (!Tem(x, y)) Por(x, y, trama);
        }
    }

    // ---------------------------------------------------------------- o Tribunal de Porcelana
    internal static void Tribunal(Ilha il)
    {
        int prata = ModContent.TileType<TijoloDePrata>(), porcelana = ModContent.TileType<PorcelanaDoTear>();
        int trama = ModContent.TileType<TramaCarmesim>();
        int cx = il.X, piso = il.Y;
        const int meia = 17, alto = 12;
        // o chão da arena: prata por toda a largura plana da ilha, com a passadeira carmesim no meio
        for (int x = cx - il.A + 4; x <= cx + il.A - 4; x++)
        {
            for (int y = piso - alto - 9; y < piso; y++) Limpar(x, y);
            Por(x, piso, Math.Abs(x - cx) <= 12 ? trama : prata);
            Por(x, piso + 1, prata);
        }
        // o salão: colunas de porcelana, teto de prata e o frontão por cima
        for (int x = cx - meia; x <= cx + meia; x++)
            for (int y = piso - alto + 1; y < piso; y++)
                Parede(x, y, WallID.MarbleBlock);
        foreach (int dx in new[] { -meia, -9, 9, meia })
            for (int y = piso - alto + 1; y < piso; y++)
                Por(cx + dx, y, porcelana);
        for (int x = cx - meia - 2; x <= cx + meia + 2; x++)
        {
            Por(x, piso - alto, prata);
            Por(x, piso - alto - 1, porcelana);
        }
        for (int r = 1; r <= 6; r++)
            for (int x = cx - meia - 2 + r * 3; x <= cx + meia + 2 - r * 3; x++)
                Por(x, piso - alto - 1 - r, r == 6 || x == cx - meia - 2 + r * 3 || x == cx + meia + 2 - r * 3 ? prata : porcelana);
        // o estrado do juiz, com o baú em cima
        for (int x = cx - 3; x <= cx + 3; x++) Por(x, piso - 1, porcelana);
        Bau(cx - 1, piso - 2, true);
        foreach (int dx in new[] { -meia + 1, -8, 8, meia - 1 })
            WorldGen.PlaceTile(cx + dx, piso - 6, TileID.Torches, true, true, -1, 5);
        // postes de luz nas pontas da arena
        foreach (int lado in new[] { -1, 1 })
        {
            int px = cx + lado * (il.A - 8);
            for (int y = piso - 5; y < piso; y++) Por(px, y, porcelana);
            Por(px, piso - 6, prata);
            WorldGen.PlaceTile(px, piso - 7, TileID.Torches, true, true, -1, 4);
        }
    }

    // casa pequena de tijolo de prata, com tapete e um baú
    internal static void Casa(Ilha il)
    {
        int prata = ModContent.TileType<TijoloDePrata>(), trama = ModContent.TileType<TramaCarmesim>();
        int porcelana = ModContent.TileType<PorcelanaDoTear>();
        const int W = 13, H = 7;
        int x0 = il.X - W / 2, chao = il.Y - 1;
        for (int x = x0 - 1; x <= x0 + W; x++)
        {
            for (int y = chao - H - 3; y < chao; y++) Limpar(x, y);
            Por(x, chao, x > x0 && x < x0 + W - 1 ? trama : prata);
            Por(x, chao + 1, prata);
        }
        for (int x = x0; x < x0 + W; x++)
            for (int y = chao - H; y < chao; y++)
            {
                bool parede = x == x0 || x == x0 + W - 1;
                bool teto = y == chao - H;
                bool porta = parede && y >= chao - 3;
                if ((parede || teto) && !porta) Por(x, y, parede && y == chao - 5 ? porcelana : prata);
                else Limpar(x, y);
                if (!parede && !teto) Parede(x, y, WallID.MarbleBlock);
            }
        // telhado em duas águas
        for (int r = 1; r <= 3; r++)
            for (int x = x0 - 1 + r * 2; x <= x0 + W - r * 2; x++)
                Por(x, chao - H - r, porcelana);
        Bau(x0 + W / 2 - 1, chao - 1, false);
        WorldGen.PlaceTile(x0 + 2, chao - 4, TileID.Torches, true, true, -1, 4);
        WorldGen.PlaceTile(x0 + W - 3, chao - 4, TileID.Torches, true, true, -1, 4);
    }

    static void Bau(int x, int y, bool tribunal)
    {
        int c = WorldGen.PlaceChest(x, y, TileID.Containers, false, 51);
        if (c < 0) c = WorldGen.PlaceChest(x, y, TileID.Containers, false, 1);
        if (c < 0) return;
        Chest bau = Main.chest[c];
        var rng = WorldGen.genRand;
        int s = 0;
        void Dar(int item, int qtd = 1)
        {
            if (item <= 0 || s >= bau.item.Length) return;
            try { bau.SetItem(s, new Item(item, qtd)); s++; }
            catch (Exception e) { Ruptura.Instance.Logger.Warn("Baú do Tear: " + e.Message); }
        }
        // no Tribunal fica o primeiro fuso, para a subida do Tear começar dali
        if (tribunal) Dar(ModContent.ItemType<FusoGemeo>());
        var opcoes = new List<int>();
        foreach (ItemGerado it in Registro.Itens)
            if (it.D.Origem == Origem.TearVazio && it.D.Nivel < 2 && (it.D.Tipo == Tipo.Arma || it.D.Tipo == Tipo.Acessorio))
                opcoes.Add(it.Type);
        for (int i = 0; i < (tribunal ? 3 : 2) && opcoes.Count > 0; i++)
        {
            int k = rng.Next(opcoes.Count);
            Dar(opcoes[k]);
            opcoes.RemoveAt(k);
        }
        Dar(Registro.ItemDaOrigem(Origem.TearVazio, Tipo.Minerio), rng.Next(18, 36));
        Dar(Registro.ItemDaOrigem(Origem.TearVazio, Tipo.Material), rng.Next(6, 13));
        Dar(ItemID.LunarOre, rng.Next(15, 30));
        Dar(ItemID.SuperHealingPotion, rng.Next(3, 7));
        Dar(ItemID.PlatinumCoin, rng.Next(1, 4));
    }
}
