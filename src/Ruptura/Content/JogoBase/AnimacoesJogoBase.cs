using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.JogoBase;

// 0.8.0n: animações e sons novos dos chefes do jogo base (arte de 07/12, folhas em FolhasJogoBase.g.cs).
// Só o desenho e o som mudam: a IA do jogo fica como está. Na hora de um golpe (um tiro do chefe, um lacaio que nasce,
// uma mudança de estado), o desenho do jogo dá lugar à animação nova por menos de um segundo; a morte toca por cima do
// lugar onde o chefe caiu. A arte foi feita a partir do quadro 0 do jogo (aparência da 1ª fase), então os golpes da
// 2ª fase dos Gêmeos, da Plantera e do Cérebro ficam com o desenho do jogo, e a "morte" dos Gêmeos e a "mordida" da
// Plantera tocam na troca de fase. O Senhor da Lua fica como está (pedido).
public sealed class ParteJogoBase
{
    public readonly string Nome, PastaSom;
    public readonly int L, A, Colunas;
    public readonly float Ox, Oy, Dx, Dy, Esc;
    public readonly int QuadroJogoA;        // altura de um quadro do sprite do jogo (textura / quadros)
    readonly string[] nomes;
    readonly Anim[] anims;
    readonly string[] sons;

    // Ox, Oy: centro do desenho no quadro novo; Dx, Dy: desvio desse centro em relação ao centro do quadro do jogo,
    // em pixels do jogo; esc: pixels do jogo por pixel da arte nova (2 = arte na metade do tamanho)
    public ParteJogoBase(string nome, string pastaSom, int l, int a, int colunas, float ox, float oy, float dx, float dy, float esc,
        int quadroJogoA, params (string nome, Anim anim, string som)[] lista)
    {
        Nome = nome; PastaSom = pastaSom; L = l; A = a; Colunas = colunas;
        Ox = ox; Oy = oy; Dx = dx; Dy = dy; Esc = esc; QuadroJogoA = quadroJogoA;
        nomes = new string[lista.Length]; anims = new Anim[lista.Length]; sons = new string[lista.Length];
        for (int i = 0; i < lista.Length; i++) { nomes[i] = lista[i].nome; anims[i] = lista[i].anim; sons[i] = lista[i].som; }
    }

    public Texture2D Textura => ModContent.Request<Texture2D>("Ruptura/Content/JogoBase/Folhas/" + Nome, AssetRequestMode.ImmediateLoad).Value;
    public int Quantas => anims.Length;
    public bool SoMorte => anims.Length == 1 && nomes[0] == "morte";   // os Pilares e o corpo do Golem: só a morte, por cima
    public string NomeDe(int i) => nomes[i];
    public Anim AnimDe(int i) => anims[i];
    public string SomDe(int i) => sons[i];

    public int Indice(string nome)
    {
        for (int i = 0; i < nomes.Length; i++)
            if (nomes[i] == nome) return i;
        return -1;
    }

    public Rectangle Quadro(int indice) => new(indice % Colunas * L, indice / Colunas * A, L, A);
}

public static class AnimJogoBase
{
    public const int Ritmo = 3;          // ticks por quadro nos golpes
    public const int RitmoLento = 4;     // ticks por quadro nas mortes e trocas de fase
    public const int Recarga = 75;       // ticks entre o fim de uma animação e a próxima
    public static bool Depurar;          // "/ruptura anim teste": desenha a pose nova por cima da do jogo para conferir o encaixe

