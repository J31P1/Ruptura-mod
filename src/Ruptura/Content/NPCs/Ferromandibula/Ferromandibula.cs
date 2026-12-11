using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Common.Historia;
using Ruptura.Common.UI;
using Ruptura.Content.Items.Materials;
using Ruptura.Content.Items.Weapons;
using Ruptura.Content.Projectiles;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Ferromandibula;

// Ferromandíbula, primeiro chefe do Ruptura (antes do Olho de Cthulhu).
// Fase 1: persegue, investe, cospe parafusos em leque e, de perto, abre a mandíbula num lança-chamas que varre atrás
// do jogador. Fase 2 (abaixo de 50% da vida): perde a carapaça, fica mais rápida, investe duas vezes seguidas, cospe
// mais parafusos e anda enquanto solta fogo.
// Decisões aleatórias só no servidor (ou no jogo solo), com netUpdate para sincronizar.
[AutoloadBossHead]
public class Ferromandibula : ModNPC
{
    private const int Andar = 0, Preparar = 1, Investir = 2, Cuspir = 3, Rugir = 4, Morrendo = 5, Apresentar = 6, Chamas = 7;
    private const int AvisoChamas = 34;
    private int DuraChamas => Fase2 ? 110 : 84;
    float mira;             // para onde o lança-chamas aponta (só quem cria os projéteis usa)
    int semChamas;          // ataques seguidos sem lança-chamas
    bool falaPronta, falaMostrada, morteMostrada;
    string[] falaEntrada = System.Array.Empty<string>();
    static readonly Color CorFala = new(200, 120, 70);

    // Folha em grade: 8 quadros por linha, 252x160 cada. Cada animação começa no início de uma linha.
    private const int Colunas = 8, QuadroL = 252, QuadroA = 160;
    private const int AnimAndar = 0, AnimParado = 8, AnimPreparar = 16, AnimInvestir = 24, AnimCuspir = 32,
        AnimRugido = 40, AnimAndar2 = 56, AnimInvestir2 = 64, AnimCuspir2 = 72, AnimMorte = 80;
    private const int DuracaoRugido = 64, DuracaoMorte = 96;

