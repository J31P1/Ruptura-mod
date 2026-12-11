using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaEclipseVivo;

namespace Ruptura.Content.NPCs.Chefes.EclipseVivo;

// O Eclipse Vivo (chefe 11): durante um eclipse, depois da Plantera. Um sol negro com um olho, que devora a luz: enquanto
// ele vive o mundo escurece, e de perto as tochas e lâmpadas quase não iluminam (Sem Luz). Só os ataques dele brilham.
// Proeminências: arcos de plasma saem da borda dele e descem até o chão, onde o fogo estoura. Olhar que apaga: um cone de
// escuridão persegue o jogador; dentro dele as tochas viram brasa e brasas acendem no ar. Fase 2: vira um olho com tentáculos
// que chicoteiam em arco à distância. Fase 3: Totalidade: tudo fica preto, só o anel da coroa ilumina e o calor sobe
// (blocos fazem sombra); no fim a coroa estoura empurrando.
// Ele não investe: fica longe, no céu, de um lado do jogador, ataca dali e de tempos em tempos atravessa por cima para
// o outro lado. Não passa por dentro dos blocos e nunca desce abaixo da superfície.
[AutoloadBossHead]
public class EclipseVivo : ChefeV4
{
    const int Pairar = 0, Flare = 1, Olhar_ = 2, Chicote = 3, Travessia = 4, Coroa = 5, Devorar = 6, Brasas = 7, Calor = 8;
    public const float Esc = Porte.Eclipse;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaEclipseVivo.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.66f, 0.33f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 78000;
    protected override int DanoBase => 105;
    protected override int DefesaBase => 42;
    protected override string NomeTrilha => "chefe11_eclipse";
    protected override int MusicaReserva => MusicID.Eclipse;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/EclipseVivo/EclipseVivo_Fundo";
    public override Color CorTema => new(255, 110, 60);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraVeu>();
    protected override int PoeiraTema => DustID.Torch;
    protected override float EscalaArte => Esc;

    // a pupila, medida na folha: o olhar e as labaredas miradas saem dela; a coroa e os anéis saem do centro do disco
    Vector2 Olho => Fase == 1 ? Ponto(16, 0) : Fase == 2 ? Ponto(33, -2) : Ponto(24, -4);
    public override Vector2 OrigemDoLaser => Estado == Olhar_ ? Olho : NPC.Center;
    protected override Vector2[] PontosDeAtaque => new[] { Olho };

    protected override float EscalaTiro => Porte.Tiro(Esc);
    protected override float NucleoContato => 0.5f;
    protected override float Folga => NPC.height * 0.5f + 170f;
    protected override float Rastro => Estado == Travessia ? 0.5f : 0f;

    // ---- o posto no céu: longe do jogador, de um lado, no ar livre e nunca abaixo da superfície
    const float Distancia = 660f, Altura = 330f;
    int ataquesNoLado;   // só o servidor conta: depois de dois golpes de um lado, ele atravessa

    float LadoAtual(Player alvo) => NPC.Center.X >= alvo.Center.X ? 1f : -1f;

    // a linha da superfície: o centro dele nunca passa daqui para baixo
    float Teto => (float)Main.worldSurface * 16f - NPC.height * 0.5f - 64f;

    Vector2 NoCeu(Vector2 quer)
    {
        quer.Y = Math.Min(quer.Y, Teto);
        // sobe o posto até ele caber no ar livre
        for (int k = 0; k < 24 && Collision.SolidCollision(quer - NPC.Size / 2f, NPC.width, NPC.height); k++) quer.Y -= 48f;
        return quer;
    }

    Vector2 Posto(Player alvo, float lado, float dist = Distancia, float alt = Altura)
        => NoCeu(alvo.Center + new Vector2(lado * dist, -alt + (float)Math.Sin(Main.GameUpdateCount * 0.03f) * 40f));

    void Postar(Player alvo, float vel, float dist = Distancia, float alt = Altura)
    {
        Voar(Posto(alvo, LadoAtual(alvo), dist, alt), vel * R, 0.08f);
        if (Fase > 1) Olhar(alvo.Center);
    }

