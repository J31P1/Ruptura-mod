using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Musica;
using Ruptura.Common.Systems;
using Ruptura.Common.Historia;
using Ruptura.Common.UI;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes;

// Escala do conceito: vida e dano por modo. Ruptura e Impossível valem por cima de qualquer dificuldade do jogo.
public static class Escala
{
    public static int Modo => RupturaWorldSystem.ModoDificuldade;   // 0 jogo base, 1 Ruptura, 2 Impossível

    public static float Vida => Modo == 2 ? 4f : Modo == 1 ? 3f : Main.masterMode ? 2.5f : Main.expertMode ? 2f : 1f;
    public static float Dano => Modo == 2 ? 2.5f : Modo == 1 ? 2.4f : Main.masterMode ? 2f : Main.expertMode ? 1.6f : 1f;

    // O jogo já multiplica o dano de projéteis hostis por 2 no Expert e 3 no Mestre; aqui só se completa a tabela.
    public static float MultJogo => Main.masterMode ? 3f : Main.expertMode ? 2f : 1f;
    public static int Proj(int baseNormal) => Math.Max(1, (int)(baseNormal * Dano / MultJogo));

    // Ritmo dos ataques: mais rápido nos modos difíceis.
    public static float Ritmo => (Modo == 2 ? 1.35f : Modo == 1 ? 1.25f : Main.masterMode ? 1.15f : Main.expertMode ? 1.08f : 1f) * (Main.hardMode ? 1.1f : 1f);
}

// Base dos chefes com folha em grade: fases por vida, transição animada e invulnerável, morte animada,
// barra de vida temática, fundo próprio e música do pacote de trilha. Decisões aleatórias só no servidor.
// quem dispara lasers presos a si diz de onde eles saem (boca, olho, canhão)
public interface IOrigemLaser { Vector2 OrigemDoLaser { get; } }

public abstract class ChefeBase : ModNPC, IOrigemLaser
{
    public virtual Vector2 OrigemDoLaser => NPC.Center;
    public const int Transicao = -1, Morrendo = -2, Apresentacao = -3;

    protected ref float Estado => ref NPC.ai[0];
    protected ref float Timer => ref NPC.ai[1];
    protected ref float Aux => ref NPC.ai[2];
    public int Fase => Math.Max(1, (int)NPC.ai[3]);

    // ---- o que cada chefe define
    protected abstract int QL { get; }
    protected abstract int QA { get; }
    protected abstract int Colunas { get; }
    protected abstract int TotalFases { get; }
    protected abstract float[] Limiares { get; }           // fração de vida para sair de cada fase
    protected abstract Anim AnimTransicao(int deFase);
    protected abstract Anim AnimMorte { get; }
    protected abstract int VidaBase { get; }
    protected abstract int DanoBase { get; }
    protected abstract int DefesaBase { get; }
    protected abstract string NomeTrilha { get; }
    protected virtual int MusicaReserva => MusicID.Boss2;
    public abstract string Fundo { get; }
    public abstract Color CorTema { get; }
    protected abstract ModBossBar Barra { get; }
    protected abstract void IA(Player alvo);
    // quadro do estado normal: animação, ticks por quadro, repete?
    protected abstract (Anim anim, int ticks, bool loop) AnimEstado();

    protected virtual int DuracaoTransicao => 68;
    protected virtual int DuracaoMorte => 102;
    protected virtual bool VoaSempre => true;
    protected virtual void AoMudarFase(int nova) { }
    protected virtual void AoTransicionar(int t) { }
    protected virtual void AoMorrerAnim(int t) { }

    // ---- cópia pequena do chefe usada como lacaio: mesmo tipo, mesmo desenho e os mesmos golpes, tudo reduzido.
    // Nasce com MarcaLacaio em ai[2] (NPC.NewNPC(..., ai2: MarcaLacaio, ai3: fase)). Não tem barra, fala, saque nem troca de
    // fase própria: acompanha a fase do chefe de verdade e some quando ele morre. Assim não é preciso um tipo novo de NPC.
    public const float MarcaLacaio = 7777f;
    public bool Lacaio { get; private set; }
    bool lacaioVisto;
    protected virtual float EscalaLacaio => 0.25f;   // tamanho em relação ao chefe
    protected virtual int VidaLacaio => 60;
    protected virtual int DanoLacaio => 12;
    protected virtual void AoVirarLacaio() { }

    void VirarLacaio()
    {
        Lacaio = true;
        falaPronta = true;
        NPC.boss = false;
        try { NPC.BossBar = null; } catch (Exception) { }
        Music = -1;
        NPC.npcSlots = 0.5f;
        NPC.value = 0f;
        NPC.lifeMax = Math.Max(1, (int)(VidaLacaio * Escala.Vida));
        NPC.life = NPC.lifeMax;
        NPC.damage = Math.Max(1, (int)(DanoLacaio * Escala.Dano));
        NPC.defense = DefesaBase / 3;
        NPC.knockBackResist = 0.35f;
        NPC.scale = EscalaLacaio;
        Vector2 pe = NPC.Bottom;
        NPC.width = Math.Max(12, (int)(NPC.width * EscalaLacaio));
        NPC.height = Math.Max(12, (int)(NPC.height * EscalaLacaio));
        NPC.Bottom = pe;
        AoVirarLacaio();
    }

