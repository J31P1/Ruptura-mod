using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace Ruptura.Common.Medidores;

// As colunas de estrelas dos medidores, à esquerda das estrelas de mana, uma ao lado da outra. Desde a 0.8.0 elas têm o
// mesmo tamanho, a mesma moldura dourada e o mesmo jeito de encher da estrela de mana. Cada estrela vale 20,
// como a de mana. 0.8.0i: o comportamento é o da estrela do jogo: a moldura fica parada e só a estrela atual (a última
// cheia, ou a que está enchendo) pulsa, no mesmo ritmo e na mesma hora que a de mana (Main.cursorScale); a que está
// enchendo fica menor e mais escura. As estrelas que vieram de frutas (acima de 160) ganham um aro dourado, como os
// corações da Fruta da Vida.
[Autoload(Side = ModSide.Client)]
public class MedidoresUI : ModSystem
{
    // centro da primeira estrela de mana do HUD do celular, medido no jogo (0.7.2): fica a ManaDireita da borda direita
    // e a ManaTopo do alto da tela de interface. As colunas dos medidores ficam à esquerda dela, uma a cada Passo.
    public static float ManaDireita = 29f, ManaTopo = 60f;
    public const float Passo = 25f, Altura = 24f, PassoMana = 17.5f;
    // 0.8.0i: medido no vídeo do BlueStacks, a moldura da estrela de mana tem 36 px e a nossa tinha 40 (com 1,5)
    public const float AjusteCelular = 1.35f;

    static readonly bool[] temItem = new bool[Med.Total];
    static uint ultimaBusca;

