using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Historia;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace Ruptura.Common.UI;

// Tela de leitura dos cadernos: painel de papel escuro no meio da tela, com setas para virar a página
// e um X para fechar. Funciona com toque (o toque vira clique do mouse no celular).
public static class LeituraUI
{
    public static int Livro = -1;
    static int pagina;

    public static bool Aberto => Livro >= 0;

    public static void Abrir(int livro)
    {
        Livro = Math.Clamp(livro, 0, Livros.Total - 1);
        pagina = 0;
    }

    public static void Fechar()
    {
        if (Livro >= 0) SoundEngine.PlaySound(SoundID.MenuClose);
        Livro = -1;
    }

    static bool Clicou(Rectangle r)
    {
        return r.Contains(Main.MouseScreen.ToPoint()) && Main.mouseLeft && Main.mouseLeftRelease;
    }

    internal static void Desenhar(SpriteBatch sb)
    {
        if (Livro < 0) return;
        Player p = Main.LocalPlayer;
        if (Main.gameMenu || p.dead) { Livro = -1; return; }
        // Esc também fecha o caderno
        if (Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Escape)) { Fechar(); return; }

        string[] paginas = Livros.Paginas[Livro];
        pagina = Math.Clamp(pagina, 0, paginas.Length - 1);

        float telaL = Main.screenWidth / Main.UIScale, telaA = Main.screenHeight / Main.UIScale;
        int L = (int)Math.Min(620f, telaL * 0.86f), A = (int)Math.Min(440f, telaA * 0.78f);
        var painel = new Rectangle((int)(telaL / 2f - L / 2f), (int)(telaA / 2f - A / 2f), L, A);
        var px = TextureAssets.MagicPixel.Value;

        // sombra, papel e costura dourada da borda
        sb.Draw(px, new Rectangle(painel.X + 6, painel.Y + 8, L, A), Color.Black * 0.45f);
        sb.Draw(px, painel, new Color(36, 30, 38));
        sb.Draw(px, new Rectangle(painel.X + 6, painel.Y + 6, L - 12, A - 12), new Color(52, 44, 50));
        Color ouro = new(255, 215, 120);
        for (int x = painel.X + 10; x < painel.Right - 10; x += 14)
        {
            sb.Draw(px, new Rectangle(x, painel.Y + 3, 7, 2), ouro * 0.8f);
            sb.Draw(px, new Rectangle(x, painel.Bottom - 5, 7, 2), ouro * 0.8f);
        }

        if (painel.Contains(Main.MouseScreen.ToPoint())) p.mouseInterface = true;

        float escala = telaL < 900 ? 0.88f : 1f;
        string titulo = "Caderno " + (Livro + 1) + " — " + Livros.Titulos[Livro];
        Utils.DrawBorderString(sb, titulo, new Vector2(painel.X + 22, painel.Y + 18), ouro, 1.1f * escala);
        Utils.DrawBorderString(sb, "Oren, o Remendeiro", new Vector2(painel.X + 22, painel.Y + 44 * escala), new Color(170, 160, 175), 0.8f * escala);

        List<string> linhas = Dialogo.Quebrar(paginas[pagina], L - 50, escala);
        float y = painel.Y + 76 * escala;
        float passo = 25f * escala;
        foreach (string l in linhas)
        {
            if (y > painel.Bottom - 62) break;
            Utils.DrawBorderString(sb, l, new Vector2(painel.X + 26, y), new Color(235, 228, 215), escala);
            y += passo;
        }

        // botões
        int b = 40;
        var ant = new Rectangle(painel.X + 18, painel.Bottom - b - 14, b + 20, b);
        var prox = new Rectangle(painel.Right - b - 38, painel.Bottom - b - 14, b + 20, b);
        var fechar = new Rectangle(painel.Right - b - 6, painel.Y + 8, b - 6, b - 6);
        Botao(sb, ant, "<", pagina > 0);
        Botao(sb, prox, ">", pagina < paginas.Length - 1);
        Botao(sb, fechar, "X", true);
        string num = (pagina + 1) + " / " + paginas.Length;
        Utils.DrawBorderString(sb, num, new Vector2(painel.Center.X, painel.Bottom - 30), new Color(200, 190, 200), 0.9f, 0.5f, 0.5f);

        if (pagina > 0 && Clicou(ant)) { pagina--; SoundEngine.PlaySound(SoundID.MenuTick); Main.mouseLeftRelease = false; }
        else if (pagina < paginas.Length - 1 && Clicou(prox)) { pagina++; SoundEngine.PlaySound(SoundID.MenuTick); Main.mouseLeftRelease = false; }
        else if (Clicou(fechar)) { Main.mouseLeftRelease = false; Fechar(); }
    }

    static void Botao(SpriteBatch sb, Rectangle r, string t, bool ativo)
    {
        var px = TextureAssets.MagicPixel.Value;
        bool sobre = r.Contains(Main.MouseScreen.ToPoint());
        sb.Draw(px, r, (ativo ? (sobre ? new Color(110, 90, 60) : new Color(78, 64, 52)) : new Color(45, 40, 44)));
        sb.Draw(px, new Rectangle(r.X, r.Y, r.Width, 2), new Color(255, 215, 120) * (ativo ? 0.9f : 0.3f));
        Utils.DrawBorderString(sb, t, new Vector2(r.Center.X, r.Center.Y + 2), ativo ? Color.White : Color.Gray, 1.1f, 0.5f, 0.5f);
    }
}

[Autoload(Side = ModSide.Client)]
public class LeituraUISystem : ModSystem
{
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
        if (index == -1) index = layers.Count;
        layers.Insert(index, new LegacyGameInterfaceLayer("Ruptura: Leitura", () =>
        {
            LeituraUI.Desenhar(Main.spriteBatch);
            return true;
        }, InterfaceScaleType.UI));
    }

    public override void OnWorldUnload() => LeituraUI.Livro = -1;
}
