using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaColossoPetrificado;

namespace Ruptura.Content.NPCs.Chefes.ColossoPetrificado;

// Colosso Petrificado (chefe 12): na Floresta Petrificada, depois do Golem. Gigante de pedra com uma montanha nas costas.
// A pedra quase não sente dano: os pontos fracos são veios de âmbar que acendem no corpo (joelho, peito, cabeça e no alto
// das costas) e é preciso subir até eles. Quebrar um veio deixa o colosso abalado, de joelhos, levando dano cheio.
// Abalo: os socos e pisões fazem o chão tremer, e o tremor corre pelo terreno jogando para o alto quem estiver pisando nele
// (pular na hora certa escapa). Fase 1: socos e pedregulhos. Fase 2: punhos de âmbar e Pegadas de pedra: onde o jogador
// para, o chão vira runa e petrifica por 1 segundo. Fase 3: ele desaba aos poucos: chove pedra e o chão treme sem parar.
[AutoloadBossHead]
public class ColossoPetrificado : ChefeV4
{
    const int Andar = 0, Soco = 1, Pisao = 2, Arremesso = 3, Runas = 4, Desabar = 5, Abalado = 6, Varrer = 7;
    public const float Esc = Porte.Colosso;

    // ele cresce a cada fase (pedido do jogador): começa do tamanho de uma casa pequena e só no fim vira a montanha.
    // A troca de fase é a transformação: o corpo incha em três arrancos, soltando pedra e luz de âmbar.
    public static float TamDaFase(int f) => f <= 1 ? Esc / 3.5f : f == 2 ? Esc * 0.57f : Esc * 0.86f;
    public float Tam = TamDaFase(1);
    float pulso;   // 0..1: força do arranco de crescimento (estica o desenho e acende o âmbar)

    void Redimensionar(float novo)
    {
        if (Math.Abs(novo - Tam) < 0.001f && NPC.width > 0) return;
        Tam = novo;
        Vector2 pe = NPC.Bottom;
        NPC.width = (int)(CaixaL1 * 0.5f * Tam);
        NPC.height = (int)(CaixaA1 * 0.8f * Tam);
        NPC.Bottom = pe;
    }

    static float Recuo(float x)   // sai rápido, passa um pouco do ponto e volta
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        x = MathHelper.Clamp(x, 0f, 1f) - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    protected override int DuracaoTransicao => 126;
    protected override Vector2 Esticar => pulso > 0.01f ? new Vector2(1f - 0.07f * pulso, 1f + 0.11f * pulso) : Vector2.One;
    protected override Color CorDesenho(Color luz)
    {
        Color c = base.CorDesenho(luz);
        return pulso > 0.01f ? Color.Lerp(c, new Color(255, 215, 130), 0.45f * pulso) : c;
    }

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaColossoPetrificado.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.66f, 0.33f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 105000;
    protected override int DanoBase => 125;
    protected override int DefesaBase => 60;
    protected override string NomeTrilha => "chefe12_colosso";
    protected override int MusicaReserva => MusicID.Boss5;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/ColossoPetrificado/ColossoPetrificado_Fundo";
    public override Color CorTema => new(240, 180, 80);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraNatureza>();
    protected override int PoeiraTema => DustID.Stone;
    protected override bool VoaSempre => false;
    protected override float EscalaArte => Tam;

    // pontos medidos na folha: o núcleo de âmbar no peito, o punho da frente e a montanha das costas
    Vector2 Nucleo => Fase == 1 ? Ponto(-2, -25) : Fase == 2 ? Ponto(0, -30) : Ponto(-2, -29);
    Vector2 Punho => Fase == 1 ? Ponto(57, 50) : Fase == 2 ? Ponto(62, 48) : Ponto(50, 45);
    Vector2 Costas => Ponto(-10, -62);
    protected override Vector2[] PontosDeAtaque => new[] { Nucleo, Punho, Costas };

    protected override float EscalaTiro => Porte.Tiro(Tam);
    protected override float NucleoContato => 0.45f;
    protected override bool PisaNoAr => true;
    protected override bool ChaoDeVerdade => true;   // fica no terreno: não acompanha quem voa, não pula e não atravessa morro
    protected override bool GolpeDeCorpo => Estado == Pisao && Timer > 16;
    protected override Vector2 Desvio
    {
        get
        {
            var (a, dy) = Fase == 1 ? (CaixaA1, CaixaDy1) : Fase == 2 ? (CaixaA2, CaixaDy2) : (CaixaA3, CaixaDy3);
            return new Vector2(0f, NPC.height / 2f - (dy + a / 2f) * Tam);
        }
    }

