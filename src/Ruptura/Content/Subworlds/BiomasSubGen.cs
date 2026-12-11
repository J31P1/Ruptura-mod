using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Ruptura.Content.Biomas;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using static Ruptura.Content.Subworlds.GeracaoDimensoes;

namespace Ruptura.Content.Subworlds;

// Passos de geração dos cinco biomas de baixo (0.8.0n). Rodam depois que a dimensão abriu as cavernas, os selos
// e os bolsões, e só vestem o que já existe: não mexem em selo, bolsão nem passagem.
public static class BiomasSubGen
{
    static ushort T<B>() where B : ModTile => (ushort)ModContent.TileType<B>();

    static bool Protegido(int x, int y)
    {
        if (!Dentro(x, y, 2)) return true;
        Tile t = Main.tile[x, y];
        if (!t.HasTile) return false;
        return TileLoader.GetTile(t.TileType) is SeloDoVeu || t.TileType == T<PedraDoTear>();
    }

    // algum selo ou bolsão dentro do retângulo?
    static bool AreaProtegida(int x0, int y0, int w, int h)
    {
        for (int x = x0; x < x0 + w; x++)
            for (int y = y0; y < y0 + h; y++)
                if (Protegido(x, y)) return true;
        return false;
    }

    static bool PertoDoAr(int x, int y, int d)
    {
        for (int dx = -d; dx <= d; dx++)
            for (int dy = -d; dy <= d; dy++)
                if (Dentro(x + dx, y + dy, 2) && !Main.tile[x + dx, y + dy].HasTile) return true;
        return false;
    }

    static bool Ar(int x, int y) => Dentro(x, y, 2) && !Main.tile[x, y].HasTile;

    // ================================================================ Sonho: Leito dos Pesadelos
    public static void Leito(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Sujando o Leito de pesadelo";
        var rng = WorldGen.genRand;
        Rectangle r = SonhoAfogado.Leito;
        ushort lodo = T<LodoDoPesadelo>();
        // lodo nas paredes das cavernas, em manchas
        for (int x = r.Left; x < r.Right; x++)
        {
            for (int y = r.Top; y < r.Bottom; y++)
            {
                Tile t = Main.tile[x, y];
                if (!t.HasTile) continue;
                ushort ty = t.TileType;
                if (ty != TileID.Mud && ty != TileID.Stone && ty != TileID.MushroomGrass && ty != TileID.BlueMoss) continue;
                double n = Math.Sin(x * 0.07) + Math.Sin(y * 0.11 + x * 0.03) + Math.Sin((x + y) * 0.05);
                if (n < -0.6 || !PertoDoAr(x, y, 2)) continue;
                t.ResetToType(lodo);
            }
            if (x % 100 == 0) progress.Set(0.7f * (x - r.Left) / r.Width);
        }
        // olhos nas paredes
        ushort olho = T<OlhoDoPesadelo>();
        for (int tent = 0, feitos = 0; tent < 1500 && feitos < 55; tent++)
        {
            int x = rng.Next(r.Left + 4, r.Right - 4), y = rng.Next(r.Top + 4, r.Bottom - 2);
            bool livre = true;
            for (int dx = 0; dx < 2 && livre; dx++)
                for (int dy = -1; dy <= 0 && livre; dy++)
                {
                    Tile t = Main.tile[x + dx, y + dy];
                    livre = !t.HasTile && t.WallType != 0 && t.LiquidAmount == 0;
                }
            if (!livre || !PertoDoAr(x, y, 1)) continue;
            if (WorldGen.PlaceObject(x, y, olho, true)) feitos++;
        }
    }

