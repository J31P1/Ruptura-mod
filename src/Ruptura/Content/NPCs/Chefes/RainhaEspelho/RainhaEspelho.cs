using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaRainhaEspelho;

namespace Ruptura.Content.NPCs.Chefes.RainhaEspelho;

// A Rainha Espelho (chefe 21): no Consagrado, depois da Parede de Carne. Cria reflexos do jogador que lutam do jeito da arma
// que ele está segurando (corpo a corpo investe e corta, à distância atira cacos, magia solta feixes, invocação manda cacos
// que perseguem). Só o reflexo verdadeiro leva dano: é o único que NÃO está espelhado (vira para o mesmo lado que você).
// Os falsos se estilhaçam em cacos quando acertados. Matar o verdadeiro deixa a rainha tonta. Espelhos guardiões devolvem os
// projéteis do jogador. Fase 2: ela mesma se multiplica e só a verdadeira, a que olha para você, sangra.
// Fase 3: prisma: feixes de luz coloridos que giram em volta dela, cruzando em dois sentidos.
// 0.7.5 (golpes só dela): os feixes que se fecham no jogador e a chuva de cacos saíram (eram golpes repetidos de outros
// chefes); ficam os reflexos, a multiplicação e os golpes da Imperatriz saindo dos espelhos.
[AutoloadBossHead]
public class RainhaEspelho : ChefeBase
{
    public const int Pairar = 0, Cacos = 1, Reflexos = 2, Feixes = 3, Multiplicar = 4, Prisma = 5, Espelhos = 6, ChuvaCacos = 7, Atordoada = 8,
        Lancas = 9, DancaSol = 10, Prismaticos = 11, ArcoIris = 12;
    public const float Esc = Porte.RainhaEspelho;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaRainhaEspelho.Colunas;
    protected override int TotalFases => 3;
    // da fase 2 em diante ela voa: a saia balança
    protected override int BarraSolta => Fase >= 2 && Estado != Morrendo ? 78 : 0;
    protected override float[] Limiares => new[] { 0.66f, 0.33f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 26000;
    protected override int DanoBase => 60;
    protected override int DefesaBase => 24;
    protected override string NomeTrilha => "chefe21_rainha_espelho";
    protected override int MusicaReserva => MusicID.Boss2;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/RainhaEspelho/RainhaEspelho_Fundo";
    public override Color CorTema => new(220, 230, 255);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraCeleste>();
    protected override int PoeiraTema => DustID.HallowedTorch;
    protected override float EscalaArte => Esc;

    // o espelho na mão dela (fases 1 e 2) e o prisma (fase 3), medidos na folha: é dele que saem cacos e feixes
    Vector2 Espelho => Fase == 1 ? Ponto(46, -18) : Fase == 2 ? Ponto(28, -20) : Ponto(40, -15);
    public override Vector2 OrigemDoLaser => Espelho;
    protected override Vector2[] PontosDeAtaque => new[] { Espelho };

    protected override float EscalaTiro => Porte.Tiro(Esc);
    protected override float NucleoContato => 0.5f;
    protected override float Folga => NPC.height * 0.5f + 170f;
    protected override bool GolpeDeCorpo => NPC.velocity.Length() > 15f;
    float R => Escala.Ritmo;

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = (int)(CaixaL1 * 0.65f * Esc);
        NPC.height = (int)(CaixaA1 * 0.75f * Esc);
        desvioChao = DesvioDoChao;
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.Item27;
        NPC.value = Item.buyPrice(gold: 12);
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : Fase == 2 ? F2Idle : F3Idle;
        return (int)Estado switch
        {
            Reflexos or Espelhos => (F1Reflexo, 4, false),
            Cacos or Feixes => Fase == 1 ? (F1Reflexo, 4, false) : Fase == 2 ? (F2Estilhacos, 4, false) : (F3Prisma, 4, false),
            Multiplicar => (F2Estilhacos, 5, true),
            Prisma or ChuvaCacos => (F3Prisma, 5, true),
            Atordoada => (idle, 12, true),
            Lancas or Prismaticos => Fase == 1 ? (F1Reflexo, 4, false) : Fase == 2 ? (F2Estilhacos, 4, false) : (F3Prisma, 4, false),
            DancaSol or ArcoIris => Fase == 1 ? (F1Reflexo, 5, true) : Fase == 2 ? (F2Estilhacos, 5, true) : (F3Prisma, 5, true),
            _ => (idle, 6, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(10f);
        if (nova == 2) { NPC.width = (int)(CaixaL2 * 0.65f * Esc); NPC.height = (int)(CaixaA2 * 0.75f * Esc); }
        if (nova == 3) { NPC.width = (int)(CaixaL3 * 0.65f * Esc); NPC.height = (int)(CaixaA3 * 0.75f * Esc); NPC.defense = DefesaBase - 6; }
    }

    protected override void AoTransicionar(int t)
    {
        if (Fase == 1)
        {
            // o vestido se desfaz em cacos e ela sai do chão
            desvioChao = MathHelper.Lerp(desvioChao, 0f, 0.06f);
            NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, t < DuracaoTransicao - 14 ? -2.6f : 0f, 0.1f);
        }
        if (t == 1) { Tocar("golpe3", 1.1f, -0.2f); Limpar(); }
        if (t == DuracaoTransicao / 2)
        {
            Tremor(10f);
            Anel(NPC.Center, 20, 7f, 22, 320, Caco, Main.rand.NextFloat(), 1.3f);
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.HallowedTorch, 0, -2f, 0, default, 1.6f).noGravity = true;
    }

    protected override void AoMorrerAnim(int t)
    {
        if (t == 1) Limpar();
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.HallowedTorch, Main.rand.NextFloat(-4, 4), Main.rand.NextFloat(-5, 1), 0, default, 1.8f).noGravity = true;
        if (t % 20 == 0) Tocar("dano", 0.8f, t / 120f);
        if (t == DuracaoMorte - 10) { Tremor(14f); Anel(NPC.Center, 24, 9f, 0, 320, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 0f, 1.5f); }
    }