    public static ParteJogoBase ParteDe(int tipo) => tipo switch
    {
        NPCID.EaterofWorldsHead => FolhasJogoBase.Devorador,
        NPCID.BrainofCthulhu => FolhasJogoBase.Cerebro,
        NPCID.QueenBee => FolhasJogoBase.AbelhaRainha,
        NPCID.SkeletronHead => FolhasJogoBase.Esqueletron,
        NPCID.Deerclops => FolhasJogoBase.Deerclops,
        NPCID.WallofFlesh => FolhasJogoBase.ParedeBoca,
        NPCID.WallofFleshEye => FolhasJogoBase.ParedeOlho,
        NPCID.Retinazer => FolhasJogoBase.Retinazer,
        NPCID.Spazmatism => FolhasJogoBase.Spazmatism,
        NPCID.TheDestroyer => FolhasJogoBase.Destruidor,
        NPCID.SkeletronPrime => FolhasJogoBase.Prime,
        NPCID.Plantera => FolhasJogoBase.Plantera,
        NPCID.GolemHead => FolhasJogoBase.GolemCabeca,
        NPCID.Golem => FolhasJogoBase.GolemCorpo,
        NPCID.DukeFishron => FolhasJogoBase.Duque,
        NPCID.CultistBoss => FolhasJogoBase.Cultista,
        // chefes de evento
        NPCID.MourningWood => FolhasJogoBase.ArvoreLamento,
        NPCID.Pumpking => FolhasJogoBase.AboboraRei,
        NPCID.Everscream => FolhasJogoBase.PinheiroGrito,
        NPCID.IceQueen => FolhasJogoBase.RainhaGelo,
        NPCID.SantaNK1 => FolhasJogoBase.PapaiNoelNK1,
        NPCID.MartianSaucer => FolhasJogoBase.DiscoMarciano,
        NPCID.LunarTowerVortex => FolhasJogoBase.PilarVortex,
        NPCID.LunarTowerStardust => FolhasJogoBase.PilarPoeira,
        NPCID.LunarTowerNebula => FolhasJogoBase.PilarNebulosa,
        NPCID.LunarTowerSolar => FolhasJogoBase.PilarSolar,
        NPCID.DD2Betsy => FolhasJogoBase.Betsy,
        NPCID.DD2DarkMageT1 => FolhasJogoBase.MagoNegro,
        NPCID.DD2OgreT2 => FolhasJogoBase.Ogro,
        _ => null,
    };

    // Onde o jogo põe o centro do quadro dele (conta do desenho comum dos NPCs do jogo), no mundo.
    public static Vector2 Pivo(NPC npc, ParteJogoBase p)
    {
        float extra = 0f;
        try { extra = Main.NPCAddHeight(npc); } catch (Exception) { }
        float y = npc.position.Y + npc.height - p.QuadroJogoA * npc.scale + 4f + p.QuadroJogoA / 2 * npc.scale + extra + npc.gfxOffY;
        return new Vector2(npc.position.X + npc.width / 2, y);
    }