    // ================================================================ Sonho: Raízes do Sono
    public static void Raizes(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Cristalizando as Raízes do Sono";
        var rng = WorldGen.genRand;
        Rectangle r = SonhoAfogado.Raizes;
        ushort raiz = T<RaizDeCristal>();
        // veios de cristal que serpenteiam pela rocha
        for (int n = 0; n < 80; n++)
        {
            double x = rng.Next(r.Left + 6, r.Right - 6), y = rng.Next(r.Top + 4, r.Bottom - 4);
            double ang = rng.NextDouble() * Math.PI * 2;
            int passos = rng.Next(30, 90);
            for (int p = 0; p < passos; p++)
            {
                ang += (rng.NextDouble() - 0.5) * 0.6;
                x += Math.Cos(ang);
                y += Math.Sin(ang) * 0.7;
                if (y < r.Top + 2 || y > r.Bottom - 2) ang = -ang;
                int lx = (int)x, ly = (int)y;
                for (int dx = 0; dx < 2; dx++)
                {
                    if (!Dentro(lx + dx, ly, 8)) continue;
                    Tile t = Main.tile[lx + dx, ly];
                    if (t.HasTile && (t.TileType == TileID.Stone || t.TileType == TileID.Mud || t.TileType == TileID.BlueMoss))
                        t.ResetToType(raiz);
                }
            }
        }
        progress.Set(0.3f);
        // raízes penduradas dos tetos
        for (int tent = 0, feitos = 0; tent < 3000 && feitos < 220; tent++)
        {
            int x = rng.Next(r.Left + 2, r.Right - 2), y = rng.Next(r.Top + 2, r.Bottom - 2);
            if (!Ar(x, y) || !Solido(x, y - 1) || Protegido(x, y - 1) || Main.tile[x, y].LiquidAmount > 0) continue;
            int comp = rng.Next(3, 9);
            for (int k = 0; k < comp && Ar(x, y + k) && Ar(x, y + k + 2); k++)
                Main.tile[x, y + k].ResetToType(raiz);
            feitos++;
        }
        progress.Set(0.55f);
        Camaras(r, raiz);
    }

    static readonly List<(int, int, int)> SaqueMare = new()
    {
        (ItemID.NeptunesShell, 1, 1), (ItemID.GreaterHealingPotion, 2, 4), (ItemID.GillsPotion, 1, 3), (ItemID.CrystalShard, 4, 9),
        (ItemID.SoulofLight, 2, 5), (ItemID.SoulofNight, 2, 5), (ItemID.Coral, 2, 6), (ItemID.WhitePearl, 1, 1), (ItemID.GoldCoin, 2, 6),
    };

    // seis câmaras de maré fechadas por uma casca de cristal, com um poço e corda por cima
    static void Camaras(Rectangle r, ushort raiz)
    {
        var rng = WorldGen.genRand;
        var passagens = SonhoAfogado.Passagens;
        int fatia = r.Width / 6;
        for (int i = 0; i < 6; i++)
        {
            int rx = rng.Next(14, 20), ry = rng.Next(8, 12);
            int cx = 0, cy = 0;
            bool ok = false;
            for (int tent = 0; tent < 8 && !ok; tent++)
            {
                cx = r.Left + fatia * i + fatia / 2 + rng.Next(-fatia / 3, fatia / 3 + 1);
                cy = rng.Next(r.Top + ry + 8, r.Bottom - ry - 5);
                ok = !AreaProtegida(cx - rx - 6, cy - ry - 6, rx * 2 + 12, ry * 2 + 12);
                foreach (int px in passagens)
                    if (Math.Abs(px - cx) < rx + 10) ok = false;
            }
            if (!ok) continue;
            for (int x = cx - rx - 3; x <= cx + rx + 3; x++)
                for (int y = cy - ry - 3; y <= cy + ry + 3; y++)
                {
                    if (!Dentro(x, y, 8)) continue;
                    double dx = (x - cx) / (double)rx, dy = (y - cy) / (double)ry;
                    double de = (x - cx) / (double)(rx + 2.5), dd = (y - cy) / (double)(ry + 2.5);
                    Tile t = Main.tile[x, y];
                    if (dx * dx + dy * dy <= 1.0)
                    {
                        t.ClearTile();
                        t.LiquidAmount = 0;
                        t.WallType = MareSistema.ParedeMare;
                    }
                    else if (de * de + dd * dd <= 1.0)
                    {
                        t.ResetToType(raiz);
                        t.LiquidAmount = 0;
                    }
                }
            // o poço sobe da câmara até a primeira caverna (no máximo até o topo das Raízes)
            int topo = cy - ry - 1;
            int yy = topo;
            bool achou = false;
            for (; yy > r.Top + 2; yy--)
            {
                bool vazio = Ar(cx - 1, yy) && Ar(cx, yy) && Ar(cx + 1, yy) && yy < cy - ry - 4;
                if (vazio) { achou = true; break; }
                for (int dx = -1; dx <= 1; dx++)
                {
                    Tile t = Main.tile[cx + dx, yy];
                    t.ClearTile();
                    t.LiquidAmount = 0;
                    if (t.WallType == MareSistema.ParedeMare) t.WallType = WallID.Cave2Unsafe;
                }
            }
            if (!achou) yy = Math.Max(yy, r.Top + 2);
            Corda(cx, yy + 1, cy + ry - 2);
            // um baú no fundo, para valer a descida
            int fundo = cy + ry;
            while (fundo > cy && Solido(cx + 4, fundo)) fundo--;
            for (int dx = 4; dx <= 5; dx++)
                if (!Solido(cx + dx, fundo + 1)) Por(cx + dx, fundo + 1, raiz);
            Bau(cx + 4, fundo, 17, SaqueMare, 6);
        }
    }

