using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaCoroDeQuartzo;

namespace Ruptura.Content.NPCs.Chefes.CoroDeQuartzo;

// Coro de Quartzo (chefe 2): luta de ritmo. Tudo acontece na batida: notas, ondas que só ferem no tempo forte
// (atravesse no tempo fraco), rugido de órgão e a explosão do núcleo.
// 0.7.3 (golpes só dele): o anel que se fechava virou o Cânone (cada desenho de notas se repete uma batida depois, do
// lado oposto). Os cristais cantores não protegem mais: eles seguram o compasso. Com um a menos some o Cânone; sem
// nenhum some também a onda do tempo forte, e o compasso fica mais lento.
// Fase 1: coroa de cristal. Fase 2: fera de cristal (mais rápida, investidas). Fase 3: coração estilhaçado.
[AutoloadBossHead]
public class CoroDeQuartzo : ChefeV4
{
    const int Pairar = 0, Notas = 1, OndaCanto = 2, Rugido = 3, Explosao = 4, Investida = 5, Coral = 6, Canone = 7, Bolhas = 8,
        Redemoinho = 9, Sumir = 10;
    public const int PEsq = 0, PMeio = 1, PDir = 2, PCoracao = 3;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaCoroDeQuartzo.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.7f, 0.35f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 4200;
    protected override int DanoBase => 26;
    protected override int DefesaBase => 10;
    protected override string NomeTrilha => "chefe02_coro";
    protected override int MusicaReserva => MusicID.Boss2;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/CoroDeQuartzo/CoroDeQuartzo_Fundo";
    public override Color CorTema => new(255, 150, 220);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraCeleste>();
    protected override int PoeiraTema => DustID.PinkCrystalShard;
    protected override float Rastro => Estado == Investida ? 0.8f : Fase == 3 ? 0.3f : 0f;
    protected override bool GolpeDeCorpo => Estado == Investida;

    // tamanho por fase: na 1 ele é do tamanho do Senhor da Lua e fica no fundo; na 2 vira uma fera que investe (como o
    // Duque Peixe-Dragão); na 3 o coração some e reaparece (como o Cérebro de Cthulhu)
    static float EscFase(int f) => f == 1 ? 6f : f == 2 ? 2.6f : 3.2f;
    float esc = 6f;
    protected override float EscalaArte => esc;
    protected override float EscalaTiro => 1f + (esc - 1f) * 0.12f;

    // compasso: 30 ticks por batida na fase 1, mais apertado depois; os cristais cantores seguram o tempo, e sem
    // nenhum deles o compasso fica 30% mais lento
    int cristais = 2;
    int Batida => (int)((Fase == 1 ? 30 : Fase == 2 ? 26 : 22) / Escala.Ritmo * (cristais == 0 ? 1.3f : 1f));
    public bool NaBatida => Main.GameUpdateCount % (uint)Batida == 0;

