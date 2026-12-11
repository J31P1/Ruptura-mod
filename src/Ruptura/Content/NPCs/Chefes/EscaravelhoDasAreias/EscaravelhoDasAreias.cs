using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaEscaravelhoDasAreias;

namespace Ruptura.Content.NPCs.Chefes.EscaravelhoDasAreias;

// Escaravelho das Areias Tecidas (chefe 18, depois do Olho, deserto subterrâneo): anda no chão, cava e sai
// por baixo do jogador, estica fios de areia que prendem e põe ovos que viram besouros-bomba.
// Na fase 3 a arena desaba: pedras caem do teto o tempo todo.
// Só areia, nada de laser: os antigos fios brilhantes viraram rajadas de areia. Ele também usa os truques dos bichos do
// deserto: cospe areia em arco como a formiga-leão, nada debaixo da areia e salta como o tubarão de areia e levanta um
// tornado como o elemental de areia. A ninhada e os besouros-bomba voam aos trancos, como morcegos.
// 0.7.3 (golpes só dele): o salto que esmagava virou a Duna, uma onda de areia que corre pelo chão e é preciso pular,
// e o redemoinho virou a Areia Movediça, um funil de formiga-leão que puxa, deixa lento e morde no meio.
[AutoloadBossHead]
public class EscaravelhoDasAreias : ChefeV4
{
    const int Andar = 0, Cavar = 1, Fios = 2, Furia = 3, BolaAreia = 4, Esmagar = 5, Redemoinho = 6, Cuspe = 7, Nadar = 8, Tornado = 9;
    public const float Esc = 1.6f;   // do tamanho do Rei Slime (pedido do jogador)

    // a ninhada: cópias dele do tamanho de um coelho, com os mesmos golpes em miniatura
    protected override float EscalaLacaio => 0.15f;
    protected override int VidaLacaio => 55;
    protected override int DanoLacaio => 11;
    float Porte => Esc * (Lacaio ? EscalaLacaio : 1f);      // tamanho do corpo
    float M => Lacaio ? 0.3f : 1f;                           // força dos efeitos (nuvens, alcance)
    int D(int dano) => Lacaio ? Math.Max(4, dano * 4 / 10) : dano;
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => Lacaio ? 1f : 1.25f;

    void Caixa()
    {
        var (l, a) = Fase == 1 ? (CaixaL1, CaixaA1) : Fase == 2 ? (CaixaL2, CaixaA2) : (CaixaL3, CaixaA3);
        int w = Math.Max(14, (int)(l * 0.72f * Porte)), h = Math.Max(12, (int)(a * 0.72f * Porte));
        if (w == NPC.width && h == NPC.height) return;
        Vector2 pe = NPC.Bottom;
        NPC.width = w; NPC.height = h;
        NPC.Bottom = pe;
    }
    protected override void AoVirarLacaio() => Caixa();

    int Ninhada => ContarLacaios(Type);
    void ChamarNinhada(int n)
    {
        if (!Servidor || Lacaio) return;
        int max = 1 + Fase;
        for (int k = 0; k < n && Ninhada < max; k++)
        {
            Vector2 p = NPC.Bottom + new Vector2(Main.rand.NextFloat(-NPC.width * 0.7f, NPC.width * 0.7f), -24f);
            int id = NPC.NewNPC(NPC.GetSource_FromAI(), (int)p.X, (int)p.Y, Type, 0, 0f, 0f, MarcaLacaio, Fase);
            if (id >= 0 && id < Main.maxNPCs)
            {
                Main.npc[id].velocity = new Vector2(Main.rand.NextFloat(-4f, 4f), -6.5f);
                Main.npc[id].netUpdate = true;
            }
        }
        NuvemDeAreia(NPC.Bottom, 2, 0.8f);
        Tocar("golpe1", 0.7f, 0.5f);
    }

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaEscaravelhoDasAreias.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.7f, 0.35f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 3800;
    protected override int DanoBase => 26;
    protected override int DefesaBase => 14;
    protected override string NomeTrilha => "chefe18_escaravelho";
    protected override int MusicaReserva => MusicID.Boss1;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/EscaravelhoDasAreias/EscaravelhoDasAreias_Fundo";
    public override Color CorTema => new(240, 210, 130);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraVeu>();
    protected override int PoeiraTema => DustID.Sand;
    protected override bool VoaSempre => false;
    protected override float Rastro => Estado == Furia && Math.Abs(NPC.velocity.X) > 8f || Estado == Nadar && NPC.alpha == 0 ? 0.7f : 0f;
    protected override Vector2 Desvio => new(0f, -12f * Porte);
    protected override bool GolpeDeCorpo => Estado == Nadar && NPC.alpha == 0;
    bool Escondido => Estado == Cavar && Timer >= 51 && Timer < 135 || Estado == Nadar && NPC.alpha == 255;

    static readonly int Areia = ProjChefe.Atravessa | ProjChefe.Cor(1);

    // ---- voo de morcego (a ninhada): aos trancos, vai e volta em volta do jogador e quica nas paredes
    // Liga e desliga sozinho pelo relógio do jogo, igual em todas as máquinas.
    bool VooDeMorcego => Lacaio && Estado == Andar && (Main.GameUpdateCount + (uint)NPC.whoAmI * 53u) % 460u < 230u;
    bool voava;

