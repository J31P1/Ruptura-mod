using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaFerreiroCego;

namespace Ruptura.Content.NPCs.Chefes.FerreiroCego;

// O Ferreiro Cego (chefe 8): na Forja Sem Sol, depois dos três mecânicos. Gigante cego que mira no barulho: os golpes vão para
// o último lugar onde o jogador fez som (atacou, correu, pulou alto ou levou dano). Parado e quieto, ele demora a achar você.
// Forja armas no meio da luta e as usa: fase 1 o martelo e lâminas em brasa, fase 2 a espada de fogo, fase 3 a bigorna
// presa numa corrente e a chuva de metal derretido. Investidas que batem na parede deixam ele tonto.
// Arsenal (0.7.5): no começo de cada fase ele forja duas armas do jogo base, sorteadas entre vinte sem repetir, que voam em
// brasa como o Martelo Amaldiçoado e caçam o jogador cada uma com seu golpe e seu debuff (ver ArsenalFerreiro.cs).
[AutoloadBossHead]
public class FerreiroCego : ChefeBase
{
    const int Andar = 0, Martelada = 1, Forjar = 2, Faiscas = 3, Golpe = 4, Rio = 5, Investida = 6, Atordoado = 7, Bigorna = 8, ChuvaMetal = 9;
    public const float Esc = Porte.Ferreiro;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaFerreiroCego.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.66f, 0.33f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 60000;
    protected override int DanoBase => 92;
    protected override int DefesaBase => 42;
    protected override string NomeTrilha => "chefe08_ferreiro";
    protected override int MusicaReserva => MusicID.Boss2;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/FerreiroCego/FerreiroCego_Fundo";
    public override Color CorTema => new(255, 150, 60);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraMecanico>();
    protected override int PoeiraTema => DustID.Torch;
    protected override bool VoaSempre => false;
    protected override float EscalaArte => Esc;

    // o ferro em brasa na tenaz (fase 1), a lâmina acesa (fase 2) e o peito em chamas (fase 3): de onde saltam as faíscas
    Vector2 BrasaViva => Fase == 1 ? Ponto(13, 28) : Fase == 2 ? Ponto(45, 27) : Ponto(0, -5);
    protected override Vector2[] PontosDeAtaque => new[] { BrasaViva };

    protected override float Rastro => Estado == Investida ? 0.6f : 0f;
    protected override float EscalaTiro => Porte.Tiro(Esc);
    protected override float NucleoContato => 0.5f;
    protected override bool PisaNoAr => true;
    protected override bool GolpeDeCorpo => Estado == Investida && Timer >= 20 || Estado == Martelada && Timer > 14;
    protected override Vector2 Desvio
    {
        get
        {
            var (a, dy) = Fase == 1 ? (CaixaA1, CaixaDy1) : Fase == 2 ? (CaixaA2, CaixaDy2) : (CaixaA3, CaixaDy3);
            return new Vector2(0f, NPC.height / 2f - (dy + a / 2f) * Esc + Balanco);
        }
    }