    public static readonly int Caco = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);

    int ReflexosVivos => UtilV2.Contar(ModContent.NPCType<ReflexoJogador>());

    // tira de cena os reflexos e as rainhas falsas (troca de fase e morte)
    void Limpar()
    {
        if (!Servidor) return;
        int a = ModContent.NPCType<ReflexoJogador>(), b = ModContent.NPCType<ReflexoRainha>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && (n.type == a || n.type == b))
            {
                n.active = false;
                if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: i);
            }
        }
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Estado == Atordoada) modifiers.FinalDamage *= 1.5f;
        else if (ReflexosVivos > 0) modifiers.FinalDamage *= 0.5f;
        if (Estado == Multiplicar) NPC.localAI[1] = 1f;
    }

    // chamada pelo reflexo verdadeiro quando morre
    public void Atordoar()
    {
        Mudar(Atordoada);
        Tocar("dano", 1.2f, -0.3f);
        Tremor(10f);
    }

    // fase 1: ela não voa. Desliza pelo chão com o vestido arrastando, guardando distância do jogador.
    // Nas fases 2 e 3 o vestido se desfaz e ela paira.
    protected override bool PisaNoAr => Fase == 1;
    float desvioChao;
    float DesvioDoChao => NPC.height / 2f - (CaixaDy1 + CaixaA1 / 2f) * Esc;   // encosta a barra do vestido nos pés da caixa
    protected override Vector2 Desvio => new(0f, desvioChao);

    void NoChao(Player alvo, float vel)
    {
        float lado = NPC.Center.X < alvo.Center.X ? -1f : 1f;
        float querX = alvo.Center.X + lado * (380f + (float)Math.Sin(Main.GameUpdateCount * 0.02f) * 110f);
        float v = MathHelper.Clamp((querX - NPC.Center.X) / 16f, -vel, vel);
        NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, v, 0.08f);
        Olhar(alvo.Center);
        // a barra do vestido levanta brilho de vidro quando ela desliza
        if (!Main.dedServ && NoPiso && Math.Abs(NPC.velocity.X) > 1.5f && Main.rand.NextBool(3))
            Dust.NewDustPerfect(NPC.Bottom + new Vector2(Main.rand.NextFloat(-NPC.width * 0.4f, NPC.width * 0.4f), -4f), DustID.HallowedTorch,
                new Vector2(-NPC.velocity.X * 0.2f, Main.rand.NextFloat(-1.5f, -0.3f)), 0, default, 1.1f).noGravity = true;
    }

    protected override bool ChaoDeVerdade => Fase == 1;

    void Pairando(Player alvo, float altura, float vel)
    {
        if (Fase == 1) { NoChao(alvo, Math.Max(3.5f, vel * 0.8f) * R); return; }
        desvioChao = MathHelper.Lerp(desvioChao, 0f, 0.1f);
        Vector2 quer = alvo.Center + new Vector2((float)Math.Sin(Main.GameUpdateCount * 0.022f) * 300f, -altura);
        Voar(quer, vel * R, 0.07f);
        Olhar(alvo.Center);
    }

    void Laser(Vector2 de, float ang, float giro, int aviso, int cor, int duracao = 50, int seguir = -1, float comp = 1800f)
    {
        if (!Servidor) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), de, new Vector2(giro, aviso), ModContent.ProjectileType<ProjLaser>(),
            Escala.Proj(30), 0f, Main.myPlayer, comp, ang, AjudaV3.Pacote(cor, seguir, duracao));
    }

    // os espelhos em volta dela (guardiões e reflexos do jogador): é deles que saem os golpes de luz da Imperatriz
    System.Collections.Generic.List<NPC> MeusEspelhos()
    {
        var l = new System.Collections.Generic.List<NPC>();
        int a = ModContent.NPCType<EspelhoGuardiao>(), b = ModContent.NPCType<ReflexoJogador>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && (n.type == a || n.type == b && (int)n.ai[0] == NPC.whoAmI)) l.Add(n);
        }
        return l;
    }

    // garante pelo menos dois espelhos antes de um golpe que sai deles
    void ChamarEspelhos(int min)
    {
        int tipo = ModContent.NPCType<EspelhoGuardiao>();
        int tem = UtilV2.Contar(tipo);
        if (tem >= min) return;
        Tocar("golpe2", 0.9f, 0.4f);
        for (int i = tem; i < min; i++) Chamar(tipo, min, MathHelper.TwoPi * i / min + Main.rand.NextFloat(0.5f));
    }

    static readonly int[] Arco = { 2, 3, 5, 6, 7, 0 };
    readonly float[] angLanca = new float[12];

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        Lighting.AddLight(NPC.Center, 0.8f, 0.85f, 1f);
        if (Fase == 1)
        {
            desvioChao = MathHelper.Lerp(desvioChao, DesvioDoChao, 0.2f);
            PisoReal();
        }

        switch ((int)Estado)
        {
            case Pairar:
            {
                NPC.localAI[1] = 0f;
                Pairando(alvo, 300f, Fase == 1 ? 8f : Fase == 2 ? 10f : 12f);
                int espera = Fase == 1 ? 60 : Fase == 2 ? 46 : 36;
                if (Servidor && t > espera / R)
                {
                    bool semReflexo = ReflexosVivos == 0;
                    bool poucosEspelhos = UtilV2.Contar(ModContent.NPCType<EspelhoGuardiao>()) < (Fase == 1 ? 2 : 3);
                    int g = Fase switch
                    {
                        1 => Sortear(Cacos, semReflexo ? Reflexos : Cacos, poucosEspelhos ? Espelhos : Lancas, Lancas, Prismaticos),
                        2 => Sortear(Cacos, Multiplicar, semReflexo ? Reflexos : Multiplicar, poucosEspelhos ? Espelhos : Cacos, Lancas, DancaSol, Prismaticos),
                        _ => Sortear(Prisma, Multiplicar, semReflexo ? Reflexos : Prisma, DancaSol, ArcoIris, Lancas),
                    };
                    NPC.localAI[2] = 0;
                    Mudar(g);
                }
                break;
            }
            case Cacos:
            {
                // rajadas de cacos de vidro; na fase 3 eles aceleram
                Pairando(alvo, 280f, 4f);
                if (t == 12 || t == 30 || t == 48)
                {
                    Tocar("golpe1", 0.9f, Main.rand.NextFloat(-0.1f, 0.3f));
                    int n = Fase == 1 ? 7 : 9;
                    int fl = Caco | (Fase == 3 ? ProjChefe.Acelera : 0);
                    Leque(Espelho, alvo.Center + alvo.velocity * 10f, n, MathHelper.ToRadians(70), 11f * R, 24, 320 + t % 8, fl, 1.4f);
                }
                if (t > 70) Mudar(Pairar);
                break;
            }
            case Reflexos:
            {
                // três reflexos do jogador em volta dele; um é o verdadeiro
                Pairando(alvo, 340f, 3f);
                if (t == 20)
                {
                    Tocar("golpe2", 1f, 0.2f);
                    if (Servidor)
                    {
                        int certo = Main.rand.Next(3);
                        float giro = Main.rand.NextFloat(MathHelper.TwoPi);
                        int tipo = ModContent.NPCType<ReflexoJogador>();
                        for (int i = 0; i < 3; i++)
                        {
                            Vector2 p = alvo.Center + (giro + MathHelper.TwoPi * i / 3f).ToRotationVector2() * 400f;
                            int id = NPC.NewNPC(NPC.GetSource_FromAI(), (int)p.X, (int)p.Y, tipo, 0, NPC.whoAmI, NPC.target, i == certo ? 1f : 0f, i);
                            if (id >= 0 && id < Main.maxNPCs) Main.npc[id].localAI[0] = giro;
                        }
                    }
                }
                if (t > 50) Mudar(Pairar);
                break;
            }
            case Feixes:
            {
                // feixes de luz que se fecham devagar em cima do jogador
                NPC.velocity *= 0.9f;
                Olhar(alvo.Center);
                if (t == 1 || (Fase >= 2 && t == 50))
                {
                    Tocar("golpe3", 0.9f, 0.2f);
                    int n = t == 1 ? 3 : 5;
                    float ang = (alvo.Center - NPC.Center).ToRotation();
                    for (int i = 0; i < n; i++)
                    {
                        float off = (i - (n - 1) / 2f) * 0.35f;
                        Laser(Espelho, ang + off, -off * 0.006f, 36, i % 3 == 0 ? 2 : i % 3 == 1 ? 3 : 0, 46);
                    }
                }
                if (t > (Fase >= 2 ? 130 : 96)) Mudar(Pairar);
                break;
            }
            case Multiplicar:
            {
                // vira quatro rainhas em volta do jogador; só a verdadeira (a que olha para você) leva o golpe
                if (t == 1)
                {
                    Tocar("golpe2", 1.1f, -0.1f);
                    NPC.ai[2] = Main.rand.NextFloat(MathHelper.TwoPi);
                    NPC.localAI[1] = 0f;
                    NPC.netUpdate = true;
                    if (Servidor)
                    {
                        int tipo = ModContent.NPCType<ReflexoRainha>();
                        for (int i = 1; i <= 3; i++) NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, tipo, 0, NPC.whoAmI, i);
                    }
                }
                Vector2 quer = alvo.Center + (NPC.ai[2] + t * 0.01f).ToRotationVector2() * 480f;
                Voar(quer, 16f, 0.12f);
                Olhar(alvo.Center);
                if (!Main.dedServ && t % 45 == 0)
                    for (int i = 0; i < 6; i++)
                        Dust.NewDustPerfect(NPC.Top + Main.rand.NextVector2Circular(20f, 20f), DustID.GoldFlame, Main.rand.NextVector2Circular(1f, 1f), 0, default, 1f).noGravity = true;
                if (t >= 30 && t % 40 == 30 && t < 270)
                {
                    Tocar("golpe1", 0.7f, 0.3f);
                    Leque(Espelho, alvo.Center, 5, 0.7f, 9f * R, 24, 320 + t % 8, Caco, 1.3f);
                    int tipo = ModContent.NPCType<ReflexoRainha>();
                    for (int i = 0; i < Main.maxNPCs; i++)
                    {
                        NPC f = Main.npc[i];
                        if (f.active && f.type == tipo && (int)f.ai[0] == NPC.whoAmI)
                            Leque(f.Center, alvo.Center, 5, 0.7f, 9f * R, 24, 320 + (t + i) % 8, Caco, 1.3f);
                    }
                }
                // achou a verdadeira: as falsas se desfazem e ela fica tonta
                if (NPC.localAI[1] >= 1f && Servidor) { Atordoar(); break; }
                if (t > 300) Mudar(Pairar);
                break;
            }
            case Prisma:
            {
                // dois leques de feixes coloridos que giram em sentidos opostos em volta dela
                NPC.velocity *= 0.85f;
                Olhar(alvo.Center);
                int n = Escala.Modo >= 1 ? 8 : 6;
                if (t == 1) { Tocar("golpe3", 1.2f, -0.2f); Tremor(10f); }
                if (t == 20)
                {
                    float b = Main.rand.NextFloat(MathHelper.TwoPi);
                    for (int i = 0; i < n; i++)
                        Laser(Espelho, b + MathHelper.TwoPi * i / n, 0.011f * R, 40, new[] { 2, 3, 5, 6, 7, 0 }[i % 6], 140, NPC.whoAmI, 1500f);
                }
                if (t == 90)
                {
                    float b = Main.rand.NextFloat(MathHelper.TwoPi);
                    for (int i = 0; i < n; i++)
                        Laser(Espelho, b + MathHelper.TwoPi * (i + 0.5f) / n, -0.013f * R, 40, new[] { 3, 6, 2, 7, 5, 0 }[i % 6], 120, NPC.whoAmI, 1500f);
                }
                // (a chuva de cacos que caía junto com o prisma saiu na 0.7.5)
                if (t > 240) Mudar(Pairar);
                break;
            }
            case Espelhos:
            {
                Pairando(alvo, 320f, 4f);
                if (t == 20)
                {
                    Tocar("golpe2", 0.9f, 0.4f);
                    int tipo = ModContent.NPCType<EspelhoGuardiao>();
                    int max = Fase == 1 ? 2 : 3;
                    for (int i = 0; i < max; i++) Chamar(tipo, max, MathHelper.TwoPi * i / max);
                }
                if (t > 46) Mudar(Pairar);
                break;
            }
            case ChuvaCacos:
            {
                // cacos caem do céu e cruzam a tela pelos lados
                Pairando(alvo, 330f, 5f);
                if (t == 1) Tocar("golpe1", 1.1f, -0.3f);
                if (t >= 10 && t < 110)
                {
                    if (t % 4 == 0)
                        Atirar(alvo.Center + new Vector2(Main.rand.NextFloat(-800f, 800f), -650f), new Vector2(Main.rand.NextFloat(-1f, 1f), 8f) * R, 24,
                            320 + t % 8, Caco, 1.3f);
                    if (t % 18 == 0)
                    {
                        int lado = t % 36 == 0 ? 1 : -1;
                        for (int k = -2; k <= 2; k++)
                            Atirar(alvo.Center + new Vector2(-lado * 900f, k * 110f + Main.rand.NextFloat(-30f, 30f)), new Vector2(lado * 10f * R, 0f), 24,
                                320 + (t + k + 2) % 8, Caco, 1.3f);
                    }
                }
                if (t > 126) Mudar(Pairar);
                break;
            }
            case Lancas:
            {
                // lanças etéreas: cada espelho marca uma linha até o jogador e dispara lanças de luz por ela
                Pairando(alvo, 320f, 3f);
                if (t == 1) ChamarEspelhos(Fase == 1 ? 2 : 3);
                int rodadas = Fase == 1 ? 2 : 3;
                var es = MeusEspelhos();
                for (int r = 0; r < rodadas; r++)
                {
                    int marca = 30 + r * 34, tiro = marca + 20;
                    if (t == marca)
                    {
                        Tocar("golpe3", 0.7f, 0.4f + r * 0.1f);
                        for (int i = 0; i < es.Count && i < angLanca.Length; i++)
                        {
                            angLanca[i] = (alvo.Center + alvo.velocity * 14f - es[i].Center).ToRotation();
                            Aviso(es[i].Center, 1600f, angLanca[i], Arco[(i + r) % 6]);
                        }
                        if (Fase == 3)
                        {
                            // e uma parede de lanças cruzando a tela pelo lado
                            int lado = r % 2 == 0 ? 1 : -1;
                            for (int k = -3; k <= 3; k++)
                                Aviso(alvo.Center + new Vector2(-lado * 900f, k * 120f), 1800f, lado > 0 ? 0f : MathHelper.Pi, Arco[(k + 3) % 6]);
                            NPC.localAI[0] = lado;
                        }
                    }
                    if (t >= tiro && t < tiro + 9 && (t - tiro) % 3 == 0)
                    {
                        if (t == tiro) Tocar("golpe1", 1f, 0.5f);
                        for (int i = 0; i < es.Count && i < angLanca.Length; i++)
                            Atirar(es[i].Center, angLanca[i].ToRotationVector2() * 16f * R, 26, 320 + (i + t) % 8,
                                Caco | ProjChefe.Acelera | ProjChefe.Cor(Arco[(i + r) % 6]), 1.6f);
                        if (Fase == 3 && t == tiro)
                        {
                            int lado = (int)NPC.localAI[0];
                            for (int k = -3; k <= 3; k++)
                                Atirar(alvo.Center + new Vector2(-lado * 900f, k * 120f), new Vector2(lado * 18f * R, 0f), 26, 320 + (k + 3) % 8,
                                    Caco | ProjChefe.Acelera | ProjChefe.Cor(Arco[(k + 3) % 6]), 1.6f);
                        }
                    }
                }
                if (t > 50 + rodadas * 34) Mudar(Pairar);
                break;
            }
            case DancaSol:
            {
                // dança do sol: raios de luz giram saindo de cada espelho (e dela mesma na fase 3)
                Pairando(alvo, 340f, 2f);
                if (t == 1) ChamarEspelhos(Fase == 1 ? 2 : 3);
                if (t == 30)
                {
                    Tocar("golpe3", 1.1f, -0.1f);
                    Tremor(8f);
                    var es = MeusEspelhos();
                    int n = Escala.Modo >= 1 ? 5 : 4;
                    for (int i = 0; i < es.Count; i++)
                    {
                        float b = Main.rand.NextFloat(MathHelper.TwoPi), giro = (i % 2 == 0 ? 1 : -1) * 0.012f * R;
                        for (int k = 0; k < n; k++)
                            Laser(es[i].Center, b + MathHelper.TwoPi * k / n, giro, 36, Arco[(i + k) % 6], 110, es[i].whoAmI, 1100f);
                    }
                    if (Fase == 3)
                        for (int k = 0; k < 8; k++)
                            Laser(Espelho, MathHelper.TwoPi * k / 8f, 0.009f * R, 40, Arco[k % 6], 110, NPC.whoAmI, 1500f);
                }
                if (t >= 80 && t < 170 && t % 20 == 0) Leque(Espelho, alvo.Center, 3, 0.4f, 9f * R, 22, 320 + t % 8, Caco, 1.3f);
                if (t > 190) Mudar(Pairar);
                break;
            }
            case Prismaticos:
            {
                // tiros prismáticos: os espelhos cospem uma espiral de luz colorida que depois persegue o jogador
                Pairando(alvo, 320f, 3f);
                if (t == 1) ChamarEspelhos(2);
                if (t >= 26 && t < 86 && t % 5 == 0)
                {
                    if (t % 15 == 0) Tocar("golpe1", 0.6f, 0.6f);
                    var es = MeusEspelhos();
                    for (int i = 0; i < es.Count; i++)
                    {
                        float ang = t * 0.22f + i * 1.7f;
                        Atirar(es[i].Center, ang.ToRotationVector2() * 5f, 22, 320 + (t / 5 + i) % 8,
                            Caco | ProjChefe.Teleguiado | ProjChefe.Cor(Arco[(t / 5 + i) % 6]), 1.3f);
                    }
                    Atirar(Espelho, (t * -0.2f).ToRotationVector2() * 5f, 22, 320 + t % 8, Caco | ProjChefe.Teleguiado | ProjChefe.Cor(Arco[t % 6]), 1.3f);
                }
                if (t > 110) Mudar(Pairar);
                break;
            }
            case ArcoIris:
            {
                // arco-íris eterno: braços em espiral giram de cada espelho e dela, cobrindo a arena de cor
                Pairando(alvo, 360f, 1.5f);
                if (t == 1) { ChamarEspelhos(3); Tocar("golpe3", 1.2f, -0.3f); }
                if (t >= 24 && t < 144 && t % 3 == 0)
                {
                    var es = MeusEspelhos();
                    for (int i = 0; i < es.Count; i++)
                        for (int b = 0; b < 2; b++)
                            Atirar(es[i].Center, (t * 0.09f * (i % 2 == 0 ? 1 : -1) + b * MathHelper.Pi).ToRotationVector2() * 4.5f * R, 22,
                                320 + (t / 3) % 8, Caco | ProjChefe.Cor(Arco[(t / 3) % 6]), 1.2f);
                    for (int b = 0; b < 3; b++)
                        Atirar(Espelho, (-t * 0.07f + b * MathHelper.TwoPi / 3f).ToRotationVector2() * 5f * R, 22, 320 + (t / 3) % 8,
                            Caco | ProjChefe.Cor(Arco[(t / 3 + b) % 6]), 1.3f);
                }
                if (t > 170) Mudar(Pairar);
                break;
            }
            case Atordoada:
            {
                NPC.velocity *= 0.9f;
                if (t == 1) Limpar();
                if (!Main.dedServ && t % 5 == 0)
                    Dust.NewDustPerfect(NPC.Top + new Vector2(Main.rand.NextFloat(-30f, 30f), 0f), DustID.GoldFlame, new Vector2(0, -1.5f), 0, default, 1.4f).noGravity = true;
                if (t > 110) Mudar(Pairar);
                break;
            }
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaRainhaEspelho>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.RainhaEspelho(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(RainhaEspelho));
}

