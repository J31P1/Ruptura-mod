using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Ruptura.Content.Subworlds;

// 0.8.0n: as dimensões passam a ser fixas por mundo (o arquivo da dimensão fica guardado e o jogador pode construir lá)
// e crescem junto com o mundo. Cada camada funda fica atrás de um Selo do Véu, um bloco que não quebra até a etapa
// certa do jogo. Quando a etapa chega, na próxima visita o selo se desfaz: as passagens (selo com parede atrás)
// viram vão e o resto vira a pedra da camada.
public enum Abre { Aberta, Hardmode, TresMecanicos, Plantera, SenhorDaLua }

public static class Dimensoes
{
    // Sobe quando a geração de uma dimensão muda de um jeito que pede para refazer o arquivo dela. Ao subir,
    // a próxima entrada apaga o arquivo antigo e gera de novo (o que foi construído lá se perde: só subir com motivo).
    public const int VersaoGeracao = 1;

    public static bool Liberada(Abre a) => a switch
    {
        Abre.Hardmode => Main.hardMode,
        Abre.TresMecanicos => NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3,
        Abre.Plantera => NPC.downedPlantBoss,
        Abre.SenhorDaLua => NPC.downedMoonlord,
        _ => true,
    };

    public static bool NumaDimensao()
    {
        try { return SubworldLoader.InSubworld; }
        catch (Exception) { return false; }
    }

    // toda entrada numa dimensão passa por aqui: confere se o arquivo guardado é da geração atual
    public static void Entrar<T>() where T : ModSubworld
    {
        try { Revisar(ModContent.GetInstance<T>()); }
        catch (Exception e) { Ruptura.Instance?.Logger.Warn("Versão da dimensão: " + e.Message); }
        SubworldLoader.Enter<T>();
    }

    static void Revisar(ModSubworld d)
    {
        // no multijogador o arquivo fica no servidor; por enquanto a revisão vale para o jogo solo
        if (Main.netMode != NetmodeID.SinglePlayer || NumaDimensao() || d == null) return;
        int v = DimensoesSistema.Versao(d.Name);
        if (v == VersaoGeracao) return;
        DimensoesSistema.Marcar(d.Name, VersaoGeracao);
        var dados = Main.ActiveWorldFileData;
        if (dados.IsNull || string.IsNullOrEmpty(Main.WorldPath)) return;
        string pasta = Path.Combine(Main.WorldPath, dados.UniqueId.ToString());
        if (!Directory.Exists(pasta)) return;
        int apagados = 0;
        foreach (string f in Directory.GetFiles(pasta, d.FileName + ".subworld*"))
        {
            try { File.Delete(f); apagados++; }
            catch (Exception e) { Ruptura.Instance?.Logger.Warn($"Não deu para apagar {f}: {e.Message}"); }
        }
        if (apagados > 0)
        {
            Ruptura.Instance?.Logger.Info($"{d.Name}: arquivo da geração {v} apagado, a dimensão vai ser gerada de novo");
            if (v > 0) Main.NewText(Language.GetTextValue("Mods.Ruptura.Efeitos.DimensaoRefeita"), 255, 200, 120);
        }
    }
}

// Guarda, no mundo principal, com qual versão de geração cada dimensão foi feita; dentro de uma dimensão, guarda
// quais selos já se desfizeram e cuida de desfazer os que a etapa do jogo já liberou.
public class DimensoesSistema : ModSystem
{
    static readonly Dictionary<string, int> versoes = new();
    static int abertos;      // bits de Abre já desfeitos nesta dimensão
    static int espera;

    public static int Versao(string dim) => versoes.TryGetValue(dim, out int v) ? v : 0;
    public static void Marcar(string dim, int v) => versoes[dim] = v;

    public override void ClearWorld()
    {
        versoes.Clear();
        abertos = 0;
        espera = 30;
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (Dimensoes.NumaDimensao())
        {
            if (abertos != 0) tag["selosAbertos"] = abertos;
            return;
        }
        foreach (var kv in versoes) tag["versaoDim_" + kv.Key] = kv.Value;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        versoes.Clear();
        abertos = tag.ContainsKey("selosAbertos") ? tag.GetInt("selosAbertos") : 0;
        foreach (var kv in tag)
            if (kv.Key.StartsWith("versaoDim_")) versoes[kv.Key.Substring(10)] = tag.GetInt(kv.Key);
    }