    static readonly int Pedra = ProjChefe.Gravidade | ProjChefe.Gira | ProjChefe.Atravessa | ProjChefe.Cor(0);
    static readonly int Runa = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Para | ProjChefe.Cor(0);
    int semVeios;

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = (int)(CaixaL1 * 0.5f * Tam);
        NPC.height = (int)(CaixaA1 * 0.8f * Tam);
        NPC.HitSound = SoundID.NPCHit41;
        NPC.DeathSound = SoundID.NPCDeath43;
        NPC.value = Item.buyPrice(gold: 35);
    }

    // onde fica cada veio no corpo, a partir do centro da caixa
    public Vector2 PontoDoVeio(int vaga)
    {
        float h = NPC.height;
        Vector2 o = vaga switch
        {
            0 => new Vector2(Face * 23f * Tam, h * 0.27f),
            1 => new Vector2(Face * 17f * Tam, -h * 0.04f),
            2 => new Vector2(Face * 37f * Tam, -h * 0.30f),
            _ => new Vector2(-Face * 18f * Tam, -h * 0.50f),
        };
        if (Estado == Abalado) o.Y = o.Y * 0.6f + h * 0.18f;
        return NPC.Center + o;
    }

    // o fim do F3Desabar desmancha o colosso (é quase a morte): como golpe usa só o começo, com os veios acesos
    static readonly Anim F3Golpe = new(F3Desabar.Ini, 7);

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : Fase == 2 ? F2Idle : F3Idle;
        bool anda = Math.Abs(NPC.velocity.X) > 0.5f;
        Anim golpe = Fase == 1 ? F1Soco : Fase == 2 ? F2Runas : F3Desabar;
        return (int)Estado switch
        {
            Soco or Varrer => Fase == 1 ? (F1Soco, 3, false) : Fase == 2 ? (F2Runas, 3, false) : (F3Golpe, 3, false),
            Pisao => (Fase == 1 ? F1Andar : idle, 4, true),
            Arremesso => (Fase == 3 ? F3Golpe : golpe, 4, false),
            Runas => Fase == 3 ? (F3Golpe, 4, false) : (F2Runas, 4, false),
            Desabar => (F3Golpe, 5, true),
            Abalado => (idle, 14, true),
            _ => Fase == 1 && anda ? (F1Andar, 6, true) : (idle, anda ? 5 : 8, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(18f);
        if (nova == 3) NPC.defense = DefesaBase - 14;
        semVeios = 0;
        for (int k = 0; k < 2; k++) Chamar(ModContent.NPCType<EstatuaAndante>(), 4, Main.rand.NextFloat(-1f, 1f));
    }

    protected override void AoTransicionar(int t)
    {
        Chao();
        NPC.velocity.X *= 0.9f;
        if (t == 1) { Tocar("golpe4", 1.2f, -0.4f); LimparTipo(ModContent.NPCType<VeioDeAmbar>()); }

        // a transformação: três arrancos de crescimento. Antes de cada um o âmbar junta luz no peito; no arranco a pedra
        // estala, o corpo estica para cima, voam pedregulhos e uma onda de poeira corre pelo chão.
        float de = TamDaFase(Fase), para = TamDaFase(Fase + 1);
        int trecho = (DuracaoTransicao - 18) / 3;
        int n = Math.Min(2, Math.Max(0, t - 12) / trecho), tt = Math.Max(0, t - 12) - n * trecho;
        float f = t < 12 ? 0f : Recuo(tt / (trecho * 0.42f));
        Redimensionar(de + (para - de) * (n + f) / 3f);
        pulso = t < 12 ? 0f : Math.Max(0f, 1f - tt / (trecho * 0.55f));
        if (t >= 12 && tt == 0)
        {
            Tremor(15f + n * 4f);
            Tocar("golpe1", 1.1f + n * 0.1f, -0.5f + n * 0.15f);
            Onda(NPC.Bottom - new Vector2(0, 16f), 5f + n, 22, 1, 0);
            for (int i = 0; i < 4 + n * 2; i++)
                Atirar(NPC.Top + new Vector2(Main.rand.NextFloat(-NPC.width * 0.4f, NPC.width * 0.4f), NPC.height * 0.2f),
                    new Vector2(Main.rand.NextFloat(-9f, 9f), Main.rand.NextFloat(-14f, -7f)), 30, 272 + i % 3, Pedra, 1.3f + n * 0.25f);
            if (!Main.dedServ)
            {
                Vfx.Estouro(Nucleo, new Color(255, 190, 80), NPC.width * 0.5f, 22);
                Vfx.Choque(NPC.Center, new Color(255, 200, 110), NPC.width * 1.6f + 300f, 30, 2);
                for (int i = 0; i < 24; i++)
                {
                    // lascas de casca velha saltando do corpo que cresceu
                    Vector2 o = new(Main.rand.NextFloat(-0.5f, 0.5f) * NPC.width, Main.rand.NextFloat(-0.5f, 0.5f) * NPC.height);
                    Dust.NewDustPerfect(NPC.Center + o, Main.rand.NextBool(3) ? DustID.GemAmber : DustID.Stone, o.SafeNormalize(Vector2.UnitY) * Main.rand.NextFloat(3f, 9f), 0, default, Main.rand.NextFloat(1.4f, 2.2f))
                        .noGravity = Main.rand.NextBool();
                }
                for (int i = 0; i < 12; i++)
                    Vfx.Soltar(Vfx.PFumaca, NPC.Bottom + new Vector2(Main.rand.NextFloat(-1f, 1f) * NPC.width * 0.6f, -8f),
                        new Vector2(Main.rand.NextFloat(-7f, 7f), Main.rand.NextFloat(-2.5f, -0.4f)), new Color(150, 130, 100) * 0.65f, 60f + Tam * 14f, 46, 1.5f);
            }
        }
        else if (!Main.dedServ)
        {
            // entre os arrancos: a luz de âmbar escorre para o peito e sobem fios de poeira
            if (t % 2 == 0) Vfx.Carga(Nucleo, new Color(255, 190, 80), NPC.width * 0.45f + 60f, 1);
            Vfx.Glow(Nucleo, new Color(255, 170, 60), NPC.width * (0.18f + 0.1f * (float)Math.Sin(t * 0.5f)), 0.5f);
        }
        Poeira(DustID.Stone, 2, 5f, 1.6f);
    }

    protected override void AoMorrerAnim(int t)
    {
        Chao();
        pulso = 0f;
        if (t == 1) LimparTipo(ModContent.NPCType<VeioDeAmbar>(), ModContent.NPCType<EstatuaAndante>());
        Poeira(DustID.Stone, 4, 7f, 1.8f);
        if (t % 14 == 0) { Tocar("dano", 0.9f, -0.3f); Tremor(8f); }
        if (t == DuracaoMorte - 6) Tremor(24f);
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        // a pedra aguenta quase tudo; abalado, ele sente o golpe inteiro
        modifiers.FinalDamage *= Estado == Abalado ? 1.25f : 0.3f;
    }

    // chamado pelo veio de âmbar quando quebra
    public void Abalar()
    {
        if (Estado == Morrendo || Estado == Transicao) return;
        NPC.velocity.X = 0f;
        semVeios = 0;
        Mudar(Abalado);
        Tocar("dano", 1.3f, -0.4f);
        Tremor(16f);
    }

    void CuidarDosVeios()
    {
        if (!Servidor || Estado == Abalado) return;
        int tipo = ModContent.NPCType<VeioDeAmbar>();
        int vivos = UtilV2.Contar(tipo);
        if (vivos > 0) { semVeios = 0; return; }
        if (++semVeios < 240) return;
        semVeios = 0;
        // acende dois veios em vagas diferentes (três na fase 3)
        int a = Main.rand.Next(4);
        int n = Fase == 3 ? 3 : 2;
        for (int k = 0; k < n; k++)
            NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, tipo, 0, NPC.whoAmI, (a + k) % 4);
    }

    // gigante que não sai do chão: pisa no terreno de verdade debaixo dele. O degrau que ele sobe andando cresce com o corpo.
    void Chao() => PisoReal(0.9f, Math.Max(48f, NPC.height * 0.18f));

    // ---- Abalo: um tremor que corre pelo chão para os dois lados e lança para o alto quem estiver pisando no terreno.
    // Cada cliente cuida do próprio jogador (o empurrão é dele); a poeira mostra onde a frente do tremor está.
    struct Tremido { public float X, Y, Alcance, Forca; public uint Ini; public bool Lancou; }
    readonly List<Tremido> tremidos = new();
    const float VelTremor = 20f;

    void Abalo(float x, float alcance, float forca)
    {
        tremidos.Add(new Tremido { X = x, Y = NPC.Bottom.Y, Alcance = alcance, Forca = forca, Ini = Main.GameUpdateCount });
        Tremor(14f);
    }

    void CuidarDosTremidos()
    {
        if (tremidos.Count == 0) return;
        uint agora = Main.GameUpdateCount;
        bool cliente = !Main.dedServ;
        Player lp = cliente ? Main.LocalPlayer : default;
        for (int i = tremidos.Count - 1; i >= 0; i--)
        {
            Tremido tr = tremidos[i];
            float r = (agora - tr.Ini) * VelTremor;
            if (r > tr.Alcance + VelTremor) { tremidos.RemoveAt(i); continue; }
            if (cliente)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float px = tr.X + s * r;
                    float py = UtilV2.Chao(new Vector2(px, tr.Y - 90f), 14);
                    if ((agora & 1) == 0)
                        Vfx.Soltar(Vfx.PFumaca, new Vector2(px, py - 4f), new Vector2(s * 1.2f, -2.2f), new Color(150, 130, 100) * 0.55f, 54f, 26, 1.2f);
                    Dust.NewDustPerfect(new Vector2(px + Main.rand.NextFloat(-10f, 10f), py - 2f), DustID.Stone,
                        new Vector2(Main.rand.NextFloat(-1f, 1f), Main.rand.NextFloat(-6f, -2f)), 0, default, 1.3f);
                }
                if (!tr.Lancou && lp.active && !lp.dead && lp.velocity.Y == 0f)
                {
                    float dx = Math.Abs(lp.Center.X - tr.X);
                    float chaoDele = UtilV2.Chao(new Vector2(lp.Center.X, tr.Y - 90f), 14);
                    if (dx <= r && dx > r - VelTremor - 10f && Math.Abs(lp.Bottom.Y - chaoDele) < 24f)
                    {
                        tr.Lancou = true;
                        lp.velocity.Y = -tr.Forca;
                        lp.velocity.X += Math.Sign(lp.Center.X - tr.X) * 3f;
                        Tocar("golpe1", 0.8f, 0.3f);
                        for (int d = 0; d < 14; d++)
                            Dust.NewDustPerfect(lp.Bottom + new Vector2(Main.rand.NextFloat(-14f, 14f), 0f), DustID.Stone, new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-7f, -2f)), 0, default, 1.5f);
                    }
                }
            }
            tremidos[i] = tr;
        }
    }

    // ---- Pegadas de pedra: onde o jogador fica parado no chão, a pedra vira runa; se ele ainda estiver em cima quando ela
    // acende, fica petrificado por 1 segundo. Só o cliente do próprio jogador marca e confere as pegadas dele.
    struct RunaPe { public Vector2 Pos; public uint Nasce; }
    readonly List<RunaPe> runas = new();
    int paradoTicks;
    int AvisoRuna => Fase == 3 ? 22 : 26;

    void Pegadas()
    {
        if (Main.dedServ) return;
        uint agora = Main.GameUpdateCount;
        Player lp = Main.LocalPlayer;
        if (!lp.active || lp.dead) return;
        bool parado = lp.velocity.Y == 0f && Math.Abs(lp.velocity.X) < 1.2f;
        if (paradoTicks < 0) paradoTicks++;
        else paradoTicks = parado ? paradoTicks + 1 : 0;
        if (paradoTicks >= 12 && runas.Count < 12)
        {
            runas.Add(new RunaPe { Pos = lp.Bottom, Nasce = agora });
            paradoTicks = -20;
            Tocar("golpe3", 0.5f, 0.6f);
        }
        for (int i = runas.Count - 1; i >= 0; i--)
        {
            RunaPe r = runas[i];
            uint idade = agora - r.Nasce;
            if (idade == AvisoRuna)
            {
                for (int d = 0; d < 16; d++)
                    Dust.NewDustPerfect(r.Pos + new Vector2(Main.rand.NextFloat(-34f, 34f), -4f), d % 2 == 0 ? DustID.GemAmber : DustID.Stone,
                        new Vector2(Main.rand.NextFloat(-1.5f, 1.5f), Main.rand.NextFloat(-4f, -1f)), 0, default, 1.4f);
                if (Math.Abs(lp.Center.X - r.Pos.X) < 40f && Math.Abs(lp.Bottom.Y - r.Pos.Y) < 24f)
                {
                    lp.AddBuff(ModContent.BuffType<Petrificado>(), 60);
                    Tocar("dano", 0.9f, -0.5f);
                }
            }
            if (idade > AvisoRuna + 40) runas.RemoveAt(i);
        }
    }

    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        uint agora = Main.GameUpdateCount;
        foreach (var r in runas)
        {
            float idade = agora - r.Nasce;
            float aviso = AvisoRuna;
            bool acesa = idade >= aviso;
            float k = acesa ? Math.Max(0f, 1f - (idade - aviso) / 40f) : idade / aviso;
            Color cor = acesa ? Color.Lerp(new Color(150, 140, 130), new Color(255, 200, 90), k) : new Color(255, 180, 70);
            Vector2 c = r.Pos + new Vector2(0f, -3f);
            // um círculo achatado no chão com três traços de runa dentro
            Vector2 antes = c + new Vector2(38f, 0f);
            for (int s = 1; s <= 14; s++)
            {
                float a = MathHelper.TwoPi * s / 14f;
                Vector2 q = c + new Vector2((float)Math.Cos(a) * 38f, (float)Math.Sin(a) * 9f);
                ArteChefe.Linha(antes, q, cor * (0.4f + 0.5f * k), 2f);
                antes = q;
            }
            for (int s = -1; s <= 1; s++)
                ArteChefe.Linha(c + new Vector2(s * 14f - 5f, -5f), c + new Vector2(s * 14f + 5f, 5f), cor * (0.3f + 0.6f * k), 2f);
            Vfx.Glow(c, cor, 30f + 20f * k, (acesa ? 0.5f : 0.25f) * k + 0.1f);
        }
    }

    void Rachar(float x, int n, float passo, int aviso0, float altura = 300f, float folga = 0f)
    {
        for (int k = 1; k <= n; k++)
            for (int s = -1; s <= 1; s += 2)
                Coluna(x + s * (folga + k * passo), NPC.Bottom.Y, altura, aviso0 + k * 5, Fase >= 2 ? 5 : 1, 38);
    }

    // um passo do gigante: a tela treme, sobe poeira dos pés e, nos passos de avanço, o chão racha um pouco
    void Passo(float forca, bool racha = false)
    {
        Tremor(forca);
        Tocar("golpe1", 0.45f + forca * 0.03f, -0.6f);
        Vector2 pe = NPC.Bottom + new Vector2(Face * NPC.width * 0.18f * (Main.rand.NextBool() ? 1 : -1), -6f);
        if (!Main.dedServ)
        {
            for (int i = 0; i < 8; i++)
                Vfx.Soltar(Vfx.PFumaca, pe + new Vector2(Main.rand.NextFloat(-40f, 40f), 0f), new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-2f, -0.4f)),
                    new Color(140, 125, 100) * 0.6f, 70f + forca * 6f, 40, 1.4f);
            for (int i = 0; i < 10; i++)
                Dust.NewDustPerfect(pe + new Vector2(Main.rand.NextFloat(-50f, 50f), 0f), DustID.Stone, new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-5f, -1f)), 0, default, 1.5f);
        }
        if (racha && Fase >= 2) Explosao(pe, 120f, 34);
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        int dir = alvo.Center.X > NPC.Center.X ? 1 : -1;
        bool noChao = NoPiso;
        float dist = Math.Abs(alvo.Center.X - NPC.Center.X);
        CuidarDosVeios();
        if (Fase >= 2) Lighting.AddLight(NPC.Center, 0.9f, 0.6f, 0.2f);
        Redimensionar(MathHelper.Lerp(Tam, TamDaFase(Fase), 0.2f));
        pulso *= 0.85f;
        CuidarDosTremidos();
        if (Estado != Runas && runas.Count > 0) runas.Clear();

        switch ((int)Estado)
        {
            case Andar:
            {
                Chao();
                float vel = (Fase == 1 ? 3f : Fase == 2 ? 3.6f : 4.2f) * R;
                NPC.direction = dir;
                NPC.spriteDirection = -dir;
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dist > NPC.width * 0.4f ? dir * vel : 0f, 0.05f);
                if (noChao && Math.Abs(NPC.velocity.X) > 0.8f && t % (int)(26 / R) == 0) Passo(6f);
                int espera = Fase == 1 ? 70 : Fase == 2 ? 54 : 40;
                if (Servidor && noChao && t > espera / R)
                {
                    bool longe = dist > NPC.width * 0.5f + 520f || alvo.Bottom.Y < NPC.Top.Y - 260f;
                    NPC.localAI[2] = 0;
                    Mudar(Fase switch
                    {
                        1 => longe ? Sortear(Pisao, Arremesso) : Sortear(Soco, Varrer, Arremesso),
                        2 => longe ? Sortear(Pisao, Arremesso, Runas) : Sortear(Soco, Varrer, Runas, Pisao),
                        _ => longe ? Sortear(Pisao, Desabar, Runas) : Sortear(Desabar, Soco, Varrer, Runas),
                    });
                }
                break;
            }
            case Soco:
            {
                // soca o chão: o tremor corre para os dois lados lançando para o alto quem pisa no chão, e pedregulhos saltam do buraco
                Chao();
                NPC.velocity.X *= 0.8f;
                if (t < 20) NPC.spriteDirection = -dir;
                if (t == 6) Aviso(new Vector2(NPC.Center.X + Face * (NPC.width * 0.5f + 60f), NPC.Bottom.Y), 460f, -MathHelper.PiOver2, 5);
                if (t == 26 || (Fase >= 2 && t == 52))
                {
                    Tocar("golpe1", 1.1f, -0.2f);
                    Tremor(16f);
                    float x = NPC.Center.X + Face * (NPC.width * 0.5f + 60f);
                    Explosao(new Vector2(x, NPC.Bottom.Y - 30f), 230f, 46);
                    Abalo(x, Fase == 1 ? 760f : 960f, 12.5f + Fase * 1.5f);
                    for (int i = 0; i < 6; i++)
                        Atirar(new Vector2(x, NPC.Bottom.Y - 40f), new Vector2(Main.rand.NextFloat(-7f, 7f), Main.rand.NextFloat(-15f, -9f)), 30, 272 + i % 3, Pedra, 1.6f);
                }
                if (t > (Fase >= 2 ? 78 : 56)) Mudar(Andar);
                break;
            }
            case Varrer:
            {
                // varre o braço em arco na frente dele e solta lascas de âmbar
                Chao();
                NPC.velocity.X *= 0.8f;
                if (t < 12) NPC.spriteDirection = -dir;
                if (t == 14 || (Fase == 3 && t == 34))
                {
                    Tocar("golpe2", 1f, 0.1f);
                    Tremor(8f);
                    Vector2 ombro = NPC.Center + new Vector2(Face * NPC.width * 0.25f, -NPC.height * 0.15f);
                    Corte(ombro, NPC.width * 0.5f + 330f, Face == 1 ? 0.2f : MathHelper.Pi - 0.2f, 5, t == 14 ? Face : -Face, -1, 48);
                    Leque(Nucleo, alvo.Center, Fase == 1 ? 5 : 7, 0.9f, 10f * R, 30, Fase == 1 ? 280 : 281, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.5f);
                }
                if (t > (Fase == 3 ? 56 : 40)) Mudar(Andar);
                break;
            }
            case Pisao:
            {
                // ele não pula: avança a passos pesados até o jogador (cada passo treme a tela e racha o chão) e
                // termina com um pisão no lugar, que solta a onda de choque e as colunas de pedra
                Chao();
                int passada = (int)(14 / R);
                int nPassos = Fase == 1 ? 4 : 5;
                int fimPassos = 10 + passada * nPassos;
                if (t < 10)
                {
                    NPC.velocity.X *= 0.8f;
                    NPC.spriteDirection = -dir;
                    if (t == 2) Tocar("golpe3", 1f, -0.3f);
                }
                else if (t < fimPassos)
                {
                    NPC.direction = dir;
                    NPC.spriteDirection = -dir;
                    float alvoVel = dist > NPC.width * 0.35f ? dir * (Fase == 1 ? 7f : 8.5f) * R : 0f;
                    NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, alvoVel, 0.15f);
                    if ((t - 10) % passada == 0) Passo(9f, true);
                }
                else if (t == fimPassos)
                {
                    NPC.velocity.X = 0f;
                    Aviso(new Vector2(NPC.Center.X, NPC.Bottom.Y), 900f, 0f, 5);
                    Aviso(new Vector2(NPC.Center.X, NPC.Bottom.Y), 900f, MathHelper.Pi, 5);
                }
                else if (t == fimPassos + 14)
                {
                    Tocar("golpe1", 1.2f, -0.4f);
                    Tremor(22f);
                    Explosao(NPC.Bottom - new Vector2(0, 60f), NPC.width * 0.62f, 50);
                    Abalo(NPC.Center.X, NPC.width * 0.5f + (Fase == 1 ? 700f : 900f), 14f + Fase);
                    Onda(NPC.Bottom - new Vector2(0, 20f), 6f, 24, 1, 32);
                    for (int k = 0; k < 14; k++)
                        Vfx.Soltar(Vfx.PFumaca, NPC.Bottom + new Vector2(Main.rand.NextFloat(-1f, 1f) * NPC.width * 0.7f, -10f),
                            new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-3f, -0.5f)), new Color(150, 130, 100) * 0.7f, 120f, 50, 1.5f);
                    if (Fase >= 2)
                        for (int i = 0; i < 8; i++)
                            Atirar(NPC.Bottom - new Vector2(0, 50f), new Vector2((i - 3.5f) * 2.4f, Main.rand.NextFloat(-16f, -11f)), 30, 279 + i % 2 * 7, Pedra | ProjChefe.Brilho, 1.5f);
                }
                else if (t > fimPassos + 14 + 20)
                {
                    NPC.localAI[2]++;
                    if (NPC.localAI[2] >= (Fase == 3 ? 3 : Fase == 2 ? 2 : 1)) Mudar(Andar);
                    else Mudar(Pisao, 4);
                }
                break;
            }
            case Arremesso:
            {
                // arranca pedregulhos da montanha das costas e joga em arco onde o jogador vai estar
                Chao();
                NPC.velocity.X *= 0.8f;
                NPC.spriteDirection = -dir;
                int n = Fase == 1 ? 3 : 5;
                if (t >= 14 && (t - 14) % 12 == 0 && (t - 14) / 12 < n)
                {
                    Tocar("golpe2", 0.9f, Main.rand.NextFloat(-0.3f, 0f));
                    Vector2 de = Costas;
                    Vector2 para = alvo.Center + alvo.velocity * 30f + new Vector2(Main.rand.NextFloat(-90f, 90f), 0f);
                    Atirar(de, Arco(de, para, 52f), 36, 272 + (t / 12) % 3, Pedra, 2.4f);
                    if (Fase >= 2) Atirar(de, Arco(de, para + new Vector2(dir * 200f, 0f), 64f), 34, 286, Pedra | ProjChefe.Brilho | ProjChefe.Queima, 2f);
                }
                if (t > 26 + n * 12) Mudar(Andar);
                break;
            }
            case Runas:
            {
                // Pegadas de pedra: enquanto dura, onde o jogador para no chão a pedra vira runa e, se ele ainda estiver em
                // cima quando ela acende, fica petrificado por 1 segundo. Ele joga lascas de âmbar e pedregulhos para punir quem para.
                Chao();
                NPC.velocity.X *= 0.8f;
                NPC.spriteDirection = -dir;
                int dura = Fase == 3 ? 230 : 190;
                if (t == 10) { Tocar("golpe3", 1.1f, 0.2f); Tremor(8f); }
                if (t >= 10 && t < dura) Pegadas();
                if (t >= 30 && t < dura && t % 40 == 0)
                {
                    Tocar("golpe2", 0.8f, 0.2f);
                    Leque(Nucleo, alvo.Center, Fase == 2 ? 5 : 7, 0.7f, 9.5f * R, 30, 281, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.4f);
                }
                if (t >= 50 && t < dura && t % 48 == 24)
                {
                    Vector2 de = Costas;
                    Atirar(de, Arco(de, alvo.Center + alvo.velocity * 20f, 50f), 34, 272 + (t / 48) % 3, Pedra, 2.2f);
                }
                if (t > dura + 30) { runas.Clear(); Mudar(Andar); }
                break;
            }
            case Desabar:
            {
                // o corpo desmorona: chove pedra em toda a arena e o chão treme de tempos em tempos, lançando quem pisa nele
                Chao();
                NPC.velocity.X *= 0.8f;
                if (t == 1) { Tocar("golpe4", 1.3f, -0.5f); Tremor(14f); }
                if (t >= 16 && t < 190)
                {
                    if (t % 5 == 0)
                        Atirar(new Vector2(alvo.Center.X + Main.rand.NextFloat(-900f, 900f), alvo.Center.Y - 720f), new Vector2(Main.rand.NextFloat(-1f, 1f), 7f),
                            32, 272 + t % 3, ProjChefe.Gira | ProjChefe.Atravessa | ProjChefe.Acelera | ProjChefe.Cor(0), 1.8f);
                    if (t % 66 == 30)
                    {
                        Tocar("golpe1", 1f, -0.2f);
                        Abalo(NPC.Center.X, NPC.width * 0.5f + 1100f, 15f);
                    }
                }
                if (t > 205) Mudar(Andar);
                break;
            }
            case Abalado:
            {
                // de joelhos: leva dano cheio até se recompor
                Chao();
                NPC.velocity.X *= 0.7f;
                if (!Main.dedServ && t % 6 == 0)
                    Dust.NewDustPerfect(NPC.Top + new Vector2(Main.rand.NextFloat(-NPC.width * 0.4f, NPC.width * 0.4f), 20f), DustID.GemAmber, new Vector2(0, -2f), 0, default, 1.6f).noGravity = true;
                if (t > 210) Mudar(Andar);
                break;
            }
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaColosso>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Colosso(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(ColossoPetrificado));
}

