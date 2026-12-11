using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Musica;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaTeceloaSemRosto;

namespace Ruptura.Content.NPCs.Chefes.TeceloaSemRosto;

// A Tecelã Sem Rosto (chefe 15): Ilvane, a última dos Tecelões, que tirou o próprio rosto para não ter mais medo e quer
// desfazer o Véu ponto por ponto. Ela luta costurando: as agulhas deixam fios esticados no ar, os ecos são os chefes
// que o jogador já venceu, bordados de novo por um instante, e o que ela apaga some do mundo por alguns segundos.
//   fase 1 (porcelana): o Bastidor (um aro de bordado cai e as agulhas costuram dentro dele), um eco dos primeiros
//   chefes, desfaz o manto em espiral
//   fase 2 (as mãos de agulha): Ponto atrás (a agulha vai e volta pelo mesmo caminho), o puxão que prende pelo fio
//   fase 3 (o manto rasga): apaga pedaços do mundo, Ponto cruz (pares de agulhas se cruzam em X nos pontos marcados),
//   dois ecos de qualquer chefe
//   fase 4 (o bordado inteiro): gigante. O Desenho do Véu aparece apagado e vai sendo preenchido por partes (fique nas
//   vazias) e, uma vez, vem o último bordado: vinte segundos sem poder ser ferida, refazendo a luta toda. Quem sobrevive
//   a encontra exausta.
[AutoloadBossHead]
public class TeceloaSemRosto : ChefeV5
{
    const int Pairar = 0, Agulhas = 1, Ecos = 2, Desfazer = 3, Estocada = 4, Puxar = 5, Bordado = 6, Apagar = 7, Refazer = 8,
        Final = 9, Exausta = 10, Lacaios = 11;
    // 0.8.0n: arte nova em quadros de 128 px. A escala subiu para ela manter o tamanho na tela nas fases 1 a 3
    // (antes 5,5 com o desenho de ~137 px de altura); a fase 4 segue o Porte (150%).
    public const float EscP = 6.7f, EscG = Porte.Tecela;

    bool finalFeito;
    int refazeres, golpes, faixa = -1;
    Vector2 marca;
    Texture2D folha2;

