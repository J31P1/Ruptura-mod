using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Common.Musica;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Ruptura.Content.Biomas;

// Atalhos dos lugares da V3.
public static class BiomasV3
{
    public static bool NaCicatriz(Player p) => p.InModBiome<CicatrizCeleste>();

    public static bool NaForja()
    {
        try { return SubworldLoader.IsActive<ForjaSemSol>(); }
        catch (Exception) { return false; }
    }
}

public class ContagemBiomasV3 : ModSystem
{
    public static int Cicatriz;

    public override void TileCountsAvailable(ReadOnlySpan<int> c)
    {
        Cicatriz = c[ModContent.TileType<PedraCelestePartida>()] + c[ModContent.TileType<NuvemEstrelada>()]
                 + c[ModContent.TileType<VidroCeleste>()] + c[ModContent.TileType<MinerioCelestita>()] + c[ModContent.TileType<TijoloEstelar>()];
    }
}

// Cicatriz Celeste: ilhas rachadas no céu, criadas quando a Parede de Carne cai.
public class CicatrizCeleste : ModBiome
{
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
    public override int Music => ChuvaDeEstilhacos.Ativa ? Trilha.Slot("evento_chuva_estilhacos", MusicID.SpaceDay) : Trilha.Slot("bioma_cicatriz", MusicID.SpaceDay);
    public override string BestiaryIcon => "Ruptura/Content/Biomas/Blocos/MinerioCelestita_Item";
    public override string BackgroundPath => "Ruptura/Content/Biomas/Fundos/CicatrizLonge";
    public override Color? BackgroundColor => new Color(120, 140, 220);

    public override bool IsBiomeActive(Player player) =>
        ContagemBiomasV3.Cicatriz >= 120 && player.Center.Y < Main.worldSurface * 16f * 0.55f;
}

// A dimensão inteira conta como bioma, para a música e o bestiário.
public class ForjaSemSolBioma : ModBiome
{
    public override SceneEffectPriority Priority => SceneEffectPriority.BossLow;
    public override int Music => Trilha.Slot("dim_forja", MusicID.Underworld);
    public override string BestiaryIcon => "Ruptura/Content/Biomas/Buffs/Calor";
    public override string BackgroundPath => "Ruptura/Content/Biomas/Fundos/Forja";
    public override Color? BackgroundColor => new Color(230, 120, 60);

    public override bool IsBiomeActive(Player player) => BiomasV3.NaForja();
}

// Superaquecido: a barra de Calor encheu. Queima forte até esfriar.
public class Superaquecido : ModBuff
{
    public override string Texture => "Ruptura/Content/Biomas/Buffs/Calor";
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
        BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
    }

    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<ForjaPlayer>().Superaquecido = true;
}

// Gravidade baixa na Cicatriz e barra de Calor na Forja.
// Calor: sobe devagar em toda a Forja, rápido perto de lava e do basalto rachado; o vapor das grades e a água esfriam.
// Com o Calor cheio o jogador fica Superaquecido (queimadura forte) até a barra voltar abaixo da metade.
public class ForjaPlayer : ModPlayer
{
    public const float Max = 100f;
    public float Calor;
    public bool Superaquecido;
    float somar;

    public override void ResetEffects() => Superaquecido = false;

    public void SomarCalor(float q) => somar += q;

    public override void PreUpdateMovement()
    {
        if (BiomasV3.NaCicatriz(Player) && !Player.mount.Active)
        {
            Player.gravity *= 0.55f;
            Player.maxFallSpeed *= 0.7f;
            // aterrissar em nuvem estrelada não machuca
            int px = (int)(Player.Center.X / 16f), py = (int)((Player.position.Y + Player.height + 8f + Player.velocity.Y) / 16f);
            if (WorldGen.InWorld(px, py, 2))
            {
                Tile t = Main.tile[px, py];
                if (t.HasTile && t.TileType == ModContent.TileType<NuvemEstrelada>())
                    Player.noFallDmg = true;
            }
        }
    }