    // Desenha um quadro da folha nova com o centro do desenho no mesmo lugar do desenho do jogo (pivoTela = Pivo - tela).
    public static void Desenhar(SpriteBatch sb, ParteJogoBase p, int indice, Vector2 pivoTela, float rot, float escNpc, bool virado, Color cor)
    {
        float sx = virado ? -1f : 1f;
        Vector2 desvio = new Vector2(p.Dx * sx, p.Dy) * escNpc + new Vector2((p.L / 2f - p.Ox) * sx, p.A / 2f - p.Oy) * escNpc * p.Esc;
        Vector2 centro = pivoTela + desvio.RotatedBy(rot);
        sb.Draw(p.Textura, centro, p.Quadro(indice), cor, rot, new Vector2(p.L / 2f, p.A / 2f), escNpc * p.Esc,
            virado ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
    }

    public static void Som(ParteJogoBase p, int anim, Vector2 onde, float volume = 0.7f)
    {
        if (Main.dedServ) return;
        string s = p.SomDe(anim);
        if (string.IsNullOrEmpty(s)) return;
        try { SoundEngine.PlaySound(new SoundStyle($"Ruptura/Assets/Sons/JogoBase/{p.PastaSom}/{s}") { Volume = volume, PitchVariance = 0.08f, MaxInstances = 3 }, onde); }
        catch (Exception) { }
    }

    // ---- mortes: tocam na camada de efeitos (VfxSistema), no lugar onde o chefe caiu
    struct Morte
    {
        public ParteJogoBase P;
        public int Anim, Tempo;
        public Vector2 Pivo;
        public float Rot, Esc;
        public bool Virado;
    }

    static readonly List<Morte> mortes = new();
    public static bool TemMorte => mortes.Count > 0;

    public static void Morrer(ParteJogoBase p, Vector2 pivo, float rot, float esc, bool virado)
    {
        int a = p.Indice("morte");
        if (a < 0 || Main.dedServ || mortes.Count >= 6) return;
        mortes.Add(new Morte { P = p, Anim = a, Pivo = pivo, Rot = rot, Esc = esc, Virado = virado });
        // a arte das mortes dos Pilares e do Pinheiro é fraca e a da Árvore acaba no quadro 8: o resto vem em partículas
        Vector2 c = pivo + new Vector2(p.Dx * (virado ? -1f : 1f), p.Dy) * esc;
        Color? cor = p.Nome switch
        {
            "PilarVortex" => new Color(80, 255, 200),
            "PilarPoeira" => new Color(110, 170, 255),
            "PilarNebulosa" => new Color(255, 110, 220),
            "PilarSolar" => new Color(255, 150, 60),
            "ArvoreLamento" => Vfx.Brasa,
            "PinheiroGrito" => new Color(255, 230, 120),
            _ => null,
        };
        if (cor.HasValue)
        {
            bool pilar = p.Nome.StartsWith("Pilar");
            Vfx.Estouro(c, cor.Value, pilar ? 210f : 120f, pilar ? 30 : 22, p.Nome != "PinheiroGrito");
            if (pilar) Vfx.Choque(c, cor.Value, 240f, 30, 2);
        }
    }

    public static void AtualizarMortes()
    {
        for (int i = mortes.Count - 1; i >= 0; i--)
        {
            Morte m = mortes[i];
            m.Tempo++;
            if (m.Tempo >= m.P.AnimDe(m.Anim).N * RitmoLento + 18) mortes.RemoveAt(i);
            else mortes[i] = m;
        }
    }

    public static void DesenharMortes(SpriteBatch sb, Vector2 tela)
    {
        for (int i = 0; i < mortes.Count; i++)
        {
            Morte m = mortes[i];
            Anim a = m.P.AnimDe(m.Anim);
            int q = Math.Min(a.N - 1, m.Tempo / RitmoLento);
            float some = 1f - Math.Clamp((m.Tempo - a.N * RitmoLento) / 18f, 0f, 1f);
            Color luz = Lighting.GetColor((int)(m.Pivo.X / 16f), (int)(m.Pivo.Y / 16f));
            Desenhar(sb, m.P, a.Ini + q, m.Pivo - tela, m.Rot, m.Esc, m.Virado, luz * some);
        }
    }

    public static void Limpar() => mortes.Clear();
}

// Estado da animação de cada chefe do jogo base. Só entra nos chefes da tabela (AppliesToEntity), para não pesar no
// desenho dos outros NPCs.
public class AnimJogoBaseNPC : GlobalNPC
{
    public override bool InstancePerEntity => true;

    public override bool AppliesToEntity(NPC npc, bool lateInstantiation)
    {
        ParteJogoBase p = AnimJogoBase.ParteDe(npc.type);
        return p != null && !p.SoMorte;
    }

    public int Anim = -1, Tempo, Espera;
    bool lento, viu, trocouFase, giroTocado, ilusaoFeita;
    float ai0, ai1, velAntes;
    int cosmetico = 300;

    ParteJogoBase P(NPC npc) => AnimJogoBase.ParteDe(npc.type);

    // a arte é da 1ª fase: fora dela os golpes ficam com o desenho do jogo
    static bool FaseCerta(NPC npc) => npc.type switch
    {
        NPCID.Retinazer or NPCID.Spazmatism => npc.ai[0] == 0f,
        NPCID.Plantera => npc.life > npc.lifeMax / 2,
        NPCID.BrainofCthulhu => NPC.AnyNPCs(NPCID.Creeper),
        NPCID.DukeFishron => npc.ai[0] < 10f,
        _ => true,
    };

    public bool Tocar(NPC npc, string nome, bool forcar = false)
    {
        ParteJogoBase p = P(npc);
        if (p == null || Main.dedServ) return false;
        int i = p.Indice(nome);
        if (i < 0) return false;
        if (!forcar && (Anim >= 0 || Espera > 0 || !FaseCerta(npc))) return false;
        Anim = i;
        Tempo = 0;
        lento = forcar;
        AnimJogoBase.Som(p, i, npc.Center);
        return true;
    }