    // corpo de verdade: bate nos blocos em vez de atravessar; se nasceu ou ficou enterrado, sobe até se soltar
    void Corpo()
    {
        bool preso = Collision.SolidCollision(NPC.position, NPC.width, NPC.height);
        NPC.noTileCollide = preso;
        NPC.noGravity = true;
        if (preso) NPC.velocity.Y = Math.Min(NPC.velocity.Y, -6f);
        else if (NPC.collideX || NPC.collideY) NPC.velocity.Y = Math.Min(NPC.velocity.Y, -3f);   // esbarrou: contorna por cima
        if (NPC.Center.Y > Teto + 30f) NPC.velocity.Y = Math.Min(NPC.velocity.Y, -5f);
    }
    protected override Color CorDesenho(Color luz) => NPC.GetAlpha(Color.White);   // ele brilha no escuro
    public override float PulsoFundo => Estado == Coroa ? 0.5f : 0f;

    // ---- Proeminências: cada arco guarda de onde sai, o embalo, onde bate no chão e quantos ticks leva até lá
    const int MaxProm = 6, AvisoProm = 26, JorroProm = 30;
    readonly Vector2[] promDe = new Vector2[MaxProm], promVel = new Vector2[MaxProm], promFim = new Vector2[MaxProm];
    readonly int[] promIni = new int[MaxProm], promPassos = new int[MaxProm];
    int promN;
    static readonly int Plasma = ProjChefe.Brilho | ProjChefe.Queima | ProjChefe.Cor(4);   // sem Atravessa: some no chão

    // a mesma conta do tiro com gravidade (0,22 por tick, no máximo 12 de queda): onde e quando ele cruza a altura do chão
    static int Pousar(Vector2 de, Vector2 vel, float chaoY, out Vector2 fim)
    {
        Vector2 pos = de;
        for (int k = 1; k <= 240; k++)
        {
            vel.Y = Math.Min(vel.Y + 0.22f, 12f);
            pos += vel;
            if (vel.Y > 0f && pos.Y >= chaoY) { fim = new Vector2(pos.X, chaoY); return k; }
        }
        fim = pos;
        return 240;
    }

    // ---- Olhar que apaga: o cone de escuridão. Fica estático para as tochas (TochasNoOlhar) saberem onde ele está.
    public const float ComprimentoCone = 1800f;
    public static Vector2 ConeOrigem;
    public static float ConeAng, ConeMeia;
    public static int ConeDono = -1;
    public static uint ConeAte;
    float coneAng, coneLiga;
    public static bool ConeVale => ConeDono >= 0 && ConeDono < Main.maxNPCs && Main.npc[ConeDono].active && Main.GameUpdateCount <= ConeAte;
    public static bool NoCone(Vector2 w)
    {
        Vector2 d = w - ConeOrigem;
        float len = d.Length();
        if (len < 40f || len > ComprimentoCone) return false;
        return Math.Abs(MathHelper.WrapAngle(d.ToRotation() - ConeAng)) < ConeMeia;
    }

    // ---- Totalidade: o anel da coroa respira (começa colado no disco e abre devagar)
    const int EscureceTot = 40, DuraTot = 270;
    float RaioCoroa(int t) => NPC.width * 0.55f + 90f + 160f * (0.5f - 0.5f * (float)Math.Cos(t * 0.035f));

    float AlcanceCalor => 1300f + Fase * 150f;

