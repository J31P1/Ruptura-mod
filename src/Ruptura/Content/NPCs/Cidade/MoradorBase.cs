using System;
using System.Collections.Generic;
using System.IO;
using Ruptura.Common.Historia;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Ruptura.Content.NPCs.Cidade;

// 0.8.0: os 9 NPCs de cidade do plano. Cada um tem um tema e conta um pedaço da história nas falas. A loja junta
// itens fixos do jogo-base com uma vitrine do catálogo do mod que cresce com a progressão: só entra o que já foi
// liberado (fase do jogo e chefe da origem vencido), os mais novos primeiro, e parte do estoque troca a cada dia.
public static class Progresso
{
    // fase do jogo, na mesma escala de 0 a 15 do catálogo (DefItem.Estagio)
    public static int EstagioAtual()
    {
        if (FalasChefes.Feito("PrimeiroFio")) return 15;
        if (FalasChefes.Feito("TeceloaSemRosto")) return 14;
        if (FalasChefes.Feito("Fiandeiros")) return 13;
        if (RupturaWorldSystem.DownedLuaRestaurada) return 12;
        if (NPC.downedMoonlord) return 11;
        if (NPC.downedAncientCultist) return 10;
        if (NPC.downedFishron || NPC.downedEmpressOfLight) return 9;
        if (NPC.downedGolemBoss) return 8;
        if (NPC.downedPlantBoss) return 7;
        if (NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3) return 6;
        if (NPC.downedMechBossAny) return 5;
        if (Main.hardMode) return 4;
        if (NPC.downedBoss3) return 3;
        if (NPC.downedBoss2) return 2;
        if (NPC.downedBoss1 || NPC.downedSlimeKing || FalasChefes.Vencidos() > 0) return 1;
        return 0;
    }

    // algum chefe, do jogo-base ou do mod, já caiu neste mundo
    public static bool AlgumChefe() =>
        NPC.downedSlimeKing || NPC.downedBoss1 || NPC.downedBoss2 || NPC.downedBoss3 || NPC.downedQueenBee || NPC.downedDeerclops
        || Main.hardMode || FalasChefes.Vencidos() > 0;

    // algum evento vencido. Os dois eventos do mod (A Vela Esquecida e O Céu Desfia) ainda não existem como invasão;
    // até lá valem as invasões do jogo-base.
    public static bool AlgumEvento() =>
        RupturaWorldSystem.Derrotado("VelaEsquecida") || RupturaWorldSystem.Derrotado("CeuDesfia")
        || NPC.downedGoblins || NPC.downedPirates || NPC.downedFrost || NPC.downedMartians;

    // origem do catálogo liberada: chefe vencido, ou bioma alcançado pela fase do jogo
    public static bool OrigemLiberada(Origem o) => o switch
    {
        Origem.PantanoDeFerrugem or Origem.GeodoUivante => true,
        Origem.SonhoAfogado => RupturaWorldSystem.DownedMae,
        Origem.MasmorraESonhoPreHardmodeTardio => NPC.downedBoss3,
        Origem.CicatrizCeleste => Main.hardMode,
        Origem.ForjaSemSol => NPC.downedMechBossAny,
        Origem.FlorestaPetrificada => NPC.downedPlantBoss,
        Origem.TearVazio => NPC.downedMoonlord,
        Origem.MaeDasMaresParadas => RupturaWorldSystem.DownedMae,
        _ => FalasChefes.Feito(o.ToString()),
    };

    public static bool Liberado(DefItem d) => d.Estagio <= EstagioAtual() && OrigemLiberada(d.Origem);

    public static bool Pt => Language.ActiveCulture.Name.StartsWith("pt");
}

// guarda no mundo o que os NPCs pedem para chegar e não é chefe vencido
public class MoradoresSystem : ModSystem
{
    public static bool VisitouPantano;
    public static int Dias;          // amanheceres desde que o mod entrou no mundo (a arma da semana do Aprendiz)
    static bool eraDia = true;