    public static int ContarLacaios(int tipo)
    {
        int c = 0;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == tipo && (n.ai[2] == MarcaLacaio || n.ModNPC is ChefeBase cb && cb.Lacaio)) c++;
        }
        return c;
    }

    // o chefe de verdade do mesmo tipo (para o lacaio seguir a fase dele)
    protected bool DonoDoLacaio(out NPC dono)
    {
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == NPC.type && n.whoAmI != NPC.whoAmI && n.ModNPC is ChefeBase cb && !cb.Lacaio && n.ai[2] != MarcaLacaio) { dono = n; return true; }
        }
        dono = default;
        return false;
    }

    void SumirLacaio()
    {
        if (!Main.dedServ)
            for (int i = 0; i < 10; i++)
                Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, PoeiraTema, Main.rand.NextFloat(-2f, 2f), -2f, 0, default, 1.1f).noGravity = true;
        NPC.life = 0;
        NPC.active = false;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    public override void BossHeadSlot(ref int index) { if (Lacaio || NPC.ai[2] == MarcaLacaio) index = -1; }

    // ---- falas: apresentação antes da luta e agonia antes da animação de morte (texto em Common/Historia/FalasChefes)
    protected virtual string ChaveFala => GetType().Name;
    protected virtual string ChaveDaFase => GetType().Name;   // a fala curta de cada troca de fase
    protected virtual bool TemApresentacao => true;   // falso: a fala aparece sem segurar o chefe (quem já tem entrada própria)
    bool falaPronta, falaMostrada, morteMostrada;
    int falaDaFase = 1;
    string[] falaEntrada = Array.Empty<string>();
    public static bool EmCena(NPC n) => !n.IsNull && n.active && n.ModNPC is ChefeBase && (n.ai[0] == Apresentacao || n.ai[0] == Morrendo);

    // onde o chefe fica enquanto fala: voadores chegam perto do jogador, quem anda espera no chão
    protected virtual void PoseDeApresentacao(Player alvo)
    {
        if (ChaoDeVerdade) { PisoReal(); NPC.velocity.X *= 0.85f; Olhar(alvo.Center); return; }
        if (PisaNoAr) { PisoVirtual(alvo); NPC.velocity.X *= 0.85f; return; }
        if (!VoaSempre) { NPC.velocity.X *= 0.85f; return; }
        float lado = NPC.Center.X < alvo.Center.X ? -1f : 1f;
        Vector2 ponto = alvo.Center + new Vector2(lado * Math.Max(380f, NPC.width * 0.8f + 220f), -Math.Max(160f, NPC.height * 0.3f));
        Vector2 v = (ponto - NPC.Center) * 0.05f;
        if (v.Length() > 14f) v = v.SafeNormalize(Vector2.Zero) * 14f;
        NPC.velocity = Vector2.Lerp(NPC.velocity, v, 0.12f);
    }

    void Agonia()
    {
        Timer++;
        NPC.velocity *= 0.9f;
        NPC.dontTakeDamage = true;
        if (!morteMostrada)
        {
            morteMostrada = true;
            Dialogo.Iniciar(NPC, NPC.TypeName, CorTema, FalasChefes.Morte(ChaveFala));
        }
        if (Main.dedServ) return;
        // treme e solta brasas da cor do chefe enquanto fala as últimas palavras
        NPC.position.X += Main.rand.NextFloat(-1.5f, 1.5f);
        if (Main.rand.NextBool(3))
        {
            Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, PoeiraTema, 0f, -1.5f, 0, default, 1.3f);
            d.noGravity = true;
        }
        Lighting.AddLight(NPC.Center, CorTema.R / 400f, CorTema.G / 400f, CorTema.B / 400f);
    }

    // efeitos de tela do chefe: o fundo pulsa e a barra brilha no compasso, quando o chefe quer
    public virtual float PulsoFundo => 0f;
    public virtual float PulsoBarra => 0f;

    // desenho extra por trás de tudo, logo depois do fundo do chefe (ex.: a lua que cai). Só no cliente.
    public virtual void DesenharNoFundo(SpriteBatch sb, float opacidade) { }

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 1;
        NPCID.Sets.MPAllowedEnemies[Type] = true;
        NPCID.Sets.BossBestiaryPriority.Add(Type);
        NPCID.Sets.TrailCacheLength[Type] = 6;
        NPCID.Sets.TrailingMode[Type] = 0;
    }

    public override void SetDefaults()
    {
        NPC.width = 100;
        NPC.height = 100;
        NPC.lifeMax = VidaBase;
        NPC.damage = DanoBase;
        NPC.defense = DefesaBase;
        NPC.knockBackResist = 0f;
        NPC.boss = true;
        NPC.npcSlots = 10f;
        NPC.aiStyle = -1;
        NPC.noGravity = VoaSempre;
        NPC.noTileCollide = VoaSempre;
        NPC.lavaImmune = true;
        NPC.value = Item.buyPrice(gold: 5);
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.NPCDeath6;
        NPC.ai[3] = 1;
        if (!Main.dedServ)
            Music = Trilha.Slot(NomeTrilha, MusicaReserva);
        try { NPC.BossBar = Barra; } catch (Exception) { }
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        float jogadores = 1f + 0.35f * Math.Max(0, numPlayers - 1);
        NPC.lifeMax = (int)(VidaBase * Escala.Vida * jogadores);
        NPC.damage = (int)(DanoBase * Escala.Dano);
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.BossNoCheese;
        if (Estado == Morrendo || Estado == Transicao || Estado == Apresentacao) return false;
        if (NucleoContato < 1f && !GolpeDeCorpo)
        {
            // chefe gigante: fora das investidas, só o miolo do corpo machuca ao toque
            Rectangle r = NPC.Hitbox;
            r.Inflate(-(int)(r.Width * (1f - NucleoContato) / 2f), -(int)(r.Height * (1f - NucleoContato) / 2f));
            if (!r.Intersects(target.Hitbox)) return false;
        }
        return true;
    }

    // ---- porte: o que muda quando o chefe é desenhado gigante
    protected virtual float EscalaTiro => 1f;       // multiplica a escala de todo projétil de Atirar
    protected virtual float Folga => 0f;            // distância mínima entre o centro do chefe e o jogador nos voos de Voar
    protected virtual float NucleoContato => 1f;    // fração central da caixa que machuca ao toque
    protected virtual bool GolpeDeCorpo => false;   // durante investidas e pisões a caixa inteira machuca
    protected virtual bool PisaNoAr => false;       // anda com PisoVirtual: não precisa do resgate de quem cai
    protected virtual bool ChaoDeVerdade => false;  // anda com PisoReal: fica no terreno mesmo se o jogador voar

    float pisoSuave;
    int resgate;
    protected bool NoPiso;

    static bool Solido(int x, int y)
    {
        Tile t = Main.tile[x, y];
        return t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType];
    }

    // topo do chão na coluna x, procurando de yDe para baixo. Se já começa dentro da terra, sobe um pouco atrás da superfície.
    protected static bool AcharChao(float x, float yDe, int maxBlocos, out float y)
    {
        int tx = (int)(x / 16f), ty = (int)(yDe / 16f);
        y = yDe;
        if (!WorldGen.InWorld(tx, ty, 14)) return false;
        if (Solido(tx, ty))
        {
            for (int k = 0; k < 14; k++)
            {
                if (ty <= 14) return false;
                if (!Solido(tx, ty - 1)) { y = ty * 16f; return true; }
                ty--;
            }
            return false;
        }
        for (int k = 0; k < maxBlocos; k++, ty++)
        {
            if (!WorldGen.InWorld(tx, ty, 14)) return false;
            if (Solido(tx, ty)) { y = ty * 16f; return true; }
        }
        return false;
    }

    // Parede à frente de quem anda no piso virtual: a coluna logo adiante tem blocos sólidos na altura do corpo
    // (acima de um degrau que dá para subir). Usado para as investidas rasteiras pararem em vez de atravessar o morro.
    protected bool ParedeAFrente(int dir, float degrau = 72f, int minimo = 3)
    {
        int tx = (int)((NPC.Center.X + dir * (NPC.width * 0.5f + 14f)) / 16f);
        int yTopo = (int)((NPC.Bottom.Y - Math.Max(degrau + 48f, NPC.height * 0.85f)) / 16f), yPe = (int)((NPC.Bottom.Y - degrau) / 16f);
        int solidos = 0;
        for (int ty = yTopo; ty <= yPe; ty++)
            if (WorldGen.InWorld(tx, ty, 5) && Solido(tx, ty) && ++solidos >= minimo) return true;
        return false;
    }

    // Andar de gigante: ignora os blocos e pisa num chão imaginário que acompanha o terreno perto do jogador,
    // então nunca cai de ilha, nunca entala em túnel e nunca fica longe demais na vertical. Devolve true se está no chão.
    protected bool PisoVirtual(Player alvo, float gravidade = 0.8f)
    {
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        float de = alvo.Bottom.Y - 220f;
        float piso = float.MaxValue;
        for (int s = -1; s <= 1; s++)
            if (AcharChao(NPC.Center.X + s * NPC.width * 0.25f, de, 60, out float y)) piso = Math.Min(piso, y);
        if (piso == float.MaxValue)
            piso = AcharChao(alvo.Center.X, alvo.Bottom.Y - 40f, 40, out float yj) ? yj : alvo.Bottom.Y + 200f;
        piso = MathHelper.Clamp(piso, alvo.Bottom.Y - 460f, alvo.Bottom.Y + 420f);
        if (pisoSuave == 0f || Math.Abs(pisoSuave - piso) > 2400f) pisoSuave = piso;
        pisoSuave = MathHelper.Lerp(pisoSuave, piso, 0.08f);

        float falta = pisoSuave - NPC.Bottom.Y;   // > 0: o chefe está acima do chão
        if (NPC.velocity.Y < 0f || falta > 8f)
        {
            NPC.velocity.Y = Math.Min(NPC.velocity.Y + gravidade, 24f);
            if (NPC.velocity.Y > 0f && NPC.Bottom.Y + NPC.velocity.Y >= pisoSuave)
            {
                NPC.position.Y = pisoSuave - NPC.height;
                NPC.velocity.Y = 0f;
                return NoPiso = true;
            }
            return NoPiso = false;
        }
        NPC.position.Y += Math.Max(falta, -18f);
        NPC.velocity.Y = 0f;
        return NoPiso = falta > -40f;
    }

    // topo do terreno na coluna x para quem tem os pés em yPe: procura de (yPe - degrau) para baixo.
    // Se já começa dentro da terra (parede, ou o chefe nasceu enterrado), sobe até achar o ar.
    static bool ChaoReal(float x, float yPe, float degrau, out float y)
    {
        int tx = (int)(x / 16f), ty = (int)((yPe - degrau) / 16f);
        y = yPe;
        if (!WorldGen.InWorld(tx, ty, 14)) return false;
        if (Solido(tx, ty))
        {
            for (int k = 0; k < 90; k++)
            {
                if (ty <= 14) return false;
                if (!Solido(tx, ty - 1)) { y = ty * 16f; return true; }
                ty--;
            }
            return false;
        }
        for (int k = 0; k < 160; k++, ty++)
        {
            if (!WorldGen.InWorld(tx, ty, 14)) return false;
            if (Solido(tx, ty)) { y = ty * 16f; return true; }
        }
        return false;
    }

    int presoNaParede;
    protected bool Escalando => presoNaParede > 45;

    // Andar no chão de verdade: pisa no terreno que está debaixo do próprio chefe, sem olhar a altura do jogador
    // (quem voa deixa o chefe no chão). Sobe degraus de até `degrau` px andando; parede mais alta segura o passo e,
    // se ele insistir contra ela por um tempo, escala devagar por cima. Nunca atravessa o morro. Devolve true se está no chão.
    protected bool PisoReal(float gravidade = 0.8f, float degrau = 56f)
    {
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        float pe = NPC.Bottom.Y;
        int lado = Math.Sign(NPC.velocity.X);
        if (lado != 0 && ParedeAFrente(lado, degrau + 8f, 2)) presoNaParede++;
        else if (presoNaParede > 0 && (lado != 0 || !Escalando)) presoNaParede = Math.Max(0, presoNaParede - 3);
        float passo = Escalando ? degrau + 16f * 24f : degrau;

        float piso = float.MaxValue, parede = float.MaxValue;
        for (int s = -2; s <= 2; s++)
        {
            if (!ChaoReal(NPC.Center.X + s * NPC.width * 0.22f, pe, degrau, out float y)) continue;
            if (y < pe - passo - 1f) parede = Math.Min(parede, y);   // mais alto que um degrau: é parede, não chão
            else piso = Math.Min(piso, y);
        }
        if (piso == float.MaxValue) piso = parede;                   // enterrado dos dois lados: sai por cima
        if (piso == float.MaxValue)
        {
            // sem chão por baixo (beira do mundo): não deixa cair para fora
            if (pe > (Main.maxTilesY - 60) * 16f) { NPC.position.Y = (Main.maxTilesY - 60) * 16f - NPC.height; NPC.velocity.Y = 0f; return NoPiso = true; }
            NPC.velocity.Y = Math.Min(NPC.velocity.Y + gravidade, 24f);
            return NoPiso = false;
        }
        if (!Escalando && lado != 0 && presoNaParede > 0) NPC.velocity.X = 0f;   // a parede segura o passo
        else if (Escalando) NPC.velocity.X = MathHelper.Clamp(NPC.velocity.X, -2.5f, 2.5f);

        if (pisoSuave == 0f || Math.Abs(pisoSuave - piso) > 2400f) pisoSuave = pe;
        // subir é devagar (degrau ou escalada); descer é queda
        pisoSuave = piso < pisoSuave ? Math.Max(piso, pisoSuave - (Escalando ? 5f : 9f)) : piso;

        float falta = pisoSuave - NPC.Bottom.Y;   // > 0: o chefe está acima do chão
        if (NPC.velocity.Y < 0f || falta > 8f)
        {
            NPC.velocity.Y = Math.Min(NPC.velocity.Y + gravidade, 24f);
            if (NPC.velocity.Y > 0f && NPC.Bottom.Y + NPC.velocity.Y >= pisoSuave)
            {
                NPC.position.Y = pisoSuave - NPC.height;
                NPC.velocity.Y = 0f;
                return NoPiso = true;
            }
            return NoPiso = false;
        }
        NPC.position.Y += falta;
        NPC.velocity.Y = 0f;
        return NoPiso = true;
    }

    // chefe que anda nos blocos e ficou para trás (caiu de uma ilha, ficou preso): volta voando até perto do jogador
    bool Resgatar(Player alvo)
    {
        bool longe = NPC.Top.Y > alvo.Bottom.Y + 900f || NPC.Distance(alvo.Center) > 2600f;
        if (resgate == 0)
        {
            if (!longe) return false;
            resgate = 1;
            NPC.netUpdate = true;
        }
        resgate++;
        Vector2 quer = alvo.Center + new Vector2(0f, -260f);
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center).SafeNormalize(Vector2.Zero) * 26f, 0.15f);
        Olhar(alvo.Center);
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, PoeiraTema, 0f, 0f, 100, default, 1.6f).noGravity = true;
        if (NPC.Distance(quer) < 260f || resgate > 420)
        {
            resgate = 0;
            NPC.velocity *= 0.3f;
            NPC.noGravity = false;
            NPC.noTileCollide = false;
        }
        return true;
    }

    public override void BossLoot(ref int potionType, ref int potionStack, ref int heartStack)
    {
        potionType = ItemID.HealingPotion;
    }

    // ---- ajuda para os filhos
    protected bool Servidor => Main.netMode != NetmodeID.MultiplayerClient;

    protected void Mudar(int estado, int timer = 0)
    {
        if (Estado != estado) NPC.frameCounter = 0;   // a animação do golpe começa do quadro 0: os tiros ficam no compasso do desenho
        Estado = estado;
        Timer = timer;
        NPC.netUpdate = true;
    }

    protected SoundStyle Som(string nome, float volume = 1f, float tom = 0f)
    {
        string pasta = GetType().Name;
        return new SoundStyle($"Ruptura/Assets/Sons/Chefes/{pasta}/{nome}") { Volume = volume, Pitch = tom, MaxInstances = 3 };
    }

    protected void Tocar(string nome, float volume = 1f, float tom = 0f)
    {
        if (Main.dedServ)
            return;
        if (Lacaio) { volume *= 0.3f; tom = Math.Min(1f, tom + 0.55f); }
        try { SoundEngine.PlaySound(Som(nome, volume, tom), NPC.Center); }
        catch (Exception) { SoundEngine.PlaySound(SoundID.Item29, NPC.Center); }
    }

    static uint tickClarao;
    static Vector2 posClarao;

    protected int Atirar(Vector2 pos, Vector2 vel, int danoNormal, int sprite, int flags = 0, float escala = 1f)
    {
        if (Lacaio) { danoNormal = Math.Max(1, danoNormal * 4 / 10); escala *= 0.5f; }
        if (!Main.dedServ)
        {
            Vfx.Marca(pos);
            // clarão de boca: um por ponto por tick, só para tiros que saem do corpo
            if ((tickClarao != Main.GameUpdateCount || Vector2.DistanceSquared(posClarao, pos) > 64f)
                && Vector2.Distance(pos, NPC.Center) < Math.Max(NPC.width, NPC.height) * 1.2f + 200f)
            {
                tickClarao = Main.GameUpdateCount;
                posClarao = pos;
                Vfx.Soltar(Vfx.PGlow, pos, NPC.velocity, ProjChefe.CorEfeito(flags), 70f * escala * EscalaTiro, 9, 0f, 0.9f);
            }
        }
        if (!Servidor)
            return -1;
        return Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<ProjChefe>(),
            Escala.Proj(danoNormal), 0f, Main.myPlayer, sprite, flags, escala * EscalaTiro);
    }

    // espinheiro (estilo Vilethorn): brota em "pos" e cresce segmento a segmento na direção dada; atraso em passos de 5 ticks
    protected int Espinheiro(Vector2 pos, Vector2 dir, int segmentos, int danoNormal, int flags = 0, int atraso = 0)
    {
        if (!Servidor)
            return -1;
        return Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, dir.SafeNormalize(-Vector2.UnitY) * ProjChefe.PassoEspinho, ModContent.ProjectileType<ProjChefe>(),
            Escala.Proj(danoNormal), 0f, Main.myPlayer, ProjChefe.SpriteEspinho, flags, Math.Clamp(segmentos, 1, 40) + 100 * Math.Clamp(atraso, 0, 60));
    }

    // ---- padrões de tiro e movimento usados pelos chefes da V2 em diante
    protected void Leque(Vector2 de, Vector2 mira, int n, float abertura, float vel, int dano, int sprite, int flags, float escala = 1f)
    {
        Vector2 dir = (mira - de).SafeNormalize(Vector2.UnitY);
        if (n >= 3) Vfx.Estouro(de, ProjChefe.CorEfeito(flags), 46f * escala * EscalaTiro, 6, false);
        for (int i = 0; i < n; i++)
        {
            float a = n == 1 ? 0f : -abertura / 2f + abertura * i / (n - 1);
            Atirar(de, dir.RotatedBy(a) * vel, dano, sprite, flags, escala);
        }
    }

    protected void Anel(Vector2 c, int n, float vel, int dano, int sprite, int flags, float giro = 0f, float escala = 1f)
    {
        if (n >= 6)
        {
            Color ce = ProjChefe.CorEfeito(flags);
            Vfx.Estouro(c, ce, 60f * escala * EscalaTiro, 8, false);
            Vfx.Choque(c, ce, 260f * EscalaTiro, 20);
        }
        for (int i = 0; i < n; i++)
            Atirar(c, (MathHelper.TwoPi * i / n + giro).ToRotationVector2() * vel, dano, sprite, flags, escala);
    }

    protected void Voar(Vector2 quer, float vel, float suave = 0.07f)
    {
        if (Folga > 0f)
        {
            // chefe grande não paira em cima do jogador: o destino fica pelo menos a uma folga de distância
            Vector2 doAlvo = quer - Alvo.Center;
            if (doAlvo.Length() < Folga) quer = Alvo.Center + doAlvo.SafeNormalize(-Vector2.UnitY) * Folga;
        }
        Vector2 d = quer - NPC.Center;
        NPC.velocity = Vector2.Lerp(NPC.velocity, d.SafeNormalize(Vector2.Zero) * Math.Min(vel, d.Length() / 10f), suave);
    }

    // ponto do desenho no mundo: x e y em pixels da folha a partir do centro do quadro, com o chefe virado para a direita.
    // É daqui que saem os ataques (boca, mão, canhão), acompanhando o lado, a escala e o giro do desenho.
    protected Vector2 Ponto(float x, float y)
    {
        int face = Virado ? -1 : 1;
        Vector2 o = new Vector2(x * face, y) * NPC.scale * EscalaArte;
        if (NPC.rotation != 0f) o = o.RotatedBy(NPC.rotation);
        return NPC.Center + Desvio + o;
    }
    protected Vector2 Ponto(Vector2 p) => Ponto(p.X, p.Y);

    // lasers, raios e avisos engrossam junto com o chefe
    public float EscalaFeixe => 1f + (EscalaTiro - 1f) * 0.7f;

    public static float FeixeEm(Vector2 p)
    {
        float melhor = 4500f, esc = 1f;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (!n.active || n.ModNPC is not ChefeBase cb) continue;
            float d = Vector2.Distance(n.Center, p);
            if (d < melhor) { melhor = d; esc = cb.EscalaFeixe; }
        }
        return esc;
    }

    // pontos de ataque mostrados pelo comando de teste "/ruptura caixas"
    protected virtual Vector2[] PontosDeAtaque => Array.Empty<Vector2>();

    public void DesenharDepuracao()
    {
        foreach (Vector2 m in PontosDeAtaque)
        {
            ArteChefe.Linha(m - new Vector2(14, 14), m + new Vector2(14, 14), Color.Magenta, 3f);
            ArteChefe.Linha(m - new Vector2(14, -14), m + new Vector2(14, -14), Color.Magenta, 3f);
        }
    }

    // sprites desenhados virados para a direita
    protected void Olhar(Vector2 p) => NPC.spriteDirection = p.X > NPC.Center.X ? -1 : 1;

    protected void Aviso(Vector2 de, float comp, float ang, int cor)
    {
        if (Servidor)
            Projectile.NewProjectile(NPC.GetSource_FromAI(), de, Vector2.Zero, ModContent.ProjectileType<ProjAviso>(), 0, 0f, Main.myPlayer, comp, ang, cor);
    }

    protected void Explosao(Vector2 c, float raio, int dano)
    {
        if (Servidor)
            Projectile.NewProjectile(NPC.GetSource_FromAI(), c, Vector2.Zero, ModContent.ProjectileType<ProjExplosao>(), Escala.Proj(dano), 0f, Main.myPlayer, raio);
    }

    protected int Chamar(int tipo, int max, params float[] ai)
    {
        if (!Servidor) return -1;
        int vivos = 0;
        for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == tipo) vivos++;
        if (vivos >= max) return -1;
        return NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, tipo, NPC.whoAmI, NPC.whoAmI,
            ai.Length > 0 ? ai[0] : 0f, ai.Length > 1 ? ai[1] : 0f, ai.Length > 2 ? ai[2] : 0f);
    }

    // escolhe um golpe da lista sem repetir o último
    protected int Sortear(params int[] op)
    {
        int ultimo = (int)NPC.localAI[3];
        int e = op[Main.rand.Next(op.Length)];
        if (op.Length > 1 && e == ultimo) e = op[(Array.IndexOf(op, e) + 1 + Main.rand.Next(op.Length - 1)) % op.Length];
        NPC.localAI[3] = e;
        return e;
    }

    protected void Tremor(float forca)
    {
        if (Main.dedServ || Lacaio)
            return;
        float d = Vector2.Distance(Main.LocalPlayer.Center, NPC.Center);
        if (d < 1800f)
            TremorTela.Somar(forca * (1f - d / 1800f));
        if (forca >= 10f) Vfx.Choque(NPC.Center, CorTema, 260f + forca * 34f * EscalaFeixe, 26, forca >= 16f ? 2 : 1);
        if (forca >= 16f && d < 1500f) Vfx.Clarao(CorTema, Math.Min(0.3f, forca / 90f));
    }

    protected Player Alvo => Main.player[NPC.target];

    // ---- comandos de teste
    public void ForcarGolpe(int estado)
    {
        if (Estado == Morrendo || Estado == Transicao) return;
        NPC.localAI[2] = 0;
        Mudar(estado);
    }

    public void ForcarFase(int fase)
    {
        fase = Math.Clamp(fase, 1, TotalFases);
        if (fase <= Fase) return;
        NPC.life = Math.Max(1, (int)(NPC.lifeMax * Limiares[fase - 2]) - 1);
        NPC.netUpdate = true;
    }

    // ---- máquina de estados comum
    public override void AI()
    {
        if (!lacaioVisto)
        {
            lacaioVisto = true;
            if (NPC.ai[2] == MarcaLacaio) { NPC.ai[2] = 0f; VirarLacaio(); }
        }
        if (Lacaio)
        {
            if (!DonoDoLacaio(out NPC dono) || dono.ai[0] == Morrendo) { SumirLacaio(); return; }
            NPC.ai[3] = Math.Max(1f, dono.ai[3]);
            if (Estado == Transicao || Estado == Apresentacao || Estado == Morrendo) Estado = 0;
        }
        if (Estado == Morrendo)
        {
            if (Timer < 0) { Agonia(); return; }
            Timer++;
            NPC.velocity *= 0.92f;
            NPC.dontTakeDamage = true;
            FxMorte((int)Timer);
            AoMorrerAnim((int)Timer);
            if (Timer >= DuracaoMorte && Servidor)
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
        if (alvo.dead || !alvo.active || NPC.Distance(alvo.Center) > 6000f)
        {
            NPC.TargetClosest();
            alvo = Main.player[NPC.target];
            if (alvo.dead || !alvo.active || NPC.Distance(alvo.Center) > 6000f)
            {
                if (Lacaio) { SumirLacaio(); return; }
                NPC.noTileCollide = true;
                NPC.noGravity = true;
                NPC.velocity.Y -= 0.35f;
                NPC.EncourageDespawn(10);
                return;
            }
        }

        if (!falaPronta)
        {
            falaPronta = true;
            falaEntrada = FalasChefes.Entrada(ChaveFala);
            if (falaEntrada.Length > 0)
            {
                if (!TemApresentacao) { falaMostrada = true; Dialogo.Iniciar(NPC, NPC.TypeName, CorTema, falaEntrada); }
                else if (Servidor && Estado == 0 && Timer == 0) Mudar(Apresentacao);
            }
        }

        if (Estado == Apresentacao)
        {
            Timer++;
            NPC.dontTakeDamage = true;
            if (!falaMostrada)
            {
                falaMostrada = true;
                Dialogo.Iniciar(NPC, NPC.TypeName, CorTema, falaEntrada);
            }
            PoseDeApresentacao(alvo);
            if (Timer >= Dialogo.Duracao(falaEntrada) + 10 && Servidor)
            {
                NPC.dontTakeDamage = false;
                if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                Mudar(0);
            }
            return;
        }

        if (Estado == Transicao)
        {
            Timer++;
            if (falaDaFase != Fase + 1)
            {
                falaDaFase = Fase + 1;
                Dialogo.Iniciar(NPC, NPC.TypeName, CorTema, FalasChefes.Fase(ChaveDaFase, Fase + 1));
            }
            NPC.velocity *= 0.9f;
            NPC.dontTakeDamage = true;
            FxTransicao((int)Timer);
            AoTransicionar((int)Timer);
            if (Timer >= DuracaoTransicao && Servidor)
            {
                NPC.ai[3] = Fase + 1;
                NPC.dontTakeDamage = false;
                AoMudarFase(Fase);
                Mudar(0);
            }
            return;
        }
        NPC.dontTakeDamage = false;

        // troca de fase pela vida
        if (Servidor && !Lacaio && Fase < TotalFases && NPC.life < NPC.lifeMax * Limiares[Fase - 1])
        {
            Mudar(Transicao);
            Tocar("dano", 1f, -0.3f);
            return;
        }

        if (!Lacaio && !VoaSempre && !PisaNoAr && !ChaoDeVerdade && Resgatar(alvo))
            return;

        Timer++;
        IA(alvo);
        FxInvestida();
    }

    // ---- efeitos padrão de todo chefe: carga e estouro na troca de fase, explosões na morte, rastro nas investidas
    void FxTransicao(int t)
    {
        if (Main.dedServ) return;
        float porte = Math.Max(NPC.width, NPC.height);
        if (t < DuracaoTransicao - 8) { if (t % 2 == 0) Vfx.Carga(NPC.Center, CorTema, porte * 0.8f + 120f, 2); }
        else if (t == DuracaoTransicao - 8)
        {
            Vfx.Estouro(NPC.Center, CorTema, porte * 0.6f + 80f, 30);
            Vfx.Choque(NPC.Center, CorTema, porte + 700f, 32, 3);
            if (Vfx.Perto(NPC.Center, 1400f)) Vfx.Clarao(CorTema, 0.35f);
        }
    }

    void FxMorte(int t)
    {
        if (Main.dedServ) return;
        float porte = Math.Max(NPC.width, NPC.height);
        if (t % 7 == 0)
            Vfx.Estouro(NPC.Center + Main.rand.NextVector2Circular(NPC.width, NPC.height) * 0.45f, Main.rand.NextBool(3) ? Color.White : CorTema,
                porte * 0.18f + 40f, 8);
        if (t == DuracaoMorte - 4)
        {
            Vfx.Estouro(NPC.Center, CorTema, porte * 0.8f + 100f, 40);
            Vfx.Choque(NPC.Center, CorTema, porte + 1000f, 40, 3);
            if (Vfx.Perto(NPC.Center, 1600f)) Vfx.Clarao(Color.White, 0.6f);
        }
    }

    void FxInvestida()
    {
        if (Main.dedServ) return;
        float v = NPC.velocity.Length();
        if (v < 14f) return;
        float porte = Math.Max(NPC.width, NPC.height);
        Vector2 tras = NPC.Center - NPC.velocity.SafeNormalize(Vector2.Zero) * porte * 0.35f;
        Vfx.Soltar(Vfx.PGlow, tras + Main.rand.NextVector2Circular(porte, porte) * 0.25f, -NPC.velocity * 0.1f, CorTema, porte * 0.5f, 12);
        for (int i = 0; i < 2; i++)
            Vfx.Soltar(Vfx.PFaisca, NPC.Center + Main.rand.NextVector2Circular(porte, porte) * 0.4f, -NPC.velocity * Main.rand.NextFloat(0.2f, 0.5f),
                Color.Lerp(CorTema, Color.White, 0.3f), porte * 0.35f, 12, 0f, 0.92f);
    }

    public override bool CheckDead()
    {
        if (Lacaio || NPC.ai[2] == MarcaLacaio)
        {
            if (!Main.dedServ) { try { SoundEngine.PlaySound(NPC.DeathSound, NPC.Center); } catch (Exception) { } }
            SumirLacaio();
            return false;
        }
        if (Estado != Morrendo)
        {
            Estado = Morrendo;
            Timer = -Dialogo.Duracao(FalasChefes.Morte(ChaveFala));   // tempo negativo: a agonia com as últimas falas
            NPC.life = 1;
            NPC.damage = 0;
            NPC.dontTakeDamage = true;
            NPC.netUpdate = true;
            Tocar("morte");
            return false;
        }
        return true;
    }

    // ---- quadros
    public override void FindFrame(int frameHeight)
    {
        Anim a; int q;
        int t = (int)Timer;
        if (Estado == Morrendo)
        {
            a = AnimMorte;
            q = Math.Max(0, Math.Min(a.N - 1, t * a.N / DuracaoMorte));
        }
        else if (Estado == Apresentacao)
        {
            a = IdleDaFase(Fase);
            NPC.frameCounter++;
            q = (int)(NPC.frameCounter / 6) % Math.Max(1, a.N);
        }
        else if (Estado == Transicao)
        {
            a = AnimTransicao(Fase);
            q = Math.Min(a.N - 1, t * a.N / DuracaoTransicao);
        }
        else
        {
            var (anim, ticks, loop) = AnimEstado();
            a = anim;
            // (os quadros feitos no código ficam depois da animação de morte e são escolhidos de propósito: a guarda não mexe neles)
            if (GuardaFase && a.Ini < AnimMorte.Ini + AnimMorte.N && (a.Ini < InicioDaFase(Fase) || a.Ini >= FimDaFase(Fase)))
            {
                // animação de outra fase (ex.: o soco da fase 1 usado na fase 3): o desenho voltaria para a fase errada.
                // Troca pela animação parada da fase atual.
                a = IdleDaFase(Fase);
                loop = true;
                ticks = Math.Max(ticks, 5);
            }
            ticks = Math.Max(1, ticks);
            if (loop)
            {
                NPC.frameCounter++;
                // repete só os quadros bons: quadros ruins da folha (borrões, desenho que muda de forma) são pulados
                int bons = 0;
                for (int k = 0; k < a.N; k++) if (!QuadroRuim(a.Ini + k)) bons++;
                if (bons == 0) bons = a.N;
                int alvo = (int)(NPC.frameCounter / ticks) % bons;
                q = 0;
                for (int k = 0, n = 0; k < a.N; k++)
                {
                    if (QuadroRuim(a.Ini + k) && bons != a.N) continue;
                    if (n++ == alvo) { q = k; break; }
                }
            }
            else
                q = Math.Min(a.N - 1, Math.Max(0, TempoAnim) / ticks);
        }
        // quadro ruim numa animação que não repete (ou na transição e na morte): segura o último quadro bom
        while (q > 0 && QuadroRuim(a.Ini + q)) q--;
        int i = a.Ini + q;
        NPC.frame = new Rectangle(i % Colunas * QL, i / Colunas * QA, QL, QA);
    }

    // ---- cada fase ocupa um trecho da folha: [fim da transição anterior, começo da próxima transição)
    protected virtual bool GuardaFase => true;
    protected virtual bool QuadroRuim(int i) => false;
    protected static bool Em(int i, Anim a, int de, int ate) => i >= a.Ini + de && i <= a.Ini + ate;
    protected int InicioDaFase(int f) => f <= 1 ? 0 : AnimTransicao(f - 1).Ini + AnimTransicao(f - 1).N;
    protected int FimDaFase(int f) => f >= TotalFases ? AnimMorte.Ini : AnimTransicao(f).Ini;
    protected virtual Anim IdleDaFase(int f)
    {
        int ini = InicioDaFase(f);
        return new Anim(ini, Math.Max(1, Math.Min(9, FimDaFase(f) - ini)));
    }

    // a folha de onde sai o quadro atual: quem tem mais de uma textura (fases de tamanhos diferentes) troca aqui,
    // junto com QL, QA e Colunas
    protected virtual Texture2D FolhaTex => TextureAssets.Npc[Type].Value;
    protected virtual Color CorDesenho(Color luz) => NPC.GetAlpha(Color.Lerp(luz, Color.White, 0.35f));
    protected virtual float Rastro => 0f;   // 0..1: força da trilha de imagens atrás do chefe
    // a arte de quase todo chefe olha para a direita; a de alguns foi desenhada olhando para a esquerda
    protected virtual bool ArteParaEsquerda => false;
    protected bool Virado => (NPC.spriteDirection == 1) != ArteParaEsquerda;
    // relógio das animações que não repetem: quem tem golpe de várias partes devolve o tempo dentro da parte
    protected virtual int TempoAnim => (int)Timer;
    protected virtual float EscalaArte => 1f;
    protected virtual Vector2 Desvio => Vector2.Zero;   // ajuste do desenho em relação ao centro da caixa
    protected virtual Vector2 Esticar => Vector2.One;   // escala extra em x e y (achatar/esticar), presa no pé do desenho

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D tex = FolhaTex;
        Vector2 origem = new(QL / 2f, QA / 2f);
        SpriteEffects fx = Virado ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        float escala = NPC.scale * EscalaArte;
        if (Rastro > 0f)
        {
            for (int k = NPC.oldPos.Length - 1; k > 0; k--)
            {
                Vector2 p = NPC.oldPos[k] + NPC.Size / 2f - screenPos + Desvio;
                float a = Rastro * (1f - k / (float)NPC.oldPos.Length) * 0.5f;
                spriteBatch.Draw(tex, p, NPC.frame, CorTema * a, NPC.rotation, origem, escala, fx, 0f);
            }
        }
        Vector2 pos = NPC.Center - screenPos + new Vector2(0f, NPC.gfxOffY) + Desvio;
        Vector2 est = Esticar;
        if (est != Vector2.One)
        {
            // achatar e esticar presos no pé do desenho: o chefe se agacha antes do salto e estica no ar
            pos.Y += (1f - est.Y) * QA / 2f * escala;
            spriteBatch.Draw(tex, pos, NPC.frame, CorDesenho(drawColor), NPC.rotation, origem, est * escala, fx, 0f);
        }
        else if (BarraSolta > 0 && BarraSolta < QA - 2)
            DesenharComBarra(spriteBatch, tex, pos, CorDesenho(drawColor), origem, escala, fx);
        else
            spriteBatch.Draw(tex, pos, NPC.frame, CorDesenho(drawColor), NPC.rotation, origem, escala, fx, 0f);
        DesenharPorCima(spriteBatch, screenPos, drawColor);
        return false;
    }

    // Roupa solta: de quem voa de toga ou vestido. A partir desta linha do quadro (em pixels da arte, contando de cima)
    // a parte de baixo do desenho é desenhada em faixas que ficam para trás conforme a velocidade e ondulam devagar,
    // para a barra da roupa não parecer dura no ar. 0 = desenho inteiro numa peça só.
    protected virtual int BarraSolta => 0;
    float barraAtraso, barraQueda;
    uint barraTick;

    void DesenharComBarra(SpriteBatch sb, Texture2D tex, Vector2 pos, Color cor, Vector2 origem, float escala, SpriteEffects fx)
    {
        int y0 = BarraSolta;
        Rectangle q = NPC.frame;
        sb.Draw(tex, pos, new Rectangle(q.X, q.Y, QL, y0), cor, NPC.rotation, origem, escala, fx, 0f);
        // a inclinação acompanha a velocidade com atraso (uma vez por tick, mesmo que o desenho rode mais vezes)
        if (barraTick != Main.GameUpdateCount)
        {
            barraTick = Main.GameUpdateCount;
            barraAtraso = MathHelper.Lerp(barraAtraso, MathHelper.Clamp(-NPC.velocity.X * 0.8f, -8f, 8f), 0.07f);
            barraQueda = MathHelper.Lerp(barraQueda, MathHelper.Clamp(-NPC.velocity.Y * 0.012f, -0.10f, 0.14f), 0.07f);
        }
        float tempo = Main.GameUpdateCount * 0.085f + NPC.whoAmI * 1.7f;
        float alt = QA - y0;
        Vector2 eixoX = new Vector2(1f, 0f).RotatedBy(NPC.rotation) * escala;
        Vector2 eixoY = new Vector2(0f, 1f).RotatedBy(NPC.rotation) * escala;
        for (int r = y0; r < QA; r += 2)
        {
            float k = (r - y0) / alt;   // 0 na cintura, 1 na barra
            float k2 = k * k;
            float dx = MathF.Round(barraAtraso * k2 + MathF.Sin(tempo - k * 3.4f) * 2.4f * k2);
            // subindo, a barra estica um pouco para baixo; descendo, encolhe
            float dy = MathF.Round(barraQueda * (r - y0));
            sb.Draw(tex, pos + eixoX * dx + eixoY * dy, new Rectangle(q.X, q.Y + r, QL, Math.Min(2, QA - r)), cor, NPC.rotation,
                new Vector2(origem.X, origem.Y - r), escala, fx, 0f);
            // subindo, as faixas se afastam: repete a de cima para não abrir fresta
            if (dy >= 1f && r + 2 < QA)
                sb.Draw(tex, pos + eixoX * dx + eixoY * (dy - 1f), new Rectangle(q.X, q.Y + r, QL, 1), cor, NPC.rotation,
                    new Vector2(origem.X, origem.Y - r), escala, fx, 0f);
        }
    }

    // peças soltas desenhadas pelo jogo por cima do corpo (sino na corrente, cabeças, pernas): chamado dentro do PreDraw,
    // porque não é garantido que o PostDraw rode quando o PreDraw devolve false
    protected virtual void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) { }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ)
            return;
        int n = NPC.life <= 0 ? 50 : 4;
        for (int i = 0; i < n; i++)
        {
            Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, PoeiraTema, hit.HitDirection * 2f, -1f);
            d.noGravity = true;
        }
        if (NPC.life > 0 && Main.rand.NextBool(6))
            Tocar("dano", 0.6f, Main.rand.NextFloat(-0.2f, 0.2f));
    }

    protected virtual int PoeiraTema => DustID.Torch;
}

// Tremor de tela somado pelos chefes e gasto pelo ModifyScreenPosition.
public class TremorTela : ModSystem
{
    static float forca;
    public static void Somar(float f) => forca = Math.Min(24f, forca + f);

    public override void ModifyScreenPosition()
    {
        if (forca <= 0.1f)
        {
            forca = 0f;
            return;
        }
        Main.screenPosition += Main.rand.NextVector2Circular(forca, forca);
        forca *= 0.88f;
    }
}