// Reflexo do jogador: um espelho em pé com a arma do jogador dentro, que luta do jeito da arma que ele segura.
// ai[0] = rainha, ai[1] = jogador, ai[2] = 1 se for o verdadeiro, ai[3] = vaga (0..2)
public class ReflexoJogador : ModNPC
{
    public override string Texture => ArteChefe.Vazio;
    bool Verdadeiro => NPC.ai[2] >= 1f;
    Player Alvo => Main.player[Math.Clamp((int)NPC.ai[1], 0, Main.maxPlayers - 1)];

    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = 70;
        NPC.height = 104;
        NPC.lifeMax = 4000;
        NPC.damage = 40;
        NPC.defense = 20;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.Item27;
        NPC.aiStyle = -1;
        NPC.dontCountMe = true;
        NPC.npcSlots = 0f;
        NPC.value = 0;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(4000 * Escala.Vida * 0.8f);
        NPC.damage = (int)(40 * Escala.Dano);
    }

    bool PegarRainha(out NPC r)
    {
        r = default;
        int i = (int)NPC.ai[0];
        if (i < 0 || i >= Main.maxNPCs) return false;
        r = Main.npc[i];
        return r.active && r.type == ModContent.NPCType<RainhaEspelho>();
    }

    // 0 corpo a corpo, 1 à distância, 2 magia, 3 invocação, 4 outras classes
    int Classe()
    {
        Item it = Alvo.HeldItem;
        if (it.IsNull || it.IsAir || it.damage <= 0) return 0;
        var c = it.DamageType;
        if (c.CountsAsClass(DamageClass.Melee)) return 0;
        if (c.CountsAsClass(DamageClass.Ranged)) return 1;
        if (c.CountsAsClass(DamageClass.Magic)) return 2;
        if (c.CountsAsClass(DamageClass.Summon)) return 3;
        return 4;
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (!Verdadeiro) modifiers.SetInstantKill();
    }

    public override void AI()
    {
        if (!PegarRainha(out NPC r)) { NPC.active = false; return; }
        Player p = Alvo;
        if (!p.active || p.dead) { NPC.active = false; return; }
        NPC.localAI[1]++;
        int t = (int)NPC.localAI[1];
        if (t > 480 && Main.netMode != NetmodeID.MultiplayerClient) { NPC.active = false; NPC.netUpdate = true; return; }

        float ang = NPC.localAI[0] + MathHelper.TwoPi * NPC.ai[3] / 3f + t * 0.008f;
        Vector2 quer = p.Center + ang.ToRotationVector2() * (400f + 30f * (float)Math.Sin(t * 0.05f + NPC.ai[3]));
        int classe = Classe();
        bool investindo = classe == 0 && NPC.localAI[2] > 0;
        if (investindo)
        {
            NPC.localAI[2]--;
            NPC.velocity *= 0.97f;
        }
        else NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.08f, 0.15f);
        NPC.direction = Verdadeiro ? p.direction : -p.direction;

        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        int fase = (t + (int)NPC.ai[3] * 17) ;
        var src = NPC.GetSource_FromAI();
        int proj = ModContent.ProjectileType<ProjChefe>();
        Vector2 mira = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
        switch (classe)
        {
            case 0:
                if (fase % 80 == 40)
                {
                    NPC.velocity = mira * 16f;
                    NPC.localAI[2] = 24;
                    Projectile.NewProjectile(src, NPC.Center, new Vector2(NPC.ai[3] % 2 == 0 ? 1f : -1f, 0f), ModContent.ProjectileType<ProjCorte>(),
                        Escala.Proj(26), 0f, Main.myPlayer, 120f, mira.ToRotation(), AjudaV3.Pacote(0, NPC.whoAmI));
                }
                break;
            case 1:
                if (fase % 46 == 23)
                    for (int k = -1; k <= 1; k++)
                        Projectile.NewProjectile(src, NPC.Center, mira.RotatedBy(k * 0.12f) * 13f, proj, Escala.Proj(22), 0f, Main.myPlayer,
                            320 + (fase + k + 1) % 8, RainhaEspelho.Caco, 1.2f);
                break;
            case 2:
                if (fase % 90 == 45)
                    Projectile.NewProjectile(src, NPC.Center, new Vector2(0f, 30f), ModContent.ProjectileType<ProjLaser>(), Escala.Proj(26), 0f, Main.myPlayer,
                        900f, mira.ToRotation(), AjudaV3.Pacote(6, -1, 30));
                break;
            case 3:
                if (fase % 75 == 37)
                    for (int k = 0; k < 2; k++)
                        Projectile.NewProjectile(src, NPC.Center, Main.rand.NextVector2CircularEdge(6f, 6f), proj, Escala.Proj(20), 0f, Main.myPlayer,
                            320 + k, RainhaEspelho.Caco | ProjChefe.Teleguiado, 1.2f);
                break;
            default:
                if (fase % 50 == 25)
                    for (int k = -1; k <= 1; k += 2)
                        Projectile.NewProjectile(src, NPC.Center, mira.RotatedBy(k * 0.2f) * 11f, proj, Escala.Proj(22), 0f, Main.myPlayer,
                            324 + (k + 1) / 2, RainhaEspelho.Caco | ProjChefe.Gira, 1.3f);
                break;
        }
    }

    public override void OnKill()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        var src = NPC.GetSource_FromAI();
        if (Verdadeiro)
        {
            // o verdadeiro caiu: os falsos se desfazem e a rainha fica tonta
            int tipo = Type;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n.active && n.type == tipo && i != NPC.whoAmI)
                {
                    n.active = false;
                    if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: i);
                }
            }
            if (PegarRainha(out NPC r) && r.ModNPC is RainhaEspelho re) re.Atordoar();
        }
        else
        {
            // falso: estilhaça em cacos que voam no jogador
            Vector2 mira = (Alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
            for (int k = -3; k <= 3; k++)
                Projectile.NewProjectile(src, NPC.Center, mira.RotatedBy(k * 0.18f) * 10f, ModContent.ProjectileType<ProjChefe>(), Escala.Proj(24), 0f,
                    Main.myPlayer, 320 + k + 3, RainhaEspelho.Caco, 1.2f);
        }
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        int n = NPC.life <= 0 ? 30 : 4;
        for (int i = 0; i < n; i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.HallowedTorch, hit.HitDirection * 2f, -2f, 0, default, 1.4f).noGravity = true;
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D espelho = ModContent.Request<Texture2D>("Ruptura/Content/NPCs/Chefes/RainhaEspelho/RainhaEspelhoLacaio").Value;
        Rectangle q = new(0, 0, FolhaRainhaEspelho.LacL, FolhaRainhaEspelho.LacA);
        Player p = Alvo;
        Vector2 c = NPC.Center - screenPos;
        float pulso = 0.85f + 0.15f * (float)Math.Sin(Main.GameUpdateCount * 0.08f + NPC.ai[3]);
        UtilV2.Brilho(NPC.Center, 80f, p.shirtColor * 0.35f);
        SpriteEffects fx = NPC.direction == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        spriteBatch.Draw(espelho, c, q, Color.White * 0.85f * pulso, 0f, q.Size() / 2f, 3.6f, fx, 0f);
        Item it = p.HeldItem;
        if (!it.IsNull && !it.IsAir)
        {
            Main.instance.LoadItem(it.type);
            Texture2D ti = TextureAssets.Item[it.type].Value;
            Rectangle qi = ti.Frame();
            float s = Math.Min(2.4f, 80f / Math.Max(qi.Width, qi.Height));
            spriteBatch.Draw(ti, c, qi, new Color(230, 240, 255) * 0.95f, 0f, qi.Size() / 2f, s, fx, 0f);
        }
        return false;
    }
}

