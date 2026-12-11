using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Ruptura.Common.Systems;

// 0.8.0: opções novas no menu de criação de mundo do celular.
//  Tamanho: Enorme (1,5x) e Colossal (2x) aparecem embaixo de Grande. Por dentro o jogo cria um mundo Grande e o
//  TamanhoDoMundoSystem troca as medidas antes da geração.
//  Dificuldade: Ruptura e Impossível aparecem embaixo de Mestre, com coelhos próprios. Ruptura cria um mundo Perito e
//  Impossível um mundo Mestre; o modo do mod é gravado no mundo assim que a geração termina.
// Os botões novos são desenhados com o mesmo botão do jogo (GUITransactionButton), copiando a posição do último botão
// da lista e descendo um passo para cada opção nova.
[Autoload(Side = ModSide.Client)]
public class MenuMundoSystem : ModSystem
{
    public static int TamanhoExtra;   // 0 nenhum, 1 Enorme, 2 Colossal
    public static int ModoExtra;      // 0 nenhum, 1 Ruptura, 2 Impossível
    static readonly float[] escTam = { 1f, 1f }, escDif = { 1f, 1f };
    static bool mouseAntes, mouseAntesDif;

    static Texture2D Icone(string n) => ModContent.Request<Texture2D>("Ruptura/Assets/MenuMundo/" + n, AssetRequestMode.ImmediateLoad).Value;
    static string T(string pt, string en) => Language.ActiveCulture.Name.StartsWith("pt") ? pt : en;
    static string NomeTamanho(int k) => k == 1 ? T("Enorme", "Huge") : T("Colossal", "Colossal");
    static string NomeModo(int k) => k == 1 ? "Ruptura" : T("Impossível", "Impossible");

    public override void Load()
    {
        try
        {
            On_GUIWorldCreateMenu.Draw += DesenharMenu;
            On_GUIWorldCreateMenu.DrawWorldSize += DesenharTamanho;
            On_GUIWorldCreateMenu.DrawWorldDifficulty += DesenharDificuldade;
        }
        catch (Exception e) { Mod.Logger.Warn("Menu de mundo: " + e.Message); }
    }

    // soltou o dedo/botão neste quadro dentro do retângulo
    static bool Soltou(Rectangle r, bool antes) => antes && !Main.mouseLeft && r.Contains(Main.mouseX, Main.mouseY);

    static Rectangle Desce(Rectangle r, float dy) { r.Y += (int)Math.Round(dy); return r; }

    // posição do item escolhido na lista de dificuldade do celular (Jornada, Clássico, Perito, Mestre)
    static int PosDificuldade(int d) => d == GameModeID.Creative ? 0 : d == GameModeID.Normal ? 1 : d == GameModeID.Expert ? 2 : 3;

    // troca o ícone grande do botão pelo nosso enquanto ele é desenhado (o ícone pequeno de "item" fica desligado)
    struct IconeTrocado { public Texture2D A, H; public bool Item, Trocou; }

    static IconeTrocado TrocarIcone(ref TransactionButton_Layout b, Texture2D icone)
    {
        var t = new IconeTrocado { Item = b.DrawItem };
        if (icone.IsNull) return t;
        ref Texture2D a = ref b.IconTexture._texture;
        ref Texture2D h = ref b.IconTextureHighlight._texture;
        if (a.IsNull) return t;
        t.A = a; t.H = h; t.Trocou = true;
        a = icone;
        if (!h.IsNull) h = icone;
        b.DrawItem = false;
        return t;
    }

    static void Devolver(ref TransactionButton_Layout b, IconeTrocado t)
    {
        if (!t.Trocou) return;
        b.IconTexture._texture = t.A;
        if (!t.H.IsNull) b.IconTextureHighlight._texture = t.H;
        b.DrawItem = t.Item;
    }

    // desenha uma cópia do botão "modelo" alguns passos abaixo da posição dele no layout; devolve true se foi tocado
    static bool BotaoExtra(ref TransactionButton_Layout modelo, float passos, float passoPx, float fator, Texture2D icone, string texto, bool marcado, ref float escala)
    {
        ref Vector2 loc = ref modelo.Location;
        Vector2 antes = loc;
        loc.Y += passos * passoPx / fator;
        IconeTrocado tr = TrocarIcone(ref modelo, icone);
        string st = "";
        try { st = GUITransactionButton.Draw(modelo, icone, texto, false, ref escala, default, marcado, false, false, false).ToString(); }
        finally { loc = antes; Devolver(ref modelo, tr); }
        return st == "Clicked";
    }

    // quantos pixels de tela o botão anda por unidade de Location (o layout do celular escala com a tela)
    static float Fator(ref TransactionButton_Layout b)
    {
        Rectangle r0 = GUITransactionButton.GetRegion(b);
        ref Vector2 loc = ref b.Location;
        Vector2 antes = loc;
        loc.Y += 10f;
        Rectangle r1 = GUITransactionButton.GetRegion(b);
        loc = antes;
        float f = (r1.Y - r0.Y) / 10f;
        return Math.Abs(f) < 0.05f ? 1f : f;
    }

