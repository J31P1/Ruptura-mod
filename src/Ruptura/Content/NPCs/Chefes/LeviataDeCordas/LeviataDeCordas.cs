using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaLeviataDeCordas;

namespace Ruptura.Content.NPCs.Chefes.LeviataDeCordas;

// Leviatã de Cordas (chefe 20): no oceano, depois da Abelha Rainha. Um peixe-esqueleto comprido, quatro vezes maior que
// antes: cabeça e costelas na frente, tronco de carne, depois a espinha nua amarrada pelas cordas do Véu e a nadadeira.
// O corpo é feito de gomos que seguem a cabeça, então ele nada ondulando como enguia e ronda como tubarão.
// Fase 1: minhoca do mar: só anda dentro d'água (fora dela cai de volta, como verme fora da terra). Ronda, morde, salta,
// descarrega como enguia, abre redemoinhos, puxa a maré (a água sobe só no desenho, mas ele nada nela) e cospe destroços.
// Fase 2: cordas do Véu descem do céu, o arrancam do mar e daí em diante ele é wyvern: só voa, nunca mais entra na água.
// Enquanto houver nó vivo ele leva metade do dano; cada nó solta uma parte do corpo (cabeça: sem mordida, tronco: sem
// descarga, espinha: sem investida) e cortar os três deixa ele pendurado e tonto no ar até as cordas voltarem.
// Fase 3: as cordas arrebentam, mas os fios ficaram costurados nele: segue voando, mais rápido e furioso.
[AutoloadBossHead]
public class LeviataDeCordas : ChefeV4
{
    protected override void PoseDeApresentacao(Player alvo) { NPC.velocity *= 0.94f; NPC.noGravity = true; }

    const int Nadar = 0, Mordida = 1, Debater = 2, Investida = 3, Bolhas = 4, Marionetes = 5, Jatos = 6, Solto = 7, Geiser = 8, Mergulho = 9,
        Salto = 10, Descarga = 11, Redemoinho = 12, Maremoto = 13, Fios = 14, Cuspe = 15, Trancos = 16, Mare = 17, Destrocos = 18;

    public const float Esc = 4f;
    // gomos atrás da cabeça: 1 = peito (só caixa de acerto, o desenho é da cabeça), 2 a 12 = o corpo, 13 = nadadeira da cauda.
    // O corpo é uma faixa de carne só (LeviataDeCordasCorpo, feita por tools/leviata_corpo.py): cada gomo desenha o seu
    // trecho dela dobrado em fatias, então o peixe inteiro é contínuo, com o mesmo tamanho de pixel da cabeça.
    public const int Gomos = 13;
    public const string Pasta = "Ruptura/Content/NPCs/Chefes/LeviataDeCordas/";
    public const int CorpoComp = 246, CorpoAlt = 64, CorpoEixo = 32;   // medidas da faixa, em pixels da arte
    public const float CorpoInicio = 16f;                              // a faixa começa este tanto à frente do gomo 2, atrás do peito
    public const float CaudaEmenda = 10f, CaudaMeio = 32f;             // do gomo 12 até a emenda da nadadeira, e dali ao meio dela
    static readonly float[] passoArte = { 0f, 0f, 0f, 24f, 24f, 23f, 23f, 22f, 22f, 21f, 21f, 20f, 20f };
    // posição do gomo ao longo da faixa
    public static float UGomo(int g)
    {
        float u = CorpoInicio;
        for (int k = 3; k <= Math.Min(g, 12); k++) u += passoArte[k];
        return u;
    }
    // grossura da carne naquele ponto da faixa (a mesma conta do desenho)
    public static float Grossura(float u)
    {
        float s = MathHelper.Clamp((u - 10f) / (CorpoComp - 10f), 0f, 1f);
        return 10f + 24f * (1f - MathF.Pow(s, 1.7f));
    }
    public static float PassoGomo(int g) => (g >= 13 ? CaudaEmenda + CaudaMeio : passoArte[Math.Clamp(g, 0, 12)]) * Esc;
    public static int CaixaGomo(int g) => (int)((g == 1 ? 40f : g <= 12 ? Grossura(UGomo(g)) * 0.85f : 30f) * Esc);

