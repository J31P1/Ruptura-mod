using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Ruptura.Common.Systems;
using Ruptura.Content.Biomas;
using Ruptura.Content.Fendas;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes.Itens;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.IO;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.WorldBuilding;
using static Ruptura.Content.Subworlds.GeracaoDimensoes;
using Ilha = Ruptura.Common.Systems.TearVazioGenSystem.Ilha;

namespace Ruptura.Content.Subworlds;

// 0.8.0: o Tear Vazio como dimensão. 0.8.0n: fixa por mundo e com 1.400×800 blocos.
// No alto, três faixas de ilhas de pedra do vazio forradas de tecido, presas por pontes de trama e por fios de seda que
// atravessam as ilhas e dá para escalar. Na ilha grande do meio fica o Tribunal de Porcelana (arena do Juiz) e na ilha
// grande da direita, a Oficina dos Fiandeiros (arena deles).
// Embaixo, o Bastidor: um quadro gigante com o tecido novo esticado entre dois postes e, por cima do tecido, o mundo novo
// pela metade. À esquerda ele já está tecido (grama, terra, pedra, árvores e um laguinho) e vai se desfazendo em fios;
// no centro fica a arena da Tecelã e do Primeiro Fio, lisa e sem ilhas por cima, com a agulha de Ilvane fincada ao lado;
// à direita só existe a armação: o contorno dos morros em fio, a urdidura descendo até o tecido e uns remendos começados.
// Por baixo do tecido fica o Avesso, o lado de trás da tapeçaria, cujo chão é o fundo do quadro. Entra-se nele pelas
// folgas entre o tecido e os postes ou pelos dois rasgos do tecido, que caem no Ninho do Avesso (arena da Fênix Desfiada).
// A chegada é no Bastidor, à esquerda. O Tear não tem selos: tudo nele já vem depois do Senhor da Lua.
// (A ilha do Tear no céu do mundo principal continua lá: é onde fica o Pedestal do Rasgo.)
public class TearDimensao : ModSubworld
{
    public static LocalizedText Boasvindas { get; private set; }

    public override int Width => 1400;
    public override int Height => 800;
    public override bool Persistent => true;
    public override bool ShowLoadingScreen => true;

    // O jogador não alcança as 41 linhas da borda de baixo do mapa: tudo que se pisa fica acima de y 750.
    public const int TopoTecido = 480;                  // a face de cima do tecido esticado (480..489)
    public const int Espessura = 10;
    public const int ChaoAvesso = 736;                  // o chão do Avesso, que é o fundo do quadro (736..752)
    public const int FundoQuadro = 752;
    public const int PosteE = 110, PosteD = 1271, LarguraPoste = 20;   // postes: 110..129 e 1271..1290
    public const int TopoPoste = TopoTecido - 84;
    public const int ArenaX0 = 600, ArenaX1 = 800;
    const int FimTecido = 560;                          // onde o pedaço já tecido começa a se desfazer em fios
    const int AgulhaX = 852;
    const int ChegadaX = 190;
    const int OficinaX = 1050;
    static readonly int[] Faixas = { 112, 204, 296 };
    static readonly int[] Rasgos = { 1000, 1160 };

    public static int DentroE => PosteE + LarguraPoste;   // 130: primeira coluna entre os postes
    public static int DentroD => PosteD - 1;              // 1270: última coluna entre os postes
    public static Rectangle Bastidor => new(PosteE, TopoPoste, PosteD + LarguraPoste - PosteE, TopoTecido + Espessura - TopoPoste);
    public static Rectangle Avesso => new(DentroE, TopoTecido + Espessura, DentroD - DentroE + 1, ChaoAvesso - TopoTecido - Espessura);
    public static Rectangle Ninho => new(970, TopoTecido + Espessura, 220, ChaoAvesso + 12 - TopoTecido - Espessura);
    public static Point CentroDaArena => new((ArenaX0 + ArenaX1) / 2, TopoTecido - 1);

    public override List<GenPass> GenerationTasks => new()
    {
        new PassLegacy("Vazio", Vazio),
        new PassLegacy("Bastidor", MontarBastidor),
        new PassLegacy("Mundo Novo", MundoNovo),
        new PassLegacy("Avesso", CostasDoTecido),
        new PassLegacy("Ninho do Avesso", NinhoDoAvesso),
        new PassLegacy("Avesso (bioma)", BiomasSubGen.Avesso),
        new PassLegacy("Ilhas do Tear", Ilhas),
        new PassLegacy("Chegada", Chegada),
        new PassLegacy("Tesouros", Tesouros),
    };

