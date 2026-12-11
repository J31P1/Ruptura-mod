using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Fendas;
using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Ruptura.Content.Templos;

// 0.8.0i: três templos no céu, um por dimensão, feitos a partir da construção que o João mandou (ModeloTemplo, um
// bloco por letra). Cada um tem as cores da sua dimensão e o altar dourado no meio do salão, em cima do piso, com
// espaço para a Fenda flutuar em cima dele. 0.8.0j: cada templo surge no céu num marco da progressão, em qualquer
// tamanho de mundo (e também nos mundos já criados, quando eles chegam ao marco).
public static class TemplosDoCeu
{
    // bloco de cada letra (−1: não é bloco). Sonho: mármore, cobalto e safira. Forja: obsidiana, pedra infernal e âmbar.
    // Tear: mármore (porcelana), demonita e ametista, o roxo do tecido do Tear Vazio.
    static int Bloco(char c, Destino d) => d switch
    {
        Destino.Sonho => c switch
        {
            'c' => TileID.Cloud, 'm' => TileID.MarbleBlock, 'd' => TileID.CobaltBrick, 'g' => TileID.GoldBrick,
            'b' => TileID.SapphireGemspark, 'l' => TileID.DiamondGemspark, 'f' => TileID.MarbleBlock, 'x' => TileID.SapphireGemspark,
            _ => -1,
        },
        Destino.Forja => c switch
        {
            'c' => TileID.Cloud, 'm' => TileID.ObsidianBrick, 'd' => TileID.HellstoneBrick, 'g' => TileID.GoldBrick,
            'b' => TileID.AmberGemspark, 'l' => TileID.TopazGemspark, 'f' => TileID.ObsidianBrick, 'x' => TileID.RubyGemspark,
            _ => -1,
        },
        _ => c switch
        {
            'c' => TileID.Cloud, 'm' => TileID.MarbleBlock, 'd' => TileID.DemoniteBrick, 'g' => TileID.GoldBrick,
            'b' => TileID.AmethystGemspark, 'l' => TileID.DiamondGemspark, 'f' => TileID.MarbleBlock, 'x' => TileID.AmethystGemspark,
            _ => -1,
        },
    };

    // parede de cada letra (0: não é parede)
    static int Parede(char c, Destino d) => d switch
    {
        Destino.Sonho => c switch
        {
            'p' or 's' or 'B' => WallID.SapphireGemspark, 'M' => WallID.MarbleBlock, 'D' => WallID.CobaltBrick,
            'G' => WallID.GoldBrick, 'L' => WallID.DiamondGemspark, 'C' => WallID.Cloud, _ => 0,
        },
        Destino.Forja => c switch
        {
            'p' => WallID.RubyGemspark, 's' or 'B' => WallID.AmberGemspark, 'M' => WallID.ObsidianBrick, 'D' => WallID.HellstoneBrick,
            'G' => WallID.GoldBrick, 'L' => WallID.TopazGemspark, 'C' => WallID.Cloud, _ => 0,
        },
        _ => c switch
        {
            'p' or 's' or 'B' => WallID.AmethystGemspark, 'M' => WallID.MarbleBlock, 'D' => WallID.DemoniteBrick,
            'G' => WallID.GoldBrick, 'L' => WallID.DiamondGemspark, 'C' => WallID.Cloud, _ => 0,
        },
    };

    public static int TipoDoAltar(Destino d) => d switch
    {
        Destino.Sonho => ModContent.TileType<AltarDoSonho>(),
        Destino.Forja => ModContent.TileType<AltarDaForja>(),
        _ => ModContent.TileType<AltarDoTear>(),
    };

    // desenha o templo com o canto de cima à esquerda em (x0, y0). soVazio: não apaga nada que já esteja no mundo.
    // Devolve onde ficou o altar.
    public static (int x, int y) Estampar(int x0, int y0, Destino d, bool soVazio)
    {
        string[] linhas = ModeloTemplo.Linhas;
        for (int j = 0; j < ModeloTemplo.Altura; j++)
        {
            string l = linhas[j];
            for (int i = 0; i < ModeloTemplo.Largura; i++)
            {
                char c = l[i];
                if (c == '.') continue;
                int x = x0 + i, y = y0 + j;
                if (!WorldGen.InWorld(x, y, 12)) continue;
                Tile t = Main.tile[x, y];
                int b = Bloco(c, d);
                if (b >= 0)
                {
                    if (soVazio && t.HasTile) continue;
                    t.ResetToType((ushort)b);
                    t.LiquidAmount = 0;
                }
                int w = Parede(c, d);
                if (w > 0 && !(soVazio && t.WallType != 0))
                    t.WallType = (ushort)w;
            }
        }
        int ax = x0 + ModeloTemplo.AltarX, ay = y0 + ModeloTemplo.AltarY;
        AltarDaFenda.Colocar(TipoDoAltar(d), ax, ay, Bloco('f', d));
        return (ax, ay);
    }

    // retângulo sem blocos nem paredes (o templo inteiro até um pouco abaixo do piso; a cauda de nuvem pode encostar)
    static bool Livre(int x0, int y0, int w, int h)
    {
        for (int i = x0 - 4; i < x0 + w + 4; i++)
            for (int j = y0; j < y0 + h; j++)
            {
                if (!WorldGen.InWorld(i, j, 12)) return false;
                Tile t = Main.tile[i, j];
                if (t.HasTile || t.WallType != 0) return false;
            }
        return true;
    }

