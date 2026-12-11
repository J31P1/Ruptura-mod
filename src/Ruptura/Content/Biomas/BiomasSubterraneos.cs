using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Content.NPCs.Chefes;
using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Ruptura.Content.Biomas;

// Os cinco biomas de baixo das dimensões (0.8.0n): o Leito dos Pesadelos e as Raízes do Sono no Sonho Afogado,
// as Minas do Ferro Cego e o Fundo da Escória na Forja Sem Sol e o Avesso no Tear. Cada um veste as cavernas
// que a dimensão já abriu (Content/Subworlds/BiomasSubGen.cs) e tem um detalhe próprio que muda o jeito de andar:
// lodo que gruda, maré que sobe e desce, trilhos e vagonetas, crosta que racha sobre o magma e fumarolas que
// jogam para cima, e no Avesso a gravidade mais fraca.
public static class BiomasSub
{
    public static bool NoSonho()
    {
        try { return SubworldLoader.IsActive<SonhoAfogado>(); } catch (Exception) { return false; }
    }

    public static bool NaForja()
    {
        try { return SubworldLoader.IsActive<ForjaSemSol>(); } catch (Exception) { return false; }
    }

    public static bool NoTear()
    {
        try { return SubworldLoader.IsActive<TearDimensao>(); } catch (Exception) { return false; }
    }

    // zonas do Sonho por bloco: 1 = superfície e cavernas rasas, 2 = Leito, 4 = Raízes (0 = faixa do selo)
    public const int ZRasa = 1, ZLeito = 2, ZRaizes = 4;

    public static int ZonaSonho(int x, int y)
    {
        Rectangle l = SonhoAfogado.Leito, r = SonhoAfogado.Raizes;
        if (y < l.Top) return ZRasa;
        if (y <= l.Bottom + 6) return ZLeito;
        if (y >= r.Top - 4) return ZRaizes;
        return 0;
    }

    static Point Pe(Player p) => p.Center.ToTileCoordinates();

    public static bool NoLeito(Player p)
    {
        if (!NoSonho()) return false;
        Point t = Pe(p);
        Rectangle r = SonhoAfogado.Leito;
        r.Inflate(6, 6);
        return r.Contains(t);
    }

    public static bool NasRaizes(Player p)
    {
        if (!NoSonho()) return false;
        Point t = Pe(p);
        Rectangle r = SonhoAfogado.Raizes;
        r.Inflate(4, 4);
        return r.Contains(t);
    }

    public static bool NasMinas(Player p)
    {
        if (!NaForja()) return false;
        Point t = Pe(p);
        Rectangle r = ForjaSemSol.Minas;
        r.Inflate(4, 4);
        return r.Contains(t);
    }

    public static bool NoFundo(Player p)
    {
        if (!NaForja()) return false;
        Point t = Pe(p);
        Rectangle r = ForjaSemSol.FundoEscoria;
        r.Inflate(4, 4);
        return r.Contains(t);
    }

    // o Avesso vai até o fundo da tigela do Ninho
    public static bool NoAvesso(Player p)
    {
        if (!NoTear()) return false;
        Point t = Pe(p);
        Rectangle r = TearDimensao.Avesso;
        r.Height += 14;
        return r.Contains(t);
    }
}

// ---------------------------------------------------------------- os biomas (música e fundo da dimensão continuam valendo)
public class LeitoDosPesadelos : ModBiome
{
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
    public override string BestiaryIcon => "Ruptura/Content/Biomas/Blocos/LodoDoPesadelo_Item";
    public override string BackgroundPath => "Ruptura/Content/Biomas/Fundos/SonhoFundo";
    public override Color? BackgroundColor => new Color(110, 70, 150);
    public override bool IsBiomeActive(Player player) => BiomasSub.NoLeito(player);
}

public class RaizesDoSono : ModBiome
{
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
    public override string BestiaryIcon => "Ruptura/Content/Biomas/Blocos/RaizDeCristal_Item";
    public override string BackgroundPath => "Ruptura/Content/Biomas/Fundos/SonhoFundo";
    public override Color? BackgroundColor => new Color(70, 120, 190);
    public override bool IsBiomeActive(Player player) => BiomasSub.NasRaizes(player);
}

