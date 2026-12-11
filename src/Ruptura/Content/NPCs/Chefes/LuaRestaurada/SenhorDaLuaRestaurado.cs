using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.LuaRestaurada.FolhaLua;

namespace Ruptura.Content.NPCs.Chefes.LuaRestaurada;

// Senhor da Lua Restaurado: a quarta fase do Senhor da Lua. Quando o núcleo morre, o corpo não cai: ele se ergue inteiro,
// com asas, abdômen e tentáculos, para uma última luta. Golpes: Açoite de Tentáculos (ondas de choque no chão, pular no
// ritmo), Mão que Agarra (puxa até o coração; acerte o chefe para escapar), Ecos dos Pilares (solar, vórtice, nebulosa e
// poeira estelar) e Raio do Olho Verdadeiro (varre a tela e deixa brasas). A 10% de vida a lua começa a cair: 30 s para acabar.
[AutoloadBossHead]
public class SenhorDaLuaRestaurado : ChefeBase
{
    const int Erguer = 0, Pairar = 1, Acoite = 2, Agarrar = 3, Ecos = 4, Raio = 5,
        // golpes do Senhor da Lua original, que ele continua usando
        Olhos = 6, Esferas = 7, Rajada = 8, RaioMortal = 9,
        // especiais
        Coroa = 10, Grade = 11, Supernova = 12, OlhosVerdadeiros = 13, Prisma = 14, Cortes = 15;
    public const int DuracaoErguer = 360, InicioRugido = 280;
    public const int TempoQueda = 30 * 60;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaLua.Colunas;
    protected override bool GuardaFase => false;
    protected override int TotalFases => 2;
    protected override float[] Limiares => new[] { 0.1f };
    protected override Anim AnimTransicao(int deFase) => Rugido;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 220000;
    protected override int DanoBase => 135;
    protected override int DefesaBase => 60;
    protected override string NomeTrilha => "chefe_lua_restaurada";
    protected override int MusicaReserva => MusicID.MoonLord;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/LuaRestaurada/SenhorDaLuaRestaurado_Fundo";
    public override Color CorTema => new(120, 255, 210);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraCeleste>();
    protected override int PoeiraTema => DustID.Vortex;
    protected override float EscalaArte => EscalaDesenho;
    protected override Vector2 Desvio => FolhaLua.Desvio;
    protected override int DuracaoTransicao => 120;
    protected override int DuracaoMorte => 170;
    protected override bool TemApresentacao => false;
    protected override float Rastro => Estado == Raio ? 0.35f : 0f;
    public override float PulsoFundo => Fase == 2 ? Math.Min(1f, NPC.localAI[0] / TempoQueda) : 0f;
    public override float PulsoBarra => Fase == 2 ? 0.5f + 0.5f * (float)Math.Sin(Main.GameUpdateCount * 0.2f) : 0f;

    public static LocalizedText TextoQueda { get; private set; }
    public static LocalizedText TextoEsmagado { get; private set; }
    public static LocalizedText TextoErgue { get; private set; }
    public static LocalizedText TextoAcerte { get; private set; }
    public static LocalizedText TextoLivre { get; private set; }
    public static LocalizedText TextoSegunda { get; private set; }

