using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;

namespace Ruptura.Common.UI;

// Caixa de fala dos chefes, no alto da tela, com o texto aparecendo letra por letra.
// Quem fala chama Dialogo.Iniciar; a duração de cada linha sai de TicksDe, e o chefe usa Duracao para esperar o fim.
public static class Dialogo
{
    static readonly List<string> fila = new();
    static readonly List<int> duracoes = new();
    static string quem = "";
    static Color cor = Color.White;
    static uint inicio;
    static int npc = -1;

    public static bool Ativo => fila.Count > 0;

    public static int TicksDe(string s) => Math.Clamp(80 + (int)(s.Length * 2.4f), 130, 380);

    public static int Duracao(IList<string> linhas)
    {
        int t = 0;
        if (linhas != null) foreach (string s in linhas) t += TicksDe(s);
        return t;
    }

    public static void Iniciar(NPC n, string nome, Color c, IList<string> linhas)
    {
        if (Main.dedServ || linhas == null || linhas.Count == 0) return;
        fila.Clear(); duracoes.Clear();
        foreach (string s in linhas) { fila.Add(s); duracoes.Add(TicksDe(s)); }
        quem = nome ?? "";
        cor = c;
        npc = !n.IsNull ? n.whoAmI : -1;
        inicio = Main.GameUpdateCount;
    }

    public static void Parar() { fila.Clear(); duracoes.Clear(); npc = -1; }

    // quebra o texto em linhas que cabem na largura
    public static List<string> Quebrar(string texto, float largura, float escala)
    {
        var saida = new List<string>();
        var fonte = FontAssets.MouseText.Value;
        foreach (string par in texto.Split('\n'))
        {
            string atual = "";
            foreach (string palavra in par.Split(' '))
            {
                string teste = atual.Length == 0 ? palavra : atual + " " + palavra;
                if (fonte.MeasureString(teste).X * escala > largura && atual.Length > 0)
                {
                    saida.Add(atual);
                    atual = palavra;
                }
                else atual = teste;
            }
            saida.Add(atual);
        }
        return saida;
    }

    internal static void Desenhar(SpriteBatch sb)
    {
        if (fila.Count == 0) return;
        if (Main.gameMenu) { Parar(); return; }
        int t = (int)(Main.GameUpdateCount - inicio);
        int k = 0, de = 0;
        while (k < fila.Count && t >= de + duracoes[k]) { de += duracoes[k]; k++; }
        if (k >= fila.Count) { Parar(); return; }
        // o chefe sumiu (fugiu ou o jogador morreu): a conversa acaba junto
        if (npc >= 0 && !Main.npc[npc].active && t - de > 30) { Parar(); return; }

        string linha = fila[k];
        bool narracao = linha.StartsWith("*");
        string texto = narracao ? linha.Trim('*') : linha;
        int dentro = t - de;
        int letras = Math.Min(texto.Length, (int)(dentro * 1.7f));
        float alfa = MathHelper.Clamp(Math.Min(dentro / 10f, (duracoes[k] - dentro) / 12f), 0f, 1f);
        // a primeira linha entra deslizando; entre linhas a caixa fica
        if (k > 0) alfa = Math.Max(alfa, 0.85f);

        float telaL = Main.screenWidth / Main.UIScale, telaA = Main.screenHeight / Main.UIScale;
        float largura = Math.Min(720f, telaL * 0.72f);
        float escala = telaL < 900 ? 0.85f : 1f;
        var linhas = Quebrar(texto, largura - 36f, escala);
        float alturaLinha = 26f * escala;
        float altura = 22f + (narracao ? 0f : 26f * escala) + linhas.Count * alturaLinha + 14f;
        float x = telaL / 2f - largura / 2f, y = telaA * 0.16f;

        var px = TextureAssets.MagicPixel.Value;
        var caixa = new Rectangle((int)x, (int)y, (int)largura, (int)altura);
        sb.Draw(px, caixa, new Color(8, 6, 12) * (0.78f * alfa));
        Color borda = (narracao ? new Color(150, 150, 160) : cor) * alfa;
        sb.Draw(px, new Rectangle(caixa.X, caixa.Y, caixa.Width, 2), borda);
        sb.Draw(px, new Rectangle(caixa.X, caixa.Bottom - 2, caixa.Width, 2), borda);
        sb.Draw(px, new Rectangle(caixa.X, caixa.Y, 2, caixa.Height), borda * 0.6f);
        sb.Draw(px, new Rectangle(caixa.Right - 2, caixa.Y, 2, caixa.Height), borda * 0.6f);
        // fio dourado costurando a borda de cima
        float brilho = (float)(Main.GlobalTimeWrappedHourly * 0.6 % 1.0);
        sb.Draw(px, new Rectangle((int)(caixa.X + brilho * (caixa.Width - 60)), caixa.Y, 60, 2), new Color(255, 215, 120) * alfa);

        float ty = y + 14f;
        if (!narracao)
        {
            Utils.DrawBorderString(sb, quem, new Vector2(x + 18f, ty), Color.Lerp(cor, Color.White, 0.25f) * alfa, 1.05f * escala);
            ty += 26f * escala;
        }
        Color corTexto = narracao ? new Color(190, 190, 200) : Color.White;
        int resta = letras;
        foreach (string l in linhas)
        {
            if (resta <= 0) break;
            string parte = l.Length <= resta ? l : l.Substring(0, resta);
            resta -= l.Length + 1;
            Utils.DrawBorderString(sb, parte, new Vector2(x + 18f, ty), corTexto * alfa, escala);
            ty += alturaLinha;
        }
    }
}

[Autoload(Side = ModSide.Client)]
public class DialogoChefesSystem : ModSystem
{
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(l => l.Name.Equals("Vanilla: Inventory"));
        if (index == -1) index = layers.Count;
        layers.Insert(index, new LegacyGameInterfaceLayer("Ruptura: Falas dos Chefes", () =>
        {
            Dialogo.Desenhar(Main.spriteBatch);
            return true;
        }, InterfaceScaleType.UI));
    }

    public override void OnWorldUnload() => Dialogo.Parar();
}