    // passos pesados: sobe e desce, balança o corpo e cada pisada solta faísca e poeira
    float passo, Balanco;
    void Passos()
    {
        float v = Math.Abs(NPC.velocity.X);
        bool corre = Estado == Investida && Timer >= 20;
        if (!NoPiso || v < 0.5f) { Balanco *= 0.8f; NPC.rotation *= 0.8f; return; }
        float antes = (float)Math.Sin(passo);
        passo += v * (corre ? 0.03f : 0.06f);
        float s = (float)Math.Sin(passo);
        // as pernas agora andam de verdade nos quadros: o corpo só sobe e desce um pouco e inclina na corrida
        Balanco = -Math.Abs(s) * (corre ? 4f : 1.5f);
        float inclina = corre ? NPC.localAI[0] * 0.12f : Math.Sign(NPC.velocity.X) * 0.02f;
        NPC.rotation = MathHelper.Lerp(NPC.rotation, inclina, 0.25f);
        if (Math.Sign(antes) != Math.Sign(s))
        {
            Tremor(corre ? 4f : 2f);
            Tocar("golpe1", 0.3f, -0.8f);
            if (!Main.dedServ)
                for (int i = 0; i < 6; i++)
                    Dust.NewDustPerfect(NPC.Bottom + new Vector2(Main.rand.NextFloat(-NPC.width * 0.4f, NPC.width * 0.4f), -4f), i % 2 == 0 ? DustID.Smoke : DustID.Torch,
                        new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-2.5f, -0.5f)), 100, default, 1.4f).noGravity = i % 2 == 1;
        }
    }

    // achata ao preparar o salto, estica no ar e achata em cada pancada (o impacto define a força)
    int impacto; float forcaImpacto;
    void Impacto(float f) { impacto = 10; forcaImpacto = f; }
    protected override Vector2 Esticar
    {
        get
        {
            int t = (int)Timer;
            if (impacto > 0) { float k = impacto / 10f * forcaImpacto; return new Vector2(1f + 0.8f * k, 1f - k); }
            if (Estado == Martelada)
            {
                if (t < 14) { float k = t / 14f; return new Vector2(1f + 0.12f * k, 1f - 0.16f * k); }
                if (!NoPiso) return new Vector2(0.88f, 1.14f);
            }
            if (Estado == Investida && t < 20) { float k = t / 20f; return new Vector2(1f + 0.08f * k, 1f - 0.1f * k); }
            if (Estado == Atordoado) { float w = (float)Math.Sin(t * 0.3f) * 0.05f; return new Vector2(1f + w, 1f - w); }
            // respiração parado
            float r = (float)Math.Sin(Main.GameUpdateCount * 0.06f) * 0.02f;
            return new Vector2(1f - r * 0.5f, 1f + r);
        }
    }
    float R => Escala.Ritmo;
    int Face => NPC.spriteDirection == -1 ? 1 : -1;

    // onde ele ouviu o jogador pela última vez
    public Vector2 Escuta;
    int semOuvir;

    public override void SetDefaults()
    {
        base.SetDefaults();
        Caixa(1);
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath14;
        NPC.value = Item.buyPrice(gold: 20);
    }

    void Caixa(int fase)
    {
        Vector2 pe = NPC.Bottom;
        float l = fase == 1 ? CaixaL1 : fase == 2 ? CaixaL2 : CaixaL3;
        float a = fase == 1 ? CaixaA1 : fase == 2 ? CaixaA2 : CaixaA3;
        NPC.width = (int)(Math.Min(l, 130f) * 0.6f * Esc);
        NPC.height = (int)(a * 0.78f * Esc);
        if (pe != Vector2.Zero) NPC.Bottom = pe;
    }

    // na fase 1 ele também usa os golpes da fase 2 (pedido do jogador): a guarda de fase só vale da fase 2 em diante
    protected override bool GuardaFase => Fase > 1;

    // caminhada feita no código (tools/pernas_ferreiro.py): as pernas da própria arte, recortadas e animadas
    static readonly Anim F1Passo = new(138, 6), F2Passo = new(144, 6), F3Passo = new(150, 6);
    // na fase 2 a "parada" da folha é um golpe de espada inteiro: parado ele segura só os primeiros quadros
    static readonly Anim F2Parado = new(52, 3);
    // três quadros por pisada: o ritmo dos quadros acompanha o das pisadas (ver Passos)
    int TicksPasso => (int)MathHelper.Clamp((float)Math.Round(17.5f / Math.Max(0.6f, Math.Abs(NPC.velocity.X))), 2, 8);

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : Fase == 2 ? F2Idle : F3Idle;
        bool anda = Math.Abs(NPC.velocity.X) > 0.6f;
        Anim golpe = Fase == 1 ? F1Martelada : Fase == 2 ? F2Golpe : F3Bigorna;
        Anim passo_ = Fase == 1 ? F1Passo : Fase == 2 ? F2Passo : F3Passo;
        return (int)Estado switch
        {
            Martelada or Faiscas => Fase == 1 ? ((int)NPC.localAI[1] % 2 == 0 ? (F1Martelada, 4, false) : (F2Golpe, 3, false)) : (golpe, 4, false),
            Forjar => (golpe, 4, true),
            Golpe => (Fase <= 2 ? F2Golpe : F3Bigorna, 2, true),
            Rio => (Fase == 1 ? F2Golpe : golpe, 4, false),
            Investida => Timer >= 20 ? (passo_, 2, true) : (idle, 4, true),
            Atordoado => (idle, 12, true),
            Bigorna => (F3Bigorna, 4, true),
            ChuvaMetal => (F3Bigorna, 5, false),
            _ => anda && NoPiso ? (passo_, TicksPasso, true) : (Fase == 2 ? F2Parado : idle, 7, true),
        };
    }

    // armas já forjadas nesta luta (uma por bit) e se o arsenal da fase 1 já saiu
    ulong armasUsadas;
    bool arsenalPronto;

    // forja duas armas sorteadas do arsenal, sem repetir as que já saíram nesta luta; elas nascem na bigorna
    void ForjarArsenal()
    {
        if (!Servidor) return;
        int total = ArsenalFerreiro.Armas.Length;
        for (int k = 0; k < 2; k++)
        {
            var livres = new System.Collections.Generic.List<int>();
            for (int i = 0; i < total; i++)
                if ((armasUsadas & (1UL << i)) == 0) livres.Add(i);
            if (livres.Count == 0)
            {
                armasUsadas = 0;
                for (int i = 0; i < total; i++) livres.Add(i);
            }
            int s = livres[Main.rand.Next(livres.Count)];
            armasUsadas |= 1UL << s;
            int id = Chamar(ModContent.NPCType<ArmaForjada>(), 6, s, 0f, -1f);
            if (id >= 0 && id < Main.maxNPCs)
            {
                Main.npc[id].Center = NPC.Center + new Vector2(Face * (40f + k * 50f), -30f) * Esc;
                Main.npc[id].netUpdate = true;
            }
        }
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(14f);
        ForjarArsenal();
        Caixa(nova);
        if (nova == 3) NPC.defense = DefesaBase - 10;
        for (int k = 0; k < 2; k++) Chamar(ModContent.NPCType<EscoriaViva>(), 4, Main.rand.NextFloat(-1f, 1f));
    }

    protected override void AoTransicionar(int t)
    {
        PisoVirtual(Alvo);
        NPC.velocity.X *= 0.9f;
        if (t == 1) Tocar("golpe4", 1.2f, -0.3f);
        if (t == 20 || t == 40)
        {
            // martela a arma nova na bigorna: fagulhas para todo lado
            Tocar("golpe1", 1f, 0.2f);
            Tremor(8f);
            for (int i = 0; i < 8; i++)
                Atirar(NPC.Center + new Vector2(Face * 38f, 15f) * Esc, new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-11f, -6f)), 24,
                    185 + i % 7, ProjChefe.Gravidade | ProjChefe.Metal | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.2f);
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Torch, 0, -3f, 0, default, 1.8f).noGravity = true;
    }

    protected override void AoMorrerAnim(int t)
    {
        PisoVirtual(Alvo);
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, Main.rand.NextBool() ? DustID.Smoke : DustID.Torch,
                Main.rand.NextFloat(-4, 4), Main.rand.NextFloat(-5, 1), 100, default, 2f).noGravity = true;
        if (t % 25 == 0) Tocar("golpe2", 0.7f, -0.5f + t / 200f);
        if (t == DuracaoMorte - 10) { Tremor(22f); Explosao(NPC.Center, 120f * Esc, 0); }
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Estado == Atordoado) modifiers.FinalDamage *= 1.35f;
    }

    // gigante: pisa no chão imaginário do ChefeBase em vez de colidir com os blocos
    void Chao() => PisoVirtual(Alvo);

    // parede de verdade na frente dele, na altura do peito (ele atravessa blocos, então a batida é checada à mão)
    bool Parede(float lado)
    {
        float x = lado > 0 ? NPC.Right.X : NPC.Left.X - 32f;
        return Collision.SolidCollision(new Vector2(x, NPC.Bottom.Y - NPC.height * 0.6f), 32, (int)(NPC.height * 0.35f));
    }

    // ouvido: barulho do jogador puxa a mira na hora; em silêncio, ele vai farejando devagar
    void Ouvir(Player p)
    {
        if (Escuta == Vector2.Zero) Escuta = p.Center;
        bool som = p.itemAnimation > 0 || p.velocity.Length() > 6.5f || p.velocity.Y < -5f || p.immuneTime > 0;
        if (som)
        {
            Escuta = Vector2.Lerp(Escuta, p.Center, 0.6f);
            semOuvir = 0;
        }
        else
        {
            semOuvir++;
            Escuta = Vector2.Lerp(Escuta, p.Center, semOuvir > 120 ? 0.03f : 0.004f);
        }
        if (!Main.dedServ && som && Main.GameUpdateCount % 20 == 0)
        {
            for (int i = 0; i < 16; i++)
            {
                Vector2 o = (MathHelper.TwoPi * i / 16f).ToRotationVector2();
                Dust d = Dust.NewDustPerfect(Escuta + o * 40f, DustID.Torch, o * 2.5f, 0, default, 1.1f);
                d.noGravity = true;
            }
        }
    }

    static readonly int Lamina = ProjChefe.Gravidade | ProjChefe.Gira | ProjChefe.Queima | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(4);
    static readonly int Gota = ProjChefe.Gravidade | ProjChefe.Metal | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);
    static readonly int Fogo = ProjChefe.Queima | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);

    void Coluna(float x, float yRef, float altura, int aviso)
    {
        if (!Servidor) return;
        float y = UtilV2.Chao(new Vector2(x, yRef - 60f), 60);
        Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(x, y), Vector2.Zero, ModContent.ProjectileType<ProjColuna>(),
            Escala.Proj(30), 0f, Main.myPlayer, altura, aviso, 4);
    }

    // arremesso em arco até um ponto (gravidade do ProjChefe: 0.22 por tick)
    Vector2 Arco(Vector2 de, Vector2 para, float tempo)
    {
        Vector2 d = para - de;
        return new Vector2(d.X / tempo, d.Y / tempo - 0.5f * 0.22f * tempo);
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        if (!arsenalPronto)
        {
            arsenalPronto = true;
            if (Fase == 1) ForjarArsenal();
        }
        Ouvir(alvo);
        int dir = Escuta.X > NPC.Center.X ? 1 : -1;
        bool noChao = NoPiso;
        float dist = Vector2.Distance(alvo.Center, NPC.Center);
        Lighting.AddLight(NPC.Center, 1f, 0.6f, 0.25f);
        if (impacto > 0) impacto--;
        Passos();
        if (Estado == Atordoado) NPC.rotation = (float)Math.Sin(t * 0.15f) * 0.08f;
        else if (Estado == Martelada && !NoPiso && t > 14) NPC.rotation = MathHelper.Clamp(NPC.velocity.X * 0.02f, -0.3f, 0.3f);

        if (Servidor && Estado == Andar && t > 40 && dist > 1700f)
        {
            NPC.localAI[2] = 9;
            Mudar(Martelada, 6);
            return;
        }

        switch ((int)Estado)
        {
            case Andar:
            {
                Chao();
                float vel = (Fase == 1 ? 3.2f : Fase == 2 ? 4f : 4.8f) * R;
                if (Math.Abs(Escuta.X - NPC.Center.X) < NPC.width * 0.3f) vel *= 0.25f;
                NPC.direction = dir;
                NPC.spriteDirection = -dir;
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * vel, 0.06f);
                int espera = Fase == 1 ? 75 : Fase == 2 ? 58 : 44;
                if (Servidor && noChao && t > espera / R)
                {
                    bool longe = Math.Abs(Escuta.X - NPC.Center.X) > 650f;
                    int g = Fase switch
                    {
                        1 => longe ? Sortear(Martelada, Investida, Rio) : Sortear(Martelada, Forjar, Faiscas, Golpe),
                        2 => longe ? Sortear(Investida, Rio, Martelada) : Sortear(Golpe, Forjar, Rio, Investida),
                        _ => longe ? Sortear(Investida, Rio, ChuvaMetal) : Sortear(Bigorna, ChuvaMetal, Golpe, Rio),
                    };
                    NPC.localAI[2] = 0;
                    Mudar(g);
                }
                break;
            }
            case Martelada:
            {
                if (t == 1) NPC.localAI[1]++;   // alterna o desenho do golpe entre a martelada e o golpe da fase 2
                // salta até onde ouviu e esmaga: colunas de metal derretido correm pelo chão dos dois lados
                if (t < 14)
                {
                    Chao();
                    NPC.velocity.X *= 0.8f;
                    NPC.spriteDirection = -dir;
                    if (t == 8) Aviso(new Vector2(Escuta.X, UtilV2.Chao(Escuta - new Vector2(0, 40f))), 300f, -MathHelper.PiOver2, 4);
                }
                else if (t == 14)
                {
                    float dx = Escuta.X - NPC.Center.X;
                    NPC.velocity = new Vector2(MathHelper.Clamp(dx / 40f, -20f, 20f), -15f);
                    Tocar("golpe1", 1f, -0.3f);
                    NPC.netUpdate = true;
                }
                else
                {
                    bool pousou = PisoVirtual(alvo);
                    if (t > 20 && pousou)
                    {
                        NPC.velocity.X = 0f;
                        Tocar("golpe2");
                        Tremor(16f);
                        Impacto(0.26f);
                        if (!Main.dedServ)
                            for (int i = 0; i < 30; i++)
                                Dust.NewDustPerfect(NPC.Bottom + new Vector2(Main.rand.NextFloat(-60f, 60f), -6f), i % 3 == 0 ? DustID.Torch : DustID.Smoke,
                                    new Vector2(Main.rand.NextFloat(-7f, 7f), Main.rand.NextFloat(-3.5f, -0.5f)), 90, default, 1.8f);
                        for (int k = 1; k <= 6; k++)
                            for (int s = -1; s <= 1; s += 2)
                                Coluna(NPC.Center.X + s * (NPC.width * 0.35f + k * 95f), NPC.Bottom.Y, 320f, 8 + k * 5);
                        for (int i = 0; i < 8; i++)
                            Atirar(NPC.Bottom - new Vector2(0, 20f), new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-12f, -6f)), 24, 185 + i % 7, Gota, 1.3f);
                        int voltas = NPC.localAI[2] >= 9 ? 1 : Fase == 1 ? 2 : 3;
                        if (NPC.localAI[2] + 1 < voltas && Servidor) { NPC.localAI[2]++; Mudar(Martelada, 6); }
                        else Mudar(Andar);
                    }
                    else if (t > 200) Mudar(Andar);
                }
                break;
            }
            case Forjar:
            {
                // bate na bigorna e cada batida forja lâminas em brasa que voam em arco até onde ele ouviu
                Chao();
                NPC.velocity.X *= 0.8f;
                NPC.spriteDirection = -dir;
                int batidas = Fase == 1 ? 3 : 4;
                if (t % 20 == 14 && t < 14 + 20 * batidas)
                {
                    Tocar("golpe1", 1f, Main.rand.NextFloat(-0.1f, 0.2f));
                    Tremor(5f);
                    Impacto(0.1f);
                    Vector2 de = NPC.Center + new Vector2(Face * 60f, -20f) * Esc;
                    int n = Fase == 1 ? 3 : 5;
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 para = Escuta + new Vector2((i - (n - 1) / 2f) * 95f, 0f);
                        Atirar(de, Arco(de, para, 44f) * R, 26, 128 + (t + i) % 8, Lamina, 1.5f);
                    }
                    if (!Main.dedServ)
                        for (int i = 0; i < 14; i++)
                            Dust.NewDustPerfect(de, DustID.Torch, Main.rand.NextVector2Circular(7f, 7f), 0, default, 1.6f).noGravity = true;
                    if (Fase >= 2 && t == 34) Chamar(ModContent.NPCType<EscoriaViva>(), 4, Main.rand.NextFloat(-1f, 1f));
                }
                if (t > 30 + 20 * batidas) Mudar(Andar);
                break;
            }
            case Faiscas:
            {
                // o martelo bate no chão: gotas de metal quicam pelo chão e fagulhas saem em leque
                Chao();
                NPC.velocity.X *= 0.8f;
                NPC.spriteDirection = -dir;
                if (t == 20 || t == 46)
                {
                    Tocar("golpe3");
                    Tremor(9f);
                    Impacto(0.16f);
                    Vector2 chao = new(NPC.Center.X + Face * 60f, NPC.Bottom.Y - 16f);
                    for (int s = -1; s <= 1; s += 2)
                        for (int k = 0; k < 5; k++)
                            Atirar(chao, new Vector2(s * (4.5f + k * 1.6f), -3f - k * 0.6f), 26, 184 + k, Gota | ProjChefe.Quica, 1.3f);
                    Leque(BrasaViva, Escuta, 7, 1f, 11f * R, 24, 192 + t % 8, Fogo, 1.2f);
                }
                if (t > 72) Mudar(Andar);
                break;
            }
            case Golpe:
            {
                // três cortes da espada em brasa, avançando; o último é enorme e acende o chão
                Chao();
                int ciclo = (int)(30 / R);
                int k = t % ciclo, i = t / ciclo;
                if (k == 1)
                {
                    NPC.spriteDirection = -dir;
                    NPC.localAI[0] = (Escuta - NPC.Center).ToRotation();
                    NPC.velocity.X = dir * 10f;
                    NPC.netUpdate = true;
                }
                else if (k == 8 && i < 3)
                {
                    bool final = i == 2;
                    float raio = final ? 320f : 230f;
                    if (Servidor)
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, new Vector2(i % 2 == 0 ? 1f : -1f, 0f), ModContent.ProjectileType<ProjCorte>(),
                            Escala.Proj(final ? 40 : 34), 0f, Main.myPlayer, raio, NPC.localAI[0], AjudaV3.Pacote(4, NPC.whoAmI));
                    Tocar(final ? "golpe4" : "golpe2", 1f, 0.1f * i);
                    Impacto(final ? 0.18f : 0.08f);
                    Tremor(final ? 12f : 5f);
                    Vector2 ponta = NPC.Center + NPC.localAI[0].ToRotationVector2() * raio;
                    Leque(ponta, Escuta, final ? 5 : 3, 0.6f, 10f * R, 24, 192 + i, Fogo, 1.3f);
                    if (final)
                        for (int c = 1; c <= 7; c++)
                            for (int s = -1; s <= 1; s += 2)
                                Coluna(NPC.Center.X + s * (NPC.width * 0.35f + c * 95f), NPC.Bottom.Y, 340f, 10 + c * 4);
                }
                else if (k > 12) NPC.velocity.X *= 0.8f;
                if (t >= ciclo * 3 + 10) Mudar(Andar);
                break;
            }
            case Rio:
            {
                // um rio de metal derretido brota do chão e corre até onde ele ouviu; na fase 3 vem dos dois lados
                Chao();
                NPC.velocity.X *= 0.85f;
                NPC.spriteDirection = -dir;
                if (t == 10 || (Fase == 3 && t == 50))
                {
                    Tocar("golpe3");
                    Tremor(10f);
                    Impacto(0.14f);
                    float desloc = t == 10 ? 0f : 45f;
                    for (int c = 0; c < 14; c++)
                    {
                        Coluna(NPC.Center.X + dir * (NPC.width * 0.4f + c * 90f + 60f + desloc), Escuta.Y, 340f, 16 + c * 4);
                        if (Fase == 3) Coluna(Escuta.X + dir * (1200f - c * 90f + desloc), Escuta.Y, 340f, 16 + c * 4);
                    }
                }
                if (t > (Fase == 3 ? 130 : 90)) Mudar(Andar);
                break;
            }
            case Investida:
            {
                // corre como um touro até o barulho deixando fogo no chão; se bater na parede, fica tonto
                Chao();
                if (t < 20)
                {
                    NPC.velocity.X *= 0.8f;
                    NPC.spriteDirection = -dir;
                    if (t == 2)
                    {
                        NPC.localAI[0] = dir;
                        Aviso(NPC.Center, 900f, dir > 0 ? 0f : MathHelper.Pi, 4);
                        Tocar("golpe4", 0.9f, 0.2f);
                        NPC.netUpdate = true;
                    }
                }
                else if (t < 80)
                {
                    NPC.velocity.X = NPC.localAI[0] * (18f + Fase * 2.5f) * R;
                    NPC.spriteDirection = NPC.localAI[0] > 0 ? -1 : 1;
                    if (noChao && t % 30 == 25) NPC.velocity.Y = -5f;
                    if (t % 8 == 0) Coluna(NPC.Center.X - NPC.localAI[0] * NPC.width * 0.3f, NPC.Bottom.Y, 160f, 8);
                    if (t > 26 && Parede(NPC.localAI[0]))
                    {
                        Tocar("golpe2", 1.2f, -0.4f);
                        Tremor(18f);
                        Impacto(0.3f);
                        for (int i = 0; i < 10; i++)
                            Atirar(Escuta + new Vector2(Main.rand.NextFloat(-500f, 500f), -600f), new Vector2(0f, 5f), 24, 185 + i % 7, Gota, 1.3f);
                        Mudar(Atordoado);
                        NPC.velocity.X = -NPC.localAI[0] * 4f;
                    }
                }
                else Mudar(Andar);
                break;
            }
            case Atordoado:
            {
                Chao();
                NPC.velocity.X *= 0.88f;
                if (!Main.dedServ && t % 6 == 0)
                    Dust.NewDustPerfect(NPC.Top + new Vector2(Main.rand.NextFloat(-30f, 30f), -10f), DustID.GoldFlame, new Vector2(0, -1.5f), 0, default, 1.5f).noGravity = true;
                if (t > 64) Mudar(Andar);
                break;
            }
            case Bigorna:
            {
                // gira a bigorna presa na corrente e depois a arremessa onde ouviu
                Chao();
                NPC.velocity.X *= 0.9f;
                NPC.spriteDirection = -dir;
                if (t == 1)
                {
                    Tocar("golpe4", 1.1f, -0.2f);
                    if (Servidor)
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjBigorna>(),
                            Escala.Proj(44), 0f, Main.myPlayer, NPC.whoAmI);
                }
                if (t > 170) Mudar(Andar);
                break;
            }
            case ChuvaMetal:
            {
                // bate o martelo no teto da forja: chove metal derretido em volta do barulho
                Chao();
                NPC.velocity.X *= 0.85f;
                NPC.spriteDirection = -dir;
                if (t == 1) { Tocar("golpe1", 1.1f, -0.3f); Tremor(10f); }
                if (t >= 10 && t < 100 && t % 3 == 0)
                    Atirar(Escuta + new Vector2(Main.rand.NextFloat(-700f, 700f), -650f), new Vector2(Main.rand.NextFloat(-1f, 1f), 7f), 28, 185 + t % 7, Gota, 1.4f);
                if (t % 30 == 15 && t < 100)
                {
                    Vector2 de = NPC.Center + new Vector2(Face * 50f, -30f) * Esc;
                    for (int i = -2; i <= 2; i++)
                        Atirar(de, Arco(de, Escuta + new Vector2(i * 110f, 0f), 40f), 26, 128 + (i + 2), Lamina, 1.4f);
                }
                if (t > 116) Mudar(Andar);
                break;
            }
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaFerreiro>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in SaqueCatalogo.Regras(Origem.FerreiroCego, 1.5f)) normal.OnSuccess(r);
        normal.OnSuccess(ItemDropRule.Common(ItemID.HallowedBar, 1, 8, 14));
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(FerreiroCego));
}

