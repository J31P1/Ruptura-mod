using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaCavaleiroDoLimiar;

namespace Ruptura.Content.NPCs.Chefes.CavaleiroDoLimiar;

// Cavaleiro do Limiar (chefe 6): na superfície, à noite, antes da Parede de Carne. Um duelo.
// Golpes com brilho de preparo: acertar o cavaleiro durante o brilho da estocada o desequilibra (leva +50% de dano).
// Na postura de aparar, quem bate leva o contra-ataque: uma estocada rápida até quem bateu (sem teletransporte).
// Fase 2: chaves em chamas orbitam e são lançadas; Linha do Limiar (finca a espada e risca uma linha de fogo: os tiros
// do jogador que cruzam se apagam e quem cruza leva o contra-ataque) e Desarme (gancho que tira a arma da mão por 2 s).
// (0.7.4: a investida com colunas de fogo e o mergulho que esmaga saíram; o salto que esmaga ficou só com o Sineiro)
[AutoloadBossHead]
public class CavaleiroDoLimiar : ChefeV4
{
    const int Andar = 0, Combo = 1, Estocada = 2, Aparar = 3, Contra = 4, Atordoado = 5, Chaves = 6, Linha = 7, Desarme = 8;
    const int Preparo = 26;
    // Linha do Limiar: tique em que a espada é fincada, quanto tempo a linha arde e a altura da cortina de fogo
    const int LinhaFinca = 20, LinhaDura = 180;
    const float LinhaAltura = 620f;
    // contra-ataque: preparo curto, estocada e o corte na chegada
    const int ContraSai = 6, ContraCorta = 20;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaCavaleiroDoLimiar.Colunas;
    protected override int TotalFases => 2;
    protected override float[] Limiares => new[] { 0.5f };
    protected override Anim AnimTransicao(int deFase) => Trans12;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 7000;
    protected override int DanoBase => 40;
    protected override int DefesaBase => 20;
    protected override string NomeTrilha => "chefe06_cavaleiro";
    protected override int MusicaReserva => MusicID.Boss1;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/CavaleiroDoLimiar/CavaleiroDoLimiar_Fundo";
    public override Color CorTema => new(255, 210, 120);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraVeu>();
    protected override int PoeiraTema => DustID.GoldFlame;
    protected override bool VoaSempre => false;
    protected override float Rastro => Estado == Estocada && Timer >= Preparo && Timer < Preparo + 20 ? 0.9f
        : Estado == Contra && Timer >= ContraSai && Timer < ContraCorta ? 0.9f : 0f;
    // três vezes maior (pedido do jogador): anda num chão imaginário como os outros gigantes
    public const float Esc = 3f;
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => 1.6f;
    protected override bool PisaNoAr => true;
    protected override float NucleoContato => 0.55f;
    protected override bool GolpeDeCorpo => Estado == Contra && Timer >= ContraSai && Timer < ContraCorta || Estado == Estocada && Timer >= Preparo;
    protected override Vector2 Desvio
    {
        get
        {
            var (a, dy) = Fase == 1 ? (CaixaA1, CaixaDy1) : (CaixaA2, CaixaDy2);
            return new Vector2(0f, NPC.height / 2f - (dy + a / 2f) * Esc);
        }
    }
    // a lâmina: na frente do peito, de onde saem os cortes
    Vector2 Lamina => NPC.Center + new Vector2(Face * NPC.width * 0.55f, -NPC.height * 0.1f);
    static readonly int Ouro = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5);
    static readonly int Brasa = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Queima | ProjChefe.Cor(0);
    // lâminas do gancho: quem leva fica Desarmado (sem Gravidade junto: o bit do Desarma só aceita bits pares ao lado)
    static readonly int Gancho = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5) | ProjChefe.Desarma;

    void Caixa(int fase)
    {
        Vector2 pe = NPC.Bottom;
        NPC.width = (int)((fase == 1 ? CaixaL1 : CaixaL2) * 0.42f * Esc);
        NPC.height = (int)((fase == 1 ? CaixaA1 : CaixaA2) * 0.72f * Esc);
        if (pe != Vector2.Zero) NPC.Bottom = pe;
    }

    public override void SetDefaults()
    {
        base.SetDefaults();
        Caixa(1);
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath39;
        NPC.value = Item.buyPrice(gold: 10);
    }

    protected override bool QuadroRuim(int i) => Em(i, F2Chaves, 7, 8);

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        bool anda = Math.Abs(NPC.velocity.X) > 0.6f;
        Anim idle = Fase == 1 ? F1Idle : F2Idle;
        return (int)Estado switch
        {
            Combo => Fase == 1 ? (F1Combo, 3, false) : (F2Investida, 3, false),
            Estocada => Fase == 1 ? (F1Estocada, 3, false) : (F2Investida, 3, false),
            Aparar => Fase == 1 ? (F1Aparar, 5, true) : (F2Chaves, 5, true),
            Contra => Fase == 1 ? (F1Estocada, 2, false) : (F2Investida, 2, false),
            Atordoado => (idle, 12, true),
            Chaves => (F2Chaves, 5, true),
            Linha => (F2Chaves, 5, true),
            Desarme => Fase == 1 ? (F1Combo, 3, false) : (F2Investida, 3, false),
            _ => Fase == 1 && anda ? (F1Andar, Math.Max(3, 7 - (int)Math.Abs(NPC.velocity.X)), true) : (idle, anda ? 4 : 7, true),
        };
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(12f);
        Caixa(2);
        NPC.defense = DefesaBase - 4;
        int tipo = ModContent.NPCType<EscudeiroEspectral>();
        Chamar(tipo, 2, -1f);
        Chamar(tipo, 2, 1f);
    }

    protected override void AoTransicionar(int t)
    {
        PisoVirtual(Alvo);
        NPC.velocity.X *= 0.9f;
        if (t % 10 == 0) RaioCeu(NPC.Center.X + Main.rand.NextFloat(-500f, 500f), NPC.Bottom.Y, 20, 5, 0, 20);
        if (t == 1) Tocar("golpe4", 1f, -0.3f);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(14f);
            Anel(NPC.Center, 24, 6f, 22, 136, Brasa, 0f, 1.5f);
            Onda(NPC.Bottom, 9f, 0, 0, 22);
            Poeira(DustID.GoldFlame, 40, 8f, 2f);
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0, -3f, 0, default, 1.6f).noGravity = true;
    }

    protected override void AoMorrerAnim(int t)
    {
        PisoVirtual(Alvo);
        NPC.velocity.X *= 0.9f;
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, Main.rand.NextFloat(-3, 3), -3f, 0, default, 1.5f).noGravity = true;
        if (t == DuracaoMorte - 10) Tremor(14f);
    }

    bool Chao() => PisoVirtual(Alvo);

    // passos pesados de armadura: treme o chão e solta faísca
    float passo;
    void Passos()
    {
        float v = Math.Abs(NPC.velocity.X);
        if (!NoPiso || v < 0.6f) { NPC.rotation *= 0.8f; return; }
        float antes = (float)Math.Sin(passo);
        passo += v * 0.05f;
        float s2 = (float)Math.Sin(passo);
        NPC.rotation = s2 * 0.04f;
        if (Math.Sign(antes) != Math.Sign(s2))
        {
            Tremor(3f);
            Tocar("golpe1", 0.3f, -0.8f);
            if (!Main.dedServ)
                for (int i = 0; i < 8; i++)
                    Dust.NewDustPerfect(NPC.Bottom + new Vector2(Main.rand.NextFloat(-NPC.width * 0.4f, NPC.width * 0.4f), -4f), i % 2 == 0 ? DustID.Smoke : DustID.GoldFlame,
                        new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-2.5f, -0.5f)), 100, default, 1.5f).noGravity = i % 2 == 1;
        }
    }

    void Teleportar(Player alvo, float lado)
    {
        if (!Servidor) return;
        if (!Main.dedServ)
            for (int i = 0; i < 20; i++)
                Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0, -2f, 0, default, 1.6f).noGravity = true;
        NPC.Bottom = new Vector2(alvo.Center.X + lado, alvo.Bottom.Y - 20f);
        NPC.velocity = Vector2.Zero;
        NPC.netUpdate = true;
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        bool noChao = NoPiso;
        int dir = alvo.Center.X > NPC.Center.X ? 1 : -1;
        Passos();
        Lighting.AddLight(NPC.Center, 0.9f, 0.75f, 0.35f);

        // desequilíbrio e contra-ataque marcados no golpe recebido
        if (NPC.localAI[1] == 1 && Estado == Estocada && Servidor) { NPC.localAI[1] = 0; Tocar("dano", 1f, 0.4f); Mudar(Atordoado); return; }
        if (NPC.localAI[1] == 2 && Estado == Aparar && Servidor) { NPC.localAI[1] = 0; Mudar(Contra); return; }
        if (Estado != Estocada && Estado != Aparar) NPC.localAI[1] = 0;

        if (Estado == Andar && Vector2.Distance(alvo.Center, NPC.Center) > 1500f)
            Teleportar(alvo, -dir * 600f);

        switch ((int)Estado)
        {
            case Andar:
            {
                Chao();
                float vel = (Fase == 1 ? 4.2f : 5.4f) * R;
                NPC.direction = dir;
                NPC.spriteDirection = -dir;
                if (Math.Abs(alvo.Center.X - NPC.Center.X) > NPC.width * 0.6f + 60f)
                    NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * vel, 0.1f);
                else NPC.velocity.X *= 0.85f;
                if (noChao && alvo.Bottom.Y < NPC.Top.Y - 70f) NPC.velocity.Y = -16f;
                if (Servidor && noChao && t > (Fase == 1 ? 60 : 42) / R)
                {
                    int g = Fase == 1
                        ? Sortear(Combo, Estocada, Combo, Aparar, Estocada)
                        : Sortear(Combo, Chaves, Linha, Estocada, Desarme);
                    Mudar(g);
                }
                break;
            }
            case Combo:
            {
                // três cortes com pequenos avanços; o terceiro é mais largo
                Chao();
                NPC.velocity.X *= 0.88f;
                if (t == 10 || t == 24 || t == 38)
                {
                    int golpe = (t - 10) / 14;
                    NPC.spriteDirection = -dir;
                    NPC.velocity.X = dir * (8f + Fase * 2f) * R;
                    Tocar(golpe == 2 ? "golpe2" : "golpe1", 1f, golpe * 0.15f);
                    int n = golpe == 2 ? 5 : 3;
                    int flags = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(Fase == 1 ? 5 : 4) | (Fase == 2 ? ProjChefe.Queima : 0);
                    Leque(Lamina, alvo.Center, n, MathHelper.ToRadians(golpe == 2 ? 70 : 36), 10.5f, 22, 128 + golpe * 2, flags, 1.7f);
                    // a espada desenha um arco de luz do tamanho dele
                    Corte(NPC.Center, golpe == 2 ? 330f : 250f, (alvo.Center - NPC.Center).ToRotation(), Fase == 1 ? 5 : 0, golpe % 2 == 0 ? 1 : -1, NPC.whoAmI, 26);
                    Tremor(golpe == 2 ? 8f : 4f);
                    if (golpe == 2) { Onda(NPC.Bottom, 8f, 0, Fase == 1 ? 5 : 0, 20); Poeira(DustID.GoldFlame, 24, 7f, 1.8f); }
                }
                if (t > 56) Mudar(Andar);
                break;
            }
            case Estocada:
            {
                // preparo com brilho (acertá-lo aqui o desequilibra), depois a estocada reta deixando chaves no ar
                if (t < Preparo)
                {
                    Chao();
                    NPC.velocity.X *= 0.8f;
                    NPC.spriteDirection = -dir;
                    if (t == 3)
                    {
                        // quase reta: inclina no máximo uns 30 graus para cima ou para baixo
                        Vector2 d = alvo.Center - NPC.Center;
                        float inc = MathHelper.Clamp(d.Y / Math.Max(60f, Math.Abs(d.X)), -0.55f, 0.55f);
                        float ang = new Vector2(d.X >= 0 ? 1f : -1f, inc).ToRotation();
                        NPC.localAI[0] = ang;
                        Aviso(NPC.Center, 1300f, ang, 5);
                        NPC.netUpdate = true;
                    }
                    if (!Main.dedServ)
                    {
                        Vector2 ponta = NPC.Center + NPC.localAI[0].ToRotationVector2() * NPC.width * 0.6f;
                        Dust d = Dust.NewDustPerfect(ponta + Main.rand.NextVector2Circular(8f, 8f), DustID.GoldFlame, Vector2.Zero, 0, default, 1.4f + t / 20f);
                        d.noGravity = true;
                        Lighting.AddLight(ponta, 1f, 0.85f, 0.4f);
                    }
                }
                else if (t == Preparo)
                {
                    NPC.noGravity = true;
                    NPC.velocity = NPC.localAI[0].ToRotationVector2() * (Fase == 1 ? 24f : 28f) * R;
                    NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
                    Tocar("golpe3");
                    Tremor(5f);
                }
                else if (t < Preparo + 20)
                {
                    NPC.noGravity = true;
                    if (t % 4 == 0)
                    {
                        Atirar(NPC.Center, Vector2.Zero, 20, 136 + (t / 4) % 8, ProjChefe.Para | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.8f);
                        if (Fase == 2) Atirar(NPC.Center, new Vector2(0f, -3f), 20, 136 + (t / 4) % 8, ProjChefe.Para | ProjChefe.Teleguiado | Brasa, 1.4f);
                    }
                }
                else
                {
                    Chao();
                    NPC.velocity *= 0.9f;
                    if (t == Preparo + 20) { Corte(NPC.Center, 300f, NPC.localAI[0], 5, 1, NPC.whoAmI, 26); Tremor(6f); }
                    if (t > Preparo + 44) Mudar(Andar);
                }
                break;
            }
            case Aparar:
            {
                Chao();
                NPC.velocity.X *= 0.8f;
                NPC.spriteDirection = -dir;
                if (!Main.dedServ && t % 3 == 0)
                    Dust.NewDustPerfect(NPC.Center + new Vector2(Face * NPC.width * 0.5f, Main.rand.NextFloat(-NPC.height * 0.4f, NPC.height * 0.4f)), DustID.GoldFlame, Vector2.Zero, 0, default, 2f).noGravity = true;
                Lighting.AddLight(NPC.Center + new Vector2(Face * NPC.width * 0.5f, 0f), 1.4f, 1.1f, 0.5f);
                if (t == 2) Tocar("golpe4", 0.6f, 0.5f);
                if (t > 80) Mudar(Andar);
                break;
            }
            case Contra:
            {
                // aparou (ou cruzaram a linha): sem teletransporte, avança numa estocada rápida até quem bateu e corta ao chegar
                if (t <= 1)
                {
                    Vector2 d = alvo.Center - NPC.Center;
                    float inc = MathHelper.Clamp(d.Y / Math.Max(60f, Math.Abs(d.X)), -0.45f, 0.45f);
                    NPC.localAI[0] = new Vector2(d.X >= 0 ? 1f : -1f, inc).ToRotation();
                    NPC.spriteDirection = d.X >= 0 ? -1 : 1;
                    Aviso(NPC.Center, MathHelper.Clamp(d.Length() + 160f, 300f, 1300f), NPC.localAI[0], 5);
                    Tocar("golpe2", 1.1f, 0.3f);
                    NPC.netUpdate = true;
                }
                if (t < ContraSai)
                {
                    Chao();
                    NPC.velocity.X *= 0.6f;
                    if (!Main.dedServ) Lighting.AddLight(Lamina, 1.3f, 1.1f, 0.5f);
                }
                else if (t == ContraSai)
                {
                    NPC.noGravity = true;
                    NPC.velocity = NPC.localAI[0].ToRotationVector2() * 34f * R;
                    Tocar("golpe3", 1f, 0.4f);
                    Tremor(5f);
                }
                else if (t < ContraCorta)
                {
                    NPC.noGravity = true;
                    // freia ao alcançar quem bateu
                    if (Vector2.Distance(NPC.Center, alvo.Center) < NPC.width * 0.55f + 50f) NPC.velocity *= 0.55f;
                    if (!Main.dedServ && t % 2 == 0)
                        Dust.NewDustPerfect(Lamina + Main.rand.NextVector2Circular(10f, 10f), DustID.GoldFlame, -NPC.velocity * 0.2f, 0, default, 1.8f).noGravity = true;
                }
                else
                {
                    Chao();
                    NPC.velocity *= 0.85f;
                    if (t == ContraCorta)
                    {
                        Olhar(alvo.Center);
                        Leque(Lamina, alvo.Center, 7, MathHelper.ToRadians(80), 11f, 24, 130, Ouro, 1.8f);
                        Corte(NPC.Center, 340f, (alvo.Center - NPC.Center).ToRotation(), 5, 1, NPC.whoAmI, 28);
                        Explosao(NPC.Center + new Vector2(dir * NPC.width * 0.6f, 0f), 220f, 26);
                        Tremor(12f);
                    }
                }
                if (t > ContraCorta + 26) Mudar(Andar);
                break;
            }
            case Atordoado:
            {
                Chao();
                NPC.velocity.X *= 0.9f;
                if (!Main.dedServ && t % 6 == 0)
                    Dust.NewDustPerfect(NPC.Top + new Vector2((float)Math.Cos(t * 0.3f) * 60f, -10f), DustID.YellowStarDust, Vector2.Zero, 0, default, 2f).noGravity = true;
                if (t > 70) Mudar(Andar);
                break;
            }
            case Chaves:
            {
                // seis chaves em chamas orbitam o cavaleiro e saem uma de cada vez
                Chao();
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * 1.6f, 0.08f);
                NPC.spriteDirection = -dir;
                if (t == 6)
                {
                    Tocar("golpe4", 0.9f, 0.2f);
                    if (Servidor)
                        for (int i = 0; i < 6; i++)
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjChaveOrbital>(),
                                Escala.Proj(22), 0f, Main.myPlayer, NPC.whoAmI, MathHelper.TwoPi * i / 6, 46 + i * 9);
                    Poeira(DustID.Torch, 30, 6f, 2f);
                }
                if (t > 112) Mudar(Andar);
                break;
            }
            case Linha:
            {
                // Linha do Limiar: finca a espada no chão entre ele e o jogador e risca uma linha de fogo. Os tiros do jogador
                // que cruzam a linha se apagam; enquanto ela arde ele fica na postura, e quem cruza leva o contra-ataque.
                Chao();
                NPC.velocity.X *= 0.8f;
                if (t <= 1)
                {
                    NPC.spriteDirection = -dir;
                    float dx = Math.Abs(alvo.Center.X - NPC.Center.X);
                    Aux = NPC.Center.X + dir * Math.Max(NPC.width * 0.5f + 40f, Math.Min(NPC.width * 0.5f + 150f, dx - 80f));
                    NPC.netUpdate = true;
                    Tocar("golpe4", 0.9f, -0.4f);
                }
                float linha = Aux;
                if (t < LinhaFinca && !Main.dedServ)
                    Dust.NewDustPerfect(Lamina + Main.rand.NextVector2Circular(14f, 14f), DustID.GoldFlame, new Vector2(0f, -1.5f), 0, default, 1.6f).noGravity = true;
                if (t == LinhaFinca)
                {
                    Vector2 pe = new(linha, NPC.Bottom.Y);
                    Tocar("golpe3", 1.1f, -0.3f);
                    Tremor(12f);
                    Explosao(pe - new Vector2(0f, 30f), 130f, 24);
                    Vfx.Estouro(pe, Vfx.Fogo, 120f, 16);
                    Vfx.Choque(pe, new Color(255, 190, 90), 360f, 22);
                    if (!Main.dedServ)
                        for (int i = 0; i < 24; i++)
                            Dust.NewDustPerfect(pe + new Vector2(Main.rand.NextFloat(-20f, 20f), -4f), i % 3 == 0 ? DustID.Smoke : DustID.GoldFlame,
                                new Vector2(Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-8f, -2f)), 60, default, 1.8f).noGravity = i % 3 != 0;
                }
                if (t > LinhaFinca)
                {
                    float lado = Math.Sign(linha - NPC.Center.X);   // o lado do jogador
                    ApagarTiros(linha);
                    Lighting.AddLight(new Vector2(linha, NPC.Bottom.Y - 120f), 1.2f, 0.7f, 0.25f);
                    if (!Main.dedServ && Main.rand.NextBool(2))
                    {
                        Vector2 chama = new(linha + Main.rand.NextFloat(-8f, 8f), NPC.Bottom.Y - Main.rand.NextFloat(0f, LinhaAltura));
                        if (Vfx.Perto(chama, 1400f)) Vfx.Labareda(chama, new Vector2(0f, -1.6f), Vfx.Fogo, 30f);
                    }
                    // postura: quem cruza a linha leva o contra-ataque
                    if (Servidor && t > LinhaFinca + 8 && lado != 0f && Math.Sign(alvo.Center.X - linha) != lado)
                    {
                        Tocar("golpe4", 0.8f, 0.6f);
                        Mudar(Contra);
                        break;
                    }
                    // enquanto isso, cortes por cima da linha
                    if ((t - LinhaFinca) % 44 == 22)
                    {
                        Tocar("golpe1", 0.8f, 0.2f);
                        Leque(Lamina, alvo.Center, 3, MathHelper.ToRadians(30), 10f * R, 22, 130, Ouro, 1.6f);
                    }
                }
                if (t > LinhaFinca + LinhaDura) Mudar(Andar);
                break;
            }
            case Desarme:
            {
                // dois ganchos com a espada, um de cada lado: a lâmina passa por baixo e sobe puxando. Quem é pego pelas
                // lâminas do gancho fica Desarmado por 2 s; as do segundo gancho param no ar e voltam atrás do jogador.
                Chao();
                NPC.velocity.X *= 0.85f;
                for (int g = 0; g < 2; g++)
                {
                    int t0 = g * 30;
                    if (t == t0 + 2)
                    {
                        NPC.spriteDirection = -dir;
                        Tocar("golpe4", 0.7f, 0.3f + g * 0.2f);
                        Aviso(NPC.Center, 700f, (alvo.Center - NPC.Center).ToRotation(), 5);
                    }
                    if (t > t0 + 2 && t < t0 + 22 && !Main.dedServ)
                    {
                        Lighting.AddLight(Lamina, 1.2f, 1f, 0.45f);
                        if (t % 2 == 0) Dust.NewDustPerfect(Lamina + Main.rand.NextVector2Circular(12f, 12f), DustID.GoldFlame, Vector2.Zero, 0, default, 1.5f).noGravity = true;
                    }
                    if (t == t0 + 20) NPC.velocity.X = dir * 10f * R;
                    if (t == t0 + 24)
                    {
                        Olhar(alvo.Center);
                        Tocar("golpe2", 1f, 0.1f + g * 0.15f);
                        Tremor(8f);
                        Corte(NPC.Center, 360f, (alvo.Center - NPC.Center).ToRotation(), 5, g == 0 ? -1 : 1, NPC.whoAmI, 26);
                        Leque(Lamina, alvo.Center, 5, MathHelper.ToRadians(100), 10f * R, 22, 132 + g * 2, Gancho | (g == 1 ? ProjChefe.Para : 0), 1.7f);
                    }
                }
                if (t > 30 + 24 + 26) Mudar(Andar);
                break;
            }
        }
    }

    // apaga os tiros do jogador que cruzam a Linha do Limiar (só os que voam: armas na mão, chicotes, lacaios e sentinelas ficam)
    void ApagarTiros(float linha)
    {
        if (Main.dedServ) return;
        float topo = NPC.Bottom.Y - LinhaAltura, baixo = NPC.Bottom.Y + 40f;
        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile p = Main.projectile[i];
            if (!p.active || !p.friendly || p.hostile || p.owner != Main.myPlayer || p.minion || p.sentry || p.damage <= 0) continue;
            if (p.aiStyle == 19 || p.aiStyle == 99 || p.ownerHitCheck || Main.player[p.owner].heldProj == i) continue;
            if (p.type < ProjectileID.Sets.IsAWhip.Length && ProjectileID.Sets.IsAWhip[p.type]) continue;
            if (p.Center.Y < topo || p.Center.Y > baixo) continue;
            float antes = p.oldPosition.X + p.width / 2f, agora = p.Center.X;
            if ((antes - linha) * (agora - linha) > 0f && Math.Abs(agora - linha) > 6f) continue;
            for (int k = 0; k < 6; k++)
                Dust.NewDustPerfect(p.Center, DustID.GoldFlame, Main.rand.NextVector2Circular(3f, 3f), 0, default, 1.4f).noGravity = true;
            p.Kill();
        }
    }

    // a espada fincada e a cortina de fogo da Linha do Limiar
    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if ((int)Estado != Linha) return;
        int t = (int)Timer;
        if (t < LinhaFinca) return;
        float x = Aux, chao = NPC.Bottom.Y;
        float sobe = MathHelper.Clamp((t - LinhaFinca) / 8f, 0f, 1f);
        float some = MathHelper.Clamp((LinhaFinca + LinhaDura - t) / 12f, 0f, 1f);
        float tremula = 1f + 0.15f * (float)Math.Sin(t * 0.6f);
        float alt = LinhaAltura * sobe;
        Color fogo = new(255, 140, 40), ouro = new(255, 205, 100);
        ArteChefe.Linha(new Vector2(x, chao), new Vector2(x, chao - alt), Vfx.Soma(fogo, 0.3f * some), 30f * tremula);
        ArteChefe.Linha(new Vector2(x, chao), new Vector2(x, chao - alt), Vfx.Soma(ouro, 0.75f * some), 9f);
        ArteChefe.Linha(new Vector2(x, chao), new Vector2(x, chao - alt), Color.White * (0.8f * some), 2.5f);
        ArteChefe.Linha(new Vector2(x - 70f, chao - 2f), new Vector2(x + 70f, chao - 2f), Vfx.Soma(fogo, 0.9f * some), 5f);
        Vfx.Glow(new Vector2(x, chao - 30f), fogo, 140f, 0.5f * some);
        // a espada: lâmina enterrada até a metade, guarda e punho
        float e = Esc;
        Color aco = Color.Lerp(drawColor, Color.White, 0.5f), escuro = new(70, 54, 40);
        ArteChefe.Linha(new Vector2(x, chao + 4f), new Vector2(x, chao - 36f * e), escuro * some, 7f * e);
        ArteChefe.Linha(new Vector2(x, chao + 4f), new Vector2(x, chao - 36f * e), ArteChefe.Mult(new Color(225, 228, 235), aco) * some, 5f * e);
        ArteChefe.Linha(new Vector2(x - 12f * e, chao - 36f * e), new Vector2(x + 12f * e, chao - 36f * e), ArteChefe.Mult(new Color(230, 180, 70), aco) * some, 3.5f * e);
        ArteChefe.Linha(new Vector2(x, chao - 36f * e), new Vector2(x, chao - 50f * e), ArteChefe.Mult(new Color(120, 70, 40), aco) * some, 3f * e);
        Vfx.Glow(new Vector2(x, chao - 52f * e), ouro, 30f * e, 0.6f * some);
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Estado == Aparar) { modifiers.FinalDamage *= 0.2f; NPC.localAI[1] = 2; }
        else if (Estado == Estocada && Timer < Preparo) { modifiers.FinalDamage *= 1.5f; NPC.localAI[1] = 1; }
        else if (Estado == Atordoado) modifiers.FinalDamage *= 1.5f;
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaCavaleiro>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in SaqueCatalogo.Regras(Origem.CavaleiroDoLimiar, 1.3f)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(CavaleiroDoLimiar));
}

