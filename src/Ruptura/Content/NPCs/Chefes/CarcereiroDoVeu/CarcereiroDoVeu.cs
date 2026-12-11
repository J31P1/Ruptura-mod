using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaCarcereiroDoVeu;

namespace Ruptura.Content.NPCs.Chefes.CarcereiroDoVeu;

// O Carcereiro do Véu (chefe 22): na Masmorra, depois de um mecânico. Prende o jogador com correntes de luz e tranca um
// espaço de acessório por vez: a fechadura voa até o jogador, tranca (o acessório vai para a Forja do Defensor) e depois
// fica rondando o carcereiro. Quebrar a fechadura devolve o acessório e deixa o carcereiro tonto. Prisioneiros fugitivos
// soltam chaves que abrem uma fechadura na hora. Fase 2: gaiola de luz em volta do jogador. Fase 3: vira um fantasma que
// voa, some e reaparece, e faz descer grades de luz com uma só passagem.
// 0.7.5 (golpes só dele): ficam as grades com brecha e a gaiola. O salto com onda de choque virou a queda em cima do
// jogador com uma rede de correntes que prende os pés de quem não sair; a fila de grilhões virou grilhões que aparecem sob
// os pés do jogador depois de um aviso e prendem 1 s; na fase 3 o fantasma não some mais: entra nas paredes, atravessa
// por dentro delas e sai de dentro, investindo.
[AutoloadBossHead]
public class CarcereiroDoVeu : ChefeV4
{
    const int Andar = 0, Correntes = 1, Chaves = 2, Fechadura = 3, Gaiola = 4, Prisao = 5, Lanterna = 6, Assombrar = 7, Atordoado = 8,
        Salto = 9, Grilhoes = 10, Molho_ = 11;
    public const float Esc = Porte.Carcereiro;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaCarcereiroDoVeu.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.66f, 0.33f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 34000;
    protected override int DanoBase => 70;
    protected override int DefesaBase => 36;
    protected override string NomeTrilha => "chefe22_carcereiro";
    protected override int MusicaReserva => MusicID.Boss2;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/CarcereiroDoVeu/CarcereiroDoVeu_Fundo";
    public override Color CorTema => new(140, 220, 255);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraVeu>();
    protected override int PoeiraTema => DustID.BlueTorch;
    protected override bool VoaSempre => false;
    protected override float EscalaArte => Esc;

    // pontos medidos na folha: a lanterna que faz de cabeça, a mão das correntes e o molho de chaves na cintura
    Vector2 Farol => Fase == 1 ? Ponto(16, -42) : Fase == 2 ? Ponto(20, -31) : Ponto(20, -33);
    Vector2 Mao => Fase == 1 ? Ponto(40, 4) : Fase == 2 ? Ponto(38, 2) : Ponto(35, 2);
    Vector2 Molho => Ponto(8, 18);
    public override Vector2 OrigemDoLaser => Mao;   // as correntes saem da mão
    protected override Vector2[] PontosDeAtaque => new[] { Farol, Mao, Molho };

    protected override float Rastro => Estado == Assombrar ? 0.8f : 0f;
    protected override float EscalaTiro => Porte.Tiro(Esc);
    protected override float NucleoContato => 0.5f;
    protected override bool PisaNoAr => true;
    protected override float Folga => NPC.height * 0.5f + 170f;
    protected override bool GolpeDeCorpo => Estado == Assombrar && NPC.velocity.Length() > 10f;
    protected override Vector2 Desvio
    {
        get
        {
            if (Fase == 3) return new Vector2(0f, (float)Math.Sin(Main.GameUpdateCount * 0.05f) * 8f);
            var (a, dy) = Fase == 1 ? (CaixaA1, CaixaDy1) : (CaixaA2, CaixaDy2);
            return new Vector2(0f, NPC.height / 2f - (dy + a / 2f) * Esc + Balanco);
        }
    }

    public override void SetDefaults()
    {
        base.SetDefaults();
        Caixa(1);
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath6;
        NPC.value = Item.buyPrice(gold: 14);
    }

    void Caixa(int fase)
    {
        Vector2 pe = NPC.Bottom;
        float l = fase == 1 ? CaixaL1 : fase == 2 ? CaixaL2 : CaixaL3;
        float a = fase == 1 ? CaixaA1 : fase == 2 ? CaixaA2 : CaixaA3;
        NPC.width = (int)(l * 0.65f * Esc);
        NPC.height = (int)(a * 0.78f * Esc);
        if (pe != Vector2.Zero) NPC.Bottom = pe;
    }

    // do quadro 8 em diante o F2Fechadura perde a aura azul e volta a parecer a fase 1
    protected override bool QuadroRuim(int i) => Em(i, F2Fechadura, 8, 16);
    protected override Anim IdleDaFase(int f) => f == 1 ? F1Andar : f == 2 ? F2Idle : F3Idle;