    public override void SetStaticDefaults() => Boasvindas = this.GetLocalization("Boasvindas");

    static ushort T<B>() where B : ModTile => (ushort)ModContent.TileType<B>();
    static bool Tem(int x, int y) => Dentro(x, y, 10) && Main.tile[x, y].HasTile;

    static int ChaoEm(int x, int y0, int y1)
    {
        for (int y = Math.Max(10, y0); y < Math.Min(Main.maxTilesY - 10, y1); y++)
            if (Solido(x, y)) return y;
        return -1;
    }

    // o morro do mundo novo (a mesma conta serve para o pedaço tecido e para o contorno da armação)
    static int Alto(int x, double fase) =>
        (int)Math.Round(15 + 9 * Math.Sin((x + fase) / 41.0) + 5 * Math.Sin((x + fase) / 14.0 + 1.3));

    // fio de seda pendurado: de y0 para baixo até bater num bloco sólido ou chegar ao comprimento máximo
    static int FioAte(int x, int y0, int max)
    {
        int y = y0;
        for (; y < y0 + max && y < Main.maxTilesY - 12; y++)
        {
            if (Solido(x, y)) break;
            if (!Main.tile[x, y].HasTile) Por(x, y, TileID.SilkRope);
        }
        return y;
    }

    // linha de trama que afunda no meio, sem degraus de mais de um bloco (dá para andar por cima); só ocupa o vazio
    static void Linha(int xa, int ya, int xb, int yb, double barriga, ushort tipo)
    {
        if (xb < xa) { (xa, xb) = (xb, xa); (ya, yb) = (yb, ya); }
        if (xb - xa < 2) return;
        int antes = ya;
        for (int x = xa; x <= xb; x++)
        {
            double t = (x - xa) / (double)(xb - xa);
            int y = (int)Math.Round(ya + (yb - ya) * t + Math.Sin(t * Math.PI) * barriga);
            if (x > xa) y = Math.Clamp(y, antes - 1, antes + 1);
            antes = y;
            if (Dentro(x, y, 4) && !Main.tile[x, y].HasTile) Por(x, y, tipo);
        }
    }

    // ---------------------------------------------------------------- o vazio e o quadro
    static void Vazio(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Esticando o vazio";
        // a superfície é o tecido do Bastidor; o Avesso, por baixo dele, conta como subsolo
        Main.worldSurface = TopoTecido + Espessura;
        Main.rockLayer = TopoTecido + Espessura + 30;
    }