    // brilho do sol durante a onda de calor: um disco claro em volta do eclipse que mostra até onde o calor chega
    public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (Estado != Calor) return;
        int t = (int)Timer;
        float k = t < 50 ? t / 50f : t > 350 ? Math.Max(0f, 1f - (t - 350) / 10f) : 1f;
        float pulso = 0.85f + 0.15f * (float)Math.Sin(t * 0.2f);
        Vfx.Glow(NPC.Center, new Color(255, 170, 60), AlcanceCalor * 0.5f * k, 0.25f * k * pulso);
        Vfx.Glow(NPC.Center, new Color(255, 230, 150), NPC.width * 1.1f * k, 0.8f * k);
        Vfx.Anel(NPC.Center, new Color(255, 150, 60), AlcanceCalor * k, 0.35f * k);
    }

    static readonly int Labareda = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Queima | ProjChefe.Cor(0);
    static readonly int Sombra = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = NPC.height = (int)(CaixaL1 * 0.55f * Esc);
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath10;
        NPC.value = Item.buyPrice(gold: 25);
    }

    // borrões da folha: fim do F1Flare, um quadro do F3Idle e o fim do F3Devorar
    protected override bool QuadroRuim(int i) => Em(i, F1Flare, 11, 11) || Em(i, F3Idle, 7, 7) || Em(i, F3Devorar, 15, 16);

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : Fase == 2 ? F2Idle : F3Idle;
        return (int)Estado switch
        {
            Flare or Brasas => Fase == 1 ? (F1Flare, 4, false) : Fase == 2 ? (F2Chicote, 4, false) : (F3Devorar, 4, false),
            Olhar_ => Fase == 1 ? (F1Olhar, 5, true) : (idle, 4, true),
            Chicote => (F2Chicote, 3, true),
            Coroa or Devorar => (F3Devorar, 5, true),
            Travessia => (idle, 4, true),
            Calor => (Fase == 1 ? F1Flare : Fase == 2 ? F2Chicote : F3Devorar, 5, true),
            _ => (idle, 6, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(14f);
        if (nova == 3) NPC.defense = DefesaBase - 8;
        for (int i = 0; i < 3; i++) Chamar(ModContent.NPCType<MariposaDeBrasa>(), 5, i);
    }

    protected override void AoTransicionar(int t)
    {
        Corpo();
        EscuridaoSystem.Pedir(1f);
        if (t == 1) Tocar("golpe4", 1.2f, -0.3f);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(12f);
            Anel(NPC.Center, 28, 7f, 28, 192, Labareda, Main.rand.NextFloat(), 1.6f);
        }
        Poeira(DustID.Torch, 2, 7f, 1.8f);
    }

    protected override void AoMorrerAnim(int t)
    {
        Corpo();
        EscuridaoSystem.Pedir(1f - t / (float)DuracaoMorte);
        Poeira(DustID.Torch, 3, 9f, 2f);
        if (t % 16 == 0) { Tocar("dano", 0.8f, t / 110f); Tremor(5f); }
        if (t == DuracaoMorte - 8) { Tremor(20f); Anel(NPC.Center, 36, 11f, 0, 196, Labareda, 0f, 1.8f); }
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        Lighting.AddLight(NPC.Center, 1.2f, 0.5f, 0.2f);
        EscuridaoSystem.Pedir(Estado == Coroa && Timer < EscureceTot + DuraTot ? 1f : 0.45f + 0.18f * Fase);
        if (Estado != Olhar_ && ConeDono == NPC.whoAmI) ConeDono = -1;
        if (Fase >= 2 && t % 60 == 0) Debuff(ModContent.BuffType<SemLuz>(), 120, 900f);
        Corpo();

        // fase 1: como o Olho de Cthulhu, a pupila sempre gira para o jogador
        if (Fase == 1)
        {
            NPC.spriteDirection = -1;
            float alvoRot = (alvo.Center - NPC.Center).ToRotation();
            NPC.rotation = NPC.rotation.AngleLerp(alvoRot, 0.15f);
        }
        else NPC.rotation = NPC.rotation.AngleLerp(0f, 0.2f);

        switch ((int)Estado)
        {
            case Pairar:
            {
                Postar(alvo, Fase == 1 ? 11f : Fase == 2 ? 12f : 14f);
                int espera = Fase == 1 ? 52 : Fase == 2 ? 38 : 28;
                if (Servidor && t > espera / R)
                {
                    NPC.localAI[2] = 0;
                    if (ataquesNoLado >= 2) { ataquesNoLado = 0; Mudar(Travessia); break; }
                    ataquesNoLado++;
                    Mudar(Fase switch
                    {
                        1 => Sortear(Flare, Olhar_, Calor, Brasas, Flare),
                        2 => Sortear(Chicote, Flare, Olhar_, Brasas, Calor, Chicote),
                        _ => Sortear(Coroa, Olhar_, Chicote, Flare, Calor),
                    });
                }
                break;
            }
            case Flare:
            {
                // Proeminências: arcos de plasma saem da borda de cima dele, sobem um pouco e descem até o chão perto do jogador.
                // Cada arco é avisado por uma trilha de brilho e vira uma fileira contínua de plasma; onde bate, o chão estoura.
                NPC.velocity *= 0.9f;
                int n = Fase == 1 ? 3 : Fase == 2 ? 4 : 5;
                int espaco = Fase == 3 ? 18 : 24;
                if (t == 1) promN = 0;
                if (t >= 8 && (t - 8) % espaco == 0 && (t - 8) / espaco < n && promN < MaxProm)
                {
                    int i = promN++;
                    float lado = LadoAtual(alvo);
                    float desvio = i == 0 ? 0f : (i % 2 == 1 ? -1f : 1f) * (110f + 80f * ((i + 1) / 2));
                    float x = alvo.Center.X + alvo.velocity.X * 26f + desvio;
                    float chao = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 60f), 40);
                    promDe[i] = NPC.Center + new Vector2(-lado * 0.8f, -1f).SafeNormalize(-Vector2.UnitY) * NPC.width * 0.45f;
                    promVel[i] = Arco(promDe[i], new Vector2(x, chao), 66f);
                    promPassos[i] = Pousar(promDe[i], promVel[i], chao, out promFim[i]);
                    promIni[i] = t;
                    Tocar("golpe2", 0.7f, 0.3f);
                }
                for (int i = 0; i < promN; i++)
                {
                    int k = t - promIni[i] - AvisoProm;
                    if (k == 0)
                    {
                        Tocar("golpe1", 1f, 0.1f * i);
                        Tremor(4f);
                        Coluna(promFim[i].X, promFim[i].Y, 230f, promPassos[i], 4, 34);
                    }
                    if (k >= 0 && k < JorroProm && k % 2 == 0)
                        Atirar(promDe[i], promVel[i], 30, 192 + (k / 2 + i) % 8, Plasma, 1.5f);
                }
                if (promN >= n && t > promIni[promN - 1] + AvisoProm + JorroProm + 30) Mudar(Pairar);
                if (t > 400) Mudar(Pairar);
                break;
            }
            case Olhar_:
            {
                // Olhar que apaga: um cone de escuridão sai do olho e persegue o jogador devagar. Dentro dele as tochas viram
                // brasa e quase não iluminam, quem está dentro fica sem luz, e brasas acendem no ar e disparam no jogador.
                Postar(alvo, 3.5f);
                int dur = Fase == 1 ? 210 : 250;
                float alvoAng = (alvo.Center - Olho).ToRotation();
                if (t <= 1) { coneAng = alvoAng + LadoAtual(alvo) * 0.7f; Tocar("golpe2", 1f, -0.3f); }
                else coneAng = coneAng.AngleTowards(alvoAng, (Fase == 3 ? 0.016f : 0.011f) * R);
                coneLiga = Math.Min(1f, t / 24f) * MathHelper.Clamp((dur - t) / 20f, 0f, 1f);
                ConeOrigem = Olho;
                ConeAng = coneAng;
                ConeMeia = 0.2f + 0.03f * Fase;
                if (t > 24 && t < dur)
                {
                    ConeDono = NPC.whoAmI;
                    ConeAte = Main.GameUpdateCount + 2;
                    if (!Main.dedServ)
                    {
                        Player lp = Main.LocalPlayer;
                        if (lp.active && !lp.dead && NoCone(lp.Center))
                        {
                            lp.AddBuff(ModContent.BuffType<SemLuz>(), 20);
                            lp.AddBuff(BuffID.Darkness, 20);
                        }
                        if (t % 10 == 0) FumacaDasTochas();
                    }
                    if (t % (Fase == 3 ? 5 : 7) == 0)
                    {
                        // as brasas acendem dentro do cone; perto do jogador quando ele está dentro
                        float dist = NoCone(alvo.Center) ? Vector2.Distance(Olho, alvo.Center) + Main.rand.NextFloat(-260f, 200f) : Main.rand.NextFloat(260f, ComprimentoCone * 0.8f);
                        float a = coneAng + Main.rand.NextFloat(-ConeMeia, ConeMeia) * 0.85f;
                        Atirar(Olho + a.ToRotationVector2() * dist, a.ToRotationVector2() * 0.6f, 28, 196 + t % 4, Labareda | ProjChefe.Para, 1.2f);
                    }
                }
                if (t > dur + 20) Mudar(Pairar);
                break;
            }
            case Brasas:
            {
                // brasas escuras param no ar e depois disparam no jogador; mariposas de brasa saem da coroa
                Postar(alvo, 5f);
                if (t == 12 || t == 40 || (Fase >= 2 && t == 68))
                {
                    Tocar("golpe3", 0.9f, 0.3f);
                    Anel(NPC.Center, Fase == 1 ? 10 : 14, 9f, 28, 259 + t % 2, Sombra | ProjChefe.Para | ProjChefe.Gira, Main.rand.NextFloat(), 1.5f);
                }
                if (t == 30) Chamar(ModContent.NPCType<MariposaDeBrasa>(), Fase + 2, Main.rand.Next(6));
                if (t > (Fase == 1 ? 80 : 108)) Mudar(Pairar);
                break;
            }
            case Travessia:
            {
                // atravessa para o outro lado por cima do jogador, num arco alto, largando brasas que caem em chuva
                const int Dura = 84;
                if (t == 1) { Aux = LadoAtual(alvo); NPC.netUpdate = true; Tocar("golpe2", 0.9f, -0.2f); }
                float u = Math.Min(1f, t / (float)Dura);
                Vector2 a = Posto(alvo, Aux), b = Posto(alvo, -Aux);
                Vector2 meio = NoCeu(new Vector2(alvo.Center.X, Math.Min(a.Y, b.Y) - 300f));
                // curva de Bézier entre os dois postos, com o meio bem acima do jogador
                Vector2 quer = Vector2.Lerp(Vector2.Lerp(a, meio, u), Vector2.Lerp(meio, b, u), u);
                Voar(quer, 24f * R, 0.2f);
                if (Fase > 1) Olhar(alvo.Center);
                if (t > 10 && t < Dura - 6 && t % (Fase == 1 ? 7 : 5) == 0)
                    Atirar(NPC.Center + new Vector2(Main.rand.NextFloat(-NPC.width * 0.3f, NPC.width * 0.3f), NPC.height * 0.3f),
                        new Vector2(Main.rand.NextFloat(-1.5f, 1.5f), 3f), 28, 192 + t % 8, Labareda | ProjChefe.Gravidade, 1.4f);
                if (Fase >= 2 && t == Dura / 2)
                {
                    Tocar("golpe1", 1f, 0.2f);
                    Leque(Olho, alvo.Center, Fase == 2 ? 5 : 7, 0.8f, 8f * R, 28, 265, Sombra | ProjChefe.Gira, 1.4f);
                }
                if (t > Dura + 12) Mudar(Pairar);
                break;
            }
            case Calor:
            {
                // onda de calor (como o sol do Grandparent, em 2D): o eclipse vira um sol e o calor queima mais quanto mais
                // perto o jogador estiver. Blocos entre os dois fazem sombra e protegem.
                NPC.velocity *= 0.93f;
                const int Carga = 50, Dur = 300;
                if (t == 1) { Tocar("golpe4", 1.2f, -0.5f); Tremor(8f); }
                if (t < Carga)
                {
                    Vfx.Carga(NPC.Center, new Color(255, 200, 90), 300f + t * 6f, 4);
                    EscuridaoSystem.Pedir(0.2f);
                }
                else if (t < Carga + Dur)
                {
                    float raio = AlcanceCalor;
                    if (t % 20 == 0 && !Main.dedServ)
                    {
                        Vfx.Choque(NPC.Center, new Color(255, 170, 70), raio * 2f, 40, 1);
                        Tocar("golpe1", 0.4f, -0.6f);
                    }
                    if (!Main.dedServ && t % 2 == 0)
                    {
                        Vector2 o = Main.rand.NextVector2CircularEdge(1f, 1f);
                        Vfx.Soltar(Vfx.PChama, NPC.Center + o * NPC.width * 0.45f, o * 6f, new Color(255, 190, 80), 60f, 30);
                    }
                    EscuridaoSystem.Pedir(0.1f);
                    for (int i = 0; i < Main.maxPlayers; i++)
                    {
                        Player p = Main.player[i];
                        if (!p.active || p.dead) continue;
                        float d = p.Distance(NPC.Center);
                        if (d > raio) continue;
                        bool sombra = !Collision.CanHitLine(NPC.Center, 1, 1, p.position, p.width, p.height);
                        float forca = (1f - d / raio) * (sombra ? 0.15f : 1f);
                        var c = p.GetModPlayer<CalorPlayer>();
                        c.Calor = Math.Max(c.Calor, forca);
                        if (forca > 0.45f) p.AddBuff(BuffID.OnFire3, 60);
                    }
                    if (t % 45 == 0) Anel(NPC.Center, 10 + Fase * 2, 5f * R, 26, 192, Labareda, Main.rand.NextFloat(), 1.3f);
                }
                if (t > Carga + Dur + 10) Mudar(Pairar);
                break;
            }
            case Chicote:
            {
                // os tentáculos chicoteiam de longe: cada chicotada solta uma fileira de labaredas que varre em arco,
                // alternando de cima para baixo e de baixo para cima
                Postar(alvo, 6f);
                int golpes = Fase == 2 ? 4 : 6;
                if (t >= 16 && (t - 16) % 20 == 0 && (t - 16) / 20 < golpes)
                {
                    int k = (t - 16) / 20;
                    Tocar("golpe1", 1f, 0.3f - k * 0.05f);
                    float ang = (alvo.Center + alvo.velocity * 10f - Olho).ToRotation();
                    int lado = k % 2 == 0 ? 1 : -1;
                    for (int i = 0; i < 9; i++)
                    {
                        float a = ang + lado * (-0.5f + i * 0.125f);
                        Atirar(Olho, a.ToRotationVector2() * (7f + i * 0.45f) * R, 28, 193 + (k + i) % 8, Labareda, 1.35f);
                    }
                }
                if (t > 26 + golpes * 20) Mudar(Pairar);
                break;
            }
            case Coroa:
            {
                // Totalidade: tudo fica preto e só o anel da coroa ilumina. O calor sobe enquanto dura (blocos entre ele e o
                // jogador fazem sombra), a coroa respira e queima quem encosta nela, e solta línguas de fogo. No fim estoura e empurra.
                NPC.velocity *= 0.9f;
                if (t == 1) { Tocar("golpe4", 1.3f, -0.5f); Tremor(10f); }
                float raio = RaioCoroa(t);
                if (t < EscureceTot + DuraTot)
                    for (int k = 0; k < 12; k++)
                        Lighting.AddLight(NPC.Center + (MathHelper.TwoPi * k / 12f + t * 0.01f).ToRotationVector2() * raio, 1.3f, 0.6f, 0.2f);
                if (t >= EscureceTot && t < EscureceTot + DuraTot)
                {
                    float sobe = (t - EscureceTot) / (float)DuraTot;
                    float alcance = AlcanceCalor;
                    for (int i = 0; i < Main.maxPlayers; i++)
                    {
                        Player p = Main.player[i];
                        if (!p.active || p.dead) continue;
                        float d = p.Distance(NPC.Center);
                        if (d > alcance) continue;
                        bool sombra = !Collision.CanHitLine(NPC.Center, 1, 1, p.position, p.width, p.height);
                        float forca = (0.12f + 0.7f * sobe) * (sombra ? 0.12f : 1f);
                        var c = p.GetModPlayer<CalorPlayer>();
                        c.Calor = Math.Max(c.Calor, forca);
                        if (forca > 0.5f) p.AddBuff(BuffID.OnFire3, 60);
                    }
                    if (!Main.dedServ)
                    {
                        Player lp = Main.LocalPlayer;
                        if (lp.active && !lp.dead && !lp.immune && Math.Abs(lp.Distance(NPC.Center) - raio) < 34f)
                        {
                            lp.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), Math.Max(60, (int)(NPC.damage * 0.7f)), lp.Center.X < NPC.Center.X ? -1 : 1);
                            lp.AddBuff(BuffID.OnFire3, 180);
                        }
                    }
                    if (t % 30 == 0)
                    {
                        // línguas de fogo saem do anel
                        Tocar("golpe1", 0.8f, -0.2f);
                        float b0 = Main.rand.NextFloat(MathHelper.TwoPi);
                        int n = Escala.Modo >= 1 ? 7 : 5;
                        for (int i = 0; i < n; i++)
                        {
                            Vector2 o = (b0 + MathHelper.TwoPi * i / n).ToRotationVector2();
                            Atirar(NPC.Center + o * raio, o * 5f * R, 28, 192 + i % 8, Labareda | ProjChefe.Acelera, 1.4f);
                        }
                    }
                    if (t % 50 == 25) Leque(Olho, alvo.Center, 3, 0.3f, 8f * R, 28, 194, Labareda, 1.4f);
                }
                if (t == EscureceTot + DuraTot)
                {
                    // a coroa estoura: um anel de fogo e um empurrão para longe
                    Tocar("golpe4", 1.4f, -0.2f);
                    Tremor(20f);
                    Anel(NPC.Center, 30, 9f * R, 32, 192, Labareda, Main.rand.NextFloat(), 1.7f);
                    if (!Main.dedServ)
                    {
                        Vfx.Choque(NPC.Center, new Color(255, 170, 70), AlcanceCalor * 1.4f, 30, 1);
                        Player lp = Main.LocalPlayer;
                        float d = lp.Distance(NPC.Center);
                        if (lp.active && !lp.dead && d < AlcanceCalor)
                            lp.velocity += (lp.Center - NPC.Center).SafeNormalize(-Vector2.UnitY) * (8f + 10f * (1f - d / AlcanceCalor));
                    }
                }
                if (t > EscureceTot + DuraTot + 24) Mudar(Pairar);
                break;
            }
            case Devorar:
            {
                // devora a luz: tudo escurece e é puxado; no fim ele estoura em nova, três ondas com brechas trocadas
                NPC.velocity *= 0.86f;
                if (t == 1) { Tocar("golpe4", 1.3f, -0.5f); Tremor(10f); }
                if (t == 20) Fenda(NPC.Center, 1050f, 170, 0.58f, 4, 1, NPC.whoAmI, 60);
                if (t >= 30 && t < 180 && t % 12 == 0)
                {
                    Vector2 o = Main.rand.NextVector2CircularEdge(1f, 1f);
                    Atirar(NPC.Center + o * 900f, -o * 6f * R, 28, 256 + t % 3, Sombra, 1.5f);
                }
                if (t == 60) Debuff(ModContent.BuffType<SemLuz>(), 240, 1400f);
                if (t == 196 || t == 214 || t == 232)
                {
                    int k = (t - 196) / 18;
                    Tocar("golpe1", 1.2f, -0.3f + k * 0.15f);
                    Tremor(14f);
                    int n = 30;
                    for (int i = 0; i < n; i++)
                    {
                        if ((i + k * 2) % 6 < 2) continue;
                        Atirar(NPC.Center, (MathHelper.TwoPi * i / n).ToRotationVector2() * (8f + k) * R, 32, 192 + i % 8, Labareda, 1.7f);
                    }
                }
                if (t > 262) Mudar(Pairar);
                break;
            }
        }
    }

    // as tochas dentro do cone soltam fumaça, como se tivessem sido sopradas
    void FumacaDasTochas()
    {
        Vector2 eixo = ConeAng.ToRotationVector2(), lado = eixo.RotatedBy(MathHelper.PiOver2);
        float tg = (float)Math.Tan(ConeMeia);
        int achadas = 0;
        for (float d = 60f; d < ComprimentoCone && achadas < 12; d += 16f)
        {
            float w = d * tg;
            for (float o = -w; o <= w; o += 16f)
            {
                Vector2 m = ConeOrigem + eixo * d + lado * o;
                int x = (int)(m.X / 16f), y = (int)(m.Y / 16f);
                if (!WorldGen.InWorld(x, y, 2)) continue;
                Tile tl = Main.tile[x, y];
                if (!tl.HasTile || tl.TileType != TileID.Torches || tl.TileFrameX >= 66) continue;
                Dust.NewDustPerfect(new Vector2(x * 16 + 8, y * 16 + 2), DustID.Smoke, new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), -1.2f), 120, default, 1.2f);
                if (Main.rand.NextBool(3)) Dust.NewDustPerfect(new Vector2(x * 16 + 8, y * 16 + 4), DustID.Torch, new Vector2(0f, -0.6f), 0, default, 0.7f).noGravity = true;
                achadas++;
            }
        }
    }

    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        int t = (int)Timer;
        // Proeminências: a trilha do arco brilha cada vez mais forte antes do plasma sair
        if (Estado == Flare)
            for (int i = 0; i < promN; i++)
            {
                int k = t - promIni[i];
                if (k < 0 || k >= AvisoProm + 8) continue;
                float f = Math.Min(1f, k / (float)AvisoProm);
                Vector2 pos = promDe[i], vel = promVel[i];
                for (int s = 1; s <= promPassos[i]; s++)
                {
                    vel.Y = Math.Min(vel.Y + 0.22f, 12f);
                    pos += vel;
                    if (s % 4 == 0) Vfx.Glow(pos, CorTema, 14f + 12f * f, 0.2f + 0.5f * f);
                }
                Vfx.Glow(promFim[i], new Color(255, 200, 90), 50f * f, 0.6f * f);
            }
        // Olhar que apaga: o cone escuro, com as bordas em brasa
        if (Estado == Olhar_ && coneLiga > 0f)
        {
            Vector2 eixo = coneAng.ToRotationVector2(), lado = eixo.RotatedBy(MathHelper.PiOver2);
            float tg = (float)Math.Tan(ConeMeia);
            float ini = NPC.width * 0.35f;
            for (float d = ini; d < ComprimentoCone; d += 22f)
            {
                float w = d * tg;
                Vector2 c = ConeOrigem + eixo * (d + 11f);
                ArteChefe.Linha(c - lado * w, c + lado * w, Color.Black * (0.45f * coneLiga * Math.Min(1f, (d - ini) / 220f + 0.2f)), 22f);
            }
            Vector2 a0 = ConeOrigem + eixo * ini;
            Color brasa = new Color(255, 80, 30) * (0.5f * coneLiga);
            ArteChefe.Linha(a0, ConeOrigem + (coneAng - ConeMeia).ToRotationVector2() * ComprimentoCone, brasa, 2f);
            ArteChefe.Linha(a0, ConeOrigem + (coneAng + ConeMeia).ToRotationVector2() * ComprimentoCone, brasa, 2f);
        }
        // Totalidade: o anel da coroa, a única luz
        if (Estado == Coroa && t < EscureceTot + DuraTot + 10)
        {
            float raio = RaioCoroa(t);
            float k = Math.Min(1f, t / 30f) * MathHelper.Clamp((EscureceTot + DuraTot + 10 - t) / 10f, 0f, 1f);
            float pulso = 0.85f + 0.15f * (float)Math.Sin(t * 0.25f);
            Vfx.Glow(NPC.Center, new Color(255, 200, 120), raio * 1.3f, 0.3f * k);
            Vfx.Anel(NPC.Center, new Color(255, 170, 70), raio, 1f * k * pulso);
            Vfx.Anel(NPC.Center, new Color(255, 240, 200), raio * 0.96f, 0.6f * k);
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaEclipse>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Eclipse(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(EclipseVivo));
}