    void Morcego(Player alvo)
    {
        NPC.noGravity = true;
        NPC.noTileCollide = false;
        NPC.alpha = 0;
        NPC.dontTakeDamage = false;
        if (!voava) { NPC.velocity.Y = -5f; voava = true; }
        // quicar nas paredes, no chão e no teto
        if (NPC.collideX) NPC.velocity.X = -NPC.oldVelocity.X * 0.6f;
        if (NPC.collideY) NPC.velocity.Y = -NPC.oldVelocity.Y * 0.6f;
        float g = Main.GameUpdateCount * 0.11f + NPC.whoAmI * 1.7f;
        // mira um ponto que gira em volta do jogador, mais um sacolejo que muda de rumo o tempo todo
        Vector2 quer = alvo.Center + new Vector2((float)Math.Cos(g * 0.4f) * 90f, -60f + (float)Math.Sin(g * 0.7f) * 50f);
        Vector2 d = quer - NPC.Center;
        NPC.velocity.X += Math.Sign(d.X) * 0.16f + (float)Math.Sin(g * 2.3f) * 0.22f;
        NPC.velocity.Y += Math.Sign(d.Y) * 0.1f + (float)Math.Cos(g * 1.9f) * 0.2f;
        NPC.velocity.X = MathHelper.Clamp(NPC.velocity.X, -5.5f, 5.5f) * Escala.Ritmo;
        NPC.velocity.Y = MathHelper.Clamp(NPC.velocity.Y, -3.5f, 3.5f);
        NPC.spriteDirection = NPC.velocity.X > 0f ? -1 : 1;
        NPC.rotation = NPC.velocity.X * 0.05f;
        if (!Main.dedServ && Main.GameUpdateCount % 5 == 0)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Sand, 0f, 1f, 120, default, 0.8f).noGravity = true;
    }

    // um grão de areia levantando (aviso de golpe vindo do chão, no lugar das linhas de aviso)
    void PoeiraDeAviso(Vector2 chao, float largura)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < 3; i++)
            Dust.NewDustDirect(new Vector2(chao.X - largura / 2f, chao.Y - 6f), (int)largura, 8, DustID.Sand, Main.rand.NextFloat(-1f, 1f), Main.rand.NextFloat(-6f, -2f), 0, default, 1.5f);
    }

    // topo do chão perto do jogador (para nadar rente à superfície)
    float ChaoEm(float x, Player alvo)
    {
        if (AcharChao(x, alvo.Bottom.Y - 260f, 70, out float y)) return y;
        return alvo.Bottom.Y;
    }
    float chaoDoMergulho;

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = (int)(CaixaL1 * 0.72f * Esc);
        NPC.height = (int)(CaixaA1 * 0.72f * Esc);
        NPC.HitSound = SoundID.NPCHit38;
        NPC.DeathSound = SoundID.NPCDeath41;
        NPC.value = Item.buyPrice(gold: 5);
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim andar = Fase == 1 ? F1Andar : Fase == 2 ? F2Andar : F3Andar;
        int vel = Math.Max(2, 7 - (int)Math.Abs(NPC.velocity.X));
        Anim golpe = Fase == 1 ? F1Cavar : Fase == 2 ? F2Fios : F3Furia;
        if (VooDeMorcego) return (andar, 2, true);   // patas batendo rápido, como asas
        return (int)Estado switch
        {
            Cuspe => (golpe, 4, true),
            Tornado => (golpe, 4, true),
            Nadar => Timer < 40 ? (F1Cavar, 3, false) : (andar, 2, true),
            Cavar => (F1Cavar, Timer < 51 ? 3 : 5, false),
            Fios => (F2Fios, 4, false),
            Furia => Timer < 68 ? (F3Furia, 4, false) : (F3Andar, 2, true),
            BolaAreia => (Fase == 1 ? F1Cavar : Fase == 2 ? F2Fios : F3Furia, 4, false),
            Esmagar => (Fase == 1 ? F1Cavar : Fase == 2 ? F2Fios : F3Furia, 3, false),
            Redemoinho => (Fase == 1 ? F1Cavar : Fase == 2 ? F2Fios : F3Furia, 4, true),
            _ => (andar, vel, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(10f);
        Tocar("golpe3", 1f, -0.3f);
        Caixa();
        if (nova == 3) NPC.defense = DefesaBase - 6;
        ChamarNinhada(2);
    }

    protected override void AoTransicionar(int t)
    {
        NPC.noTileCollide = false;
        NPC.noGravity = false;
        NPC.alpha = 0;
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.BottomLeft - new Vector2(0, 8), NPC.width, 8, DustID.Sand, Main.rand.NextFloat(-3, 3), -2f);
    }

    protected override void AoMorrerAnim(int t)
    {
        NPC.alpha = 0;
        NPC.noTileCollide = false;
        NPC.noGravity = false;
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Sand, Main.rand.NextFloat(-2, 2), -2f);
    }

    static int Superficie(int x, int yInicio)
    {
        int y = yInicio;
        for (int k = 0; k < 60 && y > 10; k++, y--)
        {
            if (!WorldGen.InWorld(x, y, 5)) break;
            Tile t = Main.tile[x, y];
            Tile acima = Main.tile[x, y - 1];
            if (t.HasTile && Main.tileSolid[t.TileType] && !(acima.HasTile && Main.tileSolid[acima.TileType])) return y;
        }
        return yInicio;
    }

    // nuvem de areia grossa e grande (quando ele mergulha e quando sai do chão)
    void NuvemDeAreia(Vector2 c, int n, float forca)
    {
        if (Lacaio) { n = Math.Max(1, n / 3); forca *= 0.35f; }
        // a nuvem é só visual: vira partículas do sistema de VFX em cada máquina (sem projétil novo)
        if (!Main.dedServ)
            for (int i = 0; i < n; i++)
            {
                Vector2 v = new(Main.rand.NextFloat(-1f, 1f) * 4f * forca, Main.rand.NextFloat(-2.5f, -0.5f) * forca);
                Vector2 p = c + new Vector2(Main.rand.NextFloat(-NPC.width * 0.5f, NPC.width * 0.5f), Main.rand.NextFloat(-20f, 10f));
                float tam = Main.rand.NextFloat(1.6f, 2.6f) * forca;
                Color areia = new Color(215, 185, 125) * 0.8f;
                for (int k = 0; k < 4; k++)
                {
                    Vector2 o = Main.rand.NextVector2Circular(18f, 12f) * tam;
                    Vfx.Soltar(Vfx.PFumacaEscura, p + o, v * Main.rand.NextFloat(0.7f, 1.1f), areia, 38f * tam * Main.rand.NextFloat(0.8f, 1.2f),
                        Main.rand.Next(130, 175), 0.35f * tam, 0.96f, -0.015f, Main.rand.NextFloat(-0.01f, 0.01f));
                }
                Vfx.Soltar(Vfx.PFumacaEscura, p, v, new Color(225, 195, 135) * 0.7f, 60f * tam, Main.rand.Next(150, 180), 0.45f * tam, 0.96f, -0.015f);
            }
        if (!Main.dedServ)
            for (int i = 0; i < 50 * forca; i++)
                Dust.NewDustDirect(c - new Vector2(NPC.width * 0.6f, 20f), (int)(NPC.width * 1.2f), 30, DustID.Sand, Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-7f, -1f), 0, default, Main.rand.NextFloat(1.4f, 2.4f));
    }

    // Duna: onda de areia que corre pelo chão e atravessa a arena (ProjFenda tipo 4)
    void Duna(Vector2 pe, int sentido, float vel, float altura, int dano)
    {
        if (!Servidor) return;
        int dur = (int)Math.Min(480f, (Lacaio ? 420f : 1500f) / Math.Max(1f, vel));
        Projectile.NewProjectile(NPC.GetSource_FromAI(), pe, new Vector2(vel, sentido), ModContent.ProjectileType<ProjFenda>(),
            Escala.Proj(dano), 0f, Main.myPlayer, altura, dur, AjudaV3.Pacote(1, -1, 4 * 2));
    }

    // Areia Movediça: funil de formiga-leão no chão debaixo do jogador (ProjFenda tipo 3)
    void Funil(Player alvo, float raio, int dur, float forca, int dano)
    {
        if (!Servidor) return;
        float y = UtilV2.Chao(new Vector2(alvo.Center.X, alvo.Bottom.Y - 24f), 40);
        Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(alvo.Center.X, y), new Vector2(forca, 0f), ModContent.ProjectileType<ProjFenda>(),
            Escala.Proj(dano), 0f, Main.myPlayer, raio, dur, AjudaV3.Pacote(1, -1, 3 * 2));
    }

    void ChaoNormal()
    {
        NPC.noTileCollide = false;
        NPC.noGravity = false;
        NPC.alpha = 0;
        NPC.dontTakeDamage = false;
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        float ritmo = Escala.Ritmo;
        bool noChao = NPC.velocity.Y == 0f;
        int dir = alvo.Center.X > NPC.Center.X ? 1 : -1;
        Caixa();
        if (Lacaio && NPC.Distance(alvo.Center) > 2200f && Servidor)
        {
            // ficou para trás: cava e volta para perto do chefe
            if (DonoDoLacaio(out NPC dono)) { NPC.Center = dono.Center; NPC.velocity = new Vector2(0f, -5f); NPC.netUpdate = true; }
        }

        // fase 3: a arena desaba
        if (!Lacaio && Fase == 3 && Main.GameUpdateCount % (uint)Math.Max(20, (int)(46 / ritmo)) == 0)
        {
            Tremor(2f);
            for (int i = 0; i < 2; i++)
                Atirar(alvo.Center + new Vector2(Main.rand.NextFloat(-520f, 520f), -560f), new Vector2(Main.rand.NextFloat(-1f, 1f), 3f), 20, 88 + Main.rand.Next(8),
                    ProjChefe.Gravidade | ProjChefe.Atravessa | ProjChefe.Cor(1), 1.2f);
        }

        if (VooDeMorcego)
        {
            Morcego(alvo);
            if (t > 170 + NPC.whoAmI % 5 * 14 && Servidor) { voava = false; Mudar(Andar); }
            return;
        }
        if (voava) { voava = false; NPC.rotation = 0f; }

        switch ((int)Estado)
        {
            case Andar:
            {
                ChaoNormal();
                float vel = (Fase == 1 ? 3.2f : Fase == 2 ? 4.2f : 5.4f) * ritmo * (Lacaio ? 0.85f : 1f);
                NPC.direction = dir;
                NPC.spriteDirection = -dir;
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * vel, 0.08f);
                if (noChao && (NPC.collideX || alvo.Bottom.Y < NPC.Top.Y - 80f))
                    NPC.velocity.Y = (alvo.Bottom.Y < NPC.Top.Y - 80f ? -12f : -8f) * (Lacaio ? 0.6f : 1f);
                // a ninhada sai da areia quando faltam filhotes
                if (!Lacaio && t == 50 && Ninhada < 1 + Fase) ChamarNinhada(1);
                if (t > (Lacaio ? 170 + NPC.whoAmI % 5 * 14 : 110) / ritmo && noChao && Servidor)
                {
                    int[] op = Lacaio
                        ? new[] { Cavar, BolaAreia, Esmagar, Cuspe }
                        : Fase switch
                    {
                        1 => new[] { Cavar, Cavar, BolaAreia, Esmagar, Cuspe, Nadar },
                        2 => new[] { Cavar, Fios, Fios, BolaAreia, Esmagar, Redemoinho, Cuspe, Nadar, Tornado },
                        _ => new[] { Cavar, Fios, Furia, Furia, BolaAreia, Esmagar, Redemoinho, Nadar, Tornado, Cuspe },
                    };
                    Mudar(op[Main.rand.Next(op.Length)]);
                }
                break;
            }
            case Cavar:
            {
                if (t < 51)
                {
                    NPC.velocity.X *= 0.85f;
                    if (!Main.dedServ && Main.rand.NextBool(2))
                        Dust.NewDustDirect(NPC.BottomLeft - new Vector2(0, 6), NPC.width, 6, DustID.Sand, Main.rand.NextFloat(-3, 3), -3f);
                    if (t == 20) Tocar("golpe1");
                    if (t % 12 == 0) NuvemDeAreia(NPC.Bottom, 1, 0.8f);
                    if (t == 48) { NuvemDeAreia(NPC.Bottom, 8, 1.3f); Tremor(6f); }
                }
                else if (t < 111)
                {
                    // escondido: anda por baixo da terra até ficar sob o jogador
                    NPC.alpha = 255;
                    NPC.noTileCollide = true;
                    NPC.noGravity = true;
                    NPC.dontTakeDamage = true;
                    Vector2 quer = new(alvo.Center.X + (Lacaio ? (NPC.whoAmI % 3 - 1) * 70f : 0f), alvo.Bottom.Y + (Lacaio ? 90f : 240f));
                    NPC.velocity = (quer - NPC.Center) * 0.08f;
                    if (!Main.dedServ && t % 3 == 0)
                    {
                        int sx = (int)(NPC.Center.X / 16f);
                        int sy = Superficie(sx, (int)(NPC.Center.Y / 16f));
                        Dust.NewDust(new Vector2(sx * 16 - 8, sy * 16 - 8), 16, 8, DustID.Sand, 0, -2f);
                    }
                }
                else if (t < 135)
                {
                    NPC.velocity *= 0.5f;
                    if (t % 4 == 0) PoeiraDeAviso(new Vector2(NPC.Center.X, alvo.Bottom.Y), Lacaio ? 50f : 160f);
                    if (t == 111 && !Main.dedServ) Terraria.Audio.SoundEngine.PlaySound(SoundID.Item74, alvo.Bottom);
                    if (!Main.dedServ)
                        Dust.NewDust(new Vector2(alvo.Center.X - 40, alvo.Bottom.Y - 4), 80, 8, DustID.Sand, 0, -4f);
                }
                else if (t == 135)
                {
                    NPC.alpha = 0;
                    NPC.dontTakeDamage = false;
                    NPC.velocity = new Vector2(0, Lacaio ? -10f : -17f);
                    Tocar("golpe2");
                    Tremor(10f);
                    NuvemDeAreia(new Vector2(NPC.Center.X, alvo.Bottom.Y), 6, 1.2f);
                    if (Fase >= 2)
                        for (int c = 1; c <= (Lacaio ? 1 : 4); c++)
                            for (int s2 = -1; s2 <= 1; s2 += 2)
                                Coluna(NPC.Center.X + s2 * c * (Lacaio ? 34f : 90f), alvo.Bottom.Y, Lacaio ? 80f : 220f, 6 + c * 5, 1, D(18));
                    int n = Lacaio ? (Fase == 1 ? 3 : 4) : Fase == 1 ? 8 : 12;
                    for (int i = 0; i < n; i++)
                    {
                        float a = -MathHelper.PiOver2 + MathHelper.ToRadians(-70 + 140f * i / (n - 1));
                        Atirar(NPC.Center, a.ToRotationVector2() * (Lacaio ? 5.5f : 8f), 18, 80 + i % 8, ProjChefe.Gravidade | ProjChefe.Atravessa | ProjChefe.Cor(1), 1.1f);
                    }
                }
                else
                {
                    NPC.noGravity = false;
                    if (NPC.velocity.Y > 0f && !Collision.SolidCollision(NPC.position, NPC.width, NPC.height))
                        NPC.noTileCollide = false;
                    if ((noChao && !NPC.noTileCollide) || t > 260) { ChaoNormal(); Mudar(Andar); }
                }
                break;
            }
            case Fios:
            {
                ChaoNormal();
                NPC.velocity.X *= 0.88f;
                // rajadas de areia: três faixas de grãos atravessam a tela na altura do jogador, com vão para passar entre elas
                if (t == 20) { Tocar("golpe3", 0.8f, 0.3f); Aux = alvo.Center.Y; NPC.netUpdate = true; }
                if (t >= 24 && t < 64 && t % 3 == 0)
                {
                    int faixas = Lacaio ? 1 : 3;
                    float lado = alvo.Center.X > NPC.Center.X ? 1f : -1f;
                    for (int i = 0; i < faixas; i++)
                    {
                        float y = (Lacaio ? NPC.Center.Y - 10f : Aux - 130f + i * 130f) + Main.rand.NextFloat(-14f, 14f);
                        float x0 = Lacaio ? NPC.Center.X : alvo.Center.X - lado * 620f;
                        Atirar(new Vector2(x0, y), new Vector2(lado * (Lacaio ? 6f : 11f) * ritmo, Main.rand.NextFloat(-0.4f, 0.4f)), D(14), 80 + Main.rand.Next(8),
                            Areia | ProjChefe.Onda, Lacaio ? 0.8f : 1.05f);
                    }
                    if (!Main.dedServ && !Lacaio && t % 6 == 0)
                        for (int i = 0; i < 3; i++)
                            Vfx.Soltar(Vfx.PFumacaEscura, new Vector2(alvo.Center.X - lado * 600f, Aux - 130f + i * 130f), new Vector2(lado * 9f, 0f),
                                new Color(215, 185, 125) * 0.45f, 70f, 70, 0.4f, 0.99f);
                }
                if (t == 44 && Servidor && !Lacaio)
                {
                    int tipo = ModContent.NPCType<BesouroBomba>();
                    int n = Fase == 3 ? 3 : 2;
                    for (int i = 0; i < n; i++)
                    {
                        int id = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Top.Y, tipo, 0, NPC.whoAmI);
                        if (id < Main.maxNPCs) { Main.npc[id].velocity = new Vector2(Main.rand.NextFloat(-5f, 5f), -6f); Main.npc[id].netUpdate = true; }
                    }
                    Tocar("golpe1", 0.7f, 0.4f);
                }
                if (t > 17 * 4 + 8) Mudar(Andar);
                break;
            }
            case BolaAreia:
            {
                // rola uma bola de areia enorme que quica pelo chão até o jogador (duas na fase 3)
                ChaoNormal();
                NPC.velocity.X *= 0.85f;
                NPC.spriteDirection = -dir;
                if (t == 26 || (Fase == 3 && t == 56))
                {
                    Tocar("golpe2", 0.9f, -0.3f);
                    Tremor(5f);
                    NuvemDeAreia(NPC.Bottom, 2, 0.8f);
                    Atirar(NPC.Center + new Vector2(dir * NPC.width * 0.5f, 0f), new Vector2(dir * (7f + Fase) * ritmo * (Lacaio ? 0.7f : 1f), Lacaio ? -3f : -4f), 26, 88 + Main.rand.Next(4),
                        ProjChefe.Gravidade | ProjChefe.Quica | ProjChefe.Gira | ProjChefe.Atravessa | ProjChefe.Cor(1), Lacaio ? 2f : 3.2f);
                    for (int i = 0; i < (Lacaio ? 1 : 4); i++)
                        Atirar(NPC.Center, new Vector2(dir * Main.rand.NextFloat(2f, 6f), Main.rand.NextFloat(-8f, -4f)), 18, 80 + i, ProjChefe.Gravidade | ProjChefe.Atravessa | ProjChefe.Cor(1), 1.1f);
                }
                if (t > (Fase == 3 ? 86 : 60)) Mudar(Andar);
                break;
            }
            case Esmagar:
            {
                // Duna: finca as patas, levanta a areia e solta uma onda que corre pelo chão e atravessa a arena;
                // é preciso pular por cima. Na fase 3 uma segunda onda vem do outro lado do jogador, ao encontro dele.
                ChaoNormal();
                NPC.velocity.X *= 0.8f;
                NPC.spriteDirection = -dir;
                if (t < 30 && t % 4 == 0)
                {
                    NuvemDeAreia(NPC.Bottom, 1, 0.6f);
                    PoeiraDeAviso(NPC.Bottom + new Vector2(dir * NPC.width * 0.7f, 0f), Lacaio ? 30f : 110f);
                }
                float velOnda = (Fase == 1 ? 7.5f : Fase == 2 ? 9f : 10.5f) * ritmo * (Lacaio ? 0.7f : 1f);
                float altOnda = Lacaio ? 18f : Fase == 1 ? 50f : 58f;
                if (t == 30)
                {
                    Tocar("golpe2", 1f, -0.4f);
                    Tremor(Lacaio ? 1f : 9f);
                    NuvemDeAreia(NPC.Bottom, 4, 1f);
                    Duna(NPC.Bottom + new Vector2(dir * NPC.width * 0.45f, 0f), dir, velOnda, altOnda, D(22));
                }
                if (!Lacaio && Fase == 3 && t == 62)
                {
                    float x = alvo.Center.X + dir * 760f;
                    int tx = (int)(x / 16f), ty = (int)((alvo.Bottom.Y - 48f) / 16f);
                    bool livre = WorldGen.InWorld(tx, ty, 10) && !(Main.tile[tx, ty].HasTile && Main.tileSolid[Main.tile[tx, ty].TileType]);
                    if (livre)
                    {
                        Tocar("golpe2", 0.8f, -0.1f);
                        Duna(new Vector2(x, UtilV2.Chao(new Vector2(x, alvo.Bottom.Y - 48f), 40)), -dir, velOnda * 0.9f, altOnda, D(22));
                    }
                }
                if (t > (Fase == 3 && !Lacaio ? 110 : 80)) Mudar(Andar);
                break;
            }
            case Redemoinho:
            {
                // Areia Movediça: gira as patas e abre um funil de formiga-leão no chão debaixo do jogador; a areia puxa
                // para o meio, deixa lento, segura o pulo e as mandíbulas mordem no fundo
                ChaoNormal();
                NPC.velocity.X *= 0.85f;
                NPC.spriteDirection = -dir;
                if (t % 8 == 0) NuvemDeAreia(NPC.Bottom, 1, 0.7f);
                if (t < 24 && t % 3 == 0) PoeiraDeAviso(new Vector2(alvo.Center.X, alvo.Bottom.Y), Lacaio ? 40f : 170f);
                if (t == 24)
                {
                    Tocar("golpe3", 1f, -0.3f);
                    if (Lacaio) Funil(alvo, 80f, 100, 0.12f, D(18));
                    else Funil(alvo, 170f + 20f * Fase, 200 + 20 * Fase, 0.18f + 0.03f * Fase, 20);
                }
                if (t >= 40 && t < 140 && t % (Lacaio ? 28 : 14) == 0)
                    Leque(NPC.Center, alvo.Center, Lacaio ? 2 : 3 + Fase, MathHelper.ToRadians(40), (Lacaio ? 5.5f : 8f) * ritmo, 18, 80 + t % 8, ProjChefe.Atravessa | ProjChefe.Cor(1), 1.2f);
                if (t > 160) Mudar(Andar);
                break;
            }
            case Cuspe:
            {
                // formiga-leão: meio enterrado, cospe bolas de areia em arco que caem onde o jogador está (e onde vai estar)
                ChaoNormal();
                NPC.velocity.X *= 0.8f;
                NPC.spriteDirection = -dir;
                if (t % 6 == 0) NuvemDeAreia(NPC.Bottom, 1, 0.5f);
                int n = Lacaio ? 2 : Fase == 1 ? 5 : 7;
                if (t >= 20 && (t - 20) % 12 == 0 && (t - 20) / 12 < n)
                {
                    int k = (t - 20) / 12;
                    Tocar("golpe2", 0.7f, 0.2f + k * 0.05f);
                    Vector2 boca = NPC.Center + new Vector2(dir * NPC.width * 0.3f, -NPC.height * 0.3f);
                    float tempo = 50f + k % 3 * 8f;
                    Vector2 mira = alvo.Center + alvo.velocity * (tempo * 0.6f) + new Vector2((k % 2 == 0 ? -1 : 1) * k * 30f, 0f);
                    Atirar(boca, Arco(boca, mira, tempo), D(20), 88 + k % 4, Areia | ProjChefe.Gravidade | ProjChefe.Gira, Lacaio ? 1.2f : 1.9f);
                    if (!Main.dedServ)
                        for (int i = 0; i < 8; i++)
                            Dust.NewDustDirect(boca - new Vector2(10f), 20, 20, DustID.Sand, dir * Main.rand.NextFloat(1f, 4f), Main.rand.NextFloat(-6f, -2f), 0, default, 1.4f);
                }
                if (t > 30 + n * 12) Mudar(Andar);
                break;
            }
            case Nadar:
            {
                // tubarão de areia: mergulha e nada rente à superfície (a areia levanta por cima dele), salta por cima
                // do jogador num arco e cai de volta para dentro do chão. Três saltos; o último acaba em pé.
                const int Mergulho = 40, Ciclo = 96, Saltos = 3;
                if (t < Mergulho)
                {
                    ChaoNormal();
                    NPC.velocity.X *= 0.85f;
                    if (t % 8 == 0) NuvemDeAreia(NPC.Bottom, 1, 0.8f);
                    if (t == Mergulho - 2) { NuvemDeAreia(NPC.Bottom, 6, 1.2f); Tremor(5f); Tocar("golpe1"); }
                    break;
                }
                int k = (t - Mergulho) / Ciclo, s = (t - Mergulho) % Ciclo;
                if (s < 46)
                {
                    // escondido: nada até ficar a uns 330 px do jogador, do lado de onde veio
                    NPC.alpha = 255;
                    NPC.noTileCollide = true;
                    NPC.noGravity = true;
                    NPC.dontTakeDamage = true;
                    NPC.rotation = 0f;
                    if (s == 0) { Aux = NPC.Center.X < alvo.Center.X ? -1f : 1f; NPC.netUpdate = true; }
                    float x = alvo.Center.X + Aux * 330f;
                    float chao = ChaoEm(NPC.Center.X, alvo);
                    Vector2 quer = new(x, chao + NPC.height * 0.5f + 24f);
                    NPC.velocity = (quer - NPC.Center) * 0.12f;
                    if (NPC.velocity.Length() > 22f) NPC.velocity = NPC.velocity.SafeNormalize(Vector2.Zero) * 22f;
                    // a barbatana de areia correndo por cima
                    if (!Main.dedServ && t % 2 == 0)
                        Dust.NewDustDirect(new Vector2(NPC.Center.X - 30f, chao - 10f), 60, 8, DustID.Sand, -NPC.velocity.X * 0.3f, -3.5f, 0, default, 1.7f);
                    if (s > 30 && s % 3 == 0) PoeiraDeAviso(new Vector2(NPC.Center.X, chao), 90f);
                }
                else if (s == 46)
                {
                    // o salto: sai do chão em arco por cima do jogador
                    chaoDoMergulho = ChaoEm(NPC.Center.X, alvo);
                    NPC.Bottom = new Vector2(NPC.Center.X, chaoDoMergulho + 10f);
                    NPC.alpha = 0;
                    NPC.dontTakeDamage = false;
                    float dx = alvo.Center.X - NPC.Center.X;
                    NPC.velocity = new Vector2(MathHelper.Clamp(dx / 30f, -15f, 15f) * ritmo, -15.5f);
                    NPC.spriteDirection = dx > 0 ? -1 : 1;
                    Tocar("golpe2", 1f, -0.1f);
                    Tremor(8f);
                    NuvemDeAreia(NPC.Bottom, 5, 1.1f);
                    for (int i = 0; i < 6; i++)
                        Atirar(NPC.Bottom, new Vector2(Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-9f, -5f)), 18, 80 + i, Areia | ProjChefe.Gravidade, 1.1f);
                    NPC.netUpdate = true;
                }
                else
                {
                    // no ar: atravessa os blocos até voltar para dentro da areia
                    NPC.noTileCollide = true;
                    NPC.noGravity = true;
                    NPC.velocity.Y = Math.Min(NPC.velocity.Y + 0.55f, 16f);
                    NPC.rotation = NPC.velocity.ToRotation() + (NPC.spriteDirection == -1 ? 0f : MathHelper.Pi);
                    NPC.rotation = MathHelper.WrapAngle(NPC.rotation) * 0.5f;
                    bool ultimo = k >= Saltos - 1;
                    if (NPC.velocity.Y > 0f && ultimo)
                    {
                        // o último salto pousa de verdade
                        NPC.noTileCollide = false;
                        NPC.noGravity = false;
                        if (noChao || s >= Ciclo - 1 || t > Mergulho + Ciclo * Saltos + 60)
                        {
                            NPC.rotation = 0f;
                            Tremor(10f);
                            NuvemDeAreia(NPC.Bottom, 6, 1.2f);
                            if (!Lacaio) Onda(NPC.Bottom, 6f, 0, 1, 18);
                            ChaoNormal();
                            Mudar(Andar);
                        }
                    }
                    else if (NPC.velocity.Y > 0f && NPC.Center.Y > chaoDoMergulho + 20f)
                    {
                        // mergulhou de volta: espirra areia e some
                        if (NPC.alpha == 0) { NuvemDeAreia(new Vector2(NPC.Center.X, chaoDoMergulho), 4, 1f); Tocar("golpe1", 0.8f, 0.2f); }
                        NPC.alpha = 255;
                        NPC.dontTakeDamage = true;
                        NPC.velocity *= 0.5f;
                    }
                    if (!ultimo && s >= Ciclo - 1) { NPC.alpha = 255; NPC.velocity = Vector2.Zero; }
                }
                break;
            }
            case Tornado:
            {
                // elemental de areia: levanta um tornado ao lado do jogador que anda devagar até ele, girando grãos
                ChaoNormal();
                NPC.velocity.X *= 0.85f;
                NPC.spriteDirection = -dir;
                const int Dura = 200;
                if (t == 1) { Aux = alvo.Center.X - dir * 520f; NPC.localAI[2] = 0; NPC.netUpdate = true; }
                if (t == 18) { Tocar("golpe3", 1f, -0.2f); Tremor(6f); }
                if (t >= 18 && t < 18 + Dura)
                {
                    // o pé do tornado anda até o jogador
                    float passo = Math.Sign(alvo.Center.X - Aux) * Math.Min(Math.Abs(alvo.Center.X - Aux), (Fase >= 3 ? 3.4f : 2.6f) * ritmo);
                    Aux += passo;
                    float chao = ChaoEm(Aux, alvo);
                    float alto = 520f;
                    if (t % 4 == 0)
                    {
                        // dois grãos por andar, girando no sentido contrário um do outro, subindo e saindo pelos lados
                        float h = (t * 23f) % alto;
                        float raio = 30f + h * 0.32f;
                        float ang = t * 0.35f;
                        for (int lado = -1; lado <= 1; lado += 2)
                        {
                            Vector2 p = new(Aux + (float)Math.Cos(ang) * raio * lado, chao - h);
                            Vector2 v = new(-(float)Math.Sin(ang) * lado * 4.5f + passo, -2.2f);
                            Atirar(p, v, 18, 80 + (t / 4 + lado) % 8 & 7, Areia | ProjChefe.Curto, 1.1f);
                        }
                    }
                    if (!Main.dedServ && t % 2 == 0)
                    {
                        float h = Main.rand.NextFloat(alto);
                        float raio = 30f + h * 0.32f;
                        Vfx.Soltar(Vfx.PFumacaEscura, new Vector2(Aux + Main.rand.NextFloat(-raio, raio), chao - h), new Vector2(Main.rand.NextFloat(-3f, 3f), -2f),
                            new Color(215, 185, 125) * 0.55f, 60f + h * 0.15f, 50, 0.3f, 0.96f);
                        Dust.NewDustDirect(new Vector2(Aux - 40f, chao - 10f), 80, 10, DustID.Sand, Main.rand.NextFloat(-4f, 4f), -5f, 0, default, 1.5f);
                    }
                    // ventania: quem está perto do tornado é puxado para ele
                    if (Math.Abs(alvo.Center.X - Aux) < 260f && alvo.Center.Y > chao - alto && alvo.Center.Y < chao + 40f)
                    {
                        alvo.velocity.X += Math.Sign(Aux - alvo.Center.X) * 0.32f;
                        if (Math.Abs(alvo.Center.X - Aux) < 60f && alvo.velocity.Y > -6f) alvo.velocity.Y -= 0.5f;
                    }
                    if (t % 30 == 0) BolaDoTornado(alvo, chao - alto * 0.6f);
                }
                if (t > 30 + Dura) Mudar(Andar);
                break;
            }
            case Furia:
            {
                ChaoNormal();
                if (t < 68)
                {
                    NPC.velocity.X *= 0.85f;
                    if (t == 20) { Tocar("golpe3"); Tremor(14f); }
                }
                else
                {
                    // três investidas pelo chão, com salto no fim de cada uma
                    int k = (t - 68) % 50;
                    if (k == 0)
                    {
                        NPC.direction = dir;
                        NPC.spriteDirection = -dir;
                        NPC.velocity.X = dir * (Lacaio ? 8f : 13f) * ritmo;
                        Tocar("golpe2", 0.8f, 0.2f);
                    }
                    if (k == 36 && noChao) NPC.velocity.Y = Lacaio ? -6f : -9f;
                    if (NPC.collideX && k > 4) NPC.velocity.X *= -0.3f;
                    if (!Main.dedServ && Main.rand.NextBool(2))
                        Dust.NewDustDirect(NPC.BottomLeft - new Vector2(0, 6), NPC.width, 6, DustID.Sand, -NPC.velocity.X * 0.2f, -1f);
                    if (k % 10 == 5) NuvemDeAreia(NPC.Bottom, 1, 0.7f);
                    if (t > 68 + 50 * 3) Mudar(Andar);
                }
                break;
            }
        }
    }

    // o tornado solta uma bola de areia de cima de vez em quando
    void BolaDoTornado(Player alvo, float y)
    {
        Vector2 de = new(Aux, y);
        Atirar(de, Arco(de, alvo.Center, 44f), 20, 88 + Main.rand.Next(4), Areia | ProjChefe.Gravidade | ProjChefe.Gira, 1.6f);
    }

    public override bool? CanFallThroughPlatforms() => Alvo.Bottom.Y > NPC.Bottom.Y + 20f;

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (Escondido) return false;
        return base.PreDraw(spriteBatch, screenPos, drawColor);
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaEscaravelho>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Escaravelho()) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => NPC.SetEventFlagCleared(ref RupturaWorldSystem.DownedEscaravelho, -1);
}