    public override void PostAI(NPC npc)
    {
        if (Main.dedServ) return;
        ParteJogoBase p = P(npc);
        if (p == null) return;
        if (Anim >= 0)
        {
            Tempo++;
            if (Tempo >= p.AnimDe(Anim).N * (lento ? AnimJogoBase.RitmoLento : AnimJogoBase.Ritmo))
            {
                Anim = -1;
                Espera = AnimJogoBase.Recarga;
            }
        }
        else if (Espera > 0) Espera--;
        if (cosmetico > 0) cosmetico--;

        float a0 = npc.ai[0], a1 = npc.ai[1];
        float vel = npc.velocity.Length();
        if (viu)
        {
            switch (npc.type)
            {
                case NPCID.SkeletronHead:
                case NPCID.SkeletronPrime:
                    // começo do giro: o grito; o Esqueletron solta o som do giro quando o grito acaba
                    if (ai1 == 0f && a1 == 1f) { Tocar(npc, "grito", true); giroTocado = false; }
                    if (npc.type == NPCID.SkeletronHead && a1 == 1f && Anim < 0 && !giroTocado)
                    {
                        giroTocado = true;
                        try { SoundEngine.PlaySound(new SoundStyle("Ruptura/Assets/Sons/JogoBase/06_esqueletron/giro") { Volume = 0.55f, MaxInstances = 2 }, npc.Center); }
                        catch (Exception) { }
                    }
                    break;
                case NPCID.Retinazer:
                case NPCID.Spazmatism:
                    // o olho estoura (o jogo solta a casca e troca para o desenho mecânico): a "morte" da 1ª fase cobre a troca
                    if (!trocouFase && ai0 < 2f && a0 >= 2f) { trocouFase = true; Tocar(npc, "morte", true); }
                    break;
                case NPCID.Plantera:
                    if (!trocouFase && npc.life <= npc.lifeMax / 2) { trocouFase = true; Tocar(npc, "mordida", true); }
                    break;
                case NPCID.DukeFishron:
                    if (vel > 14f && vel > velAntes + 5f) Tocar(npc, "investida");
                    break;
                case NPCID.EaterofWorldsHead:
                    if (cosmetico <= 0 && npc.HasValidTarget && Vector2.Distance(npc.Center, Main.player[npc.target].Center) < 110f && Tocar(npc, "mordida"))
                        cosmetico = 200;
                    else if (cosmetico <= 0 && npc.HasValidTarget && Vector2.Distance(npc.Center, Main.player[npc.target].Center) < 520f && Main.rand.NextBool(240) && Tocar(npc, "cuspir"))
                        cosmetico = 420;
                    break;
                case NPCID.TheDestroyer:
                    if (cosmetico <= 0 && npc.HasValidTarget && Vector2.Distance(npc.Center, Main.player[npc.target].Center) < 760f && Main.rand.NextBool(300) && Tocar(npc, "laser_carga"))
                        cosmetico = 480;
                    break;
            }
        }
        viu = true;
        ai0 = a0; ai1 = a1; velAntes = vel;
    }

    // o Cérebro: cada Creeper que cai faz o cérebro pulsar; o último abre a 2ª fase com a ilusão
    public void CreeperCaiu(NPC cerebro)
    {
        if (!NPC.AnyNPCs(NPCID.Creeper))
        {
            if (!ilusaoFeita) { ilusaoFeita = true; Tocar(cerebro, "ilusao", true); }
        }
        else Tocar(cerebro, "pulso");
    }

    public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (Anim < 0 || npc.IsABestiaryIconDummy) return true;
        ParteJogoBase p = P(npc);
        if (p == null) return true;
        Anim a = p.AnimDe(Anim);
        int q = Math.Min(a.N - 1, Tempo / (lento ? AnimJogoBase.RitmoLento : AnimJogoBase.Ritmo));
        AnimJogoBase.Desenhar(spriteBatch, p, a.Ini + q, AnimJogoBase.Pivo(npc, p) - screenPos, npc.rotation, npc.scale, npc.spriteDirection == 1, npc.GetAlpha(drawColor));
        return false;
    }

