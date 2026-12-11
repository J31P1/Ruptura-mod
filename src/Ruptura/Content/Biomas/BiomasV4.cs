using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Common.Musica;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Biomas;

// Atalhos dos lugares da V4.
public static class BiomasV4
{
    public static bool NaFloresta(Player p) => p.InModBiome<FlorestaPetrificada>();
}

public class ContagemBiomasV4 : ModSystem
{
    public static int Floresta;

    public override void TileCountsAvailable(ReadOnlySpan<int> c)
    {
        Floresta = c[ModContent.TileType<TerraPetrificada>()] + c[ModContent.TileType<PedraPetrificada>()]
                 + c[ModContent.TileType<MusgoPetrificado>()] + c[ModContent.TileType<TroncoPetrificado>()]
                 + c[ModContent.TileType<CopaPetrificada>()] + c[ModContent.TileType<MinerioAmbarFossil>()]
                 + c[ModContent.TileType<TijoloRunico>()];
    }
}

// Floresta Petrificada: um trecho de floresta da superfície que vira pedra depois da Plantera.
public class FlorestaPetrificada : ModBiome
{
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
    public override int Music => Trilha.Slot("bioma_floresta", MusicID.Eerie);
    public override string BestiaryIcon => "Ruptura/Content/Biomas/Blocos/MinerioAmbarFossil_Item";
    public override string BackgroundPath => "Ruptura/Content/Biomas/Fundos/FlorestaLonge";
    public override Color? BackgroundColor => new Color(190, 160, 110);

    public override bool IsBiomeActive(Player player) => ContagemBiomasV4.Floresta >= 180;
}

// Fundo da Floresta: céu de névoa âmbar ao longe, troncos retorcidos no meio e raízes com âmbar na frente.
[Autoload(Side = ModSide.Client)]
public class FundoBiomaV4System : ModSystem
{
    static float floresta;
    static bool desenhou;

    public override void Load()
    {
        On_Main.DrawSurfaceBG += (orig, self) => { orig(self); Desenhar(); };
    }

    public override void PostUpdateEverything()
    {
        if (Main.gameMenu)
            return;
        Player p = Main.LocalPlayer;
        bool dentro = BiomasV4.NaFloresta(p) && p.Center.Y < (Main.worldSurface + 30) * 16f;
        floresta = MathHelper.Clamp(floresta + (dentro ? 0.02f : -0.02f), 0f, 1f);
    }

    public override void PostDrawTiles() => desenhou = false;

    static Texture2D T(string n) => ModContent.Request<Texture2D>("Ruptura/Content/Biomas/Fundos/" + n, AssetRequestMode.ImmediateLoad).Value;

    static void Desenhar()
    {
        if (Main.gameMenu || desenhou || floresta <= 0.01f)
            return;
        desenhou = true;
        float chefe = FundoChefeSystem.Opacidade;
        if (chefe > 0.6f)
            return;
        float a = floresta * (1f - chefe);
        try
        {
            Color ceu = Main.ColorOfTheSkies;
            float b = Math.Max(0.32f, (ceu.R + ceu.G + ceu.B) / 765f * 1.15f);
            Color luz = new Color(b, b, b * 0.96f);
            Texture2D longe = T("FlorestaLonge");
            float s = Math.Max(Main.screenWidth / (float)longe.Width, Main.screenHeight / (float)longe.Height) * 1.15f;
            Vector2 c = new Vector2(Main.screenWidth, Main.screenHeight) / 2f
                      - new Vector2((Main.screenPosition.X * 0.02f) % 80f - 40f, (Main.screenPosition.Y * 0.02f) % 50f - 25f);
            Main.spriteBatch.Draw(longe, c, null, luz * a, 0f, longe.Size() / 2f, s, SpriteEffects.None, 0f);
            global::Ruptura.Common.Systems.RupturaNoCeu.NoCeu(Main.spriteBatch, a);
            Camada(T("FlorestaMeio"), 0.08f, a, luz, 0.72f, 0.52f);
            Camada(T("FlorestaPerto"), 0.16f, a, luz, 0.56f, 0.8f);
        }
        catch (Exception)
        {
            floresta = 0f;
        }
    }

    // camada repetida na horizontal, com o centro vertical em "meio" (fração da tela)
    static void Camada(Texture2D t, float paralaxe, float opac, Color luz, float altura, float meio)
    {
        float s = Main.screenHeight * altura / t.Height;
        float w = t.Width * s;
        float x = -((Main.screenPosition.X * paralaxe) % w);
        if (x > 0) x -= w;
        float y = Main.screenHeight * meio - t.Height * s / 2f;
        for (; x < Main.screenWidth; x += w - 1)
            Main.spriteBatch.Draw(t, new Vector2(x, y), null, luz * opac, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
    }
}