    static void MontarBastidor(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Montando o Bastidor";
        var rng = WorldGen.genRand;
        ushort prata = T<TijoloDePrata>(), porcelana = T<PorcelanaDoTear>(), tecido = T<TecidoDoTear>(), trama = T<TramaCarmesim>();
        // os dois postes: prata com frisos de porcelana, do alto até o fundo do quadro, com um pomo em cima
        foreach (int x0 in new[] { PosteE, PosteD })
        {
            for (int x = x0; x < x0 + LarguraPoste; x++)
                for (int y = TopoPoste; y <= FundoQuadro; y++)
                {
                    bool friso = x == x0 || x == x0 + LarguraPoste - 1 || (y - TopoPoste) % 28 < 2;
                    Por(x, y, friso ? porcelana : prata);
                }
            int cx = x0 + LarguraPoste / 2;
            for (int dx = -12; dx <= 12; dx++)
                for (int dy = 1; dy <= 12; dy++)
                    if (dx * dx + dy * dy <= 144) Por(cx + dx, TopoPoste - dy, dy <= 2 ? prata : porcelana);
        }
        progress.Set(0.2f);
        // o tecido novo esticado de poste a poste: os fios da trama aparecem a cada 6 colunas e no meio da espessura
        for (int x = DentroE; x <= DentroD; x++)
            for (int y = TopoTecido; y < TopoTecido + Espessura; y++)
                Por(x, y, x % 6 == 0 || y == TopoTecido + Espessura / 2 ? trama : tecido);
        progress.Set(0.5f);
        // o fundo do quadro, que é o chão do Avesso: o avesso do tecido, cheio de nós, com a travessa de prata embaixo
        for (int x = DentroE; x <= DentroD; x++)
        {
            int topo = ChaoAvesso + (int)Math.Round(Math.Sin(x * 0.045) * 2.0 + Math.Sin(x * 0.13 + 1.7) * 1.2);
            for (int y = topo; y <= FundoQuadro; y++)
                Por(x, y, y > FundoQuadro - 3 ? prata : rng.Next(5) == 0 ? trama : tecido);
        }
        progress.Set(0.8f);
        // as folgas entre o tecido e os postes, por onde se desce ao Avesso, com um fio de seda até o chão
        foreach (int x0 in new[] { DentroE, DentroD - 4 })
        {
            for (int x = x0; x < x0 + 5; x++)
                for (int y = TopoTecido; y < TopoTecido + Espessura; y++)
                    Limpar(x, y);
            FioAte(x0 + 2, TopoTecido - 2, 400);
        }
        // dois rasgos no tecido, na parte ainda por tecer, com as bordas desfiadas e um fio até o Ninho do Avesso
        foreach (int rx in Rasgos)
        {
            int meia = rng.Next(3, 5);
            for (int x = rx - meia - 2; x <= rx + meia + 2; x++)
                for (int y = TopoTecido; y < TopoTecido + Espessura; y++)
                {
                    int d = Math.Abs(x - rx);
                    if (d <= meia || (d <= meia + 2 && rng.Next(3) == 0)) Limpar(x, y);
                }
            for (int k = 0; k < 4; k++)
                FioAte(rx + (k < 2 ? -1 : 1) * (meia + 1 + k % 2), TopoTecido + Espessura, rng.Next(3, 10));
            FioAte(rx, TopoTecido - 2, 400);
        }
    }