    // fundo da lista: o tamanho dele pode vir do Size ou de um ponto preso a outro controle (SizeLocation);
    // cresce os dois juntos e diz se a região desenhada cresceu de verdade
    struct FundoGuardado { public Vector2 Tam, Loc, Pos; public bool Cresceu; public Rectangle Antes; }

    static FundoGuardado CrescerFundo(ref Panel_Layout p, float unidades, float passoPx)
    {
        var g = new FundoGuardado { Tam = p.Size, Loc = p.SizeLocation, Pos = p.Location, Antes = GUIPanel.Region(p) };
        if (p.AnchorForSize) p.SizeLocation.Y += unidades;
        else p.Size.Y += unidades;
        // 0.8.0g: no celular o fundo cresce para os dois lados (preso pelo meio); o topo volta para onde estava,
        // para o fundo crescer só para baixo
        Rectangle r1 = GUIPanel.Region(p);
        int dTopo = r1.Y - g.Antes.Y;
        if (dTopo != 0)
        {
            ref Vector2 pos = ref p.Location;
            Vector2 antes = pos;
            pos.Y += 10f;
            float f = (GUIPanel.Region(p).Y - r1.Y) / 10f;
            pos = antes;
            if (Math.Abs(f) > 0.05f) pos.Y -= dTopo / f;
        }
        g.Cresceu = GUIPanel.Region(p).Height - g.Antes.Height > passoPx * 0.5f;
        return g;
    }

    static void DevolverFundo(ref Panel_Layout p, FundoGuardado g)
    {
        p.Size = g.Tam;
        p.SizeLocation = g.Loc;
        p.Location = g.Pos;
    }

    // se o fundo do jogo não cresceu, desenha um pedaço dele embaixo da lista, atrás das opções novas
    static void Extensao(ref Panel_Layout p, FundoGuardado g, Rectangle ultimo, float desloc, float passoPx, int extras)
    {
        if (g.Cresceu) return;
        try
        {
            float topo = ultimo.Bottom + desloc;
            GUIPanel.DrawAtPosition(p, new Vector2(g.Antes.X, topo), new Vector2(g.Antes.Width, extras * passoPx + 8f), false);
        }
        catch (Exception) { }
    }

#if RUPTURA_TESTE
    static void Depurar(string s)
    {
        try { Utils.DrawBorderString(Main.spriteBatch, s, new Vector2(12f, 12f), Color.Yellow, 0.7f); }
        catch (Exception) { }
    }
#endif

    // o menu de criação ficou fechado por mais de um segundo: é um mundo novo, as escolhas extras começam do zero
    static DateTime ultimoQuadro;
    static void ConferirMenuNovo()
    {
        DateTime agora = DateTime.UtcNow;
        if ((agora - ultimoQuadro).TotalSeconds > 1.0) { TamanhoExtra = 0; ModoExtra = 0; }
        ultimoQuadro = agora;
    }

    static void DesenharMenu(On_GUIWorldCreateMenu.orig_Draw orig, GUIWorldCreateMenu self)
    {
        ConferirMenuNovo();
        orig(self);
    }

    static void DesenharTamanho(On_GUIWorldCreateMenu.orig_DrawWorldSize orig, GUIWorldCreateMenu self)
    {
        ref WorldCreateMenu_Layout L = ref WorldCreateMenu_Layout.Instance;
        bool aberto = self.displayWorldOptions;
        if (!aberto)
        {
            if (TamanhoExtra > 0 && self.worldSize != 2) TamanhoExtra = 0;
            if (TamanhoExtra == 0) { orig(self); mouseAntes = Main.mouseLeft; return; }
            // fechado com Enorme/Colossal: o jogo desenha o botão sem o texto "Grande" (a seta da lista fica), e o
            // nome certo é escrito no lugar do texto
            ref TransactionButton_Layout v = ref L.WorldValue;
            bool rotulo = v.DrawLabel;
            v.DrawLabel = false;
            try { orig(self); }
            finally { v.DrawLabel = rotulo; }
            try { GUITransactionButton.DrawLabel(v, NomeTamanho(TamanhoExtra), Color.White, false); } catch (Exception) { }
            mouseAntes = Main.mouseLeft;
            return;
        }
        Rectangle rS = GUITransactionButton.GetRegion(L.Small), rM = GUITransactionButton.GetRegion(L.Medium), rL = GUITransactionButton.GetRegion(L.Large);
        float passo = rL.Y - rM.Y;
        float fator = Fator(ref L.Large);
        // a lista do celular sobe para deixar o tamanho escolhido no lugar do botão: cada item escolhido sobe um passo
        int sel = Math.Clamp(self.worldSize, 0, 2);
        float desloc = -sel * passo;
        bool tocouVanilla = Soltou(Desce(rS, desloc), mouseAntes) || Soltou(Desce(rM, desloc), mouseAntes) || Soltou(Desce(rL, desloc), mouseAntes);
        FundoGuardado fg = CrescerFundo(ref L.WorldOptionsBacking, 2f * passo / fator, passo);
        try { orig(self); }
        finally { DevolverFundo(ref L.WorldOptionsBacking, fg); }
        Extensao(ref L.WorldOptionsBacking, fg, rL, desloc, passo, 2);
        if (tocouVanilla) TamanhoExtra = 0;
        for (int k = 1; k <= 2; k++)
        {
            if (BotaoExtra(ref L.Large, k - sel, passo, fator, Icone(k == 1 ? "GloboEnorme" : "GloboColossal"), NomeTamanho(k), TamanhoExtra == k, ref escTam[k - 1]))
            {
                TamanhoExtra = k;
                self.worldSize = 2;
                self.displayWorldOptions = false;
                SoundEngine.PlaySound(SoundID.MenuTick);
            }
        }
#if RUPTURA_TESTE
        Depurar($"tam sel={sel} passo={passo} fator={fator:0.00} shift={self._pulldownShift:0.0} dist={self.buttonsDistance:0.0} rL={rL} fundo={fg.Antes} cresceu={fg.Cresceu} anc={L.WorldOptionsBacking.AnchorForSize}");
#endif
        mouseAntes = Main.mouseLeft;
    }