// Rainha falsa (fase 2): copia o quadro da rainha, mas fica espelhada (de costas para o jogador). Some com um golpe e
// solta cacos. ai[0] = rainha, ai[1] = vaga (1..3)
public class ReflexoRainha : ModNPC
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/RainhaEspelho/RainhaEspelho";

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 1;
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = (int)(72 * RainhaEspelho.Esc);
        NPC.height = (int)(80 * RainhaEspelho.Esc);
        NPC.lifeMax = 500;
        NPC.damage = 0;
        NPC.defense = 0;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.Item27;
        NPC.aiStyle = -1;
        NPC.dontCountMe = true;
        NPC.npcSlots = 0f;
        NPC.value = 0;
    }

    bool PegarRainha(out NPC r)
    {
        r = default;
        int i = (int)NPC.ai[0];
        if (i < 0 || i >= Main.maxNPCs) return false;
        r = Main.npc[i];
        return r.active && r.type == ModContent.NPCType<RainhaEspelho>();
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) => modifiers.SetInstantKill();

    public override void AI()
    {
        if (!PegarRainha(out NPC r) || (int)r.ai[0] != RainhaEspelho.Multiplicar) { NPC.active = false; return; }
        Player p = Main.player[r.target];
        float ang = r.ai[2] + r.ai[1] * 0.01f + MathHelper.PiOver2 * NPC.ai[1];
        Vector2 quer = p.Center + ang.ToRotationVector2() * 480f;
        NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.12f, 0.2f);
        // espelhada: de costas para o jogador
        NPC.spriteDirection = p.Center.X > NPC.Center.X ? 1 : -1;
        NPC.frame = r.frame;
        Lighting.AddLight(NPC.Center, 0.6f, 0.65f, 0.8f);
    }

    public override void OnKill()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (!PegarRainha(out NPC r)) return;
        Player p = Main.player[r.target];
        Vector2 mira = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
        for (int k = -4; k <= 4; k++)
            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, mira.RotatedBy(k * 0.15f) * 10f, ModContent.ProjectileType<ProjChefe>(),
                Escala.Proj(24), 0f, Main.myPlayer, 320 + (k + 4) % 8, RainhaEspelho.Caco, 1.3f);
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ || NPC.life > 0) return;
        for (int i = 0; i < 30; i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.HallowedTorch, hit.HitDirection * 3f, -2f, 0, default, 1.5f).noGravity = true;
    }

    public override void FindFrame(int frameHeight) { }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D tex = TextureAssets.Npc[Type].Value;
        SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Color c = Color.Lerp(drawColor, new Color(200, 220, 255), 0.5f) * 0.92f;
        spriteBatch.Draw(tex, NPC.Center - screenPos, NPC.frame, c, 0f, new Vector2(FolhaRainhaEspelho.L / 2f, FolhaRainhaEspelho.A / 2f),
            RainhaEspelho.Esc, fx, 0f);
        return false;
    }
}