    static readonly Anim F3Bote = new(95, 5);   // a investida da fase 3 sem os quadros de aura
    protected override bool GuardaFase => false;   // a fase 2 usa os quadros da fase 1 (as cordas são desenhadas pelo jogo)

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaLeviataDeCordas.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.7f, 0.35f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? F1Nadar : F3Nadar;
    protected override Anim AnimMorte => F3Bote;
    protected override int VidaBase => 5600;
    protected override int DanoBase => 34;
    protected override int DefesaBase => 12;
    protected override string NomeTrilha => "chefe20_leviata";
    protected override int MusicaReserva => MusicID.Boss2;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/LeviataDeCordas/LeviataDeCordas_Fundo";
    public override Color CorTema => new(190, 130, 255);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraNatureza>();
    protected override int PoeiraTema => DustID.PurpleTorch;
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => 1.5f;
    protected override bool GolpeDeCorpo => NPC.velocity.Length() > 9f;
    static readonly Color Roxo = new(190, 130, 255);
    static readonly int Agua = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2);
    static readonly int Gota = ProjChefe.Brilho | ProjChefe.Gravidade | ProjChefe.Cor(2);
    static readonly int Veu = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(6);

    // fase 1: minhoca, só na água. Depois que recebe os fios (fases 2 e 3): wyvern, só no ar, até o fim
    public bool Voando => Fase >= 2;
    public bool Atordoado => (int)NPC.ai[0] == Solto;

    // nó vivo naquela posição: -1 = cabeça, 0 = tronco, 1 = espinha
    public bool NoVivo(int k)
    {
        int tipo = ModContent.NPCType<NoDeCorda>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == tipo && n.ai[3] != 1f && (int)n.ai[0] == NPC.whoAmI && (int)n.ai[1] == k) return true;
        }
        return false;
    }
    // fase 2: cada nó cortado solta uma parte do corpo e tira o golpe dela
    bool SemMordida => Fase == 2 && !NoVivo(-1);
    bool SemDescarga => Fase == 2 && !NoVivo(0);
    bool SemInvestida => Fase == 2 && !NoVivo(1);

    // Maré puxada: a água sobe só no desenho (o mundo não muda), mas conta como água para ele nadar e para molhar o jogador.
    // Só vale enquanto o golpe roda: se ele sumir no meio, a maré some sozinha poucos ticks depois.
    static float mareTopo, mareX0, mareX1;
    static uint mareTique;
    public static bool MareCobre(Vector2 p) => Main.GameUpdateCount - mareTique < 3 && p.Y > mareTopo && p.X > mareX0 && p.X < mareX1;
    const float MareAlta = 300f, MareLargura = 1500f;
    static float MareAltura(int t)
    {
        if (t < 60) { float k = t / 60f; return MareAlta * k * k * (3f - 2f * k); }
        if (t < 150) return MareAlta + (float)Math.Sin(t * 0.08f) * 14f;
        if (t < 200) { float k = 1f - (t - 150) / 50f; return MareAlta * k * k * (3f - 2f * k); }
        return 0f;
    }
    int esperaRespingo;

    // para onde a cabeça aponta (o desenho da frente e o peito seguem este rumo)
    public float RumoAng => NPC.spriteDirection == -1 ? NPC.rotation : NPC.rotation + MathHelper.Pi;
    public Vector2 Rumo => RumoAng.ToRotationVector2();
    // "para baixo" do peixe (lado da barriga), conforme o lado para onde ele nada
    public Vector2 Barriga => new Vector2(-Rumo.Y, Rumo.X) * (Math.Cos(RumoAng) >= 0 ? 1f : -1f);
    Vector2 Boca => NPC.Center + Rumo * 20f * Esc + Barriga * 9f * Esc;

    // gomos vivos, da cabeça para a cauda
    public List<int> ListaDeGomos()
    {
        var r = new List<int>();
        int tipo = ModContent.NPCType<NoDeCorda>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == tipo && n.ai[3] == 1f && (int)n.ai[0] == NPC.whoAmI) r.Add(i);
        }
        r.Sort((a, b) => Main.npc[a].ai[1].CompareTo(Main.npc[b].ai[1]));
        return r;
    }

    void ChamarCorpo()
    {
        if (!Servidor) return;
        int tipo = ModContent.NPCType<NoDeCorda>();
        int anterior = NPC.whoAmI;
        for (int g = 1; g <= Gomos; g++)
        {
            int id = NPC.NewNPC(NPC.GetSource_FromAI(), (int)(NPC.Center.X - Rumo.X * g * 40f), (int)(NPC.Center.Y - Rumo.Y * g * 40f), tipo, NPC.whoAmI,
                NPC.whoAmI, g, anterior, 1f);
            if (id < 0 || id >= Main.maxNPCs) break;
            Main.npc[id].realLife = NPC.whoAmI;
            anterior = id;
        }
    }

    // pontos do corpo onde as cordas amarram: cabeça, meio do tronco e espinha
    public Vector2 Amarra(int k)
    {
        if (k < 0) return NPC.Center - Barriga * 22f * Esc;
        var gs = ListaDeGomos();
        int qual = k == 0 ? 3 : 9;
        return gs.Count > qual ? Main.npc[gs[qual]].Center : NPC.Center;
    }

    public static bool Preso(int quem)
    {
        int tipo = ModContent.NPCType<NoDeCorda>();
        for (int i = 0; i < Main.maxNPCs; i++)
            if (Main.npc[i].active && Main.npc[i].type == tipo && Main.npc[i].ai[3] != 1f && (int)Main.npc[i].ai[0] == quem) return true;
        return false;
    }

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = (int)(38f * Esc);
        NPC.height = (int)(32f * Esc);
        NPC.HitSound = SoundID.NPCHit2;
        NPC.DeathSound = SoundID.NPCDeath5;
        NPC.value = Item.buyPrice(gold: 7);
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim nadar = Fase == 3 ? F3Nadar : F1Nadar;
        Anim golpe = Fase == 3 ? F3Bote : F1Mordida;
        float v = NPC.velocity.Length();
        return (int)Estado switch
        {
            Mordida or Mergulho or Salto or Cuspe or Trancos => (golpe, 3, true),
            Destrocos => (golpe, 4, true),
            Debater or Jatos or Geiser or Descarga or Maremoto => (golpe, 4, true),
            Investida => (golpe, 2, true),
            Solto => (nadar, 12, true),
            _ => (nadar, v > 9f ? 3 : v > 5f ? 4 : 6, true),
        };
    }

    float nado;

    protected override void AoMudarFase(int nova)
    {
        Tremor(12f);
        if (nova == 2) ChamarNos();
        if (nova == 3)
        {
            // as cordas arrebentam, mas ele não volta ao mar: os fios ficaram costurados nele e ele segue voando
            NPC.defense = DefesaBase - 4;
            CortarCordas();
        }
    }

    void CortarCordas()
    {
        int tipo = ModContent.NPCType<NoDeCorda>();
        for (int i = 0; i < Main.maxNPCs; i++)
            if (Main.npc[i].active && Main.npc[i].type == tipo && Main.npc[i].ai[3] != 1f) { Main.npc[i].life = 0; Main.npc[i].HitEffect(); Main.npc[i].active = false; }
    }

    protected override void AoTransicionar(int t)
    {
        if (t == 1) Tocar("golpe3", 1f, -0.3f);
        // 1 -> 2: as cordas puxam ele para fora do mar; 2 -> 3: arrebentam, ele urra e continua no ar
        if (Fase == 2) NPC.velocity = Vector2.Lerp(NPC.velocity, new Vector2(Face * 3f, -6f), 0.08f);
        else NPC.velocity = Vector2.Lerp(NPC.velocity, new Vector2(Face * 2f, EmAgua(NPC.Center) ? -6f : -1.2f), 0.08f);
        Virar(NPC.velocity);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(12f);
            Vfx.Clarao(Roxo, 0.2f);
            Anel(NPC.Center, 16, 6f, 20, 152, Veu, 0f, 1.2f);
            foreach (int i in ListaDeGomos()) Vfx.Estouro(Main.npc[i].Center, Roxo, 60f, 6, false);
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.PurpleTorch, 0, -2f, 0, default, 1.6f).noGravity = true;
    }

    protected override void AoMorrerAnim(int t)
    {
        NPC.velocity *= 0.95f;
        if (!EmAgua(NPC.Center)) NPC.velocity.Y += 0.3f;
        // o corpo se desfaz da cauda para a cabeça
        if (t % 7 == 3)
        {
            var gs = ListaDeGomos();
            if (gs.Count > 0)
            {
                NPC g = Main.npc[gs[gs.Count - 1]];
                Vfx.Estouro(g.Center, Roxo, 90f, 10);
                Tocar("dano", 0.6f, -0.5f + t / 120f);
                if (Servidor) { g.active = false; g.netUpdate = true; }
            }
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, Main.rand.NextBool() ? DustID.PurpleTorch : DustID.Water, Main.rand.NextFloat(-3, 3), -2f, 0, default, 1.6f);
        if (t == DuracaoMorte - 10) Tremor(14f);
    }

    void ChamarNos()
    {
        if (!Servidor) return;
        int tipo = ModContent.NPCType<NoDeCorda>();
        for (int k = 0; k < 3; k++)
            NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y - 300, tipo, NPC.whoAmI, NPC.whoAmI, k - 1);
    }

    void ChamarMarionetes(int n)
    {
        int tipo = ModContent.NPCType<PeixeMarionete>();
        for (int k = 0; k < n; k++)
            Chamar(tipo, 4, Main.rand.NextFloat(MathHelper.TwoPi));
    }

    // ---------------------------------------------------------------- água
    public static bool EmAgua(Vector2 p)
    {
        Point q = p.ToTileCoordinates();
        if (!WorldGen.InWorld(q.X, q.Y, 10)) return false;
        Tile t = Framing.GetTileSafely(q);
        if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType]) return false;
        if (MareCobre(p)) return true;
        return t.LiquidAmount > 80 && t.LiquidType == LiquidID.Water;
    }

    // o primeiro ponto de água ou de chão abaixo de p (para os golpes do ar que batem no mar ou no chão)
    static float SuperficieAbaixo(Vector2 p, out bool agua)
    {
        agua = false;
        if (EmAgua(p)) { agua = true; return Superficie(p); }
        Vector2 q = p;
        for (int k = 0; k < 70; k++)
        {
            q.Y += 16f;
            if (EmAgua(q)) { agua = true; return (float)Math.Floor(q.Y / 16f) * 16f; }
            if (Solido(q)) return (float)Math.Floor(q.Y / 16f) * 16f;
        }
        return p.Y + 700f;
    }

    static bool Solido(Vector2 p)
    {
        Point q = p.ToTileCoordinates();
        if (!WorldGen.InWorld(q.X, q.Y, 10)) return true;
        Tile t = Framing.GetTileSafely(q);
        return t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType];
    }

    // a superfície da água acima de um ponto submerso
    static float Superficie(Vector2 p)
    {
        Point q = p.ToTileCoordinates();
        for (int k = 0; k < 80 && q.Y > 10; k++, q.Y--)
        {
            Tile t = Framing.GetTileSafely(q);
            if (t.LiquidAmount == 0 && !(t.HasTile && Main.tileSolid[t.TileType])) return (q.Y + 1) * 16f;
        }
        return p.Y - 400f;
    }

    // procura o mar mais perto do jogador (de tempos em tempos, é uma busca pesada)
    Vector2 mar; bool temMar; int buscaMar;
    void AcharMar(Player alvo)
    {
        if (--buscaMar > 0) return;
        buscaMar = 40;
        Point c = alvo.Center.ToTileCoordinates();
        float melhor = float.MaxValue;
        temMar = false;
        for (int x = -150; x <= 150; x += 4)
            for (int y = -40; y <= 90; y += 4)
            {
                int tx = c.X + x, ty = c.Y + y;
                if (!WorldGen.InWorld(tx, ty, 12)) continue;
                Tile t = Framing.GetTileSafely(tx, ty);
                if (t.LiquidAmount < 200 || t.LiquidType != LiquidID.Water || t.HasTile && Main.tileSolid[t.TileType]) continue;
                // precisa de água em volta (mar de verdade, não uma poça)
                if (!EmAgua(new Vector2(tx * 16, (ty + 4) * 16)) || !EmAgua(new Vector2((tx + 4) * 16, ty * 16)) || !EmAgua(new Vector2((tx - 4) * 16, ty * 16))) continue;
                float d = x * x + y * y * 0.6f;
                if (d < melhor) { melhor = d; mar = new Vector2(tx * 16 + 8, ty * 16 + 8); temMar = true; }
            }
    }

    // para onde nadar quando o jogador está fora d'água: logo abaixo dele, dentro do mar
    Vector2 AlvoNaAgua(Player alvo)
    {
        if (EmAgua(alvo.Center)) return alvo.Center;
        Vector2 baixo = alvo.Center;
        for (int k = 0; k < 40; k++)
        {
            baixo.Y += 16f;
            if (EmAgua(baixo)) return baixo + new Vector2(0f, 130f);
            if (Solido(baixo)) break;
        }
        if (temMar)
        {
            Vector2 p = new(alvo.Center.X, mar.Y);
            p.X = MathHelper.Clamp(p.X, mar.X - 1400f, mar.X + 1400f);
            for (int k = 0; k < 12 && !EmAgua(p); k++) p = Vector2.Lerp(p, mar, 0.3f);
            return p;
        }
        return alvo.Center;
    }

    // movimento de enguia: velocidade quase constante, curva limitada e um vaivém no rumo. Na água, desvia da superfície e do chão
    void Serpentear(Vector2 alvo, float vel, float giro, bool soAgua)
    {
        Vector2 v = NPC.velocity;
        if (v.LengthSquared() < 1f) v = (alvo - NPC.Center).SafeNormalize(Vector2.UnitX) * 2f;
        float a = v.ToRotation();
        float quer = (alvo - NPC.Center).ToRotation();
        float spd = MathHelper.Lerp(v.Length(), vel, 0.05f);
        if (!soAgua && Fase >= 2)
        {
            // wyvern: só no ar. Um alvo dentro d'água vira um ponto acima da superfície; se a frente vai mergulhar, ele empina
            if (EmAgua(alvo)) { alvo.Y = Superficie(alvo) - 220f; quer = (alvo - NPC.Center).ToRotation(); }
            float olharAr = Math.Max(140f, spd * 12f);
            if (EmAgua(NPC.Center) || EmAgua(NPC.Center + a.ToRotationVector2() * olharAr))
            {
                quer = Math.Cos(a) >= 0 ? -0.9f : -MathHelper.Pi + 0.9f;
                giro = Math.Max(giro * 3f, 0.14f);
            }
        }
        if (soAgua && temMar)
        {
            bool dentro = EmAgua(NPC.Center);
            if (!dentro)
            {
                // fora d'água (só acontece por um instante): cai de volta como peixe
                NPC.velocity.Y = Math.Min(NPC.velocity.Y + 0.45f, 14f);
                if (Solido(NPC.Center)) NPC.velocity = (mar - NPC.Center).SafeNormalize(Vector2.UnitY) * 8f;
                return;
            }
            // olha à frente: se for sair da água ou bater no chão, vira para o lado que tem água
            float olhar = Math.Max(150f, spd * 13f);
            Vector2 frente = NPC.Center + a.ToRotationVector2() * olhar;
            if (!EmAgua(frente))
            {
                float melhor = a; bool achou = false;
                for (int k = 1; k <= 8 && !achou; k++)
                    for (int s = -1; s <= 1 && !achou; s += 2)
                    {
                        float tenta = a + s * k * 0.35f;
                        if (EmAgua(NPC.Center + tenta.ToRotationVector2() * olhar)) { melhor = tenta; achou = true; }
                    }
                quer = achou ? melhor : (mar - NPC.Center).ToRotation();
                giro *= 3f;
                spd *= 0.96f;
            }
        }
        a = a.AngleTowards(quer, giro) + (float)Math.Sin(nado) * 0.012f;
        NPC.velocity = a.ToRotationVector2() * spd;
    }

    // a cabeça vira na direção do nado
    void Virar(Vector2 vel)
    {
        if (vel.LengthSquared() < 1f) return;
        bool direita = vel.X > 0;
        NPC.spriteDirection = direita ? -1 : 1;
        float a = vel.ToRotation();
        NPC.rotation = direita ? a : MathHelper.WrapAngle(a - MathHelper.Pi);
    }

    // respingo de quem entra ou sai da água: clarão, gotas para cima e duas cristas correndo pela superfície
    void Respingo(Vector2 p, float f)
    {
        Tocar("golpe2", 0.9f * f, 0.1f);
        Tremor(6f * f);
        Vfx.Estouro(p, Vfx.Agua, 120f * f, 16);
        Vfx.Choque(p, Vfx.Agua, 380f * f, 24, 2);
        int n = (int)(8 * f);
        for (int i = 0; i < n; i++)
            Atirar(p, new Vector2(Main.rand.NextFloat(-7f, 7f) * f, -Main.rand.NextFloat(7f, 13f)), 16, 357, Gota, 1f);
        for (int s = -1; s <= 1; s += 2)
            Atirar(p + new Vector2(s * 40f, -12f), new Vector2(s * 8f * R, 0f), 18, 356, Agua, 1.5f * f);
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        AcharMar(alvo);
        nado += 0.12f + NPC.velocity.Length() * 0.03f;
        bool voando = Voando;
        bool preso = Fase == 2 && Preso(NPC.whoAmI);
        bool soAgua = !voando;
        Lighting.AddLight(NPC.Center, 0.5f, 0.35f, 0.8f);
        if (Aux == 0 && Servidor) { Aux = 1; ChamarCorpo(); ChamarMarionetes(2); NPC.netUpdate = true; }
        // o corpo sumiu (mundo recarregado, por exemplo): chama de novo
        if (Servidor && t % 90 == 45 && Aux == 1 && ListaDeGomos().Count == 0) ChamarCorpo();

        // bolhas e espuma enquanto nada
        if (!Main.dedServ && EmAgua(NPC.Center) && Main.rand.NextBool(2))
            Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(NPC.width * 0.5f, NPC.height * 0.4f), DustID.BreatheBubble,
                -NPC.velocity * 0.1f + new Vector2(0, -1f), 0, default, 1.4f);

        // fase 2: cortaram todos os nós -> cai no mar, fica tonto e as cordas voltam depois
        if (Fase == 2 && !preso && Estado != Solto && Estado != Mergulho && Servidor)
        {
            Tocar("dano", 1.1f, -0.4f);
            Tremor(10f);
            Mudar(Solto);
            return;
        }

        switch ((int)Estado)
        {
            case Nadar:
            {
                float vel = (Fase == 1 ? 9.5f : Fase == 2 ? 10.5f : 13.5f) * R;
                if (voando && Fase == 2)
                {
                    // marionete: as cordas dão trancos, e entre eles ele serpenteia pelo ar
                    Vector2 quer = alvo.Center + new Vector2((float)Math.Cos(Main.GameUpdateCount * 0.025f) * 520f, -300f + (float)Math.Sin(Main.GameUpdateCount * 0.05f) * 140f);
                    if (t % 40 < 8) Serpentear(quer, vel * 1.7f, 0.12f, false);
                    else Serpentear(quer, vel * 0.7f, 0.05f, false);
                }
                else if (voando)
                {
                    // wyvern livre: dá voltas largas por cima do jogador, ondulando, e de vez em quando corta por perto dele
                    float ang = Main.GameUpdateCount * 0.03f * (NPC.whoAmI % 2 == 0 ? 1f : -1f);
                    Vector2 quer = alvo.Center + new Vector2((float)Math.Cos(ang) * 480f, (float)Math.Sin(ang) * 220f - 200f);
                    if ((Main.GameUpdateCount / 90) % 3 == 2) quer = alvo.Center + alvo.velocity * 14f + new Vector2(0f, -40f);
                    Serpentear(quer, vel, 0.05f, false);
                }
                else
                {
                    // tubarão: ronda o jogador em círculos largos por baixo dele, sem parar de nadar
                    float ang = Main.GameUpdateCount * 0.021f * (NPC.whoAmI % 2 == 0 ? 1f : -1f);
                    Vector2 quer = AlvoNaAgua(alvo) + new Vector2((float)Math.Cos(ang) * 560f, (float)Math.Sin(ang) * 190f + 60f);
                    Serpentear(quer, vel, 0.045f + Fase * 0.008f, soAgua);
                }
                Virar(NPC.velocity);
                if (t > (Fase == 1 ? 90 : Fase == 2 ? 60 : 45) / R && Servidor)
                {
                    int peixes = UtilV2.Contar(ModContent.NPCType<PeixeMarionete>());
                    bool fora = !EmAgua(alvo.Center);
                    int g;
                    if (Fase == 2)
                    {
                        // os golpes das partes soltas (nós cortados) saem da lista
                        var op = new List<int> { Debater, Jatos, Bolhas, Fios, Cuspe, Trancos, Destrocos };
                        if (!SemMordida) op.Add(Mordida);
                        if (!SemInvestida) op.Add(Investida);
                        if (!SemDescarga) op.Add(Descarga);
                        g = Sortear(op.ToArray());
                    }
                    else g = Fase == 1
                        ? (fora ? Sortear(Salto, Geiser, Cuspe, Maremoto, Bolhas, peixes < 2 ? Marionetes : Salto, Mare, Destrocos)
                                : Sortear(Mordida, Descarga, Redemoinho, Bolhas, Salto, peixes < 2 ? Marionetes : Mordida, Destrocos))
                        : (fora ? Sortear(Salto, Geiser, Cuspe, Maremoto, Fios, Debater, Salto, Trancos, Destrocos)
                                : Sortear(Investida, Mordida, Descarga, Redemoinho, Salto, Fios, Trancos, Destrocos));
                    NPC.localAI[2] = 0;
                    Mudar(g);
                }
                break;
            }
            case Mordida:
            {
                // trava no jogador e dispara com a boca aberta; a curva é limitada, então dá para desviar de lado
                if (SemMordida) { Mudar(Nadar); break; }   // o nó da cabeça foi cortado: a boca ficou frouxa
                int ciclo = (int)(54 / R);
                int k = t % ciclo;
                int voltas = Fase == 1 ? 2 : 3;
                if (k < 18)
                {
                    Serpentear(voando ? alvo.Center : AlvoNaAgua(alvo), 4f, 0.12f, soAgua);
                    if (k == 2)
                    {
                        float ang = (alvo.Center + alvo.velocity * 12f - NPC.Center).ToRotation();
                        NPC.localAI[0] = ang;
                        Aviso(NPC.Center, 1300f, ang, 6);
                        NPC.netUpdate = true;
                    }
                }
                else if (k == 18)
                {
                    NPC.velocity = NPC.localAI[0].ToRotationVector2() * (22f + Fase * 1.5f) * R;
                    Tocar("golpe1", 1f, Main.rand.NextFloat(-0.1f, 0.2f));
                }
                else
                {
                    Serpentear(voando ? alvo.Center : AlvoNaAgua(alvo), NPC.velocity.Length() * 0.985f, 0.015f, soAgua);
                    if (k % 5 == 0) Atirar(NPC.Center, Main.rand.NextVector2Circular(2f, 2f), 16, 358, Agua | ProjChefe.Para, 0.7f);
                    if (k == ciclo - 10) Leque(Boca, alvo.Center, 3 + Fase, MathHelper.ToRadians(40), 7.5f, 18, 120 + Main.rand.Next(8), Veu);
                }
                Virar(NPC.velocity);
                if (t >= ciclo * voltas) Mudar(Nadar);
                break;
            }
            case Salto:
            {
                if (voando)
                {
                    // wyvern: sobe bem acima do jogador, mergulha de boca aberta e, perto do mar (ou do chão), arremete rente a ele
                    // sem tocar a água, levantando um respingo
                    if (t < 40)
                    {
                        Serpentear(alvo.Center + new Vector2(-alvo.velocity.X * 10f, -560f), 12f * R, 0.09f, false);
                        if (t == 16) { Aviso(alvo.Center + new Vector2(0f, -620f), 1000f, MathHelper.PiOver2, 6); Tocar("golpe3", 0.8f, -0.4f); }
                    }
                    else if (t == 40)
                    {
                        NPC.velocity = (alvo.Center + alvo.velocity * 14f - NPC.Center).SafeNormalize(Vector2.UnitY) * 26f * Math.Min(R, 1.15f);
                        NPC.localAI[1] = 0f;
                        Tocar("golpe1", 1.1f, -0.2f);
                        Tremor(8f);
                        NPC.netUpdate = true;
                    }
                    else
                    {
                        float baixo = SuperficieAbaixo(NPC.Center, out bool agua);
                        if (NPC.localAI[1] == 0f && NPC.Center.Y > baixo - 220f)
                        {
                            NPC.localAI[1] = 1f;
                            float lado = NPC.velocity.X == 0f ? Face : Math.Sign(NPC.velocity.X);
                            NPC.velocity = new Vector2(lado * 22f * R, -1.5f);
                            if (agua) Respingo(new Vector2(NPC.Center.X, baixo), 1f);
                            else { Tremor(8f); Anel(new Vector2(NPC.Center.X, baixo - 20f), 8 + Fase * 2, 6.5f * R, 18, 124, Veu, 0f, 1f); }
                        }
                        if (NPC.localAI[1] == 1f)
                        {
                            NPC.velocity.Y -= 0.14f;
                            // rastro: a água (ou a poeira) levanta atrás dele enquanto passa rente
                            if (t % 6 == 0 && agua && NPC.Center.Y > baixo - 320f)
                                Atirar(new Vector2(NPC.Center.X, baixo), new Vector2(Main.rand.NextFloat(-1f, 1f), -Main.rand.NextFloat(8f, 11f)), 16, 357, Gota, 1f);
                        }
                    }
                    Virar(NPC.velocity);
                    if (t > 40 + 75) Mudar(Nadar);
                    break;
                }
                // tubarão: afunda debaixo do jogador, sobe feito flecha, salta para fora da água de boca aberta e cai de volta
                if (t < 46)
                {
                    Vector2 fundo = AlvoNaAgua(alvo) + new Vector2(-alvo.velocity.X * 10f, 420f);
                    Serpentear(fundo, 11f * R, 0.09f, soAgua);
                    if (t == 18)
                    {
                        Aviso(alvo.Center + new Vector2(0f, 560f), 1000f, -MathHelper.PiOver2, 2);
                        Tocar("golpe3", 0.8f, -0.4f);
                    }
                }
                else if (t == 46)
                {
                    Vector2 d = alvo.Center + alvo.velocity * 16f - NPC.Center;
                    float tempo = MathHelper.Clamp(d.Length() / 24f, 22f, 40f);
                    Vector2 v = new(d.X / tempo, d.Y / tempo - 0.5f * 0.3f * tempo);
                    if (v.Length() > 30f) v = v.SafeNormalize(-Vector2.UnitY) * 30f;
                    NPC.velocity = v * Math.Min(R, 1.15f);
                    NPC.localAI[1] = 0f;
                    Tocar("golpe1", 1.1f, -0.2f);
                    Tremor(8f);
                    NPC.netUpdate = true;
                }
                else
                {
                    bool dentro = EmAgua(NPC.Center);
                    if (!dentro)
                    {
                        NPC.velocity.Y += 0.3f;
                        if (NPC.localAI[1] == 0f) { NPC.localAI[1] = 1f; Respingo(NPC.Center, 1f); }
                        if (Solido(NPC.Center + NPC.velocity * 3f)) NPC.velocity *= 0.6f;
                    }
                    else if (NPC.localAI[1] == 1f && NPC.velocity.Y > 0f)
                    {
                        // caiu de volta no mar: a pancada espalha água para todo lado
                        Respingo(NPC.Center, 1.6f);
                        Anel(NPC.Center, 10 + Fase * 2, 6f * R, 16, 357, Agua, 0f, 1f);
                        Mudar(Nadar);
                        break;
                    }
                    else if (t > 46 + 50) { Mudar(Nadar); break; }   // o jogador estava debaixo d'água: foi só um bote para cima
                }
                Virar(NPC.velocity);
                if (t > 200) Mudar(Nadar);
                break;
            }
            case Descarga:
            {
                // enguia: faíscas correm da cauda à cabeça e o corpo inteiro descarrega. Cada gomo solta dois raios para os
                // lados do corpo e a cabeça solta um anel; a segunda descarga usa os gomos que ficaram de fora na primeira.
                if (SemDescarga) { Mudar(Nadar); break; }   // o nó do tronco foi cortado: o corpo não carrega
                Serpentear(voando ? alvo.Center + new Vector2(0f, -260f) : AlvoNaAgua(alvo), 6f * R, 0.06f, soAgua);
                Virar(NPC.velocity);
                var gs = ListaDeGomos();
                if (t == 1) Tocar("golpe3", 1f, 0.5f);
                if (t < 44 && !Main.dedServ && gs.Count > 0)
                {
                    Vector2 p = Main.npc[gs[gs.Count - 1 - t % gs.Count]].Center;
                    Vfx.Carga(p, Roxo, 90f, 2);
                    Vfx.Soltar(Vfx.PGlow, p, Vector2.Zero, Roxo, 110f, 8);
                }
                int descargas = Fase == 1 ? 1 : 2;
                for (int dsc = 0; dsc < descargas; dsc++)
                {
                    if (t != 46 + dsc * 34) continue;
                    Tocar("golpe1", 1.1f, 0.6f);
                    Tremor(8f);
                    Vfx.Clarao(Roxo, 0.15f);
                    Anel(NPC.Center, 10 + Fase * 2, 7f * R, 18, 183, Veu, dsc * 0.3f, 1.1f);
                    for (int i = dsc % 2; i < gs.Count; i += 2)
                    {
                        NPC gomo = Main.npc[gs[i]];
                        Vector2 lado = (gomo.rotation + MathHelper.PiOver2).ToRotationVector2();
                        Vfx.Estouro(gomo.Center, Roxo, 70f, 8, false);
                        Atirar(gomo.Center, lado * 8.5f * R, 18, 181, Veu, 1.1f);
                        Atirar(gomo.Center, -lado * 8.5f * R, 18, 181, Veu, 1.1f);
                    }
                }
                if (t > 46 + descargas * 34 + 10) Mudar(Nadar);
                break;
            }
            case Redemoinho:
            {
                // abre um redemoinho na água e nada em volta dele cuspindo gotas para o meio; no fim, atravessa o centro de boca aberta
                if (t <= 1)
                {
                    // no ar o redemoinho vira um ciclone em volta do jogador
                    Vector2 p = voando ? alvo.Center : AlvoNaAgua(alvo);
                    NPC.localAI[0] = p.X; NPC.localAI[1] = p.Y;
                    NPC.netUpdate = true;
                    Tocar("golpe2", 1f, -0.5f);
                }
                Vector2 c = new(NPC.localAI[0], NPC.localAI[1]);
                if (t == 8) Fenda(c, 520f, 190, 0.45f, 2, 2, -1, 20);
                if (t < 150)
                {
                    float ang = t * 0.045f * (NPC.whoAmI % 2 == 0 ? 1f : -1f);
                    Serpentear(c + ang.ToRotationVector2() * 440f, 12f * R, 0.09f, soAgua);
                    if (t % 24 == 12) Leque(Boca, c, 3, 0.5f, 7f * R, 16, 357, Agua, 1f);
                }
                else if (t == 150) { Aviso(NPC.Center, 1100f, (c - NPC.Center).ToRotation(), 6); NPC.velocity *= 0.3f; }
                else if (t == 166) { NPC.velocity = (c - NPC.Center).SafeNormalize(Vector2.UnitX) * 24f * R; Tocar("golpe1", 1f, 0.1f); }
                else if (t > 166) Serpentear(NPC.Center + NPC.velocity * 10f, NPC.velocity.Length() * 0.985f, 0.01f, soAgua);
                Virar(NPC.velocity);
                if (t > 204) Mudar(Nadar);
                break;
            }
            case Maremoto:
            {
                // bate a cauda na superfície: três pulsos de cristas correm para os dois lados, com repuxos subindo atrás delas.
                // No ar ele chicoteia a cauda lá de cima: um fio do Véu desce até o mar (ou o chão) e a batida sai dali
                Serpentear(voando ? alvo.Center + new Vector2(0f, -320f) : AlvoNaAgua(alvo) + new Vector2(0f, 40f), 7f * R, 0.07f, soAgua);
                Virar(NPC.velocity);
                for (int k = 0; k < 3; k++)
                {
                    if (voando && t == 12 + k * 30)
                    {
                        float baixoAviso = SuperficieAbaixo(NPC.Center, out _);
                        Aviso(NPC.Center, Math.Max(80f, baixoAviso - NPC.Center.Y), MathHelper.PiOver2, 2);
                    }
                    if (t != 24 + k * 30) continue;
                    float sup = voando ? SuperficieAbaixo(NPC.Center, out _) : EmAgua(NPC.Center) ? Superficie(NPC.Center) : NPC.Center.Y;
                    Vector2 de = new(NPC.Center.X, sup - 16f);
                    Tocar("golpe2", 1f, -0.2f + k * 0.15f);
                    Tremor(8f);
                    Vfx.Estouro(de, Vfx.Agua, 130f, 14);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Atirar(de, new Vector2(s * (7f + k * 1.5f) * R, 0f), 18, 356, Agua, 1.7f);
                        for (int j = 1; j <= 4; j++)
                        {
                            Vector2 jato = new(de.X + s * j * 150f + (k % 2) * 75f, sup);
                            for (int q = 0; q < 3; q++)
                                Atirar(jato + new Vector2(0f, q * 16f), new Vector2(Main.rand.NextFloat(-0.5f, 0.5f), -10f - q * 1.6f - j * 0.4f), 16, 357, Gota | ProjChefe.Atravessa, 1f);
                        }
                    }
                }
                if (t > 24 + 3 * 30 + 20) Mudar(Nadar);
                break;
            }
            case Fios:
            {
                // o Véu tece: fios descem do céu em fileira com uma brecha, ficam uns segundos e o leviatã investe por entre eles
                Serpentear(voando ? alvo.Center + new Vector2(0f, -300f) : AlvoNaAgua(alvo) + new Vector2(0f, 160f), 6f * R, 0.06f, soAgua);
                Virar(NPC.velocity);
                if (t == 1) Tocar("golpe3", 1f, 0.2f);
                int filas = Fase == 3 ? 3 : 2;
                for (int f = 0; f < filas; f++)
                {
                    int t0 = 8 + f * 46;
                    if (t == t0 && Servidor)
                    {
                        NPC.localAI[0] = alvo.Center.X - 720f + (f % 2) * 80f;
                        NPC.localAI[1] = Main.rand.Next(2, 8);
                        Aux = alvo.Center.Y - 900f;
                        NPC.netUpdate = true;
                    }
                    if (t != t0 + 1 && t != t0 + 36) continue;
                    for (int k = 0; k < 10; k++)
                    {
                        if (k == (int)NPC.localAI[1]) continue;
                        Vector2 topo = new(NPC.localAI[0] + k * 160f, Aux);
                        if (t == t0 + 1) Aviso(topo, 1800f, MathHelper.PiOver2, 6);
                        else if (Servidor)
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), topo, Vector2.Zero, ModContent.ProjectileType<ProjFioVeu>(), Escala.Proj(18), 0f,
                                Main.myPlayer, 1800f, MathHelper.PiOver2);
                    }
                    if (t == t0 + 36) Tocar("golpe2", 0.7f, 0.6f);
                }
                if (t > 8 + filas * 46 + 10) { Aux = 1; Mudar(SemInvestida ? Nadar : Investida); }
                break;
            }
            case Cuspe:
            {
                // cospe um jato d'água contínuo e vira a cabeça devagar atrás do jogador: dá para correr em volta dele
                Serpentear(voando ? alvo.Center + new Vector2(0f, -280f) : AlvoNaAgua(alvo), 4f * R, 0.05f, soAgua);
                Virar(NPC.velocity);
                Vector2 b = Boca;
                if (t <= 1) { Tocar("golpe3", 0.9f, 0.3f); NPC.localAI[0] = (alvo.Center - b).ToRotation(); NPC.netUpdate = true; }
                if (t < 20) Vfx.Carga(b, Vfx.Agua, 110f, 3);
                if (t >= 20 && t < 92)
                {
                    NPC.localAI[0] = NPC.localAI[0].AngleTowards((alvo.Center - b).ToRotation(), 0.022f * R);
                    if (t % 2 == 0)
                        Atirar(b, NPC.localAI[0].ToRotationVector2().RotatedByRandom(0.05f) * 15f * R, 16, 357, Agua, 1.1f);
                    if (t % 10 == 0) Tocar("golpe2", 0.3f, 0.8f);
                }
                if (t > 102) Mudar(Nadar);
                break;
            }
            case Bolhas:
            {
                // circula devagar e solta anéis de bolhas que param e depois perseguem, mais espinhas em onda
                Serpentear(voando ? alvo.Center + new Vector2(0f, -300f) : AlvoNaAgua(alvo) + new Vector2(0f, 120f), 5f * R, 0.06f, soAgua);
                Virar(NPC.velocity);
                if (t == 14 || t == 50 || (Fase == 3 && t == 86))
                {
                    Tocar("golpe2", 0.9f, t == 14 ? 0f : 0.2f);
                    Anel(NPC.Center, 10 + Fase * 2, 6.5f, 18, 358, Agua | ProjChefe.Para, t * 0.05f, 0.8f);
                }
                if (t == 32 || t == 68)
                    Leque(Boca, alvo.Center, 5, MathHelper.ToRadians(50), 9f, 18, 124, Veu | ProjChefe.Onda);
                if (t > (Fase == 3 ? 110 : 84)) Mudar(Nadar);
                break;
            }
            case Marionetes:
            {
                Serpentear(voando ? alvo.Center + new Vector2(0f, -320f) : AlvoNaAgua(alvo), 4f, 0.05f, soAgua);
                Virar(NPC.velocity);
                if (t == 10) { Tocar("golpe3", 0.7f, 0.4f); ChamarMarionetes(2); }
                if (t > 36) Mudar(Nadar);
                break;
            }
            case Geiser:
            {
                // passa por baixo do jogador e ergue gêiseres da superfície do mar
                // (no ar ele paira por cima e os gêiseres sobem do mar ou do chão debaixo do jogador)
                Vector2 sob = voando ? alvo.Center + new Vector2(0f, -340f) : AlvoNaAgua(alvo) + new Vector2(0f, 140f);
                Serpentear(sob, 8f * R, 0.07f, soAgua);
                Virar(NPC.velocity);
                if (t >= 30 && t < 130 && t % 20 == 10)
                {
                    Tocar("golpe2", 0.8f, 0.3f);
                    float sup = voando ? SuperficieAbaixo(alvo.Center, out _) : EmAgua(NPC.Center) ? Superficie(NPC.Center) : NPC.Center.Y;
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 de = new(alvo.Center.X + alvo.velocity.X * 18f + i * 140f + Main.rand.NextFloat(-30f, 30f), sup);
                        Aviso(de, 420f, -MathHelper.PiOver2, 2);
                        for (int j = 0; j < 4; j++)
                            Atirar(de + new Vector2(0f, j * 18f), new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), -13f - j * 1.5f), 18, 357, Gota | ProjChefe.Atravessa, 1.1f);
                    }
                }
                if (t > 150) Mudar(Nadar);
                break;
            }
            case Debater:
            {
                // se debate: jatos d'água sobem do chão debaixo do jogador e ao redor, espinhas em onda
                if (voando) Serpentear(alvo.Center + new Vector2(0f, -320f), 5f * R, 0.06f, false);
                else Serpentear(AlvoNaAgua(alvo), 5f * R, 0.06f, true);
                Virar(NPC.velocity);
                NPC.rotation += (float)Math.Sin(t * 0.5f) * 0.22f;
                if (t % 22 == 8 && t < 90 && Servidor)
                {
                    Tremor(4f);
                    for (int i = -1; i <= 1; i++)
                    {
                        float x = alvo.Center.X + alvo.velocity.X * 20f + i * 170f + Main.rand.NextFloat(-30f, 30f);
                        float y = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 100f));
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(x, y), Vector2.Zero, ModContent.ProjectileType<ProjColuna>(),
                            Escala.Proj(22), 0f, Main.myPlayer, 380f, 26, 2);
                    }
                }
                if (t % 18 == 0)
                    Leque(Boca, alvo.Center, 3, MathHelper.ToRadians(70), 8f, 18, 120 + (t / 18) % 8, Veu | ProjChefe.Onda, 1.1f);
                if (t > 104) Mudar(Nadar);
                break;
            }
            case Jatos:
            {
                // jatos que avançam pelo chão de um lado ao outro do jogador
                if (voando) Serpentear(alvo.Center + new Vector2(0f, -340f), 3f, 0.05f, false); else Serpentear(AlvoNaAgua(alvo), 3f, 0.05f, true);
                Virar(NPC.velocity);
                NPC.rotation += (float)Math.Sin(t * 0.4f) * 0.12f;
                if (t == 10 && Servidor)
                {
                    Tocar("golpe2", 1f, -0.2f);
                    float lado = NPC.Center.X < alvo.Center.X ? -1f : 1f;
                    for (int i = 0; i < 14; i++)
                    {
                        float x = alvo.Center.X + lado * (-700f + i * 100f);
                        float y = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 160f));
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(x, y), Vector2.Zero, ModContent.ProjectileType<ProjColuna>(),
                            Escala.Proj(22), 0f, Main.myPlayer, 460f, 22 + i * 4, 2);
                    }
                }
                if (t == 60 && Fase == 3)
                    Anel(NPC.Center, 18, 7f, 18, 357, Agua, 0f, 1.1f);
                if (t > 96) Mudar(Nadar);
                break;
            }
            case Investida:
            {
                // investidas curtas em cadeia, cada uma deixa um fio do Véu para trás
                if (SemInvestida) { Mudar(Nadar); break; }   // o nó da espinha foi cortado: a cauda não empurra
                int ciclo = (int)(40 / R);
                int k = t % ciclo;
                int vezes = Fase == 2 ? 4 : 5;
                if (k < 14)
                {
                    Serpentear(voando ? alvo.Center : AlvoNaAgua(alvo), 3f, 0.15f, soAgua);
                    if (k == 1)
                    {
                        float ang = (alvo.Center + alvo.velocity * 8f - NPC.Center).ToRotation();
                        NPC.localAI[0] = ang;
                        Aviso(NPC.Center, 1300f, ang, 6);
                        NPC.netUpdate = true;
                    }
                }
                else if (k == 14)
                {
                    NPC.velocity = NPC.localAI[0].ToRotationVector2() * 26f * R;
                    Tocar("golpe1", 0.9f, 0.3f);
                    if (Servidor)
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjFioVeu>(), Escala.Proj(18), 0f,
                            Main.myPlayer, 620f, NPC.localAI[0] + MathHelper.Pi);
                }
                else Serpentear(NPC.Center + NPC.velocity * 10f, NPC.velocity.Length() * (k > 28 ? 0.86f : 1f), 0.01f, soAgua);
                Virar(NPC.velocity);
                if (t >= ciclo * vezes) Mudar(Nadar);
                break;
            }
            case Trancos:
            {
                // Marionete: o Véu marca uma linha e as cordas puxam ele por ela num tranco; a corda estica, para ele de uma vez
                // e solta um anel de espinhas. Depois marca a próxima linha. Na fase 3 fios novos descem do céu só para o golpe.
                int ciclo = (int)(46 / R);
                int k = t % ciclo;
                int marca = (int)(26 / R);
                int vezes = Fase == 2 ? 4 : 5;
                if (k == 1)
                {
                    // a linha passa pelo jogador e sai do outro lado, sempre acima do mar
                    Vector2 de = NPC.Center;
                    Vector2 para = alvo.Center + alvo.velocity * 10f;
                    Vector2 fim = para + (para - de).SafeNormalize(Vector2.UnitX) * 420f;
                    if (EmAgua(fim)) fim.Y = Superficie(fim) - 200f;
                    NPC.localAI[0] = fim.X; NPC.localAI[1] = fim.Y;
                    Aviso(de, Math.Max(60f, (fim - de).Length()), (fim - de).ToRotation(), 6);
                    Tocar("golpe2", 0.6f, 0.5f);
                    NPC.netUpdate = true;
                }
                Vector2 destino = new(NPC.localAI[0], NPC.localAI[1]);
                if (k < marca)
                {
                    // pendurado: as cordas seguram e ele treme, já virado para a linha
                    NPC.velocity *= 0.86f;
                    if (k > 1) Virar(destino - NPC.Center);
                    NPC.rotation += (float)Math.Sin(t * 0.9f) * 0.03f;
                }
                else if (k == marca)
                {
                    Vector2 d = destino - NPC.Center;
                    NPC.velocity = d / 12f;
                    if (NPC.velocity.Length() > 48f) NPC.velocity = NPC.velocity.SafeNormalize(Vector2.UnitX) * 48f;
                    Tocar("golpe1", 1f, 0.2f);
                    Tremor(6f);
                    Vfx.Estouro(NPC.Center, Roxo, 90f, 8, false);
                    if (Servidor)
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjFioVeu>(), Escala.Proj(18), 0f,
                            Main.myPlayer, Math.Max(60f, d.Length()), d.ToRotation());
                }
                else if (k == marca + 12)
                {
                    NPC.velocity *= 0.12f;
                    Anel(NPC.Center, Fase == 2 ? 8 : 12, 6.5f * R, 18, 124, Veu, t * 0.1f, 1f);
                    Tocar("golpe3", 0.6f, 0.4f);
                    Tremor(5f);
                }
                else if (k > marca + 12) NPC.velocity *= 0.9f;
                if (k >= marca) Virar(NPC.velocity);
                if (t >= ciclo * vezes) Mudar(Nadar);
                break;
            }
            case Mare:
            {
                // Maré puxada: o Véu puxa o mar para cima. A água sobe só no desenho (o mundo não muda), alaga a praia e ele
                // nada por ela atrás de você; quem fica dentro dela se molha e anda pesado. No alto da maré uma crista corre
                // pelos dois lados e ele cospe gotas em leque. Quando ela desce, se ele ficou no raso cai de volta no mar.
                if (t <= 1)
                {
                    NPC.localAI[0] = alvo.Center.X;
                    NPC.localAI[1] = temMar ? Superficie(mar) : EmAgua(NPC.Center) ? Superficie(NPC.Center) : alvo.Center.Y + 160f;
                    NPC.netUpdate = true;
                    Tocar("golpe3", 1f, -0.5f);
                    Tremor(6f);
                }
                if (NPC.localAI[1] != 0f)
                {
                    mareTopo = NPC.localAI[1] - MareAltura(t);
                    mareX0 = NPC.localAI[0] - MareLargura;
                    mareX1 = NPC.localAI[0] + MareLargura;
                    mareTique = Main.GameUpdateCount;
                }
                Serpentear(AlvoNaAgua(alvo), 10.5f * R, 0.06f, soAgua);
                Virar(NPC.velocity);
                if (!Main.dedServ)
                {
                    Player eu = Main.LocalPlayer;
                    if (eu.active && !eu.dead && MareCobre(eu.Center))
                    {
                        eu.AddBuff(BuffID.Wet, 120);
                        eu.velocity.X *= 0.965f;
                        if (eu.velocity.Y > 3f) eu.velocity.Y *= 0.9f;
                    }
                    if (t < 150 && Main.rand.NextBool(2))
                    {
                        Vector2 crista = new(NPC.localAI[0] + Main.rand.NextFloat(-MareLargura, MareLargura), mareTopo);
                        if (Vector2.Distance(crista, Main.LocalPlayer.Center) < 1400f)
                            Dust.NewDustPerfect(crista, DustID.Water, new Vector2(Main.rand.NextFloat(-1f, 1f), -2f), 0, default, 1.3f);
                    }
                }
                if (t == 62)
                {
                    Tocar("golpe2", 1f, -0.3f);
                    Tremor(6f);
                    for (int sd = -1; sd <= 1; sd += 2)
                        Atirar(new Vector2(alvo.Center.X - sd * 700f, mareTopo - 18f), new Vector2(sd * 7.5f * R, 0f), 18, 356, Agua, 1.7f);
                }
                if (t == 80 || t == 110 || t == 140)
                    Leque(Boca, alvo.Center, 4 + Fase, MathHelper.ToRadians(45), 8f * R, 16, 357, Agua, 1.1f);
                if (t > 205) Mudar(Nadar);
                break;
            }
            case Destrocos:
            {
                // cospe o que engoliu dos naufrágios: ossos que quicam, tábuas que giram e pedaços de casco que se partem em tábuas
                // quando batem no chão. Na fase 3 vêm âncoras também. Tudo cai em arco: dá para ler a queda e sair de baixo.
                Vector2 quer = voando ? alvo.Center + new Vector2((float)Math.Sin(t * 0.03f) * 260f, -330f) : AlvoNaAgua(alvo);
                Serpentear(quer, 6f * R, 0.06f, soAgua);
                Virar(NPC.velocity);
                int fim = Fase == 1 ? 90 : 112;
                if (t == 1) Tocar("golpe3", 1f, -0.6f);
                if (t < 24 && !Main.dedServ) Vfx.Carga(Boca, new Color(210, 180, 130), 120f, 2);
                if (t >= 24 && t < fim && t % 8 == 0)
                {
                    Tocar("golpe2", 0.6f, -0.3f + Main.rand.NextFloat(0.3f));
                    Vector2 b = Boca;
                    Vector2 d = alvo.Center + alvo.velocity * 20f + new Vector2(Main.rand.NextFloat(-160f, 160f), 0f) - b;
                    float tempo = MathHelper.Clamp(d.Length() / 13f, 26f, 55f);
                    Vector2 v = new(d.X / tempo, d.Y / tempo - 0.5f * 0.22f * tempo);
                    if (v.Length() > 22f) v = v.SafeNormalize(-Vector2.UnitY) * 22f;
                    int qual = (t / 8) % 4;
                    if (qual == 3 && Fase == 3 && (t / 32) % 2 == 1) Atirar(b, v * 0.9f, 22, 352, ProjChefe.Gravidade, 1.1f);   // âncora
                    else if (qual == 3) Atirar(b, v * 0.85f, 24, ProjChefe.SpriteDestroco, ProjChefe.Gravidade, 1.6f);         // casco
                    else Atirar(b, v, 16, ProjChefe.SpriteDestroco, ProjChefe.Gravidade | (qual == 0 ? ProjChefe.Quica : 0), 1f); // osso ou tábua
                }
                if (t > fim + 16) Mudar(Nadar);
                break;
            }
            case Solto:
            {
                // nós cortados: as cordas soltam e ele fica pendurado no ar, tonto, levando mais dano. Não cai no mar: desde que
                // recebeu os fios ele só fica no ar, então desce devagar e boia acima da água (ou do chão) até as cordas voltarem
                float baixo = SuperficieAbaixo(NPC.Center, out _);
                NPC.velocity.X *= 0.95f;
                NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, NPC.Center.Y < baixo - 260f ? 2.2f : -1.5f, 0.06f);
                NPC.rotation += (float)Math.Sin(t * 0.2f) * 0.02f;
                if (t == 2) CortarCordas();
                if (!Main.dedServ && t % 6 == 0)
                    Dust.NewDustPerfect(NPC.Top + new Vector2((float)Math.Cos(t * 0.3f) * 60f, -30f), DustID.YellowStarDust, Vector2.Zero, 0, default, 1.6f).noGravity = true;
                if (t > 200)
                {
                    if (Fase == 2) { ChamarNos(); Tocar("golpe3", 0.9f, -0.2f); }
                    Mudar(Nadar);
                }
                break;
            }
            default:
                Mudar(Nadar);
                break;
        }

        // fases 2 e 3: só no ar. Se a cabeça encosta na água, os fios do Véu puxam ele para cima num respingo
        if (esperaRespingo > 0) esperaRespingo--;
        if (voando && EmAgua(NPC.Center))
        {
            if (NPC.velocity.Y > -3f) NPC.velocity.Y = -Math.Max(4f, Math.Abs(NPC.velocity.Y) * 0.7f);
            if (esperaRespingo <= 0)
            {
                esperaRespingo = 40;
                Tocar("golpe2", 0.6f, 0.3f);
                if (!Main.dedServ) Vfx.Estouro(NPC.Center, Vfx.Agua, 100f, 10);
            }
        }
    }

    // a maré puxada: uma faixa d'água translúcida da crista até um pouco abaixo do mar, com espuma na crista
    void DesenharMare()
    {
        float sobe = MareAltura((int)Timer);
        if (sobe < 2f || NPC.localAI[1] == 0f) return;
        float cx = NPC.localAI[0], baseY = NPC.localAI[1];
        float x0 = Math.Max(cx - MareLargura, Main.screenPosition.X - 32f), x1 = Math.Min(cx + MareLargura, Main.screenPosition.X + Main.screenWidth + 32f);
        if (x1 <= x0) return;
        float topo = baseY - sobe;
        float fundo = Math.Min(baseY + 48f, Main.screenPosition.Y + Main.screenHeight + 32f);
        float g = Main.GameUpdateCount;
        float alfa = MathHelper.Clamp(sobe / 60f, 0f, 1f);
        float Onda(float x) => (float)Math.Sin(x * 0.012f + g * 0.09f) * 9f + (float)Math.Sin(x * 0.031f - g * 0.13f) * 4f;
        for (float x = x0 - x0 % 16f; x < x1; x += 16f)
        {
            float y0 = topo + Onda(x), y1 = topo + Onda(x + 16f);
            Vector2 meio = new(x + 8f, y0);
            if (Solido(meio + new Vector2(0f, 4f))) continue;   // morro mais alto que a maré: ali não tem água
            // a faixa para no primeiro bloco: a água cobre a praia, não a terra por baixo dela
            float yb = y0;
            while (yb < fundo && !Solido(new Vector2(x + 8f, yb + 8f))) yb += 16f;
            yb = Math.Min(yb + 6f, fundo);
            if (yb > y0)
            {
                Color luz = Lighting.GetColor((int)(meio.X / 16f), (int)((y0 + 40f) / 16f));
                Color agua = ArteChefe.Mult(new Color(70, 150, 235), Color.Lerp(luz, Color.White, 0.45f));
                ArteChefe.Linha(meio, new Vector2(x + 8f, yb), agua * (0.36f * alfa), 16f);
                ArteChefe.Linha(meio, new Vector2(x + 8f, Math.Min(yb, y0 + 26f)), new Color(150, 215, 255) * (0.22f * alfa), 16f);
            }
            ArteChefe.Linha(new Vector2(x, y0), new Vector2(x + 16f, y1), new Color(225, 245, 255) * (0.8f * alfa), 3f);
        }
    }

    // fios do Véu esticados do céu até o corpo enquanto ele é puxado em trancos
    void DesenharTrancos()
    {
        float topo = Main.screenPosition.Y - 200f;
        for (int k = -1; k <= 1; k++)
        {
            Vector2 b = Amarra(k);
            Vector2 a = new(b.X + k * 140f + (float)Math.Sin(Main.GameUpdateCount * 0.05f + k) * 20f, topo);
            ArteChefe.Linha(a, b, new Color(200, 120, 255) * 0.75f, 4f);
            ArteChefe.Linha(a, b, Color.White * 0.45f, 1.5f);
            Vfx.Glow(b, Roxo, 40f, 0.35f);
        }
    }

    // a frente do peixe (cabeça, costelas e nadadeiras) sai da folha recortada; o resto do corpo são os gomos.
    // Fase 2: as cordas descem do alto da tela até os nós (os nós desenham o resto até o corpo).
    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if ((int)Estado == Mare) DesenharMare();
        if ((int)Estado == Trancos) DesenharTrancos();
        int tipo = ModContent.NPCType<NoDeCorda>();
        float topo = Main.screenPosition.Y - 200f;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (!n.active || n.type != tipo || n.ai[3] == 1f || (int)n.ai[0] != NPC.whoAmI) continue;
            Vector2 a = new(n.Center.X + (float)Math.Sin(n.ai[2] * 0.02f + n.ai[1]) * 30f, topo);
            Color cor = new Color(200, 120, 255) * 0.7f;
            ArteChefe.Linha(a, n.Center, cor, 4f);
            ArteChefe.Linha(a, n.Center, Color.White * 0.4f, 1.5f);
        }

        Texture2D tex = ModContent.Request<Texture2D>(Pasta + "LeviataDeCordasFrente", AssetRequestMode.ImmediateLoad).Value;
        int quadro = NPC.frame.Y / QA * Colunas + NPC.frame.X / QL;
        bool faseTres = quadro >= 86;
        // pivô (meio da cabeça) e inclinação do desenho dentro do quadro: a fase 3 foi desenhada de cabeça erguida
        Vector2 piv = faseTres ? new Vector2(105f, 35f) : new Vector2(112f, 58f);
        float inclinado = faseTres ? -0.745f : -0.133f;
        float rumo = RumoAng;
        bool direita = Math.Cos(rumo) >= 0;
        float rot = direita ? rumo - inclinado : rumo + inclinado;
        Vector2 origem = direita ? piv : new Vector2(piv.X, QA - piv.Y);
        SpriteEffects fx = direita ? SpriteEffects.None : SpriteEffects.FlipVertically;
        Vector2 pos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY);
        Color c = NPC.GetAlpha(Color.Lerp(drawColor, Color.White, 0.4f));
        float esc = NPC.scale * Esc;
        if (NPC.velocity.Length() > 14f)
            for (int k = NPC.oldPos.Length - 1; k > 0; k -= 2)
                spriteBatch.Draw(tex, NPC.oldPos[k] + NPC.Size / 2f - screenPos, NPC.frame, CorTema * (0.25f * (1f - k / (float)NPC.oldPos.Length)), rot, origem, esc, fx, 0f);
        if (Fase == 3) Vfx.Glow(NPC.Center - Rumo * 30f * Esc, Roxo, 60f * Esc, 0.3f);
        spriteBatch.Draw(tex, pos, NPC.frame, c, rot, origem, esc, fx, 0f);
        return false;
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Fase == 2 && Preso(NPC.whoAmI)) modifiers.FinalDamage *= 0.5f;
        if (Estado == Solto) modifiers.FinalDamage *= 1.35f;
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaLeviata>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Leviata()) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(LeviataDeCordas));
}