    private ref float Estado => ref NPC.ai[0];
    private ref float Timer => ref NPC.ai[1];
    private ref float Investidas => ref NPC.ai[2];
    private bool Fase2 => NPC.ai[3] == 1f;

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 12;
        NPCID.Sets.MPAllowedEnemies[Type] = true;
        NPCID.Sets.BossBestiaryPriority.Add(Type);
    }

    public override void SetDefaults()
    {
        NPC.width = 150;
        NPC.height = 120;
        NPC.damage = 18;
        NPC.defense = 8;
        NPC.lifeMax = 2400;
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath14;
        NPC.knockBackResist = 0f;
        NPC.value = Item.buyPrice(gold: 2);
        NPC.boss = true;
        NPC.npcSlots = 10f;
        NPC.aiStyle = -1;
        // 0.8.0m: tema próprio no pacote de músicas (sem o pacote, continua a Boss 1 do jogo)
        if (!Main.dedServ)
            Music = global::Ruptura.Common.Musica.Trilha.Slot("chefe01_ferromandibula", MusicID.Boss1);
        try { NPC.BossBar = ModContent.GetInstance<global::Ruptura.Content.NPCs.Chefes.BarraMecanico>(); } catch (System.Exception) { }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        // no Expert e no Mestre tudo vem na bolsa
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<global::Ruptura.Content.NPCs.Chefes.Itens.BolsaFerromandibula>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Regras(false))
            normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    // saque da Ferromandíbula (também usado pela bolsa): sucata, a faca, minério e material da origem, uma arma e um equipamento
    public static System.Collections.Generic.List<IItemDropRule> Regras(bool bolsa)
    {
        var l = new System.Collections.Generic.List<IItemDropRule>();
        l.Add(ItemDropRule.Common(ModContent.ItemType<SucataViva>(), 1, bolsa ? 12 : 8, bolsa ? 20 : 14));
        l.Add(ItemDropRule.Common(ModContent.ItemType<FacaDeFerrugem>()));
        var armas = new System.Collections.Generic.List<int>();
        var equip = new System.Collections.Generic.List<int>();
        foreach (var it in global::Ruptura.Content.Gerados.Registro.Itens)
        {
            var d = it.D;
            if (d.Origem != global::Ruptura.Content.Gerados.Origem.Ferromandibula) continue;
            if (d.Tipo == global::Ruptura.Content.Gerados.Tipo.Arma && d.Nivel < 2) armas.Add(it.Type);
            else if (d.Tipo == global::Ruptura.Content.Gerados.Tipo.Acessorio) equip.Add(it.Type);
        }
        int minerio = global::Ruptura.Content.Gerados.Registro.ItemDaOrigem(global::Ruptura.Content.Gerados.Origem.Ferromandibula, global::Ruptura.Content.Gerados.Tipo.Minerio);
        int material = global::Ruptura.Content.Gerados.Registro.ItemDaOrigem(global::Ruptura.Content.Gerados.Origem.Ferromandibula, global::Ruptura.Content.Gerados.Tipo.Material);
        if (minerio > 0) l.Add(ItemDropRule.Common(minerio, 1, bolsa ? 28 : 20, bolsa ? 45 : 35));
        if (material > 0) l.Add(ItemDropRule.Common(material, 1, bolsa ? 9 : 6, bolsa ? 16 : 12));
        if (armas.Count > 0) l.Add(ItemDropRule.OneFromOptions(1, armas.ToArray()));
        if (equip.Count > 0) l.Add(ItemDropRule.OneFromOptions(bolsa ? 1 : 2, equip.ToArray()));
        return l;
    }

    public override void OnKill()
    {
        NPC.SetEventFlagCleared(ref RupturaWorldSystem.DownedFerromandibula, -1);
    }

    public override void BossLoot(ref int potionType, ref int potionStack, ref int heartStack)
    {
        potionType = ItemID.LesserHealingPotion;
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.BossNoCheese;
        return Estado != Apresentar && Estado != Morrendo;
    }

    // A morte toca a animação de desmontar antes do loot. Na primeira chamada o chefe fica com 1 de vida e invulnerável.
    public override bool CheckDead()
    {
        if (Estado != Morrendo)
        {
            Estado = Morrendo;
            Timer = -Dialogo.Duracao(FalasChefes.Morte("Ferromandibula"));
            NPC.life = 1;
            NPC.damage = 0;
            NPC.dontTakeDamage = true;
            NPC.netUpdate = true;
            return false;
        }
        return true;
    }

    public override void AI()
    {
        if (Estado == Morrendo && Timer < 0)
        {
            Timer++;
            NPC.velocity.X *= 0.9f;
            if (!morteMostrada) { morteMostrada = true; Dialogo.Iniciar(NPC, NPC.TypeName, CorFala, FalasChefes.Morte("Ferromandibula")); }
            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(4))
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Iron, Main.rand.NextFloat(-1, 1), -1.5f, 0, default, 1.2f);
            return;
        }
        if (Estado == Morrendo)
        {
            Timer++;
            NPC.velocity.X *= 0.9f;
            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(3))
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Torch, Main.rand.NextFloat(-2, 2), -2f, 0, default, 1.3f);
            if (Timer == 1 || Timer == 48)
                SoundEngine.PlaySound(SoundID.NPCDeath14, NPC.Center);
            if (Timer >= DuracaoMorte && Main.netMode != NetmodeID.MultiplayerClient)
            {
                NPC.life = 0;
                NPC.HitEffect();
                NPC.checkDead();
            }
            return;
        }

        if (NPC.target < 0 || NPC.target == 255 || Main.player[NPC.target].dead || !Main.player[NPC.target].active)
            NPC.TargetClosest();
        Player alvo = Main.player[NPC.target];

        // Sem ninguém vivo por perto: afunda no chão e some.
        if (alvo.dead || !alvo.active || NPC.Distance(alvo.Center) > 4000f)
        {
            NPC.noTileCollide = true;
            NPC.velocity.Y = 8f;
            NPC.EncourageDespawn(10);
            return;
        }
        NPC.noTileCollide = false;

        // apresentação: só na primeira vez, antes do primeiro passo
        if (!falaPronta)
        {
            falaPronta = true;
            falaEntrada = FalasChefes.Entrada("Ferromandibula");
            if (falaEntrada.Length > 0 && Estado == Andar && Timer == 0 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                Estado = Apresentar;
                NPC.netUpdate = true;
            }
        }
        if (Estado == Apresentar)
        {
            Timer++;
            NPC.dontTakeDamage = true;
            NPC.velocity.X *= 0.85f;
            if (!falaMostrada) { falaMostrada = true; Dialogo.Iniciar(NPC, NPC.TypeName, CorFala, falaEntrada); }
            if (Timer >= Dialogo.Duracao(falaEntrada) + 10 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                NPC.dontTakeDamage = false;
                SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                Estado = Andar;
                Timer = 0;
                NPC.netUpdate = true;
            }
            return;
        }

        // Entrada na fase 2.
        if (!Fase2 && NPC.life < NPC.lifeMax / 2 && Main.netMode != NetmodeID.MultiplayerClient)
        {
            NPC.ai[3] = 1f;
            NPC.defense = 2;
            Estado = Rugir;
            Timer = 0;
            NPC.netUpdate = true;
        }
        if (Fase2 && NPC.localAI[0] == 0f)
        {
            NPC.localAI[0] = 1f;
            SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            Dialogo.Iniciar(NPC, NPC.TypeName, CorFala, FalasChefes.Fase("Ferromandibula", 2));
            for (int i = 0; i < 30; i++)
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Iron, Main.rand.NextFloat(-6, 6), Main.rand.NextFloat(-6, 2), 0, default, 1.5f);
        }

        float velocidade = Fase2 ? 5.2f : 3.6f;
        bool noChao = NPC.velocity.Y == 0f;
        Timer++;
        Chacoalhar(noChao);

        switch ((int)Estado)
        {
            case Andar:
            {
                NPC.direction = alvo.Center.X > NPC.Center.X ? 1 : -1;
                NPC.spriteDirection = -NPC.direction; // o sprite olha para a direita
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, NPC.direction * velocidade, 0.08f);
                if (noChao && (NPC.collideX || alvo.Bottom.Y < NPC.Top.Y - 120f))
                    NPC.velocity.Y = alvo.Bottom.Y < NPC.Top.Y - 120f ? -11f : -8f;
                if (Timer >= (Fase2 ? 110 : 160) && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // de perto o lança-chamas entra no sorteio (e não passa de três ataques sem aparecer); de longe, parafusos ou investida
                    float dx = System.Math.Abs(alvo.Center.X - NPC.Center.X), dy = System.Math.Abs(alvo.Center.Y - NPC.Center.Y);
                    bool perto = dx < 560f && dy < 280f;
                    if (perto && (semChamas >= 3 || Main.rand.NextBool(Fase2 ? 2 : 3)))
                    {
                        Estado = Chamas;
                        semChamas = 0;
                    }
                    else
                    {
                        Estado = Main.rand.NextBool(Fase2 ? 2 : 3) ? Cuspir : Preparar;
                        semChamas++;
                    }
                    Timer = 0;
                    Investidas = 0;
                    NPC.netUpdate = true;
                }
                break;
            }
            case Preparar:
            {
                NPC.velocity.X *= 0.85f;
                NPC.direction = alvo.Center.X > NPC.Center.X ? 1 : -1;
                NPC.spriteDirection = -NPC.direction; // o sprite olha para a direita
                if (Main.rand.NextBool(2))
                    Dust.NewDust(NPC.BottomLeft - new Vector2(0, 6), NPC.width, 6, DustID.Smoke, 0, -1f);
                if (Timer >= (Fase2 ? 28 : 40))
                {
                    Estado = Investir;
                    Timer = 0;
                    NPC.velocity.X = NPC.direction * (Fase2 ? 15f : 12f);
                    if (noChao)
                        NPC.velocity.Y = -4f;
                    SoundEngine.PlaySound(SoundID.Item74, NPC.Center);
                    NPC.netUpdate = true;
                }
                break;
            }
            case Investir:
            {
                if (Main.rand.NextBool(2))
                    Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Iron, -NPC.velocity.X * 0.3f, 0);
                if (Timer >= 45 || (NPC.collideX && Timer > 8))
                {
                    Investidas++;
                    bool deNovo = Fase2 && Investidas < 2;
                    Estado = deNovo ? Preparar : Andar;
                    Timer = 0;
                    NPC.netUpdate = true;
                }
                break;
            }
            case Rugir:
            {
                NPC.velocity.X *= 0.8f;
                if (Timer >= DuracaoRugido && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Estado = Andar;
                    Timer = 0;
                    NPC.netUpdate = true;
                }
                break;
            }
            case Chamas:
            {
                // lança-chamas: para, abre a mandíbula soltando fumaça (o aviso) e varre o fogo atrás do jogador.
                // A mira vira devagar: dá para escapar pulando por cima do jato ou passando para as costas dela.
                bool soprando = Timer > AvisoChamas;
                NPC.velocity.X = Fase2 && soprando ? MathHelper.Lerp(NPC.velocity.X, NPC.direction * 1.5f, 0.1f) : NPC.velocity.X * 0.85f;
                Vector2 boca = NPC.Center + new Vector2(NPC.direction * 66f, 10f);
                float frente = NPC.direction == 1 ? 0f : MathHelper.Pi;
                if (!soprando)
                {
                    NPC.direction = alvo.Center.X > NPC.Center.X ? 1 : -1;
                    NPC.spriteDirection = -NPC.direction;
                    mira = (alvo.Center - boca).ToRotation();
                    if (Timer == 1) SoundEngine.PlaySound(SoundID.Item13, boca);
                    if (Main.netMode != NetmodeID.Server)
                    {
                        Dust.NewDustPerfect(boca + Main.rand.NextVector2Circular(10f, 8f), DustID.Smoke, new Vector2(NPC.direction * Main.rand.NextFloat(0.5f, 2f), Main.rand.NextFloat(-2f, -0.5f)), 80, default, 1.5f);
                        if (Timer > 14 && Main.rand.NextBool(2))
                            Dust.NewDustPerfect(boca, DustID.Torch, new Vector2(NPC.direction * Main.rand.NextFloat(1f, 4f), Main.rand.NextFloat(-1.5f, 1.5f)), 0, default, 1.4f).noGravity = true;
                    }
                }
                else
                {
                    float quer = (alvo.Center - boca).ToRotation();
                    float giro = Fase2 ? 0.034f : 0.026f;
                    mira += MathHelper.Clamp(MathHelper.WrapAngle(quer - mira), -giro, giro);
                    mira = frente + MathHelper.Clamp(MathHelper.WrapAngle(mira - frente), -1.15f, 1.15f);   // o cone fica na frente do corpo
                    if ((int)Timer % 2 == 0 && Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        Vector2 v = mira.ToRotationVector2().RotatedBy(Main.rand.NextFloat(-0.07f, 0.07f)) * Main.rand.NextFloat(13f, 15f);
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), boca, v + NPC.velocity * 0.5f, ModContent.ProjectileType<Chefes.ProjChefe>(),
                            Main.expertMode ? 8 : 11, 0f, Main.myPlayer, Chefes.ProjChefe.SpriteJato, Chefes.ProjChefe.Queima, Fase2 ? 1.15f : 1f);
                    }
                    if ((int)Timer % 14 == 0) SoundEngine.PlaySound(SoundID.Item34, boca);
                    Lighting.AddLight(boca, 1f, 0.5f, 0.1f);
                }
                if (Timer >= AvisoChamas + DuraChamas)
                {
                    Estado = Andar;
                    Timer = 0;
                    NPC.netUpdate = true;
                }
                break;
            }
            case Cuspir:
            {
                NPC.velocity.X *= 0.9f;
                if (Timer == 30 && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int quantos = Fase2 ? 7 : 5;
                    Vector2 dir = (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 9f;
                    int dano = Main.expertMode ? 10 : 14;
                    for (int i = 0; i < quantos; i++)
                    {
                        float ang = MathHelper.ToRadians(-30f + 60f * i / (quantos - 1));
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, dir.RotatedBy(ang) + new Vector2(0, -3f), ModContent.ProjectileType<ParafusoHostil>(), dano, 1f, Main.myPlayer);
                    }
                }
                if (Timer == 30)
                    SoundEngine.PlaySound(SoundID.Item61, NPC.Center);
                if (Timer >= 60)
                {
                    Estado = Andar;
                    Timer = 0;
                    NPC.netUpdate = true;
                }
                break;
            }
        }
    }

    // treme a tela ao saltar e ao cair, e deixa um rastro de terra enquanto anda
    bool estavaNoAr;
    float quedaMax;
    void Chacoalhar(bool noChao)
    {
        if (!noChao)
        {
            if (!estavaNoAr && NPC.velocity.Y < -2f) Tremer(5f, 14);   // saltou
            estavaNoAr = true;
            quedaMax = System.Math.Max(quedaMax, NPC.velocity.Y);
            return;
        }
        if (estavaNoAr)
        {
            // pousou: quanto maior a queda, mais forte
            Tremer(4f + System.Math.Min(10f, quedaMax * 0.8f), 30);
            SoundEngine.PlaySound(SoundID.Item14, NPC.Bottom);
            estavaNoAr = false;
            quedaMax = 0f;
        }
        float v = System.Math.Abs(NPC.velocity.X);
        if (v > 1f && Main.netMode != NetmodeID.Server)
        {
            int n = v > 8f ? 4 : 2;
            for (int i = 0; i < n; i++)
            {
                Vector2 pe = new(NPC.Center.X - NPC.velocity.X * 2f + Main.rand.NextFloat(-NPC.width * 0.4f, NPC.width * 0.4f), NPC.Bottom.Y - 4f);
                Dust d = Dust.NewDustPerfect(pe, i % 3 == 0 ? DustID.Stone : DustID.Dirt, new Vector2(-NPC.velocity.X * 0.25f + Main.rand.NextFloat(-1f, 1f), Main.rand.NextFloat(-3f, -0.5f)),
                    0, default, Main.rand.NextFloat(1.1f, 1.7f));
                d.noGravity = false;
            }
            if (Main.GameUpdateCount % 14 == 0) Tremer(1.2f, 0);
        }
    }

    void Tremer(float forca, int poeira)
    {
        if (Main.netMode == NetmodeID.Server) return;
        float d = Vector2.Distance(Main.LocalPlayer.Center, NPC.Center);
        if (d < 1600f) Chefes.TremorTela.Somar(forca * (1f - d / 1600f));
        for (int i = 0; i < poeira; i++)
            Dust.NewDustDirect(NPC.BottomLeft - new Vector2(0, 8), NPC.width, 10, i % 2 == 0 ? DustID.Dirt : DustID.Smoke,
                Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-4f, -1f), 60, default, 1.6f);
    }

    public override void FindFrame(int frameHeight)
    {
        int quadro;
        int t = (int)Timer;
        switch ((int)Estado)
        {
            case Morrendo:
                quadro = AnimMorte + System.Math.Max(0, System.Math.Min(15, t * 16 / DuracaoMorte));
                break;
            case Rugir:
                quadro = AnimRugido + System.Math.Min(15, t * 16 / DuracaoRugido);
                break;
            case Preparar:
                // Na fase 2 a carapaça já caiu, então a preparação usa o andar em câmera lenta.
                quadro = Fase2 ? AnimAndar2 + (t / 6) % 8 : AnimPreparar + System.Math.Min(7, t * 8 / 40);
                break;
            case Investir:
                quadro = (Fase2 ? AnimInvestir2 : AnimInvestir) + (t / 3) % 8;
                break;
            case Cuspir:
                // O quadro do disparo cai no tick 30, quando os parafusos saem.
                quadro = (Fase2 ? AnimCuspir2 : AnimCuspir) + System.Math.Min(7, t * 8 / 60);
                break;
            case Chamas:
            {
                // abre a boca no aviso, segura aberta tremendo enquanto sopra e fecha nos últimos ticks
                int fim = AvisoChamas + DuraChamas;
                int q = t <= AvisoChamas ? System.Math.Min(4, t * 5 / AvisoChamas) : t > fim - 12 ? System.Math.Min(7, 5 + (t - (fim - 12)) / 4) : ((t / 5) % 2 == 0 ? 4 : 3);
                quadro = (Fase2 ? AnimCuspir2 : AnimCuspir) + q;
                break;
            }
            default:
            {
                bool parado = System.Math.Abs(NPC.velocity.X) < 0.4f;
                NPC.frameCounter += parado ? 1 : 1 + System.Math.Abs(NPC.velocity.X) * 0.25f;
                if (NPC.frameCounter >= 6)
                {
                    NPC.frameCounter = 0;
                    NPC.localAI[1] = (NPC.localAI[1] + 1) % 8;
                }
                int baseAnim = Fase2 ? AnimAndar2 : (parado ? AnimParado : AnimAndar);
                quadro = baseAnim + (int)NPC.localAI[1];
                break;
            }
        }
        NPC.frame = new Rectangle(quadro % Colunas * QuadroL, quadro / Colunas * QuadroA, QuadroL, QuadroA);
    }

    // Desenho próprio, porque a folha é uma grade e o desenho padrão do jogo só entende uma coluna.
    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D tex = TextureAssets.Npc[Type].Value;
        Vector2 origem = new(QuadroL / 2f, QuadroA);
        Vector2 pos = NPC.Bottom - screenPos + new Vector2(0f, NPC.gfxOffY + 2f);
        SpriteEffects fx = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        spriteBatch.Draw(tex, pos, NPC.frame, NPC.GetAlpha(drawColor), NPC.rotation, origem, NPC.scale, fx, 0f);
        return false;
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.netMode == NetmodeID.Server)
            return;
        int n = NPC.life <= 0 ? 40 : 3;
        for (int i = 0; i < n; i++)
            Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Iron, hit.HitDirection * 2f, -1f);
    }
}
