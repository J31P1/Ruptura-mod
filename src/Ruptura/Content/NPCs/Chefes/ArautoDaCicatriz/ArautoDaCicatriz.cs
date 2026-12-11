using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaArautoDaCicatriz;

namespace Ruptura.Content.NPCs.Chefes.ArautoDaCicatriz;

// Arauto da Cicatriz (chefe 10): na Cicatriz Celeste, depois da Plantera. Ave colossal de céu rachado, voo de abutre.
// Abre fendas no ar que puxam o jogador (Puxão da Fenda) e cospem lascas de céu. Sombra do abutre: plana devagar lá em cima
// e as penas só caem dentro da sombra que ele faz no chão. Muda: passa rente por cima soltando penas que se cravam no chão
// e depois disparam para cima, uma atrás da outra. Fase 2: atravessa as próprias fendas e reaparece cortando, e gira uma
// espiral de penas (sem puxar). Fase 3: Costura rompida, duas fendas ligadas por um fio; o que entra numa sai pela outra,
// os tiros dele e os do jogador.
[AutoloadBossHead]
public class ArautoDaCicatriz : ChefeV4
{
    const int Pairar = 0, Rajada = 1, Mergulho = 2, Fendas = 3, ChuvaEstelar = 4, Espiral = 5, Travessia = 6, Buraco = 7, Rasante = 8;
    public const float Esc = Porte.Arauto;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaArautoDaCicatriz.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.68f, 0.34f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 72000;
    protected override int DanoBase => 100;
    protected override int DefesaBase => 38;
    protected override string NomeTrilha => "chefe10_arauto";
    protected override int MusicaReserva => MusicID.Boss2;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/ArautoDaCicatriz/ArautoDaCicatriz_Fundo";
    public override Color CorTema => new(120, 190, 255);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraCeleste>();
    protected override int PoeiraTema => DustID.BlueCrystalShard;
    protected override float EscalaArte => Esc;

    // pontos medidos na folha: o bico e o clarão do peito (onde as penas se soltam e onde mora o buraco da fase 3)
    Vector2 Bico => Fase == 1 ? Ponto(60, -15) : Fase == 2 ? Ponto(45, 2) : Ponto(60, -12);
    Vector2 Peito => Fase == 1 ? Ponto(31, 13) : Fase == 2 ? Ponto(20, 8) : Ponto(20, 6);
    protected override Vector2[] PontosDeAtaque => new[] { Bico, Peito };

    protected override float EscalaTiro => Porte.Tiro(Esc);
    protected override float NucleoContato => 0.5f;
    protected override float Folga => NPC.height * 0.5f + 170f;
    protected override bool GolpeDeCorpo => NPC.velocity.Length() > 17f;
    protected override float Rastro => Estado == Mergulho || Estado == Travessia ? 0.8f : Fase == 3 ? 0.35f : 0f;

