using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaEstrelaDevoradora;

namespace Ruptura.Content.NPCs.Chefes.EstrelaDevoradora;

// A Estrela Devoradora (chefe 26): no espaço, depois do Cultista. Uma estrela caída que criou boca. Ela dobra o céu
// em poços de gravidade e engole os tiros do jogador: o que ela engole volta como uma única bola enorme.
// Fase 1: engole e devolve, chuva de estrelas. Fase 2: os poços de gravidade. Fase 3: entra em erupção, vermelha, cuspindo
// plasma que fica queimando no chão, e investe como cometa. Fase 4: o miolo vira um buraco negro que puxa tudo e estoura
// em supernova.
// Ela se mexe como o Olho de Cthulhu: paira com inércia acima do jogador, investe, e o corpo inteiro gira para a
// boca ficar sempre apontada para ele (o desenho nunca espelha). Parada, ela abre e fecha a boca (folha "Boca").
[AutoloadBossHead]
public class EstrelaDevoradora : ChefeV5
{
    const int Pairar = 0, Engolir = 1, Poco = 2, Chuva = 3, Cometa = 4, Erupcao = 5, Devorar = 6, Fragmentos = 7;
    public const float Esc = Porte.Estrela;
    // o corpo encolheu pela metade; tiros e fragmentos ficaram do tamanho que já tinham
    public const float EscDosTiros = 6.5f;
    // direção da boca no desenho (virado para a direita), em radianos
    const float AnguloBoca = 0.18f;
    public const int BocaQuadros = 9;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaEstrelaDevoradora.Colunas;
    protected override int TotalFases => 4;
    protected override float[] Limiares => new[] { 0.75f, 0.5f, 0.25f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : deFase == 2 ? Trans23 : Trans34;
    protected override Anim AnimMorte => Morte;
    protected override Anim IdleDaFase(int f) => f == 1 ? F1Idle : f == 2 ? F2Idle : f == 3 ? F3Idle : F4Idle;
    protected override int VidaBase => 160000;
    protected override int DanoBase => 115;
    protected override int DefesaBase => 48;
    protected override string NomeTrilha => "chefe26_estrela";
    protected override int MusicaReserva => MusicID.Boss5;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/EstrelaDevoradora/EstrelaDevoradora_Fundo";
    public override Color CorTema => Fase == 3 ? new Color(255, 100, 60) : Fase >= 4 ? new Color(190, 130, 255) : new Color(255, 225, 150);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraCeleste>();
    protected override int PoeiraTema => Fase == 3 ? DustID.Torch : DustID.GoldFlame;
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => Math.Min(2.1f, Porte.Tiro(EscDosTiros));
    protected override float NucleoContato => 0.5f;
    protected override float Folga => NPC.height * 0.5f + 190f;

    // ---- a folha da boca: 9 quadros por fase (aberta, fechando, fechada, abrindo), no mesmo recorte da folha principal
    bool naBoca;
    protected override Texture2D FolhaTex => naBoca
        ? ModContent.Request<Texture2D>("Ruptura/Content/NPCs/Chefes/EstrelaDevoradora/EstrelaDevoradoraBoca", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value
        : base.FolhaTex;

    // quadro da boca (0 aberta ... 4 fechada ... 8 aberta) conforme o que ela está fazendo; -1: usa a folha principal
    int QuadroDaBoca()
    {
        int t = (int)Timer;
        if (Estado == Pairar)
        {
            // mastiga devagar: um ciclo de abrir e fechar e uma pausa de boca aberta
            int c = (int)(Main.GameUpdateCount % 84);
            return c < 54 ? c / 6 : -1;
        }
        if (Estado == Cometa)
        {
            int ciclo = Fase >= 3 ? 44 : 52;
            int tt = t % ciclo;
            if (tt < 20) return Math.Min(4, tt / 4);        // fecha a boca enquanto toma distância
            if (tt < 26) return 4 + (tt - 20) * 4 / 6;       // escancara ao arrancar
            if (tt < ciclo - 8) return 0;                    // boca aberta durante a mordida
            return Math.Min(4, 1 + (tt - (ciclo - 8)) / 2);  // e fecha de estalo no fim
        }
        return -1;
    }

    public override void FindFrame(int frameHeight)
    {
        base.FindFrame(frameHeight);
        int q = Estado == Morrendo || Estado == Transicao || Estado == Apresentacao ? -1 : QuadroDaBoca();
        naBoca = q >= 0;
        if (naBoca)
            NPC.frame = new Rectangle(Math.Clamp(q, 0, BocaQuadros - 1) * QL, (Math.Clamp(Fase, 1, 4) - 1) * QA, QL, QA);
    }

    // ---- o corpo gira inteiro para a boca apontar para o jogador, como a pupila do Olho de Cthulhu
    void Mirar(Vector2 ponto, float passo = 0.16f)
    {
        float quer = (ponto - NPC.Center).ToRotation() - AnguloBoca;
        NPC.rotation = NPC.rotation.AngleTowards(quer, passo);
        NPC.spriteDirection = -1;   // nunca espelha: quem vira é o giro
    }

    static float Eixo(float v, float quer, float acel)
    {
        if (v < quer) { v += acel; if (v < 0f && quer > 0f) v += acel; }
        else if (v > quer) { v -= acel; if (v > 0f && quer < 0f) v -= acel; }
        return v;
    }

    // paira como o Olho: persegue um ponto acima do jogador acelerando eixo por eixo, então passa do ponto, volta e balança
    void PairarComoOlho(Player alvo, float altura, float vel, float largura = 300f, float acel = 0.42f)
    {
        Vector2 quer = alvo.Center + new Vector2((float)Math.Sin(Main.GameUpdateCount * 0.022f) * largura, -altura);
        Vector2 d = quer - NPC.Center;
        float dist = d.Length();
        Vector2 rumo = dist > 1f ? d / dist * Math.Min(vel * R, dist / 7f + 1.5f) : Vector2.Zero;
        // muito longe: não fica para trás
        if (dist > 1100f) rumo *= 1f + (dist - 1100f) / 600f;
        Vector2 v = NPC.velocity;
        v.X = Eixo(v.X, rumo.X, acel * R);
        v.Y = Eixo(v.Y, rumo.Y, acel * R);
        NPC.velocity = v;
    }

    public override void AI()
    {
        NPC.spriteDirection = -1;
        base.AI();
        NPC.spriteDirection = -1;
    }

    protected override void PoseDeApresentacao(Player alvo)
    {
        base.PoseDeApresentacao(alvo);
        Mirar(alvo.Center);
    }
    protected override bool GolpeDeCorpo => NPC.velocity.Length() > 17f;
    protected override float Rastro => Estado == Cometa ? 0.8f : 0f;
    protected override Color CorDesenho(Color luz) => NPC.GetAlpha(Color.White);   // é uma estrela: brilha sozinha
    public override float PulsoFundo => Estado == Devorar ? 0.6f : 0f;

    // a boca, medida na folha com o desenho virado para a direita
    Vector2 Boca => Ponto(44f, 8f);
    protected override Vector2[] PontosDeAtaque => new[] { Boca };

    static readonly int Astro = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5);
    static readonly int Vazio = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(6);
    static readonly int Flama = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Queima;

    int engolidos;

    // ---- Erupção: o plasma cuspido cai e fica queimando no chão. Todos fazem a mesma conta do arco para saber onde ele
    // pousa; o servidor tira o tiro na hora do pouso e a poça de fogo aparece ali.
    struct Poca { public float X, Y; public uint Pousa, Fim; }
    readonly List<Poca> pocas = new();
    const float LarguraPoca = 76f;
    const int VidaPoca = 300;

    static bool Pisavel(Vector2 w)
    {
        int x = (int)(w.X / 16f), y = (int)(w.Y / 16f);
        if (!WorldGen.InWorld(x, y, 5)) return false;
        Tile tl = Main.tile[x, y];
        return tl.HasTile && (Main.tileSolid[tl.TileType] || Main.tileSolidTop[tl.TileType]);
    }

    // segue a conta do tiro com gravidade (0,22 por tick, no máximo 12 de queda) até encostar num chão ou plataforma
    static int Pousar(Vector2 de, Vector2 vel, out Vector2 fim)
    {
        Vector2 pos = de;
        for (int k = 1; k <= 220; k++)
        {
            vel.Y = Math.Min(vel.Y + 0.22f, 12f);
            pos += vel;
            if (vel.Y > 0f && Pisavel(pos)) { fim = new Vector2(pos.X, (int)(pos.Y / 16f) * 16f); return k; }
        }
        fim = pos;
        return -1;
    }

    void CuidarDasPocas()
    {
        if (pocas.Count == 0) return;
        uint agora = Main.GameUpdateCount;
        for (int i = pocas.Count - 1; i >= 0; i--)
        {
            Poca pc = pocas[i];
            if (agora > pc.Fim) { pocas.RemoveAt(i); continue; }
            if (agora < pc.Pousa) continue;
            Lighting.AddLight(new Vector2(pc.X, pc.Y - 10f), 0.9f, 0.45f, 0.15f);
            if (Main.dedServ) continue;
            if (agora == pc.Pousa)
                for (int d = 0; d < 10; d++)
                    Dust.NewDustPerfect(new Vector2(pc.X + Main.rand.NextFloat(-30f, 30f), pc.Y - 4f), DustID.Torch, new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-6f, -1f)), 0, default, 1.6f).noGravity = true;
            if (Main.rand.NextBool(4)) Vfx.Labareda(new Vector2(pc.X + Main.rand.NextFloat(-LarguraPoca * 0.45f, LarguraPoca * 0.45f), pc.Y - 6f), new Vector2(0f, -1.6f), new Color(255, 140, 50), 34f);
            Player lp = Main.LocalPlayer;
            if (lp.active && !lp.dead && Math.Abs(lp.Center.X - pc.X) < LarguraPoca * 0.5f && Math.Abs(lp.Bottom.Y - pc.Y) < 26f)
            {
                lp.AddBuff(BuffID.OnFire3, 90);
                if (!lp.immune) lp.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), Math.Max(50, (int)(NPC.damage * 0.45f)), lp.Center.X < pc.X ? -1 : 1);
            }
        }
    }

    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        uint agora = Main.GameUpdateCount;
        foreach (var pc in pocas)
        {
            if (agora < pc.Pousa) continue;
            float vida = Math.Min(1f, (agora - pc.Pousa) / 8f) * Math.Min(1f, (pc.Fim - agora) / 40f);
            float meia = LarguraPoca * 0.5f;
            float tremula = 0.85f + 0.15f * (float)Math.Sin(agora * 0.4f + pc.X);
            ArteChefe.Linha(new Vector2(pc.X - meia, pc.Y - 3f), new Vector2(pc.X + meia, pc.Y - 3f), new Color(120, 30, 10) * (0.9f * vida), 7f);
            ArteChefe.Linha(new Vector2(pc.X - meia * 0.85f, pc.Y - 6f), new Vector2(pc.X + meia * 0.85f, pc.Y - 6f), new Color(255, 120, 40) * (0.85f * vida * tremula), 4f);
            ArteChefe.Linha(new Vector2(pc.X - meia * 0.5f, pc.Y - 8f), new Vector2(pc.X + meia * 0.5f, pc.Y - 8f), new Color(255, 230, 150) * (0.8f * vida * tremula), 2f);
            Vfx.Glow(new Vector2(pc.X, pc.Y - 8f), new Color(255, 140, 50), 60f, 0.4f * vida * tremula);
        }
    }

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = NPC.height = (int)(CaixaL1 * 0.5f * Esc);
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.NPCDeath7;
        NPC.value = Item.buyPrice(gold: 40);
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = IdleDaFase(Fase);
        Anim golpe = Fase == 1 ? F1Engolir : Fase == 2 ? F2Poco : Fase == 3 ? F3Erupcao : F4Devorar;
        return (int)Estado switch
        {
            Engolir or Poco or Erupcao or Devorar => (golpe, 5, true),
            Fragmentos or Chuva => (golpe, 6, true),
            Cometa => (idle, 3, true),
            _ => (idle, 6, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(16f);
        if (nova == 3) NPC.defense = DefesaBase - 10;
        if (nova == 4) NPC.defense = DefesaBase + 6;
        pocas.Clear();
    }

    protected override void AoTransicionar(int t)
    {
        Mirar(Alvo.Center, 0.08f);
        if (t == 1) Tocar("golpe3", 1.2f, -0.3f);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(12f);
            Anel(NPC.Center, 26, 7.5f, 34, 200, Astro, Main.rand.NextFloat(), 1.5f);
        }
        Poeira(PoeiraTema, 2, 8f, 1.8f);
    }

    protected override void AoMorrerAnim(int t)
    {
        Poeira(DustID.GoldFlame, 3, 10f, 2f);
        if (t % 14 == 0) { Tocar("dano", 0.8f, t / 110f); Tremor(5f); }
        if (t == DuracaoMorte - 8) { Tremor(22f); Anel(NPC.Center, 40, 12f, 0, 200, Astro, 0f, 1.6f); }
    }

    // some com os tiros do jogador que chegam perto da boca e conta quantos foram
    void Comer(float raio)
    {
        Vector2 boca = Boca;
        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile p = Main.projectile[i];
            if (!p.active || !p.friendly || p.hostile || p.damage <= 0 || p.minion || p.sentry) continue;
            if (p.owner < 0 || p.owner >= Main.maxPlayers) continue;
            if (Main.projPet[p.type] || Main.projHook[p.type] || Main.player[p.owner].heldProj == p.whoAmI) continue;
            if (p.velocity.LengthSquared() < 9f || Vector2.DistanceSquared(p.Center, boca) > raio * raio) continue;
            if (Main.netMode != NetmodeID.SinglePlayer && p.owner != Main.myPlayer) continue;
            if (!Main.dedServ)
            {
                Vfx.Soltar(Vfx.PFaisca, p.Center, (boca - p.Center) * 0.12f, new Color(255, 230, 170), 40f, 10, 0f, 0.9f);
                Vfx.Soltar(Vfx.PGlow, boca, Vector2.Zero, new Color(255, 230, 170), 70f, 8);
            }
            p.Kill();
            if (engolidos < 30) engolidos++;
        }
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        Color luz = CorTema;
        Lighting.AddLight(NPC.Center, luz.R / 200f, luz.G / 200f, luz.B / 200f);
        // a boca acompanha o jogador o tempo todo; só no meio da investida ela aponta para onde vai, como o Olho
        bool arrancada = Estado == Cometa && NPC.velocity.Length() > 14f;
        Mirar(arrancada ? NPC.Center + NPC.velocity : alvo.Center, arrancada ? 0.3f : 0.16f);
        if (Fase >= 4) EscuridaoSystem.Pedir(Estado == Devorar ? 0.9f : 0.35f);
        CuidarDasPocas();

        switch ((int)Estado)
        {
            case Pairar:
            {
                PairarComoOlho(alvo, 300f, Fase >= 3 ? 14f : 11f, 380f);
                int espera = Fase == 1 ? 50 : Fase == 2 ? 42 : Fase == 3 ? 34 : 28;
                if (Servidor && t > espera / R)
                {
                    NPC.localAI[2] = 0;
                    Mudar(Fase switch
                    {
                        1 => Sortear(Engolir, Chuva, Cometa, Engolir, Chuva),
                        2 => Sortear(Poco, Engolir, Chuva, Cometa, Poco),
                        3 => Sortear(Erupcao, Cometa, Poco, Engolir, Chuva, Cometa),
                        _ => Sortear(Devorar, Erupcao, Poco, Cometa, Engolir, Devorar),
                    });
                }
                break;
            }
            case Engolir:
            {
                // abre a boca e puxa: os tiros que chegam perto somem lá dentro. No fim, cospe tudo de volta numa única
                // bola enorme: quanto mais comeu, maior, mais forte e mais rápida.
                NPC.velocity *= 0.9f;
                const int Suga = 150;
                if (t == 1) { engolidos = 0; Tocar("golpe1", 1.1f, -0.2f); }
                if (t == 12) Fenda(NPC.Center, 880f, Suga, 0.34f + 0.04f * Fase, 5, 2, NPC.whoAmI, 40);
                if (t >= 16 && t < 16 + Suga)
                {
                    Comer(NPC.width * 0.5f + 240f);
                    if (!Main.dedServ && t % 2 == 0)
                    {
                        Vector2 o = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(400f, 820f);
                        Vfx.Soltar(Vfx.PFaisca, Boca + o, -o / 18f, new Color(255, 235, 180), 46f, 18, 0f, 1f);
                    }
                }
                if (t > 16 + Suga && t < 24 + Suga) Vfx.Carga(Boca, new Color(255, 230, 170), 120f + engolidos * 8f, 3);
                if (t == 24 + Suga)
                {
                    int n = Math.Min(engolidos, 30);
                    Tocar("golpe2", 1.3f, -0.4f);
                    Tremor(8f + n * 0.4f);
                    if (!Main.dedServ) Vfx.Estouro(Boca, new Color(255, 230, 170), 120f + n * 6f, 16 + n / 2);
                    Vector2 dir = (alvo.Center + alvo.velocity * 12f - Boca).SafeNormalize(Vector2.UnitX);
                    Atirar(Boca, dir * (6.5f + Fase * 0.5f + n * 0.08f) * R, 42 + n * 2, 200 + n % 8, Astro, 1.6f + n * 0.1f);
                }
                if (t > 50 + Suga) Mudar(Pairar);
                break;
            }
            case Poco:
            {
                // poços de gravidade em volta do jogador; os estilhaços que ela solta fazem curva na direção deles
                PairarComoOlho(alvo, 360f, 6f, 300f, 0.25f);
                int n = Fase >= 4 ? 4 : Fase == 3 ? 3 : 2;
                if (t == 1) { Aux = Main.rand.NextFloat(MathHelper.TwoPi); NPC.netUpdate = true; Tocar("golpe3", 1f, -0.4f); }
                if (t == 14)
                    for (int k = 0; k < n; k++)
                        Fenda(alvo.Center + (Aux + MathHelper.TwoPi * k / n).ToRotationVector2() * 430f, 600f, 210, 0.3f, 6, 1, -1, 46);
                if (t >= 44 && t < 214 && t % 20 == 0)
                {
                    Tocar("golpe2", 0.8f, 0.3f);
                    Leque(Boca, alvo.Center, Fase >= 3 ? 5 : 3, 0.7f, 8.5f * R, 40, 203 + t / 20 % 5, Astro | ProjChefe.Onda, 1.3f);
                }
                if (t > 236) Mudar(Pairar);
                break;
            }
            case Chuva:
            {
                // chuva de estrelas em diagonal, em cortinas com brechas
                PairarComoOlho(alvo, 420f, 5f, 520f, 0.22f);
                if (t == 1) { Aux = Main.rand.NextBool() ? 1f : -1f; NPC.netUpdate = true; Tocar("golpe1", 1f, 0.3f); }
                int dur = Fase == 1 ? 150 : 190;
                if (t >= 20 && t < 20 + dur && t % 4 == 0)
                {
                    float lado = Aux;
                    // a cortina anda e deixa uma faixa livre que troca de lugar a cada segundo
                    float brecha = (float)Math.Sin(t / 60 * 2.4f + NPC.whoAmI) * 620f;
                    float x = Main.rand.NextFloat(-1050f, 1050f);
                    if (Math.Abs(x - brecha) > 150f)
                        Atirar(new Vector2(alvo.Center.X + x - lado * 400f, alvo.Center.Y - 780f), new Vector2(lado * 5.5f, 12.5f) * R, 40,
                            200 + Main.rand.Next(8), Astro, 1.3f);
                }
                if (t > 40 + dur) Mudar(Pairar);
                break;
            }
            case Cometa:
            {
                // investe como cometa e larga estrelas paradas no rastro, que depois partem para o jogador
                int ciclo = Fase >= 3 ? 44 : 52;
                int vezes = Fase >= 3 ? 4 : 3;
                int tt = t % ciclo;
                if (tt < 20)
                {
                    Vector2 quer = alvo.Center + (NPC.Center - alvo.Center).SafeNormalize(Vector2.UnitX) * 700f;
                    Voar(quer, 24f, 0.14f);
                    if (tt == 6) Aviso(NPC.Center, 1500f, (alvo.Center - NPC.Center).ToRotation(), Fase == 3 ? 4 : 5);
                }
                else if (tt == 20)
                {
                    NPC.velocity = (alvo.Center + alvo.velocity * 8f - NPC.Center).SafeNormalize(Vector2.UnitX) * 31f * R;
                    Tocar("golpe2", 1.2f, -0.3f);
                    NPC.netUpdate = true;
                }
                else if (tt < ciclo - 6)
                {
                    if (tt % 4 == 0)
                        Atirar(NPC.Center, NPC.velocity.RotatedBy(MathHelper.PiOver2).SafeNormalize(Vector2.UnitY) * (tt % 8 == 0 ? 2.5f : -2.5f), 38,
                            204 + tt % 4, (Fase == 3 ? Flama : Astro) | ProjChefe.Para | ProjChefe.Gira, 1.3f);
                }
                else NPC.velocity *= 0.72f;
                if (t >= ciclo * vezes - 1) Mudar(Pairar);
                break;
            }
            case Erupcao:
            {
                // erupção: o plasma sobe em arco e cai, e onde pousa o chão fica queimando por alguns segundos
                NPC.velocity *= 0.9f;
                if (t == 1) { Tocar("golpe3", 1.3f, -0.2f); Tremor(9f); Aux = Main.rand.NextFloat(MathHelper.TwoPi); NPC.netUpdate = true; }
                if (t >= 16 && t < 150 && t % 6 == 0)
                {
                    // ângulo e força sem sorteio: todos calculam o mesmo arco e o mesmo pouso
                    float ang = -MathHelper.PiOver2 + (float)Math.Sin(t * 0.21f) * 1.25f;
                    Vector2 de = NPC.Center + ang.ToRotationVector2() * NPC.width * 0.4f;
                    Vector2 vel = ang.ToRotationVector2() * (12f + t * 7 % 11 * 0.5f);
                    int passos = Pousar(de, vel, out Vector2 fim);
                    int id = Atirar(de, vel, 40, 192 + t / 6 % 8, ProjChefe.Brilho | ProjChefe.Queima | ProjChefe.Gravidade | ProjChefe.Atravessa, 1.6f);
                    if (passos > 0)
                    {
                        if (id >= 0 && id < Main.maxProjectiles) { Main.projectile[id].timeLeft = passos; Main.projectile[id].netUpdate = true; }
                        if (pocas.Count < 30)
                            pocas.Add(new Poca { X = fim.X, Y = fim.Y, Pousa = Main.GameUpdateCount + (uint)passos, Fim = Main.GameUpdateCount + (uint)(passos + VidaPoca) });
                    }
                }
                if (t >= 40 && t < 150 && t % 30 == 10) Leque(Boca, alvo.Center, 3, 0.4f, 9f * R, 40, 194 + t / 30 % 6, Flama, 1.4f);
                if (Fase >= 4 && t == 30)
                    for (int i = 0; i < 5; i++)
                        Laser(NPC.Center, Aux + MathHelper.TwoPi * i / 5f, 0.011f * R, 40, 6, 110, NPC.whoAmI, 1700f, 44);
                if (t > 176) Mudar(Pairar);
                break;
            }
            case Devorar:
            {
                // o miolo abre num buraco negro: tudo é puxado, esferas de vazio caem para dentro vindo de longe e,
                // quando ele fecha, a estrela estoura em supernova
                NPC.velocity *= 0.86f;
                const int Dura = 250;
                if (t == 1) { Tocar("golpe3", 1.3f, -0.6f); Tremor(12f); Aux = Main.rand.NextFloat(MathHelper.TwoPi); NPC.netUpdate = true; }
                if (t == 20) Fenda(NPC.Center, 1250f, Dura, 0.56f, 6, 1, NPC.whoAmI, 60);
                if (t >= 36 && t < Dura && t % 9 == 0)
                {
                    Vector2 o = (Aux + t * 0.37f).ToRotationVector2();
                    Atirar(NPC.Center + o * 1000f, -o.RotatedBy(0.35f) * 6.5f * R, 40, 336 + t / 9 % 8, Vazio, 1.4f);
                    Atirar(NPC.Center - o * 1000f, o.RotatedBy(0.35f) * 6.5f * R, 40, 336 + (t / 9 + 4) % 8, Vazio, 1.4f);
                }
                if (t == Dura + 16 || t == Dura + 34 || t == Dura + 52)
                {
                    int k = (t - Dura - 16) / 18;
                    Tocar("golpe1", 1.3f, -0.3f + k * 0.15f);
                    Tremor(16f);
                    if (k == 0) Explosao(NPC.Center, NPC.width * 0.5f + 220f, 60);
                    int n = 32;
                    for (int i = 0; i < n; i++)
                    {
                        if ((i + k * 2) % 6 < 2) continue;
                        Atirar(NPC.Center, (MathHelper.TwoPi * i / n).ToRotationVector2() * (8.5f + k) * R, 42, 200 + i % 8, Astro, 1.6f);
                    }
                }
                if (t > Dura + 80) Mudar(Pairar);
                break;
            }
            case Fragmentos:
            {
                // solta fragmentos que orbitam e depois mergulham
                PairarComoOlho(alvo, 320f, 5f, 300f, 0.22f);
                if (t == 16)
                {
                    Tocar("golpe2", 1f, 0.4f);
                    int n = 2 + Fase;
                    for (int i = 0; i < n; i++) Chamar(ModContent.NPCType<FragmentoEstelar>(), 4 + Fase * 2, MathHelper.TwoPi * i / n);
                    Anel(NPC.Center, 12, 6.5f * R, 36, 205, Astro, Main.rand.NextFloat(), 1.3f);
                }
                if (t > 60) Mudar(Pairar);
                break;
            }
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaEstrela>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueV5.Estrela(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(EstrelaDevoradora));
}