public class MinasDoFerroCego : ModBiome
{
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
    public override string BestiaryIcon => "Ruptura/Content/Biomas/Blocos/CrostaDeEscoria_Item";
    public override string BackgroundPath => "Ruptura/Content/Biomas/Fundos/Forja";
    public override Color? BackgroundColor => new Color(150, 110, 80);
    public override bool IsBiomeActive(Player player) => BiomasSub.NasMinas(player);
}

public class FundoDaEscoria : ModBiome
{
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
    public override string BestiaryIcon => "Ruptura/Content/Biomas/Blocos/CrostaDeEscoria_Item";
    public override string BackgroundPath => "Ruptura/Content/Biomas/Fundos/Forja";
    public override Color? BackgroundColor => new Color(200, 90, 40);
    public override bool IsBiomeActive(Player player) => BiomasSub.NoFundo(player);
}

public class AvessoDoTear : ModBiome
{
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
    public override string BestiaryIcon => "Ruptura/Content/Biomas/Blocos/TecidoDoTear_Item";
    public override string BackgroundPath => "Ruptura/Content/Biomas/Fundos/TearLonge";
    public override Color? BackgroundColor => new Color(90, 60, 140);
    public override bool IsBiomeActive(Player player) => BiomasSub.NoAvesso(player);
}

// ---------------------------------------------------------------- blocos
// Lodo do Pesadelo: cobre as paredes das cavernas do Leito e gruda nos pés de quem passa.
public class LodoDoPesadelo : BlocoBioma
{
    protected override Color CorNoMapa => new(96, 40, 122);
    protected override int Poeira => DustID.Shadowflame;

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileMerge[Type][TileID.Mud] = true;
        Main.tileMerge[TileID.Mud][Type] = true;
        HitSound = SoundID.Dig;
    }

    public override void FloorVisuals(Player player)
    {
        player.velocity.X *= 0.965f;
        if (!Main.dedServ && Main.rand.NextBool(14) && Math.Abs(player.velocity.X) > 1f)
            Dust.NewDustDirect(player.BottomLeft - new Vector2(0f, 4f), player.width, 4, DustID.Shadowflame, 0f, -0.5f, 120, default, 0.9f).noGravity = true;
    }
}

// Raiz de Cristal: veios das Raízes do Sono. Respira devagar (a luz sobe e desce em uns 4 segundos e meio).
public class RaizDeCristal : BlocoBioma
{
    protected override Color CorNoMapa => new(90, 170, 230);
    protected override int Poeira => DustID.BlueCrystalShard;

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileLighted[Type] = true;
        Main.tileShine2[Type] = true;
        HitSound = SoundID.Item27;
        MinPick = 100;
        MineResist = 1.5f;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        float k = 0.55f + 0.45f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * (MathHelper.TwoPi / 4.5f) + (i + j) * 0.15f);
        r = 0.05f * k;
        g = 0.28f * k;
        b = 0.42f * k;
    }
}

// Crosta de Escória: chapa fina por cima do magma. Racha quando alguém pisa e volta a se formar depois.
public class CrostaDeEscoria : BlocoBioma
{
    protected override Color CorNoMapa => new(150, 70, 30);
    protected override int Poeira => DustID.Torch;

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileLighted[Type] = true;
        HitSound = SoundID.Tink;
        MinPick = 65;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.32f;
        g = 0.12f;
        b = 0.02f;
    }

    public override void FloorVisuals(Player player) => CrostaSistema.Pisou(player);
}

public class LodoDoPesadeloItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<LodoDoPesadelo>(); }
public class RaizDeCristalItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<RaizDeCristal>(); }
public class CrostaDeEscoriaItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<CrostaDeEscoria>(); }

// ---------------------------------------------------------------- enfeites (não soltam item)
public abstract class EnfeiteSub : ModTile
{
    public override string Texture => "Ruptura/Content/Biomas/Sub/" + Name;

    protected void Comum()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileLavaDeath[Type] = false;
    }
}

