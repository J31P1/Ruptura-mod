using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaFiandeiros;

namespace Ruptura.Content.NPCs.Chefes.Fiandeiros;

// Os Fiandeiros (chefe 14): no Tear Vazio, depois do Senhor da Lua. Dois irmãos que Ilvane teceu para ajudá-la no tecido novo.
// O irmão corta: investe, arremessa lâminas, gira. A irmã costura: agulhas com fio, teias esticadas no ar, casulos.
// Os dois são o mesmo tipo de NPC: o irmão nasce da invocação e chama a irmã (ai[2] = MarcaIrma ao nascer).
// Fase 1: cada um com os seus golpes. Fase 2 (meia vida de cada um): fúria, e um fio esticado entre os dois.
// Fase 3: quando um cai, o outro se cura um pouco, herda os golpes do irmão morto e luta por dois.
// Os dois são terrestres: andam e correm no chão (o piso imaginário dos gigantes, que acompanha o terreno perto do
// jogador). O irmão investe rasteiro; a irmã é aranha e salta: dá botes em arco, costura do alto e pousa com força.
[AutoloadBossHead]
public class Fiandeiros : ChefeV5
{
    const int Rondar = 0, Investida = 1, Laminas = 2, Roda = 3, Agulhas = 4, Teia = 5, Casulo = 6, Aranhas = 7;
    public const float MarcaIrma = 5555f;
    public const float Esc = Porte.Fiandeiros;

