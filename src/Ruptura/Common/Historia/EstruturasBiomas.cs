using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace Ruptura.Common.Historia;

// Construções dos Tecelões nos biomas do jogo base, para o mundo ter o que achar em toda parte: santuário e cemitério
// na floresta, agulha caída com cratera, altar do Limiar, torre no deserto, cabana na neve, casa na árvore na selva,
// farol na praia, biblioteca no fundo do mar, oficinas e minas nas cavernas, estufa nos cogumelos, torre consumida
// na corrupção ou no carmesim e a câmara selada no submundo. Tudo original e feito em código; as técnicas (telhado em
// degraus, vigas aparentes, parede em duas camadas, fundação, móveis em cena) são as de construções de fãs, só como ideia.
public static partial class EstruturasHistoria
{
    // ------------------------------------------------------------------ peças novas
    static void Linha(int x0, int x1, int y, int tipo) { for (int x = x0; x <= x1; x++) Por(x, y, tipo); }
    static void Coluna(int x, int y0, int y1, int tipo) { for (int y = y0; y <= y1; y++) Por(x, y, tipo); }
    static void Plat(int x0, int x1, int y, int estilo) { for (int x = x0; x <= x1; x++) WorldGen.PlaceTile(x, y, TileID.Platforms, true, true, -1, estilo); }
    static void Viga(int x, int y0, int y1) { for (int y = y0; y <= y1; y++) WorldGen.PlaceTile(x, y, TileID.WoodenBeam, true, true); }
    static void Teia(int x, int y) { if (Ok(x, y) && !Main.tile[x, y].HasTile) WorldGen.PlaceTile(x, y, TileID.Cobweb, true); }
    static void Vaso(int x, int piso) => WorldGen.PlacePot(x, piso - 1, 28, R.Next(4));

