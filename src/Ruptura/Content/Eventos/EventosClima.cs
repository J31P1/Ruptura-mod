using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Common.Musica;
using Ruptura.Content.Biomas;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Ruptura.Content.Noturnos;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Ruptura.Content.Eventos;

// 0.8.0n: os três eventos de clima do conceito, com os fundos e as músicas feitos em 07/12.
// - Noite da Ruptura (modo difícil, à noite): a ruptura do céu se escancara até o amanhecer. Raios dourados caem perto
//   do jogador (aviso de faíscas no chão antes) e as criaturas da Cicatriz Celeste descem para a superfície.
// - Chuva Ascendente (depois do Olho de Cthulhu, quando chove): a chuva passa a cair para cima. O jogador fica mais leve
//   ao ar livre, gêiseres de água jogam quem estiver em cima para o alto e os bichos do brejo e os peixes voadores saem.
// - Tempestade de Fuligem (modo difícil): brasas caem do céu (deixam minério da Forja), a fuligem escurece a vista de
//   quem está a céu aberto e os inimigos da Forja Sem Sol sobem à superfície. Dura 3 minutos.
// Os três valem só na superfície do mundo principal (nunca nas dimensões). "/ruptura evento noite|chuva|fuligem|parar".
public class EventosClima : ModSystem
{
    public static bool Noite;      // até amanhecer
    public static int Chuva;       // ticks restantes (acaba antes se parar de chover)
    public static int Fuligem;     // ticks restantes
    public static bool ChuvaAtiva => Chuva > 0;
    public static bool FuligemAtiva => Fuligem > 0;
    public static bool AlgumAtivo => Noite || Chuva > 0 || Fuligem > 0;

    public const int DuracaoChuva = 4 * 60 * 60, DuracaoFuligem = 3 * 60 * 60;

    static LocalizedText[] textos;
    static bool eraDia = true, choviaAntes, olhou;
    static bool noiteVista, chuvaVista, fuligemVista;   // o que o cliente já anunciou

    public override void SetStaticDefaults()
    {
        string[] k = { "NoiteRupturaComeca", "NoiteRupturaAcaba", "ChuvaAscendenteComeca", "ChuvaAscendenteAcaba", "FuligemComeca", "FuligemAcaba" };
        textos = new LocalizedText[k.Length];
        for (int i = 0; i < k.Length; i++) textos[i] = Mod.GetLocalization("Efeitos." + k[i]);
    }

    public override void ClearWorld()
    {
        Noite = false;
        Chuva = Fuligem = 0;
        olhou = false;
        raios.Clear();
    }

    public override void NetSend(BinaryWriter w)
    {
        w.Write(Noite);
        w.Write(Chuva);
        w.Write(Fuligem);
    }

    public override void NetReceive(BinaryReader r)
    {
        Noite = r.ReadBoolean();
        Chuva = r.ReadInt32();
        Fuligem = r.ReadInt32();
    }

    public static bool NaDimensao()
    {
        try { return SubworldLoader.InSubworld; }
        catch (Exception) { return false; }
    }

    // na superfície do mundo principal, fora das torres celestes
    public static bool NaSuperficie(Player p) =>
        p.ZoneOverworldHeight && !NaDimensao() && !p.ZoneTowerSolar && !p.ZoneTowerNebula && !p.ZoneTowerStardust && !p.ZoneTowerVortex;