    public bool Irma { get; private set; }
    bool visto, entrou, viuPar;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaFiandeiros.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => Sozinho ? new[] { 2f, 2f } : new[] { 0.5f, -1f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? (Irma ? IrmaTrans : IrmaoTrans) : (Irma ? IrmaFuriaAtaque : IrmaoFuriaAtaque);
    protected override Anim AnimMorte => Irma ? IrmaMorte : IrmaoMorte;
    protected override Anim IdleDaFase(int f) => Irma ? (f >= 2 ? IrmaFuriaIdle : IrmaIdle) : (f >= 2 ? IrmaoFuriaIdle : IrmaoIdle);
    Anim Golpe => Irma ? (Fase >= 2 ? IrmaFuriaAtaque : IrmaAtaque) : (Fase >= 2 ? IrmaoFuriaAtaque : IrmaoAtaque);
    protected override int VidaBase => 650000;
    protected override int DanoBase => 150;
    protected override int DefesaBase => 60;
    protected override string NomeTrilha => "chefe14_fiandeiros";
    protected override int MusicaReserva => MusicID.MoonLord;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/Fiandeiros/Fiandeiros_Fundo";
    public override Color CorTema => Fase >= 3 ? new Color(255, 140, 230) : new Color(190, 130, 255);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraVeu>();
    protected override int PoeiraTema => DustID.PurpleTorch;
    protected override float EscalaArte => Esc * (Fase >= 3 ? 1.12f : 1f);
    protected override float EscalaTiro => 1.7f;
    protected override float NucleoContato => 0.55f;
    protected override float Folga => NPC.height * 0.5f + 150f;
    protected override bool VoaSempre => false;
    protected override bool PisaNoAr => true;
    // os pés do desenho (linha 110 do irmão, 112 da irmã, numa folha de 122) ficam na base da caixa
    protected override Vector2 Desvio => new(0f, NPC.height / 2f - ((Irma ? 112f : 110f) - A / 2f) * EscalaArte - gingado);
    protected override bool GolpeDeCorpo => Estado == Investida && NPC.velocity.Length() > 17f || noAr && NPC.velocity.Y > 5f;
    protected override float Rastro => Estado == Investida ? 0.8f : noAr ? 0.5f : Fase >= 3 ? 0.3f : 0f;
    protected override string ChaveDaFase => Irma ? "FiandeirosIrma" : "Fiandeiros";
    protected override string ChaveFala => !entrou ? (Irma ? "FiandeirosIrma" : "Fiandeiros") : ParVivo ? (Irma ? "FiandeiraCai" : "FiandeiroCai") : "Fiandeiros";

    float Rf => R * (Fase >= 3 ? 1.18f : Fase == 2 ? 1.08f : 1f);

    // ---- chão e saltos
    bool noAr;             // no meio de um salto
    int saltos;            // quantos já deu (alterna os sprites das agulhas do pouso)
    int esperaSalto = 40;  // ticks até poder saltar de novo
    float passoAnda, gingado;
    // quem salta: a irmã; e, na fase 3, o irmão que herdou a costura dela
    bool Saltadora => Irma || Fase >= 3;

    // pés no chão. Devolve true no tick em que pousa de um salto.
    bool Chao(Player alvo)
    {
        bool pisou = PisoVirtual(alvo, 0.8f);
        // passo: um gingado curto enquanto anda (a folha não tem animação de andar)
        float vx = Math.Abs(NPC.velocity.X);
        if (pisou && vx > 1f)
        {
            passoAnda += vx * (Irma ? 0.06f : 0.04f);
            gingado = Math.Abs((float)Math.Sin(passoAnda)) * (Irma ? 3f : 5f);
            if (!Main.dedServ && vx > 5f && Main.GameUpdateCount % 6 == 0)
                Dust.NewDustDirect(new Vector2(NPC.position.X, NPC.Bottom.Y - 8f), NPC.width, 8, DustID.PurpleTorch, -NPC.velocity.X * 0.2f, -1f, 120, default, 1.2f).noGravity = true;
        }
        else gingado *= 0.8f;
        NPC.rotation = noAr ? MathHelper.Clamp(NPC.velocity.X * 0.012f, -0.28f, 0.28f) : NPC.rotation * 0.75f;
        if (pisou && noAr)
        {
            noAr = false;
            Pousar();
            return true;
        }
        return false;
    }

    // salto de aranha: um arco até a coluna "destinoX". O impulso cresce se o jogador está alto, para o arco alcançá-lo.
    void Saltar(Player alvo, float destinoX, float impulso)
    {
        float alto = Math.Max(0f, NPC.Bottom.Y - alvo.Center.Y);
        impulso = MathHelper.Clamp(Math.Max(impulso, (float)Math.Sqrt(1.6f * (alto + 110f))), 12f, 30f);
        float tempo = 2f * impulso / 0.8f;
        NPC.velocity.Y = -impulso;
        NPC.velocity.X = MathHelper.Clamp((destinoX - NPC.Center.X) / tempo, -22f, 22f);
        noAr = true;
        saltos++;
        Tocar("golpe2", 0.8f, 0.5f);
        Poeira(DustID.PurpleTorch, 10, 4f, 1.3f);
        NPC.netUpdate = true;
    }

    void Pousar()
    {
        Tremor(Fase >= 2 ? 7f : 4f);
        Poeira(DustID.PurpleTorch, 16, 5f, 1.4f);
        Tocar("golpe1", 0.7f, -0.4f);
        NPC.velocity.X *= 0.4f;
        if (Fase >= 2)
        {
            // na fúria o pouso crava agulhas que correm rente ao chão para os dois lados
            for (int lado = -1; lado <= 1; lado += 2)
                Atirar(new Vector2(NPC.Center.X, NPC.Bottom.Y - 26f), new Vector2(lado * 10f * Rf, 0f), 40, 304 + (saltos * 2 + (lado > 0 ? 1 : 0)) % 16, Agulha, 1.2f);
        }
    }

    // de que lado do jogador ele está agora
    float LadoAtual(Player alvo) => NPC.Center.X >= alvo.Center.X ? 1f : -1f;
    int Lado => Irma ? -1 : 1;
    Vector2 Maos => Ponto(34f, -18f);
    protected override Vector2[] PontosDeAtaque => new[] { Maos };

    static readonly int Lamina = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(6);
    static readonly int Agulha = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(3);

    // o outro irmão, enquanto existir
    bool TemPar(out NPC par)
    {
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == NPC.type && n.whoAmI != NPC.whoAmI && n.ModNPC is Fiandeiros f && !f.Lacaio) { par = n; return true; }
        }
        par = default;
        return false;
    }
    bool ParVivo => TemPar(out NPC p) && p.ai[0] != Morrendo;
    bool Sozinho => viuPar && !ParVivo;

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = (int)(CaixaL1 * 0.5f * Esc);
        NPC.height = (int)(CaixaA1 * 0.7f * Esc);
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath6;
        NPC.value = Item.buyPrice(platinum: 1);
        NPC.npcSlots = 6f;
    }

    public override void AI()
    {
        if (!visto)
        {
            visto = true;
            if (NPC.ai[2] == MarcaIrma)
            {
                NPC.ai[2] = 0f;
                Irma = true;
                try { NPC.GivenName = Language.GetTextValue("Mods.Ruptura.Efeitos.Fiandeira"); } catch (Exception) { }
            }
            else if (NPC.ai[2] != MarcaLacaio)
            {
                try { NPC.GivenName = Language.GetTextValue("Mods.Ruptura.Efeitos.Fiandeiro"); } catch (Exception) { }
                if (Servidor && !TemPar(out _))
                {
                    int i = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X - 700, (int)NPC.Center.Y, NPC.type, 0, 0f, 0f, MarcaIrma, 1f);
                    if (i >= 0 && i < Main.maxNPCs && Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: i);
                }
            }
        }
        if (!viuPar && TemPar(out _)) viuPar = true;
        base.AI();
        entrou = true;
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = IdleDaFase(Fase);
        return (int)Estado switch
        {
            Rondar => (idle, 6, true),
            Investida => (Golpe, 3, true),
            Roda => (Golpe, 2, true),
            _ => (Golpe, 4, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(14f);
        if (nova == 3 && Servidor)
        {
            // luto: o que sobrou costura as próprias feridas com o fio do irmão
            int cura = (int)(NPC.lifeMax * 0.2f);
            NPC.life = Math.Min(NPC.lifeMax, NPC.life + cura);
            NPC.HealEffect(cura);
            NPC.defense = DefesaBase + 10;
            NPC.netUpdate = true;
        }
        if (nova >= 2) Anel(NPC.Center, 20, 8f, 40, Irma ? 304 : 128, Irma ? Agulha : Lamina, Main.rand.NextFloat(), 1.2f);
    }

    protected override void AoTransicionar(int t)
    {
        Chao(Alvo);
        if (t == 1) Tocar("golpe4", 1.2f, Irma ? 0.3f : -0.3f);
        Poeira(DustID.PurpleTorch, 2, 7f, 1.6f);
    }

    protected override void AoMorrerAnim(int t)
    {
        noAr = false;
        Chao(Alvo);
        NPC.velocity.X *= 0.9f;
        Poeira(DustID.PurpleTorch, 3, 8f, 1.8f);
        if (t % 16 == 0) Tocar("dano", 0.8f, t / 120f);
        // o primeiro a cair some sem saque nem aviso: a luta só acaba quando os dois caem
        if (t >= DuracaoMorte - 1 && Servidor && TemPar(out _))
        {
            if (!Main.dedServ) Vfx.Estouro(NPC.Center, CorTema, NPC.width * 0.6f, 30);
            NPC.active = false;
            if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
        }
    }

    // os dois ficam em lados opostos do jogador, andando no chão; sozinho, o que sobrou troca de lado de tempos em tempos
    void Ronda(Player alvo, float vel)
    {
        Chao(alvo);
        Olhar(alvo.Center);
        if (noAr)
            return;   // no ar o salto segue o arco: não muda de rumo
        float lado = Sozinho ? (Math.Sin(Main.GameUpdateCount * 0.012f) >= 0 ? 1f : -1f) : Lado;
        float dx = alvo.Center.X + lado * (Irma ? 470f : 380f) - NPC.Center.X;
        float longe = Math.Abs(dx);
        // ficou para trás: corre mais
        float teto = vel * Rf * (1f + MathHelper.Clamp((longe - 700f) / 500f, 0f, 1.5f));
        float quer = longe < 24f ? 0f : Math.Sign(dx) * Math.Min(teto, longe / 8f + 1.5f);
        NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, quer, 0.12f);
    }

    // os saltos da irmã, conforme o golpe: 0 bote em cima do jogador, 1 salto alto no lugar dela, 2 pulo para trás
    void SaltoDeAranha(Player alvo, int tipo, int espera)
    {
        if (esperaSalto > 0) esperaSalto--;
        if (!Saltadora || noAr || !NoPiso || esperaSalto > 0)
            return;
        float lado = LadoAtual(alvo);
        if (tipo == 0) Saltar(alvo, alvo.Center.X + alvo.velocity.X * 22f, 18f);
        else if (tipo == 1) Saltar(alvo, alvo.Center.X + lado * 470f, 21f);
        else Saltar(alvo, alvo.Center.X + lado * 660f, 15f);
        esperaSalto = espera;
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        Lighting.AddLight(NPC.Center, 0.6f, 0.3f, 0.8f);
        bool par = TemPar(out NPC outro);

        // a irmã espera o irmão terminar de falar
        if (par && outro.ai[0] == Apresentacao)
        {
            NPC.dontTakeDamage = true;
            Ronda(alvo, 8f);
            Timer = 0;
            return;
        }

        bool cortes = !Irma || Fase >= 3, costura = Irma || Fase >= 3;

        switch ((int)Estado)
        {
            case Rondar:
            {
                Ronda(alvo, 9.5f);
                // a aranha não espera parada: dá um bote em arco para cima do jogador
                SaltoDeAranha(alvo, 0, 84);
                // fase 2: o fio entre os dois. Não fique no meio.
                if (Fase >= 2 && par && !Irma && outro.ai[0] != Morrendo && t == 20)
                {
                    Fio(NPC.Center, outro.Center, 44, 70, 6, 48);
                    Tocar("golpe3", 0.8f, 0.5f);
                }
                int espera = (Fase == 1 ? 56 : Fase == 2 ? 44 : 30) + (Irma && Fase < 3 && NPC.localAI[1] == 0f ? 50 : 0);
                if (Servidor && t > espera / Rf)
                {
                    NPC.localAI[1] = 1f;
                    NPC.localAI[2] = 0;
                    Mudar(cortes && costura ? Sortear(Investida, Teia, Laminas, Agulhas, Roda, Casulo, Aranhas)
                        : cortes ? Sortear(Investida, Laminas, Roda, Investida)
                        : Sortear(Agulhas, Teia, Casulo, Agulhas, Aranhas));
                }
                break;
            }
            case Investida:
            {
                // investidas rasteiras que atravessam o jogador com um corte largo; na fúria cada uma deixa um fio esticado no caminho.
                // Se o jogador está no alto, a investida vira um bote inclinado: ele sai do chão e cai de volta.
                int ciclo = 46;
                int vezes = Fase == 1 ? 3 : Fase == 2 ? 4 : 5;
                int tt = t % ciclo;
                Chao(alvo);
                if (tt < 18)
                {
                    // toma distância correndo, do lado em que já está (cada investida o deixa do outro lado)
                    float dx = alvo.Center.X + LadoAtual(alvo) * 560f - NPC.Center.X;
                    if (!noAr) NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, Math.Sign(dx) * Math.Min(17f, Math.Abs(dx) / 6f), 0.2f);
                    Olhar(alvo.Center);
                    if (tt == 6) Aviso(NPC.Center, 1400f, (alvo.Center - NPC.Center).ToRotation(), 6);
                }
                else if (tt == 18)
                {
                    Vector2 dir = (alvo.Center + alvo.velocity * 6f - NPC.Center).SafeNormalize(Vector2.UnitX);
                    dir.Y = MathHelper.Clamp(dir.Y, -0.55f, 0f);   // nunca para baixo do chão, e no máximo um bote inclinado
                    dir.X = (dir.X >= 0f ? 1f : -1f) * (float)Math.Sqrt(1f - dir.Y * dir.Y);
                    NPC.velocity = dir * 30f * Rf;
                    Tocar("golpe1", 1.1f, Irma ? 0.3f : -0.1f);
                    if (Fase >= 2) Fio(NPC.Center, NPC.Center + dir * 1300f, 16, 110, 6, 46);
                    NPC.netUpdate = true;
                }
                else if (tt < 38)
                {
                    if (tt == 23) Corte(NPC.Center, NPC.width * 0.5f + 240f, NPC.velocity.ToRotation(), 6, t / ciclo % 2 == 0 ? 1 : -1, NPC.whoAmI, 52);
                }
                else NPC.velocity.X *= 0.72f;
                if (t >= ciclo * vezes - 1) Mudar(Rondar);
                break;
            }
            case Laminas:
            {
                // leques de lâminas, alternando abertos e fechados
                Ronda(alvo, 6f);
                int n = Fase == 1 ? 4 : 6;
                if (t >= 14 && (t - 14) % 18 == 0 && (t - 14) / 18 < n)
                {
                    int k = (t - 14) / 18;
                    Tocar("golpe2", 1f, k * 0.06f);
                    bool aberto = k % 2 == 0;
                    Leque(Maos, alvo.Center + alvo.velocity * 10f, aberto ? (Fase == 1 ? 5 : 7) : 4, aberto ? 1.0f : 0.3f, (aberto ? 12f : 15f) * Rf, 44,
                        128 + k % 8, Lamina | (aberto ? 0 : ProjChefe.Acelera), 1.2f);
                }
                if (t > 24 + n * 18) Mudar(Rondar);
                break;
            }
            case Roda:
            {
                // gira no lugar, de pés no chão: dois cortes fecham o círculo e as lâminas saem em espiral
                Chao(alvo);
                NPC.velocity.X *= 0.88f;
                if (t == 1) { Tocar("golpe4", 1.1f); Aux = Main.rand.NextFloat(MathHelper.TwoPi); NPC.netUpdate = true; }
                if (t == 14 || t == 60 || (Fase >= 2 && t == 104))
                {
                    Corte(NPC.Center, NPC.width * 0.5f + 300f, Aux, 6, 1, NPC.whoAmI, 54);
                    Corte(NPC.Center, NPC.width * 0.5f + 300f, Aux + MathHelper.Pi, 6, 1, NPC.whoAmI, 54);
                    Tremor(6f);
                }
                int dur = Fase == 1 ? 110 : 150;
                if (t >= 20 && t < 20 + dur && t % 7 == 0)
                    for (int k = 0; k < 3; k++)
                        Atirar(NPC.Center, (Aux + t * 0.085f + k * MathHelper.TwoPi / 3f).ToRotationVector2() * 8.5f * Rf, 42, 128 + t / 7 % 8, Lamina, 1.15f);
                if (t > 36 + dur) Mudar(Rondar);
                break;
            }
            case Agulhas:
            {
                // agulhas com fio: três seguem o jogador de leve, e na fúria saem mais duas pelos lados.
                // A aranha costura saltando: sobe alto e arremessa lá de cima.
                Ronda(alvo, 5f);
                SaltoDeAranha(alvo, 1, 14);
                int n = Fase == 1 ? 5 : 7;
                if (t >= 14 && (t - 14) % 16 == 0 && (t - 14) / 16 < n)
                {
                    int k = (t - 14) / 16;
                    Tocar("golpe2", 0.9f, 0.3f + k * 0.04f);
                    Leque(Maos, alvo.Center, 3, 0.4f, 11.5f * Rf, 42, 304 + k * 2 % 16, Agulha | ProjChefe.Teleguiado, 1.25f);
                    if (Fase >= 2)
                    {
                        Vector2 d = (alvo.Center - Maos).SafeNormalize(Vector2.UnitY);
                        Atirar(Maos, d.RotatedBy(1.1f) * 9f * Rf, 40, 312 + k % 8, Agulha | ProjChefe.Teleguiado | ProjChefe.Acelera, 1.2f);
                        Atirar(Maos, d.RotatedBy(-1.1f) * 9f * Rf, 40, 312 + (k + 3) % 8, Agulha | ProjChefe.Teleguiado | ProjChefe.Acelera, 1.2f);
                    }
                }
                if (t > 24 + n * 16) Mudar(Rondar);
                break;
            }
            case Teia:
            {
                // a teia: fios esticados cruzando perto de onde o jogador está. Cada fio avisa antes de ferir.
                // Ela pula para trás e tece de longe.
                Ronda(alvo, 4f);
                if (t < 40) SaltoDeAranha(alvo, 2, 30);
                int fios = Fase == 1 ? 5 : Fase == 2 ? 6 : 8;
                int levas = Fase == 1 ? 2 : 3;
                int ciclo = 96;
                int tt = t % ciclo;
                if (tt == 1) { Aux = Main.rand.NextFloat(MathHelper.Pi); NPC.netUpdate = true; Tocar("golpe3", 1f, 0.2f); }
                if (tt >= 8 && (tt - 8) % 6 == 0 && (tt - 8) / 6 < fios && t / ciclo < levas)
                {
                    int k = (tt - 8) / 6;
                    Vector2 centro = alvo.Center + alvo.velocity * 18f + (Aux * 3f + k * 2.4f).ToRotationVector2() * (60f + k * 34f % 230f);
                    FioPor(centro, Aux + k * MathHelper.Pi / fios, 2600f, 48, 120, 6, 46);
                }
                if (Fase >= 2 && tt == 60) Leque(Maos, alvo.Center, 5, 1.3f, 7f * Rf, 40, 316, Agulha, 1.2f);
                if (t >= ciclo * levas + 40) Mudar(Rondar);
                break;
            }
            case Casulo:
            {
                // casulo: agulhas param em volta do jogador e depois fecham todas de uma vez. Saia pela brecha.
                Ronda(alvo, 5f);
                SaltoDeAranha(alvo, 1, 66);
                int levas = Fase == 1 ? 1 : 2;
                if (t == 1) { Aux = Main.rand.NextFloat(MathHelper.TwoPi); NPC.netUpdate = true; }
                for (int leva = 0; leva < levas; leva++)
                {
                    if (t != 16 + leva * 80) continue;
                    Tocar("golpe3", 1f, -0.2f + leva * 0.3f);
                    int n = Fase == 1 ? 14 : 18;
                    for (int i = 0; i < n; i++)
                    {
                        if (i < 3) continue;   // a brecha
                        Vector2 o = (Aux + leva * 2.1f + MathHelper.TwoPi * i / n).ToRotationVector2();
                        Atirar(alvo.Center + o * 500f, o.RotatedBy(MathHelper.PiOver2) * 3f, 42, 304 + i % 16, Agulha | ProjChefe.Para, 1.2f);
                    }
                }
                if (t > 40 + levas * 80) Mudar(Rondar);
                break;
            }
            case Aranhas:
            {
                Ronda(alvo, 6f);
                if (t == 14)
                {
                    Tocar("golpe4", 0.9f, 0.4f);
                    for (int i = 0; i < 3; i++) Chamar(ModContent.NPCType<AranhaDeFuso>(), Fase >= 3 ? 6 : 4, i * 2f);
                }
                if (t > 50) Mudar(Rondar);
                break;
            }
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaFiandeiros>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueV5.Fiandeiros(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(Fiandeiros));
}

