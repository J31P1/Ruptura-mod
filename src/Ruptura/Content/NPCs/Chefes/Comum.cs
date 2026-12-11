using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes;

// Lacaio com folha própria (duas animações: mover e atacar). ai[0] = índice do chefe, ai[1..3] livres para o filho.
public abstract class LacaioBase : ModNPC
{
    protected abstract int LL { get; }
    protected abstract int LA { get; }
    protected abstract int LCol { get; }
    protected abstract Anim AMover { get; }
    protected abstract Anim AAtacar { get; }
    protected abstract int TipoChefe { get; }
    protected virtual float EscalaArte => 1f;
    protected virtual int Poeira => DustID.Torch;
    public bool Atacando;   // só visual, o filho liga quando ataca
    protected int quadroAtaque;

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 1;
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    protected NPC Chefe
    {
        get
        {
            int i = (int)NPC.ai[0];
            if (i < 0 || i >= Main.maxNPCs) return default;
            NPC n = Main.npc[i];
            return n.active && n.type == TipoChefe ? n : default;
        }
    }

    protected bool ChefeVivo
    {
        get
        {
            int i = (int)NPC.ai[0];
            return i >= 0 && i < Main.maxNPCs && Main.npc[i].active && Main.npc[i].type == TipoChefe;
        }
    }

    public override void FindFrame(int frameHeight)
    {
        NPC.frameCounter++;
        Anim a = Atacando ? AAtacar : AMover;
        int q;
        if (Atacando)
        {
            q = Math.Min(a.N - 1, quadroAtaque / 4);
            quadroAtaque++;
            if (quadroAtaque >= a.N * 4) { Atacando = false; quadroAtaque = 0; }
        }
        else
            q = (int)(NPC.frameCounter / 5) % a.N;
        int i = a.Ini + q;
        NPC.frame = new Rectangle(i % LCol * LL, i / LCol * LA, LL, LA);
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D tex = TextureAssets.Npc[Type].Value;
        SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        spriteBatch.Draw(tex, NPC.Center - screenPos + new Vector2(0, NPC.gfxOffY), NPC.frame, NPC.GetAlpha(Color.Lerp(drawColor, Color.White, 0.25f)),
            NPC.rotation, new Vector2(LL / 2f, LA / 2f), NPC.scale * EscalaArte, fx, 0f);
        return false;
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        int n = NPC.life <= 0 ? 16 : 3;
        for (int i = 0; i < n; i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, Poeira, hit.HitDirection, -1f).noGravity = true;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(NPC.lifeMax / Escala.MultJogo * Escala.Vida * 0.8f);
        NPC.damage = (int)(NPC.damage / Escala.MultJogo * Escala.Dano);
    }
}

// Saque dos itens do catálogo por origem: minério e material sempre, uma arma e um equipamento.
public static class SaqueCatalogo
{
    public static List<IItemDropRule> Regras(Origem origem, float mult = 1f, bool bolsa = false)
    {
        var regras = new List<IItemDropRule>();
        var armas = new List<int>();
        var equip = new List<int>();
        var armaduras = new List<int>();
        foreach (var it in Registro.Itens)
        {
            var d = it.D;
            if (d.Origem != origem) continue;
            if (d.Tipo == Tipo.Arma && d.Familia == Familia.GrimorioOsso) continue;   // 0.8.0k: cada grimório tem a sua chance (Grimorios)
            if (d.Tipo == Tipo.Arma && d.Nivel < 2) armas.Add(it.Type);
            else if (d.Tipo == Tipo.Acessorio) equip.Add(it.Type);
            else if (d.Tipo is Tipo.Capacete or Tipo.Peitoral or Tipo.Grevas) armaduras.Add(it.Type);
        }
        // o primeiro minério e o primeiro material vêm sempre; os outros da origem (II, III, materiais raros) vêm às vezes
        var minerios = Registro.Lista(origem, Tipo.Minerio);
        var materiais = Registro.Lista(origem, Tipo.Material);
        for (int i = 0; i < minerios.Count; i++)
            regras.Add(i == 0 ? ItemDropRule.Common(minerios[i], 1, (int)(20 * mult), (int)(35 * mult))
                              : ItemDropRule.Common(minerios[i], 1, (int)(8 * mult), (int)(14 * mult)));
        for (int i = 0; i < materiais.Count; i++)
            regras.Add(i == 0 ? ItemDropRule.Common(materiais[i], 1, (int)(6 * mult), (int)(12 * mult))
                              : ItemDropRule.Common(materiais[i], 3, (int)(2 * mult), (int)(5 * mult)));
        if (armas.Count > 0) regras.Add(ItemDropRule.OneFromOptions(1, armas.ToArray()));
        if (bolsa && armas.Count > 1) regras.Add(ItemDropRule.OneFromOptions(2, armas.ToArray()));
        if (equip.Count > 0) regras.Add(ItemDropRule.OneFromOptions(bolsa ? 1 : 2, equip.ToArray()));
        if (bolsa && armaduras.Count > 0) regras.Add(ItemDropRule.OneFromOptions(3, armaduras.ToArray()));
        Grimorios(regras, origem, bolsa);
        // os escritos da origem (itens de história) saem do chefe uma vez em cada três
        foreach (var it in Registro.Itens)
            if (it.D.Origem == origem && it.D.Tipo == Tipo.Lore) regras.Add(ItemDropRule.Common(it.Type, 3));
        return regras;
    }