// Escudeiro espectral (fase 2): voa em ondas perto do jogador e investe de tempos em tempos.
public class EscudeiroEspectral : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/CavaleiroDoLimiar/CavaleiroDoLimiarLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<CavaleiroDoLimiar>();
    protected override int Poeira => DustID.GoldFlame;

    public override void SetDefaults()
    {
        NPC.width = 34; NPC.height = 36;
        NPC.lifeMax = 200; NPC.damage = 24; NPC.defense = 10;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.3f;
        NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.NPCDeath6;
        NPC.alpha = 40;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        int k = (int)NPC.ai[2] % 150;
        if (k < 110)
        {
            Vector2 quer = p.Center + new Vector2(NPC.ai[1] * 260f, -140f + 40f * (float)Math.Sin(NPC.ai[2] * 0.06f));
            NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.05f, 0.12f);
        }
        else if (k == 110)
        {
            Atacando = true;
            quadroAtaque = 0;
            NPC.velocity = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 13f;
        }
        else NPC.velocity *= 0.97f;
        NPC.spriteDirection = p.Center.X > NPC.Center.X ? -1 : 1;
        Lighting.AddLight(NPC.Center, 0.6f, 0.5f, 0.25f);
    }
}

// Chave em chamas que gira em volta do cavaleiro e depois é lançada no jogador. ai[0] = chefe, ai[1] = ângulo, ai[2] = tick do lançamento
public class ProjChaveOrbital : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    int T => (int)Projectile.localAI[0];

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 40;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 360;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        Projectile.localAI[0]++;
        int i = (int)Projectile.ai[0];
        bool chefeOk = i >= 0 && i < Main.maxNPCs && Main.npc[i].active && Main.npc[i].type == ModContent.NPCType<CavaleiroDoLimiar>();
        if (T < Projectile.ai[2])
        {
            if (!chefeOk) { Projectile.Kill(); return; }
            float a = Projectile.ai[1] + T * 0.09f;
            Projectile.Center = Main.npc[i].Center + a.ToRotationVector2() * 280f;
            Projectile.velocity = Vector2.Zero;
            Projectile.rotation = a + MathHelper.PiOver2 + MathHelper.PiOver4;
        }
        else if (T == (int)Projectile.ai[2])
        {
            Player p = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
            Projectile.velocity = (p.Center - Projectile.Center).SafeNormalize(Vector2.UnitY) * 15f;
            if (!Main.dedServ) Terraria.Audio.SoundEngine.PlaySound(SoundID.Item71, Projectile.Center);
        }
        if (T >= (int)Projectile.ai[2])
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
        Lighting.AddLight(Projectile.Center, 0.9f, 0.6f, 0.2f);
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Torch, 0, 0, 0, default, 1.3f).noGravity = true;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info) => target.AddBuff(BuffID.OnFire, 180);

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        Texture2D t = ArteChefe.P(136 + (int)(Projectile.ai[1] * 3f) % 8);
        Main.spriteBatch.Draw(t, Projectile.Center - Main.screenPosition, null, Color.White, Projectile.rotation, t.Size() / 2f, 2.8f, SpriteEffects.None, 0f);
        return false;
    }
}