// Olho do Pesadelo: preso na parede das cavernas do Leito, abre quando alguém chega perto.
public class OlhoDoPesadelo : EnfeiteSub
{
    public override void SetStaticDefaults()
    {
        Comum();
        Main.tileLighted[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
        TileObjectData.newTile.AnchorBottom = AnchorData.Empty;
        TileObjectData.newTile.AnchorWall = true;
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.addTile(Type);
        AddMapEntry(new Color(150, 40, 70), CreateMapEntryName());
        DustType = DustID.Blood;
    }

    // 0 = fechado, 1 = meio aberto, 2 = aberto (a folha tem os três estados um embaixo do outro)
    static int Estado(int i, int j)
    {
        if (Main.dedServ || Main.gameMenu) return 0;
        Tile t = Main.tile[i, j];
        int x0 = i - t.TileFrameX / 18 % 2, y0 = j - t.TileFrameY / 18 % 2;
        float d = Vector2.Distance(Main.LocalPlayer.Center, new Vector2(x0 * 16 + 16, y0 * 16 + 16));
        return d < 96f ? 2 : d < 176f ? 1 : 0;
    }

    public override void AnimateIndividualTile(int type, int i, int j, ref int frameXOffset, ref int frameYOffset)
    {
        frameYOffset = Estado(i, j) * 36;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        int e = Estado(i, j);
        r = 0.18f * e;
        g = 0.02f * e;
        b = 0.05f * e;
    }
}

// Vagoneta abandonada no fim dos trilhos das Minas.
public class VagonetaAbandonada : EnfeiteSub
{
    public override void SetStaticDefaults()
    {
        Comum();
        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x2);
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.addTile(Type);
        AddMapEntry(new Color(110, 92, 70), CreateMapEntryName());
        DustType = DustID.Iron;
        HitSound = SoundID.Tink;
    }
}

// Fumarola: de tempos em tempos sopra vapor quente que joga para cima quem está em cima dela.
public class FumarolaDeEscoria : EnfeiteSub
{
    public override void SetStaticDefaults()
    {
        Comum();
        Main.tileLighted[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x1);
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.addTile(Type);
        AddMapEntry(new Color(220, 110, 50), CreateMapEntryName());
        DustType = DustID.Torch;
        HitSound = SoundID.Tink;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.45f;
        g = 0.2f;
        b = 0.04f;
    }
}

// Nó solto: fio embolado pendurado no teto do Avesso (três desenhos).
public class NoSolto : EnfeiteSub
{
    public override void SetStaticDefaults()
    {
        Comum();
        TileObjectData.newTile.CopyFrom(TileObjectData.Style1x2Top);
        TileObjectData.newTile.Height = 3;
        TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16 };
        TileObjectData.newTile.StyleHorizontal = true;
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.addTile(Type);
        AddMapEntry(new Color(170, 60, 90), CreateMapEntryName());
        DustType = DustID.PurpleTorch;
        HitSound = SoundID.Grass;
    }
}

// ---------------------------------------------------------------- a crosta que racha
// Só quem pisa (o jogador local) racha a crosta: em 50 tiques ela quebra sem soltar item; uns 25 segundos depois
// volta a se formar, se o lugar estiver vazio. Ao sair da Forja, tudo que estava quebrado volta (OnExit).
public class CrostaSistema : ModSystem
{
    static readonly Dictionary<Point, int> rachando = new();
    static readonly Dictionary<Point, int> quebradas = new();

    static ushort Tipo => (ushort)ModContent.TileType<CrostaDeEscoria>();

    public static void Pisou(Player p)
    {
        if (Main.dedServ || p.whoAmI != Main.myPlayer || p.velocity.Y < 0f) return;
        int y = (int)((p.position.Y + p.height + 2f) / 16f);
        int x0 = (int)(p.position.X / 16f), x1 = (int)((p.position.X + p.width - 1f) / 16f);
        ushort tipo = Tipo;
        for (int x = x0; x <= x1; x++)
        {
            if (!WorldGen.InWorld(x, y, 2)) continue;
            Tile t = Main.tile[x, y];
            var pt = new Point(x, y);
            if (t.HasTile && t.TileType == tipo && !rachando.ContainsKey(pt))
                rachando[pt] = 50;
        }
    }