    // ---------------------------------------------------------------- o mundo novo, pela metade
    static void MundoNovo(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Tecendo o mundo novo pela metade";
        var rng = WorldGen.genRand;
        ushort prata = T<TijoloDePrata>(), porcelana = T<PorcelanaDoTear>(), tecido = T<TecidoDoTear>(), trama = T<TramaCarmesim>();
        double fase = rng.Next(0, 1000);
        var topo = new int[Main.maxTilesX];

        // à esquerda, o pedaço já tecido: grama, terra e pedra por cima do tecido. Plano na chegada e no laguinho
        int lagoX = 360 + rng.Next(-20, 21);
        int altoChegada = Math.Clamp(Alto(ChegadaX, fase), 8, 20), altoLago = Math.Clamp(Alto(lagoX, fase), 9, 22);
        for (int x = DentroE + 5; x < ArenaX0; x++)
        {
            double alto = Alto(x, fase);
            foreach ((int px, int pa) in new[] { (ChegadaX, altoChegada), (lagoX, altoLago) })
            {
                int d = Math.Abs(x - px);
                if (d <= 20) alto = pa;
                else if (d <= 32) alto = pa + (alto - pa) * (d - 20) / 12.0;
            }
            // perto do fim do pedaço tecido, o morro baixa e vira fio solto
            double desfaz = x < FimTecido ? 0 : (x - FimTecido) / (double)(ArenaX0 - FimTecido);
            alto *= 1 - desfaz;
            topo[x] = TopoTecido - (int)Math.Round(alto);
            for (int y = topo[x]; y < TopoTecido; y++)
            {
                int prof = y - topo[x];
                ushort tipo = prof == 0 ? TileID.Grass : prof < 6 ? TileID.Dirt : TileID.Stone;
                if (desfaz > 0 && rng.NextDouble() < desfaz * 0.9)
                {
                    if (prof > 0 && rng.Next(3) == 0) continue;
                    tipo = rng.Next(3) == 0 ? tecido : trama;
                }
                Por(x, y, tipo);
            }
        }
        // o laguinho
        for (int dx = -13; dx <= 13; dx++)
        {
            int x = lagoX + dx, fundo = (int)Math.Round(5 * (1 - dx * dx / 169.0));
            for (int y = topo[x]; y < topo[x] + fundo; y++)
            {
                Limpar(x, y);
                Tile t = Main.tile[x, y];
                t.LiquidType = LiquidID.Water;
                t.LiquidAmount = 255;
            }
            if (fundo > 0) Por(x, topo[x] + fundo, TileID.Dirt);
        }
        // árvores (longe da chegada e do laguinho)
        for (int x = DentroE + 20; x < FimTecido - 20; x += rng.Next(8, 17))
        {
            if (Math.Abs(x - ChegadaX) < 26 || Math.Abs(x - lagoX) < 20) continue;
            try { WorldGen.GrowTree(x, topo[x]); }
            catch (Exception) { }
        }
        progress.Set(0.35f);

        // no centro, a arena da Tecelã e do Primeiro Fio: o próprio tecido, liso, com uma passadeira e postes de luz
        for (int x = ArenaX0; x <= ArenaX1; x++)
        {
            int d = Math.Abs(x - CentroDaArena.X);
            Por(x, TopoTecido, d <= 70 ? trama : (d % 8 < 2 ? porcelana : tecido));
        }
        foreach (int px in new[] { ArenaX0, ArenaX1 })
        {
            for (int y = TopoTecido - 6; y < TopoTecido; y++) Por(px, y, porcelana);
            Por(px, TopoTecido - 7, prata);
            WorldGen.PlaceTile(px, TopoTecido - 8, TileID.Torches, true, true, -1, 5);
        }
        progress.Set(0.5f);

        // à direita, o mundo novo ainda por tecer: só o contorno dos morros, em fio, com a urdidura descendo até o tecido
        int antes = -1;
        for (int x = AgulhaX + 6; x <= DentroD - 6; x++)
        {
            int y = TopoTecido - Math.Max(7, Alto(x, fase + 300));
            if (antes >= 0) y = Math.Clamp(y, antes - 1, antes + 1);
            antes = y;
            topo[x] = y;
            Por(x, y, trama);
            if (x % 7 == 0)
                for (int yy = y + 1; yy < TopoTecido; yy++)
                    if (!Main.tile[x, yy].HasTile) Por(x, yy, TileID.SilkRope);
        }
        // remendos já começados: fileiras de tecido sob o contorno, como se a lançadeira tivesse parado no meio
        for (int r = 0; r < 5; r++)
        {
            int cx = rng.Next(AgulhaX + 40, DentroD - 40), w = rng.Next(14, 31), fileiras = rng.Next(2, 6);
            for (int x = cx - w / 2; x <= cx + w / 2; x++)
                for (int k = 1; k <= fileiras; k++)
                {
                    int y = topo[x] + k * 2;
                    if (y < TopoTecido - 3 && rng.Next(6) != 0 && !Main.tile[x, y].HasTile) Por(x, y, tecido);
                }
        }
        progress.Set(0.8f);

        // a agulha de Ilvane, fincada no tecido ao lado da arena, com a linha passando pelo buraco
        int alto0 = TopoTecido - 78;
        for (int y = alto0; y < TopoTecido; y++)
        {
            int meia = y < alto0 + 2 ? 0 : 1;
            for (int dx = -meia; dx <= meia; dx++) Por(AgulhaX + dx, y, prata);
        }
        for (int y = alto0 + 5; y < alto0 + 12; y++) Limpar(AgulhaX, y);
        Por(AgulhaX, alto0 + 8, trama);
        int fimX = AgulhaX + 70;
        Linha(AgulhaX + 2, alto0 + 8, fimX, topo[fimX] - 1, 6, trama);
    }

