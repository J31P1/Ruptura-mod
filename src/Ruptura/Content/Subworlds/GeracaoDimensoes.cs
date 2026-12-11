using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace Ruptura.Content.Subworlds;

// Peças de geração usadas pelas dimensões: cavernas, masmorras com salas ligadas, baús com saque, vasos e armadilhas.
public static class GeracaoDimensoes
{
    public static bool Dentro(int x, int y, int folga = 12) => WorldGen.InWorld(x, y, folga);

    public static void Limpar(int x, int y)
    {
        if (!Dentro(x, y, 2)) return;
        Tile t = Main.tile[x, y];
        t.ClearTile();
        t.LiquidAmount = 0;
    }

    public static void Por(int x, int y, ushort tipo)
    {
        if (!Dentro(x, y, 2)) return;
        Main.tile[x, y].ResetToType(tipo);
    }

    public static bool Solido(int x, int y)
    {
        if (!Dentro(x, y, 2)) return true;
        Tile t = Main.tile[x, y];
        return t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType];
    }

    // cavernas: túneis que serpenteiam (minhocas) e salões arredondados, só dentro do retângulo dado
    public static void Cavernas(Rectangle area, int tuneis, int saloes, Func<int, int, bool> pode = null)
    {
        var rng = WorldGen.genRand;
        for (int n = 0; n < tuneis; n++)
        {
            double x = rng.Next(area.Left, area.Right), y = rng.Next(area.Top, area.Bottom);
            double ang = rng.NextDouble() * Math.PI * 2;
            int passos = rng.Next(60, 180);
            double raio = rng.Next(2, 4);
            for (int p = 0; p < passos; p++)
            {
                ang += (rng.NextDouble() - 0.5) * 0.5;
                x += Math.Cos(ang) * 1.6;
                y += Math.Sin(ang) * 1.0;
                if (x < area.Left || x > area.Right) ang = Math.PI - ang;
                if (y < area.Top || y > area.Bottom) ang = -ang;
                x = Math.Clamp(x, area.Left, area.Right);
                y = Math.Clamp(y, area.Top, area.Bottom);
                double r = raio + Math.Sin(p * 0.15) * 1.2;
                for (int dx = (int)-r; dx <= r; dx++)
                    for (int dy = (int)-r; dy <= r; dy++)
                        if (dx * dx + dy * dy <= r * r && (pode == null || pode((int)x + dx, (int)y + dy)))
                            Limpar((int)x + dx, (int)y + dy);
            }
        }
        for (int n = 0; n < saloes; n++)
        {
            int cx = rng.Next(area.Left + 10, area.Right - 10), cy = rng.Next(area.Top + 8, area.Bottom - 8);
            int rx = rng.Next(8, 18), ry = rng.Next(5, 10);
            for (int dx = -rx; dx <= rx; dx++)
                for (int dy = -ry; dy <= ry; dy++)
                {
                    double q = dx * dx / (double)(rx * rx) + dy * dy / (double)(ry * ry);
                    double borda = 1.0 - 0.18 * Math.Sin(dx * 0.7 + dy * 1.3);
                    if (q <= borda && (pode == null || pode(cx + dx, cy + dy))) Limpar(cx + dx, cy + dy);
                }
        }
    }

    // espalha vasos nos chãos das cavernas de uma área
    public static void VasosNasCavernas(Rectangle area, int quantos, int estilo0, int estilos)
    {
        var rng = WorldGen.genRand;
        for (int tent = 0, feitos = 0; tent < quantos * 30 && feitos < quantos; tent++)
        {
            int x = rng.Next(area.Left, area.Right), y = rng.Next(area.Top, area.Bottom);
            if (Solido(x, y) || !Solido(x, y + 1) || !Solido(x + 1, y + 1) || Solido(x + 1, y) || Solido(x, y - 1) || Solido(x + 1, y - 1)) continue;
            if (Main.tile[x, y].LiquidAmount > 0) continue;
            if (WorldGen.PlacePot(x, y, 28, estilo0 + rng.Next(estilos))) feitos++;
        }
    }

    // baú com saque. Precisa de chão de 2 blocos e espaço 2x2. Devolve false se não coube
    public static bool Bau(int x, int y, int estilo, List<(int item, int min, int max)> saque, int itens)
    {
        if (!Solido(x, y + 1) || !Solido(x + 1, y + 1)) return false;
        for (int dx = 0; dx < 2; dx++)
            for (int dy = -1; dy <= 0; dy++)
                Limpar(x + dx, y + dy);
        int i = WorldGen.PlaceChest(x, y, 21, false, estilo);
        if (i < 0) i = WorldGen.PlaceChest(x + 1, y, 21, false, estilo);
        if (i < 0 || Main.chest[i].IsNull) return false;
        var rng = WorldGen.genRand;
        int k = 0;
        // o primeiro item é sempre o "prêmio" da lista
        var lista = new List<(int item, int min, int max)>(saque);
        if (lista.Count > 0)
        {
            var p = lista[0];
            Main.chest[i].item[k].SetDefaults(p.item);
            Main.chest[i].item[k].stack = (short)rng.Next(p.min, p.max + 1);
            k++;
            lista.RemoveAt(0);
        }
        for (; k < itens && lista.Count > 0; k++)
        {
            int j = rng.Next(lista.Count);
            var e = lista[j];
            lista.RemoveAt(j);
            Main.chest[i].item[k].SetDefaults(e.item);
            Main.chest[i].item[k].stack = (short)Math.Min(Main.chest[i].item[k].maxStack, rng.Next(e.min, e.max + 1));
        }
        return true;
    }

    public class Estilo
    {
        public ushort Tijolo, Detalhe;
        public ushort Parede;
        public int Plataforma, Bau, Vaso0, Tocha;
        public List<(int, int, int)> Saque;
        public List<(int, int, int)> Premios;   // um destes vai como primeiro item de cada baú
    }

    // Masmorra: grade de salas ligadas por corredores e poços, como um labirinto sem becos fechados.
    // Cada sala pode ter baú, vasos, móveis e tochas; os corredores têm armadilhas de dardo, pedregulhos e espinhos.
    public static void Masmorra(int x0, int y0, int colunas, int linhas, Estilo e, out Point entrada)
    {
        var rng = WorldGen.genRand;
        const int CW = 24, CH = 15;
        int w = colunas * CW + 4, h = linhas * CH + 4;
        // bloco maciço de tijolo
        for (int x = x0; x < x0 + w; x++)
            for (int y = y0; y < y0 + h; y++)
            {
                if (!Dentro(x, y)) continue;
                Por(x, y, e.Tijolo);
                Main.tile[x, y].WallType = e.Parede;
            }
        // salas
        var salas = new Rectangle[colunas, linhas];
        for (int cx = 0; cx < colunas; cx++)
            for (int cy = 0; cy < linhas; cy++)
            {
                int sw = rng.Next(14, CW - 3), sh = rng.Next(8, CH - 3);
                int sx = x0 + 2 + cx * CW + rng.Next(1, CW - sw - 1), sy = y0 + 2 + cy * CH + rng.Next(1, CH - sh - 1);
                salas[cx, cy] = new Rectangle(sx, sy, sw, sh);
                for (int x = sx; x < sx + sw; x++)
                    for (int y = sy; y < sy + sh; y++)
                        Limpar(x, y);
                // pilares e arcos nos cantos
                for (int y = sy; y < sy + 2; y++) { Por(sx, y, e.Detalhe); Por(sx + sw - 1, y, e.Detalhe); }
            }
        // labirinto: busca em profundidade ligando as salas
        var visto = new bool[colunas, linhas];
        var pilha = new Stack<Point>();
        pilha.Push(new Point(0, 0));
        visto[0, 0] = true;
        int[] dxs = { 1, -1, 0, 0 }, dys = { 0, 0, 1, -1 };
        while (pilha.Count > 0)
        {
            Point a = pilha.Peek();
            var viz = new List<int>();
            for (int d = 0; d < 4; d++)
            {
                int nx = a.X + dxs[d], ny = a.Y + dys[d];
                if (nx >= 0 && ny >= 0 && nx < colunas && ny < linhas && !visto[nx, ny]) viz.Add(d);
            }
            if (viz.Count == 0) { pilha.Pop(); continue; }
            int dd = viz[rng.Next(viz.Count)];
            Point b = new(a.X + dxs[dd], a.Y + dys[dd]);
            visto[b.X, b.Y] = true;
            Ligar(salas[a.X, a.Y], salas[b.X, b.Y], dd < 2, e);
            pilha.Push(b);
        }
        // algumas ligações extras para dar voltas
        for (int n = 0; n < colunas * linhas / 3; n++)
        {
            int cx = rng.Next(colunas - 1), cy = rng.Next(linhas);
            Ligar(salas[cx, cy], salas[cx + 1, cy], true, e);
        }
        // conteúdo das salas
        for (int cx = 0; cx < colunas; cx++)
            for (int cy = 0; cy < linhas; cy++)
                Mobiliar(salas[cx, cy], e, rng.Next(100) < 45 || (cx == colunas - 1 && cy == linhas - 1));
        var s0 = salas[0, 0];
        entrada = new Point(s0.X + s0.Width / 2, s0.Y);
    }

    static void Ligar(Rectangle a, Rectangle b, bool horizontal, Estilo e)
    {
        var rng = WorldGen.genRand;
        if (horizontal)
        {
            Rectangle esq = a.X < b.X ? a : b, dir = a.X < b.X ? b : a;
            int y = Math.Max(esq.Bottom, dir.Bottom) - 1;
            y = Math.Min(y, Math.Min(esq.Bottom, dir.Bottom) - 1);
            int x1 = esq.Right - 1, x2 = dir.Left;
            for (int x = x1; x <= x2; x++)
                for (int dy = 0; dy < 4; dy++) Limpar(x, y - dy);
            // armadilha no corredor
            int meio = (x1 + x2) / 2;
            if (x2 - x1 > 5 && rng.Next(100) < 45) WorldGen.placeTrap(meio, y - 1, rng.Next(100) < 75 ? 0 : 1);
            else if (x2 - x1 > 6 && rng.Next(100) < 30)
            {
                // fosso de espinhos com uma ponte de plataforma
                for (int x = meio - 2; x <= meio + 2; x++)
                {
                    Limpar(x, y + 1);
                    Limpar(x, y + 2);
                    Por(x, y + 3, TileID.Spikes);
                    WorldGen.PlaceTile(x, y - 3, TileID.Platforms, true, true, -1, e.Plataforma);
                }
            }
        }
        else
        {
            Rectangle cima = a.Y < b.Y ? a : b, baixo = a.Y < b.Y ? b : a;
            int x = Math.Clamp((cima.Center.X + baixo.Center.X) / 2, Math.Max(cima.Left, baixo.Left) + 2, Math.Min(cima.Right, baixo.Right) - 3);
            if (Math.Min(cima.Right, baixo.Right) - Math.Max(cima.Left, baixo.Left) < 5) x = cima.Center.X;
            int y1 = cima.Bottom - 1, y2 = baixo.Top;
            for (int y = y1; y <= y2; y++)
                for (int dx = -1; dx <= 2; dx++) Limpar(x + dx, y);
            // plataformas para subir e descer
            for (int y = y1 + 1; y <= y2; y += 5)
                for (int dx = -1; dx <= 2; dx++) WorldGen.PlaceTile(x + dx, y, TileID.Platforms, true, true, -1, e.Plataforma);
            // caso o poço desça direto num corredor sem chão de sala, garante o chão da sala de baixo
            for (int dx = -1; dx <= 2; dx++)
                if (!Solido(x + dx, baixo.Bottom)) Por(x + dx, baixo.Bottom, e.Tijolo);
        }
    }

    static void Mobiliar(Rectangle r, Estilo e, bool comBau)
    {
        var rng = WorldGen.genRand;
        int chao = r.Bottom - 1;
        // tochas nas paredes
        WorldGen.PlaceTile(r.Left + 1, r.Top + 2, TileID.Torches, true, false, -1, e.Tocha);
        WorldGen.PlaceTile(r.Right - 2, r.Top + 2, TileID.Torches, true, false, -1, e.Tocha);
        // estante de plataforma no meio da sala alta
        if (r.Height >= 10)
            for (int x = r.Left + 3; x < r.Right - 3; x++)
                if ((x - r.Left) % 9 < 5) WorldGen.PlaceTile(x, chao - 5, TileID.Platforms, true, true, -1, e.Plataforma);
        // baú no canto
        if (comBau)
        {
            var saque = new List<(int, int, int)>();
            if (e.Premios != null && e.Premios.Count > 0) saque.Add(e.Premios[rng.Next(e.Premios.Count)]);
            saque.AddRange(e.Saque);
            int bx = rng.NextBool() ? r.Left + 2 : r.Right - 4;
            Bau(bx, chao, e.Bau, saque, rng.Next(5, 9));
        }
        // vasos pelo chão
        int vasos = rng.Next(1, 4);
        for (int n = 0; n < vasos * 6 && vasos > 0; n++)
        {
            int x = rng.Next(r.Left + 1, r.Right - 2);
            if (WorldGen.PlacePot(x, chao, 28, e.Vaso0 + rng.Next(3))) vasos--;
        }
        // móveis
        if (rng.Next(100) < 50) WorldGen.PlaceTile(r.Center.X, chao, TileID.Tables, true, false, -1, 0);
        if (rng.Next(100) < 40) WorldGen.PlaceTile(r.Center.X + 3, chao, TileID.Bookcases, true, false, -1, 0);
        if (rng.Next(100) < 35) WorldGen.PlaceTile(r.Center.X, r.Top, TileID.Chandeliers, true, false, -1, 0);
        // teias e correntes de enfeite
        for (int n = 0; n < 3; n++)
        {
            int x = rng.Next(r.Left, r.Right);
            if (!Main.tile[x, r.Top].HasTile) WorldGen.PlaceTile(x, r.Top, TileID.Cobweb, true, false);
        }
    }

    // poço vertical de um ponto da superfície até a entrada da masmorra
    public static void Poco(int x, int yTopo, int yFundo, int plataforma)
    {
        for (int y = yTopo; y <= yFundo; y++)
            for (int dx = -1; dx <= 2; dx++) Limpar(x + dx, y);
        for (int y = yTopo + 4; y <= yFundo; y += 6)
            for (int dx = -1; dx <= 2; dx++) WorldGen.PlaceTile(x + dx, y, TileID.Platforms, true, true, -1, plataforma);
    }

    // ---------------------------------------------------------------- 0.8.0n: camadas, selos e peças das dimensões novas

    // faixa de selo de lado a lado do mapa (linhas y0..y1), sem parede atrás: ao se desfazer, vira a pedra da camada
    public static void Faixa(int y0, int y1, ushort selo)
    {
        for (int x = 0; x < Main.maxTilesX; x++)
            for (int y = y0; y <= y1; y++)
            {
                if (y < 0 || y >= Main.maxTilesY) continue;
                Tile t = Main.tile[x, y];
                t.ResetToType(selo);
                t.WallType = 0;
                t.LiquidAmount = 0;
            }
    }

    // passagem vertical que atravessa uma faixa de selo: vão acima e abaixo e, dentro da faixa, selo com parede atrás
    // (a parede marca o pedaço que vira vão quando o selo se desfaz). Câmaras nas pontas garantem que ela dê em algum lugar.
    public static void Passagem(int x, int yTopo, int yFundo, int y0Faixa, int y1Faixa, int largura, ushort selo, ushort parede, bool agua)
    {
        for (int y = yTopo; y <= yFundo; y++)
            for (int dx = 0; dx < largura; dx++)
            {
                int xx = x + dx;
                if (!Dentro(xx, y, 4)) continue;
                Tile t = Main.tile[xx, y];
                if (y >= y0Faixa && y <= y1Faixa)
                {
                    t.ResetToType(selo);
                    t.WallType = parede;
                    t.LiquidAmount = 0;
                    continue;
                }
                t.ClearTile();
                t.WallType = parede;
                if (agua) { t.LiquidType = LiquidID.Water; t.LiquidAmount = 255; }
                else t.LiquidAmount = 0;
            }
        Oco(x + largura / 2, yTopo, 8, 4, parede, agua);
        Oco(x + largura / 2, yFundo, 8, 4, parede, agua);
    }

    // um oco arredondado (sala de caverna), com parede e, se pedido, cheio de água
    public static void Oco(int cx, int cy, int rx, int ry, ushort parede, bool agua)
    {
        for (int dx = -rx; dx <= rx; dx++)
            for (int dy = -ry; dy <= ry; dy++)
            {
                if (dx * dx / (double)(rx * rx) + dy * dy / (double)(ry * ry) > 1.0) continue;
                int x = cx + dx, y = cy + dy;
                if (!Dentro(x, y, 4)) continue;
                Tile t = Main.tile[x, y];
                if (t.HasTile && TileLoader.GetTile(t.TileType) is SeloDoVeu) continue;
                t.ClearTile();
                if (parede != 0) t.WallType = parede;
                if (agua) { t.LiquidType = LiquidID.Water; t.LiquidAmount = 255; }
            }
    }

    // bolsão fechado por uma casca de selo (sem parede atrás): por dentro, pedra com manchas de minério e um vão no meio
    public static void Bolsao(int cx, int cy, int rx, int ry, ushort selo, int minerio, ushort pedra, ushort paredeDentro)
    {
        var rng = WorldGen.genRand;
        var manchas = new List<Point>();
        for (int n = 0; n < 6; n++)
            manchas.Add(new Point(cx + rng.Next(-rx + 2, rx - 1), cy + rng.Next(-ry + 2, ry - 1)));
        for (int dx = -rx - 2; dx <= rx + 2; dx++)
            for (int dy = -ry - 2; dy <= ry + 2; dy++)
            {
                int x = cx + dx, y = cy + dy;
                if (!Dentro(x, y, 6)) continue;
                double q = dx * dx / (double)(rx * rx) + dy * dy / (double)(ry * ry);
                double qc = dx * dx / (double)((rx + 2) * (rx + 2)) + dy * dy / (double)((ry + 2) * (ry + 2));
                Tile t = Main.tile[x, y];
                if (q <= 1.0)
                {
                    t.WallType = paredeDentro;
                    t.LiquidAmount = 0;
                    if (q < 0.4) { t.ClearTile(); continue; }
                    bool veio = false;
                    foreach (Point m in manchas)
                        if ((m.X - x) * (m.X - x) + (m.Y - y) * (m.Y - y) <= 4) { veio = true; break; }
                    t.ResetToType(veio && minerio > 0 ? (ushort)minerio : pedra);
                }
                else if (qc <= 1.0)
                {
                    t.ResetToType(selo);
                    t.WallType = 0;
                    t.LiquidAmount = 0;
                }
            }
    }

    // cama de pedra dos dormentes: dois pés de laje e um tampo de plataforma, às vezes com teia por cima
    public static void CamaDePedra(int x, int chao, int plataforma)
    {
        var rng = WorldGen.genRand;
        for (int dx = 0; dx < 5; dx++)
            for (int dy = 1; dy <= 3; dy++) Limpar(x + dx, chao - dy);
        Por(x, chao - 1, TileID.StoneSlab);
        Por(x + 4, chao - 1, TileID.StoneSlab);
        for (int dx = 0; dx < 5; dx++) WorldGen.PlaceTile(x + dx, chao - 2, TileID.Platforms, true, true, -1, plataforma);
        if (rng.Next(100) < 55)
            for (int dx = 1; dx < 4; dx++)
                if (rng.Next(100) < 70) WorldGen.PlaceTile(x + dx, chao - 3, TileID.Cobweb, true, false);
    }

    // teias espalhadas no ar de uma área (só onde há parede atrás e nada na frente)
    public static void Teias(Rectangle r, int quantas)
    {
        var rng = WorldGen.genRand;
        for (int n = 0; n < quantas * 3 && quantas > 0; n++)
        {
            int x = rng.Next(r.Left, r.Right), y = rng.Next(r.Top, r.Bottom);
            if (!Dentro(x, y, 4)) continue;
            Tile t = Main.tile[x, y];
            if (t.HasTile || t.LiquidAmount > 0 || t.WallType == 0) continue;
            if (WorldGen.PlaceTile(x, y, TileID.Cobweb, true, false)) quantas--;
        }
    }

    // corda para subir: de yTopo até yFundo, só onde não há bloco
    public static void Corda(int x, int yTopo, int yFundo, int tipo = TileID.Rope)
    {
        for (int y = yTopo; y <= yFundo; y++)
            if (Dentro(x, y, 4) && !Main.tile[x, y].HasTile) WorldGen.PlaceTile(x, y, tipo, true, true);
    }
}