    public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (!AnimJogoBase.Depurar || Anim >= 0 || npc.IsABestiaryIconDummy) return;
        ParteJogoBase p = P(npc);
        if (p == null) return;
        AnimJogoBase.Desenhar(spriteBatch, p, p.AnimDe(0).Ini, AnimJogoBase.Pivo(npc, p) - screenPos, npc.rotation, npc.scale, npc.spriteDirection == 1, Color.White * 0.5f);
    }
}

// Olha os NPCs e projéteis que nascem e somem a cada tick: um tiro conhecido perto do chefe dispara o golpe dele,
// um lacaio que nasce também, e um chefe que some com a vida zerada (morreu, não fugiu) toca a morte.
public class AnimJogoBaseSistema : ModSystem
{
    static readonly int[] tipoNpc = new int[Main.maxNPCs];
    static readonly Vector2[] pivo = new Vector2[Main.maxNPCs];
    static readonly float[] rot = new float[Main.maxNPCs], esc = new float[Main.maxNPCs];
    static readonly bool[] virado = new bool[Main.maxNPCs];
    static readonly int[] tipoPivo = new int[Main.maxNPCs];
    static readonly int[] tipoProj = new int[Main.maxProjectiles];
    static bool primeiraNpc = true, primeiraProj = true;

    static void Zerar()
    {
        Array.Clear(tipoNpc, 0, tipoNpc.Length);
        Array.Clear(tipoProj, 0, tipoProj.Length);
        Array.Fill(tipoPivo, -1);
        primeiraNpc = primeiraProj = true;
        AnimJogoBase.Limpar();
    }

    public override void OnWorldLoad() => Zerar();
    public override void OnWorldUnload() => Zerar();

    static bool Devorador(int t) => t == NPCID.EaterofWorldsHead || t == NPCID.EaterofWorldsBody || t == NPCID.EaterofWorldsTail;