// Veio de âmbar: o ponto fraco do colosso. Fica preso numa parte do corpo e passa todo o dano que leva para ele.
// ai[0] = colosso, ai[1] = vaga (0 joelho, 1 peito, 2 cabeça, 3 alto das costas)
public class VeioDeAmbar : ModNPC
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = NPC.height = (int)(22 * ColossoPetrificado.TamDaFase(2));
        NPC.lifeMax = 5200;
        NPC.damage = 0;
        NPC.defense = 20;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit42;
        NPC.DeathSound = SoundID.Item27;
        NPC.aiStyle = -1;
        NPC.dontCountMe = true;
        NPC.npcSlots = 0f;
        NPC.value = 0;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(5200 * Escala.Vida);
    }

    bool Pegar(out NPC c)
    {
        c = default;
        int i = (int)NPC.ai[0];
        if (i < 0 || i >= Main.maxNPCs) return false;
        c = Main.npc[i];
        return c.active && c.type == ModContent.NPCType<ColossoPetrificado>();
    }

    public override void AI()
    {
        if (!Pegar(out NPC c) || c.ModNPC is not ColossoPetrificado col) { NPC.active = false; return; }
        NPC.Center = col.PontoDoVeio((int)NPC.ai[1]);
        NPC.velocity = Vector2.Zero;
        NPC.localAI[0]++;
        Lighting.AddLight(NPC.Center, 1.1f, 0.75f, 0.2f);
        if (!Main.dedServ && Main.rand.NextBool(4))
            Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(24f, 24f), DustID.GemAmber, new Vector2(0, -1.5f), 0, default, 1.3f).noGravity = true;
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        // o dano no veio também desce para o colosso, inteiro
        if (Main.netMode != NetmodeID.MultiplayerClient && Pegar(out NPC c) && c.life > 1)
        {
            int resto = c.life - hit.Damage;
            if (resto <= 0) { c.life = 1; c.StrikeInstantKill(); }
            else { c.life = resto; c.netUpdate = true; }
        }
        if (Main.dedServ) return;
        for (int i = 0; i < (NPC.life <= 0 ? 26 : 4); i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GemAmber, hit.HitDirection * 2f, -2f, 0, default, 1.5f).noGravity = true;
    }

    public override void OnKill()
    {
        if (Pegar(out NPC c) && c.ModNPC is ColossoPetrificado col) col.Abalar();
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D t = ArteChefe.P(281);
        float pulso = 1f + 0.12f * (float)Math.Sin(NPC.localAI[0] * 0.15f);
        Color brilho = new(255, 200, 90);
        UtilV2.Brilho(NPC.Center, 46f * pulso, brilho);
        spriteBatch.Draw(t, NPC.Center - screenPos, null, Color.White, 0f, t.Size() / 2f, 2.6f * pulso, SpriteEffects.None, 0f);
        // mira em volta para o jogador achar o veio
        for (int i = 0; i < 4; i++)
        {
            float ang = NPC.localAI[0] * 0.04f + MathHelper.PiOver2 * i;
            Vector2 a = NPC.Center + ang.ToRotationVector2() * 40f * pulso;
            Vector2 b = NPC.Center + (ang + 0.6f).ToRotationVector2() * 40f * pulso;
            ArteChefe.Linha(a, b, brilho * 0.8f, 3f);
        }
        return false;
    }
}

