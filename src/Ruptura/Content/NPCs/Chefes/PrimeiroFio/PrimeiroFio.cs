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
using static Ruptura.Content.NPCs.Chefes.FolhaPrimeiroFio;

namespace Ruptura.Content.NPCs.Chefes.PrimeiroFio;

// O Primeiro Fio (chefe 16, o último): o fio de ouro de onde o Véu foi tecido. Cada fase é uma forma do mesmo fio.
//   fase 1, o fio: uma agulha de luz. Cortes retos pela tela; o rastro de cada corte explode em agulhas logo depois.
//   fase 2, o novelo: solta um novelo que quica pela arena e deixa um rastro de fio no ar, estoura nós em cadeia e
//   solta nós vivos.
//   fase 3, a trama: fios que se acumulam a cada batida e vão fechando o jogador; acertar um fio corta ele.
//   fase 4, o tear: parado e gigante. Cobra o Preço (o jogador esquece partes da tela até quebrar um núcleo), passa a
//   lançadeira (o feixe do olho) e tece a trama.
//   fase 5, o fio nu: o Lago dourado sobe do chão e é preciso subir nos fios enquanto quebra os núcleos. São três
//   núcleos: a vida não desce além do núcleo da vez, e quebrar um núcleo esvazia o lago e recomeça a subida.
[AutoloadBossHead]
public class PrimeiroFio : ChefeV5
{
    const int Pairar = 0, Corte = 1, Pesponto = 2, Laco = 3, Cadeia = 4, Nos = 5, Trama = 6, Teia = 7, Tecer = 8, Inverter = 9,
        Lancadeira = 10, Refeito = 11, Exposto = 12;

    int nucleos, refeito, golpes, faixa = -1;
    Vector2 marca;
    readonly Vector2[] marcas = new Vector2[12];

    // os fios que ficam no mundo (cada instância cuida da sua cópia; o dano é só no jogador local)
    struct CorteFio { public Vector2 De, Dir; public uint Nasce; public int Estourados; }
    struct Novelo { public Vector2 Pos, Vel, Centro, Ultimo; public int Vida, Dono; }
    struct PedacoFio { public Vector2 A, B; public uint Nasce; }
    struct FioTrama { public Vector2 C, Corte; public float Ang; public uint Nasce; public int Cortado; }
    readonly List<CorteFio> cortes = new();
    readonly List<Novelo> novelos = new();
    readonly List<PedacoFio> rastro = new();
    readonly List<FioTrama> trama = new();
    uint ultimoCorte, ultimoNovelo, ultimaTrama;
    int donoNovelo, nucleosVistos;
    float lagoY;
    const float CompCorte = 1500f, PassoCorte = 150f, RaioNovelo = 30f, CompTrama = 2600f, PlatL = 300f, LagoMax = 760f;
    const int EsperaCorte = 16, PontosCorte = 10, VidaNovelo = 250, VidaRastro = 150, ArmaTrama = 30, MaxTrama = 22,
        LagoSobe = 60, LagoFim = 1120;

    // as plataformas de fio do Lago dourado (lidas pelo jogador local em EfeitosV4Player.PostUpdate)
    public static readonly Vector2[] PlatDe = new Vector2[7];
    public static int PlatN;
    public static uint PlatAte;
    Texture2D folha2, folha3, folha4;

