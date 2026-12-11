using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Ruptura.Content.Biomas;
using Ruptura.Content.Gerados;
using Ruptura.Content.Items.Cadernos;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace Ruptura.Common.Historia;

// Construções da história, originais, feitas em código. As técnicas vêm de construções de fãs (só como ideia):
// telhado em degraus com as bordas marteladas, vigas aparentes, paredes de fundo em duas camadas, janelas de vidro,
// casa de palafita sobre a água, navio encalhado, capela, torre, mansão gótica com cemitério, cúpula submersa e alto-forno.
// Cada uma guarda baús com cadernos do Oren e saque da época do jogo em que o lugar aparece.
public static partial class EstruturasHistoria
{
    static UnifiedRandom R => WorldGen.genRand;
    static bool Ok(int x, int y) => WorldGen.InWorld(x, y, 12);

    // ------------------------------------------------------------------ peças
    static void Por(int x, int y, int tipo)
    {
        if (!Ok(x, y)) return;
        Tile t = Main.tile[x, y];
        t.ResetToType((ushort)tipo);
        t.LiquidAmount = 0;
    }

    static void Meio(int x, int y, int tipo)
    {
        Por(x, y, tipo);
        if (Ok(x, y)) Main.tile[x, y].IsHalfBlock = true;
    }

    static void Vazio(int x, int y, bool tirarAgua = true)
    {
        if (!Ok(x, y)) return;
        Tile t = Main.tile[x, y];
        t.ClearTile();
        if (tirarAgua) t.LiquidAmount = 0;
    }

    static void Muro(int x, int y, int parede)
    {
        if (!Ok(x, y)) return;
        Main.tile[x, y].WallType = (ushort)parede;
    }