    // ================================================================ Forja: Minas do Ferro Cego
    public static void Minas(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Escorando as Minas do Ferro Cego";
        var rng = WorldGen.genRand;
        Rectangle r = ForjaSemSol.Minas;
        ushort rocha = T<RochaDeEscoria>(), vagoneta = T<VagonetaAbandonada>();
        int aco = ModContent.TileType<MinerioAcoSemSol>();
        for (int tent = 0, feitas = 0; tent < 60 && feitas < 11; tent++)
        {
            int comp = rng.Next(60, 141);
            int y = rng.Next(r.Top + 8, r.Bottom - 4);             // linha do chão
            int x0 = rng.Next(r.Left + 6, r.Right - comp - 6);
            if (AreaProtegida(x0 - 3, y - 7, comp + 6, 10)) continue;
            feitas++;
            int x1 = x0 + comp;
            // veios na parede da galeria (antes de cavar, para não tampar o trilho)
            for (int k = 0; k < 3; k++)
                WorldGen.TileRunner(rng.Next(x0, x1), y + (k == 0 ? rng.Next(1, 4) : -rng.Next(6, 10)), rng.Next(3, 5), rng.Next(3, 6),
                    k == 0 ? aco : rng.NextBool() ? TileID.Iron : TileID.Lead);
            for (int x = x0; x <= x1; x++)
            {
                for (int yy = y - 4; yy < y; yy++)
                {
                    Limpar(x, yy);
                    Main.tile[x, yy].WallType = WallID.Planked;
                }
                if (!Solido(x, y)) Por(x, y, rocha);
                if (!Solido(x, y - 5)) Por(x, y - 5, rocha);
            }
            // esteira em parte do chão (às vezes)
            int e0 = -1, e1 = -1;
            if (rng.Next(100) < 35)
            {
                e0 = x0 + comp / 3 + rng.Next(-6, 7);
                e1 = e0 + rng.Next(12, 21);
                ushort esteira = rng.NextBool() ? TileID.ConveyorBeltLeft : TileID.ConveyorBeltRight;
                for (int x = e0; x <= e1; x++) Por(x, y, esteira);
            }
            // trilho, longe das pontas (lá ficam as vagonetas)
            for (int x = x0 + 5; x <= x1 - 5; x++)
            {
                if (x >= e0 - 1 && x <= e1 + 1) continue;
                WorldGen.PlaceTile(x, y - 1, TileID.MinecartTrack, true, true);
            }
            for (int x = x0 + 5; x <= x1 - 5; x++)
                if (Main.tile[x, y - 1].HasTile && Main.tile[x, y - 1].TileType == TileID.MinecartTrack)
                    WorldGen.TileFrame(x, y - 1);
            // escoras: viga de madeira e travessa no teto
            for (int x = x0 + 3; x < x1 - 2; x += 9)
            {
                for (int yy = y - 4; yy <= y - 2; yy++)
                    WorldGen.PlaceTile(x, yy, TileID.WoodenBeam, true, true);
                for (int dx = -1; dx <= 1; dx++) Por(x + dx, y - 5, TileID.WoodBlock);
                if ((x - x0) % 18 == 3) WorldGen.PlaceTile(x + 1, y - 4, TileID.Torches, true, true, -1, 0);
            }
            if (rng.Next(100) < 70) WorldGen.PlaceObject(x1 - 2, y - 1, vagoneta, true);
            if (rng.Next(100) < 40) WorldGen.PlaceObject(x0 + 2, y - 1, vagoneta, true);
            progress.Set(feitas / 11f);
        }
    }