    public override void PostUpdate()
    {
        if (!BiomasV3.NaForja())
        {
            Calor = Math.Max(0f, Calor - 1f);
            somar = 0f;
            return;
        }
        // luz ambiente: a Forja não tem sol, mas o metal derretido clareia tudo de leve
        if (!Main.dedServ && Player.whoAmI == Main.myPlayer)
        {
            float x0 = Main.screenPosition.X - 96f, y0 = Main.screenPosition.Y - 96f;
            float x1 = x0 + Main.screenWidth + 192f, y1 = y0 + Main.screenHeight + 192f;
            for (float x = x0; x <= x1; x += 80f)
                for (float y = y0; y <= y1; y += 80f)
                    Lighting.AddLight(new Vector2(x, y), 0.46f, 0.33f, 0.24f);
        }
        float d = 0.012f + somar;
        somar = 0f;
        // lava por perto (amostra de 9x7 blocos)
        int cx = (int)(Player.Center.X / 16f), cy = (int)(Player.Center.Y / 16f), lava = 0;
        for (int x = cx - 4; x <= cx + 4; x += 2)
            for (int y = cy - 3; y <= cy + 3; y += 2)
                if (WorldGen.InWorld(x, y, 2) && Main.tile[x, y].LiquidAmount > 0 && Main.tile[x, y].LiquidType == LiquidID.Lava)
                    lava++;
        d += Math.Min(0.22f, lava * 0.02f);
        if (Player.lavaWet) d += 0.5f;
        if (Player.wet && !Player.lavaWet) d -= 0.9f;
        // vapor: uma grade soprando logo abaixo (até 8 blocos)
        int grade = ModContent.TileType<GradeDeVapor>();
        for (int y = cy; y <= cy + 8; y++)
        {
            if (!WorldGen.InWorld(cx, y, 2)) break;
            Tile t = Main.tile[cx, y];
            if (t.HasTile && t.TileType == grade)
            {
                if (GradeDeVapor.Soprando(cx)) d -= 1.6f;
                break;
            }
            if (t.HasTile && Main.tileSolid[t.TileType]) break;
        }
        if (Player.HasBuff(BuffID.ObsidianSkin) || Player.lavaImmune) d *= 0.5f;
        Calor = MathHelper.Clamp(Calor + d, 0f, Max);
        if (Calor >= Max)
            Player.AddBuff(ModContent.BuffType<Superaquecido>(), 2);
        else if (Player.HasBuff(ModContent.BuffType<Superaquecido>()) && Calor > Max * 0.5f)
            Player.AddBuff(ModContent.BuffType<Superaquecido>(), 2);
        if (!Main.dedServ && Calor > 70f && Main.rand.NextBool(6))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.Torch, 0f, -2f, 0, default, 1.1f).noGravity = true;
    }

    public override void UpdateBadLifeRegen()
    {
        if (!Superaquecido)
            return;
        if (Player.lifeRegen > 0) Player.lifeRegen = 0;
        Player.lifeRegenTime = 0;
        Player.lifeRegen -= 40;
    }

    public override void OnEnterWorld() => Calor = 0f;
    public override void UpdateDead() => Calor = 0f;
}

// Chuva de Estilhaços (Cicatriz Celeste): pedaços do céu caem e deixam minério onde batem.
// Começa sozinha de vez em quando com alguém na Cicatriz e dura 90 segundos.
public class ChuvaDeEstilhacos : ModSystem
{
    public static int Tempo;
    public static bool Ativa => Tempo > 0;
    public static LocalizedText Comeca { get; private set; }

    public override void SetStaticDefaults() => Comeca = Mod.GetLocalization("Efeitos.ChuvaEstilhacos");

    public override void ClearWorld() => Tempo = 0;

    public static void Iniciar(int ticks = 5400)
    {
        Tempo = ticks;
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.WorldData);
        if (Main.netMode != NetmodeID.Server)
            Main.NewText(Comeca.Value, 140, 200, 255);
    }

    public override void PostUpdateWorld()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Main.hardMode)
            return;
        bool alguem = false;
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player p = Main.player[i];
            if (p.active && !p.dead && BiomasV3.NaCicatriz(p))
            {
                alguem = true;
                if (Ativa && Main.rand.NextBool(9))
                {
                    Vector2 de = new Vector2(p.Center.X + Main.rand.NextFloat(-900f, 900f), p.Center.Y - 700f);
                    Vector2 v = new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(9f, 13f));
                    int dano = Main.expertMode ? 40 : 60;
                    Projectile.NewProjectile(new Terraria.DataStructures.EntitySource_WorldEvent(), de, v, ModContent.ProjectileType<EstilhacoDoCeu>(), dano, 2f, Main.myPlayer);
                }
            }
        }
        if (Ativa)
            Tempo--;
        else if (alguem && Main.rand.NextBool(28000))
            Iniciar();
    }
}