    // caminhada feita no código (tools/pernas_carcereiro.py): as pernas da armadura recortadas da própria arte e animadas.
    // Na fase 3 ele é um espectro sem pernas e flutua.
    static readonly Anim F1Passo = new(124, 8), F2Passo = new(132, 8);
    // quatro quadros por pisada, no mesmo ritmo das pisadas (ver Passos)
    int TicksPasso => (int)MathHelper.Clamp((float)Math.Round(17.5f / Math.Max(0.6f, Math.Abs(NPC.velocity.X))), 2, 8);

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Andar : Fase == 2 ? F2Idle : F3Idle;
        Anim golpe = Fase == 1 ? F1Corrente : Fase == 2 ? F2Fechadura : F3Prisao;
        bool anda = Math.Abs(NPC.velocity.X) > 0.6f;
        return (int)Estado switch
        {
            Correntes => (Fase == 1 ? F1Corrente : golpe, 4, false),
            Chaves or Lanterna => (golpe, 3, false),
            Fechadura or Gaiola => (Fase == 1 ? F1Corrente : Fase == 2 ? F2Fechadura : F3Prisao, 4, false),
            Prisao or Assombrar => (F3Prisao, 4, true),
            Atordoado => (idle, 12, true),
            Grilhoes => (golpe, 4, false),
            Molho_ => (golpe, 3, true),
            Salto => (idle, 6, true),
            _ => Fase < 3 && anda && NoPiso ? (Fase == 1 ? F1Passo : F2Passo, TicksPasso, true) : (idle, Fase == 1 ? 14 : 7, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(12f);
        Caixa(nova);
        if (nova == 3) NPC.defense = DefesaBase - 8;
        ChamarPrisioneiros(2);
    }

    protected override void AoTransicionar(int t)
    {
        if (Fase < 2) { PisoVirtual(Alvo); NPC.velocity.X *= 0.9f; }
        if (t == 1) Tocar("golpe3", 1.1f, -0.3f);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(12f);
            Anel(NPC.Center, 16, 6f, 24, 136, Chave, Main.rand.NextFloat(), 1.4f);
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.BlueTorch, 0, -3f, 0, default, 1.8f).noGravity = true;
    }