    public override void ClearWorld()
    {
        VisitouPantano = false;
        Dias = 0;
        eraDia = true;
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (VisitouPantano) tag["visitouPantano"] = true;
        if (Dias > 0) tag["dias"] = Dias;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        VisitouPantano = tag.ContainsKey("visitouPantano");
        Dias = tag.ContainsKey("dias") ? tag.GetInt("dias") : 0;
        eraDia = Main.dayTime;
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(VisitouPantano);
        writer.Write(Dias);
    }

    public override void NetReceive(BinaryReader reader)
    {
        VisitouPantano = reader.ReadBoolean();
        Dias = reader.ReadInt32();
    }

    public override void PostUpdateWorld()
    {
        if (Main.dayTime && !eraDia) Dias++;
        eraDia = Main.dayTime;
        // a Herbolária chega quando alguém entra no Pântano de Ferrugem com um chefe vencido
        if (VisitouPantano || Main.GameUpdateCount % 60 != 0 || !Progresso.AlgumChefe()) return;
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player p = Main.player[i];
            if (p.active && !p.dead && p.InModBiome<global::Ruptura.Content.Biomas.PantanoDeFerrugem>())
            {
                VisitouPantano = true;
                if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
                return;
            }
        }
    }
}

public abstract class MoradorBase : ModNPC
{
    public const string Loja = "Loja";

    protected abstract string[] Nomes { get; }
    protected abstract string[] FalasPt { get; }
    protected abstract string[] FalasEn { get; }
    protected abstract bool Chega();

    // ataque: arremessa um projétil do jogo-base (o mod não cria tipos de projétil novos)
    protected abstract int Projetil { get; }
    protected virtual int DanoBase => 14;
    protected virtual float Recuo => 4f;
    protected virtual float Velocidade => 10f;
    protected virtual float Gravidade => 0f;
    protected virtual int Espera => 30;