    public override void PostUpdateNPCs()
    {
        if (Main.dedServ) return;
        AnimJogoBase.AtualizarMortes();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            int t = n.active ? n.type + 1 : 0;
            int antes = tipoNpc[i];
            if (antes != t && !primeiraNpc)
            {
                if (antes != 0) Saiu(i, antes - 1, n);
                if (t != 0) Entrou(n);
            }
            tipoNpc[i] = t;
            if (t == 0) continue;
            ParteJogoBase p = AnimJogoBase.ParteDe(n.type);
            if (p != null) pivo[i] = AnimJogoBase.Pivo(n, p);
            else if (Devorador(n.type)) pivo[i] = n.Center;
            else continue;
            tipoPivo[i] = n.type;
            rot[i] = n.rotation;
            esc[i] = n.scale;
            virado[i] = n.spriteDirection == 1;
        }
        primeiraNpc = false;
    }

    static void Saiu(int i, int tipo, NPC n)
    {
        // o espaço foi reaproveitado por outro NPC no mesmo tick, ou ele só sumiu (fugiu, despawn): nada
        if (n.type != tipo || n.life > 0) return;
        if (tipo == NPCID.Creeper)
        {
            NPC c = Perto(n.Center, 3000f, NPCID.BrainofCthulhu);
            if (!c.IsNull && c.TryGetGlobalNPC(out AnimJogoBaseNPC g)) g.CreeperCaiu(c);
            return;
        }
        if (Devorador(tipo))
        {
            for (int k = 0; k < Main.maxNPCs; k++)
                if (k != i && Main.npc[k].active && Devorador(Main.npc[k].type)) return;
            AnimJogoBase.Morrer(FolhasJogoBase.Devorador, pivo[i], rot[i], esc[i], virado[i]);
            return;
        }
        // os Gêmeos e a Plantera morrem na 2ª fase, que a arte nova não tem
        if (tipo == NPCID.Retinazer || tipo == NPCID.Spazmatism || tipo == NPCID.MartianSaucer) return;
        // o Disco Marciano cai quando o núcleo morre: a explosão nova vai no lugar do disco
        if (tipo == NPCID.MartianSaucerCore)
        {
            int melhor = -1;
            float d = 700f * 700f;
            for (int k = 0; k < Main.maxNPCs; k++)
            {
                if (tipoPivo[k] != NPCID.MartianSaucer) continue;
                float dd = Vector2.DistanceSquared(pivo[k], n.Center);
                if (dd < d) { d = dd; melhor = k; }
            }
            if (melhor >= 0) AnimJogoBase.Morrer(FolhasJogoBase.DiscoMarciano, pivo[melhor], rot[melhor], esc[melhor], virado[melhor]);
            return;
        }
        ParteJogoBase p = AnimJogoBase.ParteDe(tipo);
        if (p != null) AnimJogoBase.Morrer(p, pivo[i], rot[i], esc[i], virado[i]);
    }

    static void Entrou(NPC n)
    {
        int t = n.type;
        if (t == NPCID.VileSpit || t == NPCID.VileSpitEaterOfWorlds) Golpe(n.Center, 300f, "cuspir", NPCID.EaterofWorldsHead);
        else if (t == NPCID.Bee || t == NPCID.BeeSmall) Golpe(n.Center, 600f, "enxame", NPCID.QueenBee);
        else if (t == NPCID.LeechHead || t == NPCID.TheHungryII) Golpe(n.Center, 520f, "rugido", NPCID.WallofFlesh);
        else if (t == NPCID.AncientCultistSquidhead || t == NPCID.CultistDragonHead) Golpe(n.Center, 1000f, "conjurar", NPCID.CultistBoss);
        else if (t == NPCID.DD2SkeletonT1 || t == NPCID.DD2SkeletonT3) Golpe(n.Center, 500f, "conjurar", NPCID.DD2DarkMageT1);
    }

    public override void PostUpdateProjectiles()
    {
        if (Main.dedServ) return;
        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile p = Main.projectile[i];
            int t = p.active ? p.type + 1 : 0;
            if (t == tipoProj[i]) continue;
            tipoProj[i] = t;
            if (t != 0 && !primeiraProj && !(p.friendly && !p.hostile)) Tiro(p.type, p.Center);
        }
        primeiraProj = false;
    }

    static void Tiro(int t, Vector2 c)
    {
        if (t == ProjectileID.QueenBeeStinger || t == ProjectileID.Stinger) Golpe(c, 420f, "ferrao", NPCID.QueenBee);
        else if (t == ProjectileID.DeerclopsIceSpike || t == ProjectileID.DeerclopsRangedProjectile) Golpe(c, 900f, "pisotear", NPCID.Deerclops);
        else if (t == ProjectileID.InsanityShadowHostile) Golpe(c, 1600f, "rugido", NPCID.Deerclops);
        else if (t == ProjectileID.EyeLaser) Golpe(c, 170f, "laser_carga", NPCID.WallofFleshEye, NPCID.Retinazer);
        else if (t == ProjectileID.DeathLaser) Golpe(c, 260f, "laser_carga", NPCID.TheDestroyer, NPCID.Retinazer);
        else if (t == ProjectileID.CursedFlameHostile) Golpe(c, 170f, "chamas", NPCID.Spazmatism);
        else if (t == ProjectileID.SeedPlantera || t == ProjectileID.PoisonSeedPlantera || t == ProjectileID.ThornBall) Golpe(c, 260f, "espinhos", NPCID.Plantera);
        else if (t == ProjectileID.EyeBeam) Golpe(c, 170f, "laser_olhos", NPCID.GolemHead);
        else if (t == ProjectileID.SharknadoBolt) Golpe(c, 420f, "tornado", NPCID.DukeFishron);
        else if (t == ProjectileID.CultistBossFireBall || t == ProjectileID.CultistBossIceMist || t == ProjectileID.CultistBossLightningOrb)
            Golpe(c, 420f, "conjurar", NPCID.CultistBoss);
        // chefes de evento
        else if (t == ProjectileID.FlamingWood || t == ProjectileID.GreekFire1) Golpe(c, 340f, "galhos", NPCID.MourningWood);
        else if (t == ProjectileID.FlamingScythe || t == ProjectileID.FlamingJack) Golpe(c, 420f, "chamas", NPCID.Pumpking);
        else if (t == ProjectileID.OrnamentHostile || t == ProjectileID.PineNeedleHostile) Golpe(c, 320f, "enfeites", NPCID.Everscream);
        else if (t == ProjectileID.FrostWave || t == ProjectileID.FrostShard) Golpe(c, 320f, "nevasca", NPCID.IceQueen);
        else if (t == ProjectileID.BulletDeadeye || t == ProjectileID.RocketSkeleton || t == ProjectileID.SantaBombs) Golpe(c, 260f, "metralha", NPCID.SantaNK1);
        else if (t == ProjectileID.SaucerDeathray || t == ProjectileID.SaucerLaser || t == ProjectileID.SaucerMissile) Golpe(c, 420f, "raio", NPCID.MartianSaucer);
        else if (t == ProjectileID.DD2BetsyFireball || t == ProjectileID.DD2BetsyFlameBreath) Golpe(c, 520f, "sopro", NPCID.DD2Betsy);
        else if (t == ProjectileID.DD2DarkMageBolt || t == ProjectileID.DD2DarkMageRaise || t == ProjectileID.DD2DarkMageHeal) Golpe(c, 320f, "conjurar", NPCID.DD2DarkMageT1);
        else if (t == ProjectileID.DD2OgreSmash || t == ProjectileID.DD2OgreStomp || t == ProjectileID.DD2OgreSpit) Golpe(c, 320f, "porrete", NPCID.DD2OgreT2);
    }

    static NPC Perto(Vector2 c, float raio, int tipo, int tipo2 = -1)
    {
        NPC melhor = default;
        float d = raio * raio;
        for (int k = 0; k < Main.maxNPCs; k++)
        {
            NPC n = Main.npc[k];
            if (!n.active || (n.type != tipo && n.type != tipo2)) continue;
            float dd = Vector2.DistanceSquared(n.Center, c);
            if (dd < d) { d = dd; melhor = n; }
        }
        return melhor;
    }

    static void Golpe(Vector2 c, float raio, string anim, int tipo, int tipo2 = -1)
    {
        NPC n = Perto(c, raio, tipo, tipo2);
        if (!n.IsNull && n.TryGetGlobalNPC(out AnimJogoBaseNPC g)) g.Tocar(n, anim);
    }

    // "/ruptura anim <nome>": toca a animação no chefe do jogo base mais perto (para testar)
    public static string Forcar(Vector2 onde, string nome)
    {
        NPC melhor = default;
        float d = 3000f * 3000f;
        for (int k = 0; k < Main.maxNPCs; k++)
        {
            NPC n = Main.npc[k];
            if (!n.active || AnimJogoBase.ParteDe(n.type) == null) continue;
            float dd = Vector2.DistanceSquared(n.Center, onde);
            if (dd < d) { d = dd; melhor = n; }
        }
        if (melhor.IsNull) return "Nenhum chefe do jogo base por perto.";
        ParteJogoBase p = AnimJogoBase.ParteDe(melhor.type);
        string lista = "";
        for (int i = 0; i < p.Quantas; i++) lista += (i > 0 ? ", " : "") + p.NomeDe(i);
        if (string.IsNullOrEmpty(nome)) return $"{p.Nome}: {lista}.";
        if (nome == "morte")
        {
            AnimJogoBase.Morrer(p, AnimJogoBase.Pivo(melhor, p), melhor.rotation, melhor.scale, melhor.spriteDirection == 1);
            return $"{p.Nome}: morte (por cima).";
        }
        if (!melhor.TryGetGlobalNPC(out AnimJogoBaseNPC g)) return "Sem estado de animação.";
        g.Espera = 0;
        g.Anim = -1;
        return g.Tocar(melhor, nome, true) ? $"{p.Nome}: {nome}." : $"{p.Nome} não tem \"{nome}\". Tem: {lista}.";
    }
}