    public override void PostUpdateWorld()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Dimensoes.NumaDimensao()) return;
        if (--espera > 0) return;
        espera = 120;
        int quer = 0;
        foreach (Abre a in Enum.GetValues(typeof(Abre)))
            if (a != Abre.Aberta && Dimensoes.Liberada(a)) quer |= 1 << (int)a;
        int novos = quer & ~abertos;
        if (novos == 0) return;
        abertos |= novos;
        try { Desfazer(novos, false); }
        catch (Exception e) { Ruptura.Instance?.Logger.Error("Selos do Véu: " + e); }
    }

    // "/ruptura veu": desfaz todos os selos da dimensão atual, sem olhar a etapa (para testar)
    public static int DesfazerTudo()
    {
        if (!Dimensoes.NumaDimensao()) return 0;
        abertos = ~0;
        return Desfazer(~0, true);
    }

    static int Desfazer(int bits, bool forcar)
    {
        var tipos = new Dictionary<int, Abre>();
        foreach (var s in SeloDoVeu.Todos)
            if (forcar || (bits & (1 << (int)s.Quando)) != 0) tipos[s.Type] = s.Quando;
        if (tipos.Count == 0) return 0;
        var mudados = new List<Point>();
        var porEtapa = new Dictionary<Abre, int>();
        for (int x = 1; x < Main.maxTilesX - 1; x++)
            for (int y = 1; y < Main.maxTilesY - 1; y++)
            {
                Tile t = Main.tile[x, y];
                if (!t.HasTile || !tipos.TryGetValue(t.TileType, out Abre q)) continue;
                mudados.Add(new Point(x, y));
                porEtapa[q] = porEtapa.TryGetValue(q, out int n) ? n + 1 : 1;
            }
        // primeiro escolhe a pedra de cada selo (olhando os vizinhos ainda intactos), depois troca tudo
        var pedras = new ushort[mudados.Count];
        for (int i = 0; i < mudados.Count; i++)
            pedras[i] = PedraPara(mudados[i].X, mudados[i].Y, tipos);
        for (int i = 0; i < mudados.Count; i++)
        {
            Point p = mudados[i];
            Tile t = Main.tile[p.X, p.Y];
            if (t.WallType != 0) t.ClearTile();       // passagem: abre o vão
            else t.ResetToType(pedras[i]);           // parede do selo: vira pedra
        }
        foreach (Point p in mudados)
            WorldGen.SquareTileFrame(p.X, p.Y, true);
        if (Main.netMode == NetmodeID.Server)
        {
            var enviados = new HashSet<int>();
            foreach (Point p in mudados)
            {
                int cx = p.X / 40, cy = p.Y / 40;
                if (!enviados.Add(cx * 1000 + cy)) continue;
                NetMessage.SendTileSquare(-1, cx * 40, cy * 40, 40, 40);
            }
        }
        if (!forcar)
            foreach (var kv in porEtapa)
                Anunciar(kv.Key);
        Ruptura.Instance?.Logger.Info($"Selos do Véu desfeitos: {mudados.Count} blocos");
        return mudados.Count;
    }

    // a pedra que fica no lugar do selo: o primeiro bloco comum achado acima ou abaixo (de preferência abaixo,
    // que é a camada que se abre); sem nenhum por perto, a pedra da dimensão
    static ushort PedraPara(int x, int y, Dictionary<int, Abre> selos)
    {
        for (int d = 1; d <= 14; d++)
        {
            for (int s = 1; s >= -1; s -= 2)
            {
                int yy = y + d * s;
                if (!WorldGen.InWorld(x, yy, 1)) continue;
                Tile t = Main.tile[x, yy];
                if (!t.HasTile || selos.ContainsKey(t.TileType) || TileLoader.GetTile(t.TileType) is SeloDoVeu) continue;
                if (!Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType] || Main.tileFrameImportant[t.TileType] || Main.tileSpelunker[t.TileType]) continue;
                return t.TileType;
            }
        }
        if (SubworldLoader.IsActive<ForjaSemSol>()) return (ushort)ModContent.TileType<global::Ruptura.Content.Biomas.RochaDeEscoria>();
        if (SubworldLoader.IsActive<TearDimensao>()) return (ushort)ModContent.TileType<global::Ruptura.Content.Biomas.PedraDoTear>();
        return TileID.Stone;
    }

    static void Anunciar(Abre a)
    {
        string dim = SubworldLoader.IsActive<SonhoAfogado>() ? "Sonho" : SubworldLoader.IsActive<ForjaSemSol>() ? "Forja" : SubworldLoader.IsActive<TearDimensao>() ? "Tear" : null;
        if (dim == null) return;
        string chave = $"Mods.Ruptura.Efeitos.Camada{dim}{a}";
        string texto = Language.GetTextValue(chave);
        if (texto == chave) return;   // etapa sem camada nesta dimensão
        Color cor = SeloDoVeu.CorDe(a);
        if (Main.netMode == NetmodeID.Server)
            ChatHelper.BroadcastChatMessage(NetworkText.FromKey(chave), cor);
        else
            Main.NewText(texto, cor);
    }
}

