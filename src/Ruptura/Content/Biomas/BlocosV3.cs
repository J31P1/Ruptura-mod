using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Ruptura.Content.Biomas;

// Blocos da Cicatriz Celeste e da Forja Sem Sol. As folhas seguem o formato do jogo base (tools/biomas_v3_assets.py).

// ---------------------------------------------------------------- Cicatriz Celeste
public class PedraCelestePartida : BlocoBioma
{
    protected override Color CorNoMapa => new(92, 100, 170);
    protected override int Poeira => DustID.BlueCrystalShard;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = SoundID.Tink;
        MineResist = 1.5f;
        MinPick = 65;
    }
}

// Nuvem estrelada: macia como as nuvens do jogo (não dá dano de queda) e brilha um pouco.
public class NuvemEstrelada : BlocoBioma
{
    protected override Color CorNoMapa => new(150, 170, 230);
    protected override int Poeira => DustID.Cloud;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileMergeDirt[Type] = false;
        Main.tileBlockLight[Type] = false;
        Main.tileLighted[Type] = true;
        TileID.Sets.Clouds[Type] = true;
        HitSound = SoundID.Dig;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.06f; g = 0.07f; b = 0.14f;
    }

    public override void FloorVisuals(Player player) => player.fallStart = (int)(player.position.Y / 16f);
}

public class VidroCeleste : BlocoBioma
{
    protected override Color CorNoMapa => new(60, 170, 220);
    protected override int Poeira => DustID.BlueCrystalShard;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileMergeDirt[Type] = false;
        Main.tileBlockLight[Type] = false;
        Main.tileLighted[Type] = true;
        HitSound = SoundID.Item27;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.1f; g = 0.26f; b = 0.36f;
    }
}

public class TijoloEstelar : BlocoBioma
{
    protected override Color CorNoMapa => new(70, 76, 150);
    protected override int Poeira => DustID.Granite;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileMergeDirt[Type] = false;
        HitSound = SoundID.Tink;
        MineResist = 2f;
    }
}

public class MinerioCelestita : MinerioBioma
{
    protected override Color CorNoMapa => new(110, 220, 255);
    protected override int Poeira => DustID.BlueCrystalShard;
    protected override Origem Origem => Origem.CicatrizCeleste;
    protected override int Picareta => 100;

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileLighted[Type] = true;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.08f; g = 0.28f; b = 0.4f;
    }
}

// ---------------------------------------------------------------- Forja Sem Sol
public class RochaDeEscoria : BlocoBioma
{
    protected override Color CorNoMapa => new(54, 44, 52);
    protected override int Poeira => DustID.Ash;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        HitSound = SoundID.Tink;
        MineResist = 1.4f;
    }
}

// Basalto com rachaduras de metal derretido: brilha e queima quem fica em cima.
public class BasaltoRachado : BlocoBioma
{
    protected override Color CorNoMapa => new(140, 60, 30);
    protected override int Poeira => DustID.Torch;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileLighted[Type] = true;
        HitSound = SoundID.Tink;
        MineResist = 1.8f;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.4f; g = 0.16f; b = 0.04f;
    }

    public override void FloorVisuals(Player player)
    {
        if (!player.fireWalk)
            player.GetModPlayer<ForjaPlayer>().SomarCalor(0.2f);
    }
}

public class ChapaDeAco : BlocoBioma
{
    protected override Color CorNoMapa => new(80, 76, 90);
    protected override int Poeira => DustID.Iron;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileMergeDirt[Type] = false;
        HitSound = SoundID.Tink;
        MineResist = 2f;
    }
}

public class TijoloDaForja : BlocoBioma
{
    protected override Color CorNoMapa => new(70, 50, 56);
    protected override int Poeira => DustID.Ash;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileMergeDirt[Type] = false;
        HitSound = SoundID.Tink;
        MineResist = 2f;
    }
}

// Grade de vapor: solta jatos de vapor para cima; o vapor esfria quem passa (barra de Calor).
public class GradeDeVapor : BlocoBioma
{
    protected override Color CorNoMapa => new(120, 120, 130);
    protected override int Poeira => DustID.Smoke;
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileMergeDirt[Type] = false;
        HitSound = SoundID.Tink;
        MineResist = 2f;
    }

    // jato visível de vez em quando (ciclo de 4 s: 1,5 s soprando)
    public static bool Soprando(int i) => (Main.GameUpdateCount + i * 37) % 240 < 90;

    public override void NearbyEffects(int i, int j, bool closer)
    {
        if (Main.dedServ || !closer || Main.tile[i, j - 1].HasTile || !Soprando(i))
            return;
        if (Main.rand.NextBool(2))
        {
            var d = Dust.NewDustDirect(new Vector2(i * 16, j * 16 - 8), 16, 4, DustID.Smoke, Main.rand.NextFloat(-0.4f, 0.4f), -Main.rand.NextFloat(4f, 7f), 120,
                new Color(230, 230, 240), 1.6f);
            d.noGravity = true;
        }
    }
}