// Mariposa de brasa: voa em zigue-zague até o jogador e estoura em labaredas.
public class MariposaDeBrasa : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/EclipseVivo/EclipseVivoLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<EclipseVivo>();
    protected override int Poeira => DustID.Torch;
    protected override float EscalaArte => Porte.Lacaio(EclipseVivo.Esc);

    public override void SetDefaults()
    {
        NPC.width = 48; NPC.height = 44;
        NPC.lifeMax = 1500; NPC.damage = 72; NPC.defense = 18;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.4f;
        NPC.HitSound = SoundID.NPCHit1; NPC.DeathSound = SoundID.NPCDeath4;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        Vector2 d = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
        Vector2 quer = d.RotatedBy(Math.Sin(NPC.ai[2] * 0.12f + NPC.ai[1]) * 0.9f) * 8.5f * Escala.Ritmo;
        NPC.velocity = Vector2.Lerp(NPC.velocity, quer, 0.08f);
        NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
        Lighting.AddLight(NPC.Center, 0.9f, 0.4f, 0.1f);
        if (Main.netMode != NetmodeID.MultiplayerClient && (NPC.Distance(p.Center) < 46f || NPC.ai[2] > 420))
            NPC.StrikeInstantKill();
    }

    public override void OnKill()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        var src = NPC.GetSource_FromAI();
        Projectile.NewProjectile(src, NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjExplosao>(), Escala.Proj(34), 0f, Main.myPlayer, 80f);
        for (int i = 0; i < 6; i++)
            Projectile.NewProjectile(src, NPC.Center, (MathHelper.TwoPi * i / 6f).ToRotationVector2() * 6f, ModContent.ProjectileType<ProjChefe>(),
                Escala.Proj(26), 0f, Main.myPlayer, 192 + i, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Queima | ProjChefe.Cor(0), 1.2f);
    }
}

