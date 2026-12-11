using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaMatriarcaDaGeada;

namespace Ruptura.Content.NPCs.Chefes.MatriarcaDaGeada;

// Matriarca da Geada Muda (chefe 19): na neve, depois do Skeletron. Uma loba de gelo que caça em silêncio:
// os golpes dela não fazem som, só o aviso visual entrega o próximo bote. Fase 1 corre e dá botes.
// Fase 2 rasga o chão com espinhos de gelo e uiva sem voz. Fase 3 traz a nevasca (vento que empurra) e o sopro gelado.
// 0.7.4 (pedido do jogador: só somar, sem tirar nada): Geada (o chão vira gelo liso), Mudez (o uivo mudo cala magia e
// invocação por 15 s) e Emboscada (some na nevasca, só os olhos brilham, e arranca de fora da tela, rente ao chão).
[AutoloadBossHead]
public class MatriarcaDaGeada : ChefeBase
{
    const int Correr = 0, Bote = 1, Espinhos = 2, Uivo = 3, Tempestade = 4, Filhotes = 5, Sopro = 6, Investida = 7, Empurrao = 8, Geada = 9, Mudez = 10, Emboscada = 11;
    public const float Esc = 3f;   // três vezes maior (pedido do jogador): uma loba do tamanho de uma casa

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaMatriarcaDaGeada.Colunas;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.7f, 0.35f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : Trans23;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 6000;
    protected override int DanoBase => 38;
    protected override int DefesaBase => 14;
    protected override string NomeTrilha => "chefe19_matriarca";
    protected override int MusicaReserva => MusicID.Boss3;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/MatriarcaDaGeada/MatriarcaDaGeada_Fundo";
    public override Color CorTema => new(170, 230, 255);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraMarGelo>();
    protected override int PoeiraTema => DustID.IceTorch;
    protected override bool VoaSempre => false;
    protected override float Rastro => Estado == Bote && Timer > 16 ? 0.8f : 0f;
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => 1.5f;
    protected override bool PisaNoAr => true;
    protected override float NucleoContato => 0.6f;
    protected override bool GolpeDeCorpo => Estado == Investida && Math.Abs(NPC.velocity.X) > 6f || Estado == Empurrao || Estado == Bote && Timer > 16
        || Estado == Emboscada && Timer >= EmbAtaca && Math.Abs(NPC.velocity.X) > 6f;
    protected override Vector2 Desvio
    {
        get
        {
            var (a, dy) = Fase == 1 ? (CaixaA1, CaixaDy1) : Fase == 2 ? (CaixaA2, CaixaDy2) : (CaixaA3, CaixaDy3);
            return new Vector2(0f, NPC.height / 2f - (dy + a / 2f) * Esc);
        }
    }
    // a boca (de onde saem o sopro e o uivo) e as patas, acompanhando o tamanho dela
    Vector2 Boca => NPC.Center + new Vector2(Face * NPC.width * 0.42f, -NPC.height * 0.18f);
    Vector2 Patas => NPC.Bottom - new Vector2(0f, 12f);
    int Face => NPC.spriteDirection == -1 ? 1 : -1;
    float R => Escala.Ritmo;
    static readonly int Gelo = ProjChefe.Brilho | ProjChefe.Gela | ProjChefe.Cor(2);

    public override void SetDefaults()
    {
        base.SetDefaults();
        Caixa(1);
        // muda: quase não faz barulho quando apanha
        NPC.HitSound = SoundID.NPCHit11;
        NPC.DeathSound = SoundID.NPCDeath7;
        NPC.value = Item.buyPrice(gold: 7);
    }

    void Caixa(int fase)
    {
        Vector2 pe = NPC.Bottom;
        float l = fase == 1 ? CaixaL1 : fase == 2 ? CaixaL2 : CaixaL3;
        float a = fase == 1 ? CaixaA1 : fase == 2 ? CaixaA2 : CaixaA3;
        NPC.width = (int)(l * 0.62f * Esc);
        NPC.height = (int)(a * 0.66f * Esc);
        if (pe != Vector2.Zero) NPC.Bottom = pe;
    }

    protected override Anim IdleDaFase(int f) => f == 1 ? F1Correr : f == 2 ? F2Idle : F3Idle;

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        bool anda = Math.Abs(NPC.velocity.X) > 0.8f;
        Anim idle = Fase == 2 ? F2Idle : Fase == 3 ? F3Idle : F1Correr;
        return (int)Estado switch
        {
            Bote => (F1Bote, 3, false),
            // correndo as patas giram rápido; no deslize ficam quase paradas, travadas no gelo
            Investida => (Fase == 1 ? F1Correr : Fase == 2 ? F2Idle : F3Idle, Deslizando ? 14 : 2, true),
            Empurrao => (Fase == 1 ? F1Correr : Fase == 2 ? F2Idle : F3Idle, 2, true),
            Espinhos => (F2Espinhos, 4, false),
            Tempestade or Sopro => (F3Tempestade, 5, false),
            Uivo => (Fase == 1 ? F1Bote : F2Espinhos, 4, false),
            Geada => (Fase == 1 ? F1Bote : F2Espinhos, 4, false),
            Mudez => (Fase == 1 ? F1Bote : Fase == 2 ? F2Espinhos : F3Tempestade, 4, false),
            Emboscada => (Fase == 1 ? F1Correr : Fase == 2 ? F2Idle : F3Idle, Math.Abs(NPC.velocity.X) > 6f ? 2 : 6, true),
            _ => Fase == 2 ? (F2Idle, anda ? 4 : 8, true) : anda ? (F1Correr, Math.Max(2, 6 - (int)(Math.Abs(NPC.velocity.X) / 2)), true) : (idle, 8, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(10f);
        Caixa(nova);
        if (nova == 3) NPC.defense = DefesaBase - 4;
        ChamarFilhotes(2);
    }

    protected override void AoTransicionar(int t)
    {
        PisoVirtual(Alvo);
        Reaparecer();
        NPC.velocity.X *= 0.9f;
        Nevasca();
        if (t == 1) Tocar("golpe3", 0.5f, -0.5f);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(12f);
            Anel(NPC.Center, 20, 6f, 20, 144, Gelo | ProjChefe.Atravessa, 0f, 1.2f);
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.IceTorch, 0, -3f, 0, default, 1.6f).noGravity = true;
    }