public class EstilhacoDoCeu : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 22;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 400;
        Projectile.tileCollide = false;
        Projectile.extraUpdates = 1;
    }

    // ai[0] == 1: brasa da Tempestade de Fuligem (mesmo projétil, outra cor e outro efeito)
    bool Brasa => Projectile.ai[0] == 1f;

    public override void AI()
    {
        Projectile.rotation = Projectile.velocity.ToRotation();
        Projectile.localAI[0]++;
        // só bate em blocos depois de sair da área de onde nasceu
        Projectile.tileCollide = Projectile.localAI[0] > 40;
        if (Brasa)
        {
            Lighting.AddLight(Projectile.Center, 0.8f, 0.4f, 0.1f);
            if (!Main.dedServ && Main.rand.NextBool(2))
                Dust.NewDustPerfect(Projectile.Center, DustID.Torch, -Projectile.velocity * 0.2f, 0, default, 1.4f).noGravity = true;
            return;
        }
        Lighting.AddLight(Projectile.Center, 0.2f, 0.5f, 0.8f);
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustPerfect(Projectile.Center, DustID.BlueCrystalShard, -Projectile.velocity * 0.2f, 0, default, 1.1f).noGravity = true;
    }

    public override bool OnTileCollide(Vector2 oldVelocity) => true;

    public override void OnKill(int timeLeft)
    {
        if (!Main.dedServ)
        {
            SoundEngine.PlaySound(Brasa ? SoundID.Item20 : SoundID.Item27, Projectile.Center);
            for (int i = 0; i < 14; i++)
                Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, Brasa ? DustID.Torch : DustID.BlueCrystalShard, Main.rand.NextFloat(-4f, 4f), -Main.rand.NextFloat(1f, 5f));
        }
        if (Main.netMode == NetmodeID.MultiplayerClient || timeLeft <= 0 || !Main.rand.NextBool(3))
            return;
        int minerio = Registro.ItemDaOrigem(Brasa ? Origem.ForjaSemSol : Origem.CicatrizCeleste, Tipo.Minerio);
        if (minerio > 0)
            Item.NewItem(Projectile.GetSource_FromThis(), Projectile.Hitbox, minerio, Main.rand.Next(1, 3));
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info)
    {
        if (Brasa)
            target.AddBuff(BuffID.OnFire, 240);
        else
            target.AddBuff(ModContent.BuffType<Estilhaco>(), 240);
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        Vector2 c = Projectile.Center - Main.screenPosition;
        Texture2D feixe = ModContent.Request<Texture2D>("Ruptura/Content/NPCs/Chefes/LuaRestaurada/Feixe", AssetRequestMode.ImmediateLoad).Value;
        Color rastro = (Brasa ? new Color(255, 140, 50, 0) : new Color(120, 200, 255, 0)) * 0.7f;
        Main.spriteBatch.Draw(feixe, c, null, rastro, Projectile.rotation + MathHelper.Pi, new Vector2(0f, feixe.Height / 2f),
            new Vector2(140f / feixe.Width, 14f / feixe.Height), SpriteEffects.None, 0f);
        UtilV2.Brilho(Projectile.Center, 26f, (Brasa ? new Color(255, 170, 80) : new Color(160, 220, 255)) * 0.8f);
        return false;
    }
}

// ---------------------------------------------------------------- fundos e barra de Calor
[Autoload(Side = ModSide.Client)]
public class FundoBiomaV3System : ModSystem
{
    static float cicatriz, forja, chuva;
    static bool desenhou;

    public override void Load()
    {
        On_Main.DrawSurfaceBG += (orig, self) => { orig(self); Desenhar(); };
        On_Main.DrawBackground += (orig, self) => { orig(self); Desenhar(); };
    }

    public override void PostUpdateEverything()
    {
        if (Main.gameMenu)
            return;
        Player p = Main.LocalPlayer;
        bool naC = BiomasV3.NaCicatriz(p);
        cicatriz = MathHelper.Clamp(cicatriz + (naC ? 0.02f : -0.02f), 0f, 1f);
        forja = MathHelper.Clamp(forja + (BiomasV3.NaForja() ? 0.05f : -0.05f), 0f, 1f);
        chuva = MathHelper.Clamp(chuva + (naC && ChuvaDeEstilhacos.Ativa ? 0.01f : -0.01f), 0f, 1f);
    }

    public override void PostDrawTiles() => desenhou = false;

    static Texture2D T(string n) => ModContent.Request<Texture2D>("Ruptura/Content/Biomas/Fundos/" + n, AssetRequestMode.ImmediateLoad).Value;

