using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaRainhaMicelia;

namespace Ruptura.Content.NPCs.Chefes.RainhaMicelia;

// Rainha Micélia (chefe 9): no bioma de cogumelos, no hardmode antes da Plantera. Colmeia fúngica que flutua baixo.
// Joga cogumelos que abrem micélio no chão; o micélio fica até o fim da luta, fere e passa a Praga de Esporos a quem pisa,
// e o chão da arena vai sendo infectado sozinho aos poucos. Fase 2: se desfaz em esporos e volta em outro lugar, solta
// cogumelos andantes e enxames que perseguem. Fase 3: vira um redemoinho, faz o micélio todo entrar em erupção e gira
// espirais de esporos.
// 0.7.5 (golpes só dela): ficam as raízes em fila e a erupção sob o jogador. O anel de fadas agora nasce num ponto sob o
// jogador e cresce para fora (o centro estoura primeiro); o redemoinho virou a Bufa-de-lobo: ela incha e quica pela arena
// atrás do jogador, soltando uma baforada de esporos e infectando o chão a cada pulo.
[AutoloadBossHead]
public class RainhaMicelia : ChefeBase
{
    const int Pairar = 0, Esporos = 1, Cogumelos = 2, Colmeia = 3, Divisao = 4, Erupcao = 5, Enxame = 6, Redemoinho = 7,
        AnelFadas = 8, ChuvaChapeus = 9, BombaEsporos = 10, Raizes = 11, Miasma = 12;
    public const float Esc = Porte.Micelia;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaRainhaMicelia.Colunas;
    protected override int TotalFases => 3;
    // flutuando (fases 2 e 3) a saia de micélio balança
    protected override int BarraSolta => Fase >= 2 && Estado != Morrendo && Estado != Redemoinho ? 76 : 0;
    protected override float[] Limiares => new[] { 0.66f, 0.33f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 68000;
    protected override int DanoBase => 98;
    protected override int DefesaBase => 40;
    protected override string NomeTrilha => "chefe09_micelia";
    protected override int MusicaReserva => MusicID.Boss2;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/RainhaMicelia/RainhaMicelia_Fundo";
    public override Color CorTema => new(110, 200, 255);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraNatureza>();
    protected override int PoeiraTema => DustID.GlowingMushroom;
    protected override float EscalaArte => Esc;

    // pontos medidos na folha (pixels da arte a partir do centro do quadro, virada para a direita)
    Vector2 Chapeu => Fase == 1 ? Ponto(8, -40) : Fase == 2 ? Ponto(20, -40) : Ponto(5, -42);     // de onde chovem os esporos
    Vector2 Mao => Fase == 1 ? Ponto(42, -12) : Fase == 2 ? Ponto(45, -8) : Ponto(33, -22);       // a mão que lança as nuvens
    Vector2 Nucleo => Fase == 1 ? Ponto(2, -10) : Fase == 2 ? Ponto(-8, -8) : Ponto(5, -12);      // os sacos de esporos e o coração da fase 3
    protected override Vector2[] PontosDeAtaque => new[] { Chapeu, Mao, Nucleo };

    protected override float EscalaTiro => Porte.Tiro(Esc);
    protected override float NucleoContato => 0.5f;
    protected override float Folga => NPC.height * 0.5f + 170f;
    protected override bool GolpeDeCorpo => NPC.velocity.Length() > 15f;
    protected override float Rastro => Estado == Redemoinho ? 0.8f : 0f;
    float R => Escala.Ritmo;

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = (int)(CaixaL1 * 0.7f * Esc);
        NPC.height = (int)(CaixaA1 * 0.75f * Esc);
        desvioChao = DesvioDoChao;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
        NPC.value = Item.buyPrice(gold: 18);
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : Fase == 2 ? F2Idle : F3Idle;
        return (int)Estado switch
        {
            Esporos or Cogumelos => Fase == 1 ? (F1Esporos, 4, false) : Fase == 2 ? (F2Colmeia, 4, false) : (F3Enxame, 4, false),
            Colmeia => (F2Colmeia, 4, false),
            Enxame or Redemoinho => (F3Enxame, 4, true),
            Erupcao => Fase == 3 ? (F3Enxame, 5, false) : (F2Colmeia, 4, false),
            AnelFadas or ChuvaChapeus or Raizes => Fase == 1 ? (F1Esporos, 4, false) : Fase == 2 ? (F2Colmeia, 4, false) : (F3Enxame, 4, false),
            BombaEsporos or Miasma => Fase == 1 ? (F1Esporos, 6, false) : Fase == 2 ? (F2Colmeia, 6, false) : (F3Enxame, 6, false),
            _ => Fase == 1 && Math.Abs(NPC.velocity.X) > 2f ? (F1Andar, 5, true) : (idle, 6, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(12f);
        NPC.alpha = 0;
        if (nova == 2) { NPC.width = (int)(CaixaL2 * 0.7f * Esc); NPC.height = (int)(CaixaA2 * 0.75f * Esc); }
        if (nova == 3) { NPC.width = (int)(CaixaL3 * 0.7f * Esc); NPC.height = (int)(CaixaA3 * 0.75f * Esc); NPC.defense = DefesaBase - 8; }
        ChamarAndantes(3);
    }

    protected override void AoTransicionar(int t)
    {
        NPC.alpha = 0;
        if (Fase == 1)
        {
            // as raízes soltam o chão e a colmeia sobe
            desvioChao = MathHelper.Lerp(desvioChao, 0f, 0.06f);
            NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, t < DuracaoTransicao - 14 ? -2.4f : 0f, 0.1f);
        }
        if (t == 1) Tocar("golpe4", 1.1f, -0.2f);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(12f);
            Anel(NPC.Center, 20, 6f, 26, 216, Esporo, Main.rand.NextFloat(), 1.4f);
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GlowingMushroom, 0, -3f, 0, default, 1.8f).noGravity = true;
    }

