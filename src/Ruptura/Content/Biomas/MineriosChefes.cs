using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Historia;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Utilities;

namespace Ruptura.Content.Biomas;

// Minérios de chefe. Cada chefe com minério no catálogo ganha um veio próprio: o bloco fica nas cavernas do mundo
// principal e só aparece quando o chefe cai pela primeira vez (como os minérios do hardmode ao quebrar um altar).
// Um bloco por linha desta tabela (instâncias de MinerioChefe), folhas em Content/Biomas/Blocos (tools/minerios_chefes.py).
public sealed class DefVeio
{
    public readonly string Nome;       // nome do bloco e da textura
    public readonly Origem Origem;
    public readonly int Picareta;      // poder mínimo de picareta
    public readonly string Chefe;      // classe do chefe que libera o veio; null = o veio vem de um bioma ou dimensão
    public readonly float De, Ate;     // faixa de profundidade: 0 = logo abaixo da superfície, 1 = logo acima do submundo
    public readonly int Veios;         // veios num mundo pequeno (cresce com o tamanho do mundo)
    public readonly int Tam;           // passos de cada veio
    public readonly Color Mapa;
    public readonly int Poeira;
    public readonly Vector3 Luz;

    public DefVeio(string nome, Origem origem, int picareta, string chefe, float de, float ate, int veios, int tam, Color mapa, int poeira, Vector3 luz = default)
    {
        Nome = nome; Origem = origem; Picareta = picareta; Chefe = chefe; De = de; Ate = ate; Veios = veios; Tam = tam;
        Mapa = mapa; Poeira = poeira; Luz = luz;
    }
}

public static class MineriosChefes
{
    public static readonly DefVeio[] Todos =
    {
        // pré-hardmode
        new("MinerioSucata", Origem.Ferromandibula, 35, "Ferromandibula", 0.00f, 0.45f, 130, 7, new Color(200, 122, 58), DustID.Iron),
        new("MinerioCristalCantante", Origem.CoroDeQuartzo, 50, "CoroDeQuartzo", 0.10f, 0.60f, 120, 7, new Color(240, 160, 230), DustID.PinkCrystalShard, new Vector3(0.22f, 0.10f, 0.22f)),
        new("MinerioPerolaParada", Origem.MaeDasMaresParadas, 55, "MaeDasMares", 0.10f, 0.60f, 120, 7, new Color(170, 215, 220), DustID.Ice),
        new("MinerioPrataOnirica", Origem.SonhoAfogado, 55, null, 0f, 0f, 0, 7, new Color(150, 165, 240), DustID.BlueTorch, new Vector3(0.10f, 0.12f, 0.24f)),
        new("MinerioBronzeAfogado", Origem.SineiroAfogado, 65, "SineiroAfogado", 0.20f, 0.75f, 110, 8, new Color(200, 152, 74), DustID.Copper),
        new("MinerioLimiar", Origem.CavaleiroDoLimiar, 70, "CavaleiroDoLimiar", 0.25f, 0.80f, 110, 8, new Color(212, 188, 100), DustID.Gold),
        // hardmode
        new("MinerioCarvaoHidra", Origem.HidraDeFuligem, 100, "HidraDeFuligem", 0.50f, 1.00f, 100, 8, new Color(255, 122, 26), DustID.Torch, new Vector3(0.30f, 0.12f, 0.03f)),
        new("MinerioFerroCego", Origem.FerreiroCego, 150, "FerreiroCego", 0.45f, 1.00f, 95, 8, new Color(142, 168, 196), DustID.Lead),
        new("MinerioMicelio", Origem.RainhaMicelia, 200, "RainhaMicelia", 0.20f, 0.85f, 90, 9, new Color(124, 164, 255), DustID.GlowingMushroom, new Vector3(0.08f, 0.14f, 0.34f)),
        new("MinerioCeuTrincado", Origem.ArautoDaCicatriz, 200, "ArautoDaCicatriz", 0.00f, 0.50f, 90, 9, new Color(255, 224, 96), DustID.YellowTorch, new Vector3(0.30f, 0.26f, 0.08f)),
        new("MinerioHeliolita", Origem.EclipseVivo, 200, "EclipseVivo", 0.30f, 0.95f, 90, 9, new Color(240, 124, 16), DustID.Torch, new Vector3(0.28f, 0.14f, 0.02f)),
        new("MinerioRochaRunica", Origem.ColossoPetrificado, 205, "ColossoPetrificado", 0.40f, 1.00f, 85, 9, new Color(216, 172, 68), DustID.Stone, new Vector3(0.16f, 0.12f, 0.03f)),
        new("MinerioLataoPrimevo", Origem.EngrenagemPrimeva, 215, "EngrenagemPrimeva", 0.50f, 1.00f, 85, 9, new Color(212, 176, 64), DustID.Gold),
        // depois do Senhor da Lua
        new("MinerioPrataDeFuso", Origem.Fiandeiros, 225, "Fiandeiros", 0.30f, 1.00f, 80, 10, new Color(208, 214, 226), DustID.Silver),
        new("MinerioFioDoVeu", Origem.TearVazio, 225, null, 0f, 0f, 0, 10, new Color(160, 124, 240), DustID.PurpleTorch, new Vector3(0.20f, 0.12f, 0.34f)),
        new("MinerioPorcelana", Origem.TeceloaSemRosto, 230, "TeceloaSemRosto", 0.30f, 1.00f, 80, 10, new Color(244, 240, 228), DustID.Platinum),
        new("MinerioFioCriacao", Origem.PrimeiroFio, 240, "PrimeiroFio", 0.50f, 1.00f, 70, 10, new Color(255, 244, 192), DustID.WhiteTorch, new Vector3(0.36f, 0.34f, 0.26f)),
    };