    // nada de bloco sólido nos 25 blocos acima da cabeça
    public static bool CeuAberto(Player p)
    {
        int x = (int)(p.Center.X / 16f), y0 = (int)(p.position.Y / 16f) - 1;
        for (int y = y0; y > y0 - 25 && y > 10; y--)
        {
            Tile t = Framing.GetTileSafely(x, y);
            if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType]) return false;
        }
        return true;
    }

    static void Sincronizar()
    {
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }

    // qual: 0 Noite da Ruptura, 1 Chuva Ascendente, 2 Tempestade de Fuligem
    public static void Iniciar(int qual)
    {
        if (qual == 0) Noite = true;
        else if (qual == 1)
        {
            Chuva = DuracaoChuva;
            if (!Main.raining) { try { Main.StartRain(); } catch (Exception) { } }
        }
        else Fuligem = DuracaoFuligem;
        Sincronizar();
    }

    public static void Parar(int qual)
    {
        if (qual == 0) Noite = false;
        else if (qual == 1) Chuva = 0;
        else Fuligem = 0;
        Sincronizar();
    }

    static bool AlguemNaSuperficie()
    {
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player p = Main.player[i];
            if (p.active && !p.dead && NaSuperficie(p)) return true;
        }
        return false;
    }

    public override void PostUpdateWorld()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || NaDimensao())
            return;
        if (!olhou)
        {
            olhou = true;
            eraDia = Main.dayTime;
            choviaAntes = Main.raining;
        }
        // Noite da Ruptura: ao anoitecer, 1 em 9, sem outra lua de evento nem invasão
        if (eraDia && !Main.dayTime && !Noite && Main.hardMode && !Main.bloodMoon && !Main.pumpkinMoon && !Main.snowMoon
            && Main.invasionType == 0 && Main.rand.NextBool(9))
            Iniciar(0);
        if (Noite && Main.dayTime) Parar(0);
        eraDia = Main.dayTime;

        // Chuva Ascendente: 1 em 4 quando começa a chover (ou bem raro no meio da chuva)
        if (!ChuvaAtiva && Main.raining && NPC.downedBoss1 && ((!choviaAntes && Main.rand.NextBool(4)) || Main.rand.NextBool(60000)))
            Iniciar(1);
        else if (ChuvaAtiva)
        {
            Chuva--;
            if (Chuva <= 0 || !Main.raining) Parar(1);
        }
        choviaAntes = Main.raining;

        // Tempestade de Fuligem: rara, com alguém na superfície
        if (!FuligemAtiva && Main.hardMode && Main.rand.NextBool(54000) && AlguemNaSuperficie())
            Iniciar(2);
        else if (FuligemAtiva)
        {
            Fuligem--;
            if (Fuligem <= 0) Parar(2);
            Brasas();
        }
    }

    // brasas que caem perto de quem está a céu aberto (o mesmo projétil da Chuva de Estilhaços, no jeito de brasa)
    static void Brasas()
    {
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player p = Main.player[i];
            if (!p.active || p.dead || !NaSuperficie(p) || !Main.rand.NextBool(8)) continue;
            Vector2 de = new(p.Center.X + Main.rand.NextFloat(-900f, 900f) - Main.windSpeedCurrent * 300f, p.Center.Y - 720f);
            Vector2 v = new(Main.windSpeedCurrent * 6f + Main.rand.NextFloat(-1.5f, 1.5f), Main.rand.NextFloat(8f, 11f));
            int dano = Main.expertMode ? 36 : 50;
            Projectile.NewProjectile(new EntitySource_WorldEvent(), de, v, ModContent.ProjectileType<EstilhacoDoCeu>(), dano, 2f, Main.myPlayer, 1f);
        }
    }

    // ---- anúncios e efeitos no cliente
    public override void PostUpdateEverything()
    {
        if (Main.dedServ || Main.gameMenu) return;
        if (esperaAnuncio > 0)
        {
            // nos primeiros segundos no mundo só copia o estado: o servidor ainda pode estar mandando o dele
            esperaAnuncio--;
            noiteVista = Noite; chuvaVista = ChuvaAtiva; fuligemVista = FuligemAtiva;
        }
        else
        {
            Anunciar(ref noiteVista, Noite, 0, new Color(200, 140, 255));
            Anunciar(ref chuvaVista, ChuvaAtiva, 2, new Color(120, 200, 255));
            Anunciar(ref fuligemVista, FuligemAtiva, 4, new Color(255, 140, 80));
        }
        for (int i = raios.Count - 1; i >= 0; i--)
        {
            Raio r = raios[i];
            if (--r.Vida <= 0) raios.RemoveAt(i);
            else raios[i] = r;
        }
    }

    static int esperaAnuncio;

    static void Anunciar(ref bool visto, bool agora, int texto, Color cor)
    {
        if (visto == agora) return;
        Main.NewText((agora ? textos[texto] : textos[texto + 1]).Value, cor);
        visto = agora;
    }

    public override void OnWorldLoad()
    {
        // ao entrar num mundo com o evento já em curso, não repete o anúncio de começo
        esperaAnuncio = 120;
        noiteVista = Noite; chuvaVista = ChuvaAtiva; fuligemVista = FuligemAtiva;
    }

    // ---- raios dourados da Noite da Ruptura: desenhados na camada de efeitos (VfxSistema)
    struct Raio
    {
        public Vector2 Alvo;
        public int Vida, Semente;
        public float Desvio;
    }

    static readonly List<Raio> raios = new();
    public static bool TemRaio => raios.Count > 0;

    public static void SoltarRaio(Vector2 alvo)
    {
        if (raios.Count < 8)
            raios.Add(new Raio { Alvo = alvo, Vida = 14, Semente = Main.rand.Next(100000), Desvio = Main.rand.NextFloat(-160f, 160f) });
    }

    public static void DesenharRaios(SpriteBatch sb, Vector2 tela)
    {
        for (int i = 0; i < raios.Count; i++)
        {
            Raio r = raios[i];
            float a = r.Vida / 14f;
            Vector2 topo = new(r.Alvo.X + r.Desvio, tela.Y - 60f);
            Color ouro = new(255, 215, 110);
            Vfx.Relampago(topo, r.Alvo, ouro, 18f, r.Semente, 14, a * 0.8f);
            Vfx.Relampago(topo, r.Alvo, Color.White, 6f, r.Semente, 14, a);
            Vfx.Relampago(topo, r.Alvo + new Vector2(30f, 0f), new Color(190, 120, 255), 5f, r.Semente + 7, 10, a * 0.5f);
            Vfx.Glow(r.Alvo, ouro, 90f, a);
        }
    }
}