    protected override void AoMorrerAnim(int t)
    {
        PisoVirtual(Alvo);
        NPC.velocity.X *= 0.9f;
        if (t == 1) PararNevasca();
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Snow, Main.rand.NextFloat(-3, 3), -2f, 0, default, 1.5f);
        if (t == DuracaoMorte - 10) Tremor(12f);
    }

    void ChamarFilhotes(int n)
    {
        int tipo = ModContent.NPCType<FilhoteDaGeada>();
        for (int k = 0; k < n; k++)
            Chamar(tipo, 4, Main.rand.NextFloat(0.8f, 1.3f));
    }

    // gigante: pisa no chão imaginário do ChefeBase (não entala nos blocos da neve)
    bool Chao() => PisoVirtual(Alvo);

    // cada arrancada da investida: prepara, corre e desliza (em ticks)
    (int ciclo, int arranca, int fimCorrida) TemposInvestida()
    {
        int arranca = (int)(16 / R), corre = (int)((Fase == 1 ? 24 : 22) / R), desliza = (int)((Fase == 1 ? 36 : 30) / R);
        return (arranca + corre + desliza, arranca, arranca + corre);
    }
    bool Deslizando
    {
        get
        {
            if (Estado != Investida) return false;
            var (ciclo, _, fimCorrida) = TemposInvestida();
            return (int)Timer % ciclo >= fimCorrida;
        }
    }

    // nevasca desde a invocação, como a do Cervoclope: neve grossa de lado, a tela embranquece e o frio pega quem está perto
    bool comecouChuva;
    void Nevasca()
    {
        if (Servidor && !Main.raining) { Main.StartRain(); comecouChuva = true; if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData); }
        Main.windSpeedTarget = NPC.localAI[0] != 0f && Estado == Tempestade ? NPC.localAI[0] * 0.9f : 0.75f * (Main.windSpeedTarget >= 0 ? 1 : -1);
        if (Main.dedServ) return;
        Player eu = Main.LocalPlayer;
        if (!eu.active || eu.dead || eu.Distance(NPC.Center) > 3000f) return;
        float forca = Fase == 3 ? 1f : Fase == 2 ? 0.75f : 0.55f;
        eu.AddBuff(BuffID.Chilled, 30);
        if (Fase >= 2) eu.AddBuff(BuffID.Frostburn, 30);
        Vector2 tela = Main.screenPosition;
        float lado = Main.windSpeedCurrent >= 0 ? 1f : -1f;
        for (int i = 0; i < (int)(10 * forca); i++)
        {
            Vector2 p = tela + new Vector2(lado > 0 ? Main.rand.NextFloat(-200f, Main.screenWidth * 0.6f) : Main.rand.NextFloat(Main.screenWidth * 0.4f, Main.screenWidth + 200f),
                Main.rand.NextFloat(-60f, Main.screenHeight));
            Dust d = Dust.NewDustPerfect(p, DustID.Snow, new Vector2(lado * Main.rand.NextFloat(9f, 16f), Main.rand.NextFloat(1f, 3f)), 60, default, Main.rand.NextFloat(1f, 1.8f));
            d.noGravity = true;
            d.fadeIn = 1.2f;
        }
    }

    void PararNevasca()
    {
        if (Servidor && comecouChuva) { Main.StopRain(); comecouChuva = false; if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData); }
    }

    public override void OnKill() { PararNevasca(); RupturaWorldSystem.Marcar(nameof(MatriarcaDaGeada)); }

    // a tela embranquece com a nevasca
    public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        base.PostDraw(spriteBatch, screenPos, drawColor);
        if (Main.LocalPlayer.Distance(NPC.Center) > 3000f) return;
        float a = Fase == 3 ? 0.2f : Fase == 2 ? 0.14f : 0.09f;
        spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(-20, -20, Main.screenWidth + 40, Main.screenHeight + 40), new Color(200, 225, 255) * a);
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {
        target.AddBuff(BuffID.Frostburn, 240);
        target.AddBuff(BuffID.Chilled, 300);
        if (Estado == Investida || Estado == Empurrao || Estado == Bote || Estado == Emboscada) target.AddBuff(BuffID.Frozen, Fase == 3 ? 50 : 35);
    }

    // fiapos de neve em volta, para a loba ser vista mesmo no meio da nevasca
    void Aura()
    {
        Lighting.AddLight(NPC.Center, 0.35f, 0.55f, 0.75f);
        if (!Main.dedServ && Main.rand.NextBool(3))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Snow, NPC.velocity.X * 0.2f, -0.5f, 120, default, 1.1f).noGravity = true;
    }

    // ---- 0.7.4: Geada, Mudez e Emboscada
    uint geadaFim;          // a placa de gelo ainda está no chão até este tique: não pede outra em cima
    bool sumiu;             // a Emboscada deixou ela intocável: só ela desfaz
    const int EmbSome = 24, EmbOlhos = 92, EmbAtaca = 116;
    const float MudezAbre = 0.42f, MudezAlcance = 1150f;

    // meia largura da tela de quem joga (no servidor dedicado, uma tela comum de celular)
    static float MeiaTela => Main.dedServ ? 620f : Main.screenWidth / (2f * Math.Max(0.5f, Main.GameViewMatrix.Zoom.X));

    // de volta ao normal: visível e machucável (fim da Emboscada, troca de fase ou qualquer saída antes da hora)
    void Reaparecer()
    {
        if (NPC.alpha > 0) NPC.alpha = Math.Max(0, NPC.alpha - 25);
        if (sumiu) { sumiu = false; NPC.dontTakeDamage = false; }
    }

    // o uivo mudo pega quem está dentro do cone, sem bloco no meio; vale para o jogador desta máquina
    void Calar(float ang)
    {
        if (Main.dedServ) return;
        Player p = Main.LocalPlayer;
        if (!p.active || p.dead) return;
        Vector2 boca = Boca, d = p.Center - boca;
        if (d.Length() > MudezAlcance + 20f) return;
        if (Math.Abs(MathHelper.WrapAngle(d.ToRotation() - ang)) > MudezAbre + 0.05f) return;
        if (!Collision.CanHitLine(boca, 1, 1, p.position, p.width, p.height)) return;
        bool novo = !p.HasBuff(ModContent.BuffType<global::Ruptura.Content.NPCs.Chefes.Mudez>());
        p.AddBuff(ModContent.BuffType<global::Ruptura.Content.NPCs.Chefes.Mudez>(), 900);
        if (novo)
            for (int i = 0; i < 18; i++)
                Dust.NewDustPerfect(p.Center + Main.rand.NextVector2Circular(14f, 18f), DustID.IceTorch, Main.rand.NextVector2Circular(2.5f, 2.5f), 0, default, 1.5f).noGravity = true;
    }

    // sumida na nevasca o corpo não encosta em ninguém: só a arrancada machuca
    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => !sumiu && base.CanHitPlayer(target, ref cooldownSlot);

    // os olhos acesos no branco da nevasca, enquanto o corpo está sumido
    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (Estado != Emboscada) return;
        int t = (int)Timer;
        if (t < EmbSome / 2 || t >= EmbOlhos) return;
        if (t % 54 > 49) return;   // pisca
        float k = Math.Min(1f, NPC.alpha / 200f);
        Vector2 o = NPC.Center + new Vector2(Face * NPC.width * 0.3f, -NPC.height * 0.26f);
        Color c = new(150, 230, 255);
        UtilV2.Brilho(o, 70f * k, c * 0.5f);
        for (int l = 0; l < 2; l++)
        {
            Vector2 e = o + new Vector2(-Face * l * 30f, l * 3f);
            Vector2 meio = new(Face * 9f, -2.5f);
            ArteChefe.Linha(e - meio, e + meio, Vfx.Soma(c, 0.8f * k), 10f);
            ArteChefe.Linha(e - meio * 0.8f, e + meio * 0.8f, Color.White * k, 4f);
        }
    }

    protected override void IA(Player alvo)
    {
        Aura();
        Nevasca();
        if (Estado != Emboscada) Reaparecer();
        int t = (int)Timer;
        bool noChao = NoPiso;
        int dir = alvo.Center.X > NPC.Center.X ? 1 : -1;
        if (Estado != Investida) NPC.rotation *= 0.8f;

        if (Estado == Correr && Vector2.Distance(alvo.Center, NPC.Center) > 1500f && Servidor)
        {
            NPC.Center = alvo.Center + new Vector2(-dir * 700f, -400f);
            NPC.velocity = Vector2.Zero;
            NPC.netUpdate = true;
        }

        switch ((int)Estado)
        {
            case Correr:
            {
                Chao();
                float vel = (Fase == 1 ? 5.6f : Fase == 2 ? 6.4f : 7.4f) * R;
                NPC.direction = dir;
                NPC.spriteDirection = -dir;
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * vel, 0.06f);
                if (noChao && alvo.Bottom.Y < NPC.Top.Y - 70f) NPC.velocity.Y = -14f;
                // passos pesados de loba gigante
                if (noChao && Math.Abs(NPC.velocity.X) > 2f && t % 18 == 0)
                {
                    Tremor(2.5f);
                    if (!Main.dedServ)
                        for (int i = 0; i < 6; i++)
                            Dust.NewDustPerfect(Patas + new Vector2(Main.rand.NextFloat(-NPC.width * 0.4f, NPC.width * 0.4f), 0f), DustID.Snow,
                                new Vector2(-NPC.velocity.X * 0.2f + Main.rand.NextFloat(-1.5f, 1.5f), Main.rand.NextFloat(-3f, -1f)), 80, default, 1.6f);
                }
                if (Servidor && noChao && t > (Fase == 1 ? 80 : Fase == 2 ? 60 : 45) / R)
                {
                    int filhotes = UtilV2.Contar(ModContent.NPCType<FilhoteDaGeada>());
                    // golpes novos somados aos de antes: sem Mudez em cima de quem já está calado, sem Geada em cima de gelo
                    int mu = alvo.HasBuff(ModContent.BuffType<global::Ruptura.Content.NPCs.Chefes.Mudez>()) ? Bote : Mudez;
                    int ge = Main.GameUpdateCount < geadaFim ? Investida : Geada;
                    int g = Fase switch
                    {
                        1 => filhotes < 2 ? Sortear(Bote, Uivo, Filhotes, Investida, Empurrao, mu, ge) : Sortear(Bote, Uivo, Investida, Empurrao, mu, ge),
                        2 => filhotes < 2 ? Sortear(Bote, Espinhos, Uivo, Filhotes, Investida, Empurrao, ge, mu, Emboscada) : Sortear(Bote, Espinhos, Uivo, Investida, Empurrao, ge, mu, Emboscada),
                        _ => Sortear(Bote, Espinhos, Tempestade, Sopro, Investida, Empurrao, ge, mu, Emboscada),
                    };
                    NPC.localAI[2] = 0;
                    Mudar(g);
                }
                break;
            }
            case Bote:
            {
                Chao();
                if (t < 16)
                {
                    NPC.velocity.X *= 0.7f;
                    NPC.spriteDirection = -dir;
                    if (t == 3)
                    {
                        Vector2 mira = alvo.Center + alvo.velocity * 22f;
                        Aviso(NPC.Center, Math.Min(900f, Vector2.Distance(mira, NPC.Center) + 120f), (mira - NPC.Center).ToRotation(), 2);
                    }
                }
                else if (t == 16)
                {
                    float dx = alvo.Center.X + alvo.velocity.X * 22f - NPC.Center.X;
                    float alto = Math.Max(0f, NPC.Bottom.Y - alvo.Bottom.Y);
                    NPC.velocity = new Vector2(MathHelper.Clamp(dx / 30f, -20f, 20f) * R, -12f - Math.Min(9f, alto / 30f));
                    NPC.netUpdate = true;
                }
                else if (t > 22 && noChao)
                {
                    Tremor(11f);
                    int n = 7 + Fase * 2;
                    for (int i = 0; i < n; i++)
                    {
                        float a = -MathHelper.PiOver2 + MathHelper.ToRadians(-65 + 130f * i / (n - 1));
                        Atirar(Patas, a.ToRotationVector2() * 10f, 18, 144 + i % 8, Gelo | ProjChefe.Gravidade | ProjChefe.Atravessa, 1.3f);
                    }
                    for (int s2 = -1; s2 <= 1; s2 += 2)
                        for (int k = 0; k < 3; k++)
                            Atirar(Patas, new Vector2(s2 * (5f + k * 2.5f), -1.5f), 18, 144 + k, Gelo | ProjChefe.Gravidade | ProjChefe.Quica | ProjChefe.Atravessa, 1.2f);
                    if (!Main.dedServ)
                        for (int i = 0; i < 30; i++)
                            Dust.NewDustPerfect(Patas + new Vector2(Main.rand.NextFloat(-NPC.width * 0.5f, NPC.width * 0.5f), 0f), DustID.Snow,
                                new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-5f, -1f)), 60, default, 2f);
                    int voltas = Fase == 3 ? 3 : 2;
                    if (NPC.localAI[2] + 1 < voltas && Servidor) { NPC.localAI[2]++; Mudar(Bote, 4); }
                    else Mudar(Correr);
                }
                else if (t > 150) Mudar(Correr);
                break;
            }
            case Espinhos:
            {
                // linhas de espinhos que brotam do chão em direção ao jogador; na fase 3 para os dois lados
                Chao();
                NPC.velocity.X *= 0.85f;
                NPC.spriteDirection = -dir;
                if ((t == 14 || t == 44) && Servidor)
                {
                    Tremor(6f);
                    int lados = Fase == 3 ? 2 : 1;
                    for (int l = 0; l < lados; l++)
                    {
                        int s = l == 0 ? dir : -dir;
                        for (int i = 0; i < 11; i++)
                        {
                            float x = NPC.Center.X + s * (NPC.width * 0.5f + 40f + i * 86f);
                            float y = UtilV2.Chao(new Vector2(x, NPC.Center.Y - 120f));
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(x, y), Vector2.Zero, ModContent.ProjectileType<ProjColuna>(),
                                Escala.Proj(24), 0f, Main.myPlayer, 260f + (i % 2) * 80f, 16 + i * 4, 2);
                        }
                    }
                }
                if (t > 88) Mudar(Correr);
                break;
            }
            case Uivo:
            {
                // uivo sem som: um anel de agulhas que para no ar e depois caça o jogador
                Chao();
                NPC.velocity.X *= 0.85f;
                NPC.spriteDirection = -dir;
                if (!Main.dedServ && t < 20)
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 off = Main.rand.NextVector2CircularEdge(60f + t * 14f, 60f + t * 14f);
                        Dust.NewDustPerfect(NPC.Center + off, DustID.IceTorch, off * 0.01f, 0, default, 1.4f).noGravity = true;
                    }
                if (t == 20 || (Fase >= 2 && t == 44))
                {
                    int n = Fase == 1 ? 14 : 18;
                    Anel(Boca, n, 7f, 18, 144, Gelo | ProjChefe.Para | ProjChefe.Atravessa, t == 20 ? 0f : MathHelper.Pi / n, 1.3f);
                }
                if (t > 80) Mudar(Correr);
                break;
            }
            case Tempestade:
            {
                // nevasca: o vento empurra o jogador e traz agulhas de lado enquanto ela sopra gelo
                Chao();
                NPC.velocity.X *= 0.85f;
                NPC.spriteDirection = -dir;
                float vento = NPC.localAI[0];
                if (t == 4)
                {
                    NPC.localAI[0] = vento = dir > 0 ? -1f : 1f;   // sopra na direção da loba, contra o jogador
                    NPC.netUpdate = true;
                    if (!Main.dedServ && Main.LocalPlayer.active && Main.LocalPlayer.Distance(NPC.Center) < 2000f)
                        EfeitosChefesPlayer.Soprar(Main.LocalPlayer, vento * 0.16f, 260);
                }
                if (t > 6 && t < 170 && t % 6 == 0)
                    Atirar(alvo.Center + new Vector2(-vento * 950f, Main.rand.NextFloat(-420f, 420f)), new Vector2(vento * 11f, Main.rand.NextFloat(-0.6f, 0.6f)), 18,
                        144 + Main.rand.Next(8), Gelo | ProjChefe.Atravessa, 1.1f);
                if (t > 30 && t < 80 && t % 3 == 0)
                {
                    Vector2 boca = Boca;
                    float a = (alvo.Center - boca).ToRotation() + MathHelper.ToRadians(Main.rand.NextFloat(-9f, 9f));
                    Atirar(boca, a.ToRotationVector2() * 12f, 18, 144 + Main.rand.Next(8), Gelo | ProjChefe.Atravessa, 1f);
                }
                if (t > 100) Mudar(Correr);
                break;
            }
            case Sopro:
            {
                // sopro que varre: começa de um lado do jogador e cruza até o outro
                Chao();
                NPC.velocity.X *= 0.85f;
                NPC.spriteDirection = -dir;
                if (t == 10) { NPC.localAI[0] = (alvo.Center - NPC.Center).ToRotation(); NPC.netUpdate = true; }
                if (t > 20 && t < 84 && t % 2 == 0)
                {
                    float varre = MathHelper.ToRadians(-34f + 68f * (t - 20) / 64f) * (dir > 0 ? 1 : -1);
                    Vector2 boca = Boca;
                    Atirar(boca, (NPC.localAI[0] + varre).ToRotationVector2() * 13f, 18, 144 + (t / 2) % 8, Gelo | ProjChefe.Atravessa, 1.1f);
                }
                if (t > 96) Mudar(Correr);
                break;
            }
            case Investida:
            {
                // investida rasteira: encolhe, escolhe o lado do jogador e arranca só na horizontal, pelo chão, várias vezes seguidas.
                // No fim de cada arrancada as patas não seguram e ela desliza como em gelo liso. Parede alta à frente interrompe.
                Chao();
                var (ciclo, arranca, fimCorrida) = TemposInvestida();
                int k = t % ciclo;
                int vezes = Fase == 1 ? 2 : Fase == 2 ? 3 : 4;
                float lado = NPC.localAI[1] == 0f ? dir : NPC.localAI[1];
                if (k < arranca)
                {
                    NPC.velocity.X *= 0.8f;
                    NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.25f);
                    if (k <= 2) NPC.spriteDirection = -dir;
                    if (k == 2)
                    {
                        NPC.localAI[1] = lado = dir;
                        Aviso(new Vector2(NPC.Center.X, NPC.Bottom.Y - NPC.height * 0.35f), 1300f, dir > 0 ? 0f : MathHelper.Pi, 2);
                        NPC.netUpdate = true;
                    }
                    // raspa as patas antes de arrancar
                    if (!Main.dedServ && k > 2 && k % 3 == 0)
                        Dust.NewDustPerfect(Patas + new Vector2(-lado * NPC.width * 0.3f, 0f), DustID.Snow, new Vector2(-lado * Main.rand.NextFloat(3f, 7f), Main.rand.NextFloat(-3f, -1f)), 60, default, 1.7f);
                }
                else
                {
                    bool correndo = k < fimCorrida;
                    if (k == arranca) { Tocar("golpe2", 0.6f, -0.3f); Tremor(4f); }
                    if (correndo) NPC.velocity.X = lado * (19f + Fase * 2f) * R;
                    else NPC.velocity.X *= 0.955f;   // gelo liso: perde velocidade devagar
                    NPC.spriteDirection = -(int)lado;
                    // inclina para trás enquanto escorrega, com as patas travadas
                    NPC.rotation = MathHelper.Lerp(NPC.rotation, correndo ? 0f : -lado * 0.09f * Math.Min(1f, Math.Abs(NPC.velocity.X) / 12f), 0.2f);
                    if (Math.Abs(NPC.velocity.X) > 3f && ParedeAFrente((int)lado))
                    {
                        // bateu na parede: para na hora, quica um pouco e espalha neve
                        NPC.velocity.X = -lado * 3f;
                        Tremor(9f);
                        Tocar("golpe3", 0.7f, -0.2f);
                        for (int n = 0; n < 8; n++)
                            Atirar(new Vector2(NPC.Center.X + lado * NPC.width * 0.45f, NPC.Center.Y), new Vector2(-lado * Main.rand.NextFloat(2f, 7f), Main.rand.NextFloat(-8f, -3f)),
                                18, 144 + n % 8, Gelo | ProjChefe.Gravidade | ProjChefe.Atravessa, 1.1f);
                        if (Servidor) { Timer = t - k + ciclo - 1; NPC.netUpdate = true; }
                    }
                    if (correndo && t % 5 == 0)
                        Atirar(new Vector2(NPC.Center.X - lado * NPC.width * 0.3f, NPC.Bottom.Y - Main.rand.NextFloat(20f, NPC.height * 0.8f)), new Vector2(-lado * 1.2f, Main.rand.NextFloat(-1.5f, 0.5f)),
                            18, 144 + t % 8, Gelo | ProjChefe.Atravessa | ProjChefe.Para, 1.1f);
                    if (!Main.dedServ && Math.Abs(NPC.velocity.X) > 2.5f)
                    {
                        // rastro de neve e lascas de gelo saindo das patas; mais forte no deslize
                        int n = correndo ? 2 : 4;
                        for (int q = 0; q < n; q++)
                            Dust.NewDustPerfect(Patas + new Vector2(lado * Main.rand.NextFloat(-NPC.width * 0.1f, NPC.width * 0.45f), Main.rand.NextFloat(-6f, 2f)), correndo ? DustID.Snow : DustID.IceTorch,
                                new Vector2(lado * Main.rand.NextFloat(1f, 5f) * (correndo ? -1f : 1f), Main.rand.NextFloat(-4f, -0.5f)), 60, default, correndo ? 1.6f : 1.9f).noGravity = !correndo;
                        if (!correndo && t % 3 == 0)
                            Vfx.Soltar(Vfx.PFaisca, Patas + new Vector2(lado * NPC.width * 0.4f, -4f), new Vector2(lado * Main.rand.NextFloat(2f, 6f), Main.rand.NextFloat(-3f, -1f)),
                                new Color(200, 240, 255), 26f, 14, 0f, 0.92f);
                    }
                }
                if (t >= ciclo * vezes) { NPC.rotation = 0f; NPC.localAI[1] = 0f; Mudar(Correr); }
                break;
            }
            case Empurrao:
            {
                // empurrão do Escudo de Cthulhu: uma arrancada curta e rapidíssima; se pegar o jogador, arremessa ele longe
                Chao();
                if (t < 18)
                {
                    NPC.velocity.X *= 0.75f;
                    NPC.spriteDirection = -dir;
                    if (t == 4) { NPC.localAI[1] = dir; Aviso(NPC.Center, 700f, dir > 0 ? 0f : MathHelper.Pi, 2); NPC.netUpdate = true; }
                    if (!Main.dedServ && t % 3 == 0)
                        Dust.NewDustPerfect(NPC.Center + new Vector2(-NPC.localAI[1] * NPC.width * 0.4f, 0f), DustID.IceTorch, new Vector2(-NPC.localAI[1] * 3f, -1f), 0, default, 1.6f).noGravity = true;
                }
                else if (t < 34)
                {
                    NPC.velocity.X = NPC.localAI[1] * (24f + Fase * 2f) * R;
                    if (t == 18) { Tocar("golpe1", 0.8f, 0.2f); Tremor(5f); }
                    if (ParedeAFrente((int)NPC.localAI[1]))
                    {
                        // parede alta: a arrancada acaba ali
                        NPC.velocity.X = -NPC.localAI[1] * 4f;
                        Tremor(8f);
                        Mudar(Correr);
                        break;
                    }
                    if (alvo.active && !alvo.dead && alvo.Hitbox.Intersects(NPC.Hitbox))
                    {
                        // bate e quica para trás como o escudo; o jogador voa longe
                        if (Main.netMode == NetmodeID.SinglePlayer || alvo.whoAmI == Main.myPlayer)
                            alvo.velocity = new Vector2(NPC.localAI[1] * (15f + Fase * 2f), -8f);
                        alvo.AddBuff(BuffID.Chilled, 240);
                        NPC.velocity.X = -NPC.localAI[1] * 9f;
                        Tremor(12f);
                        Tocar("golpe3", 1f, -0.2f);
                        for (int i = 0; i < 12; i++)
                            Atirar(alvo.Center, Main.rand.NextVector2CircularEdge(7f, 7f), 18, 144 + i % 8, Gelo | ProjChefe.Atravessa, 1.1f);
                        Mudar(Correr);
                        break;
                    }
                }
                else
                {
                    NPC.velocity.X *= 0.85f;
                    if (t == 34)
                        for (int i = 0; i < 6; i++)
                            Atirar(Boca, new Vector2(NPC.localAI[1] * (6f + i), -2f - i * 0.6f), 18, 144 + i, Gelo | ProjChefe.Gravidade | ProjChefe.Atravessa, 1.2f);
                    if (t > 50)
                    {
                        int vezes = Fase == 3 ? 3 : 2;
                        if (NPC.localAI[2] + 1 < vezes && Servidor) { NPC.localAI[2]++; Mudar(Empurrao, 2); }
                        else Mudar(Correr);
                    }
                }
                break;
            }
            case Filhotes:
            {
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t == 10) ChamarFilhotes(2);
                if (t > 36) Mudar(Correr);
                break;
            }
            case Geada:
            {
                // crava as patas e a geada corre pelo chão: tudo entre ela e o jogador vira gelo liso por alguns segundos.
                // Quem pisa escorrega (patins de gelo seguram). Na fase 3 ela emenda a investida em cima do gelo.
                Chao();
                NPC.velocity.X *= 0.8f;
                NPC.spriteDirection = -dir;
                if (!Main.dedServ && t < 26 && t % 2 == 0)
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 off = new(Main.rand.NextFloat(-1f, 1f) * (120f + (26 - t) * 12f), Main.rand.NextFloat(-30f, 4f));
                        Dust.NewDustPerfect(Patas + off, DustID.IceTorch, -off * 0.05f, 0, default, 1.5f).noGravity = true;
                    }
                if (t == 26)
                {
                    Tremor(9f);
                    Vfx.Choque(Patas, new Color(190, 235, 255), 320f, 24, 2);
                    Vfx.Clarao(new Color(210, 240, 255), 0.22f);
                    if (Servidor)
                    {
                        float meio = (NPC.Center.X + alvo.Center.X) / 2f;
                        float raio = MathHelper.Clamp(Math.Abs(alvo.Center.X - NPC.Center.X) / 2f + 520f, 700f, 1400f);
                        float y = UtilV2.Chao(new Vector2(alvo.Center.X, alvo.Bottom.Y - 24f), 40);
                        int dur = Fase == 1 ? 420 : Fase == 2 ? 510 : 600;
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(meio, y), Vector2.Zero, ModContent.ProjectileType<ProjFenda>(),
                            0, 0f, Main.myPlayer, raio, dur, AjudaV3.Pacote(2, -1, 5 * 2));
                        geadaFim = Main.GameUpdateCount + (uint)dur;
                    }
                    // o golpe em si: lascas rasteiras quicando para os dois lados
                    for (int s2 = -1; s2 <= 1; s2 += 2)
                        for (int k = 0; k < 3 + Fase; k++)
                            Atirar(Patas, new Vector2(s2 * (4f + k * 2.2f), -1f - k * 0.4f), 18, 144 + k % 8, Gelo | ProjChefe.Gravidade | ProjChefe.Quica | ProjChefe.Atravessa, 1.1f);
                }
                if (t > 56) Mudar(Fase == 3 ? Investida : Correr);
                break;
            }
            case Mudez:
            {
                // uivo mudo: ergue a cabeça e solta um cone de ar gelado sem som nenhum. Quem fica dentro (sem bloco no meio)
                // perde magia e invocação por 15 s. As bordas do cone ficam marcadas antes; dá para pular por cima ou ir para trás dela.
                Chao();
                NPC.velocity.X *= 0.85f;
                if (t <= 6) NPC.spriteDirection = -dir;
                if (t == 6) { NPC.localAI[0] = (alvo.Center - Boca).ToRotation(); NPC.netUpdate = true; }
                float ang = NPC.localAI[0];
                if (t == 8)
                {
                    Aviso(Boca, MudezAlcance, ang - MudezAbre, 2);
                    Aviso(Boca, MudezAlcance, ang + MudezAbre, 2);
                }
                // o ar frio é puxado para a boca antes do uivo
                if (!Main.dedServ && t > 8 && t < 46)
                    for (int i = 0; i < 2; i++)
                    {
                        float a = ang + Main.rand.NextFloat(-MudezAbre, MudezAbre);
                        Vector2 de = Boca + a.ToRotationVector2() * Main.rand.NextFloat(200f, 520f);
                        Dust.NewDustPerfect(de, DustID.IceTorch, (Boca - de) / 24f, 0, default, 1.4f).noGravity = true;
                    }
                if (t == 46)
                {
                    Tremor(5f);
                    Vfx.Clarao(new Color(200, 235, 255), 0.3f);
                    Vector2 frente = ang.ToRotationVector2();
                    for (int k = 1; k <= 6; k++)
                        Vfx.Choque(Boca + frente * k * 170f, new Color(190, 230, 255), 40f + k * 28f, 16 + k * 3, 1);
                    Leque(Boca, Boca + frente * 100f, 5 + Fase * 2, MudezAbre * 2f, 9f, 16, 144, Gelo | ProjChefe.Atravessa, 1.1f);
                }
                // a onda leva uns tiques para cruzar o cone
                if (t >= 46 && t <= 58 && t % 3 == 1) Calar(ang);
                if (!Main.dedServ && t > 46 && t < 70)
                    for (int i = 0; i < 4; i++)
                    {
                        float a = ang + Main.rand.NextFloat(-MudezAbre, MudezAbre);
                        Dust d = Dust.NewDustPerfect(Boca + a.ToRotationVector2() * Main.rand.NextFloat(20f, 80f), DustID.Snow, a.ToRotationVector2() * Main.rand.NextFloat(12f, 20f), 60, default, 1.6f);
                        d.noGravity = true;
                    }
                if (t > 84) Mudar(Correr);
                break;
            }
            case Emboscada:
            {
                // some na nevasca e só os olhos ficam acesos na beira da tela; depois os olhos apagam, ela vai para fora da tela
                // e arranca rente ao chão, só na horizontal (parede alta para a corrida). Fase 2: duas vezes; fase 3: três, com olhos que trocam de lado.
                Chao();
                float lado = NPC.localAI[1];
                if (t < EmbSome)
                {
                    NPC.velocity.X *= 0.85f;
                    NPC.alpha = Math.Min(255, t * 11);
                    if (!Main.dedServ && t < 14)
                        for (int i = 0; i < 4; i++)
                            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Snow, Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-3f, 1f), 40, default, 2f);
                }
                else if (t < EmbAtaca)
                {
                    NPC.alpha = 255;
                    if (!sumiu) { sumiu = true; NPC.dontTakeDamage = true; }
                    float meia = MeiaTela;
                    if (t == EmbSome && Servidor)
                    {
                        NPC.localAI[1] = lado = Main.rand.NextBool() ? 1f : -1f;
                        NPC.Center = new Vector2(alvo.Center.X + lado * meia * 0.82f, NPC.Center.Y);
                        NPC.velocity.X = 0f;
                        NPC.netUpdate = true;
                    }
                    // fase 3: os olhos somem de um lado e acendem do outro
                    if (Fase == 3 && t == EmbSome + 38 && Servidor)
                    {
                        NPC.localAI[1] = lado = -lado;
                        NPC.Center = new Vector2(alvo.Center.X + lado * meia * 0.82f, NPC.Center.Y);
                        NPC.netUpdate = true;
                    }
                    // espreita na beira da tela, acompanhando o jogador; depois recua para fora dela
                    float quer = t < EmbOlhos ? meia * 0.82f : meia + NPC.width * 0.5f + 140f;
                    float x = alvo.Center.X + lado * quer;
                    NPC.velocity.X = MathHelper.Clamp((x - NPC.Center.X) * 0.12f, -16f, 16f);
                    NPC.spriteDirection = lado > 0 ? 1 : -1;   // de frente para o jogador
                    if (t == EmbOlhos + 6)
                        Aviso(new Vector2(alvo.Center.X + lado * (meia + 60f), NPC.Bottom.Y - NPC.height * 0.35f), meia * 2f + 120f, lado > 0 ? MathHelper.Pi : 0f, 2);
                    // neve levantando na beira da tela, do lado de onde ela vem
                    if (!Main.dedServ && t > EmbOlhos && t % 2 == 0)
                        Dust.NewDustPerfect(new Vector2(alvo.Center.X + lado * meia * Main.rand.NextFloat(0.85f, 1f), NPC.Bottom.Y - Main.rand.NextFloat(0f, 40f)), DustID.Snow,
                            new Vector2(-lado * Main.rand.NextFloat(3f, 8f), Main.rand.NextFloat(-3f, -1f)), 40, default, 1.8f);
                }
                else
                {
                    Reaparecer();
                    NPC.alpha = Math.Max(0, NPC.alpha - 30);
                    int k = t - EmbAtaca;
                    int vai = -(int)lado;
                    NPC.spriteDirection = -vai;
                    if (k == 0) Tremor(4f);
                    if (k < 46)
                    {
                        NPC.velocity.X = vai * (22f + Fase * 2f) * R;
                        if (ParedeAFrente(vai))
                        {
                            NPC.velocity.X = -vai * 3f;
                            Tremor(9f);
                            for (int n = 0; n < 8; n++)
                                Atirar(new Vector2(NPC.Center.X + vai * NPC.width * 0.45f, NPC.Center.Y), new Vector2(-vai * Main.rand.NextFloat(2f, 7f), Main.rand.NextFloat(-8f, -3f)),
                                    18, 144 + n % 8, Gelo | ProjChefe.Gravidade | ProjChefe.Atravessa, 1.1f);
                            if (Servidor) { Timer = EmbAtaca + 46; NPC.netUpdate = true; }
                        }
                        if (t % 5 == 0)
                            Atirar(new Vector2(NPC.Center.X - vai * NPC.width * 0.3f, NPC.Bottom.Y - Main.rand.NextFloat(20f, NPC.height * 0.8f)), new Vector2(-vai * 1.2f, Main.rand.NextFloat(-1.5f, 0.5f)),
                                18, 144 + t % 8, Gelo | ProjChefe.Atravessa | ProjChefe.Para, 1.1f);
                    }
                    else NPC.velocity.X *= 0.95f;   // escorrega no fim
                    if (!Main.dedServ && Math.Abs(NPC.velocity.X) > 2.5f)
                        for (int q = 0; q < 3; q++)
                            Dust.NewDustPerfect(Patas + new Vector2(Main.rand.NextFloat(-NPC.width * 0.4f, NPC.width * 0.4f), Main.rand.NextFloat(-6f, 2f)), DustID.Snow,
                                new Vector2(-vai * Main.rand.NextFloat(1f, 5f), Main.rand.NextFloat(-4f, -0.5f)), 60, default, 1.6f);
                    if (k > 76)
                    {
                        int voltas = Fase == 3 ? 3 : 2;
                        NPC.localAI[1] = 0f;
                        if (NPC.localAI[2] + 1 < voltas && Servidor) { NPC.localAI[2]++; Mudar(Emboscada); }
                        else Mudar(Correr);
                    }
                }
                break;
            }
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaMatriarca>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Matriarca()) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

}