    // abre um espaço: tira os blocos e troca a parede
    static void Sala(int x0, int y0, int x1, int y1, int parede, bool tirarAgua = true)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++) { Vazio(x, y, tirarAgua); Muro(x, y, parede); }
    }

    // preenche por baixo do piso até achar chão, para nada ficar flutuando
    static void Fundacao(int x0, int x1, int piso, int tipo, int max = 18)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = piso + 1; y < piso + max && !Solido(x, y); y++) Por(x, y, tipo);
    }

    // chão de verdade: o primeiro bloco sólido com terreno embaixo (ilhas do céu e copas de árvore ficam de fora)
    static readonly Dictionary<int, int> topos = new();

    static int TopoReal(int x)
    {
        if (topos.TryGetValue(x, out int guardado)) return guardado;
        int r = TopoRealCalc(x);
        topos[x] = r;
        return r;
    }

    static int TopoRealCalc(int x)
    {
        if (x < 20 || x >= Main.maxTilesX - 20) return -1;
        int ate = (int)Main.worldSurface + 50;
        for (int y = (int)(Main.worldSurface * 0.35); y < ate; y++)
        {
            Tile t = Main.tile[x, y];
            if (!t.HasTile || !Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]) continue;
            if (t.TileType == TileID.Cloud || t.TileType == TileID.RainCloud || t.TileType == TileID.LeafBlock || t.TileType == TileID.LivingWood) continue;
            int s = 0;
            for (int k = 1; k <= 12; k++) if (Solido(x, y + k)) s++;
            if (s >= 9) return y;
        }
        return -1;
    }

    // ------------------------------------------------------------------ escolha do lugar
    static readonly List<Rectangle> ocupados = new();

    static bool Protegido(ushort t) =>
        t >= TileID.Count || t == TileID.BlueDungeonBrick || t == TileID.GreenDungeonBrick || t == TileID.PinkDungeonBrick || t == TileID.LihzahrdBrick
        || t == TileID.Containers || t == TileID.Containers2 || t == TileID.Cloud || t == TileID.RainCloud || t == TileID.Sunplate
        || t == TileID.LivingWood || t == TileID.LeafBlock || t == TileID.DemonAltar || t == TileID.ShadowOrbs || t == TileID.Hive
        || t == TileID.Larva || t == TileID.ObsidianBrick || t == TileID.HellstoneBrick || t == TileID.SandstoneBrick || t == TileID.LivingMahogany;

    static bool Livre(int x0, int y0, int x1, int y1)
    {
        if (x0 < 60 || y0 < 50 || x1 > Main.maxTilesX - 60 || y1 > Main.maxTilesY - 60) return false;
        var r = new Rectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        foreach (Rectangle o in ocupados) if (o.Intersects(r)) return false;
        for (int x = x0; x <= x1; x += 2)
            for (int y = y0; y <= y1; y += 2)
            {
                Tile t = Main.tile[x, y];
                if (t.HasTile && Protegido(t.TileType)) return false;
            }
        return true;
    }

    static void Ocupar(int x0, int y0, int x1, int y1)
    {
        ocupados.Add(new Rectangle(x0 - 6, y0 - 6, x1 - x0 + 13, y1 - y0 + 13));
        for (int x = x0 - 12; x <= x1 + 12; x++) topos.Remove(x);
    }

    // Arvore, Natural, Podar e Suavizar (o encaixe da obra no terreno) ficam em Terreno.cs

    // lugar na superfície: terreno do bioma certo, quase plano, seco e longe do ponto de partida
    static bool SitioSuperficie(Func<int, bool> bioma, int largura, int longeDoSpawn, out int cx, out int chao, int xMin = 420, int xMax = -1, int alto = 36)
    {
        if (xMax < 0) xMax = Main.maxTilesX - 420;
        if (sitioForcado >= 0)
        {
            // teste: a obra sai onde foi pedida, com o chão na média da largura
            long s = 0; int q = 0;
            for (int dx = -largura / 2; dx <= largura / 2; dx += 2) { int t = TopoReal(sitioForcado + dx); if (t > 0) { s += t; q++; } }
            cx = sitioForcado; chao = q > 0 ? (int)(s / q) : 0;
            return q > 0;
        }
        for (int tent = 0; tent < 320; tent++)
        {
            int x = R.Next(xMin, Math.Max(xMin + 1, xMax));
            if (Math.Abs(x - Main.spawnTileX) < longeDoSpawn) continue;
            int centro = TopoReal(x);
            if (centro < 0 || !bioma(Main.tile[x, centro].TileType)) continue;
            int min = int.MaxValue, max = 0, bons = 0, total = 0;
            long soma = 0;
            for (int dx = -largura / 2; dx <= largura / 2; dx += 2)
            {
                int t = TopoReal(x + dx);
                if (t < 0 || Main.tile[x + dx, t - 1].LiquidAmount > 0) { total = -1; break; }
                if (bioma(Main.tile[x + dx, t].TileType)) bons++;
                total++; soma += t;
                min = Math.Min(min, t); max = Math.Max(max, t);
            }
            if (total <= 0 || bons * 10 < total * 7 || max - min > 7) continue;
            int c = (int)(soma / total);
            // céu aberto em cima e dos lados, para a obra não cortar morro nem ficar debaixo de beiral; nas últimas tentativas aceita mais relevo
            bool exigente = tent < 230;
            if (!CeuAberto(x, largura, c, exigente ? 6 : 9, exigente ? 12 : 18)) continue;
            if (!Livre(x - largura / 2 - 4, c - alto, x + largura / 2 + 4, c + 10)) continue;
            cx = x; chao = c;
            return true;
        }
        cx = chao = 0;
        return false;
    }

    // lugar dentro da rocha: um bloco quase todo sólido, sem líquido, para a construção ser cavada ali
    static bool SitioCaverna(int largura, int altura, double yDe, double yAte, out int cx, out int piso, Func<int, bool> rocha = null)
    {
        for (int tent = 0; tent < 400; tent++)
        {
            int x = R.Next(200, Main.maxTilesX - 200), y = R.Next((int)yDe, Math.Max((int)yDe + 1, (int)yAte));
            if (Math.Abs(x - Main.spawnTileX) < 60 && y < Main.rockLayer) continue;
            int solidos = 0, total = 0, certos = 0;
            bool liquido = false;
            for (int dx = -largura / 2; dx <= largura / 2 && !liquido; dx += 2)
                for (int dy = -altura; dy <= 2; dy += 2)
                {
                    Tile t = Main.tile[x + dx, y + dy];
                    total++;
                    if (t.LiquidAmount > 0) { liquido = true; break; }
                    if (!t.HasTile || !Main.tileSolid[t.TileType]) continue;
                    solidos++;
                    if (rocha == null || rocha(t.TileType)) certos++;
                }
            if (liquido || solidos * 10 < total * 6 || certos * 10 < solidos * 6) continue;
            if (!Livre(x - largura / 2 - 3, y - altura - 3, x + largura / 2 + 3, y + 5)) continue;
            cx = x; piso = y;
            return true;
        }
        cx = piso = 0;
        return false;
    }

    static bool Floresta(int t) => t == TileID.Grass || t == TileID.Dirt || t == TileID.Stone;
    static bool Deserto(int t) => t == TileID.Sand || t == TileID.HardenedSand || t == TileID.Sandstone;
    static bool Neve(int t) => t == TileID.SnowBlock || t == TileID.IceBlock;
    static bool Selva(int t) => t == TileID.JungleGrass || t == TileID.Mud;
    static bool Maligno(int t) => t == TileID.CorruptGrass || t == TileID.Ebonstone || t == TileID.Ebonsand || t == TileID.CrimsonGrass || t == TileID.Crimstone || t == TileID.Crimsand;
    static bool PedraComum(int t) => t == TileID.Stone || t == TileID.Dirt || t == TileID.ClayBlock || t == TileID.Silt;

    // quantas de cada, conforme a largura do mundo (pequeno, médio, grande ou maior)
    static int Quantas(int pequeno, int medio, int grande)
    {
        int w = Main.maxTilesX;
        if (w < 5200) return pequeno;
        if (w < 7400) return medio;
        return grande + (w > 9800 ? grande / 2 : 0);
    }

    // ================================================================== a etapa da geração
    public static void GerarNosBiomas()
    {
        ocupados.Clear();
        topos.Clear();
        int feitas = 0;
        void Tentar(string nome, int vezes, Func<bool> f)
        {
            for (int k = 0; k < vezes; k++)
            {
                try { if (f()) feitas++; }
                catch (Exception e) { Ruptura.Instance?.Logger.Warn(nome + ": " + e.Message); }
            }
        }
        Tentar("Altar do Limiar", Quantas(1, 1, 2), AltarDoLimiar);
        Tentar("Agulha Caída", Quantas(1, 2, 3), AgulhaCaida);
        Tentar("Santuário do Tear", Quantas(2, 3, 4), SantuarioDoTear);
        Tentar("Cemitério dos Tecelões", Quantas(1, 2, 3), CemiterioDosTeceloes);
        Tentar("Torre do Fiandeiro de Areia", Quantas(1, 2, 3), TorreDoDeserto);
        Tentar("Cabana da Geada", Quantas(1, 2, 3), CabanaDaGeada);
        Tentar("Casa na Árvore", Quantas(1, 2, 3), CasaNaArvore);
        Tentar("Torre Consumida", Quantas(1, 2, 2), TorreConsumida);
        Tentar("Farol do Almirante", 1, () => FarolDoAlmirante(true));
        if (Main.maxTilesX >= 6000) Tentar("Farol do Almirante", 1, () => FarolDoAlmirante(false));
        Tentar("Biblioteca Afogada", 1, () => BibliotecaAfogada(false));
        if (Main.maxTilesX >= 6000) Tentar("Biblioteca Afogada", 1, () => BibliotecaAfogada(true));
        Tentar("Oficina de Fiandeiro", Quantas(3, 5, 7), OficinaDeFiandeiro);
        Tentar("Mina Abandonada", Quantas(3, 5, 7), MinaAbandonada);
        Tentar("Estufa de Micélio", Quantas(1, 2, 2), EstufaDeMicelio);
        Tentar("Câmara Selada", 1, CamaraSelada);
        Ruptura.Instance?.Logger.Info($"Construções nos biomas: {feitas}");
        ocupados.Clear();
        topos.Clear();
    }

    // ================================================================== Floresta
    // Santuário do Tear: estrado de laje com quatro colunas de mármore, frontão em degraus, mural de vitral ao fundo
    // e o tear no centro, entre duas estátuas.
    static bool SantuarioDoTear()
    {
        if (!SitioSuperficie(Floresta, 31, 140, out int cx, out int chao)) return false;
        int x0 = cx - 12, x1 = cx + 12, piso = chao - 1, teto = piso - 10;
        Sala(x0 - 4, teto - 16, x1 + 4, chao - 1, 0);
        Linha(x0 - 3, x1 + 3, chao, TileID.StoneSlab);
        Linha(x0 - 1, x1 + 1, piso, TileID.StoneSlab);
        Fundacao(x0 - 3, x1 + 3, chao, TileID.Stone);
        Meio(x0 - 2, piso, TileID.StoneSlab); Meio(x1 + 2, piso, TileID.StoneSlab);
        // mural: laje embaixo, vitral em faixas em cima, pilastras de tijolo a cada 6
        int[] vitral = { WallID.BlueStainedGlass, WallID.YellowStainedGlass, WallID.PurpleStainedGlass, WallID.YellowStainedGlass };
        for (int x = x0 + 1; x <= x1 - 1; x++)
            for (int y = teto + 1; y < piso; y++)
            {
                int w = y >= piso - 3 ? WallID.StoneSlab : vitral[((x - x0) / 2 + (y - teto) / 3) % vitral.Length];
                if ((x - x0) % 6 == 0) w = WallID.GrayBrick;
                Muro(x, y, w);
            }
        // colunas de mármore ao fundo (parede: quem passa andando atravessa o santuário)
        foreach (int x in new[] { x0, x0 + 6, x1 - 6, x1 })
            for (int y = teto + 1; y < piso; y++) { Muro(x, y, WallID.MarbleBlock); if (x != x0 && x != x1) Muro(x + (x < cx ? 1 : -1), y, WallID.MarbleBlock); }
        Linha(x0 - 1, x1 + 1, teto, TileID.StoneSlab);
        var bordas = Telhado(x0 - 1, x1 + 1, teto - 1, TileID.GrayBrick, 1, WallID.GrayBrick);
        Martelar(bordas);
        Por(cx, teto - 1 - (x1 - x0 + 4) / 2, TileID.GoldBrick);          // remate dourado no cume
        // o tear no centro, sobre um degrau; estátuas, estandartes e lanternas
        Linha(cx - 2, cx + 2, piso - 1, TileID.StoneSlab);
        Movel(cx, piso - 1, TileID.Loom);
        Movel(x0 + 3, piso, TileID.Statues, 1);
        Movel(x1 - 3, piso, TileID.Statues, 1);
        Pendurar(x0 + 3, teto, TileID.Banners, 3);
        Pendurar(x1 - 3, teto, TileID.Banners, 3);
        Pendurar(cx - 4, teto, TileID.HangingLanterns);
        Pendurar(cx + 4, teto, TileID.HangingLanterns);
        Vaso(x0 + 8, piso); Vaso(x1 - 9, piso);
        var saque = new List<(int, int, int)>
        {
            (ItemID.LesserHealingPotion, 3, 6), (ItemID.RecallPotion, 1, 3), (ItemID.Silk, 4, 9), (ItemID.Cobweb, 20, 40), (ItemID.GoldCoin, 1, 2),
            (ItemID.HerbBag, 1, 2), (ItemID.SilverBar, 4, 8), (ItemID.TungstenBar, 4, 8), (ItemID.Aglet, 1, 1),
            (Premio(Origem.PantanoDeFerrugem), 1, 1), (Mat(Origem.PantanoDeFerrugem, Tipo.Material), 3, 7),
        };
        Bau(x1 - 8, piso, 1, null, saque, 6);
        Podar(x0 - 4, x1 + 4, teto - 20, chao);
        Suavizar(x0 - 3, x1 + 3, chao);
        Moldar(x0 - 14, teto - 22, x1 + 14, chao + 20);
        Ocupar(x0 - 4, teto - 16, x1 + 4, chao + 4);
        return true;
    }

    // Cemitério dos Tecelões: cerca de ferro com pilares, lápides em fileira, postes de luz e um mausoléu de pedra.
    static bool CemiterioDosTeceloes()
    {
        if (!SitioSuperficie(Floresta, 37, 180, out int cx, out int chao)) return false;
        int x0 = cx - 17, x1 = cx + 17, piso = chao;
        Sala(x0 - 1, piso - 16, x1 + 1, piso - 1, 0);
        for (int x = x0 - 1; x <= x1 + 1; x++) if (!Solido(x, piso)) Por(x, piso, TileID.Dirt);
        Linha(x0, x1, piso, TileID.Dirt);
        Fundacao(x0 - 1, x1 + 1, piso, TileID.Dirt);
        for (int x = x0; x <= x1; x++)
        {
            Tile t = Main.tile[x, piso];
            t.TileType = TileID.Grass;
        }
        // cerca ao fundo: grade de ferro de 3 de altura, pilar de tijolo a cada 8 (tudo parede: dá para atravessar andando)
        for (int x = x0; x <= x1; x++)
        {
            bool pilar = (x - x0) % 8 == 0 || x == x1;
            if (pilar) for (int y = piso - 5; y < piso; y++) Muro(x, y, WallID.GrayBrick);
            else for (int y = piso - 3; y < piso; y++) Muro(x, y, WallID.WroughtIronFence);
        }
        // arco do portão, sobre os dois primeiros pilares
        Linha(x0 - 1, x0 + 9, piso - 6, TileID.StoneSlab);
        Linha(x0 + 1, x0 + 7, piso - 7, TileID.GrayBrick);
        for (int x = x0 + 1; x <= x0 + 7; x++)
            for (int y = piso - 5; y < piso; y++) Muro(x, y, 0);
        Pendurar(x0 + 4, piso - 6, TileID.HangingLanterns);
        // lápides em fileira e postes
        for (int k = 0; k < 4; k++)
            Movel(x0 + 11 + k * 3, piso, TileID.Tombstones, R.Next(6));
        Movel(x0 + 9, piso, TileID.Lampposts);
        Movel(x0 + 22, piso, TileID.Lampposts);
        // mausoléu à direita: cripta de pedra com frontão, velas e o baú
        int mx0 = x1 - 11, mx1 = x1 - 3, mt = piso - 7;
        for (int y = mt + 1; y < piso; y++)
        {
            bool porta = y >= piso - 3;
            if (!porta) { Por(mx0, y, TileID.GrayBrick); Por(mx1, y, TileID.GrayBrick); }
            for (int x = mx0; x <= mx1; x++) Muro(x, y, y >= piso - 2 ? WallID.StoneSlab : WallID.GrayBrick);
        }
        Linha(mx0 - 1, mx1 + 1, mt, TileID.StoneSlab);
        var bordas = Telhado(mx0, mx1, mt - 1, TileID.GrayBrick, 1, WallID.GrayBrick);
        Martelar(bordas);
        Linha(mx0, mx1, piso, TileID.StoneSlab);
        Muro((mx0 + mx1) / 2, piso - 5, WallID.PurpleStainedGlass);
        WorldGen.PlaceTile(mx0 + 2, piso - 1, TileID.Candles, true);
        Teia(mx1 - 1, mt + 1); Teia(mx1 - 2, mt + 1); Teia(mx0 + 1, mt + 1);
        var saque = new List<(int, int, int)>
        {
            (ItemID.LesserHealingPotion, 2, 5), (ItemID.NightOwlPotion, 1, 3), (ItemID.Bone, 8, 20), (ItemID.SilverCoin, 40, 90),
            (ItemID.Silk, 3, 7), (ItemID.IronBar, 4, 9), (ItemID.LeadBar, 4, 9), (ItemID.Torch, 15, 30),
            (Premio(Origem.Ferromandibula), 1, 1), (Mat(Origem.MariposaDaVelaMorta, Tipo.Material), 2, 4),
        };
        Bau(mx1 - 3, piso, 0, null, saque, 6);
        Movel(mx0 + 5, piso, TileID.Tombstones, 5);
        Podar(x0 - 1, x1 + 1, piso - 20, piso);
        Suavizar(x0 - 1, x1 + 1, piso);
        Moldar(x0 - 12, piso - 22, x1 + 12, piso + 20);
        Ocupar(x0 - 2, piso - 16, x1 + 2, piso + 4);
        return true;
    }

    // Agulha Caída: uma agulha do Véu cravada torta no fundo de uma cratera, com o olho lá no alto e a corrente
    // do fio pendurada. Na ponta, enterrado, o baú.
    static bool AgulhaCaida()
    {
        if (!SitioSuperficie(Floresta, 41, 220, out int cx, out int chao, alto: 52)) return false;
        const int Raio = 15, Fundo = 7;
        // cratera: tigela com borda levantada de cinza e pedra
        for (int dx = -Raio - 3; dx <= Raio + 3; dx++)
        {
            int x = cx + dx;
            double f = Math.Abs(dx) / (double)Raio;
            int cava = f < 1 ? (int)Math.Round(Fundo * (1 - f * f)) : 0;
            for (int y = chao - 40; y < chao + cava; y++) { Vazio(x, y); Muro(x, y, 0); }
            int borda = f >= 0.8 && f <= 1.2 ? 1 + (int)(2 * (1 - Math.Abs(f - 1) / 0.2)) : 0;
            for (int k = 1; k <= borda; k++) Por(x, chao - k + (f < 1 ? cava : 0), R.NextBool(3) ? TileID.Stone : TileID.Ash);
            for (int k = 0; k < 3; k++) Por(x, chao + cava + k, k == 0 || R.NextBool() ? TileID.Ash : TileID.Stone);
        }
        // agulha: da ponta, no fundo, subindo para a direita
        int px = cx - 3, py = chao + Fundo + 2;
        const int Comp = 40;
        for (int i = 0; i < Comp; i++)
        {
            int x = px + (int)(i * 0.56), y = py - i;
            int larg = i < 4 ? 1 : i > Comp - 9 ? 3 : 2;
            for (int k = 0; k < larg; k++) Por(x + k, y, k == 0 ? TileID.SilverBrick : TileID.StoneSlab);
        }
        // olho da agulha: um aro vazado no topo
        int ex = px + (int)((Comp - 5) * 0.56) + 1, ey = py - (Comp - 5);
        for (int dy = -4; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
            {
                double d = Math.Sqrt(dx * dx + dy * dy * 0.45 + 0.0);
                if (d <= 1.0) Vazio(ex + dx, ey + dy - 1);
                else if (d <= 2.3) Por(ex + dx, ey + dy - 1, TileID.SilverBrick);
            }
        // o fio: corrente pendurada do olho, com o resto enrolado no chão
        for (int y = ey + 1; y < chao + 2; y++)
            if (Ok(ex + 2, y) && !Main.tile[ex + 2, y].HasTile) WorldGen.PlaceTile(ex + 2, y, TileID.Chain, true, true);
        // câmara da ponta, com tocha e baú
        int bx = px - 1, bpiso = py + 4;
        Sala(bx - 3, bpiso - 3, bx + 3, bpiso - 1, WallID.Stone);
        Linha(bx - 4, bx + 4, bpiso, TileID.Stone);
        Coluna(bx - 4, bpiso - 4, bpiso, TileID.Stone); Coluna(bx + 4, bpiso - 4, bpiso, TileID.Stone);
        Linha(bx - 4, bx + 4, bpiso - 4, TileID.Ash);
        Por(px, py + 1, TileID.SilverBrick);
        Tocha(bx - 3, bpiso - 2, 6);
        var saque = new List<(int, int, int)>
        {
            (ItemID.FallenStar, 4, 9), (ItemID.MeteoriteBar, 3, 7), (ItemID.HealingPotion, 1, 3), (ItemID.FeatherfallPotion, 1, 2),
            (ItemID.GoldCoin, 1, 3), (ItemID.SilverBar, 5, 10), (ItemID.Chain, 8, 16), (ItemID.SpelunkerPotion, 1, 2),
            (Premio(Origem.GeodoUivante), 1, 1), (Mat(Origem.PantanoDeFerrugem, Tipo.Minerio), 8, 16),
        };
        Bau(bx, bpiso, 1, null, saque, 6);
        Podar(cx - Raio - 3, cx + Raio + 3, chao - 44, chao);
        Suavizar(cx - Raio - 3, cx + Raio + 3, chao);
        Moldar(cx - Raio - 14, chao - 46, cx + Raio + 26, bpiso + 3);
        Ocupar(cx - Raio - 4, chao - 44, cx + Raio + 24, bpiso + 2);
        return true;
    }

    // Altar do Limiar: escadaria larga, dois pilares altos unidos por um lintel (o limiar), estandartes pendurados
    // e, atrás do vão, o altar com a chave dourada do juramento.
    static bool AltarDoLimiar()
    {
        if (!SitioSuperficie(Floresta, 35, 320, out int cx, out int chao, alto: 30)) return false;
        int x0 = cx - 15, x1 = cx + 15;
        Sala(x0 - 2, chao - 26, x1 + 2, chao - 1, 0);
        // três degraus
        for (int k = 0; k < 3; k++)
        {
            Linha(x0 + k * 3, x1 - k * 3, chao - k, TileID.StoneSlab);
            Meio(x0 + k * 3 - 1, chao - k, TileID.StoneSlab);
            Meio(x1 - k * 3 + 1, chao - k, TileID.StoneSlab);
        }
        Fundacao(x0 - 1, x1 + 1, chao, TileID.Stone);
        int piso = chao - 2;
        // pilares do limiar: três de largura, ao fundo (parede), com base e capitel de laje à frente só nas pontas
        foreach (int x in new[] { cx - 6, cx + 4 })
            for (int dx = 0; dx < 3; dx++)
                for (int y = piso - 15; y < piso; y++) Muro(x + dx, y, dx == 1 ? WallID.StoneSlab : WallID.GrayBrick);
        Linha(cx - 7, cx + 7, piso - 16, TileID.StoneSlab);
        Linha(cx - 6, cx + 6, piso - 17, TileID.GrayBrick);
        Linha(cx - 4, cx + 4, piso - 18, TileID.StoneSlab);
        Por(cx, piso - 19, TileID.GoldBrick);
        for (int x = cx - 3; x <= cx + 3; x++)
            for (int y = piso - 15; y < piso - 12; y++) Muro(x, y, WallID.WroughtIronFence);
        Pendurar(cx - 2, piso - 16, TileID.Banners, 0);
        Pendurar(cx + 2, piso - 16, TileID.Banners, 0);
        Pendurar(cx, piso - 16, TileID.HangingLanterns);
        // guardas de pedra e postes
        Movel(cx - 9, piso, TileID.Statues, 0);
        Movel(cx + 9, piso, TileID.Statues, 0);
        Movel(x0 + 7, piso, TileID.Lampposts);
        Movel(x1 - 7, piso, TileID.Lampposts);
        // o altar, no vão
        Linha(cx - 1, cx + 1, piso - 1, TileID.GoldBrick);
        WorldGen.PlaceTile(cx, piso - 2, TileID.Candles, true);
        var saque = new List<(int, int, int)>
        {
            (ItemID.GoldenKey, 1, 1), (ItemID.Obsidian, 10, 14), (ItemID.Bone, 20, 26), (ItemID.HealingPotion, 2, 4), (ItemID.IronskinPotion, 1, 3),
            (ItemID.GoldBar, 4, 8), (ItemID.PlatinumBar, 4, 8), (ItemID.GoldCoin, 2, 4),
            (Premio(Origem.MasmorraESonhoPreHardmodeTardio), 1, 1),
        };
        Bau(cx + 12, chao - 1, 1, null, saque, 7);
        Podar(x0 - 2, x1 + 2, chao - 30, chao);
        Suavizar(x0 - 1, x1 + 1, chao);
        Moldar(x0 - 12, chao - 30, x1 + 12, chao + 20);
        Ocupar(x0 - 2, chao - 26, x1 + 2, chao + 4);
        return true;
    }

    // ================================================================== Deserto
    // Torre do Fiandeiro de Areia: três andares de tijolo de arenito com ameias, toldos de vela e uma tenda ao lado.
    static bool TorreDoDeserto()
    {
        if (!SitioSuperficie(Deserto, 27, 120, out int cx, out int chao, alto: 34)) return false;
        const int W = 9, Andar = 7, Andares = 3;
        int x0 = cx - W / 2, x1 = x0 + W - 1, topo = chao - Andar * Andares;
        Sala(x0 - 10, topo - 6, x1 + 4, chao - 1, 0);
        Linha(x0 - 9, x1 + 3, chao, TileID.SandstoneBrick);
        Fundacao(x0 - 9, x1 + 3, chao, TileID.Sandstone);
        for (int y = topo; y < chao; y++)
        {
            bool porta = y >= chao - 3;
            if (!porta) { Por(x0, y, TileID.SandstoneBrick); Por(x1, y, TileID.SandstoneBrick); }
            else { Muro(x0, y, WallID.SandstoneBrick); Muro(x1, y, WallID.SandstoneBrick); }
            for (int x = x0 + 1; x < x1; x++)
            {
                bool janela = (chao - y) % Andar == 4 && x == cx;
                Muro(x, y, janela ? WallID.Glass : (chao - y) % Andar <= 2 ? WallID.SandstoneBrick : WallID.Sandstone);
            }
            if ((chao - y) % Andar == 0 && y != chao)
            {
                Plat(x0 + 1, x1 - 1, y, 17);
                // toldo de vela para fora, um andar para cada lado
                int lado = ((chao - y) / Andar) % 2 == 0 ? 1 : -1;
                for (int k = 1; k <= 3; k++)
                {
                    int tx = lado > 0 ? x1 + k : x0 - k;
                    WorldGen.PlaceTile(tx, y, TileID.Platforms, true, true, -1, 17);
                    Muro(tx, y + 1, WallID.Sail);
                }
            }
        }
        // terraço com ameias
        Linha(x0 - 1, x1 + 1, topo, TileID.SandstoneBrick);
        for (int x = x0 - 1; x <= x1 + 1; x += 2) Por(x, topo - 1, TileID.SandstoneBrick);
        Vazio(x1 - 1, topo); WorldGen.PlaceTile(x1 - 1, topo, TileID.Platforms, true, true, -1, 17);
        Tocha(x0 + 1, topo - 2, 16);
        // tenda ao lado: duas estacas, pano de vela em duas águas, fogueira
        int tx0 = x0 - 8, tx1 = x0 - 2;
        Viga(tx0, chao - 4, chao - 1); Viga(tx1, chao - 4, chao - 1);
        for (int k = 0; k <= 3; k++)
        {
            WorldGen.PlaceTile(tx0 + k, chao - 5 - k / 2, TileID.Platforms, true, true, -1, 17);
            WorldGen.PlaceTile(tx1 - k, chao - 5 - k / 2, TileID.Platforms, true, true, -1, 17);
        }
        for (int x = tx0 + 1; x < tx1; x++)
            for (int y = chao - 4; y < chao; y++) Muro(x, y, WallID.Sail);
        Movel(tx0 + 3, chao, TileID.Campfire);
        // dentro: tear, mesa, vasos e o baú no alto
        Movel(cx, chao, TileID.Loom);
        Movel(cx, chao - Andar, TileID.Tables, 0);
        WorldGen.PlaceTile(cx, chao - Andar - 3, TileID.Bottles, true);
        Vaso(x0 + 1, chao - Andar);
        Estante(x0 + 1, 4, chao - Andar - 4, 17);
        Pendurar(cx, chao - Andar, TileID.HangingLanterns);
        var saque = new List<(int, int, int)>
        {
            (ItemID.Silk, 5, 10), (ItemID.AntlionMandible, 3, 7), (ItemID.FossilOre, 6, 12), (ItemID.Cactus, 15, 30), (ItemID.HealingPotion, 1, 3),
            (ItemID.SwiftnessPotion, 1, 3), (ItemID.GoldCoin, 1, 3), (ItemID.DesertTorch, 10, 20), (ItemID.Lens, 2, 4),
            (Premio(Origem.GeodoUivante), 1, 1), (Mat(Origem.EscaravelhoDasAreias, Tipo.Material), 2, 4),
        };
        Bau(x0 + 2, chao - Andar * 2, 10, null, saque, 6, TileID.Containers2);
        Podar(x0 - 10, x1 + 4, topo - 8, chao);
        Suavizar(x0 - 9, x1 + 3, chao);
        Moldar(x0 - 20, topo - 8, x1 + 14, chao + 20);
        Ocupar(x0 - 10, topo - 6, x1 + 4, chao + 4);
        return true;
    }

    // ================================================================== Neve
    // Cabana da Geada: chalé de madeira boreal com telhado íngreme até quase o chão, chaminé de pedra, lareira e sótão.
    static bool CabanaDaGeada()
    {
        if (!SitioSuperficie(Neve, 29, 120, out int cx, out int chao, alto: 28)) return false;
        const int W = 19, H = 6;
        int x0 = cx - W / 2, x1 = x0 + W - 1, piso = chao, teto = piso - H;
        Sala(x0 - 6, teto - 16, x1 + 6, piso - 1, 0);
        Linha(x0 - 5, x1 + 5, piso, TileID.BorealWood);
        Linha(x0 - 5, x1 + 5, piso + 1, TileID.GrayBrick);
        Fundacao(x0 - 5, x1 + 5, piso + 1, TileID.SnowBlock);
        for (int y = teto + 1; y < piso; y++)
        {
            bool porta = y >= piso - 3;
            if (!porta) { Por(x0, y, TileID.BorealWood); Por(x1, y, TileID.BorealWood); }
            else { Muro(x0, y, WallID.BorealWood); Muro(x1, y, WallID.BorealWood); }
            for (int x = x0 + 1; x < x1; x++)
            {
                bool janela = (y == piso - 4 || y == piso - 3) && ((x - x0) == 5 || (x - x0) == 6 || (x - x0) == 12 || (x - x0) == 13);
                Muro(x, y, janela ? WallID.Glass : (x - x0) % 6 == 3 ? WallID.Wood : WallID.BorealWood);
            }
        }
        // forro: sótão acessível por um vão de plataforma
        Linha(x0, x1, teto, TileID.BorealWood);
        Vazio(x0 + 2, teto); WorldGen.PlaceTile(x0 + 2, teto, TileID.Platforms, true, true, -1, 19);
        var bordas = Telhado(x0, x1, teto - 1, TileID.BorealWood, 4, WallID.BorealWood);
        Martelar(bordas);
        // neve acumulada nas beiradas do telhado
        foreach (Point b in bordas) if (R.NextBool(3) && Ok(b.X, b.Y - 1) && !Main.tile[b.X, b.Y - 1].HasTile) Por(b.X, b.Y - 1, TileID.SnowBlock);
        // chaminé de pedra saindo do telhado, sobre a lareira; dentro da sala o duto é só parede de tijolo
        int chx = x1 - 4;
        for (int y = teto - 11; y < teto; y++)
        {
            Por(chx - 1, y, TileID.GrayBrick); Por(chx + 1, y, TileID.GrayBrick);
            Vazio(chx, y); Muro(chx, y, WallID.GrayBrick);
        }
        Por(chx, teto, TileID.GrayBrick);
        for (int y = teto + 1; y < piso; y++)
            for (int dx = -1; dx <= 1; dx++) Muro(chx + dx, y, WallID.GrayBrick);
        Movel(chx, piso, TileID.Fireplace);
        // móveis: cama, mesa, cadeira, cômoda, lanterna, lenha empilhada lá fora
        Movel(x0 + 3, piso, TileID.Beds, 0);
        Movel(x0 + 8, piso, TileID.Tables, 0);
        Movel(x0 + 10, piso, TileID.Chairs, 0);
        WorldGen.PlaceTile(x0 + 8, piso - 3, TileID.Candles, true);
        Pendurar(cx, teto, TileID.HangingLanterns);
        Estante(x0 + 6, 5, teto - 3, 19);
        Vaso(x0 + 12, teto);
        for (int x = x1 + 2; x <= x1 + 4; x++) for (int y = piso - 2; y < piso; y++) Muro(x, y, WallID.Wood);   // lenha empilhada sob o beiral
        var saque = new List<(int, int, int)>
        {
            (ItemID.WarmthPotion, 1, 3), (ItemID.HealingPotion, 1, 3), (ItemID.Shiverthorn, 2, 5), (ItemID.IceTorch, 10, 20), (ItemID.FlinxFur, 2, 5),
            (ItemID.SilverBar, 5, 10), (ItemID.TungstenBar, 5, 10), (ItemID.GoldCoin, 1, 3), (ItemID.IceSkates, 1, 1),
            (Premio(Origem.SonhoAfogado), 1, 1),
        };
        Bau(x0 + 9, teto, 11, null, saque, 6);
        Podar(x0 - 6, x1 + 6, teto - 18, piso);
        Suavizar(x0 - 5, x1 + 5, piso);
        Moldar(x0 - 16, teto - 18, x1 + 16, piso + 20);
        Ocupar(x0 - 6, teto - 16, x1 + 6, piso + 4);
        return true;
    }

    // ================================================================== Selva
    // Casa na Árvore: duas cabanas de mogno no alto de troncos, ligadas por uma ponte de corda, com copa de folhas,
    // escada de corda até o chão e cipós pendurados.
    static bool CasaNaArvore()
    {
        if (!SitioSuperficie(Selva, 33, 140, out int cx, out int chao, alto: 40)) return false;
        const int Alto = 13;
        int piso = chao - Alto;
        int ax = cx - 11, bx = cx + 10;                // centros das duas cabanas
        Sala(ax - 7, piso - 16, bx + 7, chao - 1, 0);
        void Cabana(int c, int larg, bool bau)
        {
            int x0 = c - larg / 2, x1 = x0 + larg - 1, teto = piso - 6;
            // tronco e raízes
            // tronco: vigas (dá para passar por baixo andando), com as raízes de mogno no chão
            Viga(c - 1, piso + 1, chao - 1); Viga(c, piso + 1, chao - 1);
            for (int x = c - 2; x <= c + 1; x++) { Por(x, chao, TileID.RichMahogany); Por(x, chao + 1, TileID.RichMahogany); }
            Fundacao(c - 2, c + 1, chao + 1, TileID.Mud);
            // escoras em diagonal
            for (int k = 1; k <= 3; k++) { Por(c - 1 - k, piso + 1 + (3 - k), TileID.RichMahogany); Por(c + k, piso + 1 + (3 - k), TileID.RichMahogany); }
            Linha(x0 - 1, x1 + 1, piso, TileID.RichMahogany);
            for (int y = teto + 1; y < piso; y++)
            {
                bool porta = y >= piso - 3;
                if (!porta) { Por(x0, y, TileID.RichMahogany); Por(x1, y, TileID.RichMahogany); }
                for (int x = x0 + 1; x < x1; x++)
                    Muro(x, y, (y == piso - 4 && x == c) ? WallID.Glass : y >= piso - 2 ? WallID.RichMaogany : WallID.Wood);
            }
            Linha(x0, x1, teto, TileID.RichMahogany);
            // copa: folhas em volta do telhado
            for (int dx = -larg / 2 - 3; dx <= larg / 2 + 3; dx++)
                for (int dy = -6; dy <= 0; dy++)
                {
                    double d = Math.Sqrt(dx * dx / (double)((larg / 2 + 3) * (larg / 2 + 3)) + dy * dy / 36.0);
                    if (d <= 1.0 && (d > 0.55 || dy < -2) && Ok(c + dx, teto - 1 + dy) && !Main.tile[c + dx, teto - 1 + dy].HasTile)
                        Por(c + dx, teto - 1 + dy, TileID.LivingMahoganyLeaves);
                }
            // cipós
            for (int k = 0; k < 4; k++)
            {
                int vx = c + R.Next(-larg / 2 - 2, larg / 2 + 3);
                for (int y = piso + 1; y < piso + 2 + R.Next(3, 7); y++)
                    if (Ok(vx, y) && !Main.tile[vx, y].HasTile && Main.tile[vx, y - 1].HasTile) WorldGen.PlaceTile(vx, y, TileID.JungleVines, true, true);
            }
            Pendurar(c, teto, TileID.HangingLanterns);
            if (bau)
            {
                var saque = new List<(int, int, int)>
                {
                    (ItemID.HealingPotion, 2, 4), (ItemID.Stinger, 4, 9), (ItemID.JungleSpores, 4, 9), (ItemID.Vine, 2, 4), (ItemID.SummoningPotion, 1, 2),
                    (ItemID.GoldBar, 4, 8), (ItemID.GoldCoin, 1, 3), (ItemID.AnkletoftheWind, 1, 1), (ItemID.JungleTorch, 10, 20),
                    (Premio(Origem.SonhoAfogado), 1, 1), (Mat(Origem.SonhoAfogado, Tipo.Material), 3, 6),
                };
                Bau(c, piso, 10, null, saque, 6);
                Estante(x0 + 1, 3, piso - 4, 2);
            }
            else
            {
                Movel(c - 1, piso, TileID.Beds, 0);
                Vaso(x1 - 2, piso);
            }
        }
        Cabana(ax, 9, true);
        Cabana(bx, 9, false);
        // ponte de corda entre as duas, com corrimão
        for (int x = ax + 5; x <= bx - 5; x++)
        {
            int barriga = (int)Math.Round(1.5 * Math.Sin(Math.PI * (x - (ax + 5)) / (double)(bx - 5 - (ax + 5))));
            WorldGen.PlaceTile(x, piso + barriga, TileID.Platforms, true, true, -1, 2);
            Muro(x, piso + barriga - 1, WallID.RichMahoganyFence);
        }
        // escada de corda da primeira cabana até o chão
        for (int y = piso + 1; y < chao; y++)
            if (Ok(ax + 3, y) && !Main.tile[ax + 3, y].HasTile) WorldGen.PlaceTile(ax + 3, y, TileID.Rope, true, true);
        Vazio(ax + 3, piso); WorldGen.PlaceTile(ax + 3, piso, TileID.Platforms, true, true, -1, 2);
        Tocha(ax - 3, piso - 3, 21);
        Podar(ax - 7, bx + 7, piso - 18, chao);
        Suavizar(ax - 7, bx + 7, chao);
        Moldar(ax - 12, piso - 18, bx + 12, chao + 20);
        Ocupar(ax - 8, piso - 16, bx + 8, chao + 4);
        return true;
    }

    // ================================================================== Corrupção ou Carmesim
    // Torre Consumida: torre de vigia tomada pela chaga, com uma parede desabada, pisos quebrados e um altar de
    // tochas no topo.
    static bool TorreConsumida()
    {
        if (!SitioSuperficie(Maligno, 19, 120, out int cx, out int chao, alto: 34)) return false;
        int ty = TopoReal(cx);
        if (ty < 0) return false;
        Tile solo = Main.tile[cx, ty];
        bool carmim = solo.TileType == TileID.CrimsonGrass || solo.TileType == TileID.Crimstone || solo.TileType == TileID.Crimsand;
        int tijolo = carmim ? TileID.CrimstoneBrick : TileID.EbonstoneBrick;
        int madeira = carmim ? TileID.Shadewood : TileID.Ebonwood;
        int parede = carmim ? WallID.CrimstoneBrick : WallID.EbonstoneBrick;
        int tocha = carmim ? 19 : 18, plat = carmim ? 5 : 1;
        const int W = 11, Andar = 6, Andares = 4;
        int x0 = cx - W / 2, x1 = x0 + W - 1, topo = chao - Andar * Andares;
        Sala(x0 - 3, topo - 6, x1 + 3, chao - 1, 0);
        Linha(x0 - 2, x1 + 2, chao, tijolo);
        Fundacao(x0 - 2, x1 + 2, chao, carmim ? TileID.Crimstone : TileID.Ebonstone);
        for (int y = topo; y < chao; y++)
        {
            int a = (chao - 1 - y) / Andar;
            bool porta = y >= chao - 3;
            // a parede direita desabou do segundo andar para cima
            bool ruina = a >= 2 && R.Next(10) < 3 + a * 2;
            if (!porta) Por(x0, y, tijolo);
            if (!ruina && !porta) Por(x1, y, tijolo);
            for (int x = x0 + 1; x < x1; x++)
            {
                bool furo = a >= 1 && R.NextBool(9);
                Muro(x, y, furo ? 0 : (chao - y) % Andar == 3 && x == cx ? WallID.PurpleStainedGlass : parede);
            }
            if ((chao - y) % Andar == 0 && y != chao)
                for (int x = x0 + 1; x < x1; x++)
                    if (!R.NextBool(5)) WorldGen.PlaceTile(x, y, TileID.Platforms, true, true, -1, plat);
        }
        // entulho da parede caída, do lado de fora
        for (int k = 0; k < 9; k++) { int ex = x1 + 1 + R.Next(3); int ey = ChaoEm(ex, chao - 6, chao + 2); if (ey > 0) Por(ex, ey - 1, tijolo); }
        // topo: laje com vigas e o altar de tochas
        Linha(x0 - 1, x1 + 1, topo, madeira);
        Vazio(x0 + 2, topo); WorldGen.PlaceTile(x0 + 2, topo, TileID.Platforms, true, true, -1, plat);
        Coluna(x0 - 1, topo - 3, topo - 1, tijolo); Coluna(x1 + 1, topo - 2, topo - 1, tijolo);
        Linha(cx - 1, cx + 1, topo - 1, tijolo);
        Tocha(cx - 3, topo - 2, tocha); Tocha(cx + 3, topo - 2, tocha);
        WorldGen.PlaceTile(cx, topo - 2, TileID.Candles, true);
        for (int k = 0; k < 8; k++) Teia(R.Next(x0 + 1, x1), R.Next(topo + 1, chao - 4));
        Estante(x0 + 1, 4, chao - Andar - 3, plat);
        Vaso(x1 - 3, chao);
        var saque = new List<(int, int, int)>
        {
            (carmim ? ItemID.CrimtaneBar : ItemID.DemoniteBar, 5, 10), (carmim ? ItemID.TissueSample : ItemID.ShadowScale, 4, 8),
            (carmim ? ItemID.ViciousMushroom : ItemID.VileMushroom, 3, 6), (ItemID.HealingPotion, 2, 4), (ItemID.BattlePotion, 1, 2),
            (ItemID.ThornsPotion, 1, 2), (ItemID.GoldCoin, 1, 3), (carmim ? ItemID.CrimsonTorch : ItemID.CorruptTorch, 10, 20),
            (Premio(Origem.SonhoAfogado), 1, 1),
        };
        Bau(x0 + 4, chao - Andar * 2, carmim ? 14 : 7, null, saque, 6);
        Podar(x0 - 3, x1 + 3, topo - 8, chao);
        Suavizar(x0 - 2, x1 + 2, chao);
        Moldar(x0 - 12, topo - 8, x1 + 12, chao + 20);
        Ocupar(x0 - 3, topo - 6, x1 + 4, chao + 4);
        return true;
    }

    // ================================================================== Praia
    // Farol do Almirante: torre alta em faixas de mármore e tijolo vermelho, escada em ziguezague, sala da lanterna
    // de vidro com a luz acesa e a casa do faroleiro encostada.
    static bool FarolDoAlmirante(bool esquerda)
    {
        int cx = 0, chao = 0;
        bool achou = false;
        for (int tent = 0; tent < 60 && !achou; tent++)
        {
            int x = esquerda ? R.Next(260, 400) : R.Next(Main.maxTilesX - 400, Main.maxTilesX - 260);
            int t = TopoReal(x);
            if (t < 0 || Main.tile[x, t - 1].LiquidAmount > 0) continue;
            int t2 = TopoReal(x - 8), t3 = TopoReal(x + 8);
            if (t2 < 0 || t3 < 0 || Math.Abs(t2 - t) > 6 || Math.Abs(t3 - t) > 6) continue;
            if (!Livre(x - 14, t - 40, x + 14, t + 8)) continue;
            cx = x; chao = Math.Max(t, Math.Max(t2, t3)); achou = true;
        }
        if (!achou) return false;
        const int W = 7, H = 27;
        int x0 = cx - W / 2, x1 = x0 + W - 1, topo = chao - H;
        int dir = esquerda ? 1 : -1;                    // a casa fica do lado da terra
        Sala(x0 - 11, topo - 12, x1 + 11, chao - 1, 0);
        Linha(x0 - 10, x1 + 10, chao, TileID.StoneSlab);
        Fundacao(x0 - 10, x1 + 10, chao, TileID.Sandstone, 24);
        for (int y = topo; y < chao; y++)
        {
            int faixa = ((chao - y) / 4) % 2 == 0 ? TileID.MarbleBlock : TileID.RedBrick;
            bool porta = y >= chao - 3;
            if (!porta) { Por(x0, y, faixa); Por(x1, y, faixa); }
            else { Muro(x0, y, WallID.GrayBrick); Muro(x1, y, WallID.GrayBrick); }
            for (int x = x0 + 1; x < x1; x++)
                Muro(x, y, (chao - y) % 8 == 5 && x == cx ? WallID.Glass : WallID.GrayBrick);
            // degraus em ziguezague
            if ((chao - y) % 4 == 0 && y != chao)
            {
                bool par = ((chao - y) / 4) % 2 == 0;
                Plat(par ? x0 + 1 : cx, par ? cx : x1 - 1, y, 0);
            }
        }
        // sacada e sala da lanterna
        Linha(x0 - 2, x1 + 2, topo, TileID.StoneSlab);
        Vazio(x0 + 2, topo); WorldGen.PlaceTile(x0 + 2, topo, TileID.Platforms, true, true, -1, 0);
        for (int x = x0 - 2; x <= x1 + 2; x++) if (x < x0 || x > x1) Muro(x, topo - 1, WallID.WroughtIronFence);
        for (int y = topo - 5; y < topo; y++)
        {
            Por(x0 + 1, y, TileID.Glass); Por(x1 - 1, y, TileID.Glass);
            for (int x = x0 + 2; x < x1 - 1; x++) Muro(x, y, WallID.Glass);
        }
        Vazio(x0 + 1, topo - 1); Vazio(x0 + 1, topo - 2); Vazio(x0 + 1, topo - 3);
        Por(cx, topo - 3, TileID.DiamondGemspark);                     // a luz do farol
        Por(cx, topo - 2, TileID.DiamondGemspark);
        Por(cx, topo - 1, TileID.StoneSlab);
        Linha(x0, x1, topo - 6, TileID.RedBrick);
        var bordas = Telhado(x0 + 1, x1 - 1, topo - 7, TileID.RedBrick, 1, WallID.RedBrick);
        Martelar(bordas);
        // casa do faroleiro
        int c0 = dir > 0 ? x1 + 1 : x0 - 8, c1 = c0 + 7, ct = chao - 6;
        for (int y = ct + 1; y < chao; y++)
        {
            bool porta = y >= chao - 3;
            int fora = dir > 0 ? c1 : c0;
            if (!porta) Por(fora, y, TileID.MarbleBlock);
            for (int x = c0; x <= c1; x++) if (x != fora) Muro(x, y, y >= chao - 2 ? WallID.Planked : WallID.Wood);
        }
        Linha(c0, c1, ct, TileID.WoodBlock);
        var b2 = Telhado(c0, c1, ct - 1, TileID.RedBrick, 1, WallID.Wood);
        Martelar(b2);
        Movel(c0 + 2, chao, TileID.Beds, 0);
        Movel(c0 + 5, chao, TileID.Tables, 0);
        Pendurar(c0 + 4, ct, TileID.HangingLanterns);
        Estante(x0 + 1, 3, chao - 10, 0);
        var saque = new List<(int, int, int)>
        {
            (ItemID.GillsPotion, 1, 3), (ItemID.WaterWalkingPotion, 1, 3), (ItemID.HealingPotion, 2, 4), (ItemID.Seashell, 3, 7), (ItemID.Coral, 4, 9),
            (ItemID.GoldCoin, 1, 3), (ItemID.Flipper, 1, 1), (ItemID.SailfishBoots, 1, 1), (ItemID.Rope, 30, 60),
            (Premio(Origem.SonhoAfogado), 1, 1), (Mat(Origem.MaeDasMaresParadas, Tipo.Material), 2, 4),
        };
        Bau(cx, chao - 4, 17, null, saque, 6);
        Podar(x0 - 11, x1 + 11, topo - 14, chao);
        Suavizar(x0 - 10, x1 + 10, chao);
        Moldar(x0 - 20, topo - 14, x1 + 20, chao + 26);
        Ocupar(x0 - 11, topo - 12, x1 + 11, chao + 4);
        return true;
    }

    // ================================================================== Fundo do mar
    // Biblioteca Afogada: cúpula de vidro com costelas de arenito no leito do mar, alagada, com estantes e uma
    // entrada pelo alto.
    static bool BibliotecaAfogada(bool esquerda)
    {
        int cx = 0, fundo = 0;
        bool achou = false;
        for (int tent = 0; tent < 60 && !achou; tent++)
        {
            int x = esquerda ? R.Next(110, 230) : R.Next(Main.maxTilesX - 230, Main.maxTilesX - 110);
            int y = (int)(Main.worldSurface * 0.45);
            int agua = -1;
            for (; y < Main.worldSurface + 80; y++)
            {
                Tile t = Main.tile[x, y];
                if (agua < 0 && t.LiquidAmount > 200 && !t.HasTile) agua = y;
                if (t.HasTile && Main.tileSolid[t.TileType]) break;
            }
            if (agua < 0 || y - agua < 16 || y >= Main.worldSurface + 80) continue;
            if (!Livre(x - 16, y - 16, x + 16, y + 6)) continue;
            cx = x; fundo = y; achou = true;
        }
        if (!achou) return false;
        const int Raio = 12;
        int piso = fundo;
        for (int dx = -Raio - 1; dx <= Raio + 1; dx++)
            for (int dy = -Raio; dy <= 0; dy++)
            {
                int x = cx + dx, y = piso + dy;
                double d = Math.Sqrt(dx * dx + dy * dy * 1.5);
                if (d <= Raio - 1) { Vazio(x, y, false); Muro(x, y, (dx + 400) % 6 == 0 ? WallID.SandstoneBrick : WallID.Glass); }
                else if (d <= Raio + 0.5) { Vazio(x, y, false); Tile t = Main.tile[x, y]; t.ResetToType((ushort)((dx + 400) % 6 == 0 ? TileID.SandstoneBrick : TileID.Glass)); }
            }
        for (int dx = -Raio - 1; dx <= Raio + 1; dx++)
        {
            Tile a = Main.tile[cx + dx, piso]; a.ResetToType(TileID.SandstoneBrick);
            Tile b = Main.tile[cx + dx, piso + 1]; b.ResetToType(TileID.SandstoneBrick);
        }
        Fundacao(cx - Raio - 1, cx + Raio + 1, piso + 1, TileID.Sand, 10);
        // entrada pelo alto e água até em cima
        int cume = piso - (int)(Raio / 1.22);
        Vazio(cx - 4, cume, false); Vazio(cx - 4, cume - 1, false); Vazio(cx - 3, cume, false); Vazio(cx - 3, cume - 1, false);
        for (int dx = -Raio + 1; dx <= Raio - 1; dx++)
            for (int dy = -Raio; dy < 0; dy++)
            {
                Tile t = Main.tile[cx + dx, piso + dy];
                if (!t.HasTile && Math.Sqrt(dx * dx + dy * dy * 1.5) <= Raio - 1) { t.LiquidType = LiquidID.Water; t.LiquidAmount = 255; }
            }
        // estantes em três alturas, estantes de chão, mesa e o baú
        Estante(cx - 8, 6, piso - 3, 17);
        Estante(cx + 3, 6, piso - 3, 17);
        Estante(cx - 5, 11, piso - 6, 17);
        Movel(cx - 9, piso, TileID.Bookcases);
        Movel(cx + 9, piso, TileID.Bookcases);
        Movel(cx - 3, piso, TileID.Tables, 0);
        Movel(cx + 5, piso, TileID.Statues, 2);
        Por(cx, piso - 9, TileID.DiamondGemspark);
        var saque = new List<(int, int, int)>
        {
            (ItemID.GillsPotion, 2, 4), (ItemID.FlipperPotion, 1, 3), (ItemID.HealingPotion, 2, 4), (ItemID.Book, 4, 9), (ItemID.SpelunkerPotion, 1, 2),
            (ItemID.GoldCoin, 2, 4), (ItemID.BreathingReed, 1, 1), (ItemID.Coral, 4, 9), (ItemID.BlackInk, 1, 2),
            (Premio(Origem.SonhoAfogado), 1, 1), (Premio(Origem.MaeDasMaresParadas), 1, 1),
        };
        Bau(cx, piso, 17, null, saque, 6);
        Moldar(cx - Raio - 3, piso - Raio - 3, cx + Raio + 3, piso + 12);
        Ocupar(cx - Raio - 2, piso - Raio - 2, cx + Raio + 2, piso + 4);
        return true;
    }

    // ================================================================== Cavernas
    // Oficina de Fiandeiro: casa de dois cômodos cavada na rocha, com oficina (tear, bancada, prateleiras), quarto,
    // sótão de entulho e lareira; abandonada, com teias e tábuas faltando.
    static bool OficinaDeFiandeiro()
    {
        if (!SitioCaverna(27, 13, Main.worldSurface + 30, Main.rockLayer + 140, out int cx, out int piso, PedraComum)) return false;
        const int W = 23, H = 6;
        int x0 = cx - W / 2, x1 = x0 + W - 1, teto = piso - H, meio = x0 + 13;
        Sala(x0 - 1, teto - 6, x1 + 1, piso - 1, WallID.Stone);
        Linha(x0 - 1, x1 + 1, piso, TileID.WoodBlock);
        Linha(x0 - 1, x1 + 1, piso + 1, TileID.GrayBrick);
        for (int y = teto - 5; y < piso; y++)
        {
            bool portaE = y >= piso - 3;
            if (!portaE) Por(x0 - 1, y, y > teto ? TileID.GrayBrick : TileID.WoodBlock);
            Por(x1 + 1, y, y > teto ? TileID.GrayBrick : TileID.WoodBlock);
        }
        for (int y = teto + 1; y < piso; y++)
            for (int x = x0; x <= x1; x++)
            {
                int w = y >= piso - 2 ? WallID.Planked : WallID.Wood;
                if ((x - x0) % 6 == 0) w = WallID.BorealWood;
                if (R.NextBool(22)) w = WallID.Stone;                      // tábua que caiu
                Muro(x, y, w);
            }
        // parede do meio, com passagem
        for (int y = teto + 1; y < piso - 3; y++) Por(meio, y, TileID.WoodBlock);
        // forro e sótão
        Linha(x0 - 1, x1 + 1, teto, TileID.WoodBlock);
        Vazio(x0 + 2, teto); WorldGen.PlaceTile(x0 + 2, teto, TileID.Platforms, true, true, -1, 0);
        Linha(x0 - 1, x1 + 1, teto - 6, TileID.WoodBlock);
        for (int x = x0; x <= x1; x++)
            for (int y = teto - 5; y < teto; y++) Muro(x, y, WallID.Wood);
        Viga(x0 + 6, teto - 5, teto - 1); Viga(x1 - 6, teto - 5, teto - 1);
        // oficina (esquerda)
        Movel(x0 + 4, piso, TileID.Loom);
        Movel(x0 + 8, piso, TileID.WorkBenches, 0);
        Movel(x0 + 11, piso, TileID.Chairs, 0);
        Estante(x0 + 5, 6, piso - 4, 0);
        WorldGen.PlaceTile(x0 + 8, piso - 2, TileID.Bottles, true);
        Pendurar(x0 + 7, teto, TileID.HangingLanterns);
        // quarto (direita) com lareira
        Movel(meio + 3, piso, TileID.Beds, 0);
        Movel(x1 - 1, piso, TileID.Fireplace);
        Pendurar(meio + 4, teto, TileID.HangingLanterns);
        // sótão: vasos, teias e o baú
        Vaso(x0 + 9, teto); Vaso(x1 - 4, teto);
        for (int k = 0; k < 10; k++) Teia(R.Next(x0, x1), R.Next(teto - 5, teto - 2));
        for (int k = 0; k < 6; k++) Teia(R.Next(x0, x1), teto + 1);
        var saque = new List<(int, int, int)>
        {
            (ItemID.Silk, 6, 12), (ItemID.HealingPotion, 1, 3), (ItemID.SpelunkerPotion, 1, 2), (ItemID.MiningPotion, 1, 2), (ItemID.Bomb, 4, 8),
            (ItemID.GoldBar, 3, 7), (ItemID.PlatinumBar, 3, 7), (ItemID.GoldCoin, 1, 3), (ItemID.Cobweb, 30, 60), (ItemID.Rope, 40, 80),
            (Premio(Origem.GeodoUivante), 1, 1), (Mat(Origem.GeodoUivante, Tipo.Material), 3, 6),
        };
        Bau(x0 + 14, teto, 1, null, saque, 6);
        Moldar(x0 - 3, teto - 8, x1 + 3, piso + 3);
        Ocupar(x0 - 2, teto - 7, x1 + 2, piso + 2);
        return true;
    }

    // Mina Abandonada: galeria comprida escorada com vigas, trilho de carrinho, lanternas, um trecho desabado,
    // um depósito lateral com o baú e um veio de minério no fim.
    static bool MinaAbandonada()
    {
        int comp = R.Next(46, 64);
        if (!SitioCaverna(comp + 4, 9, Main.rockLayer + 10, Main.UnderworldLayer - 120, out int cx, out int piso, PedraComum)) return false;
        int x0 = cx - comp / 2, x1 = x0 + comp - 1, teto = piso - 6;
        int desaba = x0 + comp / 2 + R.Next(-6, 7);
        for (int x = x0; x <= x1; x++)
        {
            // galeria com teto irregular
            int alt = 5 + (int)Math.Round(Math.Sin(x * 0.7) * 0.6);
            for (int y = piso - alt; y < piso; y++) { Vazio(x, y); Muro(x, y, R.NextBool(7) ? WallID.Wood : 0); }
            if (!Solido(x, piso)) Por(x, piso, TileID.WoodBlock);
            // escoras a cada 7: duas vigas e a travessa
            if ((x - x0) % 7 == 3 && Math.Abs(x - desaba) > 3)
            {
                Viga(x, piso - alt + 1, piso - 1);
                for (int dx = -1; dx <= 1; dx++) Por(x + dx, piso - alt, TileID.WoodBlock);
                if ((x - x0) % 14 == 3) Pendurar(x + 1, piso - alt, TileID.HangingLanterns);
            }
        }
        // trilho ao longo do piso
        for (int x = x0 + 1; x < x1; x++)
            if (Math.Abs(x - desaba) > 2) WorldGen.PlaceTile(x, piso - 1, TileID.MinecartTrack, true, true);
        // desabamento: pedra e terra soltas até quase o teto
        for (int dx = -2; dx <= 2; dx++)
            for (int y = piso - 4 + Math.Abs(dx); y < piso; y++) Por(desaba + dx, y, R.NextBool(3) ? TileID.Dirt : TileID.Stone);
        // depósito lateral, do lado esquerdo, um pouco acima
        int d0 = x0 + 4, d1 = d0 + 9, dp = piso - 8;
        Sala(d0, dp - 4, d1, dp - 1, WallID.Planked);
        Linha(d0 - 1, d1 + 1, dp, TileID.WoodBlock);
        Linha(d0 - 1, d1 + 1, dp - 5, TileID.WoodBlock);
        Coluna(d0 - 1, dp - 5, dp, TileID.WoodBlock); Coluna(d1 + 1, dp - 5, dp, TileID.WoodBlock);
        // escada de plataformas do depósito até a galeria
        Vazio(d1, dp); WorldGen.PlaceTile(d1, dp, TileID.Platforms, true, true, -1, 0);
        for (int y = dp + 1; y < piso - 5; y++) { Vazio(d1, y); Muro(d1, y, WallID.Wood); }
        for (int y = dp + 1; y < piso - 1; y++) if (Ok(d1, y) && !Main.tile[d1, y].HasTile) WorldGen.PlaceTile(d1, y, TileID.Rope, true, true);
        Movel(d0 + 2, dp, TileID.WorkBenches, 0);
        Vaso(d0 + 4, dp);
        Tocha(d0, dp - 3, 0);
        // veio no fim da galeria: o minério do mundo, o que estiver por perto na rocha
        int minerio = R.Next(4) switch { 0 => TileID.Iron, 1 => TileID.Lead, 2 => TileID.Silver, _ => TileID.Gold };
        for (int k = 0; k < 16; k++)
        {
            int ox = x1 + R.Next(0, 4), oy = piso - R.Next(0, 6);
            if (Solido(ox, oy)) { Tile t = Main.tile[ox, oy]; t.TileType = (ushort)minerio; }
        }
        for (int k = 0; k < 12; k++) Teia(R.Next(x0, x1), piso - R.Next(3, 6));
        var saque = new List<(int, int, int)>
        {
            (ItemID.Dynamite, 2, 5), (ItemID.Bomb, 5, 10), (ItemID.MiningPotion, 1, 3), (ItemID.SpelunkerPotion, 1, 3), (ItemID.HealingPotion, 2, 4),
            (ItemID.GoldBar, 4, 9), (ItemID.SilverBar, 5, 10), (ItemID.MinecartTrack, 40, 90), (ItemID.GoldCoin, 1, 3), (ItemID.Torch, 20, 40),
            (Premio(Origem.GeodoUivante), 1, 1), (Mat(Origem.Ferromandibula, Tipo.Minerio), 8, 16),
        };
        Bau(d0 + 6, dp, 1, null, saque, 6);
        Moldar(x0 - 2, dp - 7, x1 + 5, piso + 2);
        Ocupar(x0 - 1, dp - 6, x1 + 4, piso + 2);
        return true;
    }

    // ================================================================== Cogumelos brilhantes
    // Estufa de Micélio: cabana redonda debaixo de um chapéu de cogumelo gigante, com mesa de frascos e canteiro.
    static bool EstufaDeMicelio()
    {
        // procura grama de cogumelo com teto alto por cima
        for (int tent = 0; tent < 900; tent++)
        {
            int x = R.Next(200, Main.maxTilesX - 200), y = R.Next((int)Main.rockLayer, Main.UnderworldLayer - 80);
            Tile t = Main.tile[x, y];
            if (!t.HasTile || t.TileType != TileID.MushroomGrass || Main.tile[x, y - 1].HasTile) continue;
            if (!Livre(x - 10, y - 16, x + 10, y + 4)) continue;
            int piso = y;
            const int R2 = 7;
            Sala(x - R2 - 2, piso - 14, x + R2 + 2, piso - 1, 0);
            Linha(x - R2, x + R2, piso, TileID.MushroomBlock);
            Fundacao(x - R2, x + R2, piso, TileID.Mud, 10);
            // caule (paredes) e chapéu
            for (int yy = piso - 6; yy < piso; yy++)
            {
                bool porta = yy >= piso - 3;
                if (!porta) Por(x - 4, yy, TileID.MushroomBlock);
                Por(x + 4, yy, TileID.MushroomBlock);
                for (int xx = x - 3; xx <= x + 3; xx++) Muro(xx, yy, yy == piso - 4 && xx == x ? WallID.Glass : WallID.Mushroom);
            }
            for (int dx = -R2 - 2; dx <= R2 + 2; dx++)
                for (int dy = -7; dy <= 0; dy++)
                {
                    double d = Math.Sqrt(dx * dx / (double)((R2 + 2) * (R2 + 2)) + dy * dy / 49.0);
                    if (d <= 1.0 && d > 0.62) Por(x + dx, piso - 6 + dy, TileID.MushroomBlock);
                    else if (d <= 0.62) { Vazio(x + dx, piso - 6 + dy); Muro(x + dx, piso - 6 + dy, WallID.Mushroom); }
                }
            Linha(x - 4, x + 4, piso - 6, TileID.MushroomBlock);
            Vazio(x - 2, piso - 6); WorldGen.PlaceTile(x - 2, piso - 6, TileID.Platforms, true, true, -1, 18);
            Movel(x + 1, piso, TileID.Tables, 0);
            WorldGen.PlaceTile(x + 1, piso - 3, TileID.Bottles, true);
            Pendurar(x - 1, piso - 6, TileID.HangingLanterns);
            Estante(x - 3, 3, piso - 4, 18);
            var saque = new List<(int, int, int)>
            {
                (ItemID.GlowingMushroom, 20, 40), (ItemID.MushroomGrassSeeds, 2, 4), (ItemID.HealingPotion, 2, 4), (ItemID.ShinePotion, 1, 3),
                (ItemID.NightOwlPotion, 1, 3), (ItemID.GoldCoin, 1, 3), (ItemID.MagicPowerPotion, 1, 2), (ItemID.BottledWater, 5, 10),
                (Premio(Origem.SonhoAfogado), 1, 1),
            };
            Bau(x - 1, piso - 6, 32, null, saque, 6);
            Moldar(x - R2 - 4, piso - 16, x + R2 + 4, piso + 12);
            Ocupar(x - R2 - 3, piso - 15, x + R2 + 3, piso + 4);
            return true;
        }
        return false;
    }

    // ================================================================== Submundo
    // Câmara Selada: cofre de tijolo de obsidiana sem porta, com um portal de pedra no fundo que ainda não abre.
    // Fica guardada para depois da Tecelã; até lá, quem cavar acha o baú e as velas.
    static bool CamaraSelada()
    {
        for (int tent = 0; tent < 120; tent++)
        {
            int cx = R.Next(Main.maxTilesX / 4, Main.maxTilesX * 3 / 4);
            int piso = Main.UnderworldLayer - R.Next(24, 60);
            if (Math.Abs(cx - Main.maxTilesX / 2) < 120) continue;
            const int W = 23, H = 9;
            int x0 = cx - W / 2, x1 = x0 + W - 1, teto = piso - H;
            if (!Livre(x0 - 4, teto - 4, x1 + 4, piso + 4)) continue;
            int solidos = 0, total = 0;
            for (int x = x0; x <= x1; x += 2)
                for (int y = teto; y <= piso; y += 2) { total++; if (Solido(x, y)) solidos++; }
            if (solidos * 10 < total * 6) continue;
            // casca dupla
            for (int x = x0 - 2; x <= x1 + 2; x++)
                for (int y = teto - 2; y <= piso + 2; y++)
                {
                    bool dentro = x >= x0 && x <= x1 && y > teto && y < piso;
                    if (dentro) { Vazio(x, y); Muro(x, y, (x - x0) % 5 == 0 ? WallID.HellstoneBrick : WallID.ObsidianBrick); }
                    else Por(x, y, (x + y) % 7 == 0 ? TileID.HellstoneBrick : TileID.ObsidianBrick);
                }
            // portal de pedra no fundo: arco fechado, com runas de vidro roxo
            for (int y = piso - 7; y < piso; y++) { Por(cx - 3, y, TileID.StoneSlab); Por(cx + 3, y, TileID.StoneSlab); }
            Linha(cx - 3, cx + 3, piso - 8, TileID.StoneSlab);
            for (int x = cx - 2; x <= cx + 2; x++)
                for (int y = piso - 7; y < piso; y++) Muro(x, y, (x + y) % 2 == 0 ? WallID.PurpleStainedGlass : WallID.ObsidianBrick);
            // degrau do altar, velas e estátuas
            Linha(cx - 5, cx + 5, piso - 1, TileID.ObsidianBrick);
            WorldGen.PlaceTile(cx - 5, piso - 2, TileID.Candles, true);
            WorldGen.PlaceTile(cx + 5, piso - 2, TileID.Candles, true);
            Movel(x0 + 3, piso, TileID.Statues, 0);
            Movel(x1 - 3, piso, TileID.Statues, 0);
            Tocha(x0 + 1, piso - 4, 7); Tocha(x1 - 1, piso - 4, 7);
            Pendurar(cx - 7, teto, TileID.Chandeliers);
            Pendurar(cx + 7, teto, TileID.Chandeliers);
            var saque = new List<(int, int, int)>
            {
                (ItemID.HellstoneBar, 8, 14), (ItemID.ObsidianSkinPotion, 2, 4), (ItemID.HealingPotion, 3, 6), (ItemID.GoldCoin, 4, 8),
                (ItemID.Hellforge, 1, 1), (ItemID.LavaCharm, 1, 1), (ItemID.DemonTorch, 15, 30), (ItemID.Obsidian, 15, 30),
                (Premio(Origem.CavaleiroDoLimiar), 1, 1), (Premio(Origem.MasmorraESonhoPreHardmodeTardio), 1, 1),
            };
            Bau(cx - 9, piso, 44, null, saque, 7);
            Moldar(x0 - 4, teto - 4, x1 + 4, piso + 4);
            Ocupar(x0 - 3, teto - 3, x1 + 3, piso + 3);
            return true;
        }
        return false;
    }
}

// Etapa própria da geração do mundo, depois dos biomas do mod e antes da limpeza final.
public class EstruturasBiomasSystem : ModSystem
{
    public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
    {
        int i = tasks.FindIndex(p => p.Name == "Final Cleanup");
        if (i < 0) i = tasks.Count;
        tasks.Insert(i, new PassLegacy("Ruptura: Construções dos Tecelões", Gerar, 20f));
    }

    static void Gerar(GenerationProgress progress, GameConfiguration config)
    {
        progress.Message = Terraria.Localization.Language.ActiveCulture.Name.StartsWith("pt") ? "Erguendo as construções dos Tecelões" : "Raising the Weavers' buildings";
        try { EstruturasHistoria.GerarNosBiomas(); }
        catch (Exception e) { Ruptura.Instance?.Logger.Error("Construções nos biomas: " + e); }
    }
}
