using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Common.Menu;

// Menu inicial animado da lore: o Véu rasgado sobre o vale, com os mesmos efeitos de tools/menu_previa.py.
// O fundo tem 640x360 e é desenhado cobrindo a tela; as máscaras de brilho são somadas por cima.
public class RupturaMenu : ModMenu
{
    private const string P = "Ruptura/Assets/Menu/";
    private const float Pulso = 7f;
    // Mistura aditiva pura (One, One). No Bunny Loader o BlendState é um objeto do jogo: criar com "new" no
    // inicializador estático dá ponteiro nulo. Cria na primeira vez que desenha, com reserva no Additive do jogo.
    private static string erroMenu;
    private static int chamadas, fins;
    public static string Diagnostico() => "chamadas=" + chamadas + " completos=" + fins + " erro=" + (erroMenu ?? "nenhum");
    // Brilhos somados sem depender do modo de mistura: no Bunny Loader o BlendState passado ao Begin não muda nada
    // e as máscaras (fundo preto opaco) cobriam a arte. Com AlphaBlend pré-multiplicado, uma cor com alfa 0 soma.
    private static BlendState Soma => BlendState.AlphaBlend;
    private static Color A0(Color c) => new Color((int)c.R, (int)c.G, (int)c.B, 0);

    // Partículas com fase fixa: posição calculada a partir do tempo, sem estado.
    private static readonly float[] FaiscaFase, FaiscaPer, FaiscaDx, MotaFase, MotaPer, MotaAmp, MotaQ, BrasaFase, BrasaPer, BrasaDx, EstrelaF, EstrelaP;
    private static readonly int[] MotaCol;

    static RupturaMenu()
    {
        var r = new Random(3);
        float U(float a, float b) => a + (float)r.NextDouble() * (b - a);
        FaiscaFase = new float[18]; FaiscaPer = new float[18]; FaiscaDx = new float[18];
        for (int i = 0; i < 18; i++) { FaiscaFase[i] = U(0, 1); FaiscaPer[i] = U(2.2f, 3.6f); FaiscaDx[i] = U(-6, 6); }
        BrasaFase = new float[8]; BrasaPer = new float[8]; BrasaDx = new float[8];
        for (int i = 0; i < 8; i++) { BrasaFase[i] = U(0, 1); BrasaPer[i] = U(1.2f, 2.2f); BrasaDx[i] = U(-4, 4); }
        int n = 46;
        MotaFase = new float[n]; MotaPer = new float[n]; MotaAmp = new float[n]; MotaQ = new float[n]; MotaCol = new int[n];
        for (int i = 0; i < n; i++) { MotaCol[i] = r.Next(MenuDados.Motas.Length); MotaFase[i] = U(0, 1); MotaPer[i] = U(5, 9); MotaAmp[i] = U(2, 6); MotaQ[i] = U(40, 90); }
        int e = MenuDados.Estrelas.Length;
        EstrelaF = new float[e]; EstrelaP = new float[e];
        for (int i = 0; i < e; i++) { EstrelaF[i] = U(0.2f, 0.9f); EstrelaP[i] = U(0, 1); }
    }

    public override string DisplayName => "Ruptura";
    public override Asset<Texture2D> Logo => ModContent.Request<Texture2D>(P + "logo");
    public override Asset<Texture2D> SunTexture => ModContent.Request<Texture2D>("Ruptura/Backgrounds/BlankPixel");
    public override Asset<Texture2D> MoonTexture => ModContent.Request<Texture2D>("Ruptura/Backgrounds/BlankPixel");
    public override int Music => MusicLoader.GetMusicSlot(Mod, "Assets/Musicas/menu_ruptura");
    public override ModSurfaceBackgroundStyle MenuBackgroundStyle => ModContent.GetInstance<FundoVazio>();

    private static Texture2D T(string n) => ModContent.Request<Texture2D>(P + n, AssetRequestMode.ImmediateLoad).Value;

