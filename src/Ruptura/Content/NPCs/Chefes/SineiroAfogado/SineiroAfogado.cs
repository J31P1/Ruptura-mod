using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaSineiroAfogado;

namespace Ruptura.Content.NPCs.Chefes.SineiroAfogado;

// Sineiro Afogado (chefe 5): na praia ou no Sonho Afogado. Anda pesado, salta e esmaga o chão com o sino-martelo.
// Fase 2: o badalo inverte a gravidade de quem estiver perto, e o sino solto na corrente gira por cima da cabeça e bate no chão.
// Fase 3: o sino vira fonte: jato em arco, maré de gêiseres que perseguem o jogador, anéis de som com brecha e a chuva que sobe.
// (as bolhas que perseguem ficaram só com o Coro de Quartzo)
[AutoloadBossHead]
public class SineiroAfogado : ChefeV4
{
    const int Andar = 0, Martelo = 1, Toque = 2, Badalo = 3, BadaloFinal = 4, Chamado = 5, SinoNoChao = 6, Jorro = 7, Geiser = 8, Bolhas = 9;

    // quadros extras da folha (tools/sineiro_sino.py): o corpo da fase 2 sem o sino e o sino sozinho, centrado pela argola
    static readonly Anim F2SemSino = new(138, 1), SinoSolto = new(139, 1);
    static readonly Anim F3Jorro = new(104, 8), F3Finca = new(112, 2), F3Repuxo = new(114, 5), F3Seca = new(119, 2);
    protected override bool GuardaFase => Estado != SinoNoChao;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaSineiroAfogado.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.7f, 0.35f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 6500;
    protected override int DanoBase => 36;
    protected override int DefesaBase => 16;
    protected override string NomeTrilha => "chefe05_sineiro";
    protected override int MusicaReserva => MusicID.Boss3;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/SineiroAfogado/SineiroAfogado_Fundo";
    public override Color CorTema => new(120, 220, 230);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraMarGelo>();
    protected override int PoeiraTema => DustID.Water;
    protected override bool VoaSempre => false;
    // três vezes maior (pedido do jogador): anda num chão imaginário como os outros gigantes
    public const float Esc = 3f;
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => 1.6f;
    protected override bool PisaNoAr => true;
    protected override float NucleoContato => 0.55f;
    protected override bool GolpeDeCorpo => Estado == Martelo && Timer > 14;
    // linha dos pés em pixels da arte abaixo do centro do quadro
    float PeArte { get { var (a, dy) = Fase == 1 ? (CaixaA1, CaixaDy1) : Fase == 2 ? (CaixaA2, CaixaDy2) : (CaixaA3, CaixaDy3); return dy + a / 2f; } }
    Vector2 DesvioBase => new(0f, NPC.height / 2f - PeArte * Esc);
    protected override Vector2 Desvio
    {
        get
        {
            // o desenho gira em volta dos pés (e não do meio): ao inclinar o corpo, o pé não sai do lugar
            Vector2 d = DesvioBase;
            float r = NPC.rotation;
            if (r != 0f) { float h = PeArte * Esc; d += new Vector2(h * (float)Math.Sin(r), h * (1f - (float)Math.Cos(r))); }
            return d;
        }
    }
    protected override Vector2 Esticar
    {
        get
        {
            int t = (int)Timer;
            if (Estado == Martelo && Fase > 1)
                return t < 14 ? new Vector2(1f + t * 0.006f, 1f - t * 0.009f) : !NoPiso ? new Vector2(0.95f, 1.07f) : Vector2.One;
            if (Estado == SinoNoChao && t >= 31 && t < 39) { float k = (39 - t) / 8f; return new Vector2(1f + 0.06f * k, 1f - 0.07f * k); }
            return Vector2.One;
        }
    }
    // o sino no desenho: nas costas (fase 1), pendurado atrás (fase 2), na cabeça com a boca para a frente (fase 3)
    Vector2 Sino => Estado == SinoNoChao ? BocaDoSinoSolto : Fase == 1 ? Ponto(-19.5f, -24.5f) : Fase == 2 ? Ponto(-29.5f, -21.5f) : Ponto(26.5f, -22f);
    static readonly int Som = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2);
    static readonly int Gota = ProjChefe.Gravidade | ProjChefe.Brilho | ProjChefe.Cor(2);

    // ---- fase 2: o sino solto na corrente (desenhado pelo jogo por cima do corpo sem sino)
    static readonly Vector2 MaosArte = new(24f, -40f);   // entre as duas mãos, em pixels da arte a partir do centro do quadro
    const float SinoAng0 = 146.7f, SinoComp = 38f;       // eixo do sino parado (graus) e distância da argola à boca
    Vector2 sinoArte = new(-6.5f, -40.5f);               // argola do sino, em pixels da arte
    float sinoAng = SinoAng0;
    static Vector2 Dir(float graus) => MathHelper.ToRadians(graus).ToRotationVector2();
    // ponto da arte no mundo sem a inclinação do corpo (o chão não inclina junto)
    Vector2 MundoReto(Vector2 arte) => NPC.Center + DesvioBase + new Vector2(arte.X * Face, arte.Y) * Esc;
    Vector2 BocaDoSinoSolto => MundoReto(sinoArte + Dir(sinoAng) * SinoComp);

    static readonly float[] SinoT = { 0, 14, 22, 27, 31, 58, 64, 72, 80 };
    void PoseDoSino(int t, float alcance)
    {
        // pancada: a boca do sino no chão, "alcance" pixels da arte à frente, com o eixo quase a prumo
        Vector2 rel = new Vector2(alcance, PeArte) - Dir(80f) * SinoComp - MaosArte;
        float thImp = MathHelper.ToDegrees((float)Math.Atan2(rel.Y, rel.X)) + 360f, lImp = rel.Length();
        // chaves: ângulo da corrente, comprimento solto, eixo do sino e inclinação do corpo (para a frente = positivo)
        float[] th = { 180.9f, 158f, 270f, 345f, thImp, thImp, 300f, 215f, 180.9f };
        float[] ls = { 30.5f, 31f, 46f, 70f, lImp, lImp, 52f, 36f, 30.5f };
        float[] ex = { SinoAng0, 118f, 245f, 372f, 440f, 440f, 320f, 200f, SinoAng0 };
        float[] inc = { 0f, -0.09f, 0f, 0.1f, 0.17f, 0.14f, 0.02f, -0.05f, 0f };
        int i = 0;
        while (i < SinoT.Length - 2 && t >= SinoT[i + 1]) i++;
        float k = MathHelper.Clamp((t - SinoT[i]) / (SinoT[i + 1] - SinoT[i]), 0f, 1f);
        k = i == 3 ? k * k : k * k * (3f - 2f * k);   // a descida acelera; o resto entra e sai macio
        sinoArte = MaosArte + Dir(MathHelper.Lerp(th[i], th[i + 1], k)) * MathHelper.Lerp(ls[i], ls[i + 1], k);
        sinoAng = MathHelper.Lerp(ex[i], ex[i + 1], k);
        if (t >= 31 && t < 58) sinoAng += (float)Math.Sin(t * 2.4f) * 5f * (58 - t) / 27f;   // o sino treme enquanto soa
        NPC.rotation = MathHelper.Lerp(inc[i], inc[i + 1], k) * Face;
    }

    void Corrente(Vector2 a, Vector2 b, Color luz)
    {
        Vector2 d = b - a;
        float comp = d.Length();
        if (comp < 2f) return;
        Vector2 u = d / comp;
        ArteChefe.Linha(a, b, ArteChefe.Mult(new Color(20, 26, 34), luz), 3f * Esc);
        int elo = 0;
        for (float x = 0f; x < comp; x += 4f * Esc, elo++)
            ArteChefe.Linha(a + u * x, a + u * Math.Min(comp, x + 3f * Esc),
                ArteChefe.Mult(elo % 2 == 0 ? new Color(128, 122, 108) : new Color(86, 86, 82), luz), (elo % 2 == 0 ? 1f : 2f) * Esc);
    }

    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (Estado != SinoNoChao) return;
        Texture2D tex = Terraria.GameContent.TextureAssets.Npc[Type].Value;
        Rectangle q = new(SinoSolto.Ini % Colunas * QL, SinoSolto.Ini / Colunas * QA, QL, QA);
        Color cor = CorDesenho(drawColor);
        Vector2 argola = MundoReto(sinoArte) + new Vector2(0f, NPC.gfxOffY);
        Corrente(Ponto(MaosArte.X, MaosArte.Y) + new Vector2(0f, NPC.gfxOffY), argola, cor);
        SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        spriteBatch.Draw(tex, argola - screenPos, q, cor, MathHelper.ToRadians(sinoAng - SinoAng0) * Face, new Vector2(QL / 2f, QA / 2f), NPC.scale * Esc, fx, 0f);
    }

    void Caixa(int fase)
    {
        Vector2 pe = NPC.Bottom;
        float l = fase == 1 ? CaixaL1 : fase == 2 ? CaixaL2 : CaixaL3;
        float a = fase == 1 ? CaixaA1 : fase == 2 ? CaixaA2 : CaixaA3;
        NPC.width = (int)(l * 0.5f * Esc);
        NPC.height = (int)(a * 0.72f * Esc);
        if (pe != Vector2.Zero) NPC.Bottom = pe;
    }

    // badalada: clarão e anel de gotas em volta do sino
    void Clarao(float forca)
    {
        Lighting.AddLight(Sino, 0.6f * forca, 1.2f * forca, 1.5f * forca);
        if (Main.dedServ) return;
        Vfx.Estouro(Sino, Vfx.Agua, 60f * forca, 8, false);
        Vfx.Choque(Sino, Vfx.Agua, 280f * forca, 24, 2);
        for (int i = 0; i < (int)(30 * forca); i++)
        {
            Vector2 v = (MathHelper.TwoPi * i / (30 * forca)).ToRotationVector2();
            Dust.NewDustPerfect(Sino + v * 30f, DustID.Water, v * 8f * forca, 0, default, 2f).noGravity = true;
        }
    }

    // passos pesados: o chão treme e espirra água
    float passo;
    void Passos()
    {
        float v = Math.Abs(NPC.velocity.X);
        if (!NoPiso || v < 0.5f) { NPC.rotation *= 0.8f; return; }
        float antes = (float)Math.Sin(passo);
        passo += v * 0.06f;
        float s2 = (float)Math.Sin(passo);
        NPC.rotation = s2 * 0.05f;
        if (Math.Sign(antes) != Math.Sign(s2))
        {
            Tremor(4f);
            Tocar("golpe1", 0.35f, -0.9f);
            if (!Main.dedServ)
                for (int i = 0; i < 10; i++)
                    Dust.NewDustPerfect(NPC.Bottom + new Vector2(Main.rand.NextFloat(-NPC.width * 0.4f, NPC.width * 0.4f), -4f), i % 2 == 0 ? DustID.Water : DustID.Smoke,
                        new Vector2(Main.rand.NextFloat(-2.5f, 2.5f), Main.rand.NextFloat(-3f, -0.5f)), 100, default, 1.6f);
        }
    }

    public override void SetDefaults()
    {
        base.SetDefaults();
        Caixa(1);
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath14;
        NPC.value = Item.buyPrice(gold: 8);
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : Fase == 2 ? F2Idle : F3Idle;
        bool anda = Math.Abs(NPC.velocity.X) > 0.6f;
        return (int)Estado switch
        {
            Martelo => Fase == 1 ? (F1Martelo, 4, false) : (idle, 4, true),
            Badalo => (F2Badalo, 4, false),
            BadaloFinal => (F3Badalo, 5, false),
            // cada golpe tem o seu desenho: na fase 1 o martelo bate no sino das costas, na 2 o sino balança, na 3 ele jorra
            Toque => Fase == 1 ? (F1Martelo, 3, true) : Fase == 2 ? (F2Badalo, 4, false) : (F3Jorro, 4, true),
            Chamado => Fase == 1 ? (F1Martelo, 3, false) : (idle, 4, true),
            SinoNoChao => (F2SemSino, 4, false),
            Jorro or Bolhas => (F3Jorro, 4, true),
            Geiser => Timer < 14 ? (F3Finca, 7, false) : Timer < 150 ? (F3Repuxo, 5, true) : (F3Seca, 8, true),
            _ => Fase == 1 && anda ? (F1Andar, 6, true) : (idle, anda ? 4 : 7, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(10f);
        ChamarAfogados(2);
        Caixa(nova);
        if (nova == 3) NPC.defense = DefesaBase - 6;
    }

    protected override void AoTransicionar(int t)
    {
        PisoVirtual(Alvo);
        NPC.velocity.X *= 0.9f;
        NPC.rotation *= 0.8f;
        if (t == 1) Tocar("golpe4", 1f, -0.4f);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(14f);
            Onda(5.5f, 22, 2);
            Onda(3.5f, 22, 2);
            Clarao(1.5f);
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Water, 0, -3f, 0, default, 1.5f);
    }

    protected override void AoMorrerAnim(int t)
    {
        PisoVirtual(Alvo);
        NPC.velocity.X *= 0.9f;
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Water, Main.rand.NextFloat(-3, 3), -3f, 0, default, 1.6f);
        if (t % 25 == 0) Tocar("golpe3", 0.6f, -0.6f + t / 200f);
        if (t == DuracaoMorte - 10) Tremor(16f);
    }

    void Onda(float vel, int batida, int cor)
    {
        if (Servidor)
            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjOnda>(), Escala.Proj(22), 0f, Main.myPlayer, vel, batida, cor);
    }

    void ChamarAfogados(int n)
    {
        int tipo = ModContent.NPCType<AfogadoDoSino>();
        for (int k = 0; k < n; k++)
            Chamar(tipo, Fase == 1 ? 3 : 5, Main.rand.NextFloat(-1f, 1f));
    }

    bool Chao() => PisoVirtual(Alvo);

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        bool noChao = NoPiso;
        Passos();
        Lighting.AddLight(NPC.Center, 0.3f, 0.6f, 0.7f);
        int dir = alvo.Center.X > NPC.Center.X ? 1 : -1;
        float dist = Vector2.Distance(alvo.Center, NPC.Center);

        // longe demais: sai da água e cai perto do jogador
        if (dist > 1500f && Servidor && Estado == Andar)
        {
            NPC.Bottom = alvo.Center + new Vector2(-dir * 500f, -500f);
            NPC.velocity = new Vector2(0f, 4f);
            NPC.netUpdate = true;
        }

        switch ((int)Estado)
        {
            case Andar:
            {
                Chao();
                float vel = (Fase == 1 ? 2.6f : Fase == 2 ? 3.2f : 3.9f) * R;
                NPC.direction = dir;
                NPC.spriteDirection = -dir;
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * vel, 0.07f);
                if (noChao && alvo.Bottom.Y < NPC.Top.Y - 80f) NPC.velocity.Y = -15f;
                // pequenas notas na fase 3 enquanto anda
                if (Fase == 3 && t % 50 == 25)
                    Leque(Sino, alvo.Center, 3, MathHelper.ToRadians(26), 7f, 18, 113 + t % 7, Som, 1.4f);
                bool longe = Math.Abs(alvo.Center.X - NPC.Center.X) > 900f || alvo.Bottom.Y < NPC.Top.Y - 260f;
                if (Servidor && noChao && (t > (Fase == 1 ? 110 : Fase == 2 ? 85 : 65) / R || (longe && t > 30)))
                {
                    int vivos = UtilV2.Contar(ModContent.NPCType<AfogadoDoSino>());
                    int g;
                    if (longe) g = Martelo;
                    else g = Fase switch
                    {
                        1 => vivos < 2 ? Sortear(Martelo, Toque, Chamado) : Sortear(Martelo, Toque),
                        2 => vivos < 2 ? Sortear(Martelo, SinoNoChao, Badalo, Toque, Chamado) : Sortear(Martelo, SinoNoChao, Badalo, Toque, SinoNoChao),
                        _ => Sortear(Martelo, BadaloFinal, Jorro, Geiser, Toque),
                    };
                    NPC.localAI[2] = 0;
                    Mudar(g);
                }
                break;
            }
            case Martelo:
            {
                // agacha, salta em cima do jogador e esmaga o chão; encadeia 2 ou 3 saltos
                Chao();
                if (t < 14)
                {
                    NPC.velocity.X *= 0.8f;
                    NPC.spriteDirection = -dir;
                    if (t == 2) Aviso(new Vector2(alvo.Center.X, UtilV2.Chao(alvo.Center)), 500f, -MathHelper.PiOver2, 2);
                }
                else if (t == 14)
                {
                    float dx = alvo.Center.X + alvo.velocity.X * 18f - NPC.Center.X;
                    float alto = Math.Max(0f, NPC.Bottom.Y - alvo.Bottom.Y);
                    NPC.velocity = new Vector2(MathHelper.Clamp(dx / 40f, -18f, 18f) * R, -14f - Math.Min(8f, alto / 36f));
                    Tocar("golpe1", 0.9f, -0.2f);
                    NPC.netUpdate = true;
                }
                else if (t > 20 && noChao)
                {
                    // aterrissou: onda pelo chão, destroços e um anel curto
                    Tocar("golpe2");
                    Tremor(16f);
                    Clarao(1.2f);
                    Poeira(DustID.Water, 40, 8f, 2f);
                    for (int c = 1; c <= 3 + Fase; c++)
                        for (int s2 = -1; s2 <= 1; s2 += 2)
                            Coluna(NPC.Center.X + s2 * (NPC.width * 0.4f + c * 100f), NPC.Bottom.Y, 300f + c * 20f, 8 + c * 5, 2, 20);
                    float y = NPC.Bottom.Y - 22f;
                    int forca = 1 + Fase;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Atirar(new Vector2(NPC.Center.X, y - 8f), new Vector2(s * (8f + Fase), 0f), 22, 356, Som, 2.2f);
                        if (Fase >= 2)
                            Atirar(new Vector2(NPC.Center.X, y), new Vector2(s * 5.5f, 0f), 22, 355, Som, 1.5f);
                    }
                    // depois dos gêiseres, espinheiros do fundo brotam do chão entre eles e crescem para cima, um atrás do outro
                    // para os dois lados (como o Vilethorn): mais colunas e mais altas a cada fase
                    for (int c2 = 1; c2 <= 3 + forca; c2++)
                        for (int s3 = -1; s3 <= 1; s3 += 2)
                        {
                            float ex = NPC.Center.X + s3 * (NPC.width * 0.4f + c2 * 100f - 50f);
                            if (!AcharChao(ex, NPC.Bottom.Y - 96f, 14, out float ey)) continue;
                            Espinheiro(new Vector2(ex, ey + 8f), new Vector2(s3 * 0.2f, -1f), 4 + Fase + c2 % 2, 18, ProjChefe.Cor(0), 4 + c2 * 2);
                        }
                    Onda(4f, 20, 2);
                    Vfx.Choque(NPC.Bottom, Vfx.Agua, 460f, 24, 2);
                    int voltas = Fase == 3 ? 3 : 2;
                    if (NPC.localAI[2] + 1 < voltas && Servidor) { NPC.localAI[2]++; Mudar(Martelo, 4); }
                    else Mudar(Andar);
                }
                else if (t > 160) Mudar(Andar);
                break;
            }
            case Toque:
            {
                Chao();
                NPC.velocity.X *= 0.85f;
                NPC.spriteDirection = -dir;
                if (t == 12 || t == 40)
                {
                    Tocar("golpe3", 1f, t == 12 ? 0f : 0.25f);
                    Tremor(5f);
                    Onda(4.6f, 24, 2);
                    Anel(Sino, 14 + Fase * 2, 5f, 18, 112, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), t * 0.1f, 1.5f);
                    Leque(Sino, alvo.Center, 3, 0.5f, 8f * R, 18, 355, Som, 1.5f);
                    Clarao(1f);
                }
                if (t > 66) Mudar(Andar);
                break;
            }
            case Badalo:
            {
                // o grande badalo: inverte a gravidade de quem está perto e solta sinos de cima e de baixo
                Chao();
                NPC.velocity.X *= 0.85f;
                NPC.spriteDirection = -dir;
                if (t == 22)
                {
                    Tocar("golpe4", 1.1f, -0.3f);
                    Tremor(18f);
                    Onda(6f, 26, 2);
                    Onda(3.8f, 26, 5);
                    Clarao(2f);
                    for (int k = 0; k < 6; k++) RaioCeu(alvo.Center.X + (k - 2.5f) * 220f, alvo.Bottom.Y, 30 + k * 4, 2, 0, 20);
                    if (!Main.dedServ && Main.LocalPlayer.active && Main.LocalPlayer.Distance(NPC.Center) < 2200f)
                        EfeitosChefesPlayer.Inverter(Main.LocalPlayer, Fase == 3 ? 120 : 170);
                }
                if (t > 30 && t < 150 && t % (Fase == 3 ? 8 : 11) == 0)
                {
                    bool deCima = (t / 11) % 2 == 0;
                    Vector2 pos = alvo.Center + new Vector2(Main.rand.NextFloat(-640f, 640f), deCima ? -560f : 560f);
                    Atirar(pos, new Vector2(0f, deCima ? 5.5f : -5.5f), 20, 112, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.8f);
                }
                if (t > 160) Mudar(Andar);
                break;
            }
            case BadaloFinal:
            {
                // três anéis de som, cada um com uma brecha num lugar diferente, e a chuva que cai para cima
                Chao();
                NPC.velocity.X *= 0.85f;
                NPC.spriteDirection = -dir;
                if (t == 16 || t == 42 || t == 68)
                {
                    Tocar("golpe4", 0.9f, (t - 16) / 120f);
                    Tremor(12f);
                    Clarao(1.4f);
                    int n = 36;
                    float brecha = (alvo.Center - NPC.Center).ToRotation() + Main.rand.NextFloat(-1.2f, 1.2f);
                    for (int i = 0; i < n; i++)
                    {
                        float a = MathHelper.TwoPi * i / n;
                        float dif = Math.Abs(MathHelper.WrapAngle(a - brecha));
                        if (dif < 0.42f) continue;
                        Atirar(Sino, a.ToRotationVector2() * 5.5f, 20, 113 + i % 7, Som, 1.6f);
                    }
                }
                if (t > 20 && t < 110 && t % 4 == 0)
                    Atirar(alvo.Center + new Vector2(Main.rand.NextFloat(-720f, 720f), 600f), new Vector2(0f, -7.5f), 18, 152 + Main.rand.Next(8),
                        ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2), 1f);
                if (t > 118) Mudar(Andar);
                break;
            }
            case SinoNoChao:
            {
                // fase 2: gira o sino por cima da cabeça e bate com ele no chão, à frente. A pancada levanta gêiseres para os
                // dois lados e cristas de choque rente ao chão; o sino fica soando e solta mais dois anéis de som.
                Chao();
                NPC.velocity.X *= 0.8f;
                if (t <= 1)
                {
                    NPC.spriteDirection = -dir;
                    NPC.localAI[0] = MathHelper.Clamp(Math.Abs(alvo.Center.X - NPC.Center.X) / Esc, 78f, 122f);
                    NPC.netUpdate = true;
                    Tocar("golpe1", 0.8f, -0.5f);
                }
                float alcance = NPC.localAI[0] <= 0f ? 90f : NPC.localAI[0];
                PoseDoSino(t, alcance);
                Vector2 pancada = MundoReto(new Vector2(alcance, PeArte));
                if (t == 12) Aviso(pancada, 420f, -MathHelper.PiOver2, 2);
                if (t >= 20 && t < 31 && !Main.dedServ)
                {
                    Vector2 b = BocaDoSinoSolto;
                    Vfx.Soltar(Vfx.PGlow, b, Vector2.Zero, Vfx.Agua, 130f, 9);
                    Vfx.Soltar(Vfx.PFaisca, b, Main.rand.NextVector2Circular(3f, 3f), Color.White, 40f, 10, 0f, 0.9f);
                }
                if (t == 31)
                {
                    Tocar("golpe4", 1.2f, -0.2f);
                    Tocar("golpe2");
                    Tremor(20f);
                    Vfx.Estouro(pancada, Vfx.Agua, 150f, 22);
                    Vfx.Choque(pancada, Vfx.Agua, 560f, 26, 2);
                    Vfx.Clarao(Vfx.Agua, 0.18f);
                    if (!Main.dedServ)
                        for (int i = 0; i < 30; i++)
                            Dust.NewDustPerfect(pancada + new Vector2(Main.rand.NextFloat(-70f, 70f), -6f), i % 3 == 0 ? DustID.Smoke : DustID.Water,
                                new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-9f, -2f)), 80, default, 1.8f);
                    Explosao(pancada - new Vector2(0f, 40f), 150f, 30);
                    for (int c = 1; c <= 5; c++)
                        for (int s2 = -1; s2 <= 1; s2 += 2)
                            Coluna(pancada.X + s2 * c * 110f, pancada.Y, 320f + c * 24f, 6 + c * 6, 2, 22);
                    for (int s2 = -1; s2 <= 1; s2 += 2)
                    {
                        Atirar(pancada + new Vector2(s2 * 30f, -30f), new Vector2(s2 * 9.5f, 0f), 24, 356, Som, 2.2f);
                        Atirar(pancada + new Vector2(s2 * 30f, -24f), new Vector2(s2 * 6f, 0f), 22, 356, Som, 1.6f);
                    }
                    for (int i = 0; i < 8; i++)
                        Atirar(pancada - new Vector2(0f, 30f), new Vector2(Main.rand.NextFloat(-7f, 7f), Main.rand.NextFloat(-12f, -6f)), 18, 357, Gota | ProjChefe.Atravessa, 1f);
                    Onda(pancada, 5.5f, 22, 2, 22);
                }
                if (t == 41 || t == 51)
                {
                    Vector2 b = BocaDoSinoSolto;
                    Tocar("golpe3", 0.9f, t == 41 ? 0.1f : 0.3f);
                    Tremor(5f);
                    Onda(b, 4.4f, 24, 2, 22);
                    Anel(b, 12, 5.5f * R, 20, 355, Som, t * 0.2f, 1.3f);
                    Vfx.Choque(b, Vfx.Agua, 300f, 22, 2);
                }
                if (t >= 80)
                {
                    NPC.rotation = 0f;
                    if (NPC.localAI[2] < 1 && Servidor) { NPC.localAI[2]++; Mudar(SinoNoChao, 0); }
                    else Mudar(Andar);
                }
                break;
            }
            case Jorro:
            {
                // fase 3: o sino na cabeça vira mangueira. O jato sai da boca do sino em arco e varre de perto para longe
                // (ou de longe para perto); onde a água cai, sobe um repuxo.
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t <= 1) { NPC.spriteDirection = -dir; NPC.localAI[0] = Main.rand.NextBool() ? 1 : -1; NPC.netUpdate = true; Tocar("golpe1", 0.9f, 0.3f); }
                Vector2 b = Sino;
                if (t < 18) Vfx.Carga(b, Vfx.Agua, 120f, 3);
                const int Dur = 84;
                if (t >= 18 && t < 18 + Dur)
                {
                    float k = (t - 18) / (float)Dur;
                    if (NPC.localAI[0] < 0f) k = 1f - k;
                    Vector2 cai = new(NPC.Center.X + Face * MathHelper.Lerp(170f, 1000f, k), alvo.Bottom.Y);
                    if (t % 2 == 0)
                        Atirar(b, Arco(b, cai, 34f + k * 14f) + Main.rand.NextVector2Circular(0.5f, 0.5f), 20, 357, Gota, 1.1f);
                    if (t % 12 == 6) { Coluna(cai.X, cai.Y, 240f, 30, 2, 20); Tocar("golpe2", 0.35f, 0.6f); }
                    if (!Main.dedServ && t % 2 == 0)
                        Vfx.Soltar(Vfx.PFumaca, b, new Vector2(Face * 5f, -2f) + Main.rand.NextVector2Circular(1.5f, 1.5f), Vfx.Agua * 0.4f, 60f, 20, 1.5f, 0.94f);
                }
                if (t > 18 + Dur + 20) Mudar(Andar);
                break;
            }
            case Geiser:
            {
                // fase 3, maré alta: finca o sino no chão e um repuxo enorme sobe dele. Depois a maré persegue o jogador:
                // gêiseres sobem um atrás do outro, cada um um passo mais perto de onde ele está. Cada gêiser avisa antes de
                // subir, então quem não para de andar escapa e quem para leva o jato. A água que subiu volta em chuva.
                Chao();
                NPC.velocity.X *= 0.8f;
                if (t <= 1) { NPC.spriteDirection = -dir; Tocar("golpe4", 1f, -0.5f); }
                Vector2 pe = NPC.Bottom + new Vector2(Face * NPC.width * 0.25f, 0f);
                if (t < 30) Vfx.Carga(pe - new Vector2(0f, 50f), Vfx.Agua, 220f, 4);
                if (t == 30)
                {
                    Tremor(18f);
                    Tocar("golpe2", 1.1f, -0.3f);
                    Coluna(pe.X, pe.Y, 900f, 4, 2, 26);
                    Vfx.Choque(pe, Vfx.Agua, 620f, 28, 2);
                    Onda(5f, 22, 2);
                }
                const int Passos = 12, Ritmo = 8;
                if (t == 36) { NPC.localAI[0] = pe.X; NPC.netUpdate = true; }
                if (t >= 40 && t < 40 + Passos * Ritmo && (t - 40) % Ritmo == 0)
                {
                    if ((t - 40) % (Ritmo * 2) == 0) Tocar("golpe2", 0.5f, 0.2f + (t - 40) / 200f);
                    if (Servidor)
                    {
                        float x = NPC.localAI[0];
                        x += MathHelper.Clamp(alvo.Center.X - x, -140f, 140f);
                        NPC.localAI[0] = x;
                        Coluna(x, alvo.Bottom.Y, 520f, 20, 2, 22);
                    }
                }
                if (t > 50 && t < 150 && t % 5 == 0)
                    Atirar(alvo.Center + new Vector2(Main.rand.NextFloat(-760f, 760f), -620f), new Vector2(Main.rand.NextFloat(-1f, 1f), 6f), 18, 357, Gota, 1f);
                if (t > 166) Mudar(Andar);
                break;
            }
            case Chamado:
            {
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t == 12) { Tocar("golpe1", 0.8f, 0.4f); ChamarAfogados(2); }
                if (t > 40) Mudar(Andar);
                break;
            }
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaSineiro>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in SaqueCatalogo.Regras(Origem.SineiroAfogado, 1.2f)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(SineiroAfogado));
}