    public static void Carregar(Mod mod)
    {
        foreach (DefVeio d in Todos)
            mod.AddContent(new MinerioChefe(d));
        mod.Logger.Info($"Minérios de chefe: {Todos.Length}");
    }

    public static DefVeio Def(Origem o)
    {
        foreach (DefVeio d in Todos)
            if (d.Origem == o) return d;
        return null;
    }

    public static int Tile(DefVeio d) => d != null && ModContent.TryFind<ModTile>("Ruptura", d.Nome, out var t) ? t.Type : -1;
    public static int Tile(Origem o) => Tile(Def(o));

    // nome do minério (item do catálogo) para as mensagens
    public static string ChaveDoNome(Origem o)
    {
        int item = Registro.ItemDaOrigem(o, Tipo.Minerio);
        ModItem mi = item > 0 ? ModContent.GetModItem(item) : null;
        return mi == null ? null : "Mods.Ruptura.Items." + mi.Name + ".DisplayName";
    }
}

[Autoload(false)]
public class MinerioChefe : MinerioBioma
{
    readonly DefVeio d;
    public MinerioChefe(DefVeio def) => d = def;

    public override string Name => d.Nome;
    protected override Color CorNoMapa => d.Mapa;
    protected override int Poeira => d.Poeira;
    protected override Origem Origem => d.Origem;
    protected override int Picareta => d.Picareta;

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        if (d.Luz != default) Main.tileLighted[Type] = true;
        // minério fundo: mais duro de quebrar, como os do jogo base
        MineResist = d.Picareta >= 200 ? 4f : d.Picareta >= 100 ? 3f : 2f;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = d.Luz.X; g = d.Luz.Y; b = d.Luz.Z;
    }
}

// Gera os veios no mundo principal quando o chefe cai (ou ao carregar um mundo em que ele já tinha caído).
public class VeiosSystem : ModSystem
{
    public static readonly HashSet<string> Gerados = new();
    int espera;

    public override void ClearWorld()
    {
        Gerados.Clear();
        espera = 0;
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (Gerados.Count > 0) tag["veios"] = new List<string>(Gerados);
    }

    public override void LoadWorldData(TagCompound tag)
    {
        Gerados.Clear();
        if (tag.ContainsKey("veios"))
            foreach (string v in tag.GetList<string>("veios")) Gerados.Add(v);
    }

    static bool Subdimensao()
    {
        try { return SubworldLoader.InSubworld || SubworldLoader.Traveling; }
        catch (Exception) { return false; }
    }