    const int RitmoRajada = 34, QuadroRajada = 12;
    static readonly int Pena = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);
    static readonly int Lasca = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2);
    Vector2 centroFendas;
    float giroFendas;

    // Sombra do abutre: onde a sombra dele cai no chão
    float sombraX, sombraY;
    float LarguraSombra => 360f + 40f * Fase;
    // Muda: penas cravadas no chão (Pousa = quando a pena chega no chão; Solta = quando dispara para cima)
    struct Cravada { public Vector2 Pos; public uint Pousa, Solta; }
    readonly List<Cravada> cravadas = new();
    const int AvisoMuda = 36;
    // Costura rompida: duas fendas em par; nA e nB apontam para fora da frente de cada uma
    Vector2 costuraA, costuraB, costuraNA, costuraNB;
    bool costuraAberta;
    uint costuraDesde;
    readonly Dictionary<int, uint> costuraEspera = new();
    const float RaioCostura = 52f;
    static readonly int PenaQueda = ProjChefe.Brilho | ProjChefe.Cor(0);

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = (int)(CaixaL1 * 0.5f * Esc);
        NPC.height = (int)(CaixaA1 * 0.55f * Esc);
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.NPCDeath7;
        NPC.value = Item.buyPrice(gold: 25);
    }

    // F1Voo: do quadro 3 ao 8 o desenho vira outro pássaro; F1Rajada 13-14 são borrões
    protected override bool QuadroRuim(int i) => Em(i, F1Voo, 3, 8) || Em(i, F1Rajada, 13, 14);

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : Fase == 2 ? F2Idle : F3Idle;
        Anim golpe = Fase == 1 ? F1Rajada : Fase == 2 ? F2Fenda : F3Buraco;
        return (int)Estado switch
        {
            Rajada => Fase == 1 ? (F1Rajada, 2, true) : (golpe, 2, true),
            ChuvaEstelar => (Fase == 1 ? F1Voo : idle, 4, true),
            Rasante => (Fase == 1 ? F1Voo : idle, 3, true),
            Mergulho => Fase == 1 ? (F1Voo, 3, true) : (idle, 3, true),
            Fendas or Travessia => (golpe, 4, false),
            Espiral => (golpe, 5, true),
            Buraco => (F3Buraco, 5, true),
            _ => (idle, 5, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(14f);
        cravadas.Clear();
        costuraAberta = false;
        if (nova == 3) NPC.defense = DefesaBase - 8;
        for (int i = 0; i < 2 + nova; i++) Chamar(ModContent.NPCType<PenaViva>(), 6, i);
    }

    protected override void AoTransicionar(int t)
    {
        NPC.alpha = 0;
        if (t == 1) Tocar("golpe4", 1.2f, -0.2f);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(12f);
            Anel(NPC.Center, 24, 8f, 26, 241, Pena, Main.rand.NextFloat(), 1.5f);
            Anel(NPC.Center, 16, 5f, 26, 200, Lasca | ProjChefe.Gira, Main.rand.NextFloat(), 1.4f);
        }
        Poeira(DustID.BlueCrystalShard, 2, 6f, 1.6f);
    }

    protected override void AoMorrerAnim(int t)
    {
        NPC.alpha = 0;
        Poeira(DustID.BlueCrystalShard, 3, 8f, 1.8f);
        if (t % 18 == 0) { Tocar("dano", 0.8f, t / 110f); Tremor(5f); }
        if (t == DuracaoMorte - 8)
        {
            Tremor(18f);
            Anel(NPC.Center, 30, 10f, 0, 249, Pena, 0f, 1.6f);
        }
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        Lighting.AddLight(NPC.Center, 0.4f, 0.7f, 1.1f);
        if (Estado != Travessia && NPC.alpha > 0) NPC.alpha = Math.Max(0, NPC.alpha - 25);
        // inclina o corpo na direção do voo, como um abutre planando
        float inclina = MathHelper.Clamp(NPC.velocity.X * 0.018f + NPC.velocity.Y * 0.01f * -Face, -0.35f, 0.35f);
        NPC.rotation = MathHelper.Lerp(NPC.rotation, Estado == Buraco || Estado == Espiral ? 0f : inclina, 0.12f);
        if (Estado != Mergulho && cravadas.Count > 0) cravadas.Clear();
        if (Estado != Buraco) costuraAberta = false;

        switch ((int)Estado)
        {
            case Pairar:
            {
                // circula alto sobre o jogador, planando em elipse como um abutre, e bate as asas de vez em quando
                float ang = Main.GameUpdateCount * 0.024f * R + NPC.whoAmI;
                Vector2 quer = alvo.Center + new Vector2((float)Math.Cos(ang) * 520f, -330f + (float)Math.Sin(ang * 2f) * 80f);
                Voar(quer, (Fase == 1 ? 11f : Fase == 2 ? 13f : 15f) * R, 0.06f);
                NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
                if (t % 40 == 0) { NPC.velocity.Y -= 3f; Tocar("golpe1", 0.3f, 0.6f); }
                int espera = Fase == 1 ? 50 : Fase == 2 ? 36 : 26;
                if (Servidor && t > espera / R)
                {
                    NPC.localAI[2] = 0;
                    Mudar(Fase switch
                    {
                        1 => Sortear(Rajada, Rasante, Mergulho, Fendas, ChuvaEstelar, Rasante),
                        2 => Sortear(Rajada, Rasante, Mergulho, Fendas, Espiral, Travessia),
                        _ => Sortear(Buraco, Espiral, Rasante, Travessia, ChuvaEstelar, Fendas),
                    });
                }
                break;
            }
            case Rajada:
            {
                // leques de penas em sequência; da fase 2 em diante, um segundo leque defasado fecha as brechas
                Pairando(alvo, 300f, 5f, 200f);
                int tiros = Fase == 1 ? 3 : 4;
                // sincronizado com o desenho: o leque sai no quadro em que o clarão do peito estoura (a animação repete a cada 34 ticks)
                if (t % RitmoRajada == QuadroRajada && t / RitmoRajada < tiros)
                {
                    int k = t / RitmoRajada;
                    Vfx.Estouro(Peito, CorTema, 120f, 14);
                    Tocar("golpe1", 0.9f, Main.rand.NextFloat(-0.1f, 0.3f));
                    int n = Fase == 1 ? 9 : 11;
                    Leque(Peito, alvo.Center + alvo.velocity * 8f, n, MathHelper.ToRadians(96), (10f + k) * R, 30, k % 2 == 0 ? 241 : 249, Pena, 1.5f);
                    if (Fase >= 2)
                        Leque(Peito, alvo.Center, n - 1, MathHelper.ToRadians(86), 7f * R, 28, 250, Pena | ProjChefe.Acelera, 1.3f);
                }
                if (t > tiros * RitmoRajada + 6) Mudar(Pairar);
                break;
            }
            case Mergulho:
            {
                // Muda: passa de um lado ao outro rente por cima do jogador soltando penas que caem e se cravam no chão.
                // Depois das passadas as penas tremem e disparam para cima, uma atrás da outra, varrendo de um lado ao outro.
                int passes = Fase == 1 ? 2 : 3;
                int prep = 20, dur = (int)(62 / R), ciclo = prep + dur;
                int fimPasses = ciclo * passes;
                uint agora = Main.GameUpdateCount;
                if (t < fimPasses)
                {
                    int n = t / ciclo, tt = t % ciclo;
                    if (t == 0) { NPC.localAI[1] = NPC.Center.X > alvo.Center.X ? 1 : -1; cravadas.Clear(); }
                    if (tt == 0) { NPC.localAI[0] = alvo.Center.X; NPC.ai[2] = alvo.Center.Y; NPC.netUpdate = true; }
                    int lado = (n % 2 == 0 ? 1 : -1) * (NPC.localAI[1] >= 0 ? 1 : -1);
                    float yPasse = NPC.ai[2] - 330f;
                    Vector2 ini = new(NPC.localAI[0] + lado * 820f, yPasse), fim = new(NPC.localAI[0] - lado * 820f, yPasse);
                    if (tt < prep)
                    {
                        Voar(ini, 30f, 0.25f);
                        NPC.spriteDirection = lado > 0 ? 1 : -1;
                        if (tt == prep - 1) Tocar("golpe2", 1f, 0.1f);
                    }
                    else
                    {
                        float u = Math.Min(1f, (tt - prep + 1) / (float)dur);
                        NPC.velocity = (Vector2.Lerp(ini, fim, u) - NPC.Center) * 0.9f;
                        NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
                        if (tt % 5 == 0 && cravadas.Count < 60)
                        {
                            // cai reta e rápida; a pena fica cravada onde bate no chão
                            Vector2 de = NPC.Center + new Vector2(t * 37 % 60 - 30f, 20f);   // sem sorteio: o cliente e o servidor cravam no mesmo lugar
                            float chao = UtilV2.Chao(de, 45);
                            if (chao > de.Y + 24f)
                            {
                                Atirar(de, new Vector2(0f, 14f * R), 28, 250, PenaQueda, 1.3f);
                                cravadas.Add(new Cravada { Pos = new Vector2(de.X, chao), Pousa = agora + (uint)((chao - de.Y) / (14f * R)), Solta = uint.MaxValue });
                            }
                        }
                    }
                }
                else
                {
                    int k = t - fimPasses;
                    Pairando(alvo, 380f, 7f, 320f);
                    if (k == 0)
                    {
                        // ordem de soltura: começa do lado de onde ele veio e varre até o outro
                        cravadas.Sort((c1, c2) => c1.Pos.X.CompareTo(c2.Pos.X));
                        if (NPC.localAI[1] < 0) cravadas.Reverse();
                        int passo = Fase == 3 ? 2 : 3;
                        for (int i = 0; i < cravadas.Count; i++)
                        {
                            Cravada c = cravadas[i];
                            c.Solta = agora + (uint)(AvisoMuda + i * passo);
                            cravadas[i] = c;
                        }
                        Tocar("golpe3", 0.9f, 0.3f);
                    }
                    bool falta = false;
                    for (int i = 0; i < cravadas.Count; i++)
                    {
                        Cravada c = cravadas[i];
                        if (c.Solta == agora)
                        {
                            Atirar(c.Pos + new Vector2(0f, -10f), new Vector2(0f, -7f * R), 30, 250, Pena | ProjChefe.Acelera, 1.35f);
                            if (!Main.dedServ)
                                for (int d = 0; d < 5; d++)
                                    Dust.NewDustPerfect(c.Pos, DustID.BlueCrystalShard, new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-5f, -1f)), 0, default, 1.3f).noGravity = true;
                            if (i % 4 == 0) Tocar("golpe1", 0.5f, 0.5f);
                        }
                        if (c.Solta > agora) falta = true;
                    }
                    if (!falta && k > AvisoMuda + 10) { cravadas.Clear(); Mudar(Pairar); }
                    if (k > 300) { cravadas.Clear(); Mudar(Pairar); }
                }
                break;
            }
            case Fendas:
            {
                // fendas em volta do jogador: puxam e cospem lascas de céu
                Pairando(alvo, 360f, 6f, 420f);
                int n = 2 + Fase;
                if (t == 12)
                {
                    Tocar("golpe3", 1f, 0.1f);
                    centroFendas = alvo.Center;
                    giroFendas = Main.rand.NextFloat(MathHelper.TwoPi);
                    for (int i = 0; i < n; i++)
                        Fenda(centroFendas + (giroFendas + MathHelper.TwoPi * i / n).ToRotationVector2() * 340f, 380f, 190, 0.34f + 0.05f * Fase, 2);
                }
                if (t > 12 && (t - 12) % 34 == 30 && t < 190)
                {
                    Tocar("golpe1", 0.7f, 0.4f);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 p = centroFendas + (giroFendas + MathHelper.TwoPi * i / n).ToRotationVector2() * 340f;
                        Leque(p, alvo.Center, 3, 0.5f, 9f * R, 28, 168 + (i + t) % 8, Lasca, 1.4f);
                    }
                }
                if (t > 205) Mudar(Pairar);
                break;
            }
            case ChuvaEstelar:
            {
                // Sombra do abutre: plana devagar de um lado ao outro bem alto em cima do jogador. A sombra dele cai no chão e
                // as penas soltas da asa só caem dentro dela (saem com o mesmo embalo dele, então ficam embaixo da sombra).
                if (t == 0) { NPC.ai[2] = alvo.Center.X > NPC.Center.X ? 1 : -1; NPC.netUpdate = true; }
                if (t == 1) Tocar("golpe4", 1f, 0.2f);
                float queroX = alvo.Center.X + NPC.ai[2] * 460f;
                Vector2 quer = new(queroX, alvo.Center.Y - 500f);
                float vel = (5.5f + Fase) * R;
                Vector2 dir = (quer - NPC.Center).SafeNormalize(Vector2.UnitX);
                NPC.velocity = Vector2.Lerp(NPC.velocity, new Vector2(dir.X * vel, dir.Y * vel * 0.7f), 0.05f);
                if (Math.Abs(NPC.Center.X - queroX) < 70f) { NPC.ai[2] = -NPC.ai[2]; NPC.netUpdate = true; }
                NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
                sombraX = NPC.Center.X;
                sombraY = UtilV2.Chao(new Vector2(NPC.Center.X, alvo.Center.Y - 40f), 40);
                int ritmo = Fase == 1 ? 3 : 2;
                if (t >= 24 && t < 174 && t % ritmo == 0)
                {
                    float meia = LarguraSombra * 0.5f - 20f;
                    Vector2 de = new(NPC.Center.X + Main.rand.NextFloat(-meia, meia), NPC.Center.Y + Main.rand.NextFloat(-20f, 30f));
                    Atirar(de, new Vector2(NPC.velocity.X, 11f * R), 28, Main.rand.NextBool() ? 241 : 250, Pena, 1.3f);
                }
                if (t % 40 == 0) { NPC.velocity.Y -= 2f; Tocar("golpe1", 0.3f, 0.6f); }
                if (t > 196) Mudar(Pairar);
                break;
            }
            case Espiral:
            {
                // espiral de penas que gira (não puxa mais: só as penas e os leques do bico)
                NPC.velocity *= 0.9f;
                Olhar(alvo.Center);
                int bracos = Fase == 2 ? 3 : 4;
                if (t == 1) Tocar("golpe3", 1.1f, -0.1f);
                if (t >= 20 && t < 190 && t % 4 == 0)
                {
                    float ang = t * 0.085f * (NPC.whoAmI % 2 == 0 ? 1f : -1f);
                    for (int i = 0; i < bracos; i++)
                        Atirar(Peito, (ang + MathHelper.TwoPi * i / bracos).ToRotationVector2() * 7.5f * R, 28, i % 2 == 0 ? 242 : 252, Pena, 1.4f);
                }
                if (t >= 40 && t % 50 == 0 && t < 190)
                    Leque(Bico, alvo.Center, 5, 0.6f, 11f * R, 30, 249, Pena, 1.5f);
                if (t > 205) Mudar(Pairar);
                break;
            }
            case Travessia:
            {
                // some numa fenda e sai por outra do lado oposto do jogador, cortando em arco
                int ciclo = 44;
                int tt = t % ciclo;
                int vezes = Fase == 2 ? 2 : 3;
                NPC.velocity *= 0.85f;
                if (tt == 1)
                {
                    Tocar("golpe2", 0.9f, 0.3f);
                    Fenda(NPC.Center, 200f, 50, 0.1f, 6);
                    if (Servidor)
                    {
                        Vector2 lado = (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitX).RotatedByRandom(0.9f);
                        NPC.localAI[0] = alvo.Center.X + lado.X * 380f;
                        NPC.localAI[1] = alvo.Center.Y + lado.Y * 380f;
                        Fenda(new Vector2(NPC.localAI[0], NPC.localAI[1]), 260f, 60, 0.2f, 6);
                    }
                }
                if (tt < 20) NPC.alpha = Math.Min(255, NPC.alpha + 16);
                if (tt == 20 && Servidor)
                {
                    NPC.Center = new Vector2(NPC.localAI[0], NPC.localAI[1]);
                    NPC.netUpdate = true;
                    Corte(NPC.Center, NPC.width * 0.5f + 300f, (alvo.Center - NPC.Center).ToRotation(), 2, tt % 2 == 0 ? 1 : -1, NPC.whoAmI, 42);
                    Anel(NPC.Center, 14, 8f * R, 28, 241, Pena, Main.rand.NextFloat(), 1.4f);
                }
                if (tt >= 20)
                {
                    NPC.alpha = Math.Max(0, NPC.alpha - 30);
                    Olhar(alvo.Center);
                    if (tt == 21) { Tocar("golpe1", 1f, -0.2f); Tremor(6f); }
                }
                if (t >= ciclo * vezes - 1) { NPC.alpha = 0; Mudar(Pairar); }
                break;
            }
            case Rasante:
            {
                // rasante de abutre: sobe de um lado e desce em U passando pelo jogador, sobe do outro lado e repete.
                // No fundo da curva solta um leque de penas e, da fase 2 em diante, uma fenda que puxa.
                int dur = (int)(56 / R), prep = 22, ciclo = prep + dur;
                int tt = t % ciclo, n = t / ciclo;
                int vezes = Fase == 1 ? 2 : Fase == 2 ? 3 : 4;
                int lado = (n % 2 == 0 ? 1 : -1) * (NPC.localAI[1] >= 0 ? 1 : -1);
                if (t == 0 || tt == 0)
                {
                    if (t == 0) NPC.localAI[1] = NPC.Center.X > alvo.Center.X ? 1 : -1;
                    NPC.localAI[0] = alvo.Center.X; NPC.ai[2] = alvo.Center.Y; NPC.netUpdate = true;
                }
                Vector2 ref0 = new(NPC.localAI[0], NPC.ai[2]);
                float largura = 760f, alto = 440f;
                Vector2 Curva(float u) => ref0 + new Vector2(lado * largura * (1f - 2f * u), -alto + alto * 1.08f * (float)Math.Sin(MathHelper.Pi * u));
                if (tt < prep)
                {
                    Voar(Curva(0f), 30f, 0.22f);
                    NPC.spriteDirection = lado > 0 ? 1 : -1;
                    if (tt == 6 && !Main.dedServ)
                        for (int k = 0; k <= 24; k++) Vfx.Soltar(Vfx.PGlow, Curva(k / 24f), Vector2.Zero, CorTema * 0.6f, 40f, 26);
                    if (tt == prep - 1) Tocar("golpe2", 1.1f, -0.1f);
                }
                else
                {
                    float u = (tt - prep) / (float)dur;
                    Vector2 alvoPos = Curva(Math.Min(1f, u + 1f / dur));
                    NPC.velocity = (alvoPos - NPC.Center) * 0.9f;
                    NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
                    if (tt % 4 == 0) Atirar(NPC.Center, new Vector2(0f, -3f), 26, 250, Pena | ProjChefe.Acelera, 1.2f);
                    if (tt == prep + dur / 2)
                    {
                        Tremor(8f);
                        Vfx.Estouro(Peito, CorTema, 160f, 18);
                        Leque(Peito, alvo.Center, Fase == 1 ? 7 : 9, 1.6f, 9f * R, 30, 241, Pena, 1.4f);
                        Leque(Peito, NPC.Center + new Vector2(0, -100f), 5, 2.4f, 7f * R, 28, 249, Pena | ProjChefe.Gravidade, 1.3f);
                        if (Fase >= 2) Fenda(NPC.Center + new Vector2(0f, 120f), 300f, 70, 0.28f, 2);
                    }
                }
                if (t >= ciclo * vezes) Mudar(Pairar);
                break;
            }
            case Buraco:
            {
                // Costura rompida: duas fendas ligadas por um fio, uma entre ele e o jogador e outra atrás do jogador.
                // O que entra numa sai pela outra virado como se as duas fossem a mesma porta: as penas que ele joga na
                // fenda da frente voltam pelas costas do jogador, e o tiro do jogador que entra na fenda de trás sai
                // pela da frente indo nele. As fendas mudam de lugar de tempos em tempos.
                Pairando(alvo, 300f, 4.5f, 240f);
                if (t == 1) { Tocar("golpe4", 1.3f, -0.4f); Tremor(10f); }
                if (t >= 20 && t < 290 && (t - 20) % 120 == 0) AbrirCostura(alvo);
                if (costuraAberta) Costurar();
                if (costuraAberta && t >= 44 && t < 290 && t % 30 == 14)
                {
                    Tocar("golpe1", 0.8f, 0.2f);
                    Leque(Bico, costuraA, 5, 0.32f, 10f * R, 28, 249, Pena, 1.4f);
                }
                if (t >= 60 && t < 290 && t % 66 == 0)
                {
                    int n = Escala.Modo >= 1 ? 16 : 12;
                    float giro = Main.rand.NextFloat(MathHelper.TwoPi);
                    for (int i = 0; i < n; i++)
                    {
                        if (i % (n / 2) == 0) continue;   // duas brechas opostas
                        Vector2 o = (giro + MathHelper.TwoPi * i / n).ToRotationVector2();
                        Atirar(NPC.Center + o * 820f, -o * 5.2f * R, 30, 336 + i % 8, Pena, 1.6f);
                    }
                }
                if (t > 300) { costuraAberta = false; Mudar(Pairar); }
                break;
            }
        }
    }

    void AbrirCostura(Player alvo)
    {
        Vector2 eixo = (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
        // a da frente fica entre os dois, um pouco de lado; a de trás fica atrás do jogador, girada ao acaso
        float vira = (Main.GameUpdateCount / 120 % 2 == 0 ? 1f : -1f) * 0.35f;
        costuraA = Vector2.Lerp(NPC.Center, alvo.Center, 0.45f) + eixo.RotatedBy(MathHelper.PiOver2) * 90f * vira;
        costuraB = alvo.Center + eixo.RotatedBy(vira) * 330f;
        costuraNA = (NPC.Center - costuraA).SafeNormalize(-eixo);
        costuraNB = (alvo.Center - costuraB).SafeNormalize(-eixo);
        costuraAberta = true;
        costuraDesde = Main.GameUpdateCount;
        costuraEspera.Clear();
        Tocar("golpe3", 1f, -0.2f);
        if (!Main.dedServ)
        {
            Vfx.Estouro(costuraA, CorTema, 110f, 10);
            Vfx.Estouro(costuraB, CorTema, 110f, 10);
        }
    }

    // passa de uma fenda para a outra os tiros que encostam nelas. Cada cliente cuida dos próprios tiros;
    // os do chefe são do servidor (ou do jogador, no jogo de um só)
    void Costurar()
    {
        uint agora = Main.GameUpdateCount;
        if (!Main.dedServ && agora % 3 == 0)
        {
            Vfx.Soltar(Vfx.PFaisca, costuraA + Main.rand.NextVector2Circular(30f, 30f), Main.rand.NextVector2Circular(1.5f, 1.5f), CorTema, 14f, 20);
            Vfx.Soltar(Vfx.PFaisca, costuraB + Main.rand.NextVector2Circular(30f, 30f), Main.rand.NextVector2Circular(1.5f, 1.5f), CorTema, 14f, 20);
        }
        if (agora - costuraDesde < 12) return;   // abre antes de engolir
        float giroAB = costuraNB.ToRotation() - (-costuraNA).ToRotation();
        int tipoChefe = ModContent.ProjectileType<ProjChefe>();
        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile p = Main.projectile[i];
            if (!p.active || p.owner != Main.myPlayer) continue;
            if (p.hostile)
            {
                if (p.type != tipoChefe || p.ai[0] % 1000 >= 990) continue;
            }
            else
            {
                if (!p.friendly || p.minion || p.sentry || p.damage <= 0 || p.ownerHitCheck) continue;
                if (p.aiStyle == 7 || p.aiStyle == 19 || p.aiStyle == 99 || Main.projPet[p.type]) continue;
                if (p.owner < Main.maxPlayers && Main.player[p.owner].heldProj == i) continue;
                if (p.type < ProjectileID.Sets.IsAWhip.Length && ProjectileID.Sets.IsAWhip[p.type]) continue;
            }
            int chave = i | (p.type << 10);   // vaga do tiro + tipo (o Projectile daqui não tem identity)
            if (costuraEspera.TryGetValue(chave, out uint ate) && agora < ate) continue;
            bool emA = Vector2.Distance(p.Center, costuraA) < RaioCostura, emB = !emA && Vector2.Distance(p.Center, costuraB) < RaioCostura;
            if (!emA && !emB) continue;
            Vector2 de = emA ? costuraA : costuraB, para = emA ? costuraB : costuraA;
            float giro = emA ? giroAB : -giroAB;
            Vector2 desvio = (p.Center - de).RotatedBy(giro) * 0.4f;
            p.velocity = p.velocity.RotatedBy(giro);
            p.Center = para + desvio + p.velocity.SafeNormalize(Vector2.Zero) * 10f;
            p.oldPosition = p.position;
            p.netUpdate = true;
            costuraEspera[chave] = agora + 30;
            if (!Main.dedServ)
            {
                Vfx.Soltar(Vfx.PAnelFino, de, Vector2.Zero, CorTema, 50f, 14, 2f);
                Vfx.Soltar(Vfx.PAnelFino, para, Vector2.Zero, CorTema, 50f, 14, 2f);
            }
        }
        if (costuraEspera.Count > 300) costuraEspera.Clear();
    }

    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        uint agora = Main.GameUpdateCount;
        int t = (int)Timer;
        // Sombra do abutre: mancha escura no chão, embaixo dele
        if (Estado == ChuvaEstelar)
        {
            float vida = Math.Min(1f, t / 20f) * Math.Min(1f, Math.Max(0f, 196 - t) / 20f);
            if (vida > 0f)
            {
                float meia = LarguraSombra * 0.5f;
                for (int j = -3; j <= 3; j++)
                {
                    float f = (float)Math.Sqrt(1f - (j / 4f) * (j / 4f));
                    float y = sombraY - 6f + j * 3.5f;
                    ArteChefe.Linha(new Vector2(sombraX - meia * f, y), new Vector2(sombraX + meia * f, y), Color.Black * (0.32f * vida), 4f);
                }
                // a borda da sombra brilha de leve para dar para ler em fundo escuro
                ArteChefe.Linha(new Vector2(sombraX - meia, sombraY - 6f), new Vector2(sombraX - meia + 14f, sombraY - 6f), CorTema * (0.5f * vida), 2f);
                ArteChefe.Linha(new Vector2(sombraX + meia - 14f, sombraY - 6f), new Vector2(sombraX + meia, sombraY - 6f), CorTema * (0.5f * vida), 2f);
            }
        }
        // Muda: penas cravadas no chão, de ponta para cima; tremem e brilham antes de disparar
        if (cravadas.Count > 0)
        {
            Texture2D pena = ArteChefe.P(250);
            Vector2 origem = new(pena.Width * 0.5f, pena.Height * 0.5f);
            foreach (var c in cravadas)
            {
                if (agora < c.Pousa || agora >= c.Solta) continue;
                float aviso = c.Solta == uint.MaxValue ? 0f : MathHelper.Clamp(1f - (c.Solta - agora) / (float)AvisoMuda, 0f, 1f);
                Vector2 pos = c.Pos + new Vector2(aviso > 0f ? Main.rand.NextFloat(-2f, 2f) * aviso : 0f, -pena.Width * 0.3f);
                if (aviso > 0f) Vfx.Glow(pos, CorTema, 30f + 20f * aviso, 0.3f + 0.4f * aviso);
                spriteBatch.Draw(pena, pos - screenPos, null, Color.Lerp(Lighting.GetColor((int)(c.Pos.X / 16f), (int)(c.Pos.Y / 16f) - 1), Color.White, 0.4f + 0.6f * aviso),
                    -MathHelper.PiOver2 - MathHelper.PiOver4 * 0.2f, origem, 1.1f, SpriteEffects.None, 0f);
            }
        }
        // Costura rompida: as duas fendas e o fio que liga uma à outra
        if (costuraAberta && Estado == Buraco)
        {
            float abre = Math.Min(1f, (agora - costuraDesde) / 12f);
            DesenharFenda(costuraA, costuraNA, abre);
            DesenharFenda(costuraB, costuraNB, abre);
            Vector2 d = costuraB - costuraA;
            Vector2 lado = d.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
            int partes = Math.Max(6, (int)(d.Length() / 40f));
            Vector2 antes = costuraA;
            for (int k = 1; k <= partes; k++)
            {
                float u = k / (float)partes;
                Vector2 q = costuraA + d * u + lado * (float)Math.Sin(u * 9f + agora * 0.12f) * 10f * (float)Math.Sin(u * MathHelper.Pi);
                ArteChefe.Linha(antes, q, CorTema * (0.28f * abre), 2f);
                antes = q;
            }
        }
    }

    // um rasgo no céu: comprido de lado (de frente para quem entra), com o miolo escuro e a borda brilhante
    void DesenharFenda(Vector2 c, Vector2 normal, float abre)
    {
        Vector2 ao = normal.RotatedBy(MathHelper.PiOver2);
        float meia = 62f * abre;
        float pulso = 1f + 0.12f * (float)Math.Sin(Main.GameUpdateCount * 0.2f);
        Vfx.Glow(c, CorTema, 90f * abre * pulso, 0.5f);
        ArteChefe.Linha(c - ao * meia * 1.1f, c + ao * meia * 1.1f, CorTema * 0.55f, 18f * abre * pulso);
        ArteChefe.Linha(c - ao * meia, c + ao * meia, new Color(10, 12, 30) * 0.95f, 11f * abre);
        ArteChefe.Linha(c - ao * meia * 0.6f, c + ao * meia * 0.6f, Color.White * 0.5f, 2f * abre);
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaArauto>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Arauto(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(ArautoDaCicatriz));
}