    // ================================================================ Forja: Fundo da Escória
    public static void Fundo(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Cobrindo o magma do Fundo da Escória";
        var rng = WorldGen.genRand;
        Rectangle r = ForjaSemSol.FundoEscoria;
        ushort crosta = T<CrostaDeEscoria>(), fumarola = T<FumarolaDeEscoria>();

        // poças de magma debaixo de chão de crosta (e algumas só com um vão de ar)
        for (int tent = 0, feitas = 0; tent < 900 && feitas < 38; tent++)
        {
            int x = rng.Next(r.Left + 6, r.Right - 26);
            int y = AcharChao(x, rng.Next(r.Top + 4, r.Bottom - 12), r.Bottom - 10);
            if (y < 0) continue;
            int w = rng.Next(10, 21), d = rng.Next(4, 8);
            bool lava = feitas < 26;
            if (!lava) d = 2;
            bool ok = true;
            int arEmCima = 0;
            for (int xx = x - 1; xx <= x + w + 1 && ok; xx++)
            {
                if (!Solido(xx, y)) { ok = false; break; }
                if (Ar(xx, y - 1)) arEmCima++;
                for (int yy = y + 1; yy <= y + d + 1; yy++)
                    if (!Solido(xx, yy) || Protegido(xx, yy)) { ok = false; break; }
            }
            if (!ok || arEmCima < (w + 3) * 0.7) continue;
            for (int xx = x; xx < x + w; xx++)
            {
                Por(xx, y, crosta);
                double k = (xx - x + 0.5) / w * 2 - 1;
                int fundo = (int)Math.Round(d * Math.Sqrt(Math.Max(0, 1 - k * k)));
                for (int yy = y + 1; yy <= y + Math.Max(1, fundo); yy++)
                {
                    Tile t = Main.tile[xx, yy];
                    t.ClearTile();
                    t.LiquidType = LiquidID.Lava;
                    t.LiquidAmount = lava ? (byte)255 : (byte)0;
                }
            }
            feitas++;
        }
        progress.Set(0.45f);

        // fumarolas no chão
        for (int tent = 0, feitas = 0; tent < 2500 && feitas < 40; tent++)
        {
            int x = rng.Next(r.Left + 4, r.Right - 6);
            int y = AcharChao(x, rng.Next(r.Top + 2, r.Bottom - 4), r.Bottom - 2);
            if (y < 0) continue;
            y--;   // a fumarola fica em cima do chão
            if (!Solido(x, y + 1) || !Solido(x + 1, y + 1) || Main.tile[x, y + 1].TileType == crosta || Main.tile[x + 1, y + 1].TileType == crosta) continue;
            bool livre = true;
            for (int dx = 0; dx < 2 && livre; dx++)
                for (int dy = 0; dy < 6 && livre; dy++)
                    livre = Ar(x + dx, y - dy) && Main.tile[x + dx, y - dy].LiquidAmount == 0;
            if (!livre) continue;
            if (WorldGen.PlaceObject(x, y, fumarola, true)) feitas++;
        }
        progress.Set(0.75f);

        // bolsões de magma presos na rocha (aparecem quando se cava)
        for (int tent = 0, feitos = 0; tent < 500 && feitos < 20; tent++)
        {
            int x = rng.Next(r.Left + 10, r.Right - 10), y = rng.Next(r.Top + 6, r.Bottom - 6);
            int rx = rng.Next(3, 6), ry = rng.Next(2, 4);
            if (AreaProtegida(x - rx - 2, y - ry - 2, rx * 2 + 5, ry * 2 + 5)) continue;
            bool macico = true;
            for (int xx = x - rx - 2; xx <= x + rx + 2 && macico; xx++)
                for (int yy = y - ry - 2; yy <= y + ry + 2 && macico; yy++)
                    macico = Solido(xx, yy);
            if (!macico) continue;
            for (int xx = x - rx; xx <= x + rx; xx++)
                for (int yy = y - ry; yy <= y + ry; yy++)
                {
                    double a = (xx - x) / (double)rx, b = (yy - y) / (double)ry;
                    if (a * a + b * b > 1) continue;
                    Tile t = Main.tile[xx, yy];
                    t.ClearTile();
                    t.LiquidType = LiquidID.Lava;
                    t.LiquidAmount = 255;
                }
            feitos++;
        }
    }