    // loja: itens fixos e a vitrine do catálogo
    protected virtual void Fixos(NPCShop loja) { }
    protected virtual bool Candidato(DefItem d) => false;
    protected virtual string Chave(DefItem d) => d.Id;   // um candidato por chave (ex.: uma arma por classe e origem)
    protected virtual int Vitrine => 24;                // quantos itens do catálogo aparecem de uma vez
    protected virtual int Rodando => Vitrine / 2;      // quantos deles trocam a cada dia

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 25;
        NPCID.Sets.ExtraFramesCount[Type] = 9;
        NPCID.Sets.AttackFrameCount[Type] = 4;
        NPCID.Sets.DangerDetectRange[Type] = 700;
        NPCID.Sets.AttackType[Type] = 0;
        NPCID.Sets.AttackTime[Type] = 90;
        NPCID.Sets.AttackAverageChance[Type] = 30;
        NPCID.Sets.HatOffsetY[Type] = 4;
    }

    public override void SetDefaults()
    {
        NPC.townNPC = true;
        NPC.friendly = true;
        NPC.width = 18;
        NPC.height = 40;
        NPC.aiStyle = 7;
        NPC.damage = 10;
        NPC.defense = 15;
        NPC.lifeMax = 250;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
        NPC.knockBackResist = 0.5f;
        AnimationType = NPCID.Guide;
    }

    // 0.8.0l: no BlueStacks o Cartógrafo saiu menor que o jogador (o desenho dos moradores ocupa menos do quadro que o
    // dos NPCs do jogo). Agora eles são desenhados 1,3x maiores (pedido do João), acima do tamanho dos NPCs do jogo.
    // Só o desenho cresce: a caixa de 18x40 continua a mesma. Por isso a escala vai aqui e não no SetDefaults
    // (lá o jogo multiplicaria a caixa pela escala). O desenho do jogo ancora a escala pelos pés.
    public const float Escala = 1.3f;

    public override void PostAI()
    {
        NPC.scale = Escala;
    }

    public override bool CanTownNPCSpawn(int numTownNPCs) => Chega();

    // condição de loja com texto próprio (Mods.Ruptura.Condicoes.*)
    protected static Condition Quando(string chave, Func<bool> f) => new("Mods.Ruptura.Condicoes." + chave, f);

    public override List<string> SetNPCNameList() => new(Nomes);

    public override string GetChat()
    {
        string[] f = Progresso.Pt ? FalasPt : FalasEn;
        return f[Main.rand.Next(f.Length)];
    }

    public override void SetChatButtons(ref string button, ref string button2)
    {
        button = Language.GetTextValue("LegacyInterface.28");
    }

    public override void OnChatButtonClicked(bool firstButton, ref string shopName)
    {
        if (firstButton)
            shopName = Loja;
    }

    public override void AddShops()
    {
        NPCShop loja = new(Type, Loja);
        Fixos(loja);
        var cands = new List<(int tipo, int estagio)>();
        var vistos = new HashSet<string>();
        foreach (ItemGerado it in Registro.Itens)
        {
            DefItem d = it.D;
            if (!Candidato(d) || !vistos.Add(Chave(d))) continue;
            cands.Add((it.Type, d.Estagio));
        }
        cands.Sort((a, b) => a.estagio.CompareTo(b.estagio));
        int npc = Type;
        var lista = new int[cands.Count];
        for (int k = 0; k < cands.Count; k++)
        {
            int tipo = cands[k].tipo;
            lista[k] = tipo;
            loja.Add(tipo, new Condition("Mods.Ruptura.Condicoes.Vitrine", () => NaVitrine(npc, tipo)));
        }
        candidatos[npc] = lista;
        vitrines[npc] = (Vitrine, Rodando);
        loja.Register();
    }

    // ------------------------------------------------------------------ vitrine do dia
    static readonly Dictionary<int, int[]> candidatos = new();
    static readonly Dictionary<int, (int total, int rodando)> vitrines = new();
    static readonly Dictionary<int, HashSet<int>> escolha = new();
    static readonly Dictionary<int, long> escolhaChave = new();

    static bool NaVitrine(int npc, int tipo)
    {
        long chave = Progresso.EstagioAtual() * 1000L + Main.moonPhase * 100L + FalasChefes.Vencidos();
        if (!escolha.TryGetValue(npc, out var sel) || escolhaChave[npc] != chave)
        {
            sel = Escolher(npc);
            escolha[npc] = sel;
            escolhaChave[npc] = chave;
        }
        return sel.Contains(tipo);
    }

    // os liberados mais novos ficam sempre; o resto da vitrine sorteia entre os mais antigos, trocando com a lua (um dia)
    static HashSet<int> Escolher(int npc)
    {
        var sel = new HashSet<int>();
        if (!candidatos.TryGetValue(npc, out int[] lista)) return sel;
        (int total, int rodando) = vitrines[npc];
        var livres = new List<int>();
        foreach (int t in lista)
        {
            ModItem m = ModContent.GetModItem(t);
            if (m is ItemGerado g && Progresso.Liberado(g.D)) livres.Add(t);
        }
        int fixos = Math.Max(0, total - rodando);
        // a lista vem da fase mais baixa para a mais alta: os últimos são os mais novos
        for (int k = livres.Count - 1; k >= 0 && sel.Count < fixos; k--)
            sel.Add(livres[k]);
        var resto = new List<int>();
        foreach (int t in livres) if (!sel.Contains(t)) resto.Add(t);
        var sorteio = new Random(npc * 7919 + Main.moonPhase * 104729 + (int)(Main.worldID % 100000));
        while (sel.Count < total && resto.Count > 0)
        {
            int k = sorteio.Next(resto.Count);
            sel.Add(resto[k]);
            resto.RemoveAt(k);
        }
        return sel;
    }

    public static void Limpar()
    {
        candidatos.Clear();
        vitrines.Clear();
        escolha.Clear();
        escolhaChave.Clear();
    }

    // ------------------------------------------------------------------ ataque
    public override void TownNPCAttackStrength(ref int damage, ref float knockback)
    {
        damage = DanoBase + 5 * Progresso.EstagioAtual();
        knockback = Recuo;
    }

    public override void TownNPCAttackCooldown(ref int cooldown, ref int randExtraCooldown)
    {
        cooldown = Espera;
        randExtraCooldown = Espera;
    }

    public override void TownNPCAttackProj(ref int projType, ref int attackDelay)
    {
        projType = Projetil;
        attackDelay = 1;
    }

    public override void TownNPCAttackProjSpeed(ref float multiplier, ref float gravityCorrection, ref float randomOffset)
    {
        multiplier = Velocidade;
        gravityCorrection = Gravidade;
        randomOffset = 2f;
    }
}