    float R => Escala.Ritmo * (Fase == 2 ? 1.2f : 1f);
    int Batida => Math.Max(18, (int)(36 / R));
    public Vector2 PontoCoracao => NPC.Center + FolhaLua.Coracao * NPC.scale;
    public Vector2 PontoCabeca => NPC.Center + (FolhaLua.Cabeca + new Vector2(0f, 20f)) * NPC.scale;
    Vector2 MaoEsq => NPC.Center + FolhaLua.MaoE * NPC.scale;
    Vector2 MaoDir => NPC.Center + FolhaLua.MaoD * NPC.scale;
    Vector2 PontoTentaculos => NPC.Center + FolhaLua.Tentaculos * NPC.scale;

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        NPCID.Sets.TrailCacheLength[Type] = 8;
        TextoQueda = this.GetLocalization("LuaCai");
        TextoEsmagado = this.GetLocalization("Esmagado");
        TextoErgue = this.GetLocalization("Ergue");
        TextoAcerte = this.GetLocalization("Acerte");
        TextoLivre = this.GetLocalization("Livre");
        TextoSegunda = this.GetLocalization("SegundaChance");
    }

    public override void SetDefaults()
    {
        base.SetDefaults();
        // desenhado a 8x: o dobro do Senhor da Lua do jogo base
        NPC.width = 680;
        NPC.height = 840;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath10;
        NPC.value = Item.buyPrice(platinum: 2);
        NPC.alpha = 255;
        NPC.dontTakeDamage = true;
        NPC.netAlways = true;
        for (int i = 0; i < NPC.buffImmune.Length; i++)
            NPC.buffImmune[i] = true;
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.BossNoCheese;
        return false;   // como o Senhor da Lua original, o corpo não machuca ao toque: só os golpes
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado() => (int)Estado switch
    {
        Ecos or Esferas or Coroa or Grade => (Pilares, 6, true),
        Raio or RaioMortal or Supernova or Prisma => (Rugido, 8, false),
        Acoite => (Idle, 4, true),
        _ => (Idle, 6, true),
    };

    public override void FindFrame(int frameHeight)
    {
        int t = (int)Timer;
        if (Estado == Erguer && t >= InicioRugido)
        {
            int q = Math.Min(Rugido.N - 1, (t - InicioRugido) / 7);
            int i = Rugido.Ini + q;
            NPC.frame = new Rectangle(i % FolhaLua.Colunas * L, i / FolhaLua.Colunas * A, L, A);
            return;
        }
        base.FindFrame(frameHeight);
    }

    protected override Color CorDesenho(Color luz)
    {
        // corpo celeste: quase não depende da luz do lugar
        Color c = Color.Lerp(luz, Color.White, 0.75f);
        return c * (1f - NPC.alpha / 255f);
    }

    // ------------------------------------------------------------------ máquina de estados
    public override void AI()
    {
        // golpes nas partes (cabeça e mãos) tiram vida daqui; se zerar por lá, morre por aqui
        if (Servidor && NPC.life <= 0 && Estado != Morrendo)
        {
            NPC.life = 0;
            NPC.checkDead();
        }
        if (Fase == 2 && Estado != Morrendo && Estado != Transicao)
        {
            NPC.localAI[0]++;
            QuedaDaLua();
        }
        Lighting.AddLight(PontoCoracao, 0.3f, 0.9f, 0.7f);
        base.AI();
    }

    // ritmo no estilo do Wrath of the Gods: o relógio dos golpes anda mais rápido que o do jogo (2 passos em 3 tiques
    // a mais; na queda da lua, 2 passos por tique), os avisos ficam curtos e um golpe emenda no outro
    protected override void IA(Player alvo)
    {
        Passo(alvo, (int)Timer);
        int estado = (int)Estado;
        bool extra = Fase == 2 || Main.GameUpdateCount % 3 != 0;
        if (extra && estado != Erguer && estado == (int)Estado)
        {
            Timer++;
            Passo(alvo, (int)Timer);
        }
    }

    void Passo(Player alvo, int t)
    {
        switch ((int)Estado)
        {
            case Erguer: Erguendo(t); break;
            case Pairar:
            {
                Vector2 quer = alvo.Center + new Vector2((float)Math.Sin(t * 0.02f) * 300f, -110f);
                Mover(quer, 12f * R, 0.05f);
                if (t > 24 / R && Servidor)
                    Mudar(Escolher());
                break;
            }
            case Acoite: Acoitar(alvo, t); break;
            case Agarrar: Agarrando(alvo, t); break;
            case Ecos: EcosDosPilares(alvo, t); break;
            case Raio: RaioDoOlho(alvo, t); break;
            case Olhos: OlhosFantasmas(alvo, t); break;
            case Esferas: EsferasFantasmas(alvo, t); break;
            case Rajada: RajadaFantasma(alvo, t); break;
            case RaioMortal: RaioMortalDaCabeca(alvo, t); break;
            case Coroa: CoroaDeRaios(alvo, t); break;
            case Grade: GradeCeleste(alvo, t); break;
            case Supernova: SupernovaLunar(alvo, t); break;
            case OlhosVerdadeiros: OlhosDeCthulhu(alvo, t); break;
            case Prisma: PrismaDoFim(alvo, t); break;
            case Cortes: CortesCelestes(alvo, t); break;
        }
        NPC.rotation = NPC.velocity.X * 0.006f;
    }

    void Mover(Vector2 quer, float vel, float suave)
    {
        Vector2 d = quer - NPC.Center;
        NPC.velocity = Vector2.Lerp(NPC.velocity, d.SafeNormalize(Vector2.Zero) * Math.Min(vel, d.Length() / 12f), suave);
    }

    int Escolher()
    {
        // a cada três golpes comuns vem um especial (dois seguidos na queda da lua)
        NPC.localAI[3]++;
        bool especial = NPC.localAI[3] % (Fase == 2 ? 2 : 3) == 0;
        int[] op = especial ? new[] { Coroa, Grade, Supernova, OlhosVerdadeiros, Prisma, Cortes }
                            : new[] { Acoite, Ecos, Raio, Olhos, Esferas, Rajada, RaioMortal };
        int ultimo = (int)NPC.localAI[2];
        int esc = op[Main.rand.Next(op.Length)];
        if (esc == ultimo)
            esc = op[(Array.IndexOf(op, esc) + 1 + Main.rand.Next(op.Length - 1)) % op.Length];
        NPC.localAI[2] = esc;
        return esc;
    }

    // ---- 1. erguer: a carne volta, as asas abrem e ele ruge
    void Erguendo(int t)
    {
        NPC.dontTakeDamage = true;
        NPC.velocity *= 0.9f;
        NPC.velocity.Y -= 0.03f;
        NPC.alpha = (int)MathHelper.Clamp(255 - t * 1.25f, 0, 255);
        NPC.scale = MathHelper.Lerp(0.55f, 1f, Math.Min(1f, t / 250f));
        if (t == 2)
        {
            Tocar("arrastar", 1f, -0.2f);
            if (!Main.dedServ)
                Main.NewText(TextoErgue.Value, 120, 255, 210);
        }
        if (!Main.dedServ && t < InicioRugido)
        {
            // fios do Véu se soltando e carne voltando: poeira verde puxada para o corpo
            for (int k = 0; k < 2; k++)
            {
                Vector2 de = NPC.Center + Main.rand.NextVector2CircularEdge(640f, 640f);
                Dust d = Dust.NewDustPerfect(de, DustID.Vortex, (NPC.Center - de) * 0.04f, 0, default, 1.5f);
                d.noGravity = true;
            }
            if (Main.rand.NextBool(3))
                Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Blood, 0f, -1f, 0, default, 1.2f);
        }
        if (t == InicioRugido)
        {
            Tocar("rugido");
            Tremor(20f);
            Empurrar(1300f, 15f);
            Clarao(0.6f);
        }
        if (t >= DuracaoErguer && Servidor)
        {
            NPC.alpha = 0;
            NPC.scale = 1f;
            CriarPartes();
            Mudar(Pairar);
        }
    }

    void Empurrar(float raio, float forca)
    {
        if (Main.dedServ)
            return;
        Player p = Main.LocalPlayer;
        if (!p.dead && p.Distance(NPC.Center) < raio)
            p.velocity = (p.Center - NPC.Center).SafeNormalize(-Vector2.UnitY) * forca;
    }

    void CriarPartes()
    {
        int tipo = ModContent.NPCType<ParteDoSenhor>();
        for (int i = 0; i < Main.maxNPCs; i++)
            if (Main.npc[i].active && Main.npc[i].type == tipo && Main.npc[i].ai[0] == NPC.whoAmI)
                return;
        for (int parte = 0; parte < 3; parte++)
        {
            int n = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, tipo, NPC.whoAmI, NPC.whoAmI, parte);
            if (n >= 0 && n < Main.maxNPCs)
            {
                Main.npc[n].realLife = NPC.whoAmI;
                if (Main.netMode == NetmodeID.Server)
                    NetMessage.SendData(MessageID.SyncNPC, number: n);
            }
        }
    }

    // ---- 2. açoite de tentáculos: desce até o chão e bate no compasso; cada batida solta duas ondas de choque
    void Acoitar(Player alvo, int t)
    {
        if (t == 1)
        {
            Aux = Chao(alvo.Center);
            Tocar("arrastar", 0.8f);
        }
        float chao = Aux > 0 ? Aux : alvo.Center.Y + 200f;
        float lado = NPC.Center.X < alvo.Center.X ? -1f : 1f;
        Mover(new Vector2(alvo.Center.X + lado * 520f, chao - 700f), 14f * R, 0.08f);
        int golpes = Fase == 2 ? 6 : 5;
        int comeco = 50;
        if (t >= comeco && (t - comeco) % Batida == 0 && (t - comeco) / Batida < golpes)
        {
            Tocar("acoite", 0.9f, Main.rand.NextFloat(-0.15f, 0.15f));
            if (Servidor)
            {
                float x = alvo.Center.X + Main.rand.NextFloat(-160f, 160f);
                Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(x, Chao(new Vector2(x, alvo.Center.Y))), Vector2.Zero,
                    ModContent.ProjectileType<ProjTentaculo>(), Escala.Proj(95), 0f, Main.myPlayer, NPC.whoAmI, Batida);
            }
        }
        if (t > comeco + golpes * Batida + 40 && Servidor)
            Mudar(Pairar);
    }

    // altura do chão logo abaixo de um ponto (procura até 50 blocos para baixo)
    public static float Chao(Vector2 de)
    {
        int x = (int)(de.X / 16f);
        int y0 = (int)(de.Y / 16f);
        for (int y = y0; y < y0 + 50; y++)
        {
            if (!WorldGen.InWorld(x, y, 2))
                break;
            Tile t = Main.tile[x, y];
            if (t.HasTile && (Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]))
                return y * 16f;
        }
        return de.Y + 160f;
    }

    // ---- 3. mão que agarra: um braço varre a arena na altura do jogador
    void Agarrando(Player alvo, int t)
    {
        if (t == 1 && Servidor)
        {
            Aux = Main.rand.NextBool() ? 1f : -1f;
            NPC.netUpdate = true;
        }
        float lado = Aux == 0 ? 1f : Aux;
        Mover(alvo.Center + new Vector2(-lado * 160f, -117f), 10f * R, 0.05f);
        if (t == 2)
        {
            Tocar("agarrar", 0.8f, -0.2f);
            if (Servidor)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), alvo.Center - new Vector2(lado * 1150f, 0f), Vector2.Zero,
                    ModContent.ProjectileType<ProjAviso>(), 0, 0f, Main.myPlayer, 2300f, lado > 0 ? 0f : MathHelper.Pi, 7);
        }
        if (t == 52 && Servidor)
        {
            Projectile.NewProjectile(NPC.GetSource_FromAI(), alvo.Center - new Vector2(lado * 1150f, 0f), new Vector2(lado * 15f * Math.Min(1.3f, R), 0f),
                ModContent.ProjectileType<ProjMao>(), Escala.Proj(70), 0f, Main.myPlayer, NPC.whoAmI);
            Tocar("agarrar");
        }
        if (t > 52 + 160 + 130 && Servidor)
            Mudar(Pairar);
    }

    // ---- 4. ecos dos pilares: solar, vórtice, nebulosa e poeira estelar, em sequência
    void EcosDosPilares(Player alvo, int t)
    {
        const int Passo = 110;
        int sub = t / Passo, lt = t % Passo;
        Mover(alvo.Center + new Vector2(0f, -126f), 11f * R, 0.05f);
        if (sub > 3)
        {
            if (Servidor)
                Mudar(Pairar);
            return;
        }
        if (lt == 0)
        {
            Tocar("rugido", 0.55f, 0.2f + sub * 0.1f);
            Tremor(6f);
        }
        if (!Main.dedServ && Main.rand.NextBool(2))
        {
            int[] po = { DustID.SolarFlare, DustID.Vortex, DustID.PinkTorch, DustID.BlueTorch };
            Dust.NewDustPerfect(PontoCoracao + Main.rand.NextVector2Circular(60f, 60f), po[sub], Main.rand.NextVector2Circular(3f, 3f), 0, default, 1.6f).noGravity = true;
        }
        switch (sub)
        {
            case 0: // pilar solar: chuva de fogo
                if (lt >= 10 && lt <= 92 && lt % Math.Max(3, (int)(6 / R)) == 0)
                    Atirar(new Vector2(alvo.Center.X + Main.rand.NextFloat(-750f, 750f), alvo.Center.Y - 680f),
                        new Vector2(Main.rand.NextFloat(-1.2f, 1.2f), 7f), 75, 68 + Main.rand.Next(4),
                        ProjChefe.Gravidade | ProjChefe.Queima | ProjChefe.Brilho | ProjChefe.Cor(4), 1.3f);
                break;
            case 1: // pilar do vórtice: um redemoinho que puxa e solta raios
                if (lt == 8 && Servidor)
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), alvo.Center + new Vector2(Main.rand.NextFloat(-380f, 380f), -170f), Vector2.Zero,
                        ModContent.ProjectileType<ProjVortice>(), Escala.Proj(80), 0f, Main.myPlayer, 170f);
                break;
            case 2: // pilar da nebulosa: névoa que tira a visão e orbes que perseguem
                if (lt == 4 && !Main.dedServ && Main.LocalPlayer.Distance(NPC.Center) < 2600f)
                    Main.LocalPlayer.AddBuff(BuffID.Darkness, 300);
                if (lt >= 10 && lt <= 90 && lt % 16 == 0)
                {
                    Vector2 v = (alvo.Center - PontoCoracao).SafeNormalize(Vector2.UnitY).RotatedByRandom(1.2) * 6.5f;
                    Atirar(PontoCoracao, v, 70, 52 + Main.rand.Next(2), ProjChefe.Teleguiado | ProjChefe.Brilho | ProjChefe.Cor(6), 1.4f);
                }
                break;
            case 3: // pilar da poeira estelar: dois dragões de estrelas que serpenteiam até o jogador
                if ((lt >= 10 && lt < 34 || lt >= 56 && lt < 80) && lt % 3 == 1)
                {
                    float ang = lt < 40 ? -0.9f : 0.9f;
                    Vector2 v = (alvo.Center - PontoCoracao).SafeNormalize(Vector2.UnitY).RotatedBy(ang) * 10f;
                    Atirar(PontoCoracao, v, 65, lt % 6 == 1 ? 62 : 63,
                        ProjChefe.Teleguiado | ProjChefe.Onda | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2), 1.3f);
                }
                break;
        }
    }

    // ---- 5. raio do olho verdadeiro: aviso, depois o raio varre a tela e deixa brasas
    void RaioDoOlho(Player alvo, int t)
    {
        NPC.velocity *= 0.9f;
        const int Aviso = 60, Duracao = 150;
        if (t == 1 && Servidor)
        {
            Aux = (alvo.Center - PontoCoracao).ToRotation();
            NPC.netUpdate = true;
            Projectile.NewProjectile(NPC.GetSource_FromAI(), PontoCoracao, Vector2.Zero, ModContent.ProjectileType<ProjAviso>(), 0, 0f,
                Main.myPlayer, 2600f, Aux, 7);
        }
        if (t == Aviso)
        {
            Tocar("raio_peito");
            Tremor(10f);
            if (Servidor)
            {
                float lado = Main.rand.NextBool() ? 1f : -1f;
                // começa um pouco antes do jogador e varre por ele
                Projectile.NewProjectile(NPC.GetSource_FromAI(), PontoCoracao, Vector2.Zero, ModContent.ProjectileType<ProjRaioOlho>(),
                    Escala.Proj(150), 0f, Main.myPlayer, NPC.whoAmI, Aux - lado * 0.5f, lado * (Fase == 2 ? 2.6f : 2.1f));
            }
        }
        if (t > Aviso && t < Aviso + Duracao)
            Tremor(0.6f);
        if (t > Aviso + Duracao + 30 && Servidor)
            Mudar(Pairar);
    }

    float giroCoroa = 1f, gradeY;

    // teste: "/ruptura golpe N" força o próximo golpe (2 a 14)
    public void ForcarGolpe(int g)
    {
        if (g >= Acoite && g <= Cortes && g != Agarrar && Estado != Erguer && Estado != Morrendo)
            Mudar(g);
    }

    // todo projétil comum do Senhor da Lua sai com o dobro do tamanho (fogo, estrelas, orbes)
    new int Atirar(Vector2 pos, Vector2 vel, int danoNormal, int sprite, int flags = 0, float escala = 1f) =>
        base.Atirar(pos, vel, danoNormal, sprite, flags, escala * 2f);

    // ------------------------------------------------------------------ utilidades dos golpes
    void Clarao(float k)
    {
        if (Servidor)
            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<ProjClarao>(), 0, 0f, Main.myPlayer, k);
    }

    void Aviso(Vector2 de, float comp, float ang, int cor = 7)
    {
        if (Servidor)
            Projectile.NewProjectile(NPC.GetSource_FromAI(), de, Vector2.Zero, ModContent.ProjectileType<ProjAviso>(), 0, 0f, Main.myPlayer, comp, ang, cor);
    }

    void Carga(int duracao, bool cabeca)
    {
        if (Servidor)
            Projectile.NewProjectile(NPC.GetSource_FromAI(), cabeca ? PontoCabeca : PontoCoracao, Vector2.Zero, ModContent.ProjectileType<ProjCargaLunar>(),
                0, 0f, Main.myPlayer, NPC.whoAmI, duracao, cabeca ? 1f : 0f);
    }

    int Fantasma(Vector2 pos, Vector2 vel, int tipo, int espera, int dano)
    {
        if (!Servidor)
            return -1;
        return Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<ProjFantasma>(), Escala.Proj(dano), 0f,
            Main.myPlayer, tipo, NPC.target, espera);
    }

    // ---- 6. olhos fantasmagóricos (fase 1 do original): as palmas abrem e soltam olhos que fazem a curva e perseguem
    void OlhosFantasmas(Player alvo, int t)
    {
        Mover(alvo.Center + new Vector2(0f, -117f), 9f * R, 0.05f);
        int ondas = Fase == 2 ? 4 : 3;
        int passo = Math.Max(26, (int)(46 / R));
        if (t >= 20 && (t - 20) % passo == 0 && (t - 20) / passo < ondas)
        {
            Tocar("dano", 0.6f, 0.4f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector2 m = lado < 0 ? MaoEsq : MaoDir;
                for (int i = 0; i < 4; i++)
                {
                    Vector2 v = new Vector2(lado * 5f, -7f).RotatedBy(lado * (i - 1.5f) * 0.35f) * Main.rand.NextFloat(0.9f, 1.15f);
                    Fantasma(m, v, 0, 40 + i * 6, 60);
                }
                if (!Main.dedServ)
                    for (int k = 0; k < 14; k++)
                        Dust.NewDustPerfect(m, DustID.Vortex, Main.rand.NextVector2Circular(6f, 6f), 0, default, 2f).noGravity = true;
            }
        }
        if (t > 20 + ondas * passo + 120 && Servidor)
            Mudar(Pairar);
    }

    // ---- 7. esferas fantasmagóricas: cada mão desenha um círculo de esferas em volta do jogador, que disparam uma a uma
    void EsferasFantasmas(Player alvo, int t)
    {
        Mover(alvo.Center + new Vector2((float)Math.Sin(t * 0.03f) * 260f, -120f), 9f * R, 0.05f);
        int n = Fase == 2 ? 16 : 12;
        if (t >= 30 && t < 30 + n * 4 && (t - 30) % 4 == 0)
        {
            int i = (t - 30) / 4;
            float ang = i / (float)n * MathHelper.TwoPi;
            Vector2 pos = alvo.Center + ang.ToRotationVector2() * 640f;
            Vector2 de = i % 2 == 0 ? MaoEsq : MaoDir;
            int id = Fantasma(de, (pos - de) / 18f, 1, 18 + (n - i) * 3 + 50, 65);
            if (i % 3 == 0)
                Tocar("agarrar", 0.35f, 0.5f);
        }
        if (t > 30 + n * 4 + 200 && Servidor)
            Mudar(Pairar);
    }

    // ---- 8. rajada de raios fantasmas: as duas mãos metralham em leque
    void RajadaFantasma(Player alvo, int t)
    {
        float lado = NPC.Center.X < alvo.Center.X ? -1f : 1f;
        Mover(alvo.Center + new Vector2(lado * 380f, -108f), 10f * R, 0.05f);
        int cad = Math.Max(5, (int)(9 / R));
        if (t >= 30 && t < 170 && t % cad == 0)
        {
            Vector2 m = (t / cad) % 2 == 0 ? MaoEsq : MaoDir;
            Vector2 dir = (alvo.Center + alvo.velocity * 12f - m).SafeNormalize(Vector2.UnitY);
            for (int k = -1; k <= 1; k++)
                Fantasma(m, dir.RotatedBy(k * 0.14f) * 19f, 2, 0, 55);
            if (t % (cad * 3) == 0)
                Tocar("raio_peito", 0.25f, 0.6f);
        }
        if (t > 200 && Servidor)
            Mudar(Pairar);
    }

    // ---- 9. raio mortal da cabeça (o do original, bem mais largo): carrega na cabeça e varre a arena
    void RaioMortalDaCabeca(Player alvo, int t)
    {
        NPC.velocity *= 0.9f;
        const int Carregar = 80;
        if (t == 1)
        {
            Carga(Carregar, true);
            Tocar("rugido", 0.7f, 0.2f);
            if (Servidor)
            {
                Aux = (alvo.Center - PontoCabeca).ToRotation();
                NPC.netUpdate = true;
            }
        }
        if (t == 30)
            Aviso(PontoCabeca, 3200f, Aux, 7);
        if (t == Carregar)
        {
            Tocar("raio_peito", 1.2f, -0.3f);
            Tremor(16f);
            Clarao(0.45f);
            if (Servidor)
            {
                float lado = Main.rand.NextBool() ? 1f : -1f;
                Projectile.NewProjectile(NPC.GetSource_FromAI(), PontoCabeca, Vector2.Zero, ModContent.ProjectileType<ProjRaioCabeca>(),
                    Escala.Proj(160), 0f, Main.myPlayer, NPC.whoAmI, Aux - lado * 0.8f, lado * (Fase == 2 ? 0.0185f : 0.015f));
            }
        }
        if (t > Carregar && t < Carregar + 160)
        {
            Tremor(1.2f);
            // olhos soltos durante a varredura
            if (t % 30 == 0)
                Fantasma(MaoEsq + (MaoDir - MaoEsq) * Main.rand.NextFloat(), Main.rand.NextVector2CircularEdge(6f, 6f), 0, 30, 55);
        }
        if (t > Carregar + 190 && Servidor)
            Mudar(Pairar);
    }

    // ---- 10. especial: coroa de raios (oito raios do coração que giram; o vão entre eles é o lugar seguro)
    void CoroaDeRaios(Player alvo, int t)
    {
        Mover(alvo.Center + new Vector2(0f, -81f), 7f * R, 0.04f);
        int n = Fase == 2 ? 10 : 8;
        const int Prep = 70;
        if (t == 1)
        {
            Carga(Prep, false);
            Tocar("rugido", 0.9f, -0.1f);
            if (Servidor)
            {
                Aux = Main.rand.NextFloat(MathHelper.TwoPi);
                giroCoroa = Main.rand.NextBool() ? 1f : -1f;
                NPC.netUpdate = true;
            }
        }
        if (t == 12)
            for (int i = 0; i < n; i++)
                Aviso(PontoCoracao, 3000f, Aux + i * MathHelper.TwoPi / n, 6);
        if (t == Prep)
        {
            Tocar("raio_peito", 1.3f, -0.4f);
            Tremor(20f);
            Clarao(0.55f);
            if (Servidor)
                for (int i = 0; i < n; i++)
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), PontoCoracao, Vector2.Zero, ModContent.ProjectileType<ProjRaioCoroa>(),
                        Escala.Proj(140), 0f, Main.myPlayer, NPC.whoAmI, Aux + i * MathHelper.TwoPi / n, giroCoroa * 0.009f * R);
        }
        if (t > Prep && t < Prep + 210)
        {
            Tremor(0.8f);
            // estrelas soltas entre os raios
            if (t % 24 == 0)
                Atirar(PontoCoracao, Main.rand.NextVector2CircularEdge(7f, 7f), 60, 62, ProjChefe.Brilho | ProjChefe.Acelera | ProjChefe.Cor(7), 1.4f);
        }
        if (t > Prep + 240 && Servidor)
            Mudar(Pairar);
    }

    // ---- 11. especial: grade celeste (linhas de aviso em grade em volta do jogador; viram raios que cortam a tela)
    void GradeCeleste(Player alvo, int t)
    {
        Mover(alvo.Center + new Vector2(0f, -148f), 8f * R, 0.05f);
        int ondas = Fase == 2 ? 5 : 4;
        const int Ciclo = 62, Atraso = 44;
        int onda = t / Ciclo, lt = t % Ciclo;
        if (onda < ondas)
        {
            bool vertical = onda % 2 == 0;
            bool diagonal = Fase == 2 && onda == ondas - 1;
            if (lt == 0 && Servidor)
            {
                // a grade nasce centrada perto do jogador, deslocada meio passo a cada onda
                Aux = alvo.Center.X + (onda % 2 == 0 ? 0f : 130f);
                gradeY = alvo.Center.Y + (onda % 2 == 0 ? 130f : 0f);
                NPC.netUpdate = true;
            }
            if (lt == 1)
            {
                Tocar("agarrar", 0.5f, 0.6f);
                for (int k = -4; k <= 4; k++)
                {
                    Vector2 c = vertical ? new Vector2(Aux + k * 260f, gradeY) : new Vector2(Aux, gradeY + k * 260f);
                    float ang = diagonal ? MathHelper.PiOver4 * (k % 2 == 0 ? 1 : -1) : vertical ? MathHelper.PiOver2 : 0f;
                    Aviso(c - ang.ToRotationVector2() * 2600f, 5200f, ang, 6);
                }
            }
            if (lt == Atraso)
            {
                Tocar("raio_peito", 0.8f, 0.3f);
                Tremor(9f);
                if (Servidor)
                    for (int k = -4; k <= 4; k++)
                    {
                        Vector2 c = vertical ? new Vector2(Aux + k * 260f, gradeY) : new Vector2(Aux, gradeY + k * 260f);
                        float ang = diagonal ? MathHelper.PiOver4 * (k % 2 == 0 ? 1 : -1) : vertical ? MathHelper.PiOver2 : 0f;
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), c, Vector2.Zero, ModContent.ProjectileType<ProjRaioGrade>(),
                            Escala.Proj(120), 0f, Main.myPlayer, -1, ang, 0f);
                    }
            }
        }
        else if (t > ondas * Ciclo + 40 && Servidor)
            Mudar(Pairar);
    }

    // ---- 12. especial: supernova lunar (junta a luz no coração, clarão, anel de choque com brecha e espirais de estrelas)
    void SupernovaLunar(Player alvo, int t)
    {
        const int Juntar = 130;
        if (t < Juntar)
        {
            Mover(alvo.Center + new Vector2(0f, -90f), 6f, 0.04f);
            // puxa o jogador de leve para dentro
            if (!Main.dedServ && t > 30)
            {
                Player eu = Main.LocalPlayer;
                if (!eu.dead && eu.Distance(PontoCoracao) < 2200f)
                    eu.velocity += (PontoCoracao - eu.Center).SafeNormalize(Vector2.Zero) * 0.22f;
            }
            if (t % 20 == 0)
                Tremor(2f + t / 30f);
        }
        else
            NPC.velocity *= 0.92f;
        if (t == 1)
        {
            Carga(Juntar, false);
            Tocar("rugido", 1f, -0.35f);
        }
        if (t == Juntar)
        {
            Tocar("lua_cai", 1.1f, 0.4f);
            Tremor(24f);
            Clarao(1f);
            if (Servidor)
            {
                float brecha = (alvo.Center - PontoCoracao).ToRotation() + Main.rand.NextFloat(-1.2f, 1.2f);
                Projectile.NewProjectile(NPC.GetSource_FromAI(), PontoCoracao, Vector2.Zero, ModContent.ProjectileType<ProjAnelSupernova>(),
                    Escala.Proj(150), 0f, Main.myPlayer, brecha, 27f);
                if (Fase == 2)
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), PontoCoracao, Vector2.Zero, ModContent.ProjectileType<ProjAnelSupernova>(),
                        Escala.Proj(150), 0f, Main.myPlayer, brecha + MathHelper.Pi, 18f);
            }
        }
        // três espirais de estrelas depois da explosão
        if (t > Juntar + 10 && t < Juntar + 130 && t % 5 == 0)
        {
            float giro = t * 0.11f;
            for (int k = 0; k < 3; k++)
                Atirar(PontoCoracao, (giro + k * MathHelper.TwoPi / 3f).ToRotationVector2() * 7.5f, 60, 62 + k % 2,
                    ProjChefe.Brilho | ProjChefe.Cor(k == 0 ? 7 : k == 1 ? 6 : 2), 1.3f);
        }
        if (t > Juntar + 170 && Servidor)
            Mudar(Pairar);
    }

    // ---- 13. especial: olhos verdadeiros de Cthulhu (três olhos rodeiam o jogador e disparam raios em sequência)
    void OlhosDeCthulhu(Player alvo, int t)
    {
        Mover(alvo.Center + new Vector2((float)Math.Sin(t * 0.02f) * 400f, -130f), 8f * R, 0.04f);
        if (t == 10)
        {
            Tocar("rugido", 0.8f, 0.3f);
            if (Servidor)
                for (int i = 0; i < 3; i++)
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), PontoCabeca, Vector2.Zero, ModContent.ProjectileType<ProjOlhoVerdadeiro>(),
                        Escala.Proj(120), 0f, Main.myPlayer, NPC.whoAmI, i * MathHelper.TwoPi / 3f, 80 + i * 40);
        }
        // a cabeça segue soltando olhos fantasmas
        if (t > 60 && t < 320 && t % 40 == 0)
            Fantasma(PontoCabeca, Main.rand.NextVector2CircularEdge(7f, 7f), 0, 30, 55);
        if (t > 360 && Servidor)
            Mudar(Pairar);
    }

    // ---- 14. especial: prisma do fim (sete raios coloridos abertos em leque que se fecham e perseguem o jogador)
    void PrismaDoFim(Player alvo, int t)
    {
        const int Prep = 75;
        if (t < Prep)
            Mover(alvo.Center + new Vector2(0f, -153f), 8f, 0.05f);
        else
            NPC.velocity *= 0.93f;
        if (t == 1)
        {
            Carga(Prep, true);
            Tocar("rugido", 0.9f, 0.45f);
        }
        if (t == Prep)
        {
            Tocar("raio_peito", 1.2f, 0.5f);
            Tremor(14f);
            Clarao(0.4f);
            if (Servidor)
                for (int i = 0; i < 7; i++)
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), PontoCabeca, Vector2.Zero, ModContent.ProjectileType<ProjRaioPrisma>(),
                        Escala.Proj(130), 0f, Main.myPlayer, NPC.whoAmI, i, NPC.target);
        }
        if (t > Prep && t < Prep + 230)
            Tremor(0.7f);
        if (t > Prep + 260 && Servidor)
            Mudar(Pairar);
    }

    // ---- 15. especial: cortes celestes (some e reaparece do outro lado; cortes de luz cruzam o jogador em sequência rápida)
    void CortesCelestes(Player alvo, int t)
    {
        int cortes = Fase == 2 ? 10 : 7;
        const int Cada = 16;
        if (t == 1)
        {
            Tocar("rugido", 0.7f, 0.6f);
            Clarao(0.3f);
            // reaparece do outro lado do jogador
            Vector2 de = NPC.Center;
            NPC.Center = alvo.Center + new Vector2((NPC.Center.X < alvo.Center.X ? 1f : -1f) * 520f, -117f);
            NPC.velocity = Vector2.Zero;
            if (!Main.dedServ)
                for (int k = 0; k < 40; k++)
                {
                    Dust.NewDustPerfect(de + Main.rand.NextVector2Circular(300f, 400f), DustID.Vortex, Main.rand.NextVector2Circular(9f, 9f), 0, default, 2.2f).noGravity = true;
                    Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(300f, 400f), DustID.Vortex, Main.rand.NextVector2Circular(9f, 9f), 0, default, 2.2f).noGravity = true;
                }
        }
        Mover(alvo.Center + new Vector2(0f, -117f), 6f, 0.03f);
        int i = (t - 10) / Cada, lt = (t - 10) % Cada;
        if (t >= 10 && i < cortes)
        {
            if (lt == 0)
            {
                if (Servidor)
                {
                    Aux = Main.rand.NextFloat(MathHelper.Pi);
                    NPC.netUpdate = true;
                }
                // mira um pouco à frente de onde o jogador vai
                Vector2 c = alvo.Center + alvo.velocity * 14f;
                giroCoroa = c.X; gradeY = c.Y;
                Aviso(c - Aux.ToRotationVector2() * 2600f, 5200f, Aux, 6);
            }
            if (lt == Cada - 1)
            {
                Tocar("acoite", 0.7f, 0.5f);
                Tremor(6f);
                if (Servidor)
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(giroCoroa, gradeY), Vector2.Zero, ModContent.ProjectileType<ProjRaioGrade>(),
                        Escala.Proj(130), 0f, Main.myPlayer, -1, Aux, 0f);
            }
        }
        if (t > 10 + cortes * Cada + 30 && Servidor)
            Mudar(Pairar);
    }

    // ---- fase 2: a lua cai
    void QuedaDaLua()
    {
        int q = (int)NPC.localAI[0];
        int falta = (TempoQueda - q) / 60;
        if (!Main.dedServ && (q == 1 || q == TempoQueda - 1200 || q == TempoQueda - 600 || (q >= TempoQueda - 300 && q < TempoQueda && (TempoQueda - q) % 60 == 0)))
            Main.NewText(TextoQueda.Value.Replace("{0}", Math.Max(1, falta).ToString()), 255, 120, 90);
        float p = q / (float)TempoQueda;
        if (p > 0.6f)
            Tremor((p - 0.6f) * 3f);
        // o impacto se repete a cada segundo: quem escapou de um (pelo Coração, por exemplo) não escapa do próximo
        if (q >= TempoQueda && (q - TempoQueda) % 60 == 0)
        {
            if (q == TempoQueda)
                Tocar("lua_cai", 1.2f);
            Tremor(24f);
            if (!Main.dedServ)
            {
                Player eu = Main.LocalPlayer;
                if (!eu.dead && eu.Distance(NPC.Center) < 5000f)
                    eu.KillMe(PlayerDeathReason.ByCustomReason(TextoEsmagado.Value.Replace("{0}", eu.name)), 999999, 0);
            }
        }
    }

    protected override void AoMudarFase(int nova)
    {
        NPC.localAI[0] = 0f;
        Tocar("lua_cai", 0.8f, 0.3f);
        Tremor(16f);
        Empurrar(1100f, 13f);
        Clarao(0.8f);
    }

    protected override void AoTransicionar(int t)
    {
        if (t == 1)
            Tocar("rugido", 1f, -0.25f);
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustPerfect(PontoCoracao, DustID.Vortex, Main.rand.NextVector2Circular(8f, 8f), 0, default, 2f).noGravity = true;
    }

    protected override void AoMorrerAnim(int t)
    {
        if (t % 20 == 0)
            Tremor(8f);
        if (!Main.dedServ)
        {
            for (int k = 0; k < 3; k++)
            {
                Dust d = Dust.NewDustDirect(NPC.position - new Vector2(160f, 240f), NPC.width + 320, NPC.height + 400, DustID.Vortex, 0f, -2f, 0, default, 2.4f);
                d.noGravity = true;
            }
            Lighting.AddLight(NPC.Center, 1f, 1.6f, 1.3f);
        }
    }

    // ------------------------------------------------------------------ desenho do fundo: a lua
    public override void DesenharNoFundo(SpriteBatch sb, float opacidade)
    {
        var tex = ModContent.Request<Texture2D>("Ruptura/Content/NPCs/Chefes/LuaRestaurada/Lua", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
        float W = Main.screenWidth, H = Main.screenHeight;
        Vector2 pos;
        float esc;
        Color cor = Color.White * Math.Min(1f, opacidade * 1.2f);
        if (Fase == 2 && Estado != Transicao)
        {
            float p = MathHelper.Clamp(NPC.localAI[0] / TempoQueda, 0f, 1f);
            float e = p * p;
            pos = new Vector2(MathHelper.Lerp(W * 0.72f, W * 0.5f, p), MathHelper.Lerp(H * 0.2f, H * 0.5f, e));
            esc = MathHelper.Lerp(2.5f, Math.Max(W, H) * 1.4f / tex.Width, e);
            cor = Color.Lerp(cor, new Color(255, 190, 170), p * 0.5f);
        }
        else
        {
            float cresce = Estado == Erguer ? Math.Min(1f, Timer / DuracaoErguer) : 1f;
            pos = new Vector2(W * 0.72f, H * 0.2f);
            esc = MathHelper.Lerp(1.2f, 2.5f, cresce);
        }
        sb.Draw(tex, pos, null, cor, 0f, tex.Size() / 2f, esc, SpriteEffects.None, 0f);
    }

    // ------------------------------------------------------------------ saque
    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        // o saque normal do Senhor da Lua (que ficou guardado quando o núcleo morreu) sai aqui, mais o da fase Restaurada
        try
        {
            foreach (IItemDropRule r in Main.ItemDropsDB.GetRulesForNPCID(NPCID.MoonLordCore, false))
                npcLoot.Add(r);
        }
        catch (Exception) { }
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<BolsaLuaRestaurada>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in SaqueLua.Regras(false))
            normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void BossLoot(ref int potionType, ref int potionStack, ref int heartStack)
    {
        potionType = ItemID.SuperHealingPotion;
    }

    public override void OnKill()
    {
        NPC.SetEventFlagCleared(ref NPC.downedMoonlord, GameEventClearedID.DefeatedMoonlord);
        NPC.SetEventFlagCleared(ref RupturaWorldSystem.DownedLuaRestaurada, -1);
    }
}