    static void Desenhar()
    {
        if (Main.gameMenu || desenhou || (cicatriz <= 0.01f && forja <= 0.01f))
            return;
        desenhou = true;
        float chefe = FundoChefeSystem.Opacidade;
        if (chefe > 0.6f)
            return;
        float k = 1f - chefe;
        try
        {
            if (forja > 0.01f)
                Cobrir(T("Forja"), forja * k * 0.95f, 0.03f);
            else
            {
                Color ceu = Main.ColorOfTheSkies;
                float b = Math.Max(0.35f, (ceu.R + ceu.G + ceu.B) / 765f * 1.2f);
                Color luz = new Color(b, b, Math.Min(1f, b * 1.05f));
                Cobrir(T("CicatrizLonge"), cicatriz * k * (1f - chuva), 0.02f, luz);
                // a ruptura já está pintada neste céu: ela só ganha movimento
                Onde(0.02f, out Vector2 cc, out float sc);
                global::Ruptura.Common.Systems.RupturaNoCeu.Animar(Main.spriteBatch, "Ruptura/Content/Biomas/Fundos/CicatrizLonge_Anim", 297, 99, 47, 0, cc, sc, cicatriz * k * (1f - chuva));
                if (chuva > 0.01f)
                {
                    Cobrir(T("EventoChuvaEstilhacos"), cicatriz * k * chuva, 0.02f);
                    global::Ruptura.Common.Systems.RupturaNoCeu.Raios(Main.spriteBatch, cc, sc, cicatriz * k * chuva);
                }
                Camada(T("CicatrizMeio"), 0.08f, cicatriz * k, luz, 0.7f, 0.45f);
                Camada(T("CicatrizPerto"), 0.16f, cicatriz * k, luz, 0.6f, 0.75f);
            }
        }
        catch (Exception)
        {
            cicatriz = forja = 0f;
        }
    }

    // centro e escala com que um fundo de 344x192 cobre a tela (todas as pinturas têm esse tamanho)
    static void Onde(float paralaxe, out Vector2 c, out float s)
    {
        s = Math.Max(Main.screenWidth / 344f, Main.screenHeight / 192f) * 1.15f;
        c = new Vector2(Main.screenWidth, Main.screenHeight) / 2f
          - new Vector2((Main.screenPosition.X * paralaxe) % 80f - 40f, (Main.screenPosition.Y * paralaxe) % 50f - 25f);
    }

    static void Cobrir(Texture2D t, float a, float paralaxe, Color? luz = null)
    {
        Onde(paralaxe, out Vector2 c, out float s);
        Main.spriteBatch.Draw(t, c, null, (luz ?? Color.White) * a, 0f, t.Size() / 2f, s, SpriteEffects.None, 0f);
    }

    // camada repetida na horizontal, com o centro vertical em "meio" (fração da tela)
    static void Camada(Texture2D t, float paralaxe, float opac, Color luz, float altura, float meio)
    {
        float s = Main.screenHeight * altura / t.Height;
        float w = t.Width * s;
        float x = -((Main.screenPosition.X * paralaxe) % w);
        if (x > 0) x -= w;
        float y = Main.screenHeight * meio - t.Height * s / 2f + (float)Math.Sin(Main.GlobalTimeWrappedHourly * 0.4f) * 6f;
        for (; x < Main.screenWidth; x += w - 1)
            Main.spriteBatch.Draw(t, new Vector2(x, y), null, luz * opac, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
    }
}

[Autoload(Side = ModSide.Client)]
public class BarraDeCalorSystem : ModSystem
{
    public override void ModifyInterfaceLayers(System.Collections.Generic.List<Terraria.UI.GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(l => l.Name.Equals("Vanilla: Resource Bars"));
        if (index == -1)
            return;
        layers.Insert(index, new Terraria.UI.LegacyGameInterfaceLayer("Ruptura: Calor", Desenhar, Terraria.UI.InterfaceScaleType.UI));
    }

    static bool Desenhar()
    {
        if (!BiomasV3.NaForja() || Main.LocalPlayer.dead)
            return true;
        var fp = Main.LocalPlayer.GetModPlayer<ForjaPlayer>();
        const int W = 160, H = 12;
        int x = Main.screenWidth / 2 - W / 2, y = 70;
        Texture2D px = TextureAssets.MagicPixel.Value;
        Main.spriteBatch.Draw(px, new Rectangle(x - 2, y - 2, W + 4, H + 4), new Color(15, 8, 6, 210));
        float q = fp.Calor / ForjaPlayer.Max;
        Color cor = Color.Lerp(new Color(255, 200, 80), new Color(255, 50, 20), q);
        if (fp.Superaquecido)
            cor = Color.Lerp(cor, Color.White, 0.3f + 0.3f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 12f));
        Main.spriteBatch.Draw(px, new Rectangle(x, y, (int)(W * q), H), cor);
        Texture2D ic = ModContent.Request<Texture2D>("Ruptura/Content/Biomas/Buffs/Calor", AssetRequestMode.ImmediateLoad).Value;
        Main.spriteBatch.Draw(ic, new Vector2(x - 26, y + H / 2), null, Color.White, 0f, ic.Size() / 2f, 22f / ic.Width, SpriteEffects.None, 0f);
        if (new Rectangle(x - 36, y - 4, W + 40, H + 8).Contains(Main.mouseX, Main.mouseY))
            Main.instance.MouseText(Language.GetTextValue("Mods.Ruptura.Efeitos.Calor", (int)fp.Calor));
        return true;
    }
}