// Fragmento estelar: orbita a Estrela por uns segundos, depois mergulha no jogador e estoura.
// ai[1] = ângulo em que nasce na órbita
public class FragmentoEstelar : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/EstrelaDevoradora/EstrelaDevoradoraLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<EstrelaDevoradora>();
    protected override int Poeira => DustID.GoldFlame;
    protected override float EscalaArte => Porte.Lacaio(EstrelaDevoradora.EscDosTiros);

    public override void SetDefaults()
    {
        NPC.width = 46; NPC.height = 46;
        NPC.lifeMax = 2600; NPC.damage = 80; NPC.defense = 24;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.3f;
        NPC.HitSound = SoundID.NPCHit5; NPC.DeathSound = SoundID.NPCDeath7;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC chefe = Main.npc[(int)NPC.ai[0]];
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        Lighting.AddLight(NPC.Center, 0.8f, 0.7f, 0.4f);
        if (NPC.ai[2] < 200f)
        {
            // órbita que vai abrindo
            float ang = NPC.ai[1] + NPC.ai[2] * 0.045f;
            float raio = chefe.width * 0.5f + 90f + NPC.ai[2] * 0.9f;
            Vector2 quer = chefe.Center + ang.ToRotationVector2() * raio;
            NPC.velocity = (quer - NPC.Center) * 0.2f;
            if (NPC.velocity.Length() > 22f) NPC.velocity = NPC.velocity.SafeNormalize(Vector2.Zero) * 22f;
            NPC.rotation += 0.08f;
        }
        else
        {
            if (NPC.ai[2] == 200f) Atacando = true;
            Vector2 d = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
            NPC.velocity = Vector2.Lerp(NPC.velocity, d * 13f * Escala.Ritmo, 0.06f);
            NPC.rotation += 0.2f;
            if (Main.netMode != NetmodeID.MultiplayerClient && (NPC.Distance(p.Center) < 50f || NPC.ai[2] > 460f))
                NPC.StrikeInstantKill();
        }
    }

    public override void OnKill()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        var src = NPC.GetSource_FromAI();
        Projectile.NewProjectile(src, NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjExplosao>(), Escala.Proj(40), 0f, Main.myPlayer, 90f);
        for (int i = 0; i < 6; i++)
            Projectile.NewProjectile(src, NPC.Center, (MathHelper.TwoPi * i / 6f).ToRotationVector2() * 6.5f, ModContent.ProjectileType<ProjChefe>(),
                Escala.Proj(34), 0f, Main.myPlayer, 200 + i, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5), 1.2f);
    }
}