    static readonly int[] EcosTodos = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19 };

    // ---------------------------------------------------------------- folhas: cada forma tem o seu tamanho de quadro
    int Folha => Estado == Morrendo ? 2
        : Estado == Transicao ? (Fase == 1 ? 2 : Fase == 2 ? 3 : 4)
        : Fase == 1 ? 1 : Fase == 3 ? 3 : Fase == 4 ? 4 : 2;

    protected override int QL => Folha switch { 1 => L, 2 => L2, 3 => L3, _ => L4 };
    protected override int QA => Folha switch { 1 => A, 2 => A2, 3 => A3, _ => A4 };
    protected override int Colunas => Folha switch { 1 => FolhaPrimeiroFio.Colunas, 2 => Colunas2, 3 => Colunas3, _ => Colunas4 };
    protected override Texture2D FolhaTex => Folha switch
    {
        1 => base.FolhaTex,
        2 => Tex(ref folha2, "2"),
        3 => Tex(ref folha3, "3"),
        _ => Tex(ref folha4, "4"),
    };
    protected override int TotalFases => 5;
    protected override float[] Limiares => new[] { 0.8f, 0.6f, 0.4f, 0.15f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : deFase == 2 ? Trans23 : deFase == 3 ? Trans34 : Trans45;
    protected override Anim AnimMorte => Morte;
    protected override Anim IdleDaFase(int f) => f == 1 ? F1Idle : f == 2 ? F2Idle : f == 3 ? F3Idle : f == 4 ? F4Idle : F5Idle;
    protected override int DuracaoTransicao => Fase >= 3 ? 120 : 84;
    protected override int DuracaoMorte => 180;
    protected override int VidaBase => 6000000;
    protected override int DanoBase => 210;
    protected override int DefesaBase => 90;
    protected override string NomeTrilha => "chefe16_fio_a";
    protected override int MusicaReserva => MusicID.MoonLord;
    const string Pasta = "Ruptura/Content/NPCs/Chefes/PrimeiroFio/PrimeiroFio";
    public override string Fundo => Fase >= 4 || (Estado == Transicao && Fase == 3) ? Pasta + "_FundoB" : Pasta + "_Fundo";
    public override Color CorTema => Fase == 4 ? new Color(150, 170, 255) : new Color(255, 214, 120);
    protected override Color CorEco => new(170, 190, 255);
    protected override int DanoEco => 62;
    protected override ModBossBar Barra => ModContent.GetInstance<BarraVeu>();
    protected override int PoeiraTema => DustID.GoldFlame;

    static float EscalaDe(int f) => f switch { 1 => 3.5f, 2 => 4f, 3 => 5.5f, 4 => Porte.PrimeiroFio, _ => 4.5f };
    protected override float EscalaArte => Estado == Transicao
        ? MathHelper.Lerp(EscalaDe(Fase), EscalaDe(Fase + 1), MathHelper.Clamp(Timer / DuracaoTransicao, 0f, 1f))
        : EscalaDe(Fase);
    protected override float EscalaTiro => Fase == 4 ? 2f : 1.6f;
    protected override float NucleoContato => Fase == 4 ? 0.3f : 0.7f;
    protected override float Folga => Fase == 4 ? 620f : Fase == 1 ? 0f : NPC.height * 0.5f + 140f;
    protected override bool GolpeDeCorpo => Cortando;
    protected override float Rastro => Cortando ? 0.9f : Fase == 1 ? 0.4f : 0f;

    bool Cortando => Estado == Corte && NPC.velocity.Length() > 24f;
    Vector2 Olho => Ponto(62f, -2f);   // o olho no pano do tear (fase 4)
    public override Vector2 OrigemDoLaser => Fase == 4 ? Olho : NPC.Center;
    protected override Vector2[] PontosDeAtaque => Fase == 4 ? new[] { Olho } : Array.Empty<Vector2>();

    static readonly int Agulha = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);
    static readonly int Ouro = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5);
    static readonly int Azul = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2);

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = NPC.height = 120;
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.NPCDeath7;
        NPC.value = Item.buyPrice(platinum: 5);
    }

    public override void SendExtraAI(System.IO.BinaryWriter writer)
    {
        writer.Write(marca.X); writer.Write(marca.Y);
        writer.Write((byte)nucleos); writer.Write((byte)(refeito & 255));
    }

    public override void ReceiveExtraAI(System.IO.BinaryReader reader)
    {
        marca = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        nucleos = reader.ReadByte(); refeito = reader.ReadByte();
    }

    // o núcleo da vez: a vida não desce além dele enquanto ele não quebrar
    int Piso => Fase < 5 || nucleos >= 2 ? 0 : (int)(NPC.lifeMax * (nucleos == 0 ? 0.10f : 0.05f));

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        int piso = Piso;
        if (piso > 0) modifiers.SetMaxDamage(Math.Max(1, NPC.life - piso));
    }

    void Cena()
    {
        if (!Main.dedServ)
        {
            int f = Fase >= 4 ? 1 : 0;
            if (f != faixa)
            {
                faixa = f;
                Music = Trilha.Slot(f == 1 ? "chefe16_fio_b" : "chefe16_fio_a", MusicaReserva);
            }
        }
        (int w, int h) = Fase switch
        {
            1 => (120, 120),
            2 => ((int)(CaixaL2 * 0.6f * 4f), (int)(CaixaA2 * 0.6f * 4f)),
            3 => (390, 390),
            4 => (700, 760),
            _ => (280, 280),
        };
        if (NPC.width == w && NPC.height == h) return;
        Vector2 c = NPC.Center;
        NPC.width = w; NPC.height = h;
        NPC.Center = c;
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        int e = (int)Estado;
        switch (Fase)
        {
            case 1: return e == Pairar ? (F1Idle, 5, true) : (F1Corte, 3, true);
            case 2: return e == Pairar ? (F2Idle, 6, true) : e == Laco || e == Nos ? (F2Laco, 5, true) : (F2Explosao, 5, true);
            case 3: return e == Pairar ? (F3Idle, 7, true) : (F3Trama, 5, true);
            case 4: return e == Pairar ? (F4Idle, 6, true) : e == Inverter ? (F4Inverter, 6, true) : (F4Tecer, 6, true);
            default: return e == Exposto ? (F5Pulso, 6, true) : e == Refeito ? (F5Refazer, 5, true) : (F5Idle, 6, true);
        }
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(nova >= 4 ? 22f : 14f);
        LimparTiros();
        LimparFios();
        golpes = 0;
    }

    protected override void AoTransicionar(int t)
    {
        Cena();
        NPC.rotation *= 0.85f;
        NPC.spriteDirection = -1;
        if (t == 1) { FecharEcos(); LimparFios(); Tocar(Fase >= 3 ? "golpe8" : "golpe4", 1.3f, -0.3f); }
        Poeira(DustID.GoldFlame, 3, 9f, 1.7f);
        if (t % 24 == 12)
        {
            Tremor(6f + Fase * 2f);
            // o fio se solta: raios de fio sem dano na troca de forma
            if (!Main.dedServ)
                for (int i = 0; i < 8; i++)
                    Vfx.Soltar(Vfx.PFaisca, NPC.Center, (MathHelper.TwoPi * i / 8f + t * 0.1f).ToRotationVector2() * 16f, CorTema, 60f, 26, 0f, 0.95f);
        }
        if (Fase == 4 && t == 2) LimparTipo(ModContent.NPCType<NoDoFio>());
    }

    protected override void AoMorrerAnim(int t)
    {
        Cena();
        NPC.rotation = 0f;
        if (t == 1) { FecharEcos(); LimparTiros(); LimparFios(); LimparTipo(ModContent.NPCType<NoDoFio>()); }
        Poeira(DustID.GoldFlame, 4, 11f, 2f);
        if (t % 20 == 0) { Tocar("dano", 0.8f, t / 180f); Tremor(6f); }
        if (!Main.dedServ && t % 4 == 0)
            Vfx.Soltar(Vfx.PEstrela, NPC.Center + Main.rand.NextVector2Circular(260f, 260f), new Vector2(0f, -2.5f), new Color(255, 225, 150), 26f, 50, 0f, 0.98f, 0f, 0.05f);
        if (t == DuracaoMorte - 6 && !Main.dedServ) Vfx.Clarao(Color.White, 0.8f);
    }

    // ---------------------------------------------------------------- os golpes (cada um devolve true quando acaba)
    // o corte: vai até um ponto em volta do jogador, mira, e atravessa a tela. O rastro explode em agulhas logo depois.
    bool GCorte(Player alvo, int t, int vezes, bool agulha)
    {
        const int ir = 24, mira = 16, corre = 30, ciclo = ir + mira + corre;
        int k = t / ciclo, tt = t % ciclo;
        if (k >= vezes) { NPC.velocity *= 0.85f; return tt >= 12 || k > vezes; }
        float para = NPC.velocity.Length() > 1f ? NPC.velocity.ToRotation() : Aux;
        if (tt == 1 && Servidor)
        {
            float a = Main.rand.NextFloat(MathHelper.TwoPi);
            marca = alvo.Center + a.ToRotationVector2() * 720f;
            NPC.netUpdate = true;
        }
        if (tt < ir)
        {
            Vector2 v = (marca - NPC.Center) * 0.2f;
            if (v.Length() > 56f) v = v.SafeNormalize(Vector2.Zero) * 56f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, v, 0.4f);
        }
        else if (tt < ir + mira)
        {
            if (tt == ir)
            {
                if (Servidor)
                {
                    Aux = (alvo.Center + alvo.velocity * 8f - NPC.Center).ToRotation();
                    NPC.netUpdate = true;
                }
                Aviso(NPC.Center, 1700f, Aux, 5);
                Tocar("golpe1", 0.9f, 0.3f + k * 0.08f);
            }
            NPC.velocity = Vector2.Lerp(NPC.velocity, -Aux.ToRotationVector2() * 3f, 0.3f);
            para = Aux;
        }
        else
        {
            Vector2 d = Aux.ToRotationVector2();
            if (tt == ir + mira)
            {
                Tocar("golpe2", 1.1f, 0.1f);
                // o rastro fica no ar e estoura ponto a ponto, um instante depois de a agulha passar
                if (Main.GameUpdateCount - ultimoCorte > 20)
                {
                    ultimoCorte = Main.GameUpdateCount;
                    cortes.Add(new CorteFio { De = NPC.Center, Dir = d, Nasce = Main.GameUpdateCount });
                }
            }
            NPC.velocity = d * 48f;
            para = Aux;
        }
        if (agulha) NPC.rotation = para + MathHelper.PiOver4;   // a ponta da agulha no desenho aponta para cima e para a direita
        return false;
    }

    // o pesponto: passa por cima do jogador de um lado ao outro, largando agulhas em pontos de três com um vão de dois
    bool GPesponto(Player alvo, int t)
    {
        const int passe = 70;
        int k = t / passe, tt = t % passe;
        if (k >= 3) return true;
        float lado = k % 2 == 0 ? 1f : -1f;
        Vector2 quer = alvo.Center + new Vector2(lado * (-650f + 1300f * tt / passe), -400f);
        Vector2 v = (quer - NPC.Center) * 0.25f;
        if (v.Length() > 50f) v = v.SafeNormalize(Vector2.Zero) * 50f;
        NPC.velocity = Vector2.Lerp(NPC.velocity, v, 0.5f);
        NPC.rotation = MathHelper.PiOver2 + MathHelper.PiOver4;
        if (tt == 1) Tocar("golpe3", 0.9f, k * 0.15f);
        if (tt >= 8 && tt % 4 == 0 && tt / 4 % 5 < 3)
            Atirar(NPC.Center, new Vector2(0f, 12f * R), 52, 304 + tt / 4 % 16, Agulha, 1.2f);
        return false;
    }

    // o novelo: um novelo de fio quica pela arena e deixa um rastro de fio que fica no ar uns segundos
    bool GLaco(Player alvo, int t)
    {
        Voar(alvo.Center + new Vector2((float)Math.Sin(t * 0.03f) * 500f, -430f), 9f * R, 0.07f);
        if (t == 1)
        {
            Tocar("golpe4", 1.1f);
            if (Servidor) { marca = alvo.Center; Aux = Main.rand.NextBool() ? 1f : -1f; NPC.netUpdate = true; }
        }
        int bolas = Fase >= 3 ? 2 : 1;
        if (t > 1 && t < 20 && t % 3 == 0 && !Main.dedServ)
            for (int i = 0; i < bolas; i++)
                Vfx.Carga(InicioNovelo(i), new Color(255, 214, 120), 80f - t * 2.5f, 1);
        if (t == 20 && Main.GameUpdateCount - ultimoNovelo > 60)
        {
            ultimoNovelo = Main.GameUpdateCount;
            Tocar("golpe5", 1f, 0.2f);
            for (int i = 0; i < bolas; i++)
            {
                float lado = (i == 0 ? 1f : -1f) * (Aux < 0f ? -1f : 1f);
                Vector2 de = InicioNovelo(i);
                novelos.Add(new Novelo { Pos = de, Ultimo = de, Vel = new Vector2(-lado * 10.5f, -5f), Centro = marca, Vida = VidaNovelo, Dono = ++donoNovelo });
                if (!Main.dedServ) Vfx.Estouro(de, new Color(255, 214, 120), 70f, 10, false);
            }
        }
        if (t > 40 && t < 240 && t % 44 == 0) Leque(NPC.Center, alvo.Center, 3, 0.5f, 7.5f * R, 46, 330 + t / 44 % 6, Ouro, 1.2f);
        return t > 280;
    }

    Vector2 InicioNovelo(int i)
    {
        float lado = (i == 0 ? 1f : -1f) * (Aux < 0f ? -1f : 1f);
        return marca + new Vector2(lado * 560f, -420f);
    }

    // nós em cadeia: marca o lugar do jogador a cada compasso, e cada nó estoura logo depois, em cruz
    bool GCadeia(Player alvo, int t, int cadeias)
    {
        Voar(alvo.Center + new Vector2((float)Math.Cos(t * 0.025f) * 420f, -400f), 8f * R, 0.07f);
        const int passo = 9, n = 9, pavio = 27, ciclo = n * passo + 54;
        int k = t / ciclo, tt = t % ciclo;
        if (k >= cadeias) return true;
        if (tt == 1) Tocar("golpe5", 1f, k * 0.12f);
        // (o relógio de um golpe começa em 1: as marcas saem nos ticks 1, 10, 19...)
        if (tt >= 1 && (tt - 1) % passo == 0 && (tt - 1) / passo < n)
        {
            int i = (tt - 1) / passo;
            marcas[i] = alvo.Center + alvo.velocity * 14f;
            if (!Main.dedServ) Vfx.Choque(marcas[i], new Color(255, 214, 120), 150f, pavio);
        }
        for (int i = 0; i < n; i++)
        {
            int ti = tt - 1 - i * passo;
            if (ti <= 0 || ti > pavio) continue;
            if (!Main.dedServ && ti % 2 == 0) Vfx.Carga(marcas[i], new Color(255, 214, 120), 150f * (1f - ti / (float)pavio) + 30f, 1);
            if (ti != pavio) continue;
            Explosao(marcas[i], 150f, 66);
            for (int c = 0; c < 4; c++)
                Atirar(marcas[i], (MathHelper.PiOver2 * c + i * 0.4f).ToRotationVector2() * 7f * R, 46, 328 + (i + c) % 8, Ouro, 1.15f);
        }
        return false;
    }

    // a trama: a cada batida o fio tece mais um pedaço da grade em volta do jogador. Os fios se acumulam e ferem quem
    // encostar; um tiro ou um golpe corpo a corpo que acerte um fio corta ele.
    bool GTrama(Player alvo, int t, int batidas)
    {
        NPC.velocity *= 0.92f;
        const int ciclo = 58;
        int k = t / ciclo, tt = t % ciclo;
        if (k >= batidas) return tt > 36 || k > batidas;
        if (tt == 1 && Servidor) { marca = alvo.Center + alvo.velocity * 16f; NPC.netUpdate = true; }
        if (tt == 8 && Main.GameUpdateCount - ultimaTrama > 30)
        {
            ultimaTrama = Main.GameUpdateCount;
            Tocar("golpe6", 0.9f, k * 0.07f);
            float ang = k * 2.39996f + Fase;
            Vector2 nn = (ang + MathHelper.PiOver2).ToRotationVector2();
            if (k % 2 == 0)
            {
                // um corredor: dois fios paralelos, um de cada lado do jogador
                trama.Add(new FioTrama { C = marca - nn * 120f, Ang = ang, Nasce = Main.GameUpdateCount });
                trama.Add(new FioTrama { C = marca + nn * 120f, Ang = ang, Nasce = Main.GameUpdateCount });
            }
            else
                // um fio só, bem por onde o jogador ia estar
                trama.Add(new FioTrama { C = marca, Ang = ang, Nasce = Main.GameUpdateCount });
            while (trama.Count > MaxTrama) trama.RemoveAt(0);
        }
        if (tt == 40) Anel(Fase == 4 ? Olho : NPC.Center, 12, 6.5f * R, 46, 328 + k % 8, Ouro, k * 0.3f, 1.2f);
        return false;
    }

    // a teia: raios de fio saem do meio dele e rodam, trocando de sentido a cada batida
    bool GTeia(Player alvo, int t)
    {
        Voar(alvo.Center + new Vector2(0f, -360f), 3f, 0.04f);
        const int ciclo = 66;
        int k = t / ciclo, tt = t % ciclo;
        if (k >= 4) return true;
        if (tt == 4)
        {
            Tocar("golpe7", 1f, k * 0.1f);
            float giro = (k % 2 == 0 ? 1f : -1f) * 0.0036f;
            float a0 = k * 0.26f;
            for (int i = 0; i < 12; i++)
                FioGira(NPC.Center, a0 + MathHelper.TwoPi * i / 12f, 1800f, giro, 34, 54, i % 2 == 0 ? 5 : 0, 58);
        }
        if (tt == 44) Anel(NPC.Center, 16, 7.5f * R, 46, 332, Ouro | ProjChefe.Onda, k * 0.2f, 1.2f);
        return false;
    }

    // o Preço: o tear puxa da memória do jogador um pedaço da tela (o minimapa, depois os números da vida, depois os
    // acessórios de informação), que só volta quando um núcleo do fio quebrar
    bool GTecer(Player alvo, int t)
    {
        Vector2 de = Fase == 4 ? Olho : NPC.Center;
        if (t == 1) Tocar("golpe2", 1.2f, -0.3f);
        if (!Main.dedServ && t > 6 && t < 60)
        {
            Player lp = Main.LocalPlayer;
            if (t % 2 == 0 && lp.active && !lp.dead && lp.Distance(de) < 2800f)
            {
                Vector2 p = lp.Center + Main.rand.NextVector2Circular(30f, 40f);
                Vfx.Soltar(Vfx.PFaisca, p, (de - p) / 34f, new Color(255, 225, 150), 26f, 34, 0f, 1f);
            }
            if (t % 10 == 0) Vfx.Carga(de, new Color(255, 214, 120), 120f, 1);
        }
        if (t == 60)
        {
            Tocar("golpe8", 1f, 0.4f);
            if (!Main.dedServ)
            {
                Vfx.Choque(de, new Color(255, 214, 120), 300f, 24);
                Player lp = Main.LocalPlayer;
                if (lp.active && !lp.dead && lp.Distance(de) < 2800f)
                {
                    var ef = lp.GetModPlayer<EfeitosV4Player>();
                    ef.NivelEsquecido = Math.Min(3, ef.NivelEsquecido + 1);
                    lp.AddBuff(ModContent.BuffType<Esquecido>(), 36000);
                    int n = ef.NivelEsquecido;
                    string txt = Gerados.Textos.Pt
                        ? (n == 1 ? "Esquecido: o mapa" : n == 2 ? "Esquecido: a vida" : "Esquecido: os acessórios")
                        : (n == 1 ? "Forgotten: the map" : n == 2 ? "Forgotten: your life" : "Forgotten: your gadgets");
                    CombatText.NewText(lp.Hitbox, new Color(255, 214, 120), txt, true);
                }
            }
        }
        if (t > 40 && t < 180 && t % 30 == 0) Leque(de, alvo.Center, 5, 0.8f, 8f * R, 48, 328 + t / 30 % 8, Ouro, 1.2f);
        return t > 200;
    }

    // inverter: o tear vira o pano, e a gravidade vai junto. Os fios da urdidura abrem do olho e varrem.
    bool GInverter(Player alvo, int t)
    {
        if (t == 1) Tocar("golpe8", 1.2f, 0.1f);
        if (t == 30)
        {
            Tremor(12f);
            if (!Main.dedServ) Vfx.Clarao(new Color(150, 170, 255), 0.3f);
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p.active && !p.dead && p.Distance(NPC.Center) < 2600f) EfeitosChefesPlayer.Inverter(p, 170);
            }
        }
        if (t == 40)
        {
            if (Servidor) { Aux = Main.rand.NextBool() ? 1f : -1f; NPC.netUpdate = true; }
            float mira = (alvo.Center - Olho).ToRotation();
            for (int i = -4; i <= 3; i++)
                FioGira(Olho, mira + (i + 0.5f) * 0.21f, 2700f, Aux * 0.0028f, 40, 150, i % 2 == 0 ? 2 : 5, 58);
        }
        if (t >= 96 && t <= 200 && t % 26 == 0) Anel(Olho, 10, 6.5f * R, 46, 336 + t / 26 % 8, Azul, t * 0.05f, 1.25f);
        return t > 244;
    }

    // a lançadeira: o feixe do olho varre de um lado ao outro, três vezes, trocando de sentido
    bool GLancadeira(Player alvo, int t)
    {
        const int ciclo = 88;
        int k = t / ciclo, tt = t % ciclo;
        if (k >= 3) return true;
        if (tt == 4)
        {
            Tocar("golpe3", 1.2f, -0.2f + k * 0.1f);
            float lado = k % 2 == 0 ? 1f : -1f;
            float mira = (alvo.Center - Olho).ToRotation();
            Laser(Olho, mira - lado * 0.5f, lado * 0.0125f, 44, 2, 64, NPC.whoAmI, 2700f, 72);
        }
        if (tt == 30 || tt == 60) Leque(Olho, alvo.Center, 3, 0.9f, 7f * R, 46, 328 + k, Ouro, 1.2f);
        return false;
    }

    int NosVivos()
    {
        int tipo = ModContent.NPCType<NoDoFio>(), n = 0;
        for (int i = 0; i < Main.maxNPCs; i++)
            if (Main.npc[i].active && Main.npc[i].type == tipo) n++;
        return n;
    }

    void Fim(bool acabou)
    {
        if (acabou && Servidor) Mudar(Pairar);
    }

    // ---------------------------------------------------------------- a luta
    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        Cena();
        AtualizarEcos(alvo);
        Lighting.AddLight(NPC.Center, 0.9f, 0.75f, 0.4f);
        if (Fase != 1) NPC.rotation *= 0.9f;
        if (Fase != 4) NPC.spriteDirection = -1;
        if (Fase == 4)
        {
            // o tear não anda: só se arrasta para perto quando o jogador foge para longe
            NPC.velocity *= 0.9f;
            Olhar(alvo.Center);
            if (NPC.Distance(alvo.Center) > 1500f)
                Voar(alvo.Center + new Vector2(NPC.Center.X < alvo.Center.X ? -900f : 900f, -80f), 9f, 0.06f);
            EscuridaoSystem.Pedir(0.25f);
        }
        CuidarDosCortes();
        CuidarDoNovelo();
        CuidarDaTrama();
        if (nucleos != nucleosVistos)
        {
            // um núcleo quebrou: o Preço é devolvido e o lago esvazia
            if (nucleos > nucleosVistos && !Main.dedServ)
            {
                Main.LocalPlayer.ClearBuff(ModContent.BuffType<Esquecido>());
                Vfx.Choque(NPC.Center, Color.White, 600f, 30, 2);
                Vfx.Clarao(new Color(255, 225, 150), 0.4f);
            }
            nucleosVistos = nucleos;
        }

        switch ((int)Estado)
        {
            case Pairar:
            {
                if (Fase == 1)
                {
                    // a agulha ronda o jogador em círculo, de ponta para a frente
                    Vector2 quer = alvo.Center + (Main.GameUpdateCount * 0.035f).ToRotationVector2() * 430f;
                    Vector2 v = (quer - NPC.Center) * 0.12f;
                    if (v.Length() > 26f) v = v.SafeNormalize(Vector2.Zero) * 26f;
                    NPC.velocity = Vector2.Lerp(NPC.velocity, v, 0.15f);
                    if (NPC.velocity.Length() > 1f) NPC.rotation = NPC.velocity.ToRotation() + MathHelper.PiOver4;
                }
                else if (Fase != 4)
                    Voar(alvo.Center + new Vector2((float)Math.Sin(Main.GameUpdateCount * 0.022f) * 340f, Fase == 3 ? -380f : -330f), 11f * R, 0.07f);
                int espera = Fase == 1 ? 40 : Fase == 2 ? 40 : Fase == 3 ? 36 : Fase == 4 ? 44 : 24;
                if (!Servidor || t <= espera / R) break;
                golpes++;
                if (Fase >= 5) { Mudar(Refeito); break; }
                if (Fase == 2 && golpes % 3 == 0 && NosVivos() < 3) { Mudar(Nos); break; }
                Mudar(Fase switch
                {
                    1 => Sortear(Corte, Pesponto, Corte),
                    2 => Sortear(Laco, Cadeia, Corte),
                    3 => Sortear(Trama, Laco, Cadeia),
                    _ => Sortear(Tecer, Lancadeira, Trama),
                });
                break;
            }
            case Corte: Fim(GCorte(alvo, t, Fase == 1 ? 5 : 3, Fase == 1)); break;
            case Pesponto: Fim(GPesponto(alvo, t)); break;
            case Laco: Fim(GLaco(alvo, t)); break;
            case Cadeia: Fim(GCadeia(alvo, t, Fase >= 3 ? 3 : 2)); break;
            case Nos:
            {
                // solta os nós vivos, que boiam até o jogador e estouram
                NPC.velocity *= 0.9f;
                if (t == 1) Tocar("golpe6", 1f, 0.3f);
                if (t == 20)
                    for (int i = 0; i < 4; i++) Chamar(ModContent.NPCType<NoDoFio>(), 6, i);
                Fim(t > 46);
                break;
            }
            case Trama: Fim(GTrama(alvo, t, 8)); break;
            case Teia: Fim(GTeia(alvo, t)); break;
            case Tecer: Fim(GTecer(alvo, t)); break;
            case Inverter: Fim(GInverter(alvo, t)); break;
            case Lancadeira: Fim(GLancadeira(alvo, t)); break;
            case Refeito:
            {
                // fase 5: o Lago dourado sobe e só os fios ficam acima dele. O fio pode ser ferido o tempo todo;
                // quebrar o núcleo da vez esvazia o lago e recomeça a subida.
                bool acabou = GLago(alvo, t);
                if (!Servidor) break;
                int piso = Piso;
                if (piso > 0 && NPC.life <= piso + 1)
                {
                    nucleos++;
                    refeito++;
                    NPC.netUpdate = true;
                    Tremor(20f);
                    Tocar("morte", 0.7f, 0.6f);
                    Explosao(NPC.Center, 260f, 60);
                    LimparTiros();
                    Anel(NPC.Center, 24, 9f * R, 48, 328, Ouro, Main.rand.NextFloat(), 1.3f);
                    Mudar(Refeito);
                }
                else if (acabou)
                {
                    refeito++;
                    Mudar(Refeito);
                }
                break;
            }
            case Exposto:
            {
                // o fio nu: parado e aberto. Quebrar o núcleo da vez fecha a janela na hora.
                Voar(alvo.Center + new Vector2(NPC.Center.X < alvo.Center.X ? -360f : 360f, -200f), 5f, 0.05f);
                if (t == 1)
                {
                    Tocar("dano", 1.2f, 0.4f);
                    if (!Main.dedServ) Vfx.Choque(NPC.Center, Color.White, 600f, 30, 2);
                }
                if (t % 60 == 30) Anel(NPC.Center, 10, 5.5f * R, 44, 328 + t / 60 % 8, Ouro, t * 0.02f, 1.15f);
                if (!Servidor) break;
                int piso = Piso;
                if (piso > 0 && NPC.life <= piso + 1)
                {
                    nucleos++;
                    NPC.netUpdate = true;
                    Tremor(20f);
                    Tocar("morte", 0.7f, 0.6f);
                    Explosao(NPC.Center, 260f, 60);
                    Anel(NPC.Center, 24, 9f * R, 48, 328, Ouro, Main.rand.NextFloat(), 1.3f);
                    Mudar(Refeito);
                }
                else if (t > 380) Mudar(Refeito);
                break;
            }
        }
    }

    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        DesenharEcos(spriteBatch, screenPos);
        DesenharFios();
        if (Fase < 5 || Estado == Morrendo || Estado == Transicao) return;
        if (Estado == Refeito) DesenharLago();
        // os três núcleos em volta do fio nu: acesos os que faltam quebrar
        float giro = Main.GlobalTimeWrappedHourly * 1.4f;
        for (int i = 0; i < 3; i++)
        {
            Vector2 p = NPC.Center + (giro + MathHelper.TwoPi * i / 3f).ToRotationVector2() * (NPC.width * 0.5f + 90f);
            bool vivo = i >= nucleos;
            Vfx.Glow(p, vivo ? new Color(255, 225, 150) : new Color(90, 70, 50), vivo ? 34f : 16f, vivo ? 0.9f : 0.4f);
        }
        if (Estado == Exposto || Estado == Refeito)
        {
            float pulso = 0.8f + 0.2f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 9f);
            Vfx.Anel(NPC.Center, Color.White, (NPC.width * 0.5f + 40f) * pulso, 0.8f);
        }
        else
            Vfx.Anel(NPC.Center, new Color(255, 214, 120), NPC.width * 0.5f + 60f, 0.6f, false);
    }

    // ---------------------------------------------------------------- os fios que ficam no mundo
    void LimparFios()
    {
        cortes.Clear();
        novelos.Clear();
        rastro.Clear();
        trama.Clear();
        PlatN = 0;
    }

    int DanoLocal(float k) => Math.Max(80, (int)(NPC.damage * k));

    // os cortes: cada ponto do rastro estoura em duas agulhas, de lado, um instante depois de a agulha passar por ele
    void CuidarDosCortes()
    {
        uint agora = Main.GameUpdateCount;
        for (int i = cortes.Count - 1; i >= 0; i--)
        {
            CorteFio c = cortes[i];
            int idade = (int)(agora - c.Nasce);
            while (c.Estourados < PontosCorte && idade >= (c.Estourados + 1) * PassoCorte / 48f + EsperaCorte)
            {
                c.Estourados++;
                Vector2 p = c.De + c.Dir * (c.Estourados * PassoCorte);
                Vector2 n = new(-c.Dir.Y, c.Dir.X);
                Atirar(p, n * 8.5f * R, 50, 304 + c.Estourados % 16, Agulha, 1.15f);
                Atirar(p, -n * 8.5f * R, 50, 304 + (c.Estourados + 8) % 16, Agulha, 1.15f);
                if (!Main.dedServ) Vfx.Estouro(p, new Color(255, 225, 150), 40f, 6, false);
            }
            if (c.Estourados >= PontosCorte) { cortes.RemoveAt(i); continue; }
            cortes[i] = c;
        }
    }

    // o novelo: quica no chão, nas paredes e nas bordas da arena, e larga um pedaço de fio a cada três tiques
    void CuidarDoNovelo()
    {
        uint agora = Main.GameUpdateCount;
        rastro.RemoveAll(r => agora - r.Nasce > VidaRastro);
        for (int i = novelos.Count - 1; i >= 0; i--)
        {
            Novelo n = novelos[i];
            n.Vida--;
            float quique = 11f + n.Dono % 3;
            n.Vel.Y = Math.Min(n.Vel.Y + 0.3f, 15f);
            Vector2 nv = Collision.TileCollision(n.Pos - new Vector2(12f), n.Vel, 24, 24, true, true);
            bool bateu = false;
            if (nv.X != n.Vel.X) { n.Vel.X = -n.Vel.X; bateu = true; }
            if (nv.Y != n.Vel.Y)
            {
                n.Vel.Y = n.Vel.Y > 0f ? -Math.Max(n.Vel.Y * 0.85f, quique) : -n.Vel.Y * 0.5f;
                bateu = true;
            }
            n.Pos += nv;
            if (n.Pos.X < n.Centro.X - 950f && n.Vel.X < 0f) { n.Vel.X = -n.Vel.X; bateu = true; }
            if (n.Pos.X > n.Centro.X + 950f && n.Vel.X > 0f) { n.Vel.X = -n.Vel.X; bateu = true; }
            if (n.Pos.Y > n.Centro.Y + 420f && n.Vel.Y > 0f)
            {
                n.Pos.Y = n.Centro.Y + 420f;
                n.Vel.Y = -Math.Max(n.Vel.Y * 0.85f, quique);
                bateu = true;
            }
            if (n.Pos.Y < n.Centro.Y - 750f && n.Vel.Y < 0f) n.Vel.Y = -n.Vel.Y;
            if (bateu && !Main.dedServ) Vfx.Estouro(n.Pos, new Color(255, 214, 120), 30f, 5, false);
            if (n.Vida % 3 == 0 || n.Vida <= 0)
            {
                rastro.Add(new PedacoFio { A = n.Ultimo, B = n.Pos, Nasce = agora });
                n.Ultimo = n.Pos;
            }
            if (n.Vida <= 0)
            {
                if (!Main.dedServ) Vfx.Estouro(n.Pos, new Color(255, 225, 150), 80f, 12, false);
                novelos.RemoveAt(i);
                continue;
            }
            novelos[i] = n;
        }
        if (Main.dedServ || (novelos.Count == 0 && rastro.Count == 0)) return;
        Player lp = Main.LocalPlayer;
        if (!lp.active || lp.dead || lp.immune) return;
        foreach (Novelo n in novelos)
        {
            Vector2 perto = Vector2.Clamp(n.Pos, lp.TopLeft, lp.BottomRight);
            if (Vector2.Distance(perto, n.Pos) < RaioNovelo)
            {
                lp.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), DanoLocal(0.6f), lp.Center.X < n.Pos.X ? -1 : 1);
                return;
            }
        }
        float q = 0f;
        foreach (PedacoFio r in rastro)
        {
            if (agora - r.Nasce < 8 || r.A == r.B) continue;
            if (!Collision.CheckAABBvLineCollision(lp.position, lp.Size, r.A, r.B, 8f, ref q)) continue;
            lp.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), DanoLocal(0.45f), lp.Center.X < r.B.X ? -1 : 1);
            return;
        }
    }

    // a trama: os fios só ferem depois de armados; um tiro amigo ou um golpe corpo a corpo que encoste corta o fio
    void CuidarDaTrama()
    {
        if (trama.Count == 0) return;
        if (Estado != Trama)
        {
            if (!Main.dedServ)
                foreach (FioTrama f in trama)
                    if (f.Cortado == 0) Vfx.Estouro(f.C, new Color(255, 214, 120), 40f, 6, false);
            trama.Clear();
            return;
        }
        uint agora = Main.GameUpdateCount;
        bool cliente = !Main.dedServ;
        Player lp = cliente ? Main.LocalPlayer : default;
        bool vivo = cliente && lp.active && !lp.dead;
        float q = 0f;
        for (int i = trama.Count - 1; i >= 0; i--)
        {
            FioTrama f = trama[i];
            if (f.Cortado > 0)
            {
                f.Cortado++;
                if (f.Cortado > 20) trama.RemoveAt(i);
                else trama[i] = f;
                continue;
            }
            if (agora - f.Nasce < ArmaTrama) continue;
            Vector2 dn = f.Ang.ToRotationVector2(), a = f.C - dn * (CompTrama / 2f), b = f.C + dn * (CompTrama / 2f);
            bool corta = false;
            Vector2 onde = f.C;
            for (int j = 0; j < Main.maxProjectiles; j++)
            {
                Projectile pr = Main.projectile[j];
                if (!pr.active || !pr.friendly || pr.hostile || pr.damage <= 0) continue;
                if (!Collision.CheckAABBvLineCollision(pr.position, pr.Size, a, b, 14f, ref q)) continue;
                corta = true;
                onde = pr.Center;
                break;
            }
            if (!corta && vivo && lp.itemAnimation > 0)
            {
                Item it = lp.HeldItem;
                if (it.damage > 0 && !it.noMelee)
                {
                    Vector2 o = lp.Center + new Vector2(lp.direction * 44f, 0f);
                    if (Collision.CheckAABBvLineCollision(o - new Vector2(40f), new Vector2(80f), a, b, 6f, ref q)) { corta = true; onde = o; }
                }
            }
            if (corta)
            {
                f.Cortado = 1;
                f.Corte = a + dn * Vector2.Dot(onde - a, dn);
                trama[i] = f;
                if (cliente)
                {
                    Vfx.Estouro(f.Corte, Color.White, 50f, 10, false);
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item10, f.Corte);
                }
                continue;
            }
            if (vivo && !lp.immune && Collision.CheckAABBvLineCollision(lp.position, lp.Size, a, b, 6f, ref q))
                lp.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), DanoLocal(0.5f), Vector2.Dot(lp.Center - f.C, new Vector2(-dn.Y, dn.X)) < 0f ? -1 : 1);
        }
    }

    // o Lago dourado: a luz do lago sobe do chão. Sete fios em zigue-zague ficam acima dele, e o lago fere quem afunda.
    void Plataformas()
    {
        for (int i = 0; i < PlatDe.Length; i++)
        {
            float lado = i % 2 == 0 ? -1f : 1f;
            float cx = marca.X + lado * (120f + i % 3 * 90f);
            PlatDe[i] = new Vector2(cx - PlatL / 2f, marca.Y - 110f - i * 120f);
        }
        PlatN = PlatDe.Length;
        PlatAte = Main.GameUpdateCount + 2;
    }

    float NivelLago(int t) => MathHelper.Clamp((t - LagoSobe) * 0.9f, 0f, LagoMax);

    bool GLago(Player alvo, int t)
    {
        if (t == 1)
        {
            Tocar("golpe8", 1.2f, -0.2f);
            if (Servidor) { marca = new Vector2(alvo.Center.X, UtilV2.Chao(alvo.Bottom - new Vector2(0f, 8f), 60)); NPC.netUpdate = true; }
            if (!Main.dedServ) Vfx.Clarao(new Color(255, 214, 120), 0.25f);
        }
        float nivel = NivelLago(t);
        lagoY = marca.Y - nivel;
        Plataformas();
        Voar(new Vector2(marca.X + (float)Math.Sin(t * 0.02f) * 460f, Math.Min(alvo.Center.Y - 380f, lagoY - 220f)), 9f * R, 0.06f);
        if (t > 40 && t % 54 == 0) Leque(NPC.Center, alvo.Center, 3, 0.45f, 7.5f * R, 48, 328 + t / 54 % 8, Ouro, 1.2f);
        if (t > 90 && t % 150 == 75) Anel(NPC.Center, 14, 6f * R, 46, 328 + t / 150 % 8, Ouro, t * 0.01f, 1.2f);
        if (!Main.dedServ)
        {
            Player lp = Main.LocalPlayer;
            if (t > 10 && t < LagoSobe && t % 2 == 0)
                Vfx.Soltar(Vfx.PEstrela, new Vector2(lp.Center.X + Main.rand.NextFloat(-900f, 900f), marca.Y), new Vector2(0f, -2.5f),
                    new Color(255, 214, 120), 16f, 40, 0f, 0.98f);
            if (nivel > 0f)
            {
                if (t % 3 == 0)
                    Vfx.Soltar(Vfx.PEstrela, new Vector2(lp.Center.X + Main.rand.NextFloat(-900f, 900f), lagoY), new Vector2(0f, -1.6f),
                        new Color(255, 230, 160), 14f, 36, 0f, 0.97f);
                if (lp.active && !lp.dead && lp.Bottom.Y > lagoY + 8f && lp.Distance(NPC.Center) < 3200f)
                {
                    lp.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), DanoLocal(0.55f), 0);
                    if (lp.velocity.Y > -8f) lp.velocity = new Vector2(lp.velocity.X, -8f);
                }
            }
        }
        return t > LagoFim;
    }

    // o jogador local pisa nos fios do lago: só quando vem caindo por cima, e segurar para baixo atravessa
    public static void Pisar(Player p)
    {
        if (PlatN <= 0 || Main.GameUpdateCount > PlatAte) return;
        if (p.controlDown || p.velocity.Y < 0f || p.grappling[0] >= 0) return;
        float antes = p.oldPosition.Y + p.height, agora = p.position.Y + p.height;
        for (int i = 0; i < PlatN; i++)
        {
            Vector2 a = PlatDe[i];
            if (p.position.X + p.width < a.X || p.position.X > a.X + PlatL) continue;
            if (antes > a.Y + 2f || agora < a.Y) continue;
            p.position = new Vector2(p.position.X, a.Y - p.height);
            p.velocity = new Vector2(p.velocity.X, 0f);
            p.fallStart = (int)(p.position.Y / 16f);
            return;
        }
    }

    // ---------------------------------------------------------------- desenho dos fios
    static void Circulo(Vector2 c, float raio, Color cor, float largura)
    {
        Vector2 antes = c + new Vector2(raio, 0f);
        for (int i = 1; i <= 16; i++)
        {
            Vector2 q = c + (MathHelper.TwoPi * i / 16f).ToRotationVector2() * raio;
            ArteChefe.Linha(antes, q, cor, largura);
            antes = q;
        }
    }

    void DesenharFios()
    {
        uint agora = Main.GameUpdateCount;
        Color ouro = new(255, 214, 120), claro = new(255, 245, 210);
        foreach (CorteFio c in cortes)
        {
            int idade = (int)(agora - c.Nasce);
            float ini = c.Estourados * PassoCorte, fim = Math.Min(idade * 48f, CompCorte);
            if (fim <= ini) continue;
            Vector2 a = c.De + c.Dir * ini, b = c.De + c.Dir * fim;
            Vfx.Feixe(a, b, ouro, 12f, 0.6f);
            ArteChefe.Linha(a, b, claro, 2f);
            Vfx.Glow(c.De + c.Dir * (ini + PassoCorte), new Color(255, 225, 150), 14f, 0.8f);
        }
        foreach (PedacoFio r in rastro)
        {
            if (r.A == r.B) continue;
            float vida = 1f - (agora - r.Nasce) / (float)VidaRastro;
            Vfx.Feixe(r.A, r.B, ouro, 10f, 0.55f * vida);
            ArteChefe.Linha(r.A, r.B, claro * vida, 2f);
        }
        foreach (Novelo n in novelos)
        {
            float giro = n.Vida * 0.15f;
            Vfx.Glow(n.Pos, new Color(255, 200, 100), 46f, 0.7f);
            for (int k = 0; k < 4; k++)
            {
                Vector2 u = (giro + k * MathHelper.PiOver4).ToRotationVector2() * RaioNovelo;
                ArteChefe.Linha(n.Pos - u, n.Pos + u, claro, 3f);
            }
            Circulo(n.Pos, RaioNovelo, ouro, 3f);
        }
        foreach (FioTrama f in trama)
        {
            Vector2 dn = f.Ang.ToRotationVector2(), a = f.C - dn * (CompTrama / 2f), b = f.C + dn * (CompTrama / 2f);
            if (f.Cortado > 0)
            {
                float s = f.Cortado / 20f, meio = Vector2.Dot(f.Corte - a, dn);
                Vector2 m1 = a + dn * Math.Max(0f, meio - 400f * s - 4f), m2 = a + dn * Math.Min(CompTrama, meio + 400f * s + 4f);
                Vfx.Feixe(a, m1, ouro, 8f, 0.5f * (1f - s));
                Vfx.Feixe(m2, b, ouro, 8f, 0.5f * (1f - s));
                continue;
            }
            int idade = (int)(agora - f.Nasce);
            if (idade < ArmaTrama)
            {
                ArteChefe.Linha(a, b, ouro * (0.25f + 0.35f * idade / ArmaTrama), 1.5f);
                continue;
            }
            Vfx.Feixe(a, b, ouro, 9f, 0.75f);
            ArteChefe.Linha(a, b, claro, 2f);
        }
    }

    void DesenharLago()
    {
        Color ouro = new(255, 214, 120);
        for (int i = 0; i < PlatN; i++)
        {
            Vector2 a = PlatDe[i], b = a + new Vector2(PlatL, 0f);
            Vfx.Feixe(a, b, ouro, 10f, 0.6f);
            ArteChefe.Linha(a, b, new Color(255, 240, 200), 3f);
            Vfx.Glow(a, ouro, 12f, 0.8f);
            Vfx.Glow(b, ouro, 12f, 0.8f);
        }
        int t = (int)Timer;
        float nivel = NivelLago(t), y = marca.Y - nivel;
        float x0 = Main.screenPosition.X - 100f, x1 = Main.screenPosition.X + Main.screenWidth + 100f;
        float fundo = Main.screenPosition.Y + Main.screenHeight + 100f;
        if (nivel <= 0f)
        {
            // o aviso: uma linha de luz no chão, que engrossa até o lago começar a subir
            float k = MathHelper.Clamp(t / (float)LagoSobe, 0f, 1f);
            Vfx.Feixe(new Vector2(x0, y), new Vector2(x1, y), ouro, 6f + 12f * k, 0.3f + 0.5f * k);
            return;
        }
        if (y >= fundo) return;
        float alto = fundo - y;
        ArteChefe.Linha(new Vector2(x0, y + alto / 2f), new Vector2(x1, y + alto / 2f), new Color(255, 200, 90) * 0.22f, alto);
        ArteChefe.Linha(new Vector2(x0, y + 30f), new Vector2(x1, y + 30f), new Color(255, 225, 140) * 0.25f, 60f);
        float onda = Main.GlobalTimeWrappedHourly * 3f;
        Vector2 antes = new(x0, y + (float)Math.Sin(x0 * 0.01f + onda) * 5f);
        for (float x = x0 + 40f; x <= x1 + 40f; x += 40f)
        {
            Vector2 q = new(x, y + (float)Math.Sin(x * 0.01f + onda) * 5f);
            Vfx.Feixe(antes, q, new Color(255, 230, 150), 12f, 0.7f);
            antes = q;
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaPrimeiroFio>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueV5.PrimeiroFio(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(PrimeiroFio));
}

// Nó do fio: boia até o jogador, incha e estoura. Quem o quebra antes não leva a explosão.
// ai[0] = Primeiro Fio, ai[1] = lugar na roda, ai[2] = relógio, ai[3] = pavio
public class NoDoFio : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/PrimeiroFio/PrimeiroFioLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<PrimeiroFio>();
    protected override int Poeira => DustID.GoldFlame;
    protected override float EscalaArte => 2.6f;

    public override void SetDefaults()
    {
        NPC.width = 60; NPC.height = 60;
        NPC.lifeMax = 60000; NPC.damage = 100; NPC.defense = 30;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.2f;
        NPC.HitSound = SoundID.NPCHit5; NPC.DeathSound = SoundID.NPCDeath7;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        Lighting.AddLight(NPC.Center, 0.6f, 0.5f, 0.2f);
        if (NPC.ai[2] == 1f) NPC.velocity = (NPC.ai[1] * 1.6f).ToRotationVector2() * 13f;
        if (NPC.ai[3] > 0f)
        {
            // o pavio: para, incha e estoura
            NPC.velocity *= 0.85f;
            NPC.ai[3]++;
            if (NPC.ai[3] >= 36f)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjExplosao>(), Escala.Proj(62), 0f, Main.myPlayer, 150f);
                NPC.life = 0;
                NPC.HitEffect();
                NPC.active = false;
                if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
            }
            return;
        }
        if (NPC.ai[2] > 20f)
        {
            Vector2 v = (p.Center - NPC.Center).SafeNormalize(Vector2.Zero) * 6.5f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, v, 0.04f);
        }
        if (NPC.ai[2] > 30f && (NPC.Distance(p.Center) < 120f || NPC.ai[2] > 480f))
        {
            NPC.ai[3] = 1f;
            Atacando = true;
            NPC.netUpdate = true;
        }
    }
}