    // 0.8.0j: o templo surge no meio do jogo, quando a progressão chega ao marco da dimensão (TemplosSystem). Procura no
    // céu um trecho sem blocos nem paredes do tamanho do templo, longe do ponto de nascer; com o céu cheio, usa o trecho
    // livre mais alto e desenha sem apagar nada do que já existe. Devolve o retângulo ocupado.
    public static Rectangle GerarUm(Destino d)
    {
        int W = ModeloTemplo.Largura, H = ModeloTemplo.Altura;
        int altoLivre = ModeloTemplo.Piso + 24;   // o que precisa estar vazio
        const int topo = 45;
        int fundoMax = Math.Max(topo + altoLivre + 4, (int)(Main.worldSurface * 0.62));
        int nx = Main.maxTilesX;
        // primeira linha ocupada de cada coluna, de cima para baixo
        var livreAte = new int[nx];
        for (int x = 0; x < nx; x++)
        {
            int y = topo;
            if (x >= 20 && x < nx - 20)
                for (; y < fundoMax; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (t.HasTile || t.WallType != 0) break;
                }
            livreAte[x] = y;
        }
        var bons = new List<(int x0, int y0)>();
        int melhorX = 64, melhor = int.MinValue;
        for (int x0 = 64; x0 + W + 64 < nx; x0 += 4)
        {
            int cx = x0 + ModeloTemplo.AltarX + 3;
            if (Math.Abs(cx - Main.spawnTileX) < 60) continue;
            int menor = int.MaxValue;
            for (int x = x0 - 4; x < x0 + W + 4; x++) menor = Math.Min(menor, livreAte[x]);
            int maisBaixo = Math.Min(fundoMax, menor) - altoLivre;   // o y0 mais baixo que ainda cabe
            if (maisBaixo >= topo)
                bons.Add((x0, topo + Main.rand.Next(maisBaixo - topo + 1)));
            if (menor > melhor) { melhor = menor; melhorX = x0; }
        }
        int ex = melhorX, ey = topo;
        if (bons.Count > 0) (ex, ey) = bons[Main.rand.Next(bons.Count)];
        Estampar(ex, ey, d, true);
        WorldGen.RangeFrame(ex - 2, ey - 2, ex + W + 2, ey + H + 2);
        Ruptura.Instance.Logger.Info($"Templo do céu ({d}) em {ex},{ey}" + (bons.Count == 0 ? " (céu cheio: desenhado sem apagar nada)" : ""));
        return new Rectangle(ex, ey, W, H);
    }
}

// 0.8.0j: guarda quais templos já surgiram e faz cada um aparecer no seu marco: o do Sonho depois do Olho de Cthulhu,
// o da Forja depois que uma máquina grande cai (o mesmo marco que desperta a Fenda da Forja) e o do Tear depois do
// Senhor da Lua (o marco da Fenda do Tear).
public class TemplosSystem : ModSystem
{
    public static bool Sonho, Forja, Tear;

    public override void ClearWorld() => Sonho = Forja = Tear = false;

    public override void SaveWorldData(TagCompound tag)
    {
        if (Sonho) tag["temploSonho"] = true;
        if (Forja) tag["temploForja"] = true;
        if (Tear) tag["temploTear"] = true;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        Sonho = tag.ContainsKey("temploSonho");
        Forja = tag.ContainsKey("temploForja");
        Tear = tag.ContainsKey("temploTear");
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(Sonho);
        writer.Write(Forja);
        writer.Write(Tear);
    }

    public override void NetReceive(BinaryReader reader)
    {
        Sonho = reader.ReadBoolean();
        Forja = reader.ReadBoolean();
        Tear = reader.ReadBoolean();
    }

    public static bool Marco(Destino d) => d switch
    {
        Destino.Sonho => NPC.downedBoss1,
        Destino.Forja => NPC.downedMechBossAny,
        _ => NPC.downedMoonlord,
    };

    static bool Subdimensao()
    {
        try { return SubworldLoader.InSubworld; }
        catch (Exception) { return false; }
    }

    // um templo por vez, para não pesar num quadro só quando um mundo antigo já passou de vários marcos
    public override void PostUpdateWorld()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Main.GameUpdateCount % 30 != 0 || Subdimensao()) return;
        if (!Sonho && Marco(Destino.Sonho)) { Sonho = true; Surgir(Destino.Sonho); }
        else if (!Forja && Marco(Destino.Forja)) { Forja = true; Surgir(Destino.Forja); }
        else if (!Tear && Marco(Destino.Tear)) { Tear = true; Surgir(Destino.Tear); }
    }

    static void Surgir(Destino d)
    {
        try
        {
            Rectangle r = TemplosDoCeu.GerarUm(d);
            string chave = "Mods.Ruptura.Efeitos.TemploSurgiu" + d;
            Color cor = d == Destino.Sonho ? new Color(140, 180, 255) : d == Destino.Forja ? new Color(255, 160, 80) : new Color(210, 160, 255);
            if (Main.netMode == NetmodeID.Server) ChatHelper.BroadcastChatMessage(NetworkText.FromKey(chave), cor);
            else Main.NewText(Language.GetTextValue(chave), cor);
            if (Main.netMode == NetmodeID.Server)
                for (int x = r.X; x < r.Right; x += 40)
                    for (int y = r.Y; y < r.Bottom; y += 40)
                        NetMessage.SendTileSquare(-1, x, y, 40, 40);
        }
        catch (Exception e) { Ruptura.Instance.Logger.Error("Templo do céu (" + d + "): " + e); }
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }
}