    // ---------------------------------------------------------------- o Avesso (a forma; o bioma vem por cima)
    static void CostasDoTecido(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Virando o tecido do avesso";
        var rng = WorldGen.genRand;
        ushort tecido = T<TecidoDoTear>(), trama = T<TramaCarmesim>();
        Rectangle a = Avesso, n = Ninho;
        bool ForaDoNinho(int x, int folga) => x < n.Left - folga || x > n.Right + folga;

        // colunas de fio torcido do teto ao chão, mais largas nas pontas
        var colunas = new List<int>();
        for (int x = a.Left + 70 + rng.Next(30); x < a.Right - 60; x += rng.Next(120, 171))
        {
            if (!ForaDoNinho(x, 30)) continue;
            colunas.Add(x);
            int larg = rng.Next(3, 6);
            double fase = rng.NextDouble() * 10;
            for (int y = a.Top; y <= ChaoAvesso + 3; y++)
            {
                double meio = x + Math.Sin(y * 0.06 + fase) * 4;
                double l = larg + Math.Sin(y * 0.11 + fase * 2) * 1.5;
                if (y < a.Top + 18) l += (a.Top + 18 - y) * 0.5;
                if (y > ChaoAvesso - 14) l += (y - ChaoAvesso + 14) * 0.6;
                for (int xx = (int)(meio - l); xx <= (int)(meio + l); xx++)
                    Por(xx, y, (xx + y) % 5 == 0 ? trama : tecido);
            }
        }
        progress.Set(0.3f);

        // a trama que passa por trás de um ponto a outro: fios esticados entre as colunas (dá para andar por cima)
        var pontos = new List<int> { a.Left };
        pontos.AddRange(colunas);
        pontos.Add(a.Right - 1);
        for (int i = 0; i + 1 < pontos.Count; i++)
        {
            if (pontos[i] < n.Right && pontos[i + 1] > n.Left) continue;   // nada atravessa o Ninho
            int vezes = i == 0 || i + 2 == pontos.Count ? 1 : 2;
            for (int k = 0; k < vezes; k++)
            {
                int y = rng.Next(a.Top + 40, ChaoAvesso - 30);
                Linha(pontos[i] + 4, y, pontos[i + 1] - 4, y + rng.Next(-20, 21), rng.Next(4, 15), trama);
            }
        }
        progress.Set(0.5f);

        // luz: tochas roxas nas faces das colunas, para o Avesso não ficar no breu
        foreach (int cx in colunas)
            for (int y = a.Top + 30; y < ChaoAvesso - 10; y += 34)
                for (int x = cx - 16; x < cx; x++)
                    if (Solido(x + 1, y) && !Main.tile[x, y].HasTile)
                    {
                        WorldGen.PlaceTile(x, y, TileID.Torches, true, true, -1, 4);
                        break;
                    }

        // fiapos pendurados do avesso do tecido (curtos em cima do Ninho, para não atrapalhar a luta)
        for (int x = a.Left + 6; x < a.Right - 6; x += rng.Next(3, 9))
        {
            int comp = rng.Next(100) < 12 ? rng.Next(40, 111) : rng.Next(4, 31);
            if (!ForaDoNinho(x, 10)) comp = Math.Min(comp, 22);
            FioAte(x, a.Top, comp);
        }
        progress.Set(0.75f);

        // montinhos de nós no chão
        for (int i = 0; i < 45; i++)
        {
            int x = rng.Next(a.Left + 10, a.Right - 10);
            if (!ForaDoNinho(x, 8)) continue;
            int r = rng.Next(3, 8), chao = ChaoEm(x, ChaoAvesso - 12, FundoQuadro);
            if (chao < 0) continue;
            for (int dx = -r; dx <= r; dx++)
            {
                int h = (int)Math.Round(Math.Sqrt(r * r - dx * dx) * 0.6);
                int c = ChaoEm(x + dx, ChaoAvesso - 12, FundoQuadro);
                if (c < 0) continue;
                for (int dy = 1; dy <= h; dy++)
                    if (!Main.tile[x + dx, c - dy].HasTile) Por(x + dx, c - dy, rng.Next(4) == 0 ? trama : tecido);
            }
        }
    }

    // ---------------------------------------------------------------- o Ninho do Avesso (arena da Fênix Desfiada)
    static void NinhoDoAvesso(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Juntando as cinzas do Ninho do Avesso";
        var rng = WorldGen.genRand;
        ushort trama = T<TramaCarmesim>();
        Rectangle n = Ninho;
        int cx = n.Center.X, meia = n.Width / 2;
        // a cova: o chão do Avesso afunda em tigela, forrada de cinza (o primeiro mundo foi queimado)
        for (int x = n.Left; x <= n.Right; x++)
        {
            double t = (x - cx) / (double)meia;
            int fundo = ChaoAvesso + (int)Math.Round(10 * (1 - t * t));
            for (int y = ChaoAvesso - 8; y < fundo; y++)
            {
                Limpar(x, y);
                Main.tile[x, y].WallType = 0;
            }
            for (int y = fundo; y < fundo + 3 && y < FundoQuadro - 2; y++) Por(x, y, TileID.Ash);
        }
        // a borda do ninho: fios queimados trançados, subindo das beiras da cova e inclinados para fora
        foreach (int lado in new[] { -1, 1 })
            for (int g = 0; g < 6; g++)
            {
                double px = cx + lado * (meia - rng.Next(0, 22)), py = ChaoAvesso + 1;
                double ang = -Math.PI / 2 + lado * (0.45 + rng.NextDouble() * 0.6);
                int comp = rng.Next(10, 23);
                for (int s = 0; s < comp; s++)
                {
                    int x = (int)Math.Round(px), y = (int)Math.Round(py);
                    Por(x, y, s % 4 == 0 ? TileID.Ash : trama);
                    Por(x, y + 1, TileID.Ash);
                    px += Math.Cos(ang);
                    py += Math.Sin(ang);
                    ang += lado * 0.04;
                }
            }
        // os fios que descem pelos rasgos do tecido vão até o fundo da cova
        foreach (int rx in Rasgos)
            if (rx >= n.Left && rx <= n.Right) FioAte(rx, ChaoAvesso - 9, 40);
    }