// Nó de corda: fica acima do leviatã segurando uma corda do Véu. ai[0] = chefe, ai[1] = posição (-1, 0, 1).
// O mesmo tipo de NPC também faz os gomos do corpo do leviatã (ai[3] = 1), para não criar um tipo novo:
// ai[1] = posição no corpo (1 em diante), ai[2] = gomo da frente. O gomo segue o da frente e divide a vida com a cabeça.
public class NoDeCorda : ModNPC
{
    public override string Texture => ArteChefe.Vazio;
    public bool Gomo => NPC.ai[3] == 1f;
    bool gomoPronto;

    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = NPC.height = 34;
        NPC.lifeMax = 320; NPC.damage = 0; NPC.defense = 6;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.Item27; NPC.DeathSound = SoundID.Item89;
        NPC.aiStyle = -1;
        NPC.dontCountMe = true;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(320 * Escala.Vida * 0.8f);
    }

    bool PegarChefe(out NPC c)
    {
        c = default;
        int i = (int)NPC.ai[0];
        if (i < 0 || i >= Main.maxNPCs) return false;
        c = Main.npc[i];
        return c.active && c.type == ModContent.NPCType<LeviataDeCordas>();
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        if (!Gomo) return false;
        cooldownSlot = ImmunityCooldownID.BossNoCheese;
        return PegarChefe(out NPC c) && !ChefeBase.EmCena(c);
    }

    public override bool CheckActive() => !Gomo;

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        // armas que atravessam acertam vários gomos de uma vez: cada gomo passa só metade do dano
        if (Gomo) modifiers.FinalDamage *= 0.5f;
    }

    void IAGomo(NPC cab)
    {
        int g = (int)NPC.ai[1], f = (int)NPC.ai[2];
        if (f < 0 || f >= Main.maxNPCs || !Main.npc[f].active) { NPC.active = false; return; }
        if (!gomoPronto)
        {
            gomoPronto = true;
            Vector2 c0 = NPC.Center;
            NPC.width = NPC.height = LeviataDeCordas.CaixaGomo(g);
            NPC.Center = c0;
            NPC.npcSlots = 0f;
            NPC.HitSound = SoundID.NPCHit2;
            NPC.DeathSound = SoundID.NPCDeath5;
        }
        NPC.realLife = cab.whoAmI;
        NPC.lifeMax = cab.lifeMax;
        NPC.life = cab.life;
        NPC.defense = cab.defense + 4;
        NPC.damage = (int)(cab.damage * (g <= 6 ? 0.85f : 0.6f));
        NPC.dontTakeDamage = cab.dontTakeDamage;
        NPC.velocity = Vector2.Zero;
        if (g <= 2 && cab.ModNPC is LeviataDeCordas lv)
        {
            // o peito e o primeiro gomo ficam presos à cabeça: o desenho da frente é rígido até o toco onde a cauda emenda
            NPC.Center = cab.Center - lv.Rumo * (g == 1 ? 46f : 86f) * LeviataDeCordas.Esc + lv.Barriga * (g == 1 ? 0f : 5f) * LeviataDeCordas.Esc;
            NPC.rotation = lv.RumoAng;
        }
        else
        {
            Vector2 d = Main.npc[f].Center - NPC.Center;
            float l = d.Length();
            if (l > 0.01f)
            {
                NPC.rotation = d.ToRotation();
                NPC.Center = Main.npc[f].Center - d / l * LeviataDeCordas.PassoGomo(g);
            }
        }
        if (g % 3 == 0) Lighting.AddLight(NPC.Center, 0.3f, 0.2f, 0.55f);
        // avisa o gomo da frente de quem vem atrás dele (o desenho do corpo precisa dos dois vizinhos)
        if (Main.npc[f].ModNPC is NoDeCorda nf && nf.Gomo) nf.atras = NPC.whoAmI;
    }

    int atras = -1;

    // luz do mundo naquele ponto, clareada como o resto do chefe
    Color LuzEm(Vector2 p)
    {
        Color luz = Lighting.GetColor((int)(p.X / 16f), (int)(p.Y / 16f));
        return NPC.GetAlpha(Color.Lerp(luz, Color.White, 0.4f));
    }

    // trecho da faixa de carne deste gomo: do meio do caminho até o gomo da frente ao meio do caminho até o de trás,
    // numa curva que passa perto do centro dele. As fatias vizinhas se cobrem um pouco para a dobra não abrir frestas.
    void DesenharTrecho(SpriteBatch sb, Vector2 screenPos, NPC cab, LeviataDeCordas lv, int g, bool direita)
    {
        const float E = LeviataDeCordas.Esc;
        int f = (int)NPC.ai[2];
        if (f < 0 || f >= Main.maxNPCs) return;
        Vector2 eu = NPC.Center, frente = Main.npc[f].Center;
        float uEu = LeviataDeCordas.UGomo(g);
        float uA, uB;
        Vector2 m0, m1;
        if (g == 2)
        {
            uA = 0f;
            m0 = eu + lv.Rumo * LeviataDeCordas.CorpoInicio * E;
        }
        else
        {
            uA = (LeviataDeCordas.UGomo(g - 1) + uEu) / 2f;
            m0 = (frente + eu) / 2f;
        }
        Vector2 paraTras = (eu - m0).SafeNormalize(Vector2.UnitX);
        bool temAtras = atras >= 0 && atras < Main.maxNPCs && Main.npc[atras].active && Main.npc[atras].type == NPC.type
            && Main.npc[atras].ai[3] == 1f && (int)Main.npc[atras].ai[2] == NPC.whoAmI;
        if (g >= 12)
        {
            uB = LeviataDeCordas.CorpoComp;
            Vector2 d = temAtras ? (Main.npc[atras].Center - eu).SafeNormalize(paraTras) : paraTras;
            m1 = eu + d * LeviataDeCordas.CaudaEmenda * E;
        }
        else
        {
            uB = (uEu + LeviataDeCordas.UGomo(g + 1)) / 2f;
            m1 = temAtras ? (eu + Main.npc[atras].Center) / 2f : eu + paraTras * (uB - uEu) * E;
        }
        Texture2D tex = ModContent.Request<Texture2D>(LeviataDeCordas.Pasta + "LeviataDeCordasCorpo", AssetRequestMode.ImmediateLoad).Value;
        int linha = (int)cab.ai[3] >= 3 ? LeviataDeCordas.CorpoAlt : 0;
        SpriteEffects fx = direita ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Vector2 origem = new(2f, direita ? LeviataDeCordas.CorpoAlt - LeviataDeCordas.CorpoEixo : LeviataDeCordas.CorpoEixo);
        float larg = uB - uA;
        // de trás para a frente: a fatia mais perto da cabeça fica por cima
        for (float u = MathF.Floor(uB) - 2f; u > uA - 2f; u -= 2f)
        {
            float meio = u + 1f;
            float t = MathHelper.Clamp((meio - uA) / larg, 0f, 1f);
            float it = 1f - t;
            Vector2 p = it * it * m0 + 2f * it * t * eu + t * t * m1;
            Vector2 tg = 2f * it * (eu - m0) + 2f * t * (m1 - eu);
            if (tg.LengthSquared() < 0.001f) tg = paraTras;
            int x0 = Math.Max(0, (int)u - 1);
            int x1 = Math.Min(LeviataDeCordas.CorpoComp, (int)u + 3);
            if (x1 <= x0) continue;
            var q = new Rectangle(x0, linha, x1 - x0, LeviataDeCordas.CorpoAlt);
            sb.Draw(tex, p - screenPos, q, LuzEm(p), tg.ToRotation(), new Vector2(meio - x0, origem.Y), E, fx, 0f);
        }
        if (linha > 0 && g % 2 == 0) Vfx.Glow(eu, new Color(190, 130, 255), LeviataDeCordas.Grossura(uEu) * E * 0.9f, 0.2f);
    }

    public override void AI()
    {
        if (!PegarChefe(out NPC c)) { NPC.active = false; return; }
        if (Gomo) { IAGomo(c); return; }
        NPC.ai[2]++;
        Vector2 quer = c.Center + new Vector2(NPC.ai[1] * 380f + (float)Math.Sin(NPC.ai[2] * 0.03f + NPC.ai[1]) * 40f, -560f + Math.Abs(NPC.ai[1]) * 60f);
        NPC.velocity = (quer - NPC.Center) * 0.1f;
        Lighting.AddLight(NPC.Center, 0.6f, 0.3f, 0.9f);
        if (!Main.dedServ && Main.rand.NextBool(4))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.PurpleTorch, 0, 0, 0, default, 1.2f).noGravity = true;
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        int n = !Gomo && NPC.life <= 0 ? 24 : 4;
        // nó cortado pelo jogador (não pelas cordas arrebentando): mostra qual parte do corpo ficou solta
        if (!Gomo && NPC.life <= 0 && PegarChefe(out NPC chefe) && chefe.ModNPC is LeviataDeCordas lev && lev.Fase == 2 && !lev.Atordoado)
        {
            int k = (int)NPC.ai[1];
            bool pt = Textos.Pt;
            string txt = k < 0 ? (pt ? "Sem mordida!" : "No bite!") : k == 0 ? (pt ? "Sem descarga!" : "No discharge!") : (pt ? "Sem investida!" : "No lunge!");
            CombatText.NewText(NPC.getRect(), new Color(220, 160, 255), txt, true);
            Vfx.Estouro(NPC.Center, new Color(200, 120, 255), 110f, 12);
        }
        for (int i = 0; i < n; i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.PurpleTorch, hit.HitDirection * 2f, -1f, 0, default, 1.4f).noGravity = true;
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        bool temChefe = PegarChefe(out NPC c);
        if (Gomo)
        {
            int g = (int)NPC.ai[1];
            if (g <= 1 || !temChefe || c.ModNPC is not LeviataDeCordas lv) return false;   // o peito é desenhado junto com a cabeça
            // o dorso fica do mesmo lado no corpo inteiro: quem manda é o rumo da cabeça, não o de cada gomo
            bool direita = Math.Cos(lv.RumoAng) >= 0;
            if (g <= 12) { DesenharTrecho(spriteBatch, screenPos, c, lv, g, direita); return false; }
            // nadadeira da cauda: presa na ponta da faixa, abanando um pouco
            int f = (int)NPC.ai[2];
            if (f < 0 || f >= Main.maxNPCs) return false;
            Texture2D tc = ModContent.Request<Texture2D>(LeviataDeCordas.Pasta + "LeviataDeCordasCauda", AssetRequestMode.ImmediateLoad).Value;
            var q = new Rectangle(126, 0, 66, 48);
            Vector2 dir = (NPC.Center - Main.npc[f].Center).SafeNormalize(Vector2.UnitX);
            Vector2 emenda = Main.npc[f].Center + dir * LeviataDeCordas.CaudaEmenda * LeviataDeCordas.Esc;
            float abana = (float)Math.Sin(Main.GameUpdateCount * 0.11f + NPC.whoAmI) * 0.16f;
            if ((int)c.ai[3] >= 3) Vfx.Glow(emenda, new Color(190, 130, 255), 46f, 0.3f);
            spriteBatch.Draw(tc, emenda - screenPos, q, LuzEm(NPC.Center), dir.ToRotation() + abana, new Vector2(3f, direita ? 22f : 26f),
                LeviataDeCordas.Esc, direita ? SpriteEffects.FlipVertically : SpriteEffects.None, 0f);
            return false;
        }
        float pulso = 0.75f + 0.25f * (float)Math.Sin(NPC.ai[2] * 0.15f);
        if (temChefe)
        {
            Vector2 a = NPC.Center, b = c.ModNPC is LeviataDeCordas lv ? lv.Amarra((int)NPC.ai[1]) : c.Center;
            // a corda balança um pouco no meio
            Vector2 meio = (a + b) / 2f + new Vector2((float)Math.Sin(NPC.ai[2] * 0.07f) * 18f, 0f);
            Color cor = new Color(200, 120, 255) * (0.8f * pulso);
            ArteChefe.Linha(a, meio, cor, 4f);
            ArteChefe.Linha(meio, b, cor, 4f);
            ArteChefe.Linha(a, meio, Color.White * 0.5f, 1.5f);
            ArteChefe.Linha(meio, b, Color.White * 0.5f, 1.5f);
        }
        Texture2D t = ArteChefe.P(152);
        spriteBatch.Draw(t, NPC.Center - screenPos, null, new Color(220, 160, 255) * pulso, NPC.ai[2] * 0.05f, t.Size() / 2f, 2.4f, SpriteEffects.None, 0f);
        spriteBatch.Draw(t, NPC.Center - screenPos, null, Color.White * 0.6f, -NPC.ai[2] * 0.08f, t.Size() / 2f, 1.4f, SpriteEffects.None, 0f);
        return false;
    }
}

