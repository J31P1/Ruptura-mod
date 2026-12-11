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
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Ruptura.Common.Systems;

// Floresta Petrificada: quando a Plantera cai (ou ao abrir um mundo em que ela já caiu), um trecho de floresta da
// superfície vira pedra. Grama vira musgo petrificado, terra e pedra viram as versões petrificadas, as árvores são
// trocadas por árvores de pedra, surgem veios de Âmbar Fóssil e as Ruínas Petrificadas (1, 2 ou 3 conforme o mundo).
public class BiomasV4GenSystem : ModSystem
{
    public static bool FlorestaGerada;
    // falso quando o mundo não tinha floresta que servisse: aí o Colosso continua podendo ser chamado na selva
    public static bool FlorestaExiste;

    public override void ClearWorld() => FlorestaGerada = FlorestaExiste = false;

    public override void SaveWorldData(TagCompound tag)
    {
        if (FlorestaGerada) tag["florestaGerada"] = true;
        if (FlorestaExiste) tag["florestaExiste"] = true;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        FlorestaGerada = tag.ContainsKey("florestaGerada");
        FlorestaExiste = tag.ContainsKey("florestaExiste");
    }

    public override void NetSend(BinaryWriter writer) => writer.Write((byte)((FlorestaGerada ? 1 : 0) | (FlorestaExiste ? 2 : 0)));