    // ---------------------------------------------------------------- as ilhas do alto
    static void Ilhas(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Costurando as ilhas do Tear";
        var rng = WorldGen.genRand;
        var faixas = new List<Ilha>[Faixas.Length];
        var central = new Ilha(Main.maxTilesX / 2, Faixas[1] + 4, 50, 16);
        var oficina = new Ilha(OficinaX, Faixas[1] + 6, 62, 15);
        TearVazioGenSystem.CriarIlha(central, true);
        TearVazioGenSystem.CriarIlha(oficina, true);
        for (int f = 0; f < Faixas.Length; f++)
        {
            var linha = new List<Ilha>();
            if (f == 1) { linha.Add(central); linha.Add(oficina); }
            for (int x = 190 + rng.Next(0, 40); x < 1230; x += rng.Next(95, 136))
            {
                if (f == 1 && (Math.Abs(x - central.X) < 100 || Math.Abs(x - oficina.X) < 112)) continue;
                if (f == 2 && Math.Abs(x - CentroDaArena.X) < 130) continue;   // céu limpo por cima da arena
                var il = new Ilha(x, Faixas[f] + rng.Next(-16, 17), rng.Next(14, 31), rng.Next(8, 15));
                TearVazioGenSystem.CriarIlha(il, false);
                linha.Add(il);
            }
            linha.Sort((p, q) => p.X.CompareTo(q.X));
            for (int i = 0; i + 1 < linha.Count; i++)
                TearVazioGenSystem.Ponte(linha[i], linha[i + 1]);
            faixas[f] = linha;
            progress.Set((f + 1) / 6f);
        }

        TearVazioGenSystem.Tribunal(central);
        try { Oficina(oficina); }
        catch (Exception e) { Ruptura.Instance.Logger.Warn("Oficina dos Fiandeiros: " + e.Message); }

        // fios de seda que atravessam as ilhas e descem até o que houver embaixo (outra ilha, uma ponte ou o Bastidor)
        for (int f = 0; f < faixas.Length; f++)
            foreach (Ilha il in faixas[f])
            {
                if (il.X == central.X || il.X == oficina.X) continue;
                int lado = rng.NextBool() ? 1 : -1;
                if (!FioDeSubida(il, lado)) FioDeSubida(il, -lado);
            }
        progress.Set(0.6f);

        // fiapos soltos no vazio (nenhum logo acima da arena)
        int tecido = T<TecidoDoTear>(), trama = T<TramaCarmesim>();
        for (int i = 0; i < 110; i++)
        {
            int x = rng.Next(60, Main.maxTilesX - 60), y = rng.Next(60, TopoTecido - 60);
            if (Math.Abs(x - CentroDaArena.X) < 140 && y > Faixas[2] + 30) continue;
            if (Tem(x, y) || Tem(x, y - 3) || Tem(x, y + 3)) continue;
            int comp = rng.Next(2, 5);
            for (int dx = 0; dx < comp; dx++) Por(x + dx, y, (ushort)(rng.NextBool(3) ? trama : tecido));
            int fio = rng.Next(2, 7);
            for (int j = 1; j <= fio; j++)
                if (!Tem(x + comp / 2, y + j)) Por(x + comp / 2, y + j, TileID.SilkRope);
        }

        ilhasComBau.Clear();
        foreach (List<Ilha> l in faixas)
            foreach (Ilha il in l)
                if (il.X != central.X && il.X != oficina.X) ilhasComBau.Add(il);
        int total = 0;
        foreach (List<Ilha> l in faixas) total += l.Count;
        Ruptura.Instance.Logger.Info($"Tear (dimensão): {total} ilhas");
    }