    static int ContarCristais()
    {
        int tipo = ModContent.NPCType<CristalCantor>(), n = 0;
        for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == tipo) n++;
        return n;
    }

    // Cânone: a primeira voz guarda onde cantou; o eco repete espelhado uma batida depois (só no servidor)
    Vector2 canonCentro;
    int canonLado = 1;

    void CantarDesenho(Vector2 c, int lado, int desenho, int cabeca, int frase)
    {
        Vector2 boca = Boca(cabeca);
        // a voz e o eco cantam na mesma altura; cada frase sobe um tom
        Tocar("nota", 0.9f, -0.3f + frase % 4 * 0.2f);
        Vfx.Estouro(boca, CorTema, 70f, 8);
        float v = (6.5f + Fase) * R;
        switch (desenho)
        {
            case 0: // pauta: quatro notas em degraus entram pelo lado e cruzam a tela
                for (int i = 0; i < 4; i++)
                    NotaDoCanone(c + new Vector2(lado * (560f + i % 2 * 70f), -180f + i * 120f), new Vector2(-lado * v, 0f), i);
                break;
            case 1: // arpejo: leque de cinco notas que desce do alto, de um lado
            {
                Vector2 de = c + new Vector2(lado * 430f, -320f);
                Vector2 dir = (c - de).SafeNormalize(Vector2.UnitY);
                for (int i = 0; i < 5; i++) NotaDoCanone(de, dir.RotatedBy((i - 2) * 0.17f) * v, i);
                break;
            }
            default: // escala: seis notas numa diagonal que sobe e cruza na horizontal
                for (int i = 0; i < 6; i++)
                    NotaDoCanone(c + new Vector2(lado * (600f - i * 45f), 200f - i * 75f), new Vector2(-lado * v * 0.9f, 0f), i);
                break;
        }
    }

    void NotaDoCanone(Vector2 p, Vector2 vel, int i)
    {
        if (!Main.dedServ) Vfx.Estouro(p, CorTema, 36f, 4, false);
        Atirar(p, vel, 18, 24 + i % 8, Nota, 1.2f);
    }
    float FaseBatida => (Main.GameUpdateCount % (uint)Batida) / (float)Batida;
    public override float PulsoFundo => (float)Math.Pow(1f - FaseBatida, 3);
    public override float PulsoBarra => PulsoFundo;

    static readonly int Nota = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(3);
    static readonly int Cristal = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Gira | ProjChefe.Cor(6);

    // ---- partes medidas na folha (pixels da arte a partir do centro do quadro, virado para a direita)
    public static Vector2 OffParte(int fase, int p) => fase == 1
        ? p switch { PEsq => new Vector2(-34, -10), PMeio => new Vector2(0, -26), PDir => new Vector2(31, -10), _ => new Vector2(0, 38) }
        : p switch { PEsq => new Vector2(-37, -27), PMeio => new Vector2(-3, -34), PDir => new Vector2(36, -27), _ => new Vector2(-2, 19) };
    public static Vector2 TamParte(int fase, int p) => p == PCoracao ? (fase == 1 ? new Vector2(56, 44) : new Vector2(54, 46)) : new Vector2(24, 40);
    static Vector2 OffBoca(int fase, int p) => fase == 1
        ? p switch { PEsq => new Vector2(-34, -6), PMeio => new Vector2(0, -19), PDir => new Vector2(30, -6), _ => new Vector2(0, 38) }
        : p switch { PEsq => new Vector2(-37, -22), PMeio => new Vector2(-3, -29), PDir => new Vector2(36, -22), _ => new Vector2(-2, 19) };
    public Vector2 PosParte(int p) => Ponto(OffParte(Fase, p));
    public float EscalaParte => esc;
    Vector2 Boca(int p) => Fase == 2 ? Ponto(26, 36) : Ponto(OffBoca(Fase, p));
    public override Vector2 OrigemDoLaser => Boca(PMeio);
    protected override Vector2[] PontosDeAtaque => Fase == 2 ? new[] { Boca(0) } : new[] { Boca(PEsq), Boca(PMeio), Boca(PDir), Boca(PCoracao) };

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = NPC.height = 40;
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.Item27;
        NPC.value = Item.buyPrice(gold: 6);
    }

    // o corpo só machuca na fase 2 (a fera); nas outras quem leva os golpes são as cabeças e o coração
    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => Fase == 2 && base.CanHitPlayer(target, ref cooldownSlot);

    void Caixa()
    {
        Vector2 c = NPC.Center;
        if (Fase == 2) { NPC.width = (int)(CaixaL2 * 0.55f * esc); NPC.height = (int)(CaixaA2 * 0.5f * esc); }
        else NPC.width = NPC.height = 40;
        NPC.Center = c;
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(10f);
        ChamarCristais(2);
        esc = EscFase(nova);
        Caixa();
        NPC.alpha = 0;
        NPC.rotation = 0f;
        if (nova == 2) NPC.defense = DefesaBase - 2;
        if (nova == 3) NPC.defense = DefesaBase - 4;
    }

    protected override void AoTransicionar(int t)
    {
        esc = MathHelper.Lerp(esc, EscFase(Fase + 1), 0.06f);
        NPC.alpha = 0;
        NPC.rotation *= 0.8f;
        if (t == 1) Tocar("quebra_fase");
        if (t == DuracaoTransicao / 2)
        {
            Tremor(12f);
            for (int i = 0; i < 16; i++)
                Atirar(NPC.Center, (MathHelper.TwoPi * i / 16).ToRotationVector2() * 6f, 18, 32 + i % 8, Nota, 1f);
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.Center - new Vector2(60f * esc, 60f * esc), (int)(120 * esc), (int)(120 * esc), DustID.PinkCrystalShard, 0, -2f).noGravity = true;
    }

    protected override void AoMorrerAnim(int t)
    {
        NPC.alpha = 0;
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.Center - new Vector2(50f * esc, 50f * esc), (int)(100 * esc), (int)(100 * esc), DustID.PinkCrystalShard, Main.rand.NextFloat(-4, 4), Main.rand.NextFloat(-4, 1)).noGravity = true;
        if (t % 20 == 0) Tocar("nota", 0.8f, -0.5f + t / 200f);
        if (t == DuracaoMorte - 10) { Tremor(16f); Tocar("explosao_nucleo"); }
    }

    void ChamarCristais(int n)
    {
        if (!Servidor) return;
        int tipo = ModContent.NPCType<CristalCantor>();
        int vivos = 0;
        for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == tipo) vivos++;
        for (int k = 0; k < n && vivos < 6; k++, vivos++)
            NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, tipo, NPC.whoAmI, NPC.whoAmI, Main.rand.NextFloat(MathHelper.TwoPi));
        Tocar("eco_lacaio");
    }

    void ChamarPartes()
    {
        if (!Servidor) return;
        int tipo = ModContent.NPCType<ParteCoro>();
        for (int p = 0; p < 4; p++)
        {
            Vector2 pos = PosParte(p);
            NPC.NewNPC(NPC.GetSource_FromAI(), (int)pos.X, (int)pos.Y, tipo, NPC.whoAmI, NPC.whoAmI, p);
        }
    }

    // fase 1: como o Senhor da Lua, flutua devagar atrás do jogador, sempre centrado nele
    void Deriva(Player alvo, float vel)
    {
        Vector2 quer = alvo.Center + new Vector2((float)Math.Sin(Main.GameUpdateCount * 0.01f) * 120f, -40f);
        Vector2 d = quer - NPC.Center;
        NPC.velocity = Vector2.Lerp(NPC.velocity, d.SafeNormalize(Vector2.Zero) * Math.Min(vel, d.Length() / 30f), 0.05f);
        NPC.spriteDirection = -1;
    }

    // fase 2: paira de lado do jogador, como o Duque antes das investidas
    void DeLado(Player alvo, float vel)
    {
        int lado = NPC.Center.X < alvo.Center.X ? -1 : 1;
        Voar(alvo.Center + new Vector2(lado * 420f, -160f), vel, 0.08f);
        NPC.spriteDirection = alvo.Center.X > NPC.Center.X ? -1 : 1;
        NPC.rotation *= 0.85f;
    }

    protected override void IA(Player alvo)
    {
        if (Aux == 0 && Servidor)
        {
            Aux = 1;
            ChamarCristais(2);
            ChamarPartes();
            NPC.netUpdate = true;
        }
        esc = MathHelper.Lerp(esc, EscFase(Fase), 0.1f);
        if (Main.GameUpdateCount % 15 == 0) cristais = ContarCristais();
        if (Estado != Sumir) NPC.alpha = Math.Max(0, NPC.alpha - 15);
        Lighting.AddLight(NPC.Center, 1f, 0.5f, 0.9f);
        int t = (int)Timer;
        switch ((int)Estado)
        {
            case Pairar:
            {
                if (Fase == 1) Deriva(alvo, 2.6f * R);
                else if (Fase == 2) DeLado(alvo, 12f * R);
                else
                {
                    // como o Cérebro: vai direto no jogador, devagar
                    Voar(alvo.Center, 5.5f * R, 0.05f);
                    NPC.spriteDirection = alvo.Center.X > NPC.Center.X ? -1 : 1;
                    if (NaBatida) Atirar(Boca(PCoracao), (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * 6f, 16, 24 + (int)(Main.GameUpdateCount / 30 % 8), Nota);
                }
                if (t > Batida * (Fase == 1 ? 3 : 2) && NaBatida && Servidor)
                {
                    Mudar(Fase switch
                    {
                        // cada cristal quebrado tira um golpe do tempo: primeiro o Cânone, depois a onda do tempo forte
                        1 => Sortear(Notas, cristais >= 1 ? OndaCanto : Notas, Coral, cristais >= 2 ? Canone : Coral, Notas),
                        2 => Sortear(Investida, Bolhas, Redemoinho, Rugido, Investida),
                        _ => Sortear(Sumir, cristais >= 1 ? OndaCanto : Notas, Explosao, Sumir, Notas, Rugido),
                    });
                }
                break;
            }
            case Notas:
            {
                // na batida, uma cabeça de cada vez canta um leque de notas pela boca (esquerda, meio, direita...)
                if (Fase == 1) Deriva(alvo, 2f * R); else NPC.velocity *= 0.92f;
                if (NaBatida && t > 2)
                {
                    int k = t / Batida;
                    int p = Fase == 1 ? k % 3 : (k % 2 == 0 ? PCoracao : k % 3);
                    Vector2 de = Boca(p);
                    Tocar("nota", 0.9f, -0.2f + p * 0.25f);
                    int n = Fase == 1 ? 5 : 7;
                    float abre = MathHelper.ToRadians(Fase == 1 ? 46 : 70);
                    Vector2 dir = (alvo.Center - de).SafeNormalize(Vector2.UnitY);
                    float giro = k % 2 == 0 ? 0f : abre / n / 2f;
                    Vfx.Estouro(de, CorTema, 70f, 8);
                    for (int i = 0; i < n; i++)
                    {
                        float a = -abre / 2 + abre * i / (n - 1) + giro;
                        int flags = Nota | (Fase >= 2 && i % 2 == 0 ? ProjChefe.Onda : 0);
                        Atirar(de, dir.RotatedBy(a) * (7f + Fase), 18, 24 + i % 8, flags, 1.2f);
                    }
                }
                if (t > Batida * 6 + 2) Mudar(Pairar);
                break;
            }
            case OndaCanto:
            {
                // o coração canta: ondas que só ferem no tempo forte (atravesse no tempo fraco)
                if (Fase == 1) Deriva(alvo, 1.6f * R); else NPC.velocity *= 0.9f;
                if (NaBatida && t > 4)
                {
                    Tocar("canto_onda");
                    if (Servidor)
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), Boca(PCoracao), Vector2.Zero, ModContent.ProjectileType<ProjOnda>(),
                            Escala.Proj(20), 0f, Main.myPlayer, 4.2f + Fase * 0.6f, Batida, 3);
                    Tremor(3f);
                }
                if (t > Batida * (Fase == 3 ? 4 : 3) + 2) Mudar(Pairar);
                break;
            }
            case Coral:
            {
                // a cabeça do meio abre a boca e solta um feixe que varre até o jogador; as dos lados cantam notas no compasso
                Deriva(alvo, 1.2f * R);
                if (t == 1)
                {
                    Tocar("rugido_orgao", 0.9f, 0.3f);
                    float ang = (alvo.Center - Boca(PMeio)).ToRotation();
                    int lado = Main.rand.NextBool() ? 1 : -1;
                    Laser(Boca(PMeio), ang - lado * 0.7f, lado * 0.7f / 70f * R, 44, 3, (int)(70 / R), NPC.whoAmI, 2000f, 22);
                }
                if (t < 44) Vfx.Carga(Boca(PMeio), CorTema, 220f, 3);
                if (t == 44) { Tremor(10f); Vfx.Clarao(CorTema, 0.15f); }
                if (NaBatida && t > 44)
                    for (int s = 0; s < 2; s++)
                    {
                        Vector2 de = Boca(s == 0 ? PEsq : PDir);
                        Leque(de, alvo.Center, 3, 0.4f, 7f * R, 18, 24 + s * 3, Nota, 1.2f);
                    }
                if (t > 44 + 70 + 20) Mudar(Pairar);
                break;
            }
            case Canone:
            {
                // Cânone: a cabeça da esquerda canta um desenho de notas de um lado do jogador; uma batida depois a da
                // direita repete o mesmo desenho espelhado, do lado oposto, como a segunda voz de um cânone. Quatro frases.
                Deriva(alvo, 1.6f * R);
                if (NaBatida && t > 2)
                {
                    int k = t / Batida;
                    if (k % 2 == 0)
                    {
                        canonCentro = alvo.Center;
                        canonLado = Main.rand.NextBool() ? 1 : -1;
                        CantarDesenho(canonCentro, canonLado, k / 2 % 3, PEsq, k / 2);
                    }
                    else CantarDesenho(canonCentro, -canonLado, (k - 1) / 2 % 3, PDir, (k - 1) / 2);
                }
                if (t > Batida * 8 + 4) Mudar(Pairar);
                break;
            }
            case Rugido:
            {
                NPC.velocity *= 0.85f;
                if (t == 20)
                {
                    Tocar("rugido_orgao");
                    Tremor(14f);
                    int n = Fase == 3 ? 24 : 16;
                    Anel(Boca(Fase == 2 ? 0 : PCoracao), n, 5f, 20, 32, Cristal | ProjChefe.Acelera, Main.rand.NextFloat(), 1.1f);
                }
                if (t > 17 * 4 + 6) Mudar(Fase == 2 ? Investida : Pairar);
                break;
            }
            case Investida:
            {
                // investidas do Duque: mira meia batida, dispara na batida, e solta cristais para os lados durante o avanço
                int ciclo = Batida * 2;
                int k = t % ciclo;
                int vezes = Fase == 2 ? 4 : 3;
                if (k < Batida)
                {
                    NPC.velocity *= 0.86f;
                    NPC.spriteDirection = alvo.Center.X > NPC.Center.X ? -1 : 1;
                    NPC.rotation *= 0.8f;
                    if (k == 2)
                    {
                        float ang = (alvo.Center - NPC.Center).ToRotation();
                        Aviso(NPC.Center, 1100f, ang, 3);
                    }
                }
                else if (k == Batida)
                {
                    NPC.velocity = (alvo.Center + alvo.velocity * 10f - NPC.Center).SafeNormalize(Vector2.UnitY) * (19f + Fase * 2f) * R;
                    Tocar("nota", 1f, 0.5f);
                    Tremor(5f);
                }
                else
                {
                    if (k % 5 == 0)
                    {
                        Vector2 lado = NPC.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
                        Atirar(NPC.Center, lado * 4f, 18, 32 + k % 8, Cristal, 1.1f);
                        Atirar(NPC.Center, -lado * 4f, 18, 32 + k % 8, Cristal, 1.1f);
                    }
                    if (k > Batida + 20) NPC.velocity *= 0.93f;
                    NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
                    float rot = NPC.velocity.ToRotation();
                    NPC.rotation = NPC.velocity.X >= 0 ? rot : rot - MathHelper.Pi;
                }
                if (t > ciclo * vezes) { NPC.rotation = 0f; Mudar(Pairar); }
                break;
            }
            case Bolhas:
            {
                // circula o jogador soltando bolhas de cristal que perseguem devagar (as bolhas do Duque)
                float ang = t * 0.045f * R * (NPC.whoAmI % 2 == 0 ? 1 : -1);
                Voar(alvo.Center + ang.ToRotationVector2() * 420f, 16f * R, 0.12f);
                NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
                if (t % 9 == 0) Atirar(Boca(0), Main.rand.NextVector2Circular(1.5f, 1.5f), 18, 336 + t % 8, ProjChefe.Brilho | ProjChefe.Teleguiado | ProjChefe.Cor(3), 1.2f);
                if (NaBatida) Tocar("eco_lacaio", 0.6f, 0.4f);
                if (t > Batida * 6) Mudar(Pairar);
                break;
            }
            case Redemoinho:
            {
                // cospe dois cristais que caem e abrem redemoinhos de cristal no chão (o tornado do Duque)
                DeLado(alvo, 8f * R);
                if (t == 10 || t == 10 + Batida * 2)
                {
                    Tocar("rugido_orgao", 0.8f, 0.4f);
                    float x = alvo.Center.X + (t == 10 ? -1 : 1) * Main.rand.NextFloat(160f, 320f);
                    float y = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 40f));
                    Vector2 c = new(x, y - 160f);
                    Atirar(Boca(0), Arco(Boca(0), c, 30f), 18, 32, Cristal | ProjChefe.Gravidade, 1.4f);
                    Fenda(c, 300f, 150, 0.3f, 3, 2, -1, 24);
                    for (int i = 0; i < 8; i++)
                        Atirar(c + new Vector2(Main.rand.NextFloat(-80f, 80f), 140f), new Vector2(Main.rand.NextFloat(-2f, 2f), -Main.rand.NextFloat(5f, 9f)), 16, 32 + i % 8, Cristal, 1f);
                }
                if (t > 10 + Batida * 2 + 120) Mudar(Pairar);
                break;
            }
            case Sumir:
            {
                // como o Cérebro de Cthulhu: some, reaparece perto do jogador e ataca, quatro vezes
                int ciclo = (int)(70 / R);
                int k = t % ciclo;
                if (k < 18)
                {
                    NPC.alpha = Math.Min(255, NPC.alpha + 15);
                    NPC.velocity *= 0.9f;
                }
                else if (k == 18 && Servidor)
                {
                    float a = Main.rand.NextFloat(MathHelper.TwoPi);
                    NPC.Center = alvo.Center + a.ToRotationVector2() * Main.rand.NextFloat(320f, 440f);
                    NPC.velocity = Vector2.Zero;
                    NPC.netUpdate = true;
                }
                else if (k > 18 && k < 36)
                {
                    NPC.alpha = Math.Max(0, NPC.alpha - 16);
                    if (k == 20) Vfx.Estouro(NPC.Center, CorTema, 140f, 16);
                }
                else if (k == 36)
                {
                    Tocar("nota", 1f, 0.2f);
                    if (t / ciclo % 2 == 0) Anel(Boca(PCoracao), 12, 6f * R, 18, 24, Nota, Main.rand.NextFloat(), 1.2f);
                    else for (int p = 0; p < 3; p++) Leque(Boca(p), alvo.Center, 3, 0.35f, 8f * R, 18, 24 + p, Nota, 1.2f);
                }
                else if (k > 36)
                {
                    Voar(alvo.Center, 9f * R, 0.06f);   // avança no jogador antes de sumir de novo
                }
                NPC.spriteDirection = alvo.Center.X > NPC.Center.X ? -1 : 1;
                if (t >= ciclo * 4) { NPC.alpha = 0; Mudar(Pairar); }
                break;
            }
            case Explosao:
            {
                NPC.velocity *= 0.9f;
                if (t < 60 && !Main.dedServ)
                {
                    Vector2 off = Main.rand.NextVector2CircularEdge(140f, 140f) * esc / 2f;
                    Dust d = Dust.NewDustPerfect(NPC.Center + off, DustID.PinkCrystalShard, -off * 0.06f);
                    d.noGravity = true;
                }
                if (t == 60)
                {
                    Tocar("explosao_nucleo");
                    Tremor(20f);
                    for (int i = 0; i < 3; i++)
                        if (Servidor)
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjOnda>(),
                                Escala.Proj(22), 0f, Main.myPlayer, 3.5f + i * 1.6f, Batida, 6);
                }
                if (t > 60 && t < 60 + Batida * 4 && t % 6 == 0)
                {
                    float a = t * 0.31f;
                    for (int i = 0; i < 3; i++)
                        Atirar(NPC.Center, (a + MathHelper.TwoPi * i / 3).ToRotationVector2() * 6.5f, 18, 32 + (t / 6) % 8, Nota);
                }
                if (t > 17 * 6 + Batida * 2) Mudar(Pairar);
                break;
            }
        }
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : Fase == 2 ? F2Idle : F3Idle;
        return (int)Estado switch
        {
            Notas or Canone => Fase == 1 ? (F1Notas, Math.Max(2, Batida / 3), true) : (idle, Math.Max(2, Batida / 3), true),
            OndaCanto or Coral => Fase == 1 ? (F1Onda, Math.Max(2, Batida * 3 / 17), false) : Fase == 2 ? (F2Rugido, 4, false) : (F3Explosao, 4, false),
            Rugido or Investida or Bolhas or Redemoinho => Fase == 2 ? (F2Rugido, 3, true) : (idle, 5, true),
            Explosao => (F3Explosao, 6, false),
            _ => (idle, 6, true),
        };
    }

    // na fase 1 o corpo é desenhado na camada do fundo, atrás dos blocos, como o Senhor da Lua
    bool NoFundo => Fase == 1 && Estado != Transicao && Estado != Morrendo;

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (NoFundo) return false;
        return base.PreDraw(spriteBatch, screenPos, drawColor);
    }

    public override void DesenharNoFundo(SpriteBatch sb, float opacidade)
    {
        if (!NoFundo) return;
        Texture2D tex = Terraria.GameContent.TextureAssets.Npc[Type].Value;
        float zoom = Main.GameViewMatrix.Zoom.X;
        Vector2 meio = new(Main.screenWidth / 2f, Main.screenHeight / 2f);
        Vector2 pos = (NPC.Center - Main.screenPosition - meio) * zoom + meio;
        float pulso = 1f + 0.015f * PulsoFundo;
        Color cor = Color.Lerp(Color.White, new Color(200, 170, 230), 0.25f) * Math.Min(1f, opacidade * 1.25f);
        sb.Draw(tex, pos, NPC.frame, cor, 0f, new Vector2(QL / 2f, QA / 2f), esc * zoom * pulso, SpriteEffects.None, 0f);
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaCoro>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in SaqueCatalogo.Regras(Origem.CoroDeQuartzo)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => NPC.SetEventFlagCleared(ref RupturaWorldSystem.DownedCoro, -1);
}