    static readonly int[] EcosF1 = { EcoFerro, EcoCoro, EcoMae, EcoMariposa, EcoEscaravelho, EcoSineiro };
    static readonly int[] EcosF2 = { EcoLanterneira, EcoCavaleiro, EcoMatriarca, EcoHidra, EcoFerreiro, EcoMicelia, EcoArauto, EcoEclipse, EcoColosso, EcoEngrenagem };
    static readonly int[] EcosTodos = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19 };

    // a fase 4 (e a troca para ela, e a morte) fica na segunda folha (as duas com quadros de 128 px desde a 0.8.0n)
    bool Folha2 => Fase >= 4 || Estado == Morrendo || (Estado == Transicao && Fase == 3);

    protected override int QL => Folha2 ? L2 : L;
    protected override int QA => Folha2 ? A2 : A;
    protected override int Colunas => Folha2 ? Colunas2 : FolhaTeceloaSemRosto.Colunas;
    protected override Texture2D FolhaTex => Folha2 ? Tex(ref folha2, "2") : base.FolhaTex;
    protected override int TotalFases => 4;
    // o vestido balança enquanto ela flutua (a forma de aranha da última fase é rígida)
    protected override int BarraSolta => Folha2 || Estado == Morrendo ? 0 : 80;
    protected override float[] Limiares => new[] { 0.75f, 0.45f, 0.15f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : deFase == 2 ? Trans23 : Trans34;
    protected override Anim AnimMorte => Morte;
    protected override Anim IdleDaFase(int f) => f == 1 ? F1Idle : f == 2 ? F2Idle : f == 3 ? F3Idle : F4Idle;
    protected override int DuracaoTransicao => Fase == 3 ? 120 : 76;
    protected override int DuracaoMorte => 150;
    protected override int VidaBase => 4000000;
    protected override int DanoBase => 185;
    protected override int DefesaBase => 80;
    protected override string NomeTrilha => "chefe15_tecela_a";
    protected override int MusicaReserva => MusicID.MoonLord;
    const string Pasta = "Ruptura/Content/NPCs/Chefes/TeceloaSemRosto/TeceloaSemRosto";
    public override string Fundo => Fase >= 3 || (Estado == Transicao && Fase == 2) ? Pasta + "_FundoB" : Pasta + "_Fundo";
    public override Color CorTema => Fase >= 4 ? new Color(255, 200, 90) : Fase == 3 ? new Color(255, 220, 140) : new Color(220, 226, 255);
    protected override Color CorEco => Fase >= 3 ? new Color(255, 215, 130) : new Color(200, 215, 255);
    protected override int DanoEco => Fase >= 3 ? 58 : 54;
    protected override ModBossBar Barra => ModContent.GetInstance<BarraVeu>();
    protected override int PoeiraTema => Fase >= 3 ? DustID.GoldFlame : DustID.SilverFlame;
    protected override float EscalaArte =>
        Fase >= 4 ? EscG : Estado == Transicao && Fase == 3 ? MathHelper.Lerp(EscP, EscG, MathHelper.Clamp(Timer / DuracaoTransicao, 0f, 1f)) : EscP;
    protected override float EscalaTiro => Fase >= 4 ? 1.9f : 1.6f;
    protected override float NucleoContato => 0.45f;
    protected override float Folga => NPC.height * 0.5f + 150f;
    protected override float Rastro => Estado == Apagar ? 0.6f : 0f;

    Vector2 Mao => Fase >= 4 ? Ponto(38f, 10f) : Ponto(28f, -18f);
    public override Vector2 OrigemDoLaser => Mao;
    protected override Vector2[] PontosDeAtaque => new[] { Mao };

    static readonly int Agulha = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);
    static readonly int Ouro = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5);

    // ---- Bastidor: o aro de bordado cai numa região e as agulhas costuram dentro dele, de borda a borda.
    // Todos sabem onde o aro está (para desenhar); só o servidor solta as agulhas.
    struct Aro { public Vector2 C; public uint Nasce; public float Semente; }
    readonly List<Aro> aros = new();
    const float RaioAro = 270f;
    const int QuedaAro = 28, CosturaAro = 126, PassoAro = 6;

    static void CordaDoAro(Aro a, int k, out Vector2 de, out Vector2 para)
    {
        float ang = a.Semente + k * 2.39996f;
        float abre = MathHelper.Pi * (0.55f + 0.35f * (float)Math.Sin(k * 1.7f + a.Semente));
        de = a.C + ang.ToRotationVector2() * RaioAro;
        para = a.C + (ang + abre).ToRotationVector2() * RaioAro;
    }

    void SoltarAro(Vector2 c, float semente)
    {
        if (aros.Count >= 4) return;
        aros.Add(new Aro { C = c, Nasce = Main.GameUpdateCount, Semente = semente });
        Tocar("golpe1", 0.9f, 0.2f);
    }

    void CuidarDosAros()
    {
        if (aros.Count == 0) return;
        uint agora = Main.GameUpdateCount;
        for (int i = aros.Count - 1; i >= 0; i--)
        {
            Aro a = aros[i];
            int idade = (int)(agora - a.Nasce);
            if (idade > QuedaAro + CosturaAro + 24) { aros.RemoveAt(i); continue; }
            if (idade == QuedaAro)
            {
                Tremor(5f);
                Tocar("golpe3", 0.7f, 0.4f);
                if (!Main.dedServ) Vfx.Choque(a.C, CorTema, RaioAro * 2f, 16);
            }
            int ic = idade - QuedaAro;
            if (ic >= 0 && ic < CosturaAro && ic % PassoAro == 0)
            {
                CordaDoAro(a, ic / PassoAro, out Vector2 de, out Vector2 para);
                float v = 24f * R;
                int id = Atirar(de, (para - de).SafeNormalize(Vector2.UnitX) * v, 52, 304 + ic / PassoAro % 16, Agulha, 1.2f);
                if (id >= 0 && id < Main.maxProjectiles) { Main.projectile[id].timeLeft = Math.Max(2, (int)(Vector2.Distance(de, para) / v)); Main.projectile[id].netUpdate = true; }
            }
        }
    }

    // ---- Ponto atrás e Ponto cruz: agulhas marcadas para sair numa hora certa, de um ponto a outro (só o servidor)
    struct Ponto { public Vector2 De, Para; public uint Quando; public float Vel; public bool SoAviso; }
    readonly List<Ponto> pontos = new();

    void Agendar(Vector2 de, Vector2 para, uint quando, float vel, bool soAviso = false)
    {
        if (Servidor && pontos.Count < 240) pontos.Add(new Ponto { De = de, Para = para, Quando = quando, Vel = vel, SoAviso = soAviso });
    }

    void CuidarDosPontos()
    {
        if (!Servidor || pontos.Count == 0) return;
        uint agora = Main.GameUpdateCount;
        for (int i = pontos.Count - 1; i >= 0; i--)
        {
            Ponto pt = pontos[i];
            if (pt.Quando > agora) continue;
            pontos.RemoveAt(i);
            if (agora - pt.Quando > 10) continue;
            Vector2 d = pt.Para - pt.De;
            if (pt.SoAviso) { Aviso(pt.De, d.Length(), d.ToRotation(), 5); continue; }
            int id = Atirar(pt.De, d.SafeNormalize(Vector2.UnitX) * pt.Vel, 54, 304 + i % 16, Agulha, 1.35f);
            if (id >= 0 && id < Main.maxProjectiles) { Main.projectile[id].timeLeft = Math.Max(2, (int)(d.Length() / pt.Vel)); Main.projectile[id].netUpdate = true; }
        }
    }

    // Ponto atrás: numa linha que passa por c, a agulha anda dois passos e volta um, de uma ponta à outra
    static readonly float[] PassosAtras = { -900f, -300f, -600f, 0f, -300f, 300f, 0f, 600f, 300f, 900f };
    int PontoAtras(Vector2 c, float ang, float vel, int espera = 30)
    {
        Vector2 d = ang.ToRotationVector2();
        uint quando = Main.GameUpdateCount + (uint)espera;
        uint ini = quando;
        for (int i = 0; i + 1 < PassosAtras.Length; i++)
        {
            Agendar(c + d * PassosAtras[i], c + d * PassosAtras[i + 1], quando, vel);
            quando += (uint)Math.Max(2, (int)(Math.Abs(PassosAtras[i + 1] - PassosAtras[i]) / vel));
        }
        // a linha da costura fica marcada enquanto a agulha trabalha
        for (uint a = Main.GameUpdateCount; a < quando; a += 45) Agendar(c - d * 1000f, c + d * 1000f, a, 1f, true);
        return (int)(quando - ini) + espera;
    }

    // Ponto cruz: pontos marcados em volta do jogador; em cada um, duas agulhas chegam juntas e se cruzam em X
    void PontoCruz(Player alvo, int k)
    {
        if (!Servidor) return;
        Vector2 c = alvo.Center + alvo.velocity * 16f;
        const float Dist = 620f;
        float vel = 26f * R;
        const int Espera = 34;
        int n = Fase >= 4 ? 6 : 5;
        for (int i = 0; i < n; i++)
        {
            Vector2 m = i == 0 ? c : c + (k * 0.9f + MathHelper.TwoPi * i / (n - 1)).ToRotationVector2() * 230f;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Vector2 d = (k % 2 == 0 ? new Vector2(sd, 1f) : new Vector2(1f, sd)).SafeNormalize(Vector2.UnitY);
                Aviso(m - d * Dist, Dist * 2f, d.ToRotation(), 5);
                Agendar(m - d * Dist, m + d * Dist, Main.GameUpdateCount + Espera, vel);
            }
        }
    }

    // ---- Desenho do Véu: uma grade em volta do jogador com um desenho; as partes (1 a 4) se preenchem uma depois da
    // outra e queimam; as casas com ponto nunca se preenchem: são o lugar seguro.
    static readonly string[][] Desenhos =
    {
        new[] { "12.3.21", "2.343.2", ".34.43.", "2.343.2", "12.3.21" },
        new[] { "1.23.41", ".23.412", "23.412.", "3.412.3", ".412.34" },
        new[] { "4321234", "3.....3", "2.414.2", "3.....3", "4321234" },
    };
    const int DesCol = 7, DesLin = 5, AvisoDes = 24, FimDes = 250;
    const float DesW = 200f, DesH = 180f;
    Vector2 marcaDes;
    int desenho;
    static int TempoDoGrupo(int g) => 50 + (g - 1) * 45;
    int GrupoDaCasa(int cx, int cy)
    {
        char ch = Desenhos[desenho % Desenhos.Length][cy][cx];
        return ch == '.' ? 0 : ch - '0';
    }
    Rectangle Casa(int cx, int cy) => new((int)(marcaDes.X - DesCol * DesW / 2f + cx * DesW), (int)(marcaDes.Y - DesLin * DesH / 2f + cy * DesH), (int)DesW, (int)DesH);

    void QueimarDesenho(int t)
    {
        if (Main.dedServ || t >= FimDes) return;
        Player lp = Main.LocalPlayer;
        if (!lp.active || lp.dead || lp.immune) return;
        for (int cy = 0; cy < DesLin; cy++)
            for (int cx = 0; cx < DesCol; cx++)
            {
                int g = GrupoDaCasa(cx, cy);
                if (g == 0 || t < TempoDoGrupo(g)) continue;
                Rectangle r = Casa(cx, cy);
                r.Inflate(-12, -12);
                if (!r.Intersects(lp.Hitbox)) continue;
                lp.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), Math.Max(80, (int)(NPC.damage * 0.7f)), lp.Center.X < r.Center.X ? -1 : 1);
                return;
            }
    }

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = (int)(CaixaL1 * 0.4f * EscP);
        NPC.height = (int)(CaixaA1 * 0.8f * EscP);
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath6;
        NPC.value = Item.buyPrice(platinum: 2);
    }

    public override void SendExtraAI(System.IO.BinaryWriter writer)
    {
        writer.Write(marca.X); writer.Write(marca.Y);
        writer.Write(finalFeito); writer.Write((byte)Math.Min(250, refazeres));
    }

    public override void ReceiveExtraAI(System.IO.BinaryReader reader)
    {
        marca = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        finalFeito = reader.ReadBoolean(); refazeres = reader.ReadByte();
    }

    // na fase 4 o bordado inteiro a protege: só metade do dano passa, menos quando ela está exausta
    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Fase >= 4 && Estado != Exausta) modifiers.FinalDamage *= 0.5f;
        if (Estado == Exausta) modifiers.FinalDamage *= 1.25f;
    }

    // música, e a caixa de colisão que cresce com a fase 4
    void Cena()
    {
        if (!Main.dedServ)
        {
            int f = Fase >= 3 ? 1 : 0;
            if (f != faixa)
            {
                faixa = f;
                Music = Trilha.Slot(f == 1 ? "chefe15_tecela_b" : "chefe15_tecela_a", MusicaReserva);
            }
        }
        bool g = Fase >= 4;
        int w = g ? (int)(CaixaL4 * 0.3f * EscG) : (int)(CaixaL1 * 0.4f * EscP);
        int h = g ? (int)(CaixaA4 * 0.62f * EscG) : (int)(CaixaA1 * 0.8f * EscP);
        if (NPC.width == w && NPC.height == h) return;
        Vector2 c = NPC.Center;
        NPC.width = w; NPC.height = h;
        NPC.Center = c;
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        int e = (int)Estado;
        if (Fase >= 4) return e == Pairar || e == Exausta || e == Lacaios ? (F4Idle, e == Exausta ? 10 : 6, true) : e == Final ? (F4Final, 6, true) : (F4Refazer, 5, true);
        if (Fase == 3) return e == Pairar || e == Lacaios ? (F3Idle, 6, true) : e == Apagar ? (F3Apagar, 4, true) : (F3Bordado, 4, true);
        if (Fase == 2) return e == Pairar || e == Lacaios ? (F2Idle, 6, true) : e == Puxar || e == Ecos ? (F2Puxar, 5, true) : (F2Estocada, 4, true);
        return e switch
        {
            Agulhas => (F1Agulhas, 4, true),
            Ecos => (F1Ecos, 5, true),
            Desfazer => (F1Desfazer, 4, true),
            _ => (F1Idle, 6, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(nova >= 4 ? 20f : 14f);
        LimparTiros();
        golpes = 2;
    }

    protected override void AoTransicionar(int t)
    {
        Cena();
        if (t == 1) { FecharEcos(); Tocar(Fase == 3 ? "golpe8" : "golpe4", 1.3f, -0.4f); }
        Poeira(Fase >= 2 ? DustID.GoldFlame : DustID.SilverFlame, 3, 8f, 1.7f);
        if (Fase == 3)
        {
            EscuridaoSystem.Pedir(0.6f);
            if (t % 20 == 0) { Tremor(8f); Anel(NPC.Center, 18, 6f + t / 20, 44, 328 + t / 20 % 8, Ouro, t * 0.07f, 1.3f); }
        }
        else if (t == DuracaoTransicao / 2)
        {
            Tremor(10f);
            Anel(NPC.Center, 20, 7f, 42, 320, Agulha, Main.rand.NextFloat(), 1.3f);
        }
    }

    protected override void AoMorrerAnim(int t)
    {
        Cena();
        if (t == 1) { FecharEcos(); LimparTiros(); LimparTipo(ModContent.NPCType<AgulhaViva>()); }
        Poeira(DustID.GoldFlame, 4, 10f, 1.9f);
        if (t % 18 == 0) { Tocar("dano", 0.8f, t / 150f); Tremor(5f); }
        if (!Main.dedServ && t % 6 == 0)
            Vfx.Soltar(Vfx.PEstrela, NPC.Center + Main.rand.NextVector2Circular(NPC.width, NPC.height) * 0.5f, new Vector2(0f, -3f), new Color(255, 215, 130), 30f, 40, 0f, 0.97f, 0f, 0.05f);
    }

    // ---------------------------------------------------------------- peças dos golpes
    // três fios paralelos atravessando um ponto: o do meio passa onde o jogador ia estar
    void Costura(Vector2 c, float ang, int cor, int fios = 3, float vao = 240f, int dur = 150)
    {
        Vector2 n = (ang + MathHelper.PiOver2).ToRotationVector2();
        for (int i = 0; i < fios; i++)
            FioPor(c + n * (i - (fios - 1) / 2f) * vao, ang, 2600f, 34, dur, cor, 52);
    }

    // a agulha que puxa o fio: passa pela linha do meio quando ela estica
    void AgulhaNaLinha(Vector2 c, float ang)
    {
        Vector2 d = ang.ToRotationVector2();
        Atirar(c - d * 1250f, d * 30f, 54, 304, Agulha, 1.4f);
    }

    void EstocadaMira(Player alvo, int n)
    {
        if (Servidor) { marca = alvo.Center + alvo.velocity * 14f; Aux = Main.rand.NextFloat(MathHelper.TwoPi); NPC.netUpdate = true; }
        for (int i = 0; i < n; i++)
        {
            float ang = Aux + MathHelper.TwoPi * i / n;
            Vector2 de = marca + ang.ToRotationVector2() * 780f;
            Vector2 para = marca + (ang * 3f).ToRotationVector2() * 50f;
            Aviso(de, 1560f, (para - de).ToRotation(), 5);
        }
    }

    void EstocadaSolta(int n)
    {
        for (int i = 0; i < n; i++)
        {
            float ang = Aux + MathHelper.TwoPi * i / n;
            Vector2 de = marca + ang.ToRotationVector2() * 780f;
            Vector2 para = marca + (ang * 3f).ToRotationVector2() * 50f;
            Atirar(de, (para - de).SafeNormalize(Vector2.UnitY) * 30f * R, 56, 304 + i % 16, Agulha, 1.3f);
        }
        if (!Main.dedServ) Vfx.Choque(marca, CorTema, 300f, 16);
    }

    // uma fileira do ponto de cruz: vem de lado (k par) ou de cima (k ímpar), com uma brecha
    void Fileira(Player alvo, int k, float vel)
    {
        if (!Servidor) return;
        bool deLado = k % 2 == 0;
        float brecha = Main.rand.NextFloat(-260f, 260f);
        Vector2 centro = alvo.Center;
        const int n = 19;
        for (int i = 0; i < n; i++)
        {
            float o = (i - n / 2) * 96f;
            if (Math.Abs(o - brecha) < 112f) continue;
            if (deLado)
            {
                float lado = k % 4 == 0 ? -1f : 1f;
                Atirar(centro + new Vector2(lado * 980f, o), new Vector2(-lado * vel * R, 0f), 50, 304 + i % 16, Agulha, 1.2f);
            }
            else Atirar(centro + new Vector2(o, -820f), new Vector2(0f, vel * 0.86f * R), 50, 304 + i % 16, Agulha, 1.2f);
        }
    }

    void AbrirEcos(Player alvo, int n, int[] lista, int dur = 150)
    {
        for (int i = 0; i < n; i++)
        {
            float lado = (i == 0) == ((int)Aux % 2 == 0) ? 1f : -1f;
            AbrirEco(EcoDe(Aux, lista, i), alvo.Center + new Vector2(lado * 580f, -170f - i * 70f), dur);
        }
    }

    void Espiral(int t, int bracos, float sentido, float vel)
    {
        float a = t * 0.085f * sentido;
        for (int b = 0; b < bracos; b++)
            Atirar(NPC.Center, (a + MathHelper.TwoPi * b / bracos).ToRotationVector2() * vel * R, 46, 304 + t / 4 % 16, Agulha, 1.15f);
    }

    // os pedaços apagados: o do meio fica onde o jogador ia estar, os outros dois mudam de lugar a cada vez
    Rectangle[] Apagados(int padrao)
    {
        const int w = 470, h = 350;
        Point c = marca.ToPoint();
        Rectangle Em(int dx, int dy) => new(c.X - w / 2 + dx * w, c.Y - h / 2 + dy * h, w, h);
        return padrao switch
        {
            0 => new[] { Em(0, 0), Em(-1, 0), Em(1, 0) },
            1 => new[] { Em(0, 0), Em(0, -1), Em(0, 1) },
            2 => new[] { Em(0, 0), Em(-1, -1), Em(1, 1) },
            _ => new[] { Em(0, 0), Em(1, -1), Em(-1, 1) },
        };
    }

    void ApagarAgora(Rectangle r)
    {
        if (Main.dedServ) return;
        VfxSistema.Apagar(r, 80);
        Vfx.Choque(new Vector2(r.Center.X, r.Center.Y), new Color(255, 215, 130), 380f, 18);
        Player lp = Main.LocalPlayer;
        Rectangle dentro = r;
        dentro.Inflate(-14, -14);
        if (!lp.active || lp.dead || !dentro.Intersects(lp.Hitbox)) return;
        lp.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), Math.Max(80, (int)(NPC.damage * 0.9f)), lp.Center.X < NPC.Center.X ? -1 : 1);
        lp.AddBuff(ModContent.BuffType<Desfiado>(), 480);
        lp.AddBuff(ModContent.BuffType<SemLuz>(), 150);
    }

    void Sumir(Vector2 para)
    {
        if (!Main.dedServ) Vfx.Estouro(NPC.Center, CorTema, 180f, 18, false);
        if (!Servidor) return;
        NPC.Center = para;
        NPC.velocity = Vector2.Zero;
        NPC.netUpdate = true;
    }

    int AgulhasVivas()
    {
        int tipo = ModContent.NPCType<AgulhaViva>(), n = 0;
        for (int i = 0; i < Main.maxNPCs; i++)
            if (Main.npc[i].active && Main.npc[i].type == tipo) n++;
        return n;
    }

    // ---------------------------------------------------------------- a luta
    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        Cena();
        AtualizarEcos(alvo);
        CuidarDosAros();
        CuidarDosPontos();
        Lighting.AddLight(NPC.Center, 0.8f, 0.72f, 0.55f);
        if (Fase >= 3) EscuridaoSystem.Pedir(Fase >= 4 ? 0.32f : 0.22f);

        switch ((int)Estado)
        {
            case Pairar:
            {
                Pairando(alvo, Fase >= 4 ? 440f : 300f, Fase >= 3 ? 13f : 11f, 360f);
                int espera = Fase == 1 ? 50 : Fase == 2 ? 42 : Fase == 3 ? 34 : 28;
                if (!Servidor || t <= espera / R) break;
                golpes++;
                if (Fase >= 4 && !finalFeito) { Mudar(refazeres >= 1 ? Final : Refazer); break; }
                if (Fase >= 2 && golpes >= 4 && AgulhasVivas() < 2) { golpes = 0; Mudar(Lacaios); break; }
                Mudar(Fase switch
                {
                    1 => Sortear(Agulhas, Ecos, Desfazer),
                    2 => Sortear(Agulhas, Estocada, Puxar, Ecos),
                    3 => Sortear(Apagar, Bordado, Ecos, Estocada, Puxar),
                    _ => Sortear(Refazer, Bordado, Ecos, Estocada, Apagar),
                });
                break;
            }
            case Lacaios:
            {
                // solta as agulhas vivas, que rondam o jogador e dão o bote em linha reta
                NPC.velocity *= 0.9f;
                Olhar(alvo.Center);
                if (t == 1) Tocar("golpe2", 1f, 0.4f);
                if (t == 18)
                    for (int i = 0; i < 3; i++) Chamar(ModContent.NPCType<AgulhaViva>(), Fase >= 3 ? 5 : 4, i);
                if (t > 44) Mudar(Pairar);
                break;
            }
            case Agulhas:
            {
                // Bastidor: um aro de bordado cai onde o jogador ia estar e as agulhas costuram dentro dele, de borda a borda.
                // Saia do aro antes que a costura comece.
                Pairando(alvo, 320f, 7f, 260f);
                int ciclo = Fase >= 3 ? 50 : 60;
                int levas = Fase == 1 ? 3 : 4;
                int k = t / ciclo, tt = t % ciclo;
                if (k < levas && tt == 4) SoltarAro(alvo.Center + alvo.velocity * 18f, k * 2.39996f + Fase);
                if (k < levas && tt == 30) Leque(Mao, alvo.Center, Fase >= 3 ? 5 : 3, 0.5f, 12f * R, 50, 304 + k * 3 % 16, Agulha, 1.2f);
                if (t > ciclo * levas + QuedaAro + CosturaAro - 40) Mudar(Pairar);
                break;
            }
            case Ecos:
            {
                // borda de novo um chefe que o jogador já venceu. O fantasma refaz o seu golpe de assinatura e some.
                Pairando(alvo, 340f, 6f, 420f);
                if (t == 1)
                {
                    Tocar("golpe2", 1.1f);
                    if (Servidor) { Aux = Main.rand.Next(1, 1000); NPC.netUpdate = true; }
                }
                if (t == 24) AbrirEcos(alvo, Fase >= 3 ? 2 : 1, Fase == 1 ? EcosF1 : Fase == 2 ? EcosF2 : EcosTodos);
                if (t > 40 && t < 170 && t % 36 == 0) Leque(Mao, alvo.Center, 3, 0.6f, 9f * R, 46, 328 + t / 36 % 8, Ouro, 1.2f);
                if (t > 190) Mudar(Pairar);
                break;
            }
            case Desfazer:
            {
                // desfaz o próprio manto: as espirais de agulhas giram, e a cada compasso sai um anel que para no ar e parte de novo
                NPC.velocity *= 0.92f;
                Olhar(alvo.Center);
                if (t == 1)
                {
                    Tocar("golpe3", 1.1f);
                    if (Servidor) { Aux = Main.rand.NextBool() ? 1f : -1f; NPC.netUpdate = true; }
                }
                const int dur = 170;
                if (t >= 16 && t < dur && t % 4 == 0) Espiral(t, 2, Aux, 7.5f);
                if (t == 60 || t == 120) Anel(NPC.Center, 12, 9f, 48, 328, Ouro | ProjChefe.Para, t * 0.1f, 1.25f);
                if (t > dur + 30) Mudar(Pairar);
                break;
            }
            case Estocada:
            {
                // Ponto atrás: linhas cruzam onde o jogador está e, em cada uma, a agulha vai e volta pelo mesmo caminho,
                // andando dois passos e voltando um, de uma ponta à outra. Fique entre as linhas.
                Pairando(alvo, 360f, 6f, 200f);
                int ciclo = Fase >= 3 ? 150 : 170;
                int k = t / ciclo, tt = t % ciclo;
                if (k < 2 && tt == 2)
                {
                    Tocar("golpe4", 0.9f, k * 0.15f);
                    if (Servidor)
                    {
                        Vector2 c = alvo.Center + alvo.velocity * 10f;
                        float a0 = Main.rand.NextFloat(MathHelper.Pi);
                        int n = Fase >= 3 ? 4 : 3;
                        for (int i = 0; i < n; i++) PontoAtras(c, a0 + MathHelper.Pi * i / n, 30f * R);
                    }
                }
                if (k < 2 && tt == 90) Leque(Mao, alvo.Center, 3, 0.5f, 10f * R, 48, 306 + k, Agulha, 1.2f);
                if (t > ciclo * 2 + 20) Mudar(Pairar);
                break;
            }
            case Puxar:
            {
                // puxa o fio do jogador: a fenda na mão arrasta, o fio prende perto dela, e as agulhas caem em fileiras
                // com uma brecha que anda
                Pairando(alvo, 300f, 4f, 120f);
                if (t == 1) Tocar("golpe5", 1.1f, -0.2f);
                if (t == 20)
                {
                    Fenda(Mao, 900f, 200, 0.55f, 5, 0, NPC.whoAmI, 44);
                    if (Servidor) { marca = alvo.Center; Aux = Main.rand.NextFloat(MathHelper.TwoPi); NPC.netUpdate = true; }
                    for (int i = 0; i < Main.maxPlayers; i++)
                    {
                        Player p = Main.player[i];
                        if (!p.active || p.dead || p.Distance(NPC.Center) > 1500f) continue;
                        EfeitosV3Player.Prender(p, NPC.whoAmI, 660f, 210);
                        p.AddBuff(ModContent.BuffType<Desfiado>(), Fase >= 3 ? 600 : 360);
                    }
                }
                if (Servidor && t >= 44 && t <= 210 && t % 26 == 18)
                {
                    int leva = (t - 44) / 26;
                    int brecha = 7 + (int)Math.Round(3.0 * Math.Sin(leva * 0.9 + Aux));
                    for (int i = 0; i < 15; i++)
                    {
                        if (i == brecha || i == brecha + 1) continue;
                        Atirar(new Vector2(marca.X + (i - 7) * 112f, alvo.Center.Y - 780f), new Vector2(0f, 11f * R), 48, 304 + i, Agulha, 1.2f);
                    }
                }
                if (t > 236) Mudar(Pairar);
                break;
            }
            case Bordado:
            {
                // Ponto cruz: pontos marcados acendem em volta do jogador e, em cada um, um par de agulhas se cruza em X
                Pairando(alvo, 380f, 5f, 160f);
                int ciclo = Fase >= 4 ? 42 : 50;
                const int levas = 6;
                if (t == 1) Tocar("golpe6");
                if (t / ciclo < levas && t % ciclo == 10) PontoCruz(alvo, t / ciclo);
                if (t == 60 || t == 190)
                {
                    // o arremate: um X de fio sobre o jogador
                    Vector2 c = alvo.Center + alvo.velocity * 16f;
                    FioPor(c, MathHelper.PiOver4, 2400f, 36, 110, 5, 52);
                    FioPor(c, -MathHelper.PiOver4, 2400f, 36, 110, 5, 52);
                }
                if (t > ciclo * levas + 50) Mudar(Pairar);
                break;
            }
            case Apagar:
            {
                // apaga pedaços do mundo: o quadro é marcado em ouro, some em preto, e quem estiver dentro some junto.
                // Depois de cada um ela reaparece do outro lado.
                NPC.velocity *= 0.9f;
                Olhar(alvo.Center);
                EscuridaoSystem.Pedir(0.5f);
                int ciclo = Fase >= 4 ? 66 : 78;
                int espera = Fase >= 4 ? 32 : 38;
                int k = t / ciclo, tt = t % ciclo;
                if (k < 3)
                {
                    if (tt == 2)
                    {
                        Tocar("golpe7", 1f, k * 0.1f);
                        if (Servidor) { marca = alvo.Center + alvo.velocity * 20f; Aux = Main.rand.Next(4); NPC.netUpdate = true; }
                    }
                    if (tt == 6)
                        foreach (Rectangle r in Apagados((int)Aux))
                        {
                            Aviso(new Vector2(r.Left, r.Top), r.Width, 0f, 5);
                            Aviso(new Vector2(r.Left, r.Bottom), r.Width, 0f, 5);
                            Aviso(new Vector2(r.Left, r.Top), r.Height, MathHelper.PiOver2, 5);
                            Aviso(new Vector2(r.Right, r.Top), r.Height, MathHelper.PiOver2, 5);
                        }
                    if (tt == 6 + espera)
                    {
                        Tocar("golpe3", 1.2f, -0.5f);
                        Tremor(8f);
                        foreach (Rectangle r in Apagados((int)Aux)) ApagarAgora(r);
                    }
                    if (tt == 6 + espera + 10)
                        Sumir(alvo.Center + new Vector2(NPC.Center.X < alvo.Center.X ? 640f : -640f, -Folga * 0.7f));
                    if (tt == 6 + espera + 16) Leque(Mao, alvo.Center, 5, 0.7f, 11f * R, 48, 336 + k, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(6), 1.3f);
                }
                if (t > ciclo * 3 + 20) Mudar(Pairar);
                break;
            }
            case Refazer:
            {
                // Desenho do Véu: um desenho aparece apagado numa grade em volta do jogador e vai sendo preenchido por partes,
                // cada uma avisada antes. O que foi preenchido queima até o fim: fique nas partes que continuam vazias.
                Pairando(alvo, 480f, 4f, 100f);
                if (t == 1)
                {
                    Tocar("golpe8", 1.2f, -0.3f);
                    marcaDes = alvo.Center;
                    desenho = refazeres;
                }
                for (int g = 1; g <= 4; g++)
                    if (t == TempoDoGrupo(g)) { Tocar("golpe3", 1f, -0.2f + g * 0.1f); Tremor(6f); }
                QueimarDesenho(t);
                if (t >= 40 && t <= 240 && t % 50 == 0) Leque(Mao, alvo.Center, 5, 1.0f, 7.5f * R, 46, 329 + t / 50 % 7, Ouro, 1.2f);
                if (t > FimDes + 24)
                {
                    if (Servidor) { refazeres++; NPC.netUpdate = true; }
                    Mudar(Pairar);
                }
                break;
            }
            case Final:
            {
                // o último bordado: vinte segundos em que nada a fere. Ela refaz a luta inteira, um golpe por cima do outro.
                NPC.dontTakeDamage = true;
                Pairando(alvo, 500f, 3f, 60f);
                EscuridaoSystem.Pedir(0.55f);
                if (t == 1)
                {
                    Tocar("golpe8", 1.4f, -0.5f);
                    Tremor(18f);
                    LimparTiros();
                    if (Servidor) { Aux = Main.rand.Next(1, 1000); NPC.netUpdate = true; }
                }
                int seg = t / 300, ts = t % 300;
                switch (seg)
                {
                    case 0:
                        // o manto se desfaz: três braços de espiral e os anéis que param no ar
                        if (ts >= 30 && ts % 5 == 0) Espiral(ts, 3, 1f, 7f);
                        if (ts == 110 || ts == 210) Anel(NPC.Center, 16, 9f, 48, 328, Ouro | ProjChefe.Para, ts * 0.1f, 1.25f);
                        break;
                    case 1:
                        // o ponto atrás, uma linha depois da outra
                        if (ts % 60 == 4)
                        {
                            Tocar("golpe4", 0.9f, ts / 400f);
                            if (Servidor) PontoAtras(alvo.Center + alvo.velocity * 10f, Main.rand.NextFloat(MathHelper.Pi), 32f * R, 26);
                        }
                        break;
                    case 2:
                        // o ponto cruz e o bastidor ao mesmo tempo
                        if (ts % 44 == 10) PontoCruz(alvo, ts / 44);
                        if (ts % 100 == 50) SoltarAro(alvo.Center + alvo.velocity * 18f, ts * 0.37f);
                        break;
                    default:
                        // todos os que ele venceu, de volta: dois ecos de cada vez
                        if (ts == 10 || ts == 150)
                        {
                            Aux += 13f;
                            AbrirEcos(alvo, 2, EcosTodos, 130);
                        }
                        if (ts % 60 == 30) Leque(Mao, alvo.Center, 5, 0.9f, 8f * R, 46, 328 + ts / 60 % 8, Ouro, 1.2f);
                        break;
                }
                if (t >= 1200)
                {
                    if (Servidor) { finalFeito = true; NPC.netUpdate = true; }
                    FecharEcos();
                    LimparTiros();
                    Tremor(20f);
                    if (!Main.dedServ) Vfx.Clarao(Color.White, 0.5f);
                    Tocar("morte", 0.8f, 0.5f);
                    Mudar(Exausta);
                }
                break;
            }
            case Exausta:
            {
                // sem fio para puxar: ela paira baixa e parada, e o bordado não a protege
                Voar(alvo.Center + new Vector2(NPC.Center.X < alvo.Center.X ? -520f : 520f, -120f), 4f, 0.05f);
                Olhar(alvo.Center);
                Poeira(DustID.GoldFlame, 1, 3f, 1.2f);
                if (t > 300) Mudar(Pairar);
                break;
            }
        }
    }

    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        DesenharEcos(spriteBatch, screenPos);
        uint agora = Main.GameUpdateCount;
        Color ouro = new(255, 215, 130);
        // os aros do Bastidor: caem (com a sombra marcando onde) e guardam os fios já costurados
        foreach (var a in aros)
        {
            int idade = (int)(agora - a.Nasce);
            float queda = Math.Min(1f, idade / (float)QuedaAro);
            float some = idade > QuedaAro + CosturaAro ? Math.Max(0f, 1f - (idade - QuedaAro - CosturaAro) / 24f) : 1f;
            Vector2 c = a.C + new Vector2(0f, -520f * (1f - queda) * (1f - queda));
            if (queda < 1f) Circulo(a.C, RaioAro, Color.Red * 0.3f, 3f);
            Vfx.Glow(c, new Color(240, 235, 220), RaioAro, 0.12f * some);
            Circulo(c, RaioAro + 6f, new Color(120, 80, 45) * some, 12f);
            Circulo(c, RaioAro - 2f, ouro * (0.7f * some), 2f);
            ArteChefe.Linha(c + new Vector2(-10f, -RaioAro - 22f), c + new Vector2(10f, -RaioAro - 22f), new Color(200, 170, 90) * some, 14f);
            int feitos = Math.Max(0, (idade - QuedaAro) / PassoAro - 2);
            for (int k = 0; k < Math.Min(feitos, CosturaAro / PassoAro); k++)
            {
                CordaDoAro(a, k, out Vector2 de, out Vector2 para);
                ArteChefe.Linha(de + (c - a.C), para + (c - a.C), ouro * (0.35f * some), 1.5f);
            }
        }
        // o Desenho do Véu
        if (Estado == Refazer && Timer < FimDes + 24)
        {
            int t = (int)Timer;
            float some = t > FimDes ? Math.Max(0f, 1f - (t - FimDes) / 24f) : Math.Min(1f, t / 20f);
            for (int cy = 0; cy < DesLin; cy++)
                for (int cx = 0; cx < DesCol; cx++)
                {
                    int g = GrupoDaCasa(cx, cy);
                    if (g == 0) continue;
                    Rectangle r = Casa(cx, cy);
                    int tg = TempoDoGrupo(g);
                    float brilho = t >= tg ? 0.85f : t >= tg - AvisoDes ? 0.35f + 0.35f * (float)Math.Sin(t * 0.6f) : 0.16f;
                    Vector2 tl = new(r.Left + 4, r.Top + 4), tr = new(r.Right - 4, r.Top + 4), bl = new(r.Left + 4, r.Bottom - 4), br = new(r.Right - 4, r.Bottom - 4);
                    Color cor = ouro * (brilho * some);
                    ArteChefe.Linha(tl, tr, cor, 2f);
                    ArteChefe.Linha(bl, br, cor, 2f);
                    ArteChefe.Linha(tl, bl, cor, 2f);
                    ArteChefe.Linha(tr, br, cor, 2f);
                    if (t < tg) continue;
                    // preenchida: bordado em ponto cheio
                    ArteChefe.Linha(new Vector2(r.Left + 6, r.Center.Y), new Vector2(r.Right - 6, r.Center.Y), ouro * (0.22f * some), r.Height - 12);
                    for (int s2 = 0; s2 < 6; s2++)
                    {
                        float u = (s2 + 0.5f) / 6f;
                        ArteChefe.Linha(new Vector2(r.Left + 6 + u * (r.Width - 12), r.Top + 6), new Vector2(r.Left + 6 + Math.Max(0f, u - 0.3f) * (r.Width - 12), r.Bottom - 6), ouro * (0.6f * some), 2f);
                    }
                    if (t < tg + 8) Vfx.Glow(new Vector2(r.Center.X, r.Center.Y), ouro, 140f, 0.5f * some);
                }
        }
        if (Estado == Final)
        {
            // a contagem do último bordado: um anel que fecha em volta dela
            float q = 1f - MathHelper.Clamp(Timer / 1200f, 0f, 1f);
            Vfx.Anel(NPC.Center, new Color(255, 215, 130), 220f + 900f * q, 0.8f);
        }
        else if (Estado == Exausta)
            Vfx.Glow(NPC.Center, Color.White, NPC.width * (0.9f + 0.1f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 6f)), 0.25f);
    }

    static void Circulo(Vector2 c, float raio, Color cor, float largura)
    {
        Vector2 antes = c + new Vector2(raio, 0f);
        for (int i = 1; i <= 40; i++)
        {
            Vector2 q = c + (MathHelper.TwoPi * i / 40f).ToRotationVector2() * raio;
            ArteChefe.Linha(antes, q, cor, largura);
            antes = q;
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaTecela>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueV5.Tecela(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(TeceloaSemRosto));
}

// Agulha viva: ronda o jogador puxando o seu fio, para, mira e dá o bote em linha reta.
// ai[0] = Tecelã, ai[1] = lugar na roda, ai[2] = relógio, ai[3] = ângulo travado do bote
public class AgulhaViva : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/TeceloaSemRosto/TeceloaSemRostoLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<TeceloaSemRosto>();
    protected override int Poeira => DustID.GoldFlame;
    protected override float EscalaArte => 3f;

    public override void SetDefaults()
    {
        NPC.width = 46; NPC.height = 46;
        NPC.lifeMax = 70000; NPC.damage = 110; NPC.defense = 40;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.NPCDeath14;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.spriteDirection = -1;
        int t = (int)(NPC.ai[2]++ % 150);
        Lighting.AddLight(NPC.Center, 0.5f, 0.42f, 0.2f);
        float para;
        if (t < 84)
        {
            // ronda: gira em volta do jogador, de ponta para ele
            float a = NPC.ai[1] * 2.1f + NPC.ai[2] * 0.03f;
            Vector2 quer = p.Center + a.ToRotationVector2() * 360f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.1f, 0.2f);
            if (NPC.velocity.Length() > 22f) NPC.velocity = NPC.velocity.SafeNormalize(Vector2.Zero) * 22f;
            para = (p.Center - NPC.Center).ToRotation();
            NPC.ai[3] = para;
        }
        else if (t < 104)
        {
            // trava a mira e recua um pouco
            para = NPC.ai[3];
            NPC.velocity = Vector2.Lerp(NPC.velocity, -para.ToRotationVector2() * 3f, 0.2f);
            if (t == 84) { Atacando = true; NPC.netUpdate = true; }
            if (!Main.dedServ && t % 3 == 0)
                Vfx.Soltar(Vfx.PEstrela, NPC.Center + para.ToRotationVector2() * (40f + (t - 84) * 14f), Vector2.Zero, new Color(255, 215, 130), 16f, 12, 0f, 0.9f);
        }
        else if (t < 130)
        {
            para = NPC.ai[3];
            NPC.velocity = para.ToRotationVector2() * 25f;
            if (!Main.dedServ && t % 2 == 0)
                Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0f, 0f, 0, default, 1.3f).noGravity = true;
        }
        else
        {
            para = NPC.ai[3];
            NPC.velocity *= 0.86f;
        }
        // a ponta da agulha no desenho aponta para baixo e para a esquerda
        NPC.rotation = para - MathHelper.Pi * 0.75f;
    }
}