    protected override void AoMorrerAnim(int t)
    {
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.BlueTorch, Main.rand.NextFloat(-4, 4), Main.rand.NextFloat(-5, 1), 0, default, 2f).noGravity = true;
        if (t == DuracaoMorte - 10) { Tremor(16f); Explosao(NPC.Center, 110f * Esc, 0); }
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Estado == Atordoado) modifiers.FinalDamage *= 1.25f;
    }

    // chamada quando uma fechadura quebra
    public void Atordoar()
    {
        if (Estado == Transicao || Estado == Morrendo) return;
        Mudar(Atordoado);
        Tocar("dano", 1.2f, 0.2f);
        Tremor(8f);
    }

    static readonly int Chave = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);
    static readonly int Chama = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2);

    void ChamarPrisioneiros(int n)
    {
        int tipo = ModContent.NPCType<PrisioneiroFugitivo>();
        for (int k = 0; k < n; k++) Chamar(tipo, 3, Main.rand.NextFloat(MathHelper.TwoPi));
    }

    int Fechaduras(int jogador)
    {
        int tipo = ModContent.NPCType<FechaduraVeu>(), c = 0;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == tipo && (int)n.ai[1] == jogador) c++;
        }
        return c;
    }

    void Grade(Vector2 de, float ang, int aviso, int duracao, float comp, int cor = 2)
    {
        if (!Servidor) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), de, new Vector2(0f, aviso), ModContent.ProjectileType<ProjLaser>(),
            Escala.Proj(30), 0f, Main.myPlayer, comp, ang, AjudaV3.Pacote(cor, -1, duracao));
    }

    // gigante: pisa no chão imaginário do ChefeBase em vez de colidir com os blocos
    void Chao() => PisoVirtual(Alvo);

    // na fase 3 ele voa como fantasma; antes disso anda
    void Mover(Player alvo, float vel, int dir, bool noChao)
    {
        if (Fase == 3)
        {
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            Vector2 quer = alvo.Center + new Vector2((float)Math.Sin(Main.GameUpdateCount * 0.02f) * 320f, -200f);
            Voar(quer, vel * 2.4f, 0.07f);
            NPC.spriteDirection = -dir;
            return;
        }
        Chao();
        NPC.direction = dir;
        NPC.spriteDirection = -dir;
        if (Math.Abs(alvo.Center.X - NPC.Center.X) < NPC.width * 0.3f) vel *= 0.25f;
        NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * vel, 0.07f);
        Passos();
    }

    // passos pesados: o corpo sobe e desce e balança, e cada pisada levanta poeira e treme um pouco a tela
    float passo, Balanco;
    void Passos()
    {
        float v = Math.Abs(NPC.velocity.X);
        if (!NoPiso || v < 0.5f) { Balanco *= 0.8f; NPC.rotation *= 0.8f; return; }
        float antes = (float)Math.Sin(passo);
        passo += v * 0.045f;
        float s = (float)Math.Sin(passo);
        // as pernas agora andam de verdade nos quadros: o corpo só sobe e desce um pouco
        Balanco = -Math.Abs(s) * 1.5f * Esc;
        NPC.rotation *= 0.8f;
        if (Math.Sign(antes) != Math.Sign(s))
        {
            Tremor(2.5f);
            Tocar("golpe1", 0.35f, -0.7f);
            if (!Main.dedServ)
                for (int i = 0; i < 6; i++)
                    Dust.NewDustPerfect(NPC.Bottom + new Vector2(Main.rand.NextFloat(-NPC.width * 0.4f, NPC.width * 0.4f), -4f), DustID.Smoke,
                        new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-2f, -0.5f)), 120, default, 1.6f);
        }
    }

    // achata antes do salto, estica no ar e achata de novo ao cair
    protected override Vector2 Esticar
    {
        get
        {
            if (Estado == Salto)
            {
                int t = (int)Timer;
                if (t < 16) { float k = t / 16f; return new Vector2(1f + 0.14f * k, 1f - 0.16f * k); }
                if (!NoPiso) return new Vector2(0.9f, 1.12f);
            }
            if (aterrissou > 0) { float k = aterrissou / 10f; return new Vector2(1f + 0.18f * k, 1f - 0.2f * k); }
            return Vector2.One;
        }
    }
    int aterrissou;

    // ---- 0.7.5: rede de correntes (queda), grilhões sob os pés e o fantasma que atravessa paredes
    const float RaioRede = 300f, AlturaRede = 190f;
    const int RedeAviso = 26, GrilhaoAviso = 30;
    Vector2 redeC;
    int redeFecha = -1;
    uint redeTique;
    readonly Vector2[] grilhao = new Vector2[4];
    readonly uint[] grilhaoFecha = new uint[4];
    Vector2 fantE, fantX, fantSaida;

    // prende os pés: não anda nem pula por um tempo
    static void Prender(Player p, int ticks)
    {
        if (!p.HasBuff(BuffID.Webbed))
            CombatText.NewText(p.getRect(), new Color(170, 230, 255), Gerados.Textos.Pt ? "Preso!" : "Caught!", true);
        p.AddBuff(BuffID.Webbed, ticks);
    }

    // escolhe a parede por onde o fantasma vai passar: a mais perto do jogador na altura dele (alterna os lados a cada
    // volta). fantE = onde ele entra (um pouco acima, dentro da parede), fantX = onde ele espera para sair, fantSaida = a face.
    void AcharParede(Player alvo, int volta)
    {
        Vector2 p = alvo.Center;
        float[] face = { float.NaN, float.NaN };
        for (int l = 0; l < 2; l++)
        {
            int lado = l == 0 ? -1 : 1;
            for (float d = 120f; d < 900f; d += 16f)
            {
                float x = p.X + lado * d;
                if (Collision.SolidCollision(new Vector2(x - 8f, p.Y - 24f), 16, 48)) { face[l] = x; break; }
            }
        }
        int esc = volta % 2;
        if (float.IsNaN(face[esc])) esc = 1 - esc;
        if (!float.IsNaN(face[esc]))
        {
            int lado = esc == 0 ? -1 : 1;
            fantSaida = new Vector2(face[esc], p.Y - 10f);
            fantX = fantSaida + new Vector2(lado * 70f, 0f);
            Vector2 cima = fantX + new Vector2(lado * 30f, -260f);
            fantE = Collision.SolidCollision(cima - new Vector2(8f), 16, 16) ? cima : fantX;
        }
        else
        {
            // sem parede: entra no chão de um lado e sai de baixo, na diagonal
            int lado = volta % 2 == 0 ? -1 : 1;
            float chao = UtilV2.Chao(new Vector2(p.X + lado * 380f, p.Y - 20f), 30);
            fantSaida = new Vector2(p.X + lado * 380f, chao);
            fantX = fantSaida + new Vector2(0f, 90f);
            fantE = fantX + new Vector2(lado * 260f, 0f);
        }
    }

    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        uint agora = Main.GameUpdateCount;
        Color corR = new Color(170, 230, 255);
        // a rede: abre em leque sobre o chão, pisca antes de fechar e depois fica um pouco, apagando
        if (redeTique > 0 && agora < redeTique + 50 && agora + RedeAviso + 2 > redeTique)
        {
            bool fechada = agora >= redeTique;
            float abre = fechada ? 1f : MathHelper.Clamp(1f - (redeTique - agora) / (float)RedeAviso, 0.15f, 1f);
            float a = fechada ? 1f - (agora - redeTique) / 50f : 0.35f + 0.35f * (float)Math.Sin(agora * 0.6f);
            float rx = RaioRede * abre, ry = AlturaRede * abre;
            Color c = corR * a;
            // fios verticais da cúpula e anéis horizontais, como uma rede de correntes
            for (int i = -6; i <= 6; i++)
            {
                float fx = i / 6f;
                Vector2 b0 = redeC + new Vector2(fx * rx, 0f);
                Vector2 b1 = redeC + new Vector2(fx * rx * 0.25f, -ry * (float)Math.Sqrt(Math.Max(0f, 1f - fx * fx)));
                CorrenteLinha(b0, b1, c);
            }
            for (int j = 1; j <= 3; j++)
            {
                float h = j / 4f;
                Vector2 ant = Vector2.Zero;
                for (int i = 0; i <= 16; i++)
                {
                    float ang = MathHelper.Pi * i / 16f;
                    Vector2 q = redeC + new Vector2((float)Math.Cos(ang) * rx * (1f - h * 0.75f), -(float)Math.Sin(ang) * ry * h * 1.3f - ry * h * 0.2f);
                    if (i > 0) CorrenteLinha(ant, q, c);
                    ant = q;
                }
            }
            if (!fechada) Vfx.Anel(redeC, corR, rx, 0.4f * a);
        }
        // grilhões: argola de luz no chão que se fecha
        for (int i = 0; i < grilhao.Length; i++)
        {
            uint f = grilhaoFecha[i];
            if (f == 0 || agora > f + 24 || agora + GrilhaoAviso + 2 < f) continue;
            bool fechou = agora >= f;
            float k = fechou ? 1f - (agora - f) / 24f : 1f - (f - agora) / (float)GrilhaoAviso;
            float r = fechou ? 22f : 70f - 46f * k;
            float a = fechou ? k : 0.4f + 0.4f * (float)Math.Sin(agora * 0.7f + i);
            Vector2 c = grilhao[i] - new Vector2(0f, 12f);
            Vfx.Anel(c, corR, r, a);
            Vfx.Glow(c, corR, r * 1.4f, 0.3f * a);
            for (int s2 = -1; s2 <= 1; s2 += 2)
                CorrenteLinha(c + new Vector2(s2 * r, 0f), c + new Vector2(s2 * r * 0.5f, -r * 0.9f), corR * a);
        }
    }

    // um trecho de corrente: elos curtos alternados com brilho
    static void CorrenteLinha(Vector2 a, Vector2 b, Color c)
    {
        float l = Vector2.Distance(a, b);
        if (l < 1f) return;
        Vector2 d = (b - a) / l;
        for (float s = 0; s < l; s += 14f)
        {
            ArteChefe.Linha(a + d * s, a + d * Math.Min(l, s + 9f), c, 3f);
            ArteChefe.Linha(a + d * s, a + d * Math.Min(l, s + 9f), Vfx.Soma(c, 0.5f), 7f);
        }
    }

    void Parar()
    {
        if (Fase == 3) NPC.velocity *= 0.9f;
        else NPC.velocity.X *= 0.85f;
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        int dir = alvo.Center.X > NPC.Center.X ? 1 : -1;
        bool noChao = NoPiso;
        float dist = Vector2.Distance(alvo.Center, NPC.Center);
        Lighting.AddLight(NPC.Center, 0.4f, 0.75f, 1f);
        if (aterrissou > 0) aterrissou--;
        if (Fase == 3) { NPC.noGravity = true; NPC.noTileCollide = true; }
        if (Estado != Assombrar) NPC.alpha = Math.Max(0, NPC.alpha - 20);

        // longe demais: atravessa as paredes da masmorra como fantasma até o jogador
        if (Servidor && Estado == Andar && Fase < 3 && dist > 1700f)
        {
            NPC.Center = alvo.Center + new Vector2(-dir * 560f, -200f);
            NPC.velocity = Vector2.Zero;
            NPC.netUpdate = true;
            if (!Main.dedServ)
                for (int i = 0; i < 30; i++) Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.BlueTorch, 0, 0, 0, default, 2f).noGravity = true;
        }

        switch ((int)Estado)
        {
            case Andar:
            {
                Mover(alvo, (Fase == 1 ? 3.4f : Fase == 2 ? 4f : 4.6f) * R, dir, noChao);
                int espera = Fase == 1 ? 70 : Fase == 2 ? 54 : 40;
                if (Servidor && t > espera / R && (Fase == 3 || noChao))
                {
                    bool podeTrancar = Fase >= 2 && Fechaduras(NPC.target) < (Fase == 2 ? 2 : 3);
                    int g = Fase switch
                    {
                        1 => Sortear(Correntes, Chaves, Lanterna, Salto, Grilhoes, Molho_),
                        2 => Sortear(Correntes, Chaves, podeTrancar ? Fechadura : Lanterna, Gaiola, Salto, Grilhoes, Molho_),
                        _ => Sortear(Prisao, Assombrar, podeTrancar ? Fechadura : Correntes, Gaiola, Grilhoes, Molho_),
                    };
                    NPC.localAI[2] = 0;
                    Mudar(g);
                }
                break;
            }
            case Correntes:
            {
                // lança correntes de luz; quem é pego fica preso a ele e é puxado para um golpe da lanterna
                Parar();
                NPC.spriteDirection = -dir;
                int n = Fase;
                if (t == 10)
                {
                    float ang = (alvo.Center + alvo.velocity * 8f - NPC.Center).ToRotation();
                    NPC.localAI[0] = ang;
                    for (int i = 0; i < n; i++) Aviso(Mao, 900f, ang + (i - (n - 1) / 2f) * 0.3f, 2);
                    Tocar("golpe1", 0.9f, -0.1f);
                    NPC.netUpdate = true;
                }
                if (t == 26 && Servidor)
                    for (int i = 0; i < n; i++)
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), Mao, (NPC.localAI[0] + (i - (n - 1) / 2f) * 0.3f).ToRotationVector2() * 24f * R,
                            ModContent.ProjectileType<ProjCorrente>(), Escala.Proj(26), 0f, Main.myPlayer, NPC.whoAmI, 2, 110);
                if (t == 56)
                {
                    var e = alvo.GetModPlayer<EfeitosV3Player>();
                    if (e.PresoTempo > 0 && e.PresoNPC == NPC.whoAmI)
                    {
                        Tocar("golpe2");
                        if (Servidor)
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, new Vector2(1f, 0f), ModContent.ProjectileType<ProjCorte>(),
                                Escala.Proj(34), 0f, Main.myPlayer, NPC.width * 0.5f + 300f, (alvo.Center - NPC.Center).ToRotation(), AjudaV3.Pacote(2, NPC.whoAmI));
                    }
                }
                if (t > 80) Mudar(Andar);
                break;
            }
            case Chaves:
            {
                // chaves giratórias que param no ar e voltam no jogador
                Parar();
                NPC.spriteDirection = -dir;
                if (t == 12 || t == 32 || t == 52)
                {
                    Tocar("golpe2", 0.8f, 0.3f);
                    Leque(Molho, alvo.Center, 5 + Fase, MathHelper.ToRadians(80), 10f * R, 24, 136 + t % 8, Chave | ProjChefe.Gira | ProjChefe.Para, 1.5f);
                }
                if (t > 76) Mudar(Andar);
                break;
            }
            case Fechadura:
            {
                // uma fechadura voa até o jogador e tranca um acessório; prisioneiros fogem com chaves
                Parar();
                NPC.spriteDirection = -dir;
                if (t == 20)
                {
                    Tocar("golpe3", 1f, 0.1f);
                    if (Servidor)
                    {
                        int tipo = ModContent.NPCType<FechaduraVeu>();
                        int vaga = Fechaduras(NPC.target);
                        NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, tipo, 0, NPC.whoAmI, NPC.target, 0, vaga);
                    }
                    ChamarPrisioneiros(1);
                    Anel(Molho, 10, 6f * R, 22, 136, Chave | ProjChefe.Gira, Main.rand.NextFloat(), 1.3f);
                }
                if (t > 60) Mudar(Andar);
                break;
            }
            case Gaiola:
            {
                // gaiola de luz em volta do jogador; ele atira chaves e chamas para dentro
                Parar();
                NPC.spriteDirection = -dir;
                if (t == 6)
                {
                    Tocar("golpe4", 1f, 0f);
                    float m = 250f;
                    Vector2 c = alvo.Center;
                    NPC.localAI[0] = c.X;
                    NPC.localAI[1] = c.Y;
                    Grade(c + new Vector2(-m, -m), 0f, 40, 130, m * 2f);
                    Grade(c + new Vector2(-m, m), 0f, 40, 130, m * 2f);
                    Grade(c + new Vector2(-m, -m), MathHelper.PiOver2, 40, 130, m * 2f);
                    Grade(c + new Vector2(m, -m), MathHelper.PiOver2, 40, 130, m * 2f);
                    NPC.netUpdate = true;
                }
                if (t >= 60 && t < 170 && t % (Fase == 3 ? 10 : 14) == 0)
                {
                    Vector2 centro = new(NPC.localAI[0], NPC.localAI[1]);
                    float a = Main.rand.NextFloat(MathHelper.TwoPi);
                    Vector2 de = centro + a.ToRotationVector2() * 420f;
                    Atirar(de, (alvo.Center - de).SafeNormalize(Vector2.UnitY) * 9f * R, 24, t % 28 == 0 ? 136 + t % 8 : 97 + t % 7,
                        t % 28 == 0 ? Chave | ProjChefe.Gira : Chama, 1.4f);
                }
                if (t > 180) Mudar(Andar);
                break;
            }
            case Prisao:
            {
                // grades de luz descem do céu; só uma passagem por vez
                NPC.velocity *= 0.9f;
                NPC.spriteDirection = -dir;
                if (t == 10 || t == 60 || t == 110)
                {
                    Tocar("golpe3", 1f, t / 200f);
                    int brecha = Main.rand.Next(-2, 3);
                    for (int k = -6; k <= 6; k++)
                    {
                        if (k == brecha) continue;
                        float x = alvo.Center.X + k * 150f + (t == 60 ? 75f : 0f);
                        Grade(new Vector2(x, alvo.Center.Y - 900f), MathHelper.PiOver2, 36, 34, 1800f);
                    }
                    if (!Main.dedServ)
                        for (int i = 0; i < 20; i++)
                        {
                            float bx = alvo.Center.X + brecha * 150f + (t == 60 ? 75f : 0f);
                            Dust.NewDustPerfect(new Vector2(bx, alvo.Center.Y + Main.rand.NextFloat(-300f, 300f)), DustID.GoldFlame, Vector2.Zero, 0, default, 1.4f).noGravity = true;
                        }
                }
                if (t > 160) Mudar(Andar);
                break;
            }
            case Lanterna:
            {
                // gira a lanterna duas vezes, soltando chamas fantasmas
                Parar();
                if (t == 2) { NPC.spriteDirection = -dir; NPC.localAI[0] = (alvo.Center - NPC.Center).ToRotation(); NPC.netUpdate = true; }
                if (t == 14 || t == 34)
                {
                    Tocar("golpe2", 1f, t == 14 ? 0f : 0.2f);
                    if (Servidor)
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, new Vector2(t == 14 ? 1f : -1f, 0f), ModContent.ProjectileType<ProjCorte>(),
                            Escala.Proj(32), 0f, Main.myPlayer, NPC.width * 0.5f + 280f, NPC.localAI[0], AjudaV3.Pacote(2, NPC.whoAmI));
                    Leque(Farol, alvo.Center, 5, 0.9f, 9f * R, 22, 97 + t % 7, Chama, 1.3f);
                    if (Fase == 1) NPC.velocity.X = dir * 7f;
                }
                if (t > 56) Mudar(Andar);
                break;
            }
            case Assombrar:
            {
                // o fantasma entra numa parede perto do jogador, corre por dentro dela (só um vulto) e sai de dentro investindo
                // através da arena, soltando chaves. Sem parede por perto, ele usa o chão. Três vezes.
                int ciclo = (int)(64 / R);
                int k = t % ciclo;
                if (k == 1)
                {
                    AcharParede(alvo, t / ciclo);
                    NPC.netUpdate = true;
                }
                if (k < 22)
                    NPC.velocity = Vector2.Lerp(NPC.velocity, (fantE - NPC.Center).SafeNormalize(Vector2.Zero) * Math.Min(20f, Vector2.Distance(fantE, NPC.Center) / 6f + 2f), 0.2f);
                else if (k < 36)
                {
                    // por dentro da parede, até a saída
                    NPC.velocity = (fantX - NPC.Center) / Math.Max(1, 36 - k);
                    if (!Main.dedServ && k % 3 == 0)
                        for (int i = 0; i < 4; i++)
                            Dust.NewDustPerfect(fantSaida + Main.rand.NextVector2Circular(30f, 60f), DustID.Stone, Main.rand.NextVector2Circular(2f, 2f), 0, default, 1.3f);
                    if (k == 26)
                    {
                        Aviso(fantSaida, 1300f, (alvo.Center - fantSaida).ToRotation(), 2);
                        Tocar("golpe2", 0.8f, -0.4f);
                    }
                }
                else if (k == 36)
                {
                    NPC.velocity = (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 28f * R;
                    NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
                    Tocar("golpe1", 1f, 0.2f);
                    Tremor(10f);
                    if (!Main.dedServ)
                        for (int i = 0; i < 24; i++)
                            Dust.NewDustPerfect(fantSaida + Main.rand.NextVector2Circular(40f, 70f), i % 2 == 0 ? DustID.Stone : DustID.BlueTorch,
                                NPC.velocity.SafeNormalize(Vector2.UnitX).RotatedByRandom(0.8f) * Main.rand.NextFloat(3f, 9f), 0, default, 1.6f);
                }
                else if (k > 36 && k < 54)
                {
                    if (k % 4 == 0) Atirar(NPC.Center, new Vector2(0f, Main.rand.NextBool() ? 4f : -4f), 22, 136 + k % 8, Chave | ProjChefe.Gira, 1.3f);
                }
                else if (k >= 54) NPC.velocity *= 0.85f;
                // dentro dos blocos ele é só um vulto
                bool dentro = Collision.SolidCollision(NPC.Center - new Vector2(10f), 20, 20);
                NPC.alpha = dentro ? Math.Min(190, NPC.alpha + 30) : Math.Max(40, NPC.alpha - 30);
                if (t >= ciclo * 3) Mudar(Andar);
                break;
            }
            case Salto:
            {
                // agacha, salta e cai em cima do jogador; ao cair joga uma rede de correntes em volta, que se fecha pouco depois
                // e prende os pés de quem ainda estiver dentro. Aproveita e joga chaves no preso.
                if (t < 16)
                {
                    Chao();
                    NPC.velocity.X *= 0.75f;
                    NPC.spriteDirection = -dir;
                    redeFecha = -1;
                    if (t == 4) Aviso(new Vector2(alvo.Center.X, UtilV2.Chao(alvo.Center - new Vector2(0, 40f))), 600f, -MathHelper.PiOver2, 2);
                }
                else if (t == 16)
                {
                    float dx = alvo.Center.X + alvo.velocity.X * 14f - NPC.Center.X;
                    NPC.velocity = new Vector2(MathHelper.Clamp(dx / 30f, -21f, 21f), -18f);
                    Tocar("golpe3", 1f, 0.1f);
                    NPC.netUpdate = true;
                }
                else if (redeFecha < 0)
                {
                    bool pousou = PisoVirtual(alvo, 0.85f);
                    if (!pousou && t % 6 == 0) Atirar(Molho, new Vector2(Main.rand.NextFloat(-2f, 2f), 6f), 24, 136 + t % 8, Chave | ProjChefe.Gira, 1.3f);
                    if (t > 22 && pousou)
                    {
                        aterrissou = 10;
                        Tocar("golpe1", 1.2f, -0.3f);
                        Tremor(16f);
                        NPC.velocity.X = 0f;
                        // a queda em cima
                        Explosao(NPC.Bottom - new Vector2(0, 30f), NPC.width * 0.7f, 40);
                        // a rede: abre em volta dele e fecha depois do aviso
                        redeC = new Vector2(NPC.Center.X, NPC.Bottom.Y - 4f);
                        redeFecha = t + RedeAviso;
                        redeTique = Main.GameUpdateCount + RedeAviso;
                        Tocar("golpe2", 1f, -0.1f);
                        for (int i = 0; i < 4; i++)
                            Atirar(Molho, new Vector2((i - 1.5f) * 4f, -Main.rand.NextFloat(6f, 9f)), 20, 136 + i, Chave | ProjChefe.Gira | ProjChefe.Gravidade, 1.2f);
                    }
                    else if (t > 200) Mudar(Andar);
                }
                else
                {
                    Chao();
                    NPC.velocity.X *= 0.8f;
                    if (t == redeFecha)
                    {
                        Tocar("golpe3", 1.1f, -0.2f);
                        Tremor(8f);
                        Vfx.Choque(redeC, CorTema, RaioRede * 2f, 18);
                        if (!Main.dedServ)
                        {
                            Player lp = Main.LocalPlayer;
                            if (!lp.dead && Math.Abs(lp.Center.X - redeC.X) < RaioRede && lp.Bottom.Y > redeC.Y - AlturaRede && lp.Bottom.Y < redeC.Y + 60f)
                                Prender(lp, 80);
                        }
                    }
                    if (t == redeFecha + 18)
                        Leque(Molho, alvo.Center, 7, 0.8f, 10f * R, 24, 136 + t % 8, Chave | ProjChefe.Gira, 1.3f);
                    if (t > redeFecha + 46)
                    {
                        redeFecha = -1;
                        NPC.localAI[2]++;
                        if (NPC.localAI[2] >= (Fase == 2 ? 2 : 1)) Mudar(Andar);
                        else Mudar(Salto, 4);
                    }
                }
                break;
            }
            case Grilhoes:
            {
                // grilhões sob os pés: uma argola de luz marca onde o jogador pisa (no chão ou no ar) e se fecha pouco depois;
                // quem não saiu de cima fica preso 1 s. Três marcas seguidas, quatro da fase 2 em diante.
                Parar();
                NPC.spriteDirection = -dir;
                if (t == 1) Tocar("golpe2", 1f, -0.2f);
                int n = Fase == 1 ? 3 : 4;
                int passo = (int)(26 / R);
                for (int i = 0; i < n; i++)
                {
                    int marca = 12 + i * passo;
                    if (t == marca)
                    {
                        Vector2 pe = alvo.Bottom + new Vector2(alvo.velocity.X * 4f, 0f);
                        float chao = UtilV2.Chao(pe - new Vector2(0f, 8f), 5);
                        if (chao - pe.Y < 64f) pe.Y = chao;
                        grilhao[i] = pe;
                        grilhaoFecha[i] = Main.GameUpdateCount + GrilhaoAviso;
                        Tocar("golpe1", 0.7f, 0.4f);
                    }
                    if (t == marca + GrilhaoAviso)
                    {
                        Tocar("golpe3", 0.8f, 0.3f);
                        Explosao(grilhao[i] - new Vector2(0f, 20f), 56f, 24);
                        if (!Main.dedServ)
                        {
                            Player lp = Main.LocalPlayer;
                            if (!lp.dead && Math.Abs(lp.Center.X - grilhao[i].X) < 54f && Math.Abs(lp.Bottom.Y - grilhao[i].Y) < 60f)
                                Prender(lp, 60);
                        }
                    }
                }
                if (t == 30 || t == 70) Leque(Mao, alvo.Center, 3, 0.4f, 10f * R, 24, 97 + t % 7, Chama, 1.3f);
                if (t > 12 + n * passo + GrilhaoAviso + 10) Mudar(Andar);
                break;
            }
            case Molho_:
            {
                // gira o molho de chaves: avança três vezes girando, com um arco de luz e chaves espalhadas a cada volta
                int ciclo = (int)(34 / R);
                int k = t % ciclo;
                if (Fase < 3) Chao();
                if (k == 1)
                {
                    NPC.spriteDirection = -dir;
                    Aviso(NPC.Center, 600f, dir > 0 ? 0f : MathHelper.Pi, 2);
                }
                if (k == 10)
                {
                    NPC.velocity.X = dir * 16f * R;
                    if (Fase == 3) NPC.velocity.Y = (alvo.Center.Y - NPC.Center.Y) / 22f;
                    Tocar("golpe2", 1f, 0.2f + t / 300f);
                    Corte(NPC.Center, NPC.width * 0.5f + 230f, dir > 0 ? 0f : MathHelper.Pi, 2, t / ciclo % 2 == 0 ? 1 : -1, NPC.whoAmI, 32);
                    Anel(Molho, 8 + Fase * 2, 6.5f * R, 22, 136, Chave | ProjChefe.Gira, Main.rand.NextFloat(), 1.3f);
                }
                if (k > 10) NPC.velocity.X *= 0.9f;
                if (t >= ciclo * 3) Mudar(Andar);
                break;
            }
            case Atordoado:
            {
                Parar();
                if (!Main.dedServ && t % 5 == 0)
                    Dust.NewDustPerfect(NPC.Top + new Vector2(Main.rand.NextFloat(-30f, 30f), 0f), DustID.GoldFlame, new Vector2(0, -1.5f), 0, default, 1.4f).noGravity = true;
                if (t > 70) Mudar(Andar);
                break;
            }
        }
    }

    public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        // corrente de luz até o jogador preso
        if (Main.dedServ) return;
        Player p = Main.LocalPlayer;
        var e = p.GetModPlayer<EfeitosV3Player>();
        if (e.PresoTempo <= 0 || e.PresoNPC != NPC.whoAmI) return;
        Vector2 a = NPC.Center, b = p.Center;
        float l = Vector2.Distance(a, b);
        Vector2 dir = (b - a).SafeNormalize(Vector2.UnitX);
        Color c = new(140, 220, 255);
        ArteChefe.Linha(a, b, c * 0.3f, 8f);
        for (float s = 0; s < l; s += 14f)
            ArteChefe.Linha(a + dir * s, a + dir * Math.Min(l, s + 9f), ((int)(s / 14f)) % 2 == 0 ? Color.White * 0.9f : c, 4f);
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaCarcereiro>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Carcereiro(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(CarcereiroDoVeu));
}