    protected override void AoMorrerAnim(int t)
    {
        NPC.alpha = 0;
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GlowingMushroom, Main.rand.NextFloat(-4, 4), Main.rand.NextFloat(-5, 1), 0, default, 2f).noGravity = true;
        if (t == DuracaoMorte - 10) { Tremor(16f); Explosao(NPC.Center, 110f * Esc, 0); }
    }

    static readonly int Esporo = ProjChefe.Praga | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);
    // Bufa-de-lobo: quicando ela não pisa no chão de verdade; incha antes e achata em cada quique
    bool Quicando => Estado == Redemoinho;
    int quique;
    protected override Vector2 Esticar
    {
        get
        {
            if (!Quicando) return Vector2.One;
            int t = (int)Timer;
            if (t < 30) { float k = t / 30f; return new Vector2(1f + 0.3f * k, 1f + 0.3f * k); }
            if (quique > 0) { float q = quique / 10f; return new Vector2(1.3f + 0.25f * q, 1.3f - 0.3f * q); }
            return new Vector2(1.3f, 1.3f);
        }
    }
    static readonly int Nuvem = ProjChefe.Fumaca | ProjChefe.Praga | ProjChefe.Atravessa | ProjChefe.Cor(0);
    // fumaça venenosa do Miasma: verde, envenena além de passar a praga
    static readonly int MiasmaF = ProjChefe.Fumaca | ProjChefe.Praga | ProjChefe.Atravessa | ProjChefe.Cor(7);
    static readonly Color Veneno = new(140, 235, 90);

    void ChamarAndantes(int n)
    {
        int tipo = ModContent.NPCType<CogumeloAndante>();
        for (int k = 0; k < n; k++) Chamar(tipo, 6, Main.rand.NextFloat(-1f, 1f));
    }

    public static int ContarMicelio()
    {
        int tipo = ModContent.ProjectileType<ProjInfeccao>(), c = 0;
        for (int i = 0; i < Main.maxProjectiles; i++) if (Main.projectile[i].active && Main.projectile[i].type == tipo) c++;
        return c;
    }

    void Infectar(float x, float yRef)
    {
        if (!Servidor || ContarMicelio() >= 26) return;
        float y = UtilV2.Chao(new Vector2(x, yRef - 60f), 60);
        Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(x, y), Vector2.Zero, ModContent.ProjectileType<ProjInfeccao>(),
            Escala.Proj(14), 0f, Main.myPlayer, 112f);
    }

    void JogarCogumelo(Vector2 para)
    {
        if (!Servidor) return;
        const float g = 0.25f, T = 50f;
        Vector2 d = para - NPC.Center;
        Vector2 v = new(d.X / T, d.Y / T - 0.5f * g * T);
        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, v, ModContent.ProjectileType<ProjCogumelo>(), Escala.Proj(26), 0f, Main.myPlayer,
            Main.rand.NextBool() ? 228 + Main.rand.Next(4) : 236 + Main.rand.Next(4));
    }

    // como o Rei Slime: a cada 3% de vida perdida, cogumelos do bioma brotam do corpo dela e saltam para a luta
    static readonly short[] Lacaios = { NPCID.AnomuraFungus, NPCID.MushiLadybug, NPCID.ZombieMushroom, NPCID.ZombieMushroomHat, NPCID.SporeBat, NPCID.SporeSkeleton };
    int marcoLacaios;
    void BrotarLacaios()
    {
        if (!Servidor) return;
        int marco = (int)((1f - NPC.life / (float)NPC.lifeMax) / 0.03f);
        if (marco <= marcoLacaios) return;
        int novos = Math.Min(3, marco - marcoLacaios);
        marcoLacaios = marco;
        int vivos = 0;
        for (int i = 0; i < Main.maxNPCs; i++)
            if (Main.npc[i].active && Array.IndexOf(Lacaios, (short)Main.npc[i].type) >= 0) vivos++;
        int limite = 8 + Fase * 2;
        for (int k = 0; k < novos && vivos < limite; k++, vivos++)
        {
            int tipo = Lacaios[Main.rand.Next(Fase == 1 ? 4 : Lacaios.Length)];
            Vector2 de = NPC.Center + Main.rand.NextVector2Circular(NPC.width * 0.35f, NPC.height * 0.3f);
            int id = NPC.NewNPC(NPC.GetSource_FromAI(), (int)de.X, (int)de.Y, tipo);
            if (id >= Main.maxNPCs) continue;
            NPC n = Main.npc[id];
            n.velocity = new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-7f, -3f));
            n.SpawnedFromStatue = true;   // sem saque nem estandarte, como os slimes do Rei Slime
            n.value = 0f;
            n.target = NPC.target;
            if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, -1, -1, Terraria.Localization.NetworkText.Empty, id);
        }
        if (!Main.dedServ)
            for (int i = 0; i < 20 * novos; i++)
                Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GlowingMushroom, Main.rand.NextFloat(-5, 5), Main.rand.NextFloat(-6, 0), 0, default, 1.8f).noGravity = true;
        Tocar("golpe2", 0.8f, 0.4f);
    }

    void Coluna(float x, float yRef, float altura, int aviso)
    {
        if (!Servidor) return;
        float y = UtilV2.Chao(new Vector2(x, yRef - 60f), 60);
        Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(x, y), Vector2.Zero, ModContent.ProjectileType<ProjColuna>(),
            Escala.Proj(30), 0f, Main.myPlayer, altura, aviso, 7);
    }

    void CogumeloDoCeu(Vector2 alvo, float atraso)
    {
        if (!Servidor) return;
        Vector2 de = alvo + new Vector2(Main.rand.NextFloat(-60f, 60f), -720f - atraso);
        Projectile.NewProjectile(NPC.GetSource_FromAI(), de, new Vector2(Main.rand.NextFloat(-1f, 1f), 6f), ModContent.ProjectileType<ProjCogumelo>(),
            Escala.Proj(28), 0f, Main.myPlayer, Main.rand.NextBool() ? 228 + Main.rand.Next(4) : 236 + Main.rand.Next(4));
    }

    // fase 1: ela anda. Só depois de se abrir em colmeia (fase 2) é que flutua.
    protected override bool PisaNoAr => Fase == 1;
    protected override bool ChaoDeVerdade => Fase == 1;
    float desvioChao;
    float DesvioDoChao => NPC.height / 2f - (CaixaDy1 + CaixaA1 / 2f) * Esc;   // encosta os pés do desenho na base da caixa
    protected override Vector2 Desvio => new(0f, desvioChao);

    void NoChao(Player alvo, float vel)
    {
        float lado = NPC.Center.X < alvo.Center.X ? -1f : 1f;
        float querX = alvo.Center.X + lado * (340f + (float)Math.Sin(Main.GameUpdateCount * 0.02f) * 120f);
        float v = MathHelper.Clamp((querX - NPC.Center.X) / 16f, -vel, vel);
        NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, v, 0.08f);
        Olhar(alvo.Center);
    }

    // ── rastro fúngico ──
    // Andando (fase 1) ela chuta esporos para trás, como a terra do Ferromandíbula, e por onde pisa nascem brotos
    // luminosos que murcham em poucos segundos. Flutuando (fases 2 e 3) os esporos caem debaixo dela. É só visual:
    // o dano de chão continua sendo o micélio da ProjInfeccao.
    struct Broto { public Vector2 pos; public uint nasceu; public int dura, sprite; public float esc; public bool virado; }
    readonly System.Collections.Generic.List<Broto> brotos = new();
    float passoBroto;
    const int MaxBrotos = 56;

    void RastroFungico()
    {
        if (Main.dedServ) return;
        uint agora = Main.GameUpdateCount;
        for (int i = brotos.Count - 1; i >= 0; i--)
        {
            Broto b = brotos[i];
            int idade = (int)(agora - b.nasceu);
            if (idade >= b.dura) { brotos.RemoveAt(i); continue; }
            float forca = Math.Min(1f, (b.dura - idade) / 30f);
            Lighting.AddLight(b.pos - new Vector2(0f, 10f), 0.10f * forca, 0.26f * forca, 0.42f * forca);
            if (Main.rand.NextBool(50))
                Vfx.Soltar(Vfx.PGlow, b.pos + new Vector2(Main.rand.NextFloat(-6f, 6f), -16f * b.esc), new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), -Main.rand.NextFloat(0.4f, 1f)),
                    CorTema * 0.8f, Main.rand.NextFloat(5f, 9f), 46, -0.1f, 0.98f);
        }
        if (!Vfx.Perto(NPC.Center, 2200f)) return;

        float v = Math.Abs(NPC.velocity.X);
        if (Fase == 1)
        {
            if (!NoPiso || v <= 1f) return;
            float tras = -Math.Sign(NPC.velocity.X);
            int n = v > 6f ? 4 : 2;
            for (int i = 0; i < n; i++)
            {
                Vector2 pe = new(NPC.Center.X + tras * NPC.width * 0.12f + Main.rand.NextFloat(-NPC.width * 0.36f, NPC.width * 0.36f), NPC.Bottom.Y - 4f);
                Dust d = Dust.NewDustPerfect(pe, DustID.GlowingMushroom, new Vector2(tras * v * 0.25f + Main.rand.NextFloat(-1f, 1f), Main.rand.NextFloat(-3f, -0.5f)),
                    0, default, Main.rand.NextFloat(1.1f, 1.7f));
                d.noGravity = i % 2 == 0;
            }
            if (Main.rand.NextBool(3))
                Vfx.Soltar(Vfx.PEstrela, new Vector2(NPC.Center.X + Main.rand.NextFloat(-NPC.width * 0.4f, NPC.width * 0.4f), NPC.Bottom.Y - Main.rand.NextFloat(2f, 18f)),
                    new Vector2(tras * Main.rand.NextFloat(0.5f, 2f), -Main.rand.NextFloat(0.6f, 1.8f)), Color.Lerp(CorTema, Color.White, 0.4f), Main.rand.NextFloat(9f, 16f), 26, 0f, 0.95f, 0f, 0.06f);
            if (Main.GameUpdateCount % 16 == 0) Tremor(1.3f);

            passoBroto += v;
            if (passoBroto < 24f) return;
            passoBroto = 0f;
            // o broto nasce atrás do pé, no chão de verdade daquele ponto
            float bx = NPC.Center.X + tras * NPC.width * Main.rand.NextFloat(0.18f, 0.42f);
            float by = NPC.Bottom.Y;
            if (AcharChao(bx, NPC.Bottom.Y - 40f, 6, out float chao) && Math.Abs(chao - NPC.Bottom.Y) < 56f) by = chao;
            if (brotos.Count >= MaxBrotos) brotos.RemoveAt(0);
            brotos.Add(new Broto
            {
                pos = new Vector2(bx, by + 2f), nasceu = agora, dura = Main.rand.Next(150, 215),
                sprite = Main.rand.NextBool() ? 228 + Main.rand.Next(4) : 236 + Main.rand.Next(4),
                esc = Main.rand.NextFloat(0.95f, 1.75f), virado = Main.rand.NextBool(),
            });
            for (int i = 0; i < 3; i++)
                Dust.NewDustPerfect(new Vector2(bx + Main.rand.NextFloat(-8f, 8f), by - 2f), DustID.GlowingMushroom,
                    new Vector2(Main.rand.NextFloat(-0.8f, 0.8f), -Main.rand.NextFloat(1f, 2.6f)), 0, default, 1.2f).noGravity = true;
        }
        else if (NPC.velocity.Length() > 2.5f && Main.GameUpdateCount % 3 == 0)
        {
            // flutuando: uma cauda de esporos que desce devagar
            Vector2 sob = NPC.Center + new Vector2(Main.rand.NextFloat(-NPC.width * 0.32f, NPC.width * 0.32f), NPC.height * Main.rand.NextFloat(0.2f, 0.45f));
            Vfx.Soltar(Vfx.PGlow, sob, -NPC.velocity * 0.08f + new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), Main.rand.NextFloat(0.5f, 1.4f)),
                CorTema * 0.75f, Main.rand.NextFloat(7f, 13f), 54, -0.12f, 0.97f, 0.01f);
            if (Main.rand.NextBool(3))
                Dust.NewDustPerfect(sob, DustID.GlowingMushroom, new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), Main.rand.NextFloat(0.4f, 1.6f)), 0, default, 1.1f).noGravity = true;
        }
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        // os brotos ficam no chão, atrás do corpo dela
        uint agora = Main.GameUpdateCount;
        for (int i = 0; i < brotos.Count; i++)
        {
            Broto b = brotos[i];
            Vector2 tela = b.pos - screenPos;
            if (tela.X < -80f || tela.X > Main.screenWidth + 80f || tela.Y < -80f || tela.Y > Main.screenHeight + 80f) continue;
            int idade = (int)(agora - b.nasceu);
            if (idade < 0 || idade >= b.dura) continue;
            // brota esticando do chão (passa um pouco do tamanho e assenta), respira, e murcha no fim
            float k = Math.Min(1f, idade / 11f);
            float cresce = k < 1f ? k * (1.25f - 0.25f * k) + (float)Math.Sin(k * Math.PI) * 0.18f : 1f;
            float fim = Math.Min(1f, (b.dura - idade) / 28f);
            float pulso = 1f + (float)Math.Sin((agora + b.nasceu * 7u) * 0.09f) * 0.04f;
            Vector2 esc = new Vector2(b.esc * (0.7f + 0.3f * cresce) * (0.6f + 0.4f * fim), b.esc * cresce * pulso * (0.35f + 0.65f * fim));
            Texture2D t = ArteChefe.P(b.sprite);
            // o desenho tem 6 pixels vazios debaixo do pé: a origem fica na base do caule
            Vector2 origem = new(t.Width / 2f, t.Height - 6f);
            Vfx.Glow(b.pos - new Vector2(0f, 9f * b.esc), CorTema, 20f * b.esc, 0.42f * fim * cresce);
            spriteBatch.Draw(t, tela, null, Color.White * fim, 0f, origem, esc, b.virado ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }
        return base.PreDraw(spriteBatch, screenPos, drawColor);
    }

    void Pairando(Player alvo, float altura, float vel)
    {
        if (Fase == 1) { NoChao(alvo, Math.Max(3.2f, vel * 0.75f) * R); return; }
        desvioChao = MathHelper.Lerp(desvioChao, 0f, 0.1f);
        Vector2 quer = alvo.Center + new Vector2((float)Math.Sin(Main.GameUpdateCount * 0.02f) * 280f, -altura);
        Voar(quer, vel * R, 0.07f);
        Olhar(alvo.Center);
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        Lighting.AddLight(NPC.Center, 0.35f, 0.6f, 1f);
        if (Estado != Divisao) NPC.alpha = Math.Max(0, NPC.alpha - 20);
        if (Estado != Redemoinho) NPC.rotation *= 0.85f;
        if (quique > 0) quique--;
        if (Fase == 1 && !Quicando)
        {
            desvioChao = MathHelper.Lerp(desvioChao, DesvioDoChao, 0.2f);
            PisoReal();
        }
        RastroFungico();
        BrotarLacaios();

        // o chão da arena vai sendo infectado sozinho
        int ritmo = Fase == 1 ? 150 : Fase == 2 ? 100 : 70;
        if (Main.GameUpdateCount % ritmo == 0)
            Infectar(alvo.Center.X + Main.rand.NextFloat(-600f, 600f), alvo.Center.Y);

        switch ((int)Estado)
        {
            case Pairar:
            {
                Pairando(alvo, 170f, Fase == 1 ? 7f : Fase == 2 ? 9f : 11f);
                int espera = Fase == 1 ? 64 : Fase == 2 ? 48 : 36;
                if (Servidor && t > espera / R)
                {
                    int g = Fase switch
                    {
                        1 => Sortear(Esporos, Cogumelos, AnelFadas, ChuvaChapeus, Raizes, Miasma),
                        2 => Sortear(Esporos, Cogumelos, Colmeia, Divisao, Erupcao, AnelFadas, BombaEsporos, Raizes, Miasma),
                        _ => Sortear(Enxame, Redemoinho, Erupcao, Divisao, Cogumelos, BombaEsporos, ChuvaChapeus, AnelFadas, Miasma),
                    };
                    NPC.localAI[2] = 0;
                    Mudar(g);
                }
                break;
            }
            case Esporos:
            {
                // nuvens de esporos em leque; da fase 2 em diante, esporos que perseguem
                Pairando(alvo, 200f, 4f);
                if (t == 18 || t == 40)
                {
                    Tocar("golpe1", 0.9f, Main.rand.NextFloat(-0.2f, 0.2f));
                    Leque(Mao, alvo.Center, 7, MathHelper.ToRadians(80), 8f * R, 24, 233, Nuvem, 1.8f);
                    if (Fase >= 2)
                        for (int i = 0; i < 4; i++)
                            Atirar(Chapeu, Main.rand.NextVector2CircularEdge(6f, 6f), 22, 216 + i % 2 * 4, Esporo | ProjChefe.Teleguiado, 1.3f);
                }
                if (t > 66) Mudar(Pairar);
                break;
            }
            case Cogumelos:
            {
                // cogumelos em arco: onde caem, o chão vira micélio
                Pairando(alvo, 220f, 4f);
                int ultimo = Fase == 1 ? 44 : 60;
                if (t >= 12 && t <= ultimo && (t - 12) % 16 == 0)
                {
                    Tocar("golpe2", 0.8f, Main.rand.NextFloat(-0.2f, 0.3f));
                    for (int i = 0; i < 1 + Fase; i++)
                        JogarCogumelo(alvo.Center + new Vector2(Main.rand.NextFloat(-260f, 260f) + alvo.velocity.X * 20f, 40f));
                }
                if (t > ultimo + 30) Mudar(Pairar);
                break;
            }
            case Colmeia:
            {
                // a colmeia abre e solta cogumelos andantes e um anel de esporos
                Pairando(alvo, 180f, 3f);
                if (t == 24)
                {
                    Tocar("golpe3");
                    Tremor(6f);
                    ChamarAndantes(Fase == 2 ? 3 : 4);
                    Anel(Nucleo, 12, 6.5f * R, 22, 216, Esporo, Main.rand.NextFloat(), 1.3f);
                }
                if (t == 48) Anel(Nucleo, 12, 5f * R, 22, 220, Esporo, Main.rand.NextFloat(), 1.3f);
                if (t > 72) Mudar(Pairar);
                break;
            }
            case Divisao:
            {
                // se desfaz em esporos, três esporos grandes perseguem, e ela volta em outro lugar com uma explosão
                NPC.velocity *= 0.9f;
                if (t < 20)
                {
                    NPC.alpha = Math.Min(255, NPC.alpha + 14);
                    if (t == 2) Tocar("golpe4", 0.9f, 0.3f);
                }
                if (t == 20)
                {
                    for (int i = 0; i < 3; i++)
                        Atirar(Nucleo, (MathHelper.TwoPi * i / 3f).ToRotationVector2() * 7f, 26, 216 + i * 2, Esporo | ProjChefe.Teleguiado, 2.4f);
                    Vector2 volta = alvo.Center + Main.rand.NextVector2CircularEdge(1f, 1f) * 360f;
                    volta.Y = Math.Min(volta.Y, alvo.Center.Y - 80f);
                    NPC.localAI[0] = volta.X;
                    NPC.localAI[1] = volta.Y;
                    NPC.netUpdate = true;
                }
                if (t >= 20 && t < 70)
                {
                    NPC.alpha = 255;
                    NPC.dontTakeDamage = true;
                    NPC.velocity = Vector2.Zero;
                    if (!Main.dedServ)
                    {
                        Vector2 dest = new(NPC.localAI[0], NPC.localAI[1]);
                        for (int i = 0; i < 3; i++)
                        {
                            Vector2 off = Main.rand.NextVector2CircularEdge(90f, 90f);
                            Dust.NewDustPerfect(dest + off, DustID.GlowingMushroom, -off * 0.05f, 0, default, 1.7f).noGravity = true;
                        }
                    }
                }
                if (t == 70)
                {
                    NPC.Center = new Vector2(NPC.localAI[0], NPC.localAI[1]);
                    NPC.alpha = 100;
                    Tocar("golpe3");
                    Tremor(8f);
                    Anel(Nucleo, 16, 7f * R, 24, 216, Esporo, Main.rand.NextFloat(), 1.4f);
                    if (Fase == 3) Anel(Nucleo, 16, 4.5f * R, 24, 218, Esporo, MathHelper.Pi / 16f, 1.4f);
                }
                if (t > 92) Mudar(Pairar);
                break;
            }
            case Erupcao:
            {
                // todo o micélio entra em erupção; na fase 3 o micélio é gasto e volta a crescer
                Pairando(alvo, 240f, 3f);
                if (t == 10)
                {
                    Tocar("golpe4", 1f, -0.1f);
                    Tremor(10f);
                    if (Servidor)
                    {
                        int tipo = ModContent.ProjectileType<ProjInfeccao>(), k = 0;
                        for (int i = 0; i < Main.maxProjectiles; i++)
                        {
                            Projectile p = Main.projectile[i];
                            if (!p.active || p.type != tipo) continue;
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), p.Center, Vector2.Zero, ModContent.ProjectileType<ProjColuna>(),
                                Escala.Proj(30), 0f, Main.myPlayer, 340f, 30 + k * 2, 7);
                            if (Fase == 3) p.timeLeft = Math.Min(p.timeLeft, 40);
                            k++;
                        }
                        for (int s = -2; s <= 2 && k < 5; s++, k++)
                        {
                            float x = alvo.Center.X + s * 160f;
                            float y = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 40f), 60);
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(x, y), Vector2.Zero, ModContent.ProjectileType<ProjColuna>(),
                                Escala.Proj(30), 0f, Main.myPlayer, 340f, 30 + Math.Abs(s) * 6, 7);
                        }
                    }
                }
                if (t == 50) Leque(Mao, alvo.Center, 5, 0.8f, 9f * R, 22, 216, Esporo, 1.3f);
                if (t > 80) Mudar(Pairar);
                break;
            }
            case Enxame:
            {
                // espiral de esporos enquanto ela gira devagar atrás do jogador
                Pairando(alvo, 200f, 2.5f);
                if (t == 1) Tocar("golpe3", 1f, 0.2f);
                if (t >= 10 && t < 110 && t % 4 == 0)
                {
                    Anel(Nucleo, 5, 7f * R, 22, t % 8 == 0 ? 216 : 218, Esporo, t * 0.11f, 1.2f);
                    if (Escala.Modo >= 1) Anel(Nucleo, 5, 5.5f * R, 22, 220, Esporo, -t * 0.09f, 1.1f);
                }
                if (t > 124) Mudar(Pairar);
                break;
            }
            case AnelFadas:
            {
                // anel de fadas ao contrário: o anel de cogumelos nasce num ponto sob o jogador e cresce para fora em ondas.
                // O centro estoura primeiro, então o lugar seguro é voltar para onde já estourou (ou pular por cima das ondas).
                Pairando(alvo, 260f, 3f);
                if (t == 6) { Tocar("golpe3", 1f, 0.3f); NPC.localAI[0] = alvo.Center.X; NPC.localAI[1] = alvo.Center.Y; NPC.netUpdate = true; }
                int ondas = Fase == 1 ? 4 : 5;
                int passo = (int)(18 / R);
                if (t == 14)
                {
                    for (int c = -1; c <= 1; c++) Coluna(NPC.localAI[0] + c * 50f, NPC.localAI[1], 400f, 26);
                    Infectar(NPC.localAI[0], NPC.localAI[1]);
                }
                if (t >= 14 + passo && (t - 14 - passo) % passo == 0 && (t - 14 - passo) / passo < ondas)
                {
                    int onda = (t - 14 - passo) / passo;
                    float raio = 140f + onda * 140f;
                    Tremor(4f + onda);
                    for (int s2 = -1; s2 <= 1; s2 += 2)
                        for (int c = 0; c < 2; c++)
                            Coluna(NPC.localAI[0] + s2 * (raio + c * 48f), NPC.localAI[1], 300f + onda * 25f, 26);
                    if (Fase >= 2) Anel(Nucleo, 10, 5f * R, 22, 216 + onda % 2 * 4, Esporo, onda * 0.3f, 1.2f);
                }
                if (t > 14 + passo * (ondas + 1) + 40) Mudar(Pairar);
                break;
            }
            case ChuvaChapeus:
            {
                // levanta as mãos e cogumelos gigantes despencam do céu em cima do jogador; onde caem, nasce micélio
                Pairando(alvo, 300f, 3f);
                if (t == 4) Tocar("golpe4", 0.9f, 0.4f);
                int fim = Fase == 3 ? 110 : 90;
                if (t >= 16 && t < fim && t % (Fase == 1 ? 10 : 7) == 0)
                {
                    float x = alvo.Center.X + alvo.velocity.X * 30f + Main.rand.NextFloat(-420f, 420f);
                    Aviso(new Vector2(x, alvo.Center.Y - 500f), 700f, MathHelper.PiOver2, 7);
                    CogumeloDoCeu(new Vector2(x, alvo.Center.Y), Main.rand.NextFloat(0f, 120f));
                }
                if (t % 12 == 0 && !Main.dedServ)
                    Dust.NewDustPerfect(Chapeu, DustID.GlowingMushroom, new Vector2(Main.rand.NextFloat(-2f, 2f), -6f), 0, default, 2f).noGravity = true;
                if (t > fim + 24) Mudar(Pairar);
                break;
            }
            case BombaEsporos:
            {
                // incha o saco de esporos (brilha cada vez mais) e explode: anel duplo, esporos que perseguem e nuvens
                Pairando(alvo, 240f, 2f);
                if (t < 60 && !Main.dedServ)
                {
                    float k = t / 60f;
                    for (int i = 0; i < 2; i++)
                    {
                        Vector2 off = Main.rand.NextVector2CircularEdge(1f, 1f) * (160f * (1f - k) + 20f);
                        Dust.NewDustPerfect(Nucleo + off, DustID.GlowingMushroom, -off * 0.06f, 0, default, 1.4f + k).noGravity = true;
                    }
                    Lighting.AddLight(Nucleo, 0.3f * k, 0.8f * k, 1.6f * k);
                }
                if (t == 2) Tocar("golpe1", 1f, -0.4f);
                if (t == 60)
                {
                    Tocar("golpe4", 1.2f, -0.1f);
                    Tremor(14f);
                    Explosao(Nucleo, 150f, 30);
                    Anel(Nucleo, 20, 7.5f * R, 24, 216, Esporo, Main.rand.NextFloat(), 1.4f);
                    Anel(Nucleo, 20, 5f * R, 24, 220, Esporo, MathHelper.Pi / 20f, 1.4f);
                    for (int i = 0; i < 2 + Fase; i++)
                        Atirar(Nucleo, Main.rand.NextVector2CircularEdge(6f, 6f), 24, 218, Esporo | ProjChefe.Teleguiado, 1.8f);
                    for (int i = 0; i < 8; i++)
                        Atirar(Nucleo, (MathHelper.TwoPi * i / 8f).ToRotationVector2() * 3f, 22, 233, Nuvem, 2.2f);
                }
                if (Fase == 3 && t == 84) Anel(Nucleo, 24, 6f * R, 24, 218, Esporo, 0f, 1.3f);
                if (t > 100) Mudar(Pairar);
                break;
            }
            case Raizes:
            {
                // raízes de micélio correm pelo chão dos dois lados até o jogador, furando a terra em sequência
                Pairando(alvo, 220f, 3.5f);
                if (t == 8)
                {
                    Tocar("golpe3", 1f, -0.2f);
                    Tremor(8f);
                    for (int c = 0; c < 12; c++)
                        for (int s = -1; s <= 1; s += 2)
                            Coluna(alvo.Center.X + s * (1100f - c * 90f), alvo.Center.Y, 260f, 20 + c * 4);
                }
                if (Fase >= 2 && t == 50)
                    for (int c = 0; c < 10; c++) Coluna(alvo.Center.X + (c - 4.5f) * 110f, alvo.Center.Y, 320f, 22);
                if (t > (Fase >= 2 ? 100 : 80)) Mudar(Pairar);
                break;
            }
            case Miasma:
            {
                // fumaça venenosa: o chapéu incha e despeja um miasma verde que rola pelo chão para os dois lados e fica parado
                // por um tempo. De dentro dele sobem esporos. Quem respira fica envenenado e pega a Praga de Esporos.
                Pairando(alvo, 210f, 2f);
                if (t == 2) { Tocar("golpe4", 1f, -0.35f); NPC.localAI[0] = NPC.Center.X; NPC.netUpdate = true; }
                float chaoY = Fase == 1 ? NPC.Bottom.Y - 26f : UtilV2.Chao(new Vector2(NPC.Center.X, NPC.Center.Y), 60) - 26f;
                Vector2 pe = new(NPC.Center.X, chaoY);
                if (t < 28 && !Main.dedServ)
                {
                    // o chapéu junta o veneno
                    for (int i = 0; i < 2; i++)
                    {
                        Vector2 off = Main.rand.NextVector2CircularEdge(1f, 1f) * (120f - t * 3f);
                        Vfx.Soltar(Vfx.PFumaca, Chapeu + off, -off * 0.05f, Veneno * 0.7f, 30f, 16, 0.5f, 0.94f);
                    }
                }
                int ondas = Fase == 1 ? 5 : Fase == 2 ? 6 : 7;
                if (t >= 28 && (t - 28) % 7 == 0 && (t - 28) / 7 < ondas)
                {
                    int onda = (t - 28) / 7;
                    if (onda == 0) { Tocar("golpe1", 1f, -0.5f); Tremor(5f); }
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        // duas camadas: uma rasteira e uma mais alta, para a nuvem ficar grossa
                        Atirar(pe, new Vector2(sd * (3.2f + onda * 1.9f) * R, -0.2f), 24, 233, MiasmaF, 2.7f);
                        Atirar(pe + new Vector2(0f, -40f), new Vector2(sd * (2.6f + onda * 1.9f) * R, -0.9f), 24, 233, MiasmaF, 2.2f);
                    }
                    if (!Main.dedServ)
                        for (int i = 0; i < 10; i++)
                            Vfx.Soltar(Vfx.PFumaca, pe + new Vector2(Main.rand.NextFloat(-60f, 60f), Main.rand.NextFloat(-50f, 10f)),
                                new Vector2(Main.rand.NextFloat(-7f, 7f), Main.rand.NextFloat(-1.5f, 0.3f)), Color.Lerp(Veneno, new Color(60, 110, 40), Main.rand.NextFloat()) * 0.6f,
                                Main.rand.NextFloat(50f, 90f), Main.rand.Next(50, 90), 0.6f, 0.96f, -0.01f);
                }
                // esporos brotam de dentro da fumaça e sobem; na fase 3 alguns perseguem
                if (t >= 50 && t < 170 && t % (Fase == 1 ? 10 : 7) == 0)
                {
                    float x = NPC.localAI[0] + Main.rand.NextFloat(-1f, 1f) * Math.Min(820f, (t - 28) * 9f);
                    float y = UtilV2.Chao(new Vector2(x, alvo.Center.Y - 200f), 70) - 20f;
                    int fl = Esporo | (Fase == 3 && t % 21 == 0 ? ProjChefe.Teleguiado : ProjChefe.Gravidade);
                    Atirar(new Vector2(x, y), new Vector2(Main.rand.NextFloat(-1.2f, 1.2f), -Main.rand.NextFloat(7f, 10.5f)), 22, 216 + (t / 7) % 3 * 2, fl, 1.15f);
                    if (!Main.dedServ)
                        Vfx.Soltar(Vfx.PEstrela, new Vector2(x, y), new Vector2(0f, -2f), Veneno, 26f, 16, 0f, 0.92f, 0f, 0.1f);
                }
                if (t > 186) Mudar(Pairar);
                break;
            }
            case Redemoinho:
            {
                // Bufa-de-lobo: incha como um cogumelo-bufa e quica pela arena atrás do jogador; a cada pulo bate no chão,
                // solta uma baforada de esporos e o micélio pega onde ela bateu. Quatro pulos (cinco na fase 3); depois volta
                // a flutuar.
                const int Incha = 30;
                int pulos = Fase == 3 ? 5 : 4;
                int dir = alvo.Center.X > NPC.Center.X ? 1 : -1;
                if (t < Incha)
                {
                    NPC.velocity *= 0.9f;
                    if (t == 2) Tocar("golpe3", 0.9f, -0.5f);
                    if (!Main.dedServ && t % 2 == 0) Vfx.Carga(Nucleo, new Color(150, 255, 200), 140f, 2);
                    if (t == Incha - 1) { NPC.velocity = new Vector2(dir * 6f, -6f); NPC.localAI[1] = 0f; NPC.netUpdate = true; }
                    break;
                }
                NPC.velocity.Y = Math.Min(NPC.velocity.Y + 0.55f, 18f);
                NPC.rotation += NPC.velocity.X * 0.02f;
                float chao = UtilV2.Chao(NPC.Center, 60);
                if (NPC.velocity.Y > 0f && NPC.Bottom.Y + NPC.velocity.Y >= chao)
                {
                    NPC.position.Y = chao - NPC.height;
                    int pulo = (int)NPC.localAI[1] + 1;
                    NPC.localAI[1] = pulo;
                    quique = 10;
                    Tocar("golpe1", 1f, -0.3f + pulo * 0.08f);
                    Tremor(9f);
                    Vector2 pe = new(NPC.Center.X, chao);
                    Infectar(pe.X, pe.Y);
                    Anel(pe - new Vector2(0f, 30f), 10 + Fase * 2, 4.5f * R, 22, 233, Nuvem, Main.rand.NextFloat(), 1.5f);
                    Leque(pe - new Vector2(0f, 40f), alvo.Center, 5, 1.4f, 8f * R, 22, 216 + pulo % 2 * 4, Esporo, 1.2f);
                    if (!Main.dedServ)
                        for (int i = 0; i < 20; i++)
                            Dust.NewDustPerfect(pe + new Vector2(Main.rand.NextFloat(-80f, 80f), -10f), DustID.GlowingMushroom,
                                new Vector2(Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-6f, -1f)), 0, default, 1.6f).noGravity = true;
                    if (pulo >= pulos)
                    {
                        NPC.velocity = new Vector2(0f, -8f);
                        Mudar(Pairar);
                        break;
                    }
                    NPC.velocity = new Vector2(MathHelper.Clamp((alvo.Center.X - NPC.Center.X) / 40f, -11f, 11f) * R, -(13f + Fase));
                    NPC.netUpdate = true;
                }
                if (t > Incha + 420) Mudar(Pairar);
                break;
            }
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaMicelia>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Micelia(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(RainhaMicelia));
}