// Espelho guardião: gira em volta do jogador e devolve os projéteis dele como cacos; de vez em quando solta um feixe.
public class EspelhoGuardiao : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/RainhaEspelho/RainhaEspelhoLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<RainhaEspelho>();
    protected override int Poeira => DustID.HallowedTorch;
    protected override float EscalaArte => 3f;   // o dobro do tamanho (pedido do jogador)

    public override void SetDefaults()
    {
        NPC.width = 80; NPC.height = 108;
        NPC.lifeMax = 1600; NPC.damage = 36; NPC.defense = 30;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit5; NPC.DeathSound = SoundID.Item27;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        float ang = NPC.ai[1] + NPC.ai[2] * 0.01f;
        Vector2 quer = p.Center + ang.ToRotationVector2() * 400f;
        NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.08f, 0.15f);
        NPC.spriteDirection = p.Center.X > NPC.Center.X ? -1 : 1;
        Lighting.AddLight(NPC.Center, 0.7f, 0.75f, 0.9f);
        if (Main.netMode == NetmodeID.MultiplayerClient) return;

        // devolve os projéteis do jogador que batem no espelho
        Rectangle r = NPC.Hitbox;
        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile pr = Main.projectile[i];
            if (!pr.active || !pr.friendly || pr.hostile || pr.damage <= 0 || pr.minion || pr.sentry) continue;
            if (pr.ownerHitCheck || pr.aiStyle == 99 || pr.aiStyle == 19 || ProjectileID.Sets.IsAWhip[pr.type]) continue;
            if (!pr.Hitbox.Intersects(r)) continue;
            Vector2 v = (p.Center - pr.Center).SafeNormalize(Vector2.UnitY) * Math.Max(9f, pr.velocity.Length());
            Projectile.NewProjectile(NPC.GetSource_FromAI(), pr.Center, v, ModContent.ProjectileType<ProjChefe>(), Escala.Proj(28), 0f, Main.myPlayer,
                320 + i % 8, RainhaEspelho.Caco, 1.2f);
            pr.Kill();
            Atacando = true;
            quadroAtaque = 0;
        }
        if ((NPC.ai[2] + (int)(NPC.ai[1] * 50)) % 220 == 0)
            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, new Vector2(0f, 32f), ModContent.ProjectileType<ProjLaser>(), Escala.Proj(24), 0f,
                Main.myPlayer, 700f, (p.Center - NPC.Center).ToRotation(), AjudaV3.Pacote(2, -1, 30));
    }
}