// Ovo (ai[1] = 0) que choca em besouro-bomba (ai[1] = 1): corre até o jogador e explode.
public class BesouroBomba : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/EscaravelhoDasAreias/EscaravelhoDasAreiasLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<EscaravelhoDasAreias>();
    protected override int Poeira => DustID.Sand;

    public override void SetDefaults()
    {
        NPC.width = 30; NPC.height = 24;
        NPC.lifeMax = 70; NPC.damage = 16; NPC.defense = 4;
        NPC.knockBackResist = 0.6f;
        NPC.HitSound = SoundID.NPCHit31; NPC.DeathSound = SoundID.NPCDeath34;
        NPC.aiStyle = -1;
    }

    void Explodir()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient)
            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjExplosao>(), Escala.Proj(24), 4f, Main.myPlayer, 70f);
        NPC.life = 0;
        NPC.HitEffect();
        NPC.active = false;
        NPC.netUpdate = true;
    }

    public override void AI()
    {
        NPC.ai[2]++;
        if (NPC.ai[1] == 0f)
        {
            NPC.velocity.X *= NPC.velocity.Y == 0f ? 0.85f : 0.99f;
            NPC.damage = 0;
            if (NPC.ai[2] > 110 && Main.netMode != NetmodeID.MultiplayerClient) { NPC.ai[1] = 1f; NPC.ai[2] = 0; NPC.netUpdate = true; }
            return;
        }
        NPC.damage = 16;
        NPC.TargetClosest();
        Player p = Main.player[NPC.target];
        float dir = p.Center.X > NPC.Center.X ? 1 : -1;
        // jogador no alto ou parede na frente: abre as asas e voa aos trancos, como morcego, até chegar perto
        if (NPC.ai[3] == 0 && (p.Bottom.Y < NPC.Top.Y - 70f || NPC.collideX)) NPC.localAI[0] = 150f;
        if (NPC.localAI[0] > 0f && NPC.ai[3] == 0)
        {
            NPC.localAI[0]--;
            NPC.noGravity = true;
            if (NPC.collideX) NPC.velocity.X = -NPC.oldVelocity.X * 0.6f;
            if (NPC.collideY) NPC.velocity.Y = -NPC.oldVelocity.Y * 0.6f;
            float g = Main.GameUpdateCount * 0.13f + NPC.whoAmI * 2.1f;
            NPC.velocity.X += dir * 0.14f + (float)Math.Sin(g * 2.1f) * 0.25f;
            NPC.velocity.Y += Math.Sign(p.Center.Y - 30f - NPC.Center.Y) * 0.1f + (float)Math.Cos(g * 1.7f) * 0.22f;
            NPC.velocity.X = MathHelper.Clamp(NPC.velocity.X, -5f, 5f);
            NPC.velocity.Y = MathHelper.Clamp(NPC.velocity.Y, -3.5f, 3.5f);
            NPC.spriteDirection = NPC.velocity.X > 0f ? -1 : 1;
            NPC.rotation = NPC.velocity.X * 0.06f;
        }
        else
        {
            NPC.noGravity = false;
            NPC.rotation = 0f;
            if (NPC.velocity.Y == 0f) NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * 4.2f, 0.12f);
            NPC.spriteDirection = dir > 0 ? -1 : 1;
            if (NPC.collideX && NPC.velocity.Y == 0f) NPC.velocity.Y = -6f;
        }
        if (!Main.dedServ && NPC.ai[2] % 10 < 5)
            Lighting.AddLight(NPC.Center, 0.8f, 0.4f, 0.1f);
        if ((NPC.Distance(p.Center) < 56f || NPC.ai[2] > 360) && !Atacando) { Atacando = true; quadroAtaque = 0; NPC.ai[3] = 1; }
        if (NPC.ai[3] >= 1) { NPC.ai[3]++; NPC.velocity.X *= 0.8f; if (NPC.ai[3] > 30) Explodir(); }
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (NPC.ai[1] == 0f)
        {
            // ovo dourado que treme antes de chocar
            Texture2D ovo = ArteChefe.P(48);
            float tremor = NPC.ai[2] > 70 ? (float)Math.Sin(NPC.ai[2] * 1.3f) * 0.2f : 0f;
            spriteBatch.Draw(ovo, NPC.Center - screenPos, null, ArteChefe.Mult(new Color(255, 215, 120), Color.Lerp(drawColor, Color.White, 0.4f)), tremor, ovo.Size() / 2f, 1.2f, SpriteEffects.None, 0f);
            return false;
        }
        Color c = NPC.ai[3] >= 1 && NPC.ai[3] % 6 < 3 ? Color.OrangeRed : drawColor;
        return base.PreDraw(spriteBatch, screenPos, c);
    }

    public override bool CheckDead()
    {
        // morto antes de explodir: explode menor
        if (NPC.ai[1] == 1f && NPC.ai[3] == 0 && Main.netMode != NetmodeID.MultiplayerClient)
            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjExplosao>(), Escala.Proj(12), 2f, Main.myPlayer, 40f);
        return true;
    }
}