// Efeitos do evento no jogador deste aparelho: leveza, raios, gêiseres, gotas que sobem e fuligem.
public class EventosClimaPlayer : ModPlayer
{
    int proxRaio = 200, avisoRaio, proxGeiser = 260, avisoGeiser, fuligemT, trovaoT = 300;
    Vector2 alvoRaio, alvoGeiser;

    static LocalizedText morteRaio, morteGeiser;

    public override void SetStaticDefaults()
    {
        morteRaio = Mod.GetLocalization("Efeitos.MorteRaioRuptura");
        morteGeiser = Mod.GetLocalization("Efeitos.MorteGeiser");
    }

    public override void PostUpdateMiscEffects()
    {
        // Chuva Ascendente: mais leve ao ar livre (cai devagar e pula mais alto)
        if (EventosClima.ChuvaAtiva && EventosClima.NaSuperficie(Player) && !Player.wet)
        {
            Player.gravity *= 0.62f;
            Player.maxFallSpeed *= 0.7f;
            Player.jumpSpeedBoost += 1.2f;
        }
    }

    // chão logo abaixo de um ponto (até 40 blocos), para o raio e o gêiser baterem em algo
    static Vector2 Chao(Vector2 p)
    {
        int x = (int)(p.X / 16f), y = (int)(p.Y / 16f) - 8;
        for (int k = 0; k < 48; k++, y++)
        {
            Tile t = Framing.GetTileSafely(x, y);
            if (t.HasTile && (Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType])) return new Vector2(x * 16f + 8f, y * 16f);
        }
        return new Vector2(x * 16f + 8f, p.Y + 40f);
    }

    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer || Main.dedServ || !EventosClima.AlgumAtivo) return;
        if (Player.dead || !EventosClima.NaSuperficie(Player))
        {
            avisoRaio = avisoGeiser = 0;
            return;
        }
        if (EventosClima.Noite) Raios();
        if (EventosClima.ChuvaAtiva) { Geiser(); Gotas(); }
        if (EventosClima.FuligemAtiva) Fuligem();
    }

    void Raios()
    {
        // sombras que caem da ruptura, bem de leve
        if (Main.rand.NextBool(3))
        {
            Vector2 o = Main.screenPosition + new Vector2(Main.rand.NextFloat(Main.screenWidth), -20f);
            Vfx.Soltar(Vfx.PFumacaEscura, o, new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), Main.rand.NextFloat(1.5f, 3f)), new Color(60, 30, 90), Main.rand.NextFloat(14f, 26f), 90, 0.1f, 0.995f);
        }
        if (avisoRaio > 0)
        {
            avisoRaio--;
            Vfx.Carga(alvoRaio, new Color(255, 215, 110), 46f, 2);
            if (avisoRaio % 10 == 0) Vfx.Choque(alvoRaio, new Color(255, 215, 110), 50f, 12);
            if (avisoRaio == 0) Golpear();
            return;
        }
        if (--proxRaio > 0) return;
        proxRaio = Main.rand.Next(200, 420);
        // às vezes cai bem em cima do jogador: tem que sair do lugar
        float lado = Main.rand.NextBool(3) ? Player.velocity.X * 30f : Main.rand.NextFloat(-520f, 520f);
        alvoRaio = Chao(Player.Center + new Vector2(lado, 0f));
        avisoRaio = 55;
        try { SoundEngine.PlaySound(SoundID.Item93, alvoRaio); } catch (Exception) { }
    }

    void Golpear()
    {
        EventosClima.SoltarRaio(alvoRaio);
        Vfx.Estouro(alvoRaio, new Color(255, 215, 110), 80f, 18);
        Vfx.Choque(alvoRaio, new Color(255, 230, 160), 130f, 22, 2);
        Vfx.Clarao(new Color(255, 230, 190), 0.3f);
        TremorTela.Somar(5f);
        try { SoundEngine.PlaySound(SoundID.Thunder, alvoRaio); } catch (Exception) { }
        if (Math.Abs(Player.Center.X - alvoRaio.X) < 60f && Math.Abs(Player.Bottom.Y - alvoRaio.Y) < 110f)
        {
            int dano = Main.masterMode ? 90 : Main.expertMode ? 75 : 60;
            Player.Hurt(PlayerDeathReason.ByCustomReason(morteRaio.Value.Replace("{0}", Player.name)), dano, 0);
            Player.AddBuff(BuffID.Electrified, 120);
        }
    }

    void Geiser()
    {
        if (avisoGeiser > 0)
        {
            avisoGeiser--;
            // bolhas subindo do chão
            Vfx.Soltar(Vfx.PGlow, alvoGeiser + new Vector2(Main.rand.NextFloat(-22f, 22f), 0f), new Vector2(0f, -Main.rand.NextFloat(1f, 3f)), Vfx.Agua, Main.rand.NextFloat(6f, 12f), 24);
            if (avisoGeiser == 0) Jorrar();
            return;
        }
        if (--proxGeiser > 0) return;
        proxGeiser = Main.rand.Next(280, 560);
        float lado = Main.rand.NextBool(3) ? Player.velocity.X * 25f : Main.rand.NextFloat(-420f, 420f);
        alvoGeiser = Chao(Player.Center + new Vector2(lado, 0f));
        avisoGeiser = 60;
    }

    void Jorrar()
    {
        for (int i = 0; i < 26; i++)
        {
            Vector2 v = new(Main.rand.NextFloat(-1.6f, 1.6f), -Main.rand.NextFloat(7f, 16f));
            Vfx.Soltar(i % 3 == 0 ? Vfx.PFumaca : Vfx.PGlow, alvoGeiser + new Vector2(Main.rand.NextFloat(-14f, 14f), 0f), v,
                i % 3 == 0 ? Color.White * 0.5f : Vfx.Agua, Main.rand.NextFloat(10f, 22f), Main.rand.Next(26, 44), 0.2f, 0.97f, 0.12f);
        }
        Vfx.Choque(alvoGeiser, Vfx.Agua, 70f, 18);
        try { SoundEngine.PlaySound(SoundID.Splash, alvoGeiser); } catch (Exception) { }
        if (Math.Abs(Player.Center.X - alvoGeiser.X) < 40f && Math.Abs(Player.Bottom.Y - alvoGeiser.Y) < 90f)
        {
            Player.velocity.Y = -15f;
            int dano = Main.expertMode ? 24 : 18;
            Player.Hurt(PlayerDeathReason.ByCustomReason(morteGeiser.Value.Replace("{0}", Player.name)), dano, 0);
        }
    }

    // a chuva que cai para cima: riscos de água subindo pela tela
    void Gotas()
    {
        for (int i = 0; i < 3; i++)
        {
            Vector2 o = Main.screenPosition + new Vector2(Main.rand.NextFloat(-60f, Main.screenWidth + 60f), Main.screenHeight + Main.rand.NextFloat(0f, 40f));
            Vfx.Soltar(Vfx.PFaisca, o, new Vector2(Main.windSpeedCurrent * 2f, -Main.rand.NextFloat(10f, 15f)), new Color(150, 200, 255) * 0.75f,
                Main.rand.NextFloat(10f, 16f), Main.rand.Next(50, 80), 0f, 1f);
        }
    }

    void Fuligem()
    {
        bool aberto = EventosClima.CeuAberto(Player);
        // flocos de fuligem levados pelo vento
        for (int i = 0; i < 2; i++)
        {
            Vector2 o = Main.screenPosition + new Vector2(Main.rand.NextFloat(Main.screenWidth), Main.rand.NextFloat(Main.screenHeight));
            Vfx.Soltar(i == 0 ? Vfx.PFumacaEscura : Vfx.PFaisca, o, new Vector2(Main.windSpeedCurrent * 5f + 1f, Main.rand.NextFloat(0.5f, 2f)),
                i == 0 ? new Color(40, 34, 30) : new Color(255, 120, 50), i == 0 ? Main.rand.NextFloat(20f, 40f) : 5f, Main.rand.Next(60, 110), 0.15f, 0.99f);
        }
        // a céu aberto, a fuligem escurece a vista
        if (aberto && ++fuligemT >= 30)
        {
            fuligemT = 0;
            Player.AddBuff(BuffID.Darkness, 75);
        }
        // trovões vermelhos ao longe
        if (--trovaoT <= 0)
        {
            trovaoT = Main.rand.Next(480, 1100);
            Vfx.Clarao(new Color(255, 90, 50), 0.12f);
            try { SoundEngine.PlaySound(SoundID.Thunder, Player.Center); } catch (Exception) { }
        }
    }
}