    // Inimigos de bioma: um material qualquer da origem (todos têm a mesma chance), além do minério.
    public static void DeInimigo(NPCLoot loot, Origem o, int chanceMinerio, int minMin, int maxMin, int chanceMaterial, int minMat, int maxMat)
    {
        int minerio = Registro.ItemDaOrigem(o, Tipo.Minerio);
        if (minerio > 0) loot.Add(ItemDropRule.Common(minerio, chanceMinerio, minMin, maxMin));
        var mats = Registro.Lista(o, Tipo.Material);
        // cada material com a sua fatia da chance: a soma dá 1 em chanceMaterial
        foreach (int m in mats) loot.Add(ItemDropRule.Common(m, Math.Max(1, chanceMaterial * mats.Count), minMat, maxMat));
        GrimoriosMonstro(loot, o);
        // escritos perdidos do bioma: raros
        foreach (var it in Registro.Itens)
            if (it.D.Origem == o && it.D.Tipo == Tipo.Lore) loot.Add(ItemDropRule.Common(it.Type, 60));
    }

    // ---- 0.8.0k: grimórios, cada um com a sua chance. A conta é em 10.000 avos no chefe: o grimório mais forte da origem
    // é o mais raro (4%) e cada um mais fraco ganha 1,5 ponto; cada origem ainda soma um pouquinho diferente (0,07 por
    // origem), então não há dois grimórios com a mesma chance. A bolsa dá uma vez e meia; os monstros do bioma, da
    // Masmorra e do Sonho dão um décimo da chance do chefe por monstro.
    public const int BaseGrimorio = 10000, BaseGrimorioMonstro = 100000;
    static Dictionary<string, int> chanceGrimorio;

    public static int ChanceGrimorio(DefItem d)
    {
        if (chanceGrimorio == null)
        {
            var porOrigem = new Dictionary<Origem, List<DefItem>>();
            var ordem = new List<Origem>();
            foreach (DefItem x in Dados.Todos())
            {
                if (x.Familia != Familia.GrimorioOsso) continue;
                if (!porOrigem.TryGetValue(x.Origem, out var l)) { l = new List<DefItem>(); porOrigem[x.Origem] = l; ordem.Add(x.Origem); }
                l.Add(x);
            }
            var c = new Dictionary<string, int>();
            for (int oi = 0; oi < ordem.Count; oi++)
            {
                var l = porOrigem[ordem[oi]];
                // a mesma ordem dos golpes do fantasma: do mais forte para o mais fraco
                l.Sort((a, b) => a.Nivel != b.Nivel ? b.Nivel.CompareTo(a.Nivel) : string.CompareOrdinal(a.Id, b.Id));
                for (int k = 0; k < l.Count; k++) c[l[k].Id] = 400 + k * 150 + oi * 7;
            }
            chanceGrimorio = c;
        }
        return d != null && chanceGrimorio.TryGetValue(d.Id, out int v) ? v : 0;
    }

    public static void Grimorios(List<IItemDropRule> regras, Origem origem, bool bolsa)
    {
        foreach (var it in Registro.Itens)
        {
            var d = it.D;
            if (d.Origem != origem || d.Familia != Familia.GrimorioOsso) continue;
            int n = ChanceGrimorio(d);
            if (n > 0) regras.Add(new CommonDrop(it.Type, BaseGrimorio, 1, 1, bolsa ? n * 3 / 2 : n));
        }
    }

