using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace Ruptura.Common.Historia;

// O encaixe das obras no terreno. Uma obra abre um retângulo no mundo; sem cuidado sobra morro cortado a prumo,
// parede de fundo sem morro na frente, copa de árvore no ar e degrau na beirada. Aqui o terreno dos dois lados é
// refeito numa rampa longa (quanto maior o desnível, mais comprida), com a superfície do próprio bioma por cima,
// e o lugar da obra só é aceito se o céu estiver aberto em cima e dos lados.
public static partial class EstruturasHistoria
{
    static bool Arvore(ushort t) => t == TileID.Trees || t == TileID.PalmTree || t == TileID.VanityTreeSakura || t == TileID.VanityTreeYellowWillow
        || t == TileID.Sunflower || t == TileID.Cactus;

    static bool Natural(ushort t) => t == TileID.Dirt || t == TileID.Grass || t == TileID.Stone || t == TileID.Sand || t == TileID.SnowBlock || t == TileID.IceBlock
        || t == TileID.Mud || t == TileID.JungleGrass || t == TileID.CorruptGrass || t == TileID.CrimsonGrass || t == TileID.Ebonstone || t == TileID.Crimstone
        || t == TileID.HardenedSand || t == TileID.Sandstone || t == TileID.ClayBlock || t == TileID.Ebonsand || t == TileID.Crimsand;

    // o que a rampa pode tirar do caminho: o terreno natural e o que nasce dentro dele
    static bool Terreno(ushort t) => Natural(t) || t == TileID.Silt || t == TileID.Slush || t == TileID.Copper || t == TileID.Tin || t == TileID.Iron
        || t == TileID.Lead || t == TileID.Silver || t == TileID.Tungsten || t == TileID.Gold || t == TileID.Platinum || t == TileID.Marble || t == TileID.Granite
        || t == TileID.BreakableIce || t == TileID.CorruptIce || t == TileID.FleshIce;

    static bool ParedeNatural(ushort w) => w == WallID.DirtUnsafe || w == WallID.SnowWallUnsafe || w == WallID.IceUnsafe || w == WallID.GrassUnsafe
        || w == WallID.FlowerUnsafe || w == WallID.JungleUnsafe || w == WallID.MudUnsafe || w == WallID.EbonstoneUnsafe || w == WallID.CrimstoneUnsafe
        || w == WallID.CorruptGrassUnsafe || w == WallID.CrimsonGrassUnsafe || w == WallID.HardenedSand || w == WallID.Sandstone
        || (w >= WallID.DirtUnsafe1 && w <= WallID.DirtUnsafe4) || (w >= WallID.RocksUnsafe1 && w <= WallID.RocksUnsafe4)
        || (w >= WallID.CorruptionUnsafe1 && w <= WallID.CorruptionUnsafe4) || (w >= WallID.CrimsonUnsafe1 && w <= WallID.CrimsonUnsafe4)
        || (w >= WallID.JungleUnsafe1 && w <= WallID.JungleUnsafe4) || (w >= WallID.CaveUnsafe && w <= WallID.Cave6Unsafe)
        || w == WallID.Cave7Unsafe || w == WallID.Cave8Unsafe;

    static bool Grama(ushort t) => t == TileID.Grass || t == TileID.CorruptGrass || t == TileID.CrimsonGrass || t == TileID.JungleGrass;
    static ushort Miolo(ushort topo) => topo == TileID.JungleGrass ? TileID.Mud : Grama(topo) ? TileID.Dirt : topo;