    static void DesenharDificuldade(On_GUIWorldCreateMenu.orig_DrawWorldDifficulty orig, GUIWorldCreateMenu self)
    {
        ref WorldCreateMenu_Layout L = ref WorldCreateMenu_Layout.Instance;
        bool aberto = self.displayDifficultyOptions;
        int esperado = ModoExtra == 1 ? GameModeID.Expert : GameModeID.Master;
        if (!aberto)
        {
            if (ModoExtra > 0 && self.difficulty != esperado) ModoExtra = 0;
            if (ModoExtra == 0) { orig(self); mouseAntesDif = Main.mouseLeft; return; }
            ref TransactionButton_Layout v = ref L.DifficultyValue;
            bool rotulo = v.DrawLabel;
            v.DrawLabel = false;
            try { orig(self); }
            finally { v.DrawLabel = rotulo; }
            Color cor = ModoExtra == 1 ? new Color(255, 140, 50) : new Color(215, 40, 70);
            try { GUITransactionButton.DrawLabel(v, NomeModo(ModoExtra), cor, false); } catch (Exception) { }
            mouseAntesDif = Main.mouseLeft;
            return;
        }
        Rectangle rJ = GUITransactionButton.GetRegion(L.Journey), rN = GUITransactionButton.GetRegion(L.Normal);
        Rectangle rE = GUITransactionButton.GetRegion(L.Expert), rM = GUITransactionButton.GetRegion(L.Master);
        float passo = rM.Y - rE.Y;
        float fator = Fator(ref L.Master);
        int sel = PosDificuldade(self.difficulty);
        float desloc = -sel * passo;
        bool tocouVanilla = Soltou(Desce(rJ, desloc), mouseAntesDif) || Soltou(Desce(rN, desloc), mouseAntesDif) || Soltou(Desce(rE, desloc), mouseAntesDif) || Soltou(Desce(rM, desloc), mouseAntesDif);
        FundoGuardado fg = CrescerFundo(ref L.DifficultyOptionsBacking, 2f * passo / fator, passo);
        try { orig(self); }
        finally { DevolverFundo(ref L.DifficultyOptionsBacking, fg); }
        Extensao(ref L.DifficultyOptionsBacking, fg, rM, desloc, passo, 2);
        if (tocouVanilla) ModoExtra = 0;
        for (int k = 1; k <= 2; k++)
        {
            if (BotaoExtra(ref L.Master, k - sel, passo, fator, Icone(k == 1 ? "CoelhoRuptura" : "CoelhoImpossivel"), NomeModo(k), ModoExtra == k, ref escDif[k - 1]))
            {
                ModoExtra = k;
                self.difficulty = k == 1 ? GameModeID.Expert : GameModeID.Master;
                self.displayDifficultyOptions = false;
                SoundEngine.PlaySound(SoundID.MenuTick);
            }
        }
#if RUPTURA_TESTE
        Depurar($"dif sel={sel} passo={passo} fator={fator:0.00} shift={self._pulldownShiftDif:0.0} wrap={self.difWrapAround} n={self.difPulldownCount} rM={rM} fundo={fg.Antes} cresceu={fg.Cresceu} anc={L.DifficultyOptionsBacking.AnchorForSize}");
#endif
        mouseAntesDif = Main.mouseLeft;
    }

    // o modo do mod vai para o mundo assim que ele é gerado
    public override void PostWorldGen()
    {
        if (ModoExtra > 0)
        {
            RupturaWorldSystem.ModoDificuldade = ModoExtra;
            Mod.Logger.Info("Mundo novo no modo " + NomeModo(ModoExtra));
        }
        ModoExtra = 0;
        TamanhoExtra = 0;
    }
}