// Filhote da geada: corre atrás do jogador; a mordida gela e deixa lento.
public class FilhoteDaGeada : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/MatriarcaDaGeada/MatriarcaDaGeadaLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<MatriarcaDaGeada>();
    protected override int Poeira => DustID.IceTorch;

    public override void SetDefaults()
    {
        NPC.width = 32; NPC.height = 28;
        NPC.lifeMax = 150; NPC.damage = 20; NPC.defense = 6;
        NPC.knockBackResist = 0.5f;
        NPC.HitSound = SoundID.NPCHit11; NPC.DeathSound = SoundID.NPCDeath7;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest();
        Player p = Main.player[NPC.target];
        int dir = p.Center.X > NPC.Center.X ? 1 : -1;
        float vel = 4.4f * Math.Max(0.8f, NPC.ai[1]);
        if (NPC.velocity.Y == 0f) NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * vel, 0.08f);
        if (NPC.velocity.Y == 0f && (NPC.collideX || p.Bottom.Y < NPC.Top.Y - 60f)) NPC.velocity.Y = -7.5f;
        NPC.spriteDirection = -dir;
        Atacando = Math.Abs(p.Center.X - NPC.Center.X) < 70f;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {
        target.AddBuff(BuffID.Chilled, 180);
        target.AddBuff(BuffID.Frostburn, 120);
    }
}