    static void GrimoriosMonstro(NPCLoot loot, Origem origem)
    {
        foreach (var it in Registro.Itens)
        {
            var d = it.D;
            if (d.Origem != origem || d.Familia != Familia.GrimorioOsso) continue;
            int n = ChanceGrimorio(d);
            if (n > 0) loot.Add(new CommonDrop(it.Type, BaseGrimorioMonstro, 1, 1, n));
        }
    }

    // sorteio direto (para quem solta os itens no OnKill, como a Masmorra e o Sonho)
    public static void SortearGrimorios(NPC npc, Origem origem)
    {
        foreach (var it in Registro.Itens)
        {
            var d = it.D;
            if (d.Origem != origem || d.Familia != Familia.GrimorioOsso) continue;
            int n = ChanceGrimorio(d);
            if (n > 0 && Main.rand.Next(BaseGrimorioMonstro) < n) Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, it.Type, 1);
        }
    }

    // de onde cada origem solta os seus grimórios
    static bool GrimorioDeChefe(Origem o) => o is Origem.CavaleiroDoLimiar or Origem.Lanterneira or Origem.SineiroAfogado or Origem.HidraDeFuligem
        or Origem.FerreiroCego or Origem.RainhaMicelia or Origem.ArautoDaCicatriz or Origem.EclipseVivo or Origem.ColossoPetrificado
        or Origem.FlorestaPetrificada or Origem.EngrenagemPrimeva or Origem.Fiandeiros or Origem.TearVazio or Origem.TeceloaSemRosto or Origem.PrimeiroFio;

    static bool GrimorioDeBioma(Origem o) => o is Origem.PantanoDeFerrugem or Origem.GeodoUivante or Origem.ForjaSemSol or Origem.CicatrizCeleste
        or Origem.FlorestaPetrificada or Origem.TearVazio;

    static string Pct(int n, int base_, bool pt)
    {
        string s = (n * 100.0 / base_).ToString(n * 100.0 / base_ < 1.0 ? "0.###" : "0.##", System.Globalization.CultureInfo.InvariantCulture);
        return (pt ? s.Replace('.', ',') : s) + "%";
    }

    // as linhas da dica que dizem a chance do grimório
    public static List<(string pt, string en)> TextoChanceGrimorio(DefItem d)
    {
        var l = new List<(string, string)>();
        int n = ChanceGrimorio(d);
        if (n <= 0) return l;
        Origem o = d.Origem;
        if (GrimorioDeChefe(o))
            l.Add(($"Chance de cair do chefe: {Pct(n, BaseGrimorio, true)} (na bolsa: {Pct(n * 3 / 2, BaseGrimorio, true)})",
                $"Boss drop chance: {Pct(n, BaseGrimorio, false)} ({Pct(n * 3 / 2, BaseGrimorio, false)} from the bag)"));
        if (GrimorioDeBioma(o))
            l.Add(($"Chance de cair dos inimigos do bioma: {Pct(n, BaseGrimorioMonstro, true)}", $"Drop chance from biome enemies: {Pct(n, BaseGrimorioMonstro, false)}"));
        if (o == Origem.MasmorraESonhoPreHardmodeTardio)
            l.Add(($"Chance de cair dos monstros da Masmorra e do Sonho Afogado, depois do Esqueletron: {Pct(n, BaseGrimorioMonstro, true)}",
                $"Drop chance from Dungeon and Drowned Dream monsters, after Skeletron: {Pct(n, BaseGrimorioMonstro, false)}"));
        if (o == Origem.SonhoAfogado)
            l.Add(($"Chance de cair dos monstros do Sonho Afogado, depois do Esqueletron: {Pct(n, BaseGrimorioMonstro, true)}",
                $"Drop chance from Drowned Dream monsters, after Skeletron: {Pct(n, BaseGrimorioMonstro, false)}"));
        return l;
    }

    public static int MaterialSorteado(Origem o)
    {
        var mats = Registro.Lista(o, Tipo.Material);
        return mats.Count == 0 ? 0 : mats[Main.rand.Next(mats.Count)];
    }

    // Itens feitos à mão por chefe (drops dos chefes 17 a 27): um de cada lista.
    public static IItemDropRule UmDe(params int[] tipos) => ItemDropRule.OneFromOptions(1, tipos);
}