    static bool Solido(int x, int y)
    {
        if (!Ok(x, y)) return true;
        Tile t = Main.tile[x, y];
        return t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType];
    }

    static void Movel(int x, int chao, int tipo, int estilo = 0) => WorldGen.PlaceTile(x, chao - 1, tipo, true, false, -1, estilo);
    static void Tocha(int x, int y, int estilo) => WorldGen.PlaceTile(x, y, TileID.Torches, true, false, -1, estilo);
    static void Pendurar(int x, int tetoY, int tipo, int estilo = 0) => WorldGen.PlaceTile(x, tetoY + 1, tipo, true, false, -1, estilo);

    // prateleira de plataformas com livros em cima: quebrar os livros pode soltar um caderno (LivrosDaEstante)
    static void Estante(int x0, int w, int y, int estiloPlataforma)
    {
        for (int x = x0; x < x0 + w; x++)
        {
            WorldGen.PlaceTile(x, y, TileID.Platforms, true, true, -1, estiloPlataforma);
            if (R.Next(100) < 75) WorldGen.PlaceTile(x, y - 1, TileID.Books, true, false, -1, R.Next(5));
        }
    }

    // telhado de duas águas em degraus, com beiral; as pontas de cada degrau ficam inclinadas (martelo automático)
    static List<Point> Telhado(int x0, int x1, int yBase, int tipo, int beiral, int parede)
    {
        var bordas = new List<Point>();
        int esq = x0 - beiral, dir = x1 + beiral;
        for (int r = 0; esq + r <= dir - r; r++)
        {
            int y = yBase - r;
            for (int x = esq + r; x <= dir - r; x++)
            {
                bool borda = x == esq + r || x == dir - r || x == esq + r + 1 || x == dir - r - 1;
                if (borda) Por(x, y, tipo);
                else if (parede > 0 && x > x0 && x < x1) { Vazio(x, y); Muro(x, y, parede); }
            }
            bordas.Add(new Point(esq + r, y));
            bordas.Add(new Point(dir - r, y));
            // martelado: ◢ na borda esquerda, ◣ na direita (o degrau vira rampa)
            if (dir - r - (esq + r) >= 2)
            {
                if (Ok(esq + r, y)) Main.tile[esq + r, y].Slope = SlopeType.SlopeDownRight;
                if (Ok(dir - r, y)) Main.tile[dir - r, y].Slope = SlopeType.SlopeDownLeft;
            }
            else if (Ok(esq + r, y)) Main.tile[esq + r, y].IsHalfBlock = esq + r == dir - r;
        }
        return bordas;
    }

    static void Martelar(List<Point> bordas)
    {
        // as rampas já saem prontas do Telhado; aqui só garante que o enfeite em cima não tira a inclinação
        foreach (Point p in bordas)
            if (Ok(p.X, p.Y) && !Main.tile[p.X, p.Y].HasTile) Main.tile[p.X, p.Y].Slope = SlopeType.Solid;
    }

    public static void Moldar(int x0, int y0, int x1, int y1)
    {
        x0 = Math.Max(1, x0); y0 = Math.Max(1, y0); x1 = Math.Min(Main.maxTilesX - 2, x1); y1 = Math.Min(Main.maxTilesY - 2, y1);
        if (!WorldGen.generatingWorldOnThisThread) WorldGen.RangeFrame(x0, y0, x1, y1);
    }

    // baú no chão (linha "chao" é o piso); guarda os cadernos primeiro e depois o saque sorteado
    static int Bau(int x, int chao, int estilo, int[] livros, List<(int item, int min, int max)> saque, int itens, ushort tipo = TileID.Containers)
    {
        for (int dx = 0; dx < 2; dx++)
        {
            if (!Solido(x + dx, chao)) Por(x + dx, chao, TileID.WoodBlock);
            for (int dy = 1; dy <= 2; dy++) Vazio(x + dx, chao - dy, false);
        }
        int i = WorldGen.PlaceChest(x, chao - 1, tipo, false, estilo);
        if (i < 0 || Main.chest[i].IsNull) return -1;
        Chest c = Main.chest[i];
        if (livros != null) foreach (int n in livros) LivrosNoMundo.Guardar(c, LivrosTipo.De(n));
        var lista = new List<(int item, int min, int max)>(saque);
        int k = 0;
        for (int s = 0; s < c.item.Length && k < itens && lista.Count > 0; s++)
        {
            if (!c.item[s].IsAir) continue;
            int j = R.Next(lista.Count);
            var e = lista[j];
            lista.RemoveAt(j);
            if (e.item <= 0) continue;
            c.item[s].SetDefaults(e.item);
            c.item[s].stack = (short)Math.Min(c.item[s].maxStack, R.Next(e.min, e.max + 1));
            k++;
        }
        return i;
    }

    // uma arma ou acessório da origem (itens do catálogo), para o baú ter um prêmio da região
    static int Premio(Origem o)
    {
        var op = new List<int>();
        foreach (ItemGerado it in Registro.Itens)
            if (it.D.Origem == o && (it.D.Tipo == Tipo.Arma || it.D.Tipo == Tipo.Acessorio)) op.Add(it.Type);
        return op.Count > 0 ? op[R.Next(op.Count)] : 0;
    }

    static int Mat(Origem o, Tipo t) => Registro.ItemDaOrigem(o, t);

    // coloca cadernos em baús que já existem na área (dimensões): cada caderno num baú diferente
    public static void CadernosNosBaus(Rectangle area, params int[] livros)
    {
        var baus = new List<Chest>();
        for (int k = 0; k < Main.maxChests; k++)
        {
            Chest c = Main.chest[k];
            if (!c.IsNull && area.Contains(c.x, c.y)) baus.Add(c);
        }
        for (int i = baus.Count - 1; i > 0; i--) { int j = R.Next(i + 1); (baus[i], baus[j]) = (baus[j], baus[i]); }
        int b = 0;
        foreach (int n in livros)
            for (int tent = 0; tent < baus.Count; tent++, b++)
                if (LivrosNoMundo.Guardar(baus[b % baus.Count], LivrosTipo.De(n))) { b++; break; }
    }

    static int ChaoEm(int x, int yDe, int yAte)
    {
        for (int y = yDe; y < yAte; y++)
            if (Solido(x, y)) return y;
        return -1;
    }

    // ================================================================== Pântano de Ferrugem
    // Casa de palafita do Remendeiro (caderno 1) e um navio de sucata encalhado na lama (cadernos 2 e 3).
    public static void Pantano(int x0, int x1)
    {
        try { CasaDePalafita(x0 + (x1 - x0) / 3); } catch (Exception e) { Ruptura.Instance.Logger.Warn("Palafita: " + e.Message); }
        try { NavioEncalhado(x0 + (x1 - x0) * 2 / 3); } catch (Exception e) { Ruptura.Instance.Logger.Warn("Navio: " + e.Message); }
    }

    static int SuperficieSeca(int x)
    {
        for (int y = 40; y < Main.worldSurface + 60; y++)
        {
            Tile t = Main.tile[x, y];
            if (t.LiquidAmount > 0 && !t.HasTile) return y;   // água conta como chão para a palafita
            if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType]) return y;
        }
        return -1;
    }

    static void CasaDePalafita(int cx)
    {
        const int W = 17, H = 8;
        int x0 = cx - W / 2, x1 = x0 + W - 1;
        int chaoTerreno = int.MaxValue;
        for (int x = x0 - 5; x <= x1; x++) { int s = SuperficieSeca(x); if (s > 0) chaoTerreno = Math.Min(chaoTerreno, s); }
        if (chaoTerreno == int.MaxValue) return;
        int piso = chaoTerreno - 5;
        int lama = ModContent.TileType<ChapaEnferrujada>();

        // limpa o espaço da casa e do telhado
        for (int x = x0 - 7; x <= x1 + 3; x++)
            for (int y = piso - H - 12; y < piso; y++) { Vazio(x, y); Muro(x, y, 0); }

        // palafitas até o fundo (atravessam a água)
        foreach (int dx in new[] { 0, 5, 11, W - 1 })
            for (int y = piso + 1; y < piso + 40 && !Solido(x0 + dx, y); y++)
                WorldGen.PlaceTile(x0 + dx, y, TileID.WoodenBeam, true, true);
        // varanda de plataforma com corrimão de viga, à esquerda
        for (int x = x0 - 6; x < x0; x++) WorldGen.PlaceTile(x, piso, TileID.Platforms, true, true, -1, 0);
        for (int y = piso + 1; y < piso + 40 && !Solido(x0 - 6, y); y++) WorldGen.PlaceTile(x0 - 6, y, TileID.WoodenBeam, true, true);

        // piso, paredes laterais e vigas
        for (int x = x0; x <= x1; x++) Por(x, piso, TileID.WoodBlock);
        for (int y = piso - H; y < piso; y++)
        {
            bool porta = y >= piso - 3;
            if (!porta) Por(x0, y, TileID.WoodBlock);
            Por(x1, y, TileID.WoodBlock);
            for (int x = x0 + 1; x < x1; x++)
            {
                // duas camadas de parede: tábuas embaixo, madeira clara em cima; colunas de viga a cada 5
                int parede = y > piso - 4 ? WallID.Planked : WallID.Wood;
                if ((x - x0) % 5 == 0) parede = WallID.BorealWood;
                bool janela = (y == piso - 6 || y == piso - 5) && ((x - x0) % 5 == 2 || (x - x0) % 5 == 3);
                Muro(x, y, janela ? WallID.Glass : parede);
            }
        }
        for (int x = x0; x <= x1; x++) Por(x, piso - H, TileID.WoodBlock);
        var bordas = Telhado(x0, x1, piso - H - 1, lama, 2, WallID.Wood);
        // chaminé de tijolo saindo do telhado
        int chx = x1 - 4;
        for (int y = piso - H - 7; y < piso - H; y++) { Por(chx, y, TileID.GrayBrick); Por(chx + 1, y, TileID.GrayBrick); }
        Martelar(bordas);

        // móveis: mesa e cadeira, estante com livros, lanterna no teto, baú do Remendeiro
        Movel(x0 + 3, piso, TileID.Tables);
        Movel(x0 + 5, piso, TileID.Chairs);
        Estante(x0 + 8, 4, piso - 6, 0);
        Movel(x0 + 9, piso, TileID.Bookcases);
        Pendurar(x0 + 5, piso - H, TileID.HangingLanterns);
        Tocha(x1 - 1, piso - 3, 0);
        var saque = new List<(int, int, int)>
        {
            (ItemID.LesserHealingPotion, 3, 6), (ItemID.SwiftnessPotion, 1, 2), (ItemID.Rope, 30, 60), (ItemID.Torch, 15, 30),
            (ItemID.IronBar, 4, 8), (ItemID.LeadBar, 4, 8), (ItemID.WoodenArrow, 40, 90), (ItemID.SilverCoin, 30, 90),
            (Premio(Origem.PantanoDeFerrugem), 1, 1), (Mat(Origem.PantanoDeFerrugem, Tipo.Material), 4, 9),
        };
        Bau(x1 - 3, piso, 0, new[] { 1 }, saque, 6);
        PodarDentro(x0 - 8, x1 + 4, piso - H - 40, piso + 10);     // árvore cortada pela casa sai inteira
        Moldar(x0 - 9, piso - H - 16, x1 + 4, piso + 42);
    }

    static void NavioEncalhado(int cx)
    {
        const int L = 34;
        int x0 = cx - L / 2;
        int fundo = int.MinValue;
        for (int x = x0; x < x0 + L; x++) { int s = SuperficieSeca(x); if (s > 0) fundo = Math.Max(fundo, s); }
        if (fundo == int.MinValue) return;
        int quilha = fundo + 3;                  // casco meio enterrado na lama
        int convés = quilha - 7;
        int chapa = ModContent.TileType<ChapaEnferrujada>();
        // casco: proa levantada à direita, popa reta à esquerda
        for (int x = x0; x < x0 + L; x++)
        {
            int dx = x - x0;
            int sobeProa = dx > L - 8 ? (dx - (L - 8)) : 0;
            int baixo = quilha - (dx < 3 ? 3 - dx : 0) - (dx > L - 6 ? (dx - (L - 6)) : 0);
            int topo = convés - sobeProa / 2;
            for (int y = topo - 8; y < topo; y++) { Vazio(x, y); Muro(x, y, 0); }
            for (int y = topo; y <= baixo; y++)
            {
                bool casco = y == baixo || x == x0 || x == x0 + L - 1 || y == topo;
                if (casco)
                {
                    if (y == topo && R.NextBool(5)) { Vazio(x, y); continue; }    // tábuas do convés quebradas
                    Por(x, y, R.NextBool(4) ? chapa : TileID.WoodBlock);
                }
                else { Vazio(x, y); Muro(x, y, R.NextBool(6) ? 0 : WallID.Wood); }
            }
        }
        // mastro torto com cesto da gávea
        int mx = x0 + L / 2 - 2;
        for (int h = 1; h < 18; h++)
            WorldGen.PlaceTile(mx + h / 7, convés - h, TileID.WoodenBeam, true, true);
        for (int dx = -2; dx <= 3; dx++) WorldGen.PlaceTile(mx + 2 + dx, convés - 15, TileID.Platforms, true, true, -1, 0);
        // porão: baú com dois cadernos, vasos e teias
        int piso = quilha - 1;
        for (int x = x0 + 2; x < x0 + L - 4; x++) if (!Solido(x, piso)) Por(x, piso, TileID.WoodBlock);
        var saque = new List<(int, int, int)>
        {
            (ItemID.Grenade, 4, 9), (ItemID.ShinePotion, 1, 2), (ItemID.SpelunkerPotion, 1, 1), (ItemID.Bomb, 3, 6),
            (ItemID.GoldCoin, 1, 1), (ItemID.SilverBar, 4, 8), (ItemID.FlareGun, 1, 1), (ItemID.Flare, 20, 40),
            (Premio(Origem.Ferromandibula), 1, 1), (Mat(Origem.PantanoDeFerrugem, Tipo.Minerio), 8, 16),
        };
        Bau(x0 + L / 2 + 3, piso - 1 + 1, 0, new[] { 2, 3 }, saque, 6);
        WorldGen.PlacePot(x0 + 5, piso - 1, 28, R.Next(4));
        WorldGen.PlacePot(x0 + L - 8, piso - 1, 28, R.Next(4));
        for (int k = 0; k < 6; k++) { int x = R.Next(x0 + 2, x0 + L - 3); WorldGen.PlaceTile(x, convés + 1, TileID.Cobweb, true); }
        PodarDentro(x0 - 1, x0 + L, convés - 40, quilha);
        Moldar(x0 - 2, convés - 22, x0 + L + 2, quilha + 3);
    }

    // ================================================================== Geodo Uivante
    // Capela do Coro: nave de pedra do geodo, bancos, órgão, velas e o caderno 5.
    public static void CapelaDoCoro(int cx, int cy)
    {
        try
        {
            int chao = ChaoEm(cx, cy, cy + 60);
            if (chao < 0) return;
            const int W = 19, H = 9;
            int x0 = cx - W / 2, x1 = x0 + W - 1;
            int pedra = ModContent.TileType<PedraDoGeodo>();
            for (int x = x0 - 2; x <= x1 + 2; x++)
            {
                for (int y = chao - H - 9; y < chao; y++) { Vazio(x, y); Muro(x, y, 0); }
                Por(x, chao, pedra);
            }
            for (int y = chao - H; y < chao; y++)
            {
                bool porta = y >= chao - 3;
                if (!porta) { Por(x0, y, pedra); Por(x1, y, pedra); }
                for (int x = x0 + 1; x < x1; x++)
                {
                    bool vitral = (y == chao - 7 || y == chao - 6) && (x - x0) % 4 == 2;
                    Muro(x, y, vitral ? WallID.AmethystGemspark : y > chao - 4 ? WallID.StoneSlab : WallID.GrayBrick);
                }
            }
            for (int x = x0; x <= x1; x++) Por(x, chao - H, pedra);
            var bordas = Telhado(x0, x1, chao - H - 1, pedra, 1, WallID.GrayBrick);
            Por(cx, chao - H - 1 - (W + 2) / 2, TileID.AmethystGemspark);   // ponta que brilha
            Martelar(bordas);
            // bancos virados para o altar, órgão e velas
            Movel(x0 + 3, chao, TileID.Benches);
            Movel(x0 + 7, chao, TileID.Benches);
            Movel(x1 - 4, chao, TileID.Pianos);
            Movel(x1 - 7, chao, TileID.Tables);
            WorldGen.PlaceTile(x1 - 7, chao - 3, TileID.Candles, true);
            Pendurar(cx, chao - H, TileID.Chandeliers);
            Estante(x0 + 2, 5, chao - 5, 0);
            var saque = new List<(int, int, int)>
            {
                (ItemID.Amethyst, 3, 8), (ItemID.Topaz, 2, 6), (ItemID.Sapphire, 1, 4), (ItemID.ShinePotion, 1, 3),
                (ItemID.NightOwlPotion, 1, 2), (ItemID.HealingPotion, 1, 2), (ItemID.GoldCoin, 1, 2),
                (Premio(Origem.GeodoUivante), 1, 1), (Mat(Origem.GeodoUivante, Tipo.Minerio), 10, 20), (Mat(Origem.CoroDeQuartzo, Tipo.Material), 2, 5),
            };
            Bau(cx - 1, chao, 0, new[] { 5 }, saque, 6);
            Moldar(x0 - 3, chao - H - 14, x1 + 3, chao + 2);
        }
        catch (Exception e) { Ruptura.Instance.Logger.Warn("Capela do Coro: " + e.Message); }
    }

    // ================================================================== Cicatriz Celeste (hardmode)
    // Torre Suspensa: três andares de tijolo estelar com agulha no topo; cadernos 12 e 13 lá em cima.
    public static Rectangle TorreSuspensa(int cx, int chao)
    {
        const int W = 11, Andar = 7, Andares = 3;
        int x0 = cx - W / 2, x1 = x0 + W - 1;
        int tijolo = ModContent.TileType<TijoloEstelar>(), vidro = ModContent.TileType<VidroCeleste>();
        int topo = chao - Andar * Andares;
        for (int x = x0 - 3; x <= x1 + 3; x++)
            for (int y = topo - 10; y < chao; y++) { Vazio(x, y); Muro(x, y, 0); }
        for (int x = x0 - 2; x <= x1 + 2; x++) { Por(x, chao, tijolo); Por(x, chao + 1, tijolo); }
        for (int y = topo; y < chao; y++)
        {
            int a = (chao - 1 - y) / Andar;
            bool porta = y >= chao - 3;
            if (!porta) { Por(x0, y, tijolo); Por(x1, y, tijolo); }
            for (int x = x0 + 1; x < x1; x++)
            {
                bool janela = (chao - y) % Andar == 4 && (x == x0 + 2 || x == x1 - 2 || x == cx);
                Muro(x, y, janela ? WallID.Glass : (chao - y) % Andar <= 2 ? WallID.Cloud : WallID.Glass);
            }
            // pisos de plataforma entre os andares, com um vão para subir
            if ((chao - y) % Andar == 0 && y != chao)
                for (int x = x0 + 1; x < x1; x++) WorldGen.PlaceTile(x, y, TileID.Platforms, true, true, -1, 22);
            if ((chao - y) % Andar == 3 && (a % 2 == 0)) { Por(x0, y, vidro); Por(x1, y, vidro); }
        }
        for (int x = x0; x <= x1; x++) Por(x, topo, tijolo);
        var bordas = Telhado(x0 + 1, x1 - 1, topo - 1, tijolo, 1, WallID.Glass);
        Martelar(bordas);
        Por(cx, topo - 1 - W / 2 - 1, vidro);
        // andares: chão com lanterna; meio com estante; topo com o baú
        Pendurar(cx, chao - Andar, TileID.HangingLanterns, 0);
        Estante(x0 + 2, 6, chao - Andar - 3, 22);
        Movel(x0 + 3, chao - Andar * 2, TileID.Bookcases);
        Pendurar(cx, topo, TileID.Chandeliers);
        var saque = new List<(int, int, int)>
        {
            (ItemID.SoulofFlight, 5, 12), (ItemID.SoulofLight, 4, 9), (ItemID.GravitationPotion, 1, 3), (ItemID.GreaterHealingPotion, 2, 5),
            (ItemID.StarinaBottle, 1, 1), (ItemID.FallenStar, 5, 12), (ItemID.GoldCoin, 5, 12),
            (Premio(Origem.CicatrizCeleste), 1, 1), (Premio(Origem.HidraDeFuligem), 1, 1), (Mat(Origem.CicatrizCeleste, Tipo.Minerio), 15, 30),
        };
        Bau(cx - 1, chao - Andar * 2, 13, new[] { 12, 13 }, saque, 6);
        Moldar(x0 - 4, topo - 12, x1 + 4, chao + 3);
        return new Rectangle(x0 - 4, topo - 12, W + 8, chao - topo + 16);
    }

    // ================================================================== Floresta Petrificada (depois da Plantera)
    // Mansão gótica de pedra com torre, sótão sob telhado de ardósia e um cemitério ao lado.
    // Cadernos 15 e 17 no térreo, 18 e 19 no andar de cima, 20 no túmulo do cemitério.
    public static Point MansaoPetrificada(int x0f, int x1f, int[] topo, List<Point> ocupado)
    {
        const int W = 30, Andar = 7;
        int melhor = -1, melhorVar = int.MaxValue;
        for (int x = x0f + 20; x < x1f - W - 30; x += 3)
        {
            bool livre = true;
            foreach (Point o in ocupado) if (x + W + 22 >= o.X && x <= o.Y) { livre = false; break; }
            if (!livre) continue;
            int mn = int.MaxValue, mx = int.MinValue;
            for (int dx = 0; dx < W + 20; dx++) { int s = topo[x + dx - x0f]; if (s < 0) { mn = -1; break; } mn = Math.Min(mn, s); mx = Math.Max(mx, s); }
            if (mn < 0) continue;
            if (mx - mn < melhorVar) { melhorVar = mx - mn; melhor = x; }
        }
        if (melhor < 0) return new Point(-1, -1);
        int x0 = melhor, x1 = x0 + W - 1;
        int chao = int.MinValue;
        for (int dx = 0; dx < W + 20; dx++) chao = Math.Max(chao, topo[x0 + dx - x0f]);
        int pedra = ModContent.TileType<PedraPetrificada>();
        int telhado = TileID.BlueDynastyShingles;
        int topoCasa = chao - Andar * 2;

        // terreno: limpa acima, preenche embaixo
        for (int x = x0 - 2; x <= x1 + 22; x++)
        {
            for (int y = topoCasa - 22; y < chao; y++) { Vazio(x, y); Muro(x, y, 0); }
            for (int y = chao; y < chao + 4; y++) if (!Solido(x, y)) Por(x, y, pedra);
        }
        // corpo da casa
        for (int x = x0; x <= x1; x++) { Por(x, chao, TileID.StoneSlab); Por(x, topoCasa, TileID.GrayBrick); }
        for (int y = topoCasa; y < chao; y++)
        {
            bool porta = y >= chao - 3;
            if (!porta) Por(x0, y, TileID.GrayBrick);
            Por(x1, y, TileID.GrayBrick);
            for (int x = x0 + 1; x < x1; x++)
            {
                int rel = (chao - y) % Andar;
                bool janela = rel >= 3 && rel <= 5 && (x - x0) % 6 == 3;
                Muro(x, y, janela ? WallID.Glass : rel <= 2 ? WallID.StoneSlab : WallID.GrayBrick);
            }
        }
        // piso do andar de cima, com escada de plataformas
        for (int x = x0 + 1; x < x1; x++)
            if (x < x1 - 5) Por(x, chao - Andar, TileID.GrayBrick);
            else WorldGen.PlaceTile(x, chao - Andar, TileID.Platforms, true, true, -1, 0);
        // colunas de pedra na fachada
        foreach (int dx in new[] { 6, 12, 18, 24 })
            for (int y = topoCasa + 1; y < chao; y++) if (Main.tile[x0 + dx, y].WallType != WallID.Glass) Muro(x0 + dx, y, WallID.StoneSlab);
        // telhado de ardósia com sótão e a torre do canto
        var bordas = Telhado(x0, x1, topoCasa - 1, telhado, 2, WallID.Wood);
        int tx0 = x1 - 6, tx1 = x1 + 1;
        for (int y = topoCasa - 14; y < topoCasa; y++)
        {
            Por(tx0, y, TileID.GrayBrick); Por(tx1, y, TileID.GrayBrick);
            for (int x = tx0 + 1; x < tx1; x++) { Vazio(x, y); Muro(x, y, (topoCasa - y) % 5 == 2 ? WallID.Glass : WallID.GrayBrick); }
        }
        for (int x = tx0; x <= tx1; x++) Por(x, topoCasa - 14, TileID.GrayBrick);
        bordas.AddRange(Telhado(tx0, tx1, topoCasa - 15, telhado, 1, WallID.GrayBrick));
        Martelar(bordas);
        for (int x = tx0 + 1; x < tx1; x++) WorldGen.PlaceTile(x, topoCasa - 7, TileID.Platforms, true, true, -1, 0);

        // térreo: lareira de tijolo, relógio, mesa, estantes e lustre
        Movel(x0 + 3, chao, TileID.GrandfatherClocks);
        Movel(x0 + 8, chao, TileID.Tables);
        Movel(x0 + 10, chao, TileID.Chairs);
        Movel(x0 + 15, chao, TileID.Bookcases);
        Movel(x0 + 19, chao, TileID.Bookcases);
        Estante(x0 + 13, 9, chao - 5, 0);
        Pendurar(x0 + 9, chao - Andar, TileID.Chandeliers);
        var saque1 = new List<(int, int, int)>
        {
            (ItemID.GreaterHealingPotion, 3, 6), (ItemID.Ectoplasm, 3, 8), (ItemID.ChlorophyteBar, 4, 9), (ItemID.IronskinPotion, 1, 3),
            (ItemID.EndurancePotion, 1, 2), (ItemID.GoldCoin, 8, 15), (Premio(Origem.FlorestaPetrificada), 1, 1),
            (Mat(Origem.FlorestaPetrificada, Tipo.Minerio), 15, 30), (Mat(Origem.ColossoPetrificado, Tipo.Material), 2, 4),
        };
        Bau(x1 - 4, chao, 1, new[] { 15, 17 }, saque1, 6);
        // andar de cima: quarto com cama, mais estantes e o segundo baú
        int piso2 = chao - Andar;
        Movel(x0 + 4, piso2, TileID.Beds);
        Movel(x0 + 11, piso2, TileID.Bookcases);
        Estante(x0 + 14, 6, piso2 - 4, 0);
        Pendurar(x0 + 7, topoCasa, TileID.Chandeliers);
        var saque2 = new List<(int, int, int)>
        {
            (ItemID.SoulofNight, 4, 9), (ItemID.SoulofLight, 4, 9), (ItemID.SpectreBar, 2, 5), (ItemID.WrathPotion, 1, 2),
            (ItemID.RagePotion, 1, 2), (ItemID.LifeforcePotion, 1, 2), (ItemID.GoldCoin, 8, 15), (Premio(Origem.ColossoPetrificado), 1, 1),
            (Premio(Origem.RainhaMicelia), 1, 1),
        };
        Bau(x0 + 21, piso2, 1, new[] { 18, 19 }, saque2, 6);

        // cemitério: cerca de ferro, lápides e o túmulo com o último caderno
        int gx0 = x1 + 4, gx1 = x1 + 20;
        for (int x = gx0; x <= gx1; x++)
            for (int y = chao - 3; y < chao; y++) Muro(x, y, WallID.WroughtIronFence);
        for (int x = gx0 + 1; x < gx1 - 3; x += 3) Movel(x, chao, TileID.Tombstones, R.Next(5));
        var saque3 = new List<(int, int, int)>
        {
            (ItemID.Ectoplasm, 4, 9), (ItemID.SpectreBar, 3, 6), (ItemID.SuperHealingPotion, 1, 2), (ItemID.GoldCoin, 10, 20),
        };
        Bau(gx1 - 2, chao, 4, new[] { 20 }, saque3, 3);
        Moldar(x0 - 3, topoCasa - 24, gx1 + 3, chao + 5);
        return new Point(x0 - 2, gx1 + 2);
    }

    // ================================================================== Sonho Afogado
    // Campanário na margem (cadernos 7 e 10) e a Cúpula dos Dormentes no fundo do lago (cadernos 4 e 16),
    // com as camas em fileira onde os Tecelões sonham o Véu.
    public static void Campanario(int cx, int chao)
    {
        try
        {
            const int W = 9, H = 30;
            int x0 = cx - W / 2, x1 = x0 + W - 1, topo = chao - H;
            for (int x = x0 - 3; x <= x1 + 3; x++)
            {
                for (int y = topo - 8; y < chao; y++) { Vazio(x, y); Muro(x, y, 0); }
                for (int y = chao; y < chao + 3; y++) if (!Solido(x, y)) Por(x, y, TileID.BlueDungeonBrick);
            }
            for (int y = topo; y < chao; y++)
            {
                bool porta = y >= chao - 3;
                bool sino = y < topo + 6 && y > topo + 1;      // campanário aberto no alto
                if (!porta && !sino) { Por(x0, y, TileID.BlueDungeonBrick); Por(x1, y, TileID.BlueDungeonBrick); }
                for (int x = x0 + 1; x < x1; x++)
                    Muro(x, y, (chao - y) % 6 == 3 && x == cx ? WallID.Glass : (x + y) % 2 == 0 ? WallID.BlueDungeonUnsafe : WallID.CobaltBrick);
                if ((chao - y) % 6 == 0 && y != chao && y > topo + 6)
                    for (int x = x0 + 1; x < x1; x++) WorldGen.PlaceTile(x, y, TileID.Platforms, true, true, -1, 6);
            }
            for (int x = x0; x <= x1; x++) { Por(x, topo, TileID.CobaltBrick); Por(x, topo + 6, TileID.BlueDungeonBrick); }
            // alçapão de plataforma para subir ao campanário
            Vazio(x1 - 1, topo + 6); WorldGen.PlaceTile(x1 - 1, topo + 6, TileID.Platforms, true, true, -1, 6);
            var bordas = Telhado(x0, x1, topo - 1, TileID.CobaltBrick, 1, WallID.BlueDungeonUnsafe);
            Martelar(bordas);
            Pendurar(cx, topo, TileID.Chandeliers, 0);          // o "sino" de bronze pendurado
            Estante(x0 + 1, W - 2, chao - 9, 6);
            Tocha(x0 + 1, chao - 3, 9);
            Tocha(x1 - 1, chao - 3, 9);
            var saque = new List<(int, int, int)>
            {
                (ItemID.GillsPotion, 1, 3), (ItemID.HealingPotion, 2, 4), (ItemID.GoldBar, 4, 8), (ItemID.BlueTorch, 10, 20),
                (ItemID.GoldCoin, 2, 4), (Premio(Origem.SineiroAfogado), 1, 1), (Premio(Origem.SonhoAfogado), 1, 1),
            };
            Bau(cx - 1, topo + 6, 17, new[] { 7, 10 }, saque, 5);
            Moldar(x0 - 4, topo - 10, x1 + 4, chao + 4);
        }
        catch (Exception e) { Ruptura.Instance.Logger.Warn("Campanário: " + e.Message); }
    }

    public static void CupulaDosDormentes(int cx, int fundo)
    {
        try
        {
            const int Raio = 13;
            int chao = fundo;
            for (int dx = -Raio - 1; dx <= Raio + 1; dx++)
                for (int dy = -Raio - 1; dy <= 0; dy++)
                {
                    int x = cx + dx, y = chao + dy;
                    double d = Math.Sqrt(dx * dx + dy * dy * 1.6);
                    if (d <= Raio - 1) { Vazio(x, y); Muro(x, y, WallID.Glass); }
                    else if (d <= Raio + 0.4) Por(x, y, TileID.Glass);
                }
            for (int dx = -Raio; dx <= Raio; dx++) { Por(cx + dx, chao, TileID.BlueDungeonBrick); Por(cx + dx, chao + 1, TileID.BlueDungeonBrick); }
            // camas em fileira: os dormentes
            for (int dx = -Raio + 3; dx <= Raio - 6; dx += 5) Movel(cx + dx, chao, TileID.Beds, 0);
            Pendurar(cx, chao - (int)(Raio / 1.27f) + 1, TileID.HangingLanterns, 0);
            var saque = new List<(int, int, int)>
            {
                (ItemID.GillsPotion, 2, 4), (ItemID.WaterWalkingPotion, 1, 3), (ItemID.HealingPotion, 2, 5), (ItemID.GoldCoin, 2, 5),
                (Premio(Origem.MaeDasMaresParadas), 1, 1), (ItemID.Coral, 3, 6),
            };
            Bau(cx + 9, chao, 17, new[] { 4, 16 }, saque, 5);
            Moldar(cx - Raio - 3, chao - Raio - 3, cx + Raio + 3, chao + 3);
        }
        catch (Exception e) { Ruptura.Instance.Logger.Warn("Cúpula: " + e.Message); }
    }

    // ================================================================== Forja Sem Sol
    // Alto-forno com chaminé até o teto e uma ponte rolante com corrente; cadernos 6 e 14.
    public static void AltoForno(int cx, int chao, int teto)
    {
        try
        {
            const int W = 13, H = 12;
            int x0 = cx - W / 2, x1 = x0 + W - 1, topo = chao - H;
            for (int x = x0 - 12; x <= x1 + 14; x++)
                for (int y = Math.Max(teto + 1, topo - 6); y < chao; y++) Vazio(x, y);
            for (int x = x0 - 12; x <= x1 + 14; x++) if (!Solido(x, chao)) Por(x, chao, TileID.ObsidianBrick);
            // corpo do forno: tijolo de obsidiana com faixa de pedra infernal, boca de lava atrás de vidro
            for (int y = topo; y < chao; y++)
                for (int x = x0; x <= x1; x++)
                {
                    bool borda = x == x0 || x == x1 || y == topo;
                    bool boca = y >= chao - 5 && y <= chao - 2 && x >= cx - 2 && x <= cx + 2;
                    if (boca) { Vazio(x, y); Muro(x, y, WallID.HellstoneBrick); if (y >= chao - 3) { Tile t = Main.tile[x, y]; t.LiquidType = LiquidID.Lava; t.LiquidAmount = 255; } }
                    else if (borda || (y - topo) % 4 == 0) Por(x, y, (y - topo) % 4 == 0 && !borda ? TileID.HellstoneBrick : TileID.ObsidianBrick);
                    else { Vazio(x, y); Muro(x, y, WallID.ObsidianBrick); }
                }
            for (int x = cx - 3; x <= cx + 3; x++) Por(x, chao - 6, TileID.ObsidianBrick);
            for (int y = chao - 5; y <= chao - 1; y++) { Por(cx - 3, y, TileID.Glass); Por(cx + 3, y, TileID.Glass); }
            // chaminé até o teto
            for (int y = teto; y < topo; y++)
            {
                Por(cx - 2, y, TileID.ObsidianBrick); Por(cx + 2, y, TileID.ObsidianBrick);
                for (int x = cx - 1; x <= cx + 1; x++) { Vazio(x, y); Muro(x, y, WallID.ObsidianBrick); }
            }
            // ponte rolante: dois pilares de metal, viga em cima e corrente com gancho
            int px0 = x1 + 3, px1 = x1 + 13, viga = chao - 14;
            for (int y = viga; y < chao; y++) { Por(px0, y, TileID.TinPlating); Por(px1, y, TileID.TinPlating); }
            for (int x = px0; x <= px1; x++) Por(x, viga, TileID.TinPlating);
            for (int y = viga + 1; y < viga + 8; y++) WorldGen.PlaceTile(px0 + 5, y, TileID.Chain, true, true);
            Por(px0 + 5, viga + 8, TileID.IronBrick);
            Movel(px0 + 2, chao, TileID.Hellforge);
            Movel(px1 - 3, chao, TileID.MythrilAnvil);
            var saque = new List<(int, int, int)>
            {
                (ItemID.HellstoneBar, 6, 12), (ItemID.AdamantiteBar, 3, 7), (ItemID.TitaniumBar, 3, 7), (ItemID.ObsidianSkinPotion, 2, 4),
                (ItemID.InfernoPotion, 1, 2), (ItemID.GreaterHealingPotion, 2, 4), (ItemID.GoldCoin, 5, 10),
                (Premio(Origem.ForjaSemSol), 1, 1), (Premio(Origem.FerreiroCego), 1, 1), (Mat(Origem.ForjaSemSol, Tipo.Minerio), 15, 30),
            };
            Bau(x0 - 6, chao, 3, new[] { 6, 14 }, saque, 6);
            Tocha(x0 - 3, chao - 3, 7);
            Moldar(x0 - 14, teto - 2, px1 + 3, chao + 2);
        }
        catch (Exception e) { Ruptura.Instance.Logger.Warn("Alto-forno: " + e.Message); }
    }
}