    public override void PostUpdateEverything()
    {
        if (Main.dedServ || Main.gameMenu) return;
        if (!BiomasSub.NaForja())
        {
            rachando.Clear();
            quebradas.Clear();
            return;
        }
        ushort tipo = Tipo;
        if (rachando.Count > 0)
            foreach (Point pt in new List<Point>(rachando.Keys))
            {
                int resta = rachando[pt] - 1;
                Tile t = Main.tile[pt.X, pt.Y];
                if (!t.HasTile || t.TileType != tipo) { rachando.Remove(pt); continue; }
                if (resta % 6 == 0)
                    Dust.NewDustDirect(new Vector2(pt.X * 16, pt.Y * 16 - 2), 16, 4, DustID.Torch, 0f, -1f, 0, default, 1.1f).noGravity = true;
                if (resta > 0) { rachando[pt] = resta; continue; }
                rachando.Remove(pt);
                Quebrar(pt);
            }
        if (quebradas.Count > 0)
            foreach (Point pt in new List<Point>(quebradas.Keys))
            {
                int resta = quebradas[pt] - 1;
                if (resta > 0) { quebradas[pt] = resta; continue; }
                if (Refazer(pt, false)) quebradas.Remove(pt);
                else quebradas[pt] = 60;
            }
    }

    static void Quebrar(Point pt)
    {
        WorldGen.KillTile(pt.X, pt.Y, false, false, true);
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.TileManipulation, -1, -1, default, 4, pt.X, pt.Y);
        SoundEngine.PlaySound(SoundID.Item70, new Vector2(pt.X * 16 + 8, pt.Y * 16 + 8));
        quebradas[pt] = 1500;
    }

    static bool Refazer(Point pt, bool forcar)
    {
        Tile t = Main.tile[pt.X, pt.Y];
        if (t.HasTile) return true;
        if (!forcar)
        {
            var r = new Rectangle(pt.X * 16, pt.Y * 16, 16, 16);
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p.active && !p.dead && p.Hitbox.Intersects(r)) return false;
            }
        }
        ushort tipo = Tipo;
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            WorldGen.PlaceTile(pt.X, pt.Y, tipo, true, true);
            NetMessage.SendData(MessageID.TileManipulation, -1, -1, default, 1, pt.X, pt.Y, tipo);
        }
        else
        {
            t.ResetToType(tipo);
            t.LiquidAmount = 0;
            WorldGen.SquareTileFrame(pt.X, pt.Y);
        }
        return true;
    }

    // chamado ao sair da Forja: a dimensão é salva e a crosta não pode ficar quebrada para sempre
    public static void RestaurarTudo()
    {
        try
        {
            foreach (Point pt in quebradas.Keys) Refazer(pt, true);
        }
        catch (Exception) { }
        rachando.Clear();
        quebradas.Clear();
    }

    public override void OnWorldUnload()
    {
        rachando.Clear();
        quebradas.Clear();
    }
}

// ---------------------------------------------------------------- fumarolas
// Cada fumarola tem um ciclo de 6 s com fase própria: sopros de fumaça, depois 1,5 s de erupção. Quem estiver na
// coluna de vapor é jogado para cima e esquenta um pouco. O jogador local procura as fumarolas perto de si.
public class FumarolaSistema : ModSystem
{
    static readonly List<Point> perto = new();
    static int busca;

