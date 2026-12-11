using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes;

// Barra de vida com moldura temática. O miolo da moldura é vazado: atrás vai o fundo escuro e o preenchimento,
// por cima a moldura e o ícone do chefe no círculo. Se der qualquer erro ao desenhar, volta para a barra do jogo.
public abstract class BarraChefe : ModBossBar
{
    protected abstract GeoBarra Geo { get; }
    protected abstract Color Cheia { get; }
    protected abstract Color Vazia { get; }
    public override string Texture => "Ruptura/Content/NPCs/Chefes/Barras/" + GetType().Name.Replace("Barra", "");

    bool falhou;
    float vidaSuave = -1f;

    public override Asset<Texture2D> GetIconTexture(ref Rectangle? iconFrame) => null;

    public override bool PreDraw(SpriteBatch spriteBatch, NPC npc, ref BossBarDrawParams drawParams)
    {
        if (falhou)
            return true;
        try
        {
            Desenhar(spriteBatch, npc, drawParams);
            return false;
        }
        catch (Exception e)
        {
            falhou = true;
            Mod.Logger.Warn("Barra de vida própria falhou, usando a do jogo: " + e.Message);
            return true;
        }
    }

    void Desenhar(SpriteBatch sb, NPC npc, BossBarDrawParams p)
    {
        Texture2D moldura = ModContent.Request<Texture2D>(Texture, AssetRequestMode.ImmediateLoad).Value;
        GeoBarra g = Geo;
        float escala = MathHelper.Clamp(Main.screenWidth * 0.44f / g.W, 0.7f, 2.4f);
        float pulso = npc.ModNPC is ChefeBase cb ? cb.PulsoBarra : 0f;
        escala *= 1f + 0.03f * pulso;
        Vector2 centro = p.BarCenter;
        Vector2 canto = centro - new Vector2(g.W, g.H) * escala / 2f;

        float q = p.LifeMax > 0 ? MathHelper.Clamp(p.Life / p.LifeMax, 0f, 1f) : 0f;
        if (vidaSuave < 0f || vidaSuave < q) vidaSuave = q;
        vidaSuave = MathHelper.Lerp(vidaSuave, q, 0.06f);

        Texture2D px = TextureAssets.MagicPixel.Value;
        Rectangle slot = new((int)(canto.X + g.SlotX * escala), (int)(canto.Y + g.SlotY * escala), (int)(g.SlotW * escala), (int)(g.SlotH * escala));
        sb.Draw(px, slot, new Rectangle(0, 0, 1, 1), new Color(12, 8, 18));
        // dano recente em branco, vida atual com degradê do tema
        sb.Draw(px, new Rectangle(slot.X, slot.Y, (int)(slot.Width * vidaSuave), slot.Height), new Rectangle(0, 0, 1, 1), new Color(255, 240, 230) * 0.6f);
        int cheio = (int)(slot.Width * q);
        int faixas = 6;
        for (int i = 0; i < faixas; i++)
        {
            int y0 = slot.Y + slot.Height * i / faixas, y1 = slot.Y + slot.Height * (i + 1) / faixas;
            float k = i / (float)(faixas - 1);
            Color c = Color.Lerp(Color.Lerp(Cheia, Color.White, 0.25f), Vazia, k);
            c = Color.Lerp(c, Color.White, 0.25f * pulso);
            sb.Draw(px, new Rectangle(slot.X, y0, cheio, y1 - y0), new Rectangle(0, 0, 1, 1), c);
        }
        sb.Draw(moldura, canto, null, Color.White, 0f, Vector2.Zero, escala, SpriteEffects.None, 0f);

        // ícone do chefe no círculo
        if (npc.ModNPC != null)
        {
            Texture2D ic = ModContent.Request<Texture2D>(npc.ModNPC.BossHeadTexture, AssetRequestMode.ImmediateLoad).Value;
            float lado = g.CircR * 1.55f * escala;
            float s = lado / Math.Max(ic.Width, ic.Height);
            Vector2 c = canto + new Vector2(g.CircX, g.CircY) * escala;
            sb.Draw(ic, c, null, Color.White, 0f, ic.Size() / 2f, s, SpriteEffects.None, 0f);
        }

        if (p.ShowText)
        {
            string txt = $"{(int)p.Life} / {(int)p.LifeMax}";
            Vector2 tp = new(slot.Center.X, slot.Center.Y);
            Utils.DrawBorderString(sb, txt, tp, Color.White, 0.8f * Math.Min(1.4f, escala), 0.5f, 0.4f);
            string nome = string.IsNullOrEmpty(npc.GivenName) ? npc.FullName : npc.GivenName;   // as metades da Chaga têm nome próprio
            Utils.DrawBorderString(sb, nome, new Vector2(slot.Center.X, canto.Y + 4f * escala), Color.White, 0.9f * Math.Min(1.4f, escala), 0.5f, 0.9f);
        }
    }
}