// Micélio no chão: fica até o fim da luta, fere e passa a Praga de Esporos a quem pisa. O centro fica no chão. ai[0] = largura
public class ProjInfeccao : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    float Largura => Projectile.ai[0] <= 0 ? 112f : Projectile.ai[0];
    float Cresce => Math.Min(1f, Projectile.localAI[0] / 30f) * Math.Min(1f, Projectile.timeLeft / 30f);

    public override void SetDefaults()
    {
        Projectile.width = 96;
        Projectile.height = 18;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 3600;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        Projectile.velocity = Vector2.Zero;
        Projectile.localAI[0]++;
        if (!NPC.AnyNPCs(ModContent.NPCType<RainhaMicelia>()) && Projectile.timeLeft > 30) Projectile.timeLeft = 30;
        Lighting.AddLight(Projectile.Center, 0.1f * Cresce, 0.35f * Cresce, 0.6f * Cresce);
        if (!Main.dedServ && Main.rand.NextBool(8))
        {
            Dust d = Dust.NewDustPerfect(Projectile.Center + new Vector2(Main.rand.NextFloat(-Largura / 2f, Largura / 2f), -4f), DustID.GlowingMushroom,
                new Vector2(0, -0.8f), 0, default, 1f);
            d.noGravity = true;
        }
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Cresce < 0.8f) return false;
        var r = new Rectangle((int)(Projectile.Center.X - Largura / 2f), (int)Projectile.Center.Y - 16, (int)Largura, 20);
        return r.Intersects(targetHitbox);
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info) => target.AddBuff(ModContent.BuffType<PragaDeEsporos>(), 180);

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        float c = Cresce;
        float w = Largura * c;
        Vector2 b = Projectile.Center;
        Color azul = new(90, 190, 255);
        ArteChefe.Linha(b - new Vector2(w / 2f, 2f), b + new Vector2(w / 2f, -2f), azul * (0.35f * c), 10f);
        ArteChefe.Linha(b - new Vector2(w / 2f, 2f), b + new Vector2(w / 2f, -2f), Color.White * (0.4f * c), 3f);
        var rng = new Random(Projectile.whoAmI * 17);
        int n = 4;
        for (int i = 0; i < n; i++)
        {
            float x = (float)(rng.NextDouble() - 0.5) * w;
            int spr = rng.Next(2) == 0 ? 228 + rng.Next(4) : 236 + rng.Next(4);
            Texture2D t = ArteChefe.P(spr);
            float s = (0.7f + (float)rng.NextDouble() * 0.5f) * c;
            Main.spriteBatch.Draw(t, b + new Vector2(x, -t.Height * s * 0.5f) - Main.screenPosition, null, Color.White * c, 0f, t.Size() / 2f, s, SpriteEffects.None, 0f);
        }
        return false;
    }
}