// Quem aparece em cada evento e o que deixa cair.
public class EventosClimaNPC : GlobalNPC
{
    public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
    {
        if (!EventosClima.AlgumAtivo || !EventosClima.NaSuperficie(player)) return;
        if (EventosClima.Noite) { spawnRate = Math.Max(1, (int)(spawnRate * 0.35f)); maxSpawns = (int)(maxSpawns * 2.2f); }
        else if (EventosClima.FuligemAtiva) { spawnRate = Math.Max(1, (int)(spawnRate * 0.5f)); maxSpawns = (int)(maxSpawns * 1.6f); }
        else if (EventosClima.ChuvaAtiva) { spawnRate = Math.Max(1, (int)(spawnRate * 0.6f)); maxSpawns = (int)(maxSpawns * 1.5f); }
    }

    public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo info)
    {
        if (!EventosClima.AlgumAtivo || info.PlayerInTown || info.Invasion || !EventosClima.NaSuperficie(info.Player)) return;
        if (EventosClima.Noite && !info.Water)
        {
            pool[ModContent.NPCType<EspectroFenda>()] = 0.55f;
            pool[ModContent.NPCType<AveEstelar>()] = 0.45f;
            pool[ModContent.NPCType<OlhoCelestita>()] = 0.4f;
            pool[ModContent.NPCType<FragmentoVivo>()] = 0.35f;
            pool[ModContent.NPCType<CorujaAgourenta>()] = 0.25f;
        }
        if (EventosClima.ChuvaAtiva)
        {
            if (info.Water) pool[ModContent.NPCType<EnguiaFerrugem>()] = 0.5f;
            else
            {
                pool[NPCID.FlyingFish] = 0.7f;
                pool[ModContent.NPCType<MoscaFerrugem>()] = 0.35f;
                pool[ModContent.NPCType<SapoFerrugem>()] = 0.3f;
                pool[ModContent.NPCType<SapoLanterna>()] = 0.3f;
                if (Main.hardMode) pool[NPCID.AngryNimbus] = 0.3f;
            }
        }
        if (EventosClima.FuligemAtiva && !info.Water)
        {
            pool[ModContent.NPCType<DiabreteFornalha>()] = 0.45f;
            pool[ModContent.NPCType<CaoEscoria>()] = 0.4f;
            pool[ModContent.NPCType<SlimeDerretido>()] = 0.35f;
            pool[ModContent.NPCType<AutomatoFornalha>()] = 0.2f;
            pool[NPCID.Hellbat] = 0.3f;
        }
    }

    // um extra do evento para quem cai na superfície durante ele
    public override void OnKill(NPC npc)
    {
        if (!EventosClima.AlgumAtivo || npc.friendly || npc.CountsAsACritter || npc.lifeMax <= 5 || npc.SpawnedFromStatue || EventosClima.NaDimensao())
            return;
        if (npc.position.Y > Main.worldSurface * 16.0 || !Main.rand.NextBool(4))
            return;
        int item = 0, n = 1;
        if (EventosClima.Noite) { item = Registro.ItemDaOrigem(Origem.CicatrizCeleste, Tipo.Minerio); n = Main.rand.Next(1, 3); }
        else if (EventosClima.FuligemAtiva) { item = Registro.ItemDaOrigem(Origem.ForjaSemSol, Tipo.Minerio); n = Main.rand.Next(1, 3); }
        else if (EventosClima.ChuvaAtiva) { item = Registro.ItemDaOrigem(Origem.PantanoDeFerrugem, Tipo.Material); }
        if (item > 0) Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, item, n);
        if (EventosClima.Noite && Main.rand.NextBool(3)) Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, ItemID.SoulofNight, 1);
    }
}