// Parte do Coro: caixa de acerto presa a uma das três cabeças ou ao coração. ai[0] = coro, ai[1] = parte.
// A vida é a do coro (realLife): todo dano vai para ele. Na fase 2 (a fera) as partes ficam desligadas.
public class ParteCoro : ModNPC
{
    public override string Texture => ArteChefe.Vazio;
    int Parte => Math.Clamp((int)NPC.ai[1], 0, 3);

    public override void SetStaticDefaults() => NPCID.Sets.MPAllowedEnemies[Type] = true;

    public override void SetDefaults()
    {
        NPC.width = NPC.height = 60;
        NPC.lifeMax = 4200;
        NPC.damage = 22;
        NPC.defense = 10;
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

    bool Pegar(out NPC c, out CoroDeQuartzo coro)
    {
        c = default; coro = null;
        int i = (int)NPC.ai[0];
        if (i < 0 || i >= Main.maxNPCs) return false;
        c = Main.npc[i];
        coro = c.ModNPC as CoroDeQuartzo;
        return c.active && coro != null;
    }

    public override void AI()
    {
        if (!Pegar(out NPC c, out CoroDeQuartzo coro)) { NPC.active = false; return; }
        int fase = Math.Max(1, (int)c.ai[3]);
        bool ligada = fase != 2 && (int)c.ai[0] >= 0;
        Vector2 tam = CoroDeQuartzo.TamParte(fase, Parte) * coro.EscalaParte;
        NPC.width = ligada ? (int)tam.X : 2;
        NPC.height = ligada ? (int)tam.Y : 2;
        NPC.Center = ligada ? coro.PosParte(Parte) : c.Center;
        NPC.velocity = Vector2.Zero;
        NPC.dontTakeDamage = c.dontTakeDamage || !ligada || c.alpha > 160;
        NPC.realLife = c.whoAmI;
        NPC.lifeMax = c.lifeMax;
        NPC.life = Math.Max(1, c.life);
        NPC.defense = c.defense;
        if (ligada && !Main.dedServ && Main.rand.NextBool(12))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.PinkCrystalShard, 0f, -1f).noGravity = true;
    }