// Fechadura do Véu: voa até o jogador e tranca um acessório; depois ronda o carcereiro. Quebrá-la devolve o acessório.
// ai[0] = carcereiro, ai[1] = jogador, ai[2] = 0 voando / 1 trancou, ai[3] = vaga
public class FechaduraVeu : ModNPC
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = NPC.height = 46;
        NPC.lifeMax = 3000;
        NPC.damage = 0;
        NPC.defense = 20;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.Item37;
        NPC.aiStyle = -1;
        NPC.dontCountMe = true;
        NPC.npcSlots = 0f;
        NPC.value = 0;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(3000 * Escala.Vida * 0.8f);
    }

    bool PegarChefe(out NPC c)
    {
        c = default;
        int i = (int)NPC.ai[0];
        if (i < 0 || i >= Main.maxNPCs) return false;
        c = Main.npc[i];
        return c.active && c.type == ModContent.NPCType<CarcereiroDoVeu>();
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

    public override void AI()
    {
        if (!PegarChefe(out NPC c)) { NPC.active = false; return; }
        Player p = Main.player[Math.Clamp((int)NPC.ai[1], 0, Main.maxPlayers - 1)];
        if (!p.active || p.dead) { NPC.active = false; return; }
        NPC.localAI[0]++;
        int t = (int)NPC.localAI[0];
        if (NPC.ai[2] < 1f)
        {
            NPC.dontTakeDamage = true;
            Vector2 v = (p.Center - NPC.Center).SafeNormalize(Vector2.Zero) * 13f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, v, 0.12f);
            if ((NPC.Distance(p.Center) < 50f || t > 240) && Main.netMode != NetmodeID.MultiplayerClient)
            {
                NPC.ai[2] = 1f;
                NPC.netUpdate = true;
            }
        }
        else
        {
            NPC.dontTakeDamage = c.dontTakeDamage;
            float ang = NPC.ai[3] * MathHelper.TwoPi / 3f + t * 0.02f;
            Vector2 quer = c.Center + ang.ToRotationVector2() * 170f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.12f, 0.2f);
        }
        Lighting.AddLight(NPC.Center, 0.4f, 0.75f, 1f);
    }

    public override void OnKill()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (PegarChefe(out NPC c) && c.ModNPC is CarcereiroDoVeu cv) cv.Atordoar();
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        int n = NPC.life <= 0 ? 30 : 4;
        for (int i = 0; i < n; i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, hit.HitDirection * 2f, -2f, 0, default, 1.4f).noGravity = true;
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        float pulso = 0.8f + 0.2f * (float)Math.Sin(NPC.localAI[0] * 0.15f);
        if (NPC.ai[2] >= 1f)
        {
            Player p = Main.player[Math.Clamp((int)NPC.ai[1], 0, Main.maxPlayers - 1)];
            Vector2 a = NPC.Center, b = p.Center;
            float l = Vector2.Distance(a, b);
            Vector2 dir = (b - a).SafeNormalize(Vector2.UnitX);
            for (float s = 0; s < l; s += 22f)
                ArteChefe.Linha(a + dir * s, a + dir * Math.Min(l, s + 8f), new Color(255, 220, 130) * 0.5f, 2f);
        }
        UtilV2.Brilho(NPC.Center, 34f, new Color(255, 220, 130) * (0.5f * pulso));
        Texture2D t = ArteChefe.P(140);
        // a chave da fechadura também fica de dente apontado para o jogador dela
        Player dono = Main.player[Math.Clamp((int)NPC.ai[1], 0, Main.maxPlayers - 1)];
        float giro = (dono.Center - NPC.Center).ToRotation() + ArteChefe.GiroDaChave(140);
        spriteBatch.Draw(t, NPC.Center - screenPos, null, Color.White * pulso, giro, t.Size() / 2f, 2.4f, SpriteEffects.None, 0f);
        return false;
    }
}