// Caixas de acerto invisíveis na cabeça e nas mãos. Compartilham a vida do corpo (realLife) e machucam ao toque.
// ai[0] = corpo, ai[1] = parte (0 cabeça, 1 mão esquerda, 2 mão direita)
public class ParteDoSenhor : ModNPC
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true;
        NPCID.Sets.DontDoHardmodeScaling[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = NPC.height = 320;
        NPC.lifeMax = 1000;
        NPC.damage = 80;
        NPC.defense = 50;
        NPC.knockBackResist = 0f;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.aiStyle = -1;
        NPC.dontCountMe = true;
        NPC.npcSlots = 0f;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.value = 0;
        NPC.netAlways = true;
        for (int i = 0; i < NPC.buffImmune.Length; i++)
            NPC.buffImmune[i] = true;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.damage = (int)(80 * Escala.Dano);
    }

    public override bool CheckActive() => false;

    public override void AI()
    {
        int dono = (int)NPC.ai[0];
        NPC corpo = Main.npc[dono];
        if (dono < 0 || dono >= Main.maxNPCs || !corpo.active || corpo.ModNPC is not SenhorDaLuaRestaurado s)
        {
            NPC.active = false;
            NPC.life = 0;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
            return;
        }
        NPC.realLife = dono;
        NPC.life = corpo.life;
        NPC.lifeMax = corpo.lifeMax;
        NPC.defense = corpo.defense;
        NPC.dontTakeDamage = corpo.dontTakeDamage;
        Vector2 off;
        int parte = (int)NPC.ai[1];
        if (parte == 0)
        {
            off = FolhaLua.Cabeca;
            NPC.width = 360; NPC.height = 400;
        }
        else
        {
            off = parte == 1 ? FolhaLua.MaoE : FolhaLua.MaoD;
            NPC.width = 300; NPC.height = 256;
        }
        NPC.Center = corpo.Center + off * corpo.scale;
        NPC.velocity = corpo.velocity;
        NPC.target = corpo.target;
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.BossNoCheese;
        return false;
    }

    public override bool CheckDead()
    {
        // a morte é do corpo: aqui só repassa
        NPC corpo = Main.npc[(int)NPC.ai[0]];
        if (corpo.active && corpo.ModNPC is SenhorDaLuaRestaurado && Main.netMode != NetmodeID.MultiplayerClient)
        {
            corpo.life = 0;
            corpo.checkDead();
        }
        NPC.life = 1;
        return false;
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ)
            return;
        for (int i = 0; i < 3; i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Vortex, hit.HitDirection * 2f, -1f).noGravity = true;
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => false;
}

// O núcleo do Senhor da Lua, ao morrer, guarda o saque e ergue o corpo restaurado no mesmo lugar.
public class LuaRestauradaGlobal : GlobalNPC
{
    public override bool PreKill(NPC npc)
    {
        if (npc.type != NPCID.MoonLordCore || Main.netMode == NetmodeID.MultiplayerClient)
            return true;
        int tipo = ModContent.NPCType<SenhorDaLuaRestaurado>();
        if (NPC.AnyNPCs(tipo))
            return true;
        int n = NPC.NewNPC(npc.GetSource_FromAI(), (int)npc.Center.X, (int)npc.Center.Y + 100, tipo);
        if (n >= 0 && n < Main.maxNPCs)
        {
            Main.npc[n].target = npc.target;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, number: n);
            return false;   // o saque sai quando o Restaurado morrer
        }
        return true;
    }
}