// Bigorna na corrente: gira em volta do Ferreiro soltando fagulhas e depois é arremessada até onde ele ouviu o jogador.
// ai[0] = Ferreiro
public class ProjBigorna : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    const int Giro = 110;
    int T => (int)Projectile.localAI[0];
    bool Solta => Projectile.ai[1] >= 1f;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 60;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 300;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    bool Dono(out NPC n)
    {
        n = default;
        int i = (int)Projectile.ai[0];
        if (i < 0 || i >= Main.maxNPCs) return false;
        n = Main.npc[i];
        return n.active && n.type == ModContent.NPCType<FerreiroCego>();
    }

    public override void AI()
    {
        Projectile.localAI[0]++;
        bool temDono = Dono(out NPC n);
        if (!Solta)
        {
            if (!temDono) { Projectile.Kill(); return; }
            float ang = T * 0.13f * (n.spriteDirection == -1 ? 1f : -1f);
            float raio = Math.Min(250f, 60f + T * 6f);
            Projectile.Center = n.Center + ang.ToRotationVector2() * raio;
            Projectile.velocity = Vector2.Zero;
            Projectile.rotation = ang;
            if (Main.netMode != NetmodeID.MultiplayerClient && T % 8 == 0 && T > 20)
            {
                Vector2 tang = (ang + MathHelper.PiOver2 * (n.spriteDirection == -1 ? 1f : -1f)).ToRotationVector2();
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, tang * 9f, ModContent.ProjectileType<ProjChefe>(),
                    Projectile.damage / 2, 0f, Main.myPlayer, 192 + T % 8, ProjChefe.Queima | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.1f);
            }
            if (T >= Giro)
            {
                Vector2 alvo = n.ModNPC is FerreiroCego f && f.Escuta != Vector2.Zero ? f.Escuta : Main.player[n.target].Center;
                Vector2 d = alvo - Projectile.Center;
                const float tempo = 40f;
                Projectile.velocity = new Vector2(d.X / tempo, d.Y / tempo - 0.5f * 0.35f * tempo);
                Projectile.ai[1] = 1f;
                Projectile.netUpdate = true;
                if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item1, Projectile.Center);
            }
        }
        else
        {
            Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + 0.35f, 16f);
            Projectile.rotation += 0.25f;
            Projectile.tileCollide = T > Giro + 10;
        }
        Lighting.AddLight(Projectile.Center, 1f, 0.55f, 0.2f);
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Torch, 0, 0, 0, default, 1.5f).noGravity = true;
    }

    public override bool OnTileCollide(Vector2 oldVelocity) => true;

    public override void OnKill(int timeLeft)
    {
        if (!Solta) return;
        if (!Main.dedServ)
        {
            SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
            float dist = Vector2.Distance(Main.LocalPlayer.Center, Projectile.Center);
            if (dist < 1500f) TremorTela.Somar(16f * (1f - dist / 1500f));
        }
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        var src = Projectile.GetSource_FromThis();
        Projectile.NewProjectile(src, Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ProjExplosao>(), Projectile.damage, 0f, Main.myPlayer, 140f);
        for (int i = 0; i < 10; i++)
            Projectile.NewProjectile(src, Projectile.Center - new Vector2(0, 16), new Vector2(Main.rand.NextFloat(-7f, 7f), Main.rand.NextFloat(-12f, -5f)),
                ModContent.ProjectileType<ProjChefe>(), Projectile.damage / 2, 0f, Main.myPlayer, 185 + i % 7,
                ProjChefe.Gravidade | ProjChefe.Metal | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.3f);
        for (int k = 1; k <= 3; k++)
            for (int s = -1; s <= 1; s += 2)
            {
                float x = Projectile.Center.X + s * k * 90f;
                float y = UtilV2.Chao(new Vector2(x, Projectile.Center.Y - 80f), 40);
                Projectile.NewProjectile(src, new Vector2(x, y), Vector2.Zero, ModContent.ProjectileType<ProjColuna>(), Projectile.damage / 2, 0f, Main.myPlayer,
                    240f, 6 + k * 5, 4);
            }
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        if (!Solta && Dono(out NPC n))
        {
            Vector2 a = n.Center, b = Projectile.Center;
            float l = Vector2.Distance(a, b);
            Vector2 dir = (b - a).SafeNormalize(Vector2.UnitX);
            for (float s = 0; s < l; s += 14f)
                ArteChefe.Linha(a + dir * s, a + dir * Math.Min(l, s + 9f), new Color(120, 110, 100), 5f);
        }
        Main.instance.LoadItem(ItemID.IronAnvil);
        Texture2D t = TextureAssets.Item[ItemID.IronAnvil].Value;
        UtilV2.Brilho(Projectile.Center, 56f, new Color(255, 140, 50) * 0.5f);
        Main.spriteBatch.Draw(t, Projectile.Center - Main.screenPosition, null, new Color(255, 190, 150), Projectile.rotation, t.Size() / 2f, 2.8f, SpriteEffects.None, 0f);
        return false;
    }
}