// Pena viva: lasca de céu que gira em volta do Arauto e dispara no jogador de tempos em tempos.
public class PenaViva : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/ArautoDaCicatriz/ArautoDaCicatrizLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<ArautoDaCicatriz>();
    protected override int Poeira => DustID.BlueCrystalShard;
    protected override float EscalaArte => Porte.Lacaio(ArautoDaCicatriz.Esc);

    public override void SetDefaults()
    {
        NPC.width = 44; NPC.height = 44;
        NPC.lifeMax = 1800; NPC.damage = 70; NPC.defense = 20;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.3f;
        NPC.HitSound = SoundID.NPCHit5; NPC.DeathSound = SoundID.Item27;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC chefe = Chefe;
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        float ang = NPC.ai[2] * 0.03f + NPC.ai[1] * 1.3f;
        Vector2 quer = chefe.Center + ang.ToRotationVector2() * (230f + 40f * (float)Math.Sin(NPC.ai[2] * 0.05f));
        NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.12f, 0.2f);
        NPC.rotation = (p.Center - NPC.Center).ToRotation();
        NPC.spriteDirection = -1;
        Lighting.AddLight(NPC.Center, 0.3f, 0.6f, 1f);
        if (NPC.ai[2] % 110 == 60 + (int)NPC.ai[1] * 12 % 50)
        {
            Atacando = true;
            quadroAtaque = 0;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * 10f * Escala.Ritmo,
                    ModContent.ProjectileType<ProjChefe>(), Escala.Proj(26), 0f, Main.myPlayer, 251, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.3f);
        }
    }
}