    public override void PostUpdateEverything()
    {
        if (Main.dedServ || Main.gameMenu) return;
        if (!BiomasSub.NaForja())
        {
            perto.Clear();
            return;
        }
        Player p = Main.LocalPlayer;
        ushort tipo = (ushort)ModContent.TileType<FumarolaDeEscoria>();
        if (--busca <= 0)
        {
            busca = 30;
            perto.Clear();
            Point c = p.Center.ToTileCoordinates();
            for (int x = c.X - 60; x <= c.X + 60; x++)
                for (int y = c.Y - 36; y <= c.Y + 36; y++)
                {
                    if (!WorldGen.InWorld(x, y, 2)) continue;
                    Tile t = Main.tile[x, y];
                    if (t.HasTile && t.TileType == tipo && t.TileFrameX % 36 == 0)
                        perto.Add(new Point(x, y));
                }
        }
        foreach (Point pt in perto)
        {
            Tile t = Main.tile[pt.X, pt.Y];
            if (!t.HasTile || t.TileType != tipo) continue;
            int fase = (int)((Main.GameUpdateCount + (uint)(pt.X * 37 + pt.Y * 11)) % 360);
            var boca = new Vector2(pt.X * 16 + 16, pt.Y * 16);
            if (fase < 60)
            {
                if (Main.rand.NextBool(8))
                    Vfx.Soltar(Vfx.PFumacaEscura, boca + new Vector2(Main.rand.NextFloat(-8f, 8f), 0f), new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), -Main.rand.NextFloat(0.8f, 1.6f)),
                        new Color(90, 70, 60) * 0.6f, Main.rand.NextFloat(10f, 16f), Main.rand.Next(40, 70), 0.2f, 0.98f);
                continue;
            }
            if (fase >= 150) continue;
            if (fase == 60 && Vector2.Distance(boca, p.Center) < 900f)
                SoundEngine.PlaySound(SoundID.Item34, boca);
            Vfx.Soltar(Vfx.PFumaca, boca + new Vector2(Main.rand.NextFloat(-10f, 10f), 0f), new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), -Main.rand.NextFloat(7f, 11f)),
                new Color(255, 190, 140) * 0.5f, Main.rand.NextFloat(14f, 22f), Main.rand.Next(40, 60), 0.3f, 0.97f);
            if (Main.rand.NextBool(3))
                Vfx.Soltar(Vfx.PChama, boca + new Vector2(Main.rand.NextFloat(-6f, 6f), 0f), new Vector2(0f, -Main.rand.NextFloat(4f, 7f)),
                    new Color(255, 140, 60), Main.rand.NextFloat(8f, 12f), Main.rand.Next(20, 30));
            Lighting.AddLight(boca + new Vector2(0f, -80f), 0.7f, 0.35f, 0.1f);
            var coluna = new Rectangle(pt.X * 16 - 8, pt.Y * 16 - 14 * 16, 48, 14 * 16 + 4);
            if (p.active && !p.dead && p.Hitbox.Intersects(coluna))
            {
                p.velocity.Y = Math.Min(p.velocity.Y, -9f);
                p.fallStart = (int)(p.position.Y / 16f);
                p.GetModPlayer<ForjaPlayer>().SomarCalor(0.6f);
            }
        }
    }

    public override void OnWorldUnload() => perto.Clear();
}

// ---------------------------------------------------------------- maré das Raízes
// As câmaras de maré têm uma parede própria (ParedeMare). O servidor (ou o jogo sozinho) acha as câmaras na
// primeira vez que entra nas Raízes e, a cada 20 tiques, sobe ou desce a água delas num ciclo de 60 s.
public class MareSistema : ModSystem
{
    public const ushort ParedeMare = WallID.SapphireUnsafe;
    static readonly List<Rectangle> camaras = new();
    static bool lidas;

    public override void OnWorldLoad() { lidas = false; camaras.Clear(); }
    public override void OnWorldUnload() { lidas = false; camaras.Clear(); }

    static void Ler()
    {
        camaras.Clear();
        Rectangle area = SonhoAfogado.Raizes;
        for (int x = area.Left; x < area.Right; x++)
            for (int y = area.Top; y < area.Bottom; y++)
            {
                if (!WorldGen.InWorld(x, y, 2) || Main.tile[x, y].WallType != ParedeMare) continue;
                var p = new Rectangle(x, y, 1, 1);
                int i = camaras.FindIndex(c => { Rectangle g = c; g.Inflate(4, 4); return g.Intersects(p); });
                if (i < 0) camaras.Add(p);
                else camaras[i] = Rectangle.Union(camaras[i], p);
            }
    }