// Olhar que apaga: a luz das tochas dentro do cone do Eclipse cai para uma brasa vermelha fraca
public class TochasNoOlhar : GlobalTile
{
    public override void ModifyLight(int i, int j, int type, ref float r, ref float g, ref float b)
    {
        if (!EclipseVivo.ConeVale || !EclipseVivo.NoCone(new Vector2(i * 16 + 8, j * 16 + 8))) return;
        float m = Math.Max(r, Math.Max(g, b));
        r = m * 0.22f;
        g = m * 0.05f;
        b = 0f;
    }
}

// calor do Eclipse: quanto mais perto, mais vida perde por segundo (até 60 por segundo, mais nos modos difíceis)
public class CalorPlayer : ModPlayer
{
    public float Calor;
    public override void ResetEffects() => Calor = 0f;
    public override void UpdateBadLifeRegen()
    {
        if (Calor <= 0f) return;
        if (Player.lifeRegen > 0) Player.lifeRegen = 0;
        Player.lifeRegenTime = 0;
        Player.lifeRegen -= (int)(120 * Calor * Escala.Dano);
    }
    public override void PostUpdate()
    {
        if (Calor > 0.05f && !Main.dedServ && Player.whoAmI == Main.myPlayer && Main.rand.NextFloat() < Calor)
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.Torch, 0f, -2f, 0, default, 1.4f).noGravity = true;
    }
}