// Afogado do sino: anda até o jogador e, de vez em quando, joga um sininho em arco.
public class AfogadoDoSino : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/SineiroAfogado/SineiroAfogadoLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<SineiroAfogado>();
    protected override int Poeira => DustID.Water;

    public override void SetDefaults()
    {
        NPC.width = 22; NPC.height = 36;
        NPC.lifeMax = 180; NPC.damage = 22; NPC.defense = 8;
        NPC.knockBackResist = 0.4f;
        NPC.HitSound = SoundID.NPCHit1; NPC.DeathSound = SoundID.NPCDeath2;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest();
        Player p = Main.player[NPC.target];
        int dir = p.Center.X > NPC.Center.X ? 1 : -1;
        NPC.ai[2]++;
        if (NPC.velocity.Y == 0f) NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * (2.2f + NPC.ai[1] * 0.4f), 0.1f);
        if (NPC.collideX && NPC.velocity.Y == 0f) NPC.velocity.Y = -6.5f;
        NPC.spriteDirection = -dir;
        if (NPC.ai[2] % 170 == 120)
        {
            Atacando = true;
            quadroAtaque = 0;
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                Vector2 d = p.Center - NPC.Center;
                Vector2 v = new(MathHelper.Clamp(d.X / 40f, -8f, 8f), -7f);
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, v, ModContent.ProjectileType<ProjChefe>(), Escala.Proj(16), 0f, Main.myPlayer,
                    112, ProjChefe.Gravidade | ProjChefe.Brilho | ProjChefe.Cor(0), 0.9f);
            }
        }
    }
}