// Cogumelo arremessado em arco: onde bate no chão abre micélio e solta uma nuvem de esporos. ai[0] = sprite
public class ProjCogumelo : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 24;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 240;
        Projectile.tileCollide = true;
    }

    public override void AI()
    {
        Projectile.localAI[0]++;
        Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + 0.25f, 13f);
        Projectile.rotation += 0.15f * Math.Sign(Projectile.velocity.X == 0 ? 1 : Projectile.velocity.X);
        Projectile.tileCollide = Projectile.localAI[0] > 8;
        Lighting.AddLight(Projectile.Center, 0.1f, 0.3f, 0.6f);
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        var src = Projectile.GetSource_FromThis();
        if (RainhaMicelia.ContarMicelio() < 26)
        {
            float y = UtilV2.Chao(Projectile.Center - new Vector2(0, 24f), 12);
            Projectile.NewProjectile(src, new Vector2(Projectile.Center.X, y), Vector2.Zero, ModContent.ProjectileType<ProjInfeccao>(),
                Math.Max(1, Projectile.damage / 2), 0f, Main.myPlayer, 112f);
        }
        for (int i = 0; i < 4; i++)
            Projectile.NewProjectile(src, Projectile.Center - new Vector2(0, 10), new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-4f, -1f)),
                ModContent.ProjectileType<ProjChefe>(), Projectile.damage * 2 / 3, 0f, Main.myPlayer, 233,
                ProjChefe.Fumaca | ProjChefe.Praga | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.4f);
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        Texture2D t = ArteChefe.P((int)Projectile.ai[0]);
        UtilV2.Brilho(Projectile.Center, 22f, new Color(90, 190, 255) * 0.4f);
        Main.spriteBatch.Draw(t, Projectile.Center - Main.screenPosition, null, Color.White, Projectile.rotation, t.Size() / 2f, 1.8f, SpriteEffects.None, 0f);
        return false;
    }
}