// Prisioneiro fugitivo: fantasma que foge pela arena com uma chave; derrubado, solta a Chave do Véu.
public class PrisioneiroFugitivo : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/CarcereiroDoVeu/CarcereiroDoVeuLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<CarcereiroDoVeu>();
    protected override int Poeira => DustID.BlueTorch;
    protected override float EscalaArte => Porte.Lacaio(CarcereiroDoVeu.Esc);

    public override void SetDefaults()
    {
        NPC.width = 48; NPC.height = 54;
        NPC.lifeMax = 900; NPC.damage = 40; NPC.defense = 14;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.5f;
        NPC.HitSound = SoundID.NPCHit54; NPC.DeathSound = SoundID.NPCDeath52;
        NPC.aiStyle = -1;
        NPC.alpha = 60;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC c = Chefe;
        NPC.ai[2]++;
        // foge do carcereiro mas fica por perto do jogador, num vaivém nervoso
        float ang = NPC.ai[1] + NPC.ai[2] * 0.02f + (float)Math.Sin(NPC.ai[2] * 0.11f) * 0.6f;
        Vector2 quer = p.Center + ang.ToRotationVector2() * 360f;
        Vector2 foge = (NPC.Center - c.Center).SafeNormalize(Vector2.Zero) * 3f;
        NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.04f + foge, 0.1f);
        NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
        if (NPC.ai[2] % 90 == 0) { Atacando = true; quadroAtaque = 0; }
        Lighting.AddLight(NPC.Center, 0.3f, 0.6f, 0.9f);
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<Itens.ChaveDoVeu>()));
    }
}