    public override void PostUpdateWorld()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        if (++espera < 120)
            return;
        espera = 0;
        if (Subdimensao())
            return;
        foreach (DefVeio d in MineriosChefes.Todos)
        {
            if (d.Chefe == null || Gerados.Contains(d.Nome) || !FalasChefes.Feito(d.Chefe))
                continue;
            Gerados.Add(d.Nome);
            try
            {
                int tile = MineriosChefes.Tile(d);
                if (tile > 0 && Gerar(d, tile) > 0)
                    Avisar(d);
            }
            catch (Exception e) { Ruptura.Instance?.Logger.Error("Veios de " + d.Nome + ": " + e); }
            break;   // um minério por vez, para as mensagens não saírem juntas
        }
    }

    static void Avisar(DefVeio d)
    {
        string nome = MineriosChefes.ChaveDoNome(d.Origem);
        if (nome == null) return;
        var cor = new Color(Math.Max(120, (int)d.Mapa.R), Math.Max(120, (int)d.Mapa.G), Math.Max(120, (int)d.Mapa.B));
        const string chave = "Mods.Ruptura.Efeitos.VeioSurgiu";
        if (Main.netMode == NetmodeID.Server) ChatHelper.BroadcastChatMessage(NetworkText.FromKey(chave, NetworkText.FromKey(nome)), cor);
        else Main.NewText(Language.GetTextValue(chave, Language.GetTextValue(nome)), cor);
    }

    // terreno natural que o veio pode tomar (nada construído, nada de masmorra ou templo)
    static bool Troca(int x, int y)
    {
        if (!WorldGen.InWorld(x, y, 30)) return false;
        Tile t = Main.tile[x, y];
        if (!t.HasTile) return false;
        ushort tipo = t.TileType;
        return tipo == TileID.Stone || tipo == TileID.Dirt || tipo == TileID.Mud || tipo == TileID.ClayBlock || tipo == TileID.IceBlock
            || tipo == TileID.SnowBlock || tipo == TileID.Sandstone || tipo == TileID.HardenedSand || tipo == TileID.Ebonstone
            || tipo == TileID.Crimstone || tipo == TileID.Pearlstone || tipo == TileID.Granite || tipo == TileID.Marble || tipo == TileID.Ash;
    }

    static int Gerar(DefVeio d, int tile)
    {
        UnifiedRandom rng = Main.rand;
        double topo = Main.worldSurface + 15, fundo = Main.UnderworldLayer - 20;
        if (fundo - topo < 60) return 0;
        int y0 = (int)(topo + (fundo - topo) * d.De), y1 = (int)(topo + (fundo - topo) * d.Ate);
        if (y1 <= y0 + 4) return 0;
        float escala = Math.Clamp(Main.maxTilesX * (float)Main.maxTilesY / (4200f * 1200f), 0.6f, 8f);
        int alvo = (int)(d.Veios * escala), feitos = 0, blocos = 0;
        for (int tent = 0; tent < alvo * 40 && feitos < alvo; tent++)
        {
            int x = rng.Next(60, Main.maxTilesX - 60), y = rng.Next(y0, y1);
            // perto do ponto de partida, só na camada de pedra (para não mexer no chão de quem construiu ali)
            if (Math.Abs(x - Main.spawnTileX) < 90 && y < Main.rockLayer) continue;
            if (!Troca(x, y)) continue;
            int n = Veio(rng, x, y, tile, d.Tam);
            if (n > 0) { feitos++; blocos += n; }
        }
        Ruptura.Instance?.Logger.Info($"Veios de {d.Nome}: {feitos} veios, {blocos} blocos");
        return blocos;
    }

    // um veio: uma mancha que anda torta pela rocha, trocando só terreno natural (as rampas do terreno ficam como estão)
    static int Veio(UnifiedRandom rng, int x, int y, int tile, int tam)
    {
        double px = x, py = y, ang = rng.NextDouble() * Math.PI * 2;
        int passos = rng.Next(tam, tam * 2), n = 0;
        int x0 = x, x1 = x, ya = y, yb = y;
        for (int s = 0; s < passos; s++)
        {
            double r = 1.0 + rng.NextDouble() * 1.3;
            int cx = (int)Math.Round(px), cy = (int)Math.Round(py);
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    if (dx * dx + dy * dy > r * r + 0.3) continue;
                    int tx = cx + dx, ty = cy + dy;
                    if (!Troca(tx, ty)) continue;
                    Tile t = Main.tile[tx, ty];
                    t.TileType = (ushort)tile;
                    n++;
                    if (tx < x0) x0 = tx; if (tx > x1) x1 = tx;
                    if (ty < ya) ya = ty; if (ty > yb) yb = ty;
                }
            ang += (rng.NextDouble() - 0.5) * 1.6;
            px += Math.Cos(ang) * 1.3;
            py += Math.Sin(ang) * 0.9;
        }
        if (n == 0) return 0;
        WorldGen.RangeFrame(x0 - 1, ya - 1, x1 + 1, yb + 1);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendTileSquare(-1, x0 - 1, ya - 1, x1 - x0 + 3, yb - ya + 3);
        return n;
    }

    // usado pelos geradores de dimensão e de bioma (durante a geração do mundo)
    public static void VeiosNaGeracao(Origem o, Rectangle area, int quantos)
    {
        int tile = MineriosChefes.Tile(o);
        if (tile <= 0) return;
        UnifiedRandom rng = WorldGen.genRand;
        for (int n = 0; n < quantos; n++)
            WorldGen.TileRunner(rng.Next(area.Left, area.Right), rng.Next(area.Top, area.Bottom), rng.Next(3, 6), rng.Next(3, 8), tile);
    }
}