    static readonly List<Ilha> ilhasComBau = new();

    // um poço de 2 blocos atravessa a ilha e o fio desce por ele: subindo, sai-se em cima da ilha
    static bool FioDeSubida(Ilha il, int lado)
    {
        int x = il.X + lado * Math.Max(4, il.A * 2 / 3);
        int topo = -1;
        for (int y = il.Y - 10; y < il.Y + il.B + 4; y++)
            if (Solido(x, y) && Solido(x + 1, y)) { topo = y; break; }
        if (topo < 0) return false;
        int fundo = topo;
        while (fundo < topo + 40 && (Solido(x, fundo) || Solido(x + 1, fundo))) fundo++;
        int chao = -1;
        for (int y = fundo + 1; y < TopoTecido + 2; y++)
            if (Solido(x, y) || Solido(x + 1, y)) { chao = y; break; }
        if (chao < 0) return false;
        for (int y = topo; y < fundo; y++) { Limpar(x, y); Limpar(x + 1, y); }
        for (int y = topo - 1; y < chao; y++)
            if (!Main.tile[x, y].HasTile) Por(x, y, TileID.SilkRope);
        return true;
    }

    // a Oficina dos Fiandeiros, arena dos dois: um galpão de colunas aberto dos dois lados, com teares encostados nas
    // colunas, fios pendurados do teto (dá para subir neles durante a luta) e o baú da oficina no meio
    static void Oficina(Ilha il)
    {
        var rng = WorldGen.genRand;
        ushort prata = T<TijoloDePrata>(), porcelana = T<PorcelanaDoTear>(), trama = T<TramaCarmesim>();
        int cx = il.X, piso = il.Y;
        const int meia = 50, alto = 24;
        for (int x = cx - il.A + 5; x <= cx + il.A - 5; x++)
        {
            for (int y = piso - alto - 12; y < piso; y++) Limpar(x, y);
            Por(x, piso, Math.Abs(x - cx) <= 34 ? trama : prata);
            Por(x, piso + 1, prata);
        }
        for (int x = cx - meia; x <= cx + meia; x++)
            for (int y = piso - alto + 1; y < piso; y++)
                Main.tile[x, y].WallType = WallID.MarbleBlock;
        foreach (int dx in new[] { -meia, -26, 26, meia })
            for (int y = piso - alto + 1; y < piso; y++)
                Por(cx + dx, y, porcelana);
        for (int x = cx - meia - 2; x <= cx + meia + 2; x++)
        {
            Por(x, piso - alto, prata);
            Por(x, piso - alto - 1, porcelana);
        }
        for (int r = 1; r <= 8; r++)
        {
            int e = cx - meia - 2 + r * 5, d = cx + meia + 2 - r * 5;
            for (int x = e; x <= d; x++)
                Por(x, piso - alto - 1 - r, r == 8 || x == e || x == d ? prata : porcelana);
        }
        for (int x = cx - meia + 3; x <= cx + meia - 3; x += rng.Next(5, 10))
        {
            if (Math.Abs(x - cx) < 3 || Math.Abs(Math.Abs(x - cx) - 26) < 2) continue;
            int comp = rng.Next(3, alto - 6);
            for (int y = piso - alto + 1; y < piso - alto + 1 + comp; y++)
                if (!Main.tile[x, y].HasTile) Por(x, y, TileID.SilkRope);
        }
        foreach (int dx in new[] { -meia + 4, -30, 30, meia - 4 })
            WorldGen.PlaceTile(cx + dx, piso - 1, TileID.Loom, true, false, -1, 0);
        foreach (int dx in new[] { -meia + 1, -25, 25, meia - 1 })
            WorldGen.PlaceTile(cx + dx, piso - 8, TileID.Torches, true, true, -1, 4);
        var saque = SaqueDoTear();
        saque.Insert(0, (ModContent.ItemType<FusoGemeo>(), 1, 1));
        Bau(cx - 1, piso - 1, 13, saque, 7);
    }

    // ---------------------------------------------------------------- chegada e baús
    static void Chegada(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Abrindo a Fenda de volta";
        int chao = ChaoEm(ChegadaX, TopoPoste, TopoTecido + 1);
        if (chao < 0) chao = TopoTecido;
        int pedra = T<PedraDoTear>();
        FendaBase.Colocar(ModContent.TileType<FendaDoTear>(), ChegadaX + 8, chao - FendaBase.Altura, pedra);
        Main.spawnTileX = ChegadaX;
        Main.spawnTileY = chao - 1;
    }