// Peixe marionete: nada em ondas atrás do jogador e investe de tempos em tempos.
public class PeixeMarionete : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/LeviataDeCordas/LeviataDeCordasLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<LeviataDeCordas>();
    protected override int Poeira => DustID.PurpleTorch;

    public override void SetDefaults()
    {
        NPC.width = 34; NPC.height = 26;
        NPC.lifeMax = 120; NPC.damage = 22; NPC.defense = 6;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.4f;
        NPC.HitSound = SoundID.NPCHit2; NPC.DeathSound = SoundID.NPCDeath1;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        int k = (int)NPC.ai[2] % 120;
        if (k < 90)
        {
            float a = NPC.ai[1] + NPC.ai[2] * 0.02f;
            Vector2 quer = p.Center + a.ToRotationVector2() * 220f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.05f, 0.1f);
        }
        else if (k == 90)
        {
            Atacando = true;
            quadroAtaque = 0;
            NPC.velocity = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 12f;
        }
        else NPC.velocity *= 0.97f;
        NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
    }
}

// Fio do Véu deixado pela investida: uma linha roxa que fere por alguns segundos. ai[0] = comprimento, ai[1] = ângulo
public class ProjFioVeu : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    Vector2 Fim => Projectile.Center + Projectile.ai[1].ToRotationVector2() * Projectile.ai[0];

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 150;
        Projectile.tileCollide = false;
    }

    public override void AI()
    {
        Projectile.velocity = Vector2.Zero;
        if (Projectile.timeLeft < 30) Projectile.alpha = (int)(255 * (1f - Projectile.timeLeft / 30f));
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Projectile.timeLeft > 140 || Projectile.alpha > 120) return false;
        float _ = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, Fim, 10f, ref _);
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        float a = 1f - Projectile.alpha / 255f;
        float pisca = Projectile.timeLeft > 140 ? 0.4f : 1f;
        ArteChefe.Linha(Projectile.Center, Fim, new Color(190, 110, 255) * (0.5f * a * pisca), 8f);
        ArteChefe.Linha(Projectile.Center, Fim, new Color(240, 200, 255) * (0.9f * a * pisca), 2f);
        return false;
    }
}