// ---------------------------------------------------------------- os Selos do Véu
public abstract class SeloDoVeu : ModTile
{
    public static readonly List<SeloDoVeu> Todos = new();

    public abstract Abre Quando { get; }
    public override string Texture => "Ruptura/Content/Subworlds/Selos/" + Name;

    public static Color CorDe(Abre a) => a switch
    {
        Abre.Hardmode => new Color(170, 190, 245),
        Abre.TresMecanicos => new Color(230, 120, 90),
        Abre.Plantera => new Color(120, 220, 130),
        _ => new Color(100, 230, 210),
    };

    public override void SetStaticDefaults()
    {
        Todos.Add(this);
        Main.tileSolid[Type] = true;
        Main.tileBlockLight[Type] = true;
        Main.tileLighted[Type] = true;
        Main.tileMergeDirt[Type] = false;
        DustType = DustID.Silk;
        HitSound = SoundID.Item27;
        MinPick = 0;
        AddMapEntry(CorDe(Quando), CreateMapEntryName());
    }

    public override void Unload() => Todos.Clear();

    static int avisoT;

    public override bool CanKillTile(int i, int j, ref bool blockDamaged)
    {
        if (Dimensoes.Liberada(Quando)) return true;
        blockDamaged = false;
        // um aviso de vez em quando para quem insiste em cavar
        if (!Main.dedServ && Main.GameUpdateCount - avisoT > 180)
        {
            avisoT = (int)Main.GameUpdateCount;
            Main.NewText(Language.GetTextValue("Mods.Ruptura.Efeitos.VeuNaoCede" + Quando), CorDe(Quando));
        }
        return false;
    }

    public override bool CanExplode(int i, int j) => Dimensoes.Liberada(Quando);
    public override bool Slope(int i, int j) => Dimensoes.Liberada(Quando);
    public override bool CanReplace(int i, int j, int tileTypeBeingPlaced) => false;

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        Color c = CorDe(Quando);
        // pulsa devagar, cada bloco num tempo um pouco diferente
        float p = 0.10f + 0.05f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 1.6f + (i * 0.37f + j * 0.21f));
        r = c.R / 255f * p; g = c.G / 255f * p; b = c.B / 255f * p;
    }

    public override void NumDust(int i, int j, bool fail, ref int num) => num = fail ? 1 : 4;
}

public class SeloDoHardmode : SeloDoVeu { public override Abre Quando => Abre.Hardmode; }
public class SeloDosMecanicos : SeloDoVeu { public override Abre Quando => Abre.TresMecanicos; }
public class SeloDaPlantera : SeloDoVeu { public override Abre Quando => Abre.Plantera; }
public class SeloDaLua : SeloDoVeu { public override Abre Quando => Abre.SenhorDaLua; }