public class MinerioAcoSemSol : MinerioBioma
{
    protected override Color CorNoMapa => new(200, 90, 50);
    protected override int Poeira => DustID.Torch;
    protected override Origem Origem => Origem.ForjaSemSol;
    protected override int Picareta => 110;

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.tileLighted[Type] = true;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        r = 0.3f; g = 0.1f; b = 0.03f;
    }
}

public class PedraCelestePartidaItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<PedraCelestePartida>(); }
public class NuvemEstreladaItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<NuvemEstrelada>(); }
public class VidroCelesteItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<VidroCeleste>(); }
public class TijoloEstelarItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<TijoloEstelar>(); }
public class RochaDeEscoriaItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<RochaDeEscoria>(); }
public class BasaltoRachadoItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<BasaltoRachado>(); }
public class ChapaDeAcoItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<ChapaDeAco>(); }
public class TijoloDaForjaItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<TijoloDaForja>(); }
public class GradeDeVaporItem : ItemBlocoBioma { protected override int Bloco => ModContent.TileType<GradeDeVapor>(); }

// ---------------------------------------------------------------- Bigorna Rachada (entrada da Forja Sem Sol)
// Fica nas cavernas profundas. Depois do primeiro chefe mecânico, clicar nela leva à Forja; dentro da Forja, traz de volta.
public class BigornaRachada : ModTile
{
    public override string Texture => "Ruptura/Content/Biomas/Blocos/BigornaRachada";
    public static LocalizedText Fria { get; private set; }

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileLavaDeath[Type] = false;
        Main.tileLighted[Type] = true;
        Main.tileSpelunker[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x2);
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.addTile(Type);
        AddMapEntry(new Color(255, 120, 50), CreateMapEntryName());
        DustType = DustID.Torch;
        MinPick = 9999;
        Fria = Mod.GetLocalization("Efeitos.BigornaFria");
    }

    public override bool CanKillTile(int i, int j, ref bool blockDamaged) => false;
    public override bool CanExplode(int i, int j) => false;

    // põe a bigorna direto nos blocos (canto de cima à esquerda em x0, y0), com chão de tijolo embaixo
    public static void Colocar(int x0, int y0)
    {
        int tipo = ModContent.TileType<BigornaRachada>(), tijolo = ModContent.TileType<TijoloDaForja>();
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 2; j++)
            {
                Tile t = Main.tile[x0 + i, y0 + j];
                t.ClearTile();
                t.HasTile = true;
                t.TileType = (ushort)tipo;
                t.TileFrameX = (short)(i * 18);
                t.TileFrameY = (short)(j * 18);
                t.LiquidAmount = 0;
            }
            Tile chao = Main.tile[x0 + i, y0 + 2];
            if (!chao.HasTile || !Main.tileSolid[chao.TileType])
                chao.ResetToType((ushort)tijolo);
        }
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        float p = 0.75f + 0.25f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 3f + i);
        r = 0.7f * p; g = 0.3f * p; b = 0.08f * p;
    }

    public override void MouseOver(int i, int j)
    {
        Player p = Main.LocalPlayer;
        p.noThrow = 2;
        p.cursorItemIconEnabled = true;
        p.cursorItemIconID = ItemID.MythrilAnvil;
    }

    public override bool RightClick(int i, int j)
    {
        if (SubworldLoader.Traveling)
            return true;
        bool dentro = false;
        try { dentro = SubworldLoader.IsActive<ForjaSemSol>(); } catch (Exception) { }
        if (dentro)
        {
            SoundEngine.PlaySound(SoundID.Item37, new Vector2(i * 16, j * 16));
            SubworldLoader.Exit();
            return true;
        }
        if (!NPC.downedMechBossAny)
        {
            Main.NewText(Fria.Value, 255, 140, 80);
            return true;
        }
        // 0.8.0: a Bigorna passou a ser o ponto de ancoragem da Fenda da Forja; ela não leva mais direto
        Main.NewText(Language.GetTextValue("Mods.Ruptura.Efeitos.AncoraForja"), 255, 140, 60);
        return true;
    }

    public override void NearbyEffects(int i, int j, bool closer)
    {
        if (Main.dedServ || !closer || !Main.rand.NextBool(10))
            return;
        Tile t = Main.tile[i, j];
        if (t.TileFrameY != 0)
            return;
        var d = Dust.NewDustDirect(new Vector2(i * 16, j * 16 - 4), 16, 6, DustID.Torch, 0f, -1.5f, 0, default, 1.2f);
        d.noGravity = true;
    }
}