    public override bool PreDrawLogo(SpriteBatch sb, ref Vector2 logoDrawCenter, ref float logoRotation, ref float logoScale, ref Color drawColor)
    {
        chamadas++;
        try { sb.End(); } catch (Exception e0) { erroMenu ??= "End inicial: " + e0.Message; }
        string etapa = "inicio";
        try
        {
        float t = (float)Main.timeForVisualEffects / 60f;
        float sw = Main.screenWidth, sh = Main.screenHeight;
        float s = Math.Max(sw / 640f, sh / 360f);
        Vector2 o = new((sw - 640f * s) / 2f, (sh - 360f * s) / 2f);
        Vector2 Tela(float x, float y) => o + new Vector2(x, y) * s;

        float fp = t % Pulso;
        float pulso = (float)(Math.Exp(-fp / 0.35) + 0.5 * Math.Exp(-((fp - 0.5f + Pulso) % Pulso) / 0.25));
        float resp = 0.5f + 0.5f * (float)Math.Sin(t * MathHelper.TwoPi / 3.5f);
        Texture2D px = Terraria.GameContent.TextureAssets.MagicPixel.Value;

        // 1) fundo e agulhas flutuando
        etapa = "fundo";
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);
        sb.Draw(T("base"), o, null, Color.White, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
        for (int i = 0; i < MenuDados.Agulhas.Length; i++)
        {
            float dy = (float)Math.Round(1.6 * Math.Sin(t * MathHelper.TwoPi / (4f + i * 0.7f) + i));
            float dx = (float)Math.Round(0.8 * Math.Sin(t * MathHelper.TwoPi / (6f + i) + i * 2));
            sb.Draw(T("agulha_" + i), Tela(MenuDados.Agulhas[i].X + dx, MenuDados.Agulhas[i].Y + dy), null, Color.White, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
        }
        sb.End();

        etapa = "brilhos";
        // 2) brilhos somados: borda do rasgo, costura dourada, fios, lava, cachoeiras, fogueira, estrelas e partículas
        sb.Begin(SpriteSortMode.Deferred, Soma, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);
        void Mascara(string n, float r, float g, float b, float k) =>
            sb.Draw(T(n), o, null, A0(new Color(Math.Clamp(r * k, 0, 1), Math.Clamp(g * k, 0, 1), Math.Clamp(b * k, 0, 1))), 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
        Mascara("m_borda", 0.55f, 0.35f, 0.75f, 0.18f + 0.12f * resp + 0.7f * pulso);
        Mascara("m_ouro", 0.6f, 0.45f, 0.2f, 0.12f + 0.1f * (float)Math.Sin(t * MathHelper.TwoPi / 2.3f) + 0.4f * pulso);
        Mascara("m_lava", 1f, 0.45f, 0.1f, 0.12f + 0.08f * (float)Math.Sin(t * 1.3f));
        float fl = 0.25f + 0.25f * (float)(Math.Sin(t * 23) * Math.Sin(t * 7.3)) + 0.1f * (float)Math.Sin(t * 41);
        Mascara("m_fogo", 0.8f, 0.5f, 0.1f, fl);
        Folha("fios_brilho", MenuDados.Fios, MenuDados.FiosQuadros, (int)(t * 0.6f * MenuDados.FiosQuadros), new Color(0.7f, 0.55f, 0.25f));
        Folha("cachoeira", MenuDados.Cachoeira, MenuDados.CachoeiraQuadros, (int)(t * 16f), new Color(0.14f, 0.16f, 0.22f));
        void Folha(string n, Rectangle area, int quadros, int q, Color c)
        {
            Texture2D tex = T(n);
            var src = new Rectangle(0, (q % quadros) * area.Height, area.Width, area.Height);
            sb.Draw(tex, Tela(area.X, area.Y), src, A0(c), 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
        }
        void Ponto(float x, float y, float r, float g, float b, float k)
        {
            if (k <= 0f) return;
            sb.Draw(px, new Rectangle((int)(o.X + (int)x * s), (int)(o.Y + (int)y * s), (int)Math.Ceiling(s), (int)Math.Ceiling(s)),
                A0(new Color(Math.Clamp(r * k, 0, 1), Math.Clamp(g * k, 0, 1), Math.Clamp(b * k, 0, 1))));
        }
        for (int i = 0; i < MenuDados.Estrelas.Length; i++)
        {
            float k = (float)Math.Pow(Math.Max(0, Math.Sin(t * MathHelper.TwoPi * EstrelaF[i] + EstrelaP[i] * 6.28f)), 3);
            Point e = MenuDados.Estrelas[i];
            Ponto(e.X, e.Y, 1, 1, 1, 0.7f * k);
            if (k > 0.8f) { Ponto(e.X + 1, e.Y, 1, 1, 1, 0.25f * k); Ponto(e.X - 1, e.Y, 1, 1, 1, 0.25f * k); Ponto(e.X, e.Y + 1, 1, 1, 1, 0.25f * k); Ponto(e.X, e.Y - 1, 1, 1, 1, 0.25f * k); }
        }
        for (int i = 0; i < BrasaFase.Length; i++)
        {
            float u = (t / BrasaPer[i] + BrasaFase[i]) % 1f;
            Ponto(167 + BrasaDx[i] * u + (float)Math.Sin(u * 9 + BrasaFase[i] * 6) * 2, 236 - u * 26, 1f, 0.6f, 0.2f, 1 - u);
        }
        for (int i = 0; i < FaiscaFase.Length; i++)
        {
            float u = (t / FaiscaPer[i] + FaiscaFase[i]) % 1f;
            Ponto(331 + FaiscaDx[i] * (1 - u) + (float)Math.Sin(u * 12 + FaiscaFase[i] * 6), 212 - u * 100, 1f, 0.85f, 0.45f, (float)Math.Sin(u * Math.PI));
        }
        for (int i = 0; i < MotaFase.Length; i++)
        {
            float u = (t / MotaPer[i] + MotaFase[i]) % 1f;
            Point c = MenuDados.Motas[MotaCol[i]];
            Ponto(c.X + (float)Math.Sin(u * 6.28f * 1.5f + MotaFase[i] * 6) * MotaAmp[i], c.Y + 2 + u * MotaQ[i], 0.9f, 0.75f, 0.35f, (float)Math.Sin(u * Math.PI) * 0.9f);
        }
        sb.End();

        etapa = "nevoa";
        // 3) névoa no vale, em duas velocidades
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointWrap, DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);
        Nevoa("nevoa1", 205, 3f, 0.22f, new Color(0.42f, 0.32f, 0.62f));
        Nevoa("nevoa2", 262, 6.5f, 0.18f, new Color(0.35f, 0.25f, 0.5f));
        void Nevoa(string n, int y0, float vel, float a, Color c)
        {
            int sh2 = (int)(t * vel) % 640;
            sb.Draw(T(n), Tela(0, y0), new Rectangle(sh2, 0, 640, 70), c * a, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
        }
        sb.End();

        etapa = "halos";
        // 4) halos suaves e clarão do pulso
        sb.Begin(SpriteSortMode.Deferred, Soma, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);
        const float hk = 0.55f;
        Mascara("h_borda", 0.6f, 0.3f, 0.9f, hk * (0.35f + 0.9f * pulso));
        Mascara("h_ouro", 0.8f, 0.6f, 0.25f, hk * (0.3f + 0.1f * (float)Math.Sin(t * 9) + 0.6f * pulso));
        Mascara("h_horizonte", 0.6f, 0.2f, 0.7f, hk * (0.25f + 0.15f * (float)Math.Sin(t * 2.1f) + 0.5f * pulso));
        Mascara("h_lava", 0.6f, 0.18f, 0.02f, hk * (0.35f + 0.1f * (float)Math.Sin(t * 1.7f)));
        Mascara("h_fogo", 0.9f, 0.45f, 0.1f, hk * (0.45f + 0.25f * fl));
        sb.Draw(px, new Rectangle(0, 0, (int)sw, (int)sh), A0(new Color(0.35f * 0.07f * pulso, 0.15f * 0.07f * pulso, 0.5f * 0.07f * pulso)));
        sb.End();

        etapa = "logo";
        // 5) logo no alto, balançando, com a fenda violeta acesa
        Texture2D logo = T("logo");
        float ls = 2f * s / 3f;   // na tela de 1080 linhas o logo fica a 2x
        Vector2 lpos = new(sw / 2f - logo.Width * ls / 2f, 40f * s / 3f + 6f * s / 3f * (float)Math.Sin(t * MathHelper.TwoPi / 4.5f));
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);
        sb.Draw(logo, lpos, null, Color.White, 0f, Vector2.Zero, ls, SpriteEffects.None, 0f);
        sb.End();
        sb.Begin(SpriteSortMode.Deferred, Soma, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);
        Vector2 lp2 = lpos - new Vector2(MenuDados.LogoPad) * ls;
        float kb = 0.15f + 0.6f * pulso, kh = 0.25f + 0.15f * resp + 0.8f * pulso;
        sb.Draw(T("logo_brilho"), lp2, null, A0(new Color(Math.Min(1, 0.5f * kb), Math.Min(1, 0.25f * kb), Math.Min(1, 0.7f * kb))), 0f, Vector2.Zero, ls, SpriteEffects.None, 0f);
        sb.Draw(T("logo_halo"), lp2, null, A0(new Color(Math.Min(1, 0.5f * kh), Math.Min(1, 0.2f * kh), Math.Min(1, 0.7f * kh))), 0f, Vector2.Zero, ls, SpriteEffects.None, 0f);
        sb.End();

        fins++;
        }
        catch (Exception e)
        {
            try { sb.End(); } catch (Exception) { }
            string msg = "Menu Ruptura (" + etapa + "): " + e.GetType().Name + " " + e.Message;
            if (erroMenu == null) { erroMenu = msg; Ruptura.Instance?.Logger.Error(msg + "\n" + e); }
        }
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, Main.UIScaleMatrix);
        if (erroMenu != null)
            Terraria.Utils.DrawBorderString(sb, erroMenu, new Vector2(12, Main.screenHeight / Main.UIScale - 60), Color.OrangeRed, 0.8f);
        drawColor = Color.White;
        Main.time = 27000; Main.dayTime = true;
        return false;
    }
}

// Fundo vazio: some com o paralaxe do jogo base atrás do menu.
public class FundoVazio : ModSurfaceBackgroundStyle
{
    private const string Vazio = "Ruptura/Backgrounds/BlankPixel";
    public override void ModifyFarFades(float[] fades, float transitionSpeed)
    {
        for (int i = 0; i < fades.Length; i++)
            fades[i] = i == Slot ? Math.Min(1f, fades[i] + transitionSpeed) : Math.Max(0f, fades[i] - transitionSpeed);
    }
    public override int ChooseFarTexture() => BackgroundTextureLoader.GetBackgroundSlot(Vazio);
    public override int ChooseMiddleTexture() => BackgroundTextureLoader.GetBackgroundSlot(Vazio);
    public override int ChooseCloseTexture(ref float scale, ref double parallax, ref float a, ref float b) => BackgroundTextureLoader.GetBackgroundSlot(Vazio);
    public override bool PreDrawCloseBackground(SpriteBatch spriteBatch) => false;
}