    static Texture2D Tex(string n) => ModContent.Request<Texture2D>("Ruptura/Common/Medidores/Arte/" + n, AssetRequestMode.ImmediateLoad).Value;
    static string Arquivo(Medidor m) => m switch { Medidor.Almas => "EstrelaAlmas", Medidor.Feiticaria => "EstrelaFeiticaria", _ => "EstrelaFe" };

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int i = layers.FindIndex(l => l.Name.Equals("Vanilla: Resource Bars"));
        if (i < 0) return;
        layers.Insert(i + 1, new LegacyGameInterfaceLayer("Ruptura: Medidores", Desenhar, InterfaceScaleType.UI));
    }

    // o medidor aparece quando há um item da classe no inventário, quando já foi aumentado ou logo depois de usado
    static bool Mostrar(Player p, MedidoresPlayer mp, Medidor m)
    {
        int i = (int)m;
        if (Main.GameUpdateCount - ultimaBusca > 30 || Main.GameUpdateCount < ultimaBusca)
        {
            ultimaBusca = Main.GameUpdateCount;
            for (int k = 0; k < Med.Total; k++) temItem[k] = false;
            for (int s = 0; s < 58; s++)
            {
                Item it = p.inventory[s];
                if (it.IsAir || it.damage <= 0) continue;
                Medidor? c = Med.DaClasse(it.DamageType);
                if (c.HasValue) temItem[(int)c.Value] = true;
            }
        }
        return temItem[i] || mp.MaxBase[i] > Med.Base || Main.GameUpdateCount - (uint)mp.UltimoUso[i] < 300;
    }

    // posição real das estrelas de mana, lida enquanto o jogo as desenha (MedidoresCapturaMana); serve para as colunas
    // ficarem sempre coladas à esquerda delas, mesmo quando o HUD do celular empurra a mana para o lado
    static Vector2 manaCentro;
    static float manaPasso, manaLargura, larguraBase;
    static bool baseDeCheia;
    static int capturadas, semCaptura = 999;

    // 0.8.0i: a estrela de mana pulsa (escala 0,98 a 1,1 com Main.cursorScale) e encolhe enquanto enche. Antes as colunas
    // copiavam essa escala a cada quadro, então cresciam, encolhiam e balançavam para os lados junto com ela. Agora o
    // tamanho só é lido de uma estrela cheia e quando a pulsação passa por 1, e fica guardado.
    public static void Capturar(int indice, Vector2 centro, float largura)
    {
        if (indice == 0) { manaCentro = centro; capturadas |= 1; }
        else if (indice == 1 && (capturadas & 1) != 0) { manaPasso = centro.Y - manaCentro.Y; capturadas |= 2; }
        if (largura > manaLargura) manaLargura = largura;
        Player p = Main.LocalPlayer;
        bool cheia = !p.IsNull && p.statMana >= (indice + 1) * Med.PorEstrela;
        if (cheia && !baseDeCheia)
        {
            // a primeira estrela cheia vista troca a medida provisória (que pode ter vindo de uma estrela ainda enchendo)
            larguraBase = largura;
            baseDeCheia = true;
        }
        else if (cheia && MathF.Abs(Main.cursorScale - 1f) < 0.012f)
            larguraBase += (largura - larguraBase) * 0.5f;
        else if (larguraBase <= 0f)
            larguraBase = largura;
    }

    static bool Desenhar()
    {
        Player p = Main.LocalPlayer;
        if (p.IsNull || !p.active || p.dead || Main.gameMenu || Main.playerInventory && Main.mapFullscreen) return true;
        MedidoresPlayer mp = Med.De(p);
        float w = Main.screenWidth / Main.UIScale;
        // medida padrão (HUD do celular, 0.8.0): estrela de 18, moldura de 22, uma estrela a cada 17,5 para baixo
        float x = w - ManaDireita, y0 = ManaTopo, passoV = PassoMana, esc = 1f;
        semCaptura = (capturadas & 1) != 0 ? 0 : semCaptura + 1;
        if (semCaptura < 30 && manaLargura > 4f)
        {
            x = manaCentro.X;
            y0 = manaCentro.Y;
            if (manaPasso > 6f) passoV = manaPasso;
            if (larguraBase > 4f) esc = larguraBase / 18f;
        }
        // 0.8.0f: no HUD do celular a estrela de mana aparece maior do que a medida lida (teste no BlueStacks: as
        // nossas ficavam com ~65% do tamanho dela), então as colunas crescem na mesma proporção
        esc *= AjusteCelular;
        passoV *= AjusteCelular;
        capturadas = 0;
        manaLargura = 0f;
        Texture2D moldura = Tex("EstrelaMoldura"), aro = Tex("EstrelaAro");
        int coluna = 0;
        float t = Main.GlobalTimeWrappedHourly;
        for (int i = 0; i < Med.Total; i++)
        {
            Medidor m = (Medidor)i;
            if (!Mostrar(p, mp, m)) continue;
            coluna++;
            float cx = x - Passo * esc * coluna;
            Texture2D est = Tex(Arquivo(m));
            Vector2 meio = est.Size() / 2f;
            int max = mp.Max(m);
            float atual = mp.Atual[i];
            int n = Math.Min(15, (max + Med.PorEstrela - 1) / Med.PorEstrela);
            // primeiro todas as molduras (as pontes ligam uma na outra), depois as estrelas por cima
            for (int s = 0; s < n; s++)
            {
                int q = n == 1 ? 0 : s == 0 ? 1 : s == n - 1 ? 3 : 2;
                Vector2 c = new Vector2(cx, y0 + passoV * s);
                Main.spriteBatch.Draw(moldura, c, new Rectangle(q * 22, 0, 22, 22), Color.White, 0f, new Vector2(11f, 11f), esc, SpriteEffects.None, 0f);
                // estrelas de fruta (acima de 160): aro dourado brilhando por cima da moldura
                if (Med.PorEstrela * s >= Med.TetoCristais && mp.MaxBase[i] > Med.TetoCristais)
                    Main.spriteBatch.Draw(aro, c, null, new Color(255, 240, 170, 0) * (0.45f + 0.15f * MathF.Sin(t * 3f + s)), 0f, aro.Size() / 2f, esc * 0.95f, SpriteEffects.None, 0f);
            }
            int inteiro = (int)atual;
            for (int s = 0; s < n; s++)
            {
                float cap = Math.Min(Med.PorEstrela, max - Med.PorEstrela * s);
                float q = Math.Clamp((atual - Med.PorEstrela * s) / Math.Max(1f, cap), 0f, 1f);
                if (q <= 0f) continue;
                Vector2 c = new Vector2(cx, y0 + passoV * s);
                // igual à estrela de mana do jogo: cheia fica no tamanho normal; a que está enchendo vai de 75% a 100% e
                // de escura a clara; e só a estrela atual (a última cheia, quando o valor bate certinho nela, ou a que
                // está enchendo) pulsa com Main.cursorScale, o mesmo relógio da de mana
                bool atualEstrela;
                float e = 1f;
                int luz = 255;
                if (q >= 1f)
                    atualEstrela = inteiro == Med.PorEstrela * s + (int)cap;
                else
                {
                    luz = Math.Max(30, (int)(30f + 225f * q));
                    e = Math.Max(0.75f, q / 4f + 0.75f);
                    atualEstrela = true;
                }
                if (atualEstrela) e += Main.cursorScale - 1f;
                Color cor = new Color(luz, luz, luz, (int)(luz * 0.9f));
                Main.spriteBatch.Draw(est, c, null, cor, 0f, meio, e * esc, SpriteEffects.None, 0f);
            }
            // número embaixo da coluna e, com o mouse em cima, o nome e o total
            string v = ((int)atual).ToString();
            Utils.DrawBorderString(Main.spriteBatch, v, new Vector2(cx, y0 + passoV * (n - 1) + 14f * esc), Med.Cor(m), 0.6f * MathF.Min(esc, 1.4f), 0.5f, 0f);
            Rectangle area = new Rectangle((int)(cx - 11f * esc), (int)(y0 - 11f * esc), (int)(22f * esc), (int)(passoV * (n - 1) + 22f * esc));
            if (area.Contains(Main.MouseScreen.ToPoint()))
            {
                p.mouseInterface = true;
                Main.instance.MouseText($"{Med.Nome(m)}: {(int)atual}/{max}");
            }
        }
        return true;
    }
}

// lê onde o jogo desenha cada estrela de mana (estilo "Fancy" e clássico)
[Autoload(Side = ModSide.Client)]
public class MedidoresCapturaMana : ModResourceOverlay
{
    public override void PostDrawResource(ResourceOverlayDrawContext c)
    {
        string n = c.texture?.Name;
        if (n == null || !(n.Contains("Star_Fill") || n.EndsWith("Mana"))) return;
        Texture2D tex = c.texture.Value;
        Rectangle src = c.source ?? tex.Bounds;
        Vector2 tam = new Vector2(src.Width * c.scale.X, src.Height * c.scale.Y);
        Vector2 centro = c.position - c.origin * c.scale + tam / 2f;
        MedidoresUI.Capturar(c.resourceNumber, centro, tam.X);
    }
}