    static List<(int, int, int)> SaqueDoTear()
    {
        var rng = WorldGen.genRand;
        var l = new List<(int, int, int)>();
        var opcoes = new List<int>();
        foreach (ItemGerado it in Registro.Itens)
            if (it.D.Origem == Origem.TearVazio && it.D.Nivel < 2 && (it.D.Tipo == Tipo.Arma || it.D.Tipo == Tipo.Acessorio))
                opcoes.Add(it.Type);
        l.Add(opcoes.Count > 0 ? (opcoes[rng.Next(opcoes.Count)], 1, 1) : (ItemID.LunarBar, 5, 10));
        int minerio = Registro.ItemDaOrigem(Origem.TearVazio, Tipo.Minerio);
        int material = Registro.ItemDaOrigem(Origem.TearVazio, Tipo.Material);
        if (minerio > 0) l.Add((minerio, 12, 30));
        if (material > 0) l.Add((material, 4, 10));
        l.Add((ItemID.LunarOre, 10, 25));
        l.Add((ItemID.SuperHealingPotion, 2, 5));
        l.Add((ItemID.FragmentSolar, 3, 8));
        l.Add((ItemID.FragmentVortex, 3, 8));
        l.Add((ItemID.FragmentNebula, 3, 8));
        l.Add((ItemID.FragmentStardust, 3, 8));
        l.Add((ItemID.Silk, 10, 25));
        l.Add((ItemID.PlatinumCoin, 1, 2));
        return l;
    }

    static void Tesouros(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Escondendo os baús do Tear";
        var rng = WorldGen.genRand;
        Rectangle a = Avesso, n = Ninho;
        // no chão do Avesso
        for (int tent = 0, feitos = 0; tent < 300 && feitos < 8; tent++)
        {
            int x = rng.Next(a.Left + 8, a.Right - 8);
            if (x > n.Left - 6 && x < n.Right + 6) continue;
            int chao = ChaoEm(x, a.Top + 40, FundoQuadro);
            if (chao < 0 || chao < ChaoAvesso - 14) continue;
            if (Bau(x, chao - 1, 13, SaqueDoTear(), 6)) feitos++;
        }
        // em cima de algumas ilhas
        for (int i = ilhasComBau.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (ilhasComBau[i], ilhasComBau[j]) = (ilhasComBau[j], ilhasComBau[i]);
        }
        int postos = 0;
        foreach (Ilha il in ilhasComBau)
        {
            if (postos >= 6) break;
            int s = ChaoEm(il.X, il.Y - 10, il.Y + il.B);
            if (s > 0 && Bau(il.X, s - 1, 13, SaqueDoTear(), 6)) postos++;
        }
        ilhasComBau.Clear();
    }

    // o progresso vale dos dois lados da Fenda
    public override void SaveCarriedData(TagCompound tag)
    {
        tag["derrotados"] = new List<string>(RupturaWorldSystem.Derrotados);
        tag["hardMode"] = Main.hardMode;
        tag["mechAny"] = NPC.downedMechBossAny;
        tag["plantera"] = NPC.downedPlantBoss;
        tag["golem"] = NPC.downedGolemBoss;
        tag["moonlord"] = NPC.downedMoonlord;
        tag["modo"] = RupturaWorldSystem.ModoDificuldade;
    }

    public override void LoadCarriedData(TagCompound tag)
    {
        if (tag.ContainsKey("derrotados"))
            foreach (string c in tag.GetList<string>("derrotados")) RupturaWorldSystem.Derrotados.Add(c);
        Main.hardMode |= tag.GetBool("hardMode");
        NPC.downedMechBossAny |= tag.GetBool("mechAny");
        NPC.downedPlantBoss |= tag.GetBool("plantera");
        NPC.downedGolemBoss |= tag.GetBool("golem");
        NPC.downedMoonlord |= tag.GetBool("moonlord");
        if (tag.ContainsKey("modo")) RupturaWorldSystem.ModoDificuldade = tag.GetInt("modo");
    }

    public override void Update()
    {
        Main.dayTime = false;
        Main.time = 16200.0;
    }

    public override void PostWorldReady() => Main.NewText(Boasvindas.Value, 200, 160, 255);
}