// Músicas dos eventos (pacote Ruptura: Trilha Sonora)
public abstract class CenaEventoClima : ModSceneEffect
{
    protected abstract bool Ativo { get; }
    protected abstract string Faixa { get; }
    public override SceneEffectPriority Priority => SceneEffectPriority.Event;
    public override int Music => Trilha.Slot(Faixa);
    public override bool IsSceneEffectActive(Player player) => Ativo && Trilha.Ativa && EventosClima.NaSuperficie(player);
}

public class CenaNoiteRuptura : CenaEventoClima
{
    protected override bool Ativo => EventosClima.Noite;
    protected override string Faixa => "evento_noite_ruptura";
}

public class CenaChuvaAscendente : CenaEventoClima
{
    protected override bool Ativo => EventosClima.ChuvaAtiva;
    protected override string Faixa => "evento_chuva_ascendente";
}

public class CenaTempestadeFuligem : CenaEventoClima
{
    protected override bool Ativo => EventosClima.FuligemAtiva;
    protected override string Faixa => "evento_tempestade_fuligem";
}

// Fundos dos eventos: a pintura cobre o céu da superfície enquanto o evento dura (os fundos de chefe têm prioridade).
[Autoload(Side = ModSide.Client)]
public class FundoEventosSystem : ModSystem
{
    static float noite, chuva, fuligem;
    static bool desenhou;