public class BarraCarne : BarraChefe
{
    protected override GeoBarra Geo => GeoBarras.Carne;
    protected override Color Cheia => new(235, 70, 80);
    protected override Color Vazia => new(120, 15, 35);
}

public class BarraCeleste : BarraChefe
{
    protected override GeoBarra Geo => GeoBarras.Celeste;
    protected override Color Cheia => new(255, 160, 230);
    protected override Color Vazia => new(130, 60, 200);
}

public class BarraMarGelo : BarraChefe
{
    protected override GeoBarra Geo => GeoBarras.MarGelo;
    protected override Color Cheia => new(170, 245, 255);
    protected override Color Vazia => new(40, 120, 190);
}

public class BarraMecanico : BarraChefe
{
    protected override GeoBarra Geo => GeoBarras.Mecanico;
    protected override Color Cheia => new(255, 160, 70);
    protected override Color Vazia => new(140, 60, 25);
}

public class BarraNatureza : BarraChefe
{
    protected override GeoBarra Geo => GeoBarras.Natureza;
    protected override Color Cheia => new(255, 215, 110);
    protected override Color Vazia => new(200, 100, 30);
}

public class BarraVeu : BarraChefe
{
    protected override GeoBarra Geo => GeoBarras.Veu;
    protected override Color Cheia => new(255, 235, 170);
    protected override Color Vazia => new(185, 140, 60);
}

// Fundo do chefe: desenhado por cima do fundo do jogo (superfície e subterrâneo), com transição suave.
[Autoload(Side = ModSide.Client)]
public class FundoChefeSystem : ModSystem
{
    static string atual;
    static ChefeBase chefe;
    static float opacidade;
    public static float Opacidade => opacidade;
    static float pulso;

    public override void Load()
    {
        On_Main.DrawSurfaceBG += DepoisSuperficie;
        On_Main.DrawBackground += DepoisSubterraneo;
    }

    public override void PostUpdateNPCs()
    {
        ChefeBase perto = null;
        float melhor = 4500f;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (!n.active || n.ModNPC is not ChefeBase cb)
                continue;
            float d = Vector2.Distance(n.Center, Main.LocalPlayer.Center);
            if (d < melhor)
            {
                melhor = d;
                perto = cb;
            }
        }
        if (perto != null)
        {
            if (atual != perto.Fundo && opacidade > 0.05f)
                opacidade -= 0.03f;
            else
            {
                atual = perto.Fundo;
                opacidade = Math.Min(0.82f, opacidade + 0.012f);
            }
            pulso = perto.PulsoFundo;
            chefe = perto;
        }
        else
        {
            opacidade = Math.Max(0f, opacidade - 0.01f);
            pulso *= 0.9f;
            chefe = null;
        }
    }

    static void DepoisSuperficie(On_Main.orig_DrawSurfaceBG orig, Main self)
    {
        orig(self);
        Desenhar();
    }

    static void DepoisSubterraneo(On_Main.orig_DrawBackground orig, Main self)
    {
        orig(self);
        Desenhar();
    }

    static bool desenhou;

    // Roda uma vez por quadro desenhado (também com o jogo pausado), depois do fundo.
    public override void PostDrawTiles() => desenhou = false;

    static void Desenhar()
    {
        if (opacidade <= 0.01f || atual == null || Main.gameMenu)
            return;
        if (desenhou)
            return;   // um desenho por quadro, mesmo que os dois ganchos rodem
        desenhou = true;
        try
        {
            Texture2D t = ModContent.Request<Texture2D>(atual, AssetRequestMode.ImmediateLoad).Value;
            float s = Math.Max(Main.screenWidth / (float)t.Width, Main.screenHeight / (float)t.Height) * (1.04f + 0.02f * pulso);
            Vector2 c = new(Main.screenWidth / 2f, Main.screenHeight / 2f);
            Color cor = Color.White * opacidade;
            Main.spriteBatch.Draw(t, c, null, cor, 0f, t.Size() / 2f, s, SpriteEffects.None, 0f);
            // a ruptura do céu: os fundos que já têm uma pintada só ganham a animação; os outros recebem a de todos
            float ar = opacidade / 0.82f;
            if (atual.EndsWith("ArautoDaCicatriz_Fundo"))
                RupturaNoCeu.SobreFundoDoArauto(Main.spriteBatch, c, s, ar);
            else if (atual.EndsWith("EstrelaDevoradora_Fundo"))
                RupturaNoCeu.Animar(Main.spriteBatch, atual + "Anim", 344, 192, 0, 0, c, s, ar);
            else
                RupturaNoCeu.NoCeu(Main.spriteBatch, ar);
            if (chefe != null && chefe.NPC.active)
                chefe.DesenharNoFundo(Main.spriteBatch, opacidade);
        }
        catch (Exception)
        {
            opacidade = 0f;
            atual = null;
        }
    }
}