    public override void NetReceive(BinaryReader reader)
    {
        byte b = reader.ReadByte();
        FlorestaGerada = (b & 1) != 0;
        FlorestaExiste = (b & 2) != 0;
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
        if (Main.hardMode && NPC.downedPlantBoss && !FlorestaGerada)
        {
            FlorestaGerada = true;
            try
            {
                Rectangle r = GerarFloresta();
                if (r.Width > 0)
                {
                    Avisar("Mods.Ruptura.Efeitos.FlorestaPetrificou", new Color(230, 180, 90));
                    if (Main.netMode == NetmodeID.Server)
                        for (int x = r.X; x < r.Right; x += 40)
                            for (int y = r.Y; y < r.Bottom; y += 40)
                                NetMessage.SendTileSquare(-1, x, y, 40, 40);
                }
            }
            catch (Exception e) { Ruptura.Instance.Logger.Error("Floresta Petrificada: " + e); }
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

    static bool Vazio(int x, int y) => WorldGen.InWorld(x, y, 10) && !Main.tile[x, y].HasTile;

    static bool Enfeite(ushort t) =>
        t == TileID.Trees || t == TileID.Plants || t == TileID.Plants2 || t == TileID.Vines || t == TileID.Sunflower
        || t == TileID.SmallPiles || t == TileID.LargePiles || t == TileID.Saplings || t == TileID.DyePlants
        || t == TileID.Pumpkins || t == TileID.VineFlowers || t == TileID.ImmatureHerbs || t == TileID.MatureHerbs
        || t == TileID.BloomingHerbs;

    // chão de verdade: o primeiro bloco sólido que tem terreno embaixo (as ilhas do céu são finas e ficam de fora)
    static int Superficie(int x)
    {
        int limite = (int)Main.worldSurface + 60;
        for (int y = 45; y < limite; y++)
        {
            Tile t = Main.tile[x, y];
            if (!t.HasTile || !Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]) continue;
            if (t.TileType == TileID.Cloud || t.TileType == TileID.RainCloud || t.TileType == TileID.LeafBlock || t.TileType == TileID.LivingWood) continue;
            int cheios = 0;
            for (int k = 1; k <= 36; k++)
            {
                Tile b = Main.tile[x, Math.Min(Main.maxTilesY - 2, y + k)];
                if (b.HasTile && Main.tileSolid[b.TileType]) cheios++;
            }
            if (cheios >= 26) return y;
        }
        return -1;
    }

    static bool GramaComum(int x)
    {
        int s = Superficie(x);
        return s > 0 && Main.tile[x, s].TileType == TileID.Grass;
    }

    // Procura o trecho de superfície com mais grama comum, longe do ponto de nascimento e dos oceanos.
    static int Escolher(int largura)
    {
        var rng = WorldGen.genRand;
        int melhor = -1, melhorNota = 0, amostras = largura / 4;
        for (int tent = 0; tent < 70; tent++)
        {
            int x0 = rng.Next(380, Math.Max(381, Main.maxTilesX - 380 - largura));
            if (Math.Abs(x0 + largura / 2 - Main.spawnTileX) < largura / 2 + 220) continue;
            int nota = 0;
            for (int k = 0; k < amostras; k++)
                if (GramaComum(x0 + k * 4)) nota++;
            if (nota > melhorNota) { melhorNota = nota; melhor = x0; }
        }
        return melhorNota >= amostras * 0.45f ? melhor : -1;
    }

    /// <summary>Cria a Floresta Petrificada. Com centro &lt; 0 escolhe sozinha o trecho de floresta; devolve a área alterada.</summary>
    public static Rectangle GerarFloresta(int centro = -1)
    {
        var rng = WorldGen.genRand;
        int tam = Main.maxTilesX < 5000 ? 0 : Main.maxTilesX < 7000 ? 1 : 2;
        int largura = new[] { 240, 320, 400 }[tam];
        int ruinas = tam + 1;
        int x0 = centro >= 0 ? centro - largura / 2 : Escolher(largura);
        if (x0 < 0)
        {
            Ruptura.Instance.Logger.Info("Floresta Petrificada: nenhum trecho de floresta serviu neste mundo.");
            return Rectangle.Empty;
        }
        x0 = Math.Clamp(x0, 60, Main.maxTilesX - 60 - largura);
        int x1 = x0 + largura;

        int terra = ModContent.TileType<TerraPetrificada>(), pedra = ModContent.TileType<PedraPetrificada>();
        int musgo = ModContent.TileType<MusgoPetrificado>(), minerio = ModContent.TileType<MinerioAmbarFossil>();
        var topo = new int[largura + 1];
        int yMin = int.MaxValue, yMax = 0;

        // 1) converter o terreno, com as bordas mais rasas e irregulares
        for (int x = x0; x <= x1; x++)
        {
            int s = Superficie(x);
            topo[x - x0] = s;
            if (s < 0) continue;
            float borda = Math.Min(1f, Math.Min(x - x0, x1 - x) / 28f);
            int fundo = (int)(72 * (0.3f + 0.7f * borda)) + rng.Next(-3, 4);
            // enfeites e árvores acima do chão somem (as árvores de pedra entram no passo 3)
            for (int y = Math.Max(20, s - 60); y < s; y++)
            {
                Tile t = Main.tile[x, y];
                if (t.HasTile && Enfeite(t.TileType)) t.HasTile = false;
            }
            for (int y = s; y <= s + fundo && y < Main.maxTilesY - 50; y++)
            {
                Tile t = Main.tile[x, y];
                if (!t.HasTile) continue;
                ushort tipo = t.TileType;
                if (Enfeite(tipo)) { t.HasTile = false; continue; }
                if (tipo == TileID.Grass || tipo == TileID.JungleGrass || tipo == TileID.HallowedGrass
                    || tipo == TileID.CorruptGrass || tipo == TileID.CrimsonGrass) t.TileType = (ushort)musgo;
                else if (tipo == TileID.Dirt || tipo == TileID.ClayBlock || tipo == TileID.Mud) t.TileType = (ushort)terra;
                else if (tipo == TileID.Stone) t.TileType = (ushort)pedra;
                else continue;
            }
            yMin = Math.Min(yMin, s - 30);
            yMax = Math.Max(yMax, s + fundo + 2);
        }
        if (yMin == int.MaxValue)
            return Rectangle.Empty;

        // 2) veios de Âmbar Fóssil dentro da pedra e da terra petrificadas
        int veios = largura / 5;
        for (int v = 0; v < veios; v++)
        {
            int x = rng.Next(x0 + 10, x1 - 10);
            int s = topo[x - x0];
            if (s < 0) continue;
            int cy = s + rng.Next(10, 62), rx = rng.Next(2, 5), ry = rng.Next(2, 4);
            for (int dx = -rx; dx <= rx; dx++)
                for (int dy = -ry; dy <= ry; dy++)
                {
                    if (dx * dx / (float)(rx * rx) + dy * dy / (float)(ry * ry) > 1f + rng.NextFloat(-0.3f, 0.15f)) continue;
                    int px = x + dx, py = cy + dy;
                    if (!WorldGen.InWorld(px, py, 10)) continue;
                    Tile t = Main.tile[px, py];
                    if (t.HasTile && (t.TileType == pedra || t.TileType == terra)) t.TileType = (ushort)minerio;
                }
        }

        // 3) Ruínas Petrificadas, espalhadas ao longo do bioma
        var ocupado = new List<Point>();
        for (int i = 0; i < ruinas; i++)
        {
            int cx = x0 + largura * (i + 1) / (ruinas + 1) + rng.Next(-12, 13);
            try { if (Ruina(cx, x0, x1, topo)) ocupado.Add(new Point(cx - 14, cx + 14)); }
            catch (Exception e) { Ruptura.Instance.Logger.Warn("Ruína Petrificada: " + e.Message); }
        }

        // 3b) mansão petrificada com cemitério (cadernos 15 e 17 a 20)
        try
        {
            Point m = global::Ruptura.Common.Historia.EstruturasHistoria.MansaoPetrificada(x0, x1, topo, ocupado);
            if (m.X >= 0) { ocupado.Add(m); yMin -= 20; }
        }
        catch (Exception e) { Ruptura.Instance.Logger.Warn("Mansão petrificada: " + e.Message); }

        // 4) árvores de pedra
        for (int x = x0 + 6; x < x1 - 6; x += rng.Next(7, 13))
        {
            bool livre = true;
            foreach (Point o in ocupado)
                if (x >= o.X && x <= o.Y) { livre = false; break; }
            if (livre) Arvore(x);
        }

        FlorestaExiste = true;
        int ya = Math.Max(1, yMin), yb = Math.Min(Main.maxTilesY - 2, yMax);
        if (!WorldGen.generatingWorldOnThisThread)
            WorldGen.RangeFrame(Math.Max(1, x0 - 2), ya, Math.Min(Main.maxTilesX - 2, x1 + 2), yb);
        return new Rectangle(x0, ya, largura, yb - ya);
    }

    // Uma árvore de pedra: tronco de 1 ou 2 blocos de largura, galhos curtos e uma copa oval (às vezes só o tronco seco).
    static void Arvore(int x)
    {
        var rng = WorldGen.genRand;
        int musgo = ModContent.TileType<MusgoPetrificado>();
        int tronco = ModContent.TileType<TroncoPetrificado>(), copa = ModContent.TileType<CopaPetrificada>();
        int s = Superficie(x);
        if (s < 0 || Main.tile[x, s].TileType != musgo) return;
        int h = rng.Next(8, 17);
        bool grossa = h > 11;
        if (grossa && (Superficie(x + 1) != s)) grossa = false;
        // precisa de espaço livre para cima
        for (int y = s - 1; y >= s - h - 4; y--)
            if (!Vazio(x, y)) return;
        for (int y = s - 1; y >= s - h; y--)
        {
            Por(x, y, tronco);
            if (grossa && y > s - h + 2 && Vazio(x + 1, y)) Por(x + 1, y, tronco);
        }
        bool seca = rng.NextBool(4);
        // galhos
        int galhos = rng.Next(1, 3);
        for (int g = 0; g < galhos; g++)
        {
            int gy = s - rng.Next(4, Math.Max(5, h - 2));
            int dir = rng.NextBool() ? 1 : -1;
            int comp = rng.Next(2, 4);
            int bx = dir > 0 && grossa ? x + 1 : x;
            for (int k = 1; k <= comp; k++)
                if (Vazio(bx + dir * k, gy - (k > 1 ? 1 : 0))) Por(bx + dir * k, gy - (k > 1 ? 1 : 0), tronco);
            if (!seca)
                Blob(bx + dir * (comp + 1), gy - 2, 2, 1, copa);
        }
        if (!seca)
            Blob(x, s - h - 1, rng.Next(3, 6), rng.Next(2, 4), copa);
    }

    static void Blob(int cx, int cy, int rx, int ry, int tipo)
    {
        var rng = WorldGen.genRand;
        for (int dx = -rx; dx <= rx; dx++)
            for (int dy = -ry; dy <= ry; dy++)
            {
                float d = dx * dx / (float)(rx * rx + 0.5f) + dy * dy / (float)(ry * ry + 0.5f);
                if (d > 1f + rng.NextFloat(-0.25f, 0.1f)) continue;
                if (Vazio(cx + dx, cy + dy)) Por(cx + dx, cy + dy, tipo);
            }
    }

    // Ruína Petrificada: um piso de tijolo rúnico com colunas quebradas, meia verga e um baú no meio.
    static bool Ruina(int cx, int x0, int x1, int[] topo)
    {
        var rng = WorldGen.genRand;
        const int W = 21;
        int a = cx - W / 2, b = a + W - 1;
        if (a < x0 + 8 || b > x1 - 8) return false;
        int tijolo = ModContent.TileType<TijoloRunico>();
        int terra = ModContent.TileType<TerraPetrificada>(), pedra = ModContent.TileType<PedraPetrificada>(), musgo = ModContent.TileType<MusgoPetrificado>();
        var alturas = new List<int>();
        for (int x = a; x <= b; x++)
            if (topo[x - x0] > 0) alturas.Add(topo[x - x0]);
        if (alturas.Count < W - 2) return false;
        alturas.Sort();
        int chao = alturas[alturas.Count / 2];
        if (alturas[alturas.Count - 1] - alturas[0] > 14) return false;   // encosta íngreme demais

        bool Natural(Tile t) => !t.HasTile || t.TileType == terra || t.TileType == pedra || t.TileType == musgo
            || t.TileType == ModContent.TileType<MinerioAmbarFossil>() || Enfeite(t.TileType);

        // só mexe onde o que há é terreno do bioma (nunca em construções)
        for (int x = a; x <= b; x++)
            for (int y = chao - 11; y <= chao + 3; y++)
                if (WorldGen.InWorld(x, y, 10) && !Natural(Main.tile[x, y])) return false;

        for (int x = a; x <= b; x++)
        {
            for (int y = chao - 11; y < chao; y++)
            {
                Tile t = Main.tile[x, y];
                t.HasTile = false;
                t.LiquidAmount = 0;
            }
            for (int y = chao; y <= chao + 3; y++)
                Por(x, y, y == chao + 3 && rng.NextBool(3) ? pedra : tijolo);
            // preenche o que ficou oco por baixo do piso
            for (int y = chao + 4; y <= chao + 14; y++)
            {
                if (Main.tile[x, y].HasTile) break;
                Por(x, y, pedra);
            }
        }
        // colunas: as de fora inteiras, as de dentro quebradas
        int[] colunas = { a + 2, a + 7, b - 7, b - 2 };
        int[] altura = { 8, rng.Next(3, 6), rng.Next(4, 7), 8 };
        for (int k = 0; k < colunas.Length; k++)
            for (int y = chao - 1; y >= chao - altura[k]; y--)
            {
                Por(colunas[k], y, tijolo);
                if (y == chao - 1 || y == chao - altura[k]) { Por(colunas[k] - 1, y, tijolo); Por(colunas[k] + 1, y, tijolo); }
            }
        // meia verga saindo da coluna da esquerda
        for (int x = a + 1; x <= a + 9; x++)
            if (!(x > a + 6 && rng.NextBool(2))) Por(x, chao - 9, tijolo);
        Bau(cx, chao - 1);
        try
        {
            WorldGen.PlaceTile(a + 4, chao - 1, TileID.Statues, true, true, -1, rng.Next(0, 6));
            WorldGen.PlaceTile(b - 5, chao - 1, TileID.Statues, true, true, -1, rng.Next(0, 6));
        }
        catch (Exception) { }
        return true;
    }

    static void Bau(int x, int y)
    {
        int c = WorldGen.PlaceChest(x, y, TileID.Containers, false, 1);
        if (c < 0) return;
        Chest bau = Main.chest[c];
        var rng = WorldGen.genRand;
        int s = 0;
        void Dar(int item, int qtd = 1)
        {
            if (item <= 0 || s >= bau.item.Length) return;
            try { bau.SetItem(s, new Item(item, qtd)); s++; }
            catch (Exception e) { Ruptura.Instance.Logger.Warn("Baú da Floresta: " + e.Message); }
        }
        var opcoes = new List<int>();
        foreach (ItemGerado it in Registro.Itens)
            if (it.D.Origem == Origem.FlorestaPetrificada && (it.D.Tipo == Tipo.Arma || it.D.Tipo == Tipo.Acessorio))
                opcoes.Add(it.Type);
        for (int i = 0; i < 2 && opcoes.Count > 0; i++)
        {
            int k = rng.Next(opcoes.Count);
            Dar(opcoes[k]);
            opcoes.RemoveAt(k);
        }
        Dar(Registro.ItemDaOrigem(Origem.FlorestaPetrificada, Tipo.Minerio), rng.Next(14, 28));
        Dar(ItemID.Amber, rng.Next(3, 9));
        Dar(ItemID.LifeFruit, rng.Next(1, 3));
        Dar(ItemID.GoldCoin, rng.Next(8, 17));
    }
}