// Aranha de fuso: persegue pelo ar em arrancos e dispara agulhas.
public class AranhaDeFuso : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/Fiandeiros/FiandeirosLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<Fiandeiros>();
    protected override int Poeira => DustID.PurpleTorch;
    protected override float EscalaArte => Porte.Lacaio(Fiandeiros.Esc) * 1.3f;

    public override void SetDefaults()
    {
        NPC.width = 54; NPC.height = 40;
        NPC.lifeMax = 9000; NPC.damage = 110; NPC.defense = 40;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.3f;
        NPC.HitSound = SoundID.NPCHit29; NPC.DeathSound = SoundID.NPCDeath32;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        float fase = (NPC.ai[2] + NPC.ai[1] * 20f) % 90f;
        Vector2 d = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
        if (fase < 30f) NPC.velocity *= 0.92f;
        else NPC.velocity = Vector2.Lerp(NPC.velocity, d.RotatedBy(Math.Sin(NPC.ai[2] * 0.05f) * 0.6f) * 10f * Escala.Ritmo, 0.08f);
        NPC.spriteDirection = p.Center.X > NPC.Center.X ? -1 : 1;
        if ((int)fase == 20 && NPC.Distance(p.Center) < 900f)
        {
            Atacando = true;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, d * 11f, ModContent.ProjectileType<ProjChefe>(), Escala.Proj(38), 0f, Main.myPlayer,
                    304 + Main.rand.Next(16), ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(3), 1.1f);
        }
    }
}