    // só machucam ao toque na fase 3 (o coração estilhaçado que avança no jogador)
    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.BossNoCheese;
        return Pegar(out NPC c, out _) && (int)c.ai[3] == 3 && (int)c.ai[0] >= 0 && c.alpha < 100;
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Parte == CoroDeQuartzo.PCoracao) modifiers.FinalDamage *= 1.2f;   // o coração é o ponto fraco
    }

    public override bool CheckActive() => false;

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < 3; i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.PinkCrystalShard, hit.HitDirection * 2f, -1f).noGravity = true;
    }
}

// Cristal cantor: gira em volta do coro, pulsa em cada batida (ele segura o compasso) e, a cada quatro batidas,
// canta uma nota teleguiada.
public class CristalCantor : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/CoroDeQuartzo/CoroDeQuartzoLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioVoo;
    protected override Anim AAtacar => LacaioCanto;
    protected override int TipoChefe => ModContent.NPCType<CoroDeQuartzo>();
    protected override int Poeira => DustID.PinkCrystalShard;

    public override void SetDefaults()
    {
        NPC.width = 34; NPC.height = 32;
        NPC.lifeMax = 160; NPC.damage = 18; NPC.defense = 6;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.3f;
        NPC.HitSound = SoundID.NPCHit5; NPC.DeathSound = SoundID.Item27;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC chefe = Main.npc[(int)NPC.ai[0]];
        NPC.ai[2]++;
        float ang = NPC.ai[1] + NPC.ai[2] * 0.025f;
        Vector2 quer = chefe.Center + ang.ToRotationVector2() * (170f + 20f * (float)Math.Sin(NPC.ai[2] * 0.05f));
        NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.12f, 0.2f);
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.spriteDirection = p.Center.X > NPC.Center.X ? -1 : 1;
        if (!Main.dedServ && chefe.ModNPC is CoroDeQuartzo coro && coro.NaBatida)
            Vfx.Choque(NPC.Center, new Color(255, 150, 220), 44f, 18, 1);
        if (NPC.ai[2] % 120 == 60)
        {
            Atacando = true;
            quadroAtaque = 0;
            if (!Main.dedServ)
                Terraria.Audio.SoundEngine.PlaySound(new Terraria.Audio.SoundStyle("Ruptura/Assets/Sons/Chefes/CoroDeQuartzo/eco_lacaio") { Volume = 0.5f, Pitch = Main.rand.NextFloat(-0.2f, 0.4f), MaxInstances = 4 }, NPC.Center);
            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * 5f,
                    ModContent.ProjectileType<ProjChefe>(), Escala.Proj(15), 0f, Main.myPlayer, 24 + Main.rand.Next(8),
                    ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Teleguiado | ProjChefe.Cor(3), 0.9f);
        }
        Lighting.AddLight(NPC.Center, 0.5f, 0.25f, 0.45f);
    }
}
