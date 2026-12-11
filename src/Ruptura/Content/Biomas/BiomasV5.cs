using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Common.Musica;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Biomas;

public class ContagemBiomasV5 : ModSystem
{
    public static int Tear;

    public override void TileCountsAvailable(ReadOnlySpan<int> c)
    {
        Tear = c[ModContent.TileType<TecidoDoTear>()] + c[ModContent.TileType<PedraDoTear>()] + c[ModContent.TileType<TramaCarmesim>()]
             + c[ModContent.TileType<TijoloDePrata>()] + c[ModContent.TileType<PorcelanaDoTear>()];
        int fio = MineriosChefes.Tile(Origem.TearVazio);
        if (fio > 0) Tear += c[fio];
    }
}

// Tear Vazio: o lugar fora do Véu onde Ilvane começou o tecido novo. Aparece no alto do céu quando o Senhor da Lua cai:
// ilhas de pedra do vazio forradas de tecido, presas umas às outras por fios, com o Tribunal de Porcelana no meio.
public class TearVazio : ModBiome
{
    public static bool NoTear(Player p) => p.InModBiome<TearVazio>();

    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
    public override int Music => Trilha.Slot("bioma_tear", MusicID.SpaceNight);
    public override string BestiaryIcon => "Ruptura/Content/Biomas/Blocos/TecidoDoTear_Item";
    public override string BackgroundPath => "Ruptura/Content/Biomas/Fundos/TearLonge";
    public override Color? BackgroundColor => new Color(120, 90, 190);

    // 0.8.0: dentro da dimensão do Tear, é Tear em todo lugar
    static bool NaDimensao()
    {
        try { return SubworldLoader.IsActive<global::Ruptura.Content.Subworlds.TearDimensao>(); }
        catch (Exception) { return false; }
    }

    public override bool IsBiomeActive(Player player) =>
        NaDimensao() || (ContagemBiomasV5.Tear >= 160 && player.Center.Y < Main.worldSurface * 16f * 0.6f);
}

// O Tear puxa de leve: quem está lá cai mais devagar (fora do Véu não há chão para onde cair).
public class TearPlayer : ModPlayer
{
    public override void PreUpdateMovement()
    {
        if (!TearVazio.NoTear(Player) || Player.mount.Active) return;
        Player.gravity *= 0.7f;
        Player.maxFallSpeed *= 0.8f;
    }
}

// Fundo do Tear: o vazio estrelado ao longe, os teares suspensos no meio e as tramas rasgadas na frente.
[Autoload(Side = ModSide.Client)]
public class FundoBiomaV5System : ModSystem
{
    static float tear;
    static bool desenhou;

    public override void Load()
    {
        On_Main.DrawSurfaceBG += (orig, self) => { orig(self); Desenhar(); };
    }

    public override void PostUpdateEverything()
    {
        if (Main.gameMenu)
            return;
        tear = MathHelper.Clamp(tear + (TearVazio.NoTear(Main.LocalPlayer) ? 0.02f : -0.02f), 0f, 1f);
    }

    public override void PostDrawTiles() => desenhou = false;

    static Texture2D T(string n) => ModContent.Request<Texture2D>("Ruptura/Content/Biomas/Fundos/" + n, AssetRequestMode.ImmediateLoad).Value;

    static void Desenhar()
    {
        if (Main.gameMenu || desenhou || tear <= 0.01f)
            return;
        desenhou = true;
        float chefe = FundoChefeSystem.Opacidade;
        if (chefe > 0.6f)
            return;
        float a = tear * (1f - chefe);
        try
        {
            // fora do Véu não há dia nem noite: o fundo tem a sua própria luz
            Color luz = new Color(0.92f, 0.9f, 1f);
            Texture2D longe = T("TearLonge");
            float s = Math.Max(Main.screenWidth / (float)longe.Width, Main.screenHeight / (float)longe.Height) * 1.15f;
            Vector2 c = new Vector2(Main.screenWidth, Main.screenHeight) / 2f
                      - new Vector2((Main.screenPosition.X * 0.02f) % 80f - 40f, (Main.screenPosition.Y * 0.02f) % 50f - 25f);
            Main.spriteBatch.Draw(longe, c, null, luz * a, 0f, longe.Size() / 2f, s, SpriteEffects.None, 0f);
            global::Ruptura.Common.Systems.RupturaNoCeu.NoCeu(Main.spriteBatch, a);
            Camada(T("TearMeio"), 0.07f, a, luz, 0.78f, 0.5f);
            Camada(T("TearPerto"), 0.15f, a * 0.9f, luz, 0.6f, 0.78f);
        }
        catch (Exception)
        {
            tear = 0f;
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