// Escória viva: bolha de metal derretido que pula atrás do jogador e explode em gotas quando morre.
public class EscoriaViva : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/FerreiroCego/FerreiroCegoLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<FerreiroCego>();
    protected override int Poeira => DustID.Torch;
    protected override float EscalaArte => Porte.Lacaio(FerreiroCego.Esc);

    public override void SetDefaults()
    {
        NPC.width = 50; NPC.height = 46;
        NPC.lifeMax = 1400; NPC.damage = 60; NPC.defense = 24;
        NPC.noGravity = false; NPC.noTileCollide = false; NPC.knockBackResist = 0.2f;
        NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.NPCDeath14;
        NPC.aiStyle = -1;
        NPC.lavaImmune = true;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(true);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        NPC.spriteDirection = p.Center.X > NPC.Center.X ? -1 : 1;
        if (NPC.velocity.Y == 0f)
        {
            NPC.velocity.X *= 0.85f;
            if (NPC.ai[2] % 50 == 0)
            {
                Atacando = true;
                quadroAtaque = 0;
                NPC.velocity = new Vector2(Math.Sign(p.Center.X - NPC.Center.X) * 6f, -8f);
                NPC.netUpdate = true;
            }
        }
        if (Main.netMode != NetmodeID.MultiplayerClient && (NPC.Distance(p.Center) < 60f || NPC.ai[2] > 480))
            NPC.StrikeInstantKill();
        Lighting.AddLight(NPC.Center, 0.8f, 0.4f, 0.1f);
        if (!Main.dedServ && Main.rand.NextBool(5))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Torch, 0, -1f).noGravity = true;
    }

    public override void OnKill()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        var src = NPC.GetSource_FromAI();
        Projectile.NewProjectile(src, NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjExplosao>(), Escala.Proj(30), 0f, Main.myPlayer, 70f);
        for (int i = 0; i < 6; i++)
            Projectile.NewProjectile(src, NPC.Center, new Vector2(Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-9f, -4f)), ModContent.ProjectileType<ProjChefe>(),
                Escala.Proj(22), 0f, Main.myPlayer, 185 + i, ProjChefe.Gravidade | ProjChefe.Metal | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.1f);
    }
}