    public override void Load()
    {
        On_Main.DrawSurfaceBG += (orig, self) => { orig(self); Desenhar(); };
        On_Main.DrawBackground += (orig, self) => { orig(self); Desenhar(); };
    }

    public override void PostUpdateEverything()
    {
        if (Main.gameMenu) return;
        bool sup = EventosClima.NaSuperficie(Main.LocalPlayer) || Main.LocalPlayer.ZoneSkyHeight;
        noite = MathHelper.Clamp(noite + (sup && EventosClima.Noite ? 0.008f : -0.02f), 0f, 1f);
        chuva = MathHelper.Clamp(chuva + (sup && EventosClima.ChuvaAtiva ? 0.008f : -0.02f), 0f, 1f);
        fuligem = MathHelper.Clamp(fuligem + (sup && EventosClima.FuligemAtiva ? 0.008f : -0.02f), 0f, 1f);
    }

    public override void PostDrawTiles() => desenhou = false;

    static Texture2D T(string n) => ModContent.Request<Texture2D>("Ruptura/Content/Biomas/Fundos/" + n, AssetRequestMode.ImmediateLoad).Value;

    static void Desenhar()
    {
        if (Main.gameMenu || desenhou || (noite <= 0.01f && chuva <= 0.01f && fuligem <= 0.01f)) return;
        desenhou = true;
        float chefe = FundoChefeSystem.Opacidade;
        if (chefe > 0.6f) return;
        float k = 1f - chefe;
        try
        {
            Color ceu = Main.ColorOfTheSkies;
            float b = Math.Max(0.45f, (ceu.R + ceu.G + ceu.B) / 765f * 1.25f);
            Color luz = new(b, b, Math.Min(1f, b * 1.05f));
            if (chuva > 0.01f) Cobrir(T("EventoChuvaAscendente"), chuva * k, 0.02f, luz);
            if (fuligem > 0.01f) Cobrir(T("EventoTempestadeFuligem"), fuligem * k, 0.02f, Color.Lerp(Color.White, luz, 0.5f));
            if (noite > 0.01f) Cobrir(T("EventoNoiteRuptura"), noite * k, 0.015f, Color.White);
        }
        catch (Exception) { noite = chuva = fuligem = 0f; }
    }

    // todas as pinturas têm 344x192: cobrem a tela com um pouco de folga, com paralaxe leve
    static void Cobrir(Texture2D t, float a, float paralaxe, Color luz)
    {
        float s = Math.Max(Main.screenWidth / 344f, Main.screenHeight / 192f) * 1.15f;
        Vector2 c = new Vector2(Main.screenWidth, Main.screenHeight) / 2f
            - new Vector2((Main.screenPosition.X * paralaxe) % 80f - 40f, (Main.screenPosition.Y * paralaxe) % 50f - 25f);
        Main.spriteBatch.Draw(t, c, null, luz * a, 0f, t.Size() / 2f, s, SpriteEffects.None, 0f);
    }
}