// Cogumelo andante: anda até o jogador e estoura em esporos, deixando micélio.
public class CogumeloAndante : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/RainhaMicelia/RainhaMiceliaLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<RainhaMicelia>();
    protected override int Poeira => DustID.GlowingMushroom;
    protected override float EscalaArte => Porte.Lacaio(RainhaMicelia.Esc);

    public override void SetDefaults()
    {
        NPC.width = 42; NPC.height = 50;
        NPC.lifeMax = 1200; NPC.damage = 50; NPC.defense = 18;
        NPC.noGravity = false; NPC.noTileCollide = false; NPC.knockBackResist = 0.4f;
        NPC.HitSound = SoundID.NPCHit1; NPC.DeathSound = SoundID.NPCDeath1;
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
        NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * 3.2f, 0.08f);
        if (NPC.velocity.Y == 0f && (NPC.collideX || p.Bottom.Y < NPC.Top.Y - 40f)) NPC.velocity.Y = -8f;
        if (NPC.Distance(p.Center) < 120f && !Atacando) { Atacando = true; quadroAtaque = 0; }
        if (Main.netMode != NetmodeID.MultiplayerClient && (NPC.Distance(p.Center) < 70f || NPC.ai[2] > 420))
            NPC.StrikeInstantKill();
        Lighting.AddLight(NPC.Center, 0.1f, 0.3f, 0.6f);
    }

    public override void OnKill()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        var src = NPC.GetSource_FromAI();
        for (int i = 0; i < 8; i++)
            Projectile.NewProjectile(src, NPC.Center, (MathHelper.TwoPi * i / 8f).ToRotationVector2() * 5f, ModContent.ProjectileType<ProjChefe>(),
                Escala.Proj(20), 0f, Main.myPlayer, 216 + i % 2 * 4, ProjChefe.Praga | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.1f);
        if (RainhaMicelia.ContarMicelio() < 26)
        {
            float y = UtilV2.Chao(NPC.Center - new Vector2(0, 10f), 12);
            Projectile.NewProjectile(src, new Vector2(NPC.Center.X, y), Vector2.Zero, ModContent.ProjectileType<ProjInfeccao>(), Escala.Proj(14), 0f, Main.myPlayer, 96f);
        }
    }
}