    // primeira linha de terreno vista do céu: morro e beiral contam; nuvem, folha e pedaço solto não
    static int Horizonte(int x)
    {
        if (x < 20 || x >= Main.maxTilesX - 20) return -1;
        int ate = (int)Main.worldSurface + 50;
        for (int y = (int)(Main.worldSurface * 0.35); y < ate; y++)
        {
            Tile t = Main.tile[x, y];
            if (!t.HasTile || !Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]) continue;
            if (t.TileType == TileID.Cloud || t.TileType == TileID.RainCloud || t.TileType == TileID.LeafBlock || t.TileType == TileID.LivingWood) continue;
            int s = 0;
            for (int k = 1; k <= 4; k++) if (Solido(x, y + k)) s++;
            if (s >= 3) return y;
        }
        return -1;
    }

    // tira uma árvore (ou um enfeite de várias peças) inteira, a partir de qualquer pedaço dela
    static readonly Stack<(int x, int y)> pilha = new();

    static void RemoverConjunto(int x, int y, int maxPecas, int raio)
    {
        if (!Ok(x, y) || !Main.tile[x, y].HasTile) return;
        ushort tipo = Main.tile[x, y].TileType;
        pilha.Clear();
        pilha.Push((x, y));
        int n = 0;
        while (pilha.Count > 0 && n < maxPecas)
        {
            var (px, py) = pilha.Pop();
            if (!Ok(px, py) || Math.Abs(px - x) > raio) continue;
            Tile t = Main.tile[px, py];
            if (!t.HasTile || t.TileType != tipo) continue;
            t.ClearTile();
            n++;
            pilha.Push((px - 1, py)); pilha.Push((px + 1, py)); pilha.Push((px, py - 1)); pilha.Push((px, py + 1));
        }
        pilha.Clear();
    }

    // tira as árvores cortadas pela beirada da obra, inteiras (para não sobrar copa nem toco no ar)
    static void Podar(int x0, int x1, int yDe, int yAte)
    {
        for (int lado = 0; lado < 2; lado++)
            for (int k = 0; k <= 4; k++)
            {
                int x = lado == 0 ? x0 - k : x1 + k;
                for (int y = yDe; y <= yAte; y++)
                    if (Ok(x, y) && Main.tile[x, y].HasTile && Arvore(Main.tile[x, y].TileType)) RemoverConjunto(x, y, 260, 3);
            }
    }

    // tira inteira toda árvore que tenha um pedaço dentro do retângulo (a obra cortou o tronco: não fica copa nem toco)
    static void PodarDentro(int x0, int x1, int yDe, int yAte)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = yDe; y <= yAte; y++)
                if (Ok(x, y) && Main.tile[x, y].HasTile && Arvore(Main.tile[x, y].TileType)) RemoverConjunto(x, y, 260, 3);
    }

    // uma célula acima da linha nova do chão: sai o terreno, a planta, a árvore e a parede natural; obra de tijolo ou madeira fica
    static void LimparCelula(int x, int y)
    {
        if (!Ok(x, y)) return;
        Tile c = Main.tile[x, y];
        if (c.HasTile)
        {
            ushort tt = c.TileType;
            if (Protegido(tt)) return;
            if (Arvore(tt)) RemoverConjunto(x, y, 260, 3);
            else if (!Main.tileSolid[tt] || Main.tileSolidTop[tt])
            {
                if (Main.tileFrameImportant[tt]) RemoverConjunto(x, y, 24, 3); else c.ClearTile();
            }
            else if (Terreno(tt)) c.ClearTile();
        }
        if (ParedeNatural(c.WallType)) c.WallType = 0;
    }

    // a rampa pode passar por esta coluna? Água, obra de outro (tijolo, madeira, bloco de mod) e coisa protegida param a rampa antes
    static bool ColunaLivre(int x, int yDe, int yAte)
    {
        foreach (Rectangle o in ocupados)
            if (x >= o.X && x < o.Right && yAte >= o.Y && yDe < o.Bottom) return false;
        for (int y = yDe; y <= yAte; y++)
        {
            if (!Ok(x, y)) return false;
            Tile t = Main.tile[x, y];
            if (t.LiquidAmount > 0) return false;
            if (!t.HasTile) continue;
            ushort tt = t.TileType;
            if (Protegido(tt)) return false;
            if (Main.tileSolid[tt] && !Terreno(tt)) return false;
        }
        return true;
    }

    static int Ancora(int[] hs, int n, int livre)
    {
        int a = hs[Math.Min(n + 1, livre)], b = hs[Math.Min(n + 2, livre)], c = hs[Math.Min(n + 3, livre)];
        return Math.Max(Math.Min(a, b), Math.Min(Math.Max(a, b), c));    // mediana: um buraco ou um toco sozinho não puxa a rampa
    }

    // chamada por cada obra depois de pronta: x0 e x1 são as beiradas dela e "chao" a linha do piso nas beiradas
    static void Suavizar(int x0, int x1, int chao)
    {
        // em cima da obra não fica parede de morro nem resto de árvore
        for (int x = x0; x <= x1; x++)
            for (int y = chao - 70; y < chao; y++)
            {
                if (!Ok(x, y)) continue;
                Tile c = Main.tile[x, y];
                if (c.HasTile && Arvore(c.TileType)) RemoverConjunto(x, y, 260, 3);
                if (ParedeNatural(c.WallType) && !(c.HasTile && Main.tileSolid[c.TileType])) c.WallType = 0;
            }
        Rampa(x0, -1, chao);
        Rampa(x1, 1, chao);
    }

    const int RampaMax = 30;

    static void Rampa(int borda, int dir, int chao)
    {
        // até onde dá para ir
        var hs = new int[RampaMax + 5];
        int livre = 0;
        for (int k = 1; k < hs.Length; k++)
        {
            int x = borda + dir * k;
            int h = Horizonte(x);
            if (h < 0 || !ColunaLivre(x, Math.Min(h, chao) - 12, Math.Max(h, chao) + 1)) break;
            hs[k] = h;
            livre = k;
        }
        if (livre < 5) return;
        // comprimento: dois passos de chão para cada bloco de desnível, entre 10 e 30
        int n = Math.Min(10, livre - 1);
        for (int tent = 0; tent < 4; tent++)
        {
            int precisa = Math.Clamp(8 + 2 * Math.Abs(Ancora(hs, n, livre) - chao), 10, RampaMax);
            int novo = Math.Min(precisa, livre - 1);
            if (novo <= n) break;
            n = novo;
        }
        int longe = Ancora(hs, n, livre);
        ushort tipoLonge = Main.tile[borda + dir * (n + 1), hs[n + 1]].TileType;
        if (!Natural(tipoLonge)) tipoLonge = TileID.Dirt;
        ushort grama = 0;
        var linha = new int[n + 2];
        linha[0] = chao;
        for (int k = 1; k <= n; k++)
        {
            int x = borda + dir * k, h = hs[k];
            double t = k / (double)(n + 1);
            int a = chao + (int)Math.Round((longe - chao) * t * t * (3 - 2 * t));
            linha[k] = a;
            ushort tipo = Main.tile[x, h].TileType;
            if (!Natural(tipo)) tipo = tipoLonge;
            ushort miolo = Miolo(tipo);
            if (Grama(tipo)) grama = tipo;
            // 1) sai tudo o que passa da linha nova: morro, beiral, planta, árvore, parede de fundo
            for (int y = Math.Min(h, a) - 45; y < a; y++) LimparCelula(x, y);
            // 2) entra terreno do lugar por baixo da linha, até encostar no que já existia
            int fundo = -1;
            for (int y = a; y <= a + 40; y++) if (Solido(x, y)) { fundo = y; break; }
            if (fundo > a)
            {
                Tile velho = Main.tile[x, fundo];
                if (Grama(velho.TileType)) velho.TileType = Miolo(velho.TileType);
                for (int y = a; y < fundo; y++)
                {
                    Tile c = Main.tile[x, y];
                    c.ResetToType(y == a ? tipo : miolo);
                    c.LiquidAmount = 0;
                }
            }
            else if (fundo == a)
            {
                Tile c = Main.tile[x, a];
                if (c.TileType == miolo && miolo != tipo) c.TileType = tipo;     // a grama volta para o topo novo
                c.Slope = SlopeType.Solid;
                c.IsHalfBlock = false;
            }
            topos.Remove(x);
        }
        linha[n + 1] = hs[n + 1];
        // 3) terra que ficou à mostra no degrau vira grama, como no resto do bioma
        if (grama != 0)
            for (int k = 1; k <= n; k++)
            {
                int x = borda + dir * k;
                for (int y = linha[k]; y <= linha[k] + 3; y++)
                {
                    if (!Ok(x, y)) continue;
                    Tile c = Main.tile[x, y];
                    if (!c.HasTile || c.TileType != Miolo(grama)) continue;
                    bool exposta = false;
                    for (int dx = -1; dx <= 1 && !exposta; dx++)
                        for (int dy = -1; dy <= 1 && !exposta; dy++)
                            if ((dx != 0 || dy != 0) && !Solido(x + dx, y + dy)) exposta = true;
                    if (exposta) c.TileType = grama;
                }
            }
        // 4) degraus de um bloco viram rampa, como o jogo faz no resto do mundo
        for (int k = 1; k <= n; k++)
        {
            int x = borda + dir * k, y = linha[k];
            if (!Solido(x, y) || !Solido(x, y + 1) || Main.tile[x, y - 1].HasTile) continue;
            Tile t = Main.tile[x, y];
            if (!Terreno(t.TileType)) continue;
            bool e = Solido(x - 1, y), d = Solido(x + 1, y);
            if (!e && d) t.Slope = SlopeType.SlopeDownRight;          // ◢
            else if (e && !d) t.Slope = SlopeType.SlopeDownLeft;      // ◣
            else if (!e && !d) t.IsHalfBlock = true;
        }
    }

    // céu aberto: a linha do horizonte fica perto do nível da obra em toda a largura e nas margens
    static bool CeuAberto(int cx, int largura, int nivel, int folgaObra, int folgaMargem)
    {
        int meia = largura / 2;
        for (int dx = -meia - 12; dx <= meia + 12; dx++)
        {
            int h = Horizonte(cx + dx);
            if (h < 0) return false;
            int folga = Math.Abs(dx) <= meia ? folgaObra : folgaMargem;
            if (Math.Abs(h - nivel) > folga) return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ teste: uma obra onde o jogador está
    static int sitioForcado = -1;

    public static string ConstruirAqui(string nome, int x)
    {
        ocupados.Clear();
        topos.Clear();
        sitioForcado = x;
        try
        {
            bool ok = nome switch
            {
                "cabana" => CabanaDaGeada(),
                "santuario" => SantuarioDoTear(),
                "cemiterio" => CemiterioDosTeceloes(),
                "agulha" => AgulhaCaida(),
                "altar" => AltarDoLimiar(),
                "torre" => TorreDoDeserto(),
                "consumida" => TorreConsumida(),
                "arvore" => CasaNaArvore(),
                _ => false,
            };
            if (ok) WorldGen.RangeFrame(Math.Max(2, x - 90), Math.Max(2, TopoRealCalc(x) - 90), Math.Min(Main.maxTilesX - 3, x + 90), Math.Min(Main.maxTilesY - 3, TopoRealCalc(x) + 60));
            return ok ? "feita" : "não deu (nome errado ou sem chão aqui)";
        }
        finally
        {
            sitioForcado = -1;
            ocupados.Clear();
            topos.Clear();
        }
    }
}