    public override void PostUpdateEverything()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Main.gameMenu) return;
        if (!BiomasSub.NoSonho())
        {
            if (lidas) { lidas = false; camaras.Clear(); }
            return;
        }
        if (!lidas) { Ler(); lidas = true; }
        if (camaras.Count == 0 || Main.GameUpdateCount % 20 != 0) return;
        double c = (1.0 - Math.Cos(Main.GameUpdateCount / 3600.0 * MathHelper.TwoPi)) / 2.0;
        foreach (Rectangle r in camaras)
        {
            int nivel = r.Bottom - (int)Math.Round(r.Height * 0.85 * c);
            bool mudou = false;
            for (int x = r.Left; x < r.Right; x++)
                for (int y = r.Top; y < r.Bottom; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (t.WallType != ParedeMare || (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])) continue;
                    byte alvo = y >= nivel ? (byte)255 : (byte)0;
                    if (t.LiquidAmount == alvo && (alvo == 0 || t.LiquidType == LiquidID.Water)) continue;
                    if (alvo > 0) t.LiquidType = LiquidID.Water;
                    t.LiquidAmount = alvo;
                    mudou = true;
                }
            if (mudou && Main.netMode == NetmodeID.Server)
                NetMessage.SendTileSquare(-1, r.X, r.Y, r.Width, r.Height);
        }
    }
}

// ---------------------------------------------------------------- Avesso: o avesso do tecido puxa menos
public class AvessoPlayer : ModPlayer
{
    public override void PreUpdateMovement()
    {
        if (Player.mount.Active || !BiomasSub.NoAvesso(Player)) return;
        Player.gravity *= 0.75f;
        Player.maxFallSpeed *= 0.85f;
    }
}

// ---------------------------------------------------------------- fundos
// O Sonho embaixo (Leito e Raízes) ganha a pintura do sonho; o Avesso, o céu do Tear escurecido e arroxeado.
[Autoload(Side = ModSide.Client)]
public class FundoSubSystem : ModSystem
{
    static float sonho, avesso;
    static bool desenhou;

    public override void Load()
    {
        On_Main.DrawSurfaceBG += (orig, self) => { orig(self); Desenhar(); };
        On_Main.DrawBackground += (orig, self) => { orig(self); Desenhar(); };
    }

    public override void PostUpdateEverything()
    {
        if (Main.gameMenu) return;
        Player p = Main.LocalPlayer;
        sonho = MathHelper.Clamp(sonho + (BiomasSub.NoLeito(p) || BiomasSub.NasRaizes(p) ? 0.04f : -0.04f), 0f, 1f);
        avesso = MathHelper.Clamp(avesso + (BiomasSub.NoAvesso(p) ? 0.04f : -0.04f), 0f, 1f);
    }

    public override void PostDrawTiles() => desenhou = false;

    static Texture2D T(string n) => ModContent.Request<Texture2D>("Ruptura/Content/Biomas/Fundos/" + n, AssetRequestMode.ImmediateLoad).Value;

    static void Desenhar()
    {
        if (Main.gameMenu || desenhou || (sonho <= 0.01f && avesso <= 0.01f)) return;
        desenhou = true;
        float chefe = FundoChefeSystem.Opacidade;
        if (chefe > 0.6f) return;
        float k = 1f - chefe;
        try
        {
            if (sonho > 0.01f) Cobrir(T("SonhoFundo"), sonho * k * 0.9f, 0.03f, new Color(200, 190, 255));
            if (avesso > 0.01f) Cobrir(T("TearLonge"), avesso * k * 0.85f, 0.025f, new Color(120, 80, 170));
        }
        catch (Exception)
        {
            sonho = avesso = 0f;
        }
    }

    static void Cobrir(Texture2D t, float a, float paralaxe, Color luz)
    {
        float s = Math.Max(Main.screenWidth / 344f, Main.screenHeight / 192f) * 1.15f;
        Vector2 c = new Vector2(Main.screenWidth, Main.screenHeight) / 2f
                  - new Vector2((Main.screenPosition.X * paralaxe) % 80f - 40f, (Main.screenPosition.Y * paralaxe) % 50f - 25f);
        Main.spriteBatch.Draw(t, c, null, luz * a, 0f, t.Size() / 2f, s, SpriteEffects.None, 0f);
    }
}