// Estátua andante: pedra viva que caminha até o jogador e salta nele.
public class EstatuaAndante : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/ColossoPetrificado/ColossoPetrificadoLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<ColossoPetrificado>();
    protected override int Poeira => DustID.Stone;
    protected override float EscalaArte => Porte.Lacaio(ColossoPetrificado.Esc);

    public override void SetDefaults()
    {
        NPC.width = 58; NPC.height = 80;
        NPC.lifeMax = 3200; NPC.damage = 90; NPC.defense = 40;
        NPC.noGravity = false; NPC.noTileCollide = false; NPC.knockBackResist = 0.05f;
        NPC.HitSound = SoundID.NPCHit41; NPC.DeathSound = SoundID.NPCDeath43;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(true);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        int dir = p.Center.X > NPC.Center.X ? 1 : -1;
        NPC.spriteDirection = -dir;
        if (NPC.velocity.Y == 0f)
        {
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * 2.6f, 0.1f);
            bool perto = Math.Abs(p.Center.X - NPC.Center.X) < 260f;
            if (NPC.collideX || (perto && NPC.ai[2] % 70 == 0) || p.Bottom.Y < NPC.Top.Y - 80f && NPC.ai[2] % 50 == 0)
            {
                Atacando = true;
                quadroAtaque = 0;
                NPC.velocity = new Vector2(dir * 6.5f, p.Bottom.Y < NPC.Top.Y - 80f ? -12f : -8f);
                NPC.netUpdate = true;
            }
        }
        if (Main.netMode != NetmodeID.MultiplayerClient && NPC.ai[2] > 1500) NPC.StrikeInstantKill();
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) => target.AddBuff(ModContent.BuffType<Petrificando>(), 120);
}