    // primeira linha de chão (sólido com ar em cima) descendo a partir de y0; -1 se não houver
    static int AcharChao(int x, int y0, int yMax)
    {
        for (int y = Math.Max(y0, 3); y <= yMax; y++)
            if (Solido(x, y) && Ar(x, y - 1) && Main.tile[x, y - 1].LiquidAmount == 0)
                return y;
        return -1;
    }

    // ================================================================ Tear: Avesso
    public static void Avesso(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Dando nós no avesso";
        var rng = WorldGen.genRand;
        Rectangle a = TearDimensao.Avesso, n = TearDimensao.Ninho;
        bool ForaDoNinho(int x, int folga) => x < n.Left - folga || x > n.Right + folga;
        ushort no = T<NoSolto>(), tecido = T<TecidoDoTear>(), trama = T<TramaCarmesim>();

        // nós pendurados nos tetos (o avesso do tecido, as linhas esticadas e as colunas)
        for (int tent = 0, feitos = 0; tent < 2500 && feitos < 110; tent++)
        {
            int x = rng.Next(a.Left + 4, a.Right - 4), y = rng.Next(a.Top, a.Bottom - 4);
            if (!ForaDoNinho(x, 10) || !Ar(x, y)) continue;
            int sobe = 0;
            while (sobe < 80 && Ar(x, y - 1) && y > a.Top) { y--; sobe++; }
            if (!Solido(x, y - 1) || !Ar(x, y + 1) || !Ar(x, y + 2) || !Ar(x, y + 3)) continue;
            if (WorldGen.PlaceObject(x, y, no, true, rng.Next(3))) feitos++;
        }
        progress.Set(0.4f);

        // remendos de outros mundos costurados no tecido: o pano de baixo aparece com a costura em volta
        ushort[] panos = { TileID.IceBlock, TileID.SnowBlock, TileID.HardenedSand, TileID.Glass, TileID.Marble, TileID.Granite, TileID.Sandstone };
        for (int tent = 0, feitos = 0; tent < 3000 && feitos < 70; tent++)
        {
            int x = rng.Next(a.Left + 6, a.Right - 6), y = rng.Next(a.Top + 2, ChaoAvessoAprox(a) + 2);
            if (!ForaDoNinho(x, 14)) continue;
            Tile c = Main.tile[x, y];
            if (!c.HasTile || (c.TileType != tecido && c.TileType != trama) || !PertoDoAr(x, y, 2)) continue;
            ushort pano = panos[rng.Next(panos.Length)];
            int raio = rng.Next(3, 8);
            for (int dx = -raio; dx <= raio; dx++)
                for (int dy = -raio; dy <= raio; dy++)
                {
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    if (d > raio || y + dy <= a.Top) continue;
                    if (!Dentro(x + dx, y + dy, 8)) continue;
                    Tile t = Main.tile[x + dx, y + dy];
                    if (!t.HasTile || (t.TileType != tecido && t.TileType != trama)) continue;
                    t.ResetToType(d > raio - 1.2 ? trama : pano);
                }
            feitos++;
        }
    }

    static int ChaoAvessoAprox(Rectangle a) => a.Bottom + 4;
}
