using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Gerados;

// 0.7.4: poderes de magia que não são tiros. Cada cajado, tomo, orbe, instrumento, cajado de osso, tomo maldito, totem e
// talismã do catálogo recebe, pela semente do item e pelo conjunto visual dele (os mesmos 14 das magias com volume), um
// jeito próprio de lançar a magia: feixe contínuo, coluna, erupção pelo chão, corrente entre inimigos, lâminas que giram e
// disparam, vórtice, muralha, chuva de magias, sopro em cone, mão que agarra e esmaga, ou runa-armadilha. Três em cada dez
// itens comuns e raros continuam com o tiro (com o desenho das magias com volume); as armas de assinatura têm sempre um
// poder. O poder da família (sigilo, runas, orbe, maldição) continua por cima. Tudo roda como modos do ProjEfeito
// (320 a 330): nenhum tipo novo de projétil. Desenho em escala 1 (os tamanhos abaixo já são os da tela).
public static class PoderMagico
{
    public const int Feixe = 320, Coluna = 321, Erupcao = 322, Corrente = 323, Laminas = 324, Vortice = 325, Muralha = 326,
        Chuva = 327, Sopro = 328, Mao = 329, Armadilha = 330;
    public static bool Eh(int modo) => modo >= Feixe && modo <= Armadilha;

    const int PassosErupcao = 9;

    // poderes de cada conjunto visual (0 cósmico ... 11 metálico, 12 sangue, 13 natureza)
    static readonly int[][] PorConjunto =
    {
        new[] { Chuva, Vortice, Feixe, Armadilha, Laminas },        // cósmico: chuva de estrelas, buraco negro
        new[] { Sopro, Erupcao, Armadilha, Vortice, Mao },          // venenoso: gás, gêiseres de ácido
        new[] { Mao, Vortice, Corrente, Erupcao, Armadilha },       // corrompido: mão sombria, tentáculos
        new[] { Coluna, Laminas, Feixe, Chuva, Muralha },           // sagrado: pilar de luz, espadas de luz
        new[] { Feixe, Laminas, Muralha, Coluna, Corrente },        // puro: prisma, cristais
        new[] { Erupcao, Sopro, Chuva, Coluna, Armadilha },         // ígneo: erupções, bafo de fogo, meteoros
        new[] { Muralha, Coluna, Sopro, Laminas, Vortice },         // glacial: muralha e espinhos de gelo, geada
        new[] { Corrente, Coluna, Feixe, Armadilha, Laminas },      // elétrico: corrente, raio do céu
        new[] { Vortice, Mao, Feixe, Muralha, Corrente },           // abissal: redemoinho, tentáculo
        new[] { Erupcao, Muralha, Mao, Chuva, Coluna },             // telúrico: pedras, muralha e mão de pedra
        new[] { Vortice, Feixe, Coluna, Muralha, Sopro },           // aquático: redemoinho, jato, gêiser
        new[] { Laminas, Chuva, Corrente, Erupcao, Armadilha },     // metálico: espadas, correntes, espetos
        new[] { Mao, Erupcao, Sopro, Corrente, Vortice },           // sangue: garra, espinhos de sangue
        new[] { Mao, Erupcao, Armadilha, Muralha, Chuva },          // natureza: vinhas, raízes, flor, espinheiro
    };

    public static bool UsaPoder(DefItem d) => d != null && d.Tipo == Tipo.Arma && d.Familia is Familia.CajadoMagico or Familia.TomoMagico
        or Familia.Orbe or Familia.Instrumento or Familia.CajadoOsso or Familia.TomoMaldito or Familia.Totem or Familia.Talisma;

    static readonly Dictionary<string, int> cache = new();

    // o modo do poder do item (0 = continua com o tiro)
    public static int De(DefItem d)
    {
        if (!UsaPoder(d)) return 0;
        if (cache.TryGetValue(d.Id, out int m)) return m;
        int h = Arte.Hash(d.Id + "#poder");
        int[] lista = PorConjunto[Conj(d)];
        m = d.Nivel < 2 && h % 100 < 30 ? 0 : lista[h / 100 % lista.Length];
        cache[d.Id] = m;
        return m;
    }

    static int Conj(DefItem d) => Math.Clamp(Magia.Conjunto(FxTema.De(d), d.Origem), 0, Magia.Conjuntos - 1);

    // ---------------------------------------------------------------- texto da dica
    public static string Texto(DefItem d, bool pt, string elem)
    {
        int m = De(d);
        bool assin = d != null && d.Nivel >= 2;
        int lam = assin ? 4 : 3, cor = 4 + (d?.Nivel ?? 0);
        return m switch
        {
            Feixe => pt ? "Poder: Feixe. Segure para manter um feixe contínuo que segue o cursor e para nos blocos"
                : "Power: Beam. Hold to keep a continuous beam that follows the cursor and stops at blocks",
            Coluna => pt ? $"Poder: Coluna. Uma coluna de {elem} cai do céu (ou sobe do chão) embaixo do cursor"
                : $"Power: Pillar. A {elem} pillar falls from the sky (or rises from the ground) under the cursor",
            Erupcao => pt ? "Poder: Erupção. Uma fileira de erupções corre pelo chão para o lado do cursor e joga os inimigos para cima"
                : "Power: Eruption. A row of eruptions runs along the ground toward the cursor and knocks enemies up",
            Corrente => pt ? $"Poder: Corrente. Salta entre até {cor} inimigos a partir do mais perto do cursor"
                : $"Power: Chain. Jumps between up to {cor} enemies, starting from the one nearest the cursor",
            Laminas => pt ? $"Poder: Lâminas. {lam} lâminas giram em volta de você e disparam no alvo do cursor"
                : $"Power: Blades. {lam} blades circle you and then shoot at the target under the cursor",
            Vortice => pt ? "Poder: Vórtice. Um redemoinho lento que puxa e fere os inimigos (até 2 ao mesmo tempo)"
                : "Power: Vortex. A slow whirlpool that pulls in and hurts enemies (up to 2 at once)",
            Muralha => pt ? "Poder: Muralha. Ergue uma muralha no cursor que fere, empurra e barra tiros inimigos (até 2)"
                : "Power: Wall. Raises a wall at the cursor that hurts, pushes and blocks enemy shots (up to 2)",
            Chuva => pt ? "Poder: Chuva. Uma chuva de magias cai do céu sobre o cursor"
                : "Power: Rain. A rain of spells falls from the sky onto the cursor",
            Sopro => pt ? $"Poder: Sopro. Segure para soprar um cone de {elem} que aplica o mal da origem"
                : $"Power: Breath. Hold to breathe a {elem} cone that inflicts the origin's affliction",
            Mao => pt ? "Poder: Mão. Uma mão sai do chão, agarra o inimigo perto do cursor e o esmaga"
                : "Power: Hand. A hand rises from the ground, grabs the enemy near the cursor and crushes it",
            Armadilha => pt ? "Poder: Armadilha. Deixa uma runa no chão que explode quando um inimigo chega perto (até 3)"
                : "Power: Trap. Leaves a rune on the ground that explodes when an enemy comes near (up to 3)",
            _ => null,
        };
    }

    // ---------------------------------------------------------------- lançar (no Shoot do item, só no dono)
    public static bool Lancar(Player p, DefItem d, Item item, Vector2 pos, Vector2 vel, int dano, float recuo)
    {
        int modo = De(d);
        if (modo == 0) return false;
        if (p.whoAmI != Main.myPlayer) return true;
        DamageClass c = item.DamageType;
        Vector2 mouse = Main.MouseWorld;
        Vector2 dir = (mouse - p.Center).SafeNormalize(new Vector2(p.direction, 0f));
        int tipo = item.type;
        int conj = Conj(d);
        switch (modo)
        {
            case Feixe:
            case Sopro:
            {
                // canalizado: o mesmo feixe se renova enquanto o ataque continua
                var ja = Meus(p, modo, tipo);
                if (ja.Count > 0) ja[0].Projectile.timeLeft = Math.Max(ja[0].Projectile.timeLeft, item.useAnimation + 10);
                else Estilo.Novo(p, modo, p.Center, dir, (int)(dano * (modo == Feixe ? 0.42f : 0.36f)), tipo, item.useAnimation + 10, c, true, recuo * 0.3f);
                break;
            }
            case Coluna:
            {
                bool doChao = conj is 4 or 6 or 9 or 10;   // cristal, gelo, pedra e gêiser sobem do chão
                Estilo.Novo(p, Coluna, Chao(mouse), Vector2.Zero, (int)(dano * 1.35f), tipo, doChao ? 1 : 0, c, true, recuo);
                break;
            }
            case Erupcao:
            {
                int lado = mouse.X >= p.Center.X ? 1 : -1;
                Vector2 ini = Chao(p.Bottom + new Vector2(lado * 44f, -24f));
                Estilo.Novo(p, Erupcao, ini, new Vector2(lado, 0f), (int)(dano * 1.0f), tipo, 0, c, true, recuo);
                break;
            }
            case Corrente:
                Estilo.Novo(p, Corrente, p.Center, mouse - p.Center, (int)(dano * 0.95f), tipo, 0, c, true, recuo * 0.5f);
                break;
            case Laminas:
            {
                if (Meus(p, Laminas, tipo).Count > 9) break;
                int n = d.Nivel >= 2 ? 4 : 3;
                for (int i = 0; i < n; i++)
                    Estilo.Novo(p, Laminas, p.Center, Vector2.Zero, (int)(dano * 0.52f), tipo, i + n * 10, c, true, recuo * 0.5f);
                break;
            }
            case Vortice:
                Limitar(p, Vortice, tipo, 2);
                Estilo.Novo(p, Vortice, p.Center + dir * 50f, dir * 4.5f, (int)(dano * 0.34f), tipo, 0, c, true, 0f);
                break;
            case Muralha:
                Limitar(p, Muralha, tipo, 2);
                Estilo.Novo(p, Muralha, Chao(mouse), Vector2.Zero, (int)(dano * 1.1f), tipo, 0, c, true, recuo * 2f);
                break;
            case Chuva:
                Estilo.Novo(p, Chuva, mouse, Vector2.Zero, (int)(dano * 0.6f), tipo, 0, c, true, recuo);
                break;
            case Mao:
            {
                Limitar(p, Mao, tipo, 2);
                NPC alvo = Motor.MaisPerto(mouse, 220f, -1);
                Vector2 b = !alvo.IsNull ? Chao(alvo.Bottom - new Vector2(0f, 20f)) : Chao(mouse);
                Estilo.Novo(p, Mao, b, Vector2.Zero, (int)(dano * 0.55f), tipo, alvo.IsNull ? 0 : alvo.whoAmI + 1, c, true, recuo);
                break;
            }
            case Armadilha:
                Limitar(p, Armadilha, tipo, 3, true);
                Estilo.Novo(p, Armadilha, Chao(mouse), Vector2.Zero, (int)(dano * 2.4f), tipo, 0, c, true, recuo * 2f);
                break;
        }
        return true;
    }

    static Vector2 Chao(Vector2 de) => Estilo.Chao(de - new Vector2(0f, 8f), 40);

    static List<ProjEfeito> Meus(Player p, int modo, int item)
    {
        var l = new List<ProjEfeito>();
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == p.whoAmI && q.ModProjectile is ProjEfeito pe && (int)q.ai[0] == modo && (int)q.ai[1] == item) l.Add(pe);
        return l;
    }

    // no máximo "max" do mesmo item: o mais velho some (nas armadilhas só contam as armadas)
    static void Limitar(Player p, int modo, int item, int max, bool soArmadas = false)
    {
        var l = Meus(p, modo, item);
        if (soArmadas) l.RemoveAll(pe => pe.MEstado != 0);
        while (l.Count >= max)
        {
            ProjEfeito velho = l[0];
            foreach (ProjEfeito pe in l) if (pe.MT > velho.MT) velho = pe;
            velho.Projectile.Kill();
            l.Remove(velho);
        }
    }

    // ---------------------------------------------------------------- dados do item
    static DefItem Def(ProjEfeito e)
    {
        if (e.ED == null) e.ED = Arte.Def((int)e.Projectile.ai[1]);
        return e.ED;
    }

    static float G(DefItem d) => d != null && d.Nivel >= 2 ? 1.5f : 1f;   // assinatura: 50% maior
    static Color Cor(ProjEfeito e) => FxTema.CorDe(Def(e));
    static Visual Vis(ProjEfeito e) => FxTema.De(Def(e));
    static int Conj(ProjEfeito e) { DefItem d = Def(e); return d == null ? 4 : Conj(d); }
    static int Semente(ProjEfeito e) { DefItem d = Def(e); return d == null ? 0 : Arte.Hash(d.Id); }
    static Color Claro(Color c, float k = 0.55f) => Color.Lerp(c, Color.White, k);
    static Player Dono(Projectile pr) => Main.player[pr.owner];
    static bool Meu(Projectile pr) => pr.owner == Main.myPlayer;

    static void Som(ProjEfeito e, Vector2 onde, float volume = 0.7f, float tom = 0f) => SonsItens.Tocar(Def(e), onde, volume, tom);

    // ---------------------------------------------------------------- nascer
    public static void Nascer(ProjEfeito e)
    {
        Projectile pr = e.Projectile;
        DefItem d = Def(e);
        float g = G(d);
        switch ((int)pr.ai[0])
        {
            case Feixe:
            case Sopro:
                pr.timeLeft = Math.Max(12, (int)pr.ai[2]);
                pr.Resize(20, 20);
                pr.localNPCHitCooldown = 10;
                e.MA = pr.velocity.ToRotation();
                pr.velocity = e.MA.ToRotationVector2() * 0.01f;
                break;
            case Coluna:
            {
                Vector2 b = pr.Center;
                pr.timeLeft = 46;
                pr.Resize((int)(64 * g), 40);
                pr.Center = b;
                pr.localNPCHitCooldown = 60;
                pr.friendly = false;
                e.MP1 = b;
                e.MEstado = (int)pr.ai[2];
                break;
            }
            case Erupcao:
                e.MC = pr.velocity.X >= 0f ? 1f : -1f;
                pr.velocity = Vector2.Zero;
                pr.timeLeft = PassosErupcao * 4 + 26;
                e.MP1 = pr.Center;
                pr.Resize((int)(70 * g), (int)(96 * g));
                pr.Bottom = e.MP1;
                pr.localNPCHitCooldown = 120;
                e.MPts = new List<Vector2>();
                break;
            case Corrente:
                pr.timeLeft = 22;
                pr.localNPCHitCooldown = 120;
                MontarCorrente(e, pr, d);
                pr.velocity = Vector2.Zero;
                pr.Resize(12, 12);
                break;
            case Laminas:
                pr.timeLeft = 120;
                pr.Resize((int)(34 * g), (int)(34 * g));
                pr.localNPCHitCooldown = 20;
                pr.friendly = false;
                e.MAlvo = (int)pr.ai[2] % 10;
                e.MGiro = Math.Max(1, (int)pr.ai[2] / 10);
                break;
            case Vortice:
                pr.timeLeft = 120;
                pr.Resize((int)(120 * g), (int)(120 * g));
                pr.localNPCHitCooldown = 15;
                break;
            case Muralha:
            {
                Vector2 b = pr.Center;
                e.MP1 = b;
                pr.timeLeft = 300;
                pr.Resize((int)(46 * g), (int)(176 * g));
                pr.Bottom = b;
                pr.localNPCHitCooldown = 40;
                break;
            }
            case Chuva:
            {
                pr.timeLeft = 100;
                pr.Resize(16, 16);
                pr.localNPCHitCooldown = 6;
                e.MPts = new List<Vector2>();
                e.MP1 = new Vector2(Main.rand.NextFloat(-3f, 3f), 17f);
                Vector2 chao = Chao(pr.Center);
                e.MB = chao.Y > pr.Center.Y - 4f && chao != pr.Center - new Vector2(0f, 8f) ? chao.Y : pr.Center.Y + 80f;
                e.MGiro = d != null && d.Nivel >= 2 ? 6 : 4;
                break;
            }
            case Mao:
            {
                Vector2 b = pr.Center;
                pr.timeLeft = 74;
                pr.Resize((int)(110 * g), (int)(110 * g));
                pr.Center = b - new Vector2(0f, 40f * g);
                pr.localNPCHitCooldown = 30;
                pr.friendly = false;
                e.MAlvo = (int)pr.ai[2] - 1;
                e.MP1 = b;
                e.MB = pr.damage;
                break;
            }
            case Armadilha:
            {
                Vector2 b = pr.Center;
                e.MP1 = b;
                pr.timeLeft = 900;
                pr.Resize(40, 40);
                pr.Center = b - new Vector2(0f, 20f);
                pr.friendly = false;
                break;
            }
        }
    }

    // corrente: do jogador ao inimigo mais perto do cursor e dali aos vizinhos (ninguém duas vezes)
    static void MontarCorrente(ProjEfeito e, Projectile pr, DefItem d)
    {
        Vector2 cursor = pr.Center + pr.velocity;
        e.MP1 = cursor;
        e.MVisto = new List<int>();
        e.MPts = new List<Vector2> { pr.Center };
        int max = 4 + (d?.Nivel ?? 0);
        NPC n = Motor.MaisPerto(cursor, 260f, -1);
        if (n.IsNull) n = Motor.MaisPerto(pr.Center + pr.velocity.SafeNormalize(Vector2.UnitX) * 260f, 340f, -1);
        Vector2 ultimo = pr.Center;
        while (!n.IsNull && e.MVisto.Count < max && Vector2.Distance(ultimo, n.Center) < 700f)
        {
            e.MVisto.Add(n.whoAmI);
            e.MPts.Add(n.Center);
            ultimo = n.Center;
            NPC prox = default;
            float melhor = 360f;
            foreach (NPC q in Main.ActiveNPCs)
            {
                if (!q.CanBeChasedBy() || e.MVisto.Contains(q.whoAmI)) continue;
                float dist = Vector2.Distance(q.Center, ultimo);
                if (dist < melhor) { melhor = dist; prox = q; }
            }
            n = prox;
        }
        // ninguém por perto: o raio vai até o cursor e se desfaz
        if (e.MVisto.Count == 0)
        {
            Vector2 dir = pr.velocity.SafeNormalize(Vector2.UnitX);
            e.MPts.Add(pr.Center + dir * Math.Min(pr.velocity.Length(), 520f));
        }
    }

    // ---------------------------------------------------------------- AI
    public static void AI(ProjEfeito e)
    {
        float antes = Regua.Abrir(1f);
        try
        {
            Projectile pr = e.Projectile;
            switch ((int)pr.ai[0])
            {
                case Feixe: case Sopro: AICanal(e, pr); break;
                case Coluna: AIColuna(e, pr); break;
                case Erupcao: AIErupcao(e, pr); break;
                case Corrente: AICorrente(e, pr); break;
                case Laminas: AILaminas(e, pr); break;
                case Vortice: AIVortice(e, pr); break;
                case Muralha: AIMuralha(e, pr); break;
                case Chuva: AIChuva(e, pr); break;
                case Mao: AIMao(e, pr); break;
                case Armadilha: AIArmadilha(e, pr); break;
            }
        }
        finally { Regua.Fechar(antes); }
    }

    static void AICanal(ProjEfeito e, Projectile pr)
    {
        Player p = Dono(pr);
        if (!p.active || p.dead || p.HeldItem.type != (int)pr.ai[1]) { pr.Kill(); return; }
        if (Meu(pr))
        {
            float quer = (Main.MouseWorld - p.Center).ToRotation();
            e.MA += MathHelper.WrapAngle(quer - e.MA) * 0.3f;
            pr.velocity = e.MA.ToRotationVector2() * 0.01f;
            if (e.MT % 6 == 0) pr.netUpdate = true;
        }
        else if (pr.velocity != Vector2.Zero) e.MA = pr.velocity.ToRotation();
        Vector2 dir = e.MA.ToRotationVector2();
        p.ChangeDir(dir.X >= 0f ? 1 : -1);
        pr.Center = p.Center + dir * 26f;
        DefItem d = Def(e);
        float g = G(d);
        Color cor = Cor(e);
        int conj = Conj(e);
        if ((int)pr.ai[0] == Feixe)
        {
            float max = 660f * g, l = 0f;
            for (; l < max; l += 12f)
                if (Collision.SolidCollision(pr.Center + dir * l - new Vector2(4f), 8, 8)) break;
            e.MB = l;
            Vector2 fim = pr.Center + dir * l;
            for (float k = 0f; k < l; k += 60f) Lighting.AddLight(pr.Center + dir * k, cor.ToVector3() * 0.55f);
            if (Main.dedServ) return;
            if (e.MT % 3 == 0)
                Vfx.Soltar(Vfx.PFaisca, fim, Main.rand.NextVector2Circular(5f, 5f) - dir * 3f, Claro(cor), 26f * g, 14, 0f, 0.9f);
            if (e.MT % 5 == 0) Vfx.Soltar(Vfx.PGlow, fim, Vector2.Zero, cor, 90f * g, 10);
            if (conj == 10 && e.MT % 2 == 0)   // jato d'água: gotas soltas
                Dust.NewDustPerfect(pr.Center + dir * Main.rand.NextFloat(l), DustID.Water, dir.RotatedByRandom(0.5f) * 3f, 0, default, 1.3f);
            if (e.MT % 24 == 0) Som(e, pr.Center, 0.35f, 0.35f);
        }
        else
        {
            e.MB = 300f * g;
            Lighting.AddLight(pr.Center + dir * 120f, cor.ToVector3() * 0.6f);
            if (Main.dedServ) return;
            int part = conj == 5 ? Vfx.PChama : conj is 1 or 2 or 6 or 12 or 13 ? Vfx.PFumaca : Vfx.PGlow;
            for (int i = 0; i < 3; i++)
            {
                Vector2 v = dir.RotatedBy(Main.rand.NextFloat(-0.36f, 0.36f)) * Main.rand.NextFloat(9f, 14f) * g;
                Color cp = part == Vfx.PFumaca ? cor * 0.55f : Claro(cor, Main.rand.NextFloat(0.4f));
                Vfx.Soltar(part, pr.Center + dir * 10f, v, cp, Main.rand.NextFloat(26f, 40f) * g, Main.rand.Next(20, 28), 2.4f * g, 0.95f, part == Vfx.PChama ? -0.04f : 0f);
            }
            if (conj == 6 && Main.rand.NextBool(2))
                Vfx.Soltar(Vfx.PEstrela, pr.Center + dir * Main.rand.NextFloat(40f, 260f) * g, dir * 6f, Color.White, 18f, 18, 0f, 0.95f, 0f, 0.1f);
            if (e.MT % 20 == 0) Som(e, pr.Center, 0.4f, -0.1f);
        }
    }

    static void AIColuna(ProjEfeito e, Projectile pr)
    {
        int t = e.MT;
        Color cor = Cor(e);
        float g = G(Def(e));
        if (t < 14)
        {
            if (!Main.dedServ && t % 2 == 0) Vfx.Carga(e.MP1 - new Vector2(0f, 20f), cor, 70f * g, 2);
        }
        else if (t == 14)
        {
            pr.friendly = true;
            Som(e, e.MP1, 0.9f, -0.2f);
            if (!Main.dedServ)
            {
                float dist = Vector2.Distance(Main.LocalPlayer.Center, e.MP1);
                if (dist < 1200f) TremorTela.Somar(3f * (1f - dist / 1200f));
                FxTema.Explosao(e.MP1 - new Vector2(0f, 20f), Vis(e), cor, 26f * g, Semente(e));
                Vfx.Choque(e.MP1, cor, 160f * g, 20);
            }
        }
        else if (t == 32) pr.friendly = false;
        Lighting.AddLight(e.MP1 - new Vector2(0f, 60f), cor.ToVector3() * (t >= 14 ? 1f : 0.4f));
    }

    static float AlturaColuna(ProjEfeito e) => (e.MEstado == 1 ? 300f : 620f) * G(Def(e));
    static float FatorColuna(ProjEfeito e)
    {
        int t = e.MT;
        if (t < 14) return 0f;
        float sobe = Math.Min(1f, (t - 14) / 4f);
        float some = t > 30 ? Math.Max(0f, 1f - (t - 30) / 14f) : 1f;
        return sobe * some;
    }

    static void AIErupcao(ProjEfeito e, Projectile pr)
    {
        int t = e.MT;
        float g = G(Def(e));
        Color cor = Cor(e);
        if (t % 4 == 0 && e.MPts.Count < PassosErupcao && e.MEstado == 0)
        {
            Vector2 ponto;
            if (e.MPts.Count == 0) ponto = e.MP1;
            else
            {
                Vector2 ant = e.MPts[e.MPts.Count - 1];
                float x = ant.X + e.MC * 54f * g;
                // parede alta na frente: a erupção para
                if (Collision.SolidCollision(new Vector2(x - 6f, ant.Y - 48f), 12, 30)) { e.MEstado = 1; return; }
                ponto = Estilo.Chao(new Vector2(x, ant.Y - 40f), 12);
                if (ponto.Y < ant.Y - 40f || ponto.Y == ant.Y - 40f) ponto = new Vector2(x, ant.Y);
            }
            e.MPts.Add(ponto);
            pr.Bottom = ponto;
            if (!Main.dedServ)
            {
                FxTema.Explosao(ponto - new Vector2(0f, 24f * g), Vis(e), cor, 12f * g, Semente(e) + e.MPts.Count);
                if (e.MPts.Count % 2 == 1) Som(e, ponto, 0.55f, 0.1f * e.MPts.Count);
                for (int i = 0; i < 6; i++)
                    Dust.NewDustPerfect(ponto + new Vector2(Main.rand.NextFloat(-26f, 26f) * g, -4f), DustID.Smoke,
                        new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-5f, -1f)), 80, default, 1.3f);
            }
        }
        if (e.MPts.Count >= PassosErupcao || e.MEstado == 1) { if (t > (e.MPts.Count + 1) * 4) pr.friendly = false; }
        if (e.MPts.Count > 0) Lighting.AddLight(e.MPts[e.MPts.Count - 1] - new Vector2(0f, 40f), cor.ToVector3() * 0.8f);
    }

    static void AICorrente(ProjEfeito e, Projectile pr)
    {
        // o desenho acompanha os inimigos atingidos enquanto some
        if (e.MVisto != null)
            for (int i = 0; i < e.MVisto.Count; i++)
            {
                NPC n = Main.npc[e.MVisto[i]];
                if (n.active && i + 1 < e.MPts.Count) e.MPts[i + 1] = n.Center;
            }
        if (e.MPts != null && e.MPts.Count > 0) e.MPts[0] = Dono(pr).Center;
        if (e.MT == 0)
        {
            Som(e, pr.Center, 0.8f, 0.2f);
            if (!Main.dedServ && e.MPts != null)
                for (int i = 1; i < e.MPts.Count; i++) Vfx.Estouro(e.MPts[i], Cor(e), 16f, 6, false);
        }
        if (e.MT > 5) pr.friendly = false;
        if (e.MPts != null && e.MPts.Count > 1) Lighting.AddLight(e.MPts[e.MPts.Count - 1], Cor(e).ToVector3());
    }

    static void AILaminas(ProjEfeito e, Projectile pr)
    {
        Player p = Dono(pr);
        float g = G(Def(e));
        int largar = 16 + e.MAlvo * 5;
        if (e.MEstado == 0)
        {
            float ang = MathHelper.TwoPi * e.MAlvo / e.MGiro + e.MT * 0.16f;
            pr.Center = p.Center + ang.ToRotationVector2() * 76f * g;
            pr.rotation = ang;
            pr.velocity = Vector2.Zero;
            if (e.MT >= largar && Meu(pr))
            {
                NPC alvo = Motor.MaisPerto(Main.MouseWorld, 300f, -1);
                Vector2 mira = !alvo.IsNull ? alvo.Center : Main.MouseWorld;
                pr.velocity = (mira - pr.Center).SafeNormalize(Vector2.UnitX) * 22f;
                pr.rotation = pr.velocity.ToRotation();
                e.MEstado = 1;
                pr.friendly = true;
                pr.netUpdate = true;
                Som(e, pr.Center, 0.5f, 0.3f + e.MAlvo * 0.1f);
            }
            if (!Meu(pr) && pr.velocity.LengthSquared() > 1f) { e.MEstado = 1; pr.friendly = true; }
        }
        else
        {
            pr.rotation = pr.velocity.ToRotation();
            if (e.MT > largar + 46) pr.alpha = Math.Min(255, pr.alpha + 25);
            if (pr.alpha >= 250) pr.Kill();
            if (!Main.dedServ && e.MT % 2 == 0) Vfx.Soltar(Vfx.PGlow, pr.Center, -pr.velocity * 0.05f, Cor(e), 34f * g, 10);
        }
        Lighting.AddLight(pr.Center, Cor(e).ToVector3() * 0.6f);
    }

    static void AIVortice(ProjEfeito e, Projectile pr)
    {
        float g = G(Def(e));
        pr.velocity *= 0.985f;
        pr.rotation += 0.22f;
        float raio = 280f * g;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (n.friendly || n.boss || n.dontTakeDamage || n.knockBackResist <= 0f) continue;
            float dist = Vector2.Distance(n.Center, pr.Center);
            if (dist < raio && dist > 12f)
                n.velocity = Vector2.Lerp(n.velocity, (pr.Center - n.Center).SafeNormalize(Vector2.Zero) * 5f, 0.12f * n.knockBackResist);
        }
        Color cor = Cor(e);
        Lighting.AddLight(pr.Center, cor.ToVector3() * 0.8f);
        if (!Main.dedServ && e.MT % 2 == 0)
        {
            Vector2 o = Main.rand.NextVector2CircularEdge(1f, 1f) * raio * Main.rand.NextFloat(0.5f, 1f);
            Vfx.Soltar(Vfx.PFaisca, pr.Center + o, -o * 0.05f + o.RotatedBy(MathHelper.PiOver2) * 0.04f, Claro(cor, 0.3f), 22f * g, 18, 0f, 0.97f);
        }
        if (e.MT % 30 == 0) Som(e, pr.Center, 0.4f, -0.3f);
    }

    static float FatorMuralha(ProjEfeito e)
    {
        float sobe = Math.Min(1f, e.MT / 10f);
        int resta = e.Projectile.timeLeft;
        return sobe * (resta < 20 ? resta / 20f : 1f);
    }

    static Rectangle CaixaMuralha(ProjEfeito e)
    {
        Projectile pr = e.Projectile;
        float h = pr.height * FatorMuralha(e);
        return new Rectangle((int)(e.MP1.X - pr.width / 2f), (int)(e.MP1.Y - h), pr.width, (int)Math.Max(2f, h));
    }

    static void AIMuralha(ProjEfeito e, Projectile pr)
    {
        Color cor = Cor(e);
        if (e.MT == 0)
        {
            Som(e, e.MP1, 0.8f, -0.3f);
            if (!Main.dedServ)
                for (int i = 0; i < 16; i++)
                    Dust.NewDustPerfect(e.MP1 + new Vector2(Main.rand.NextFloat(-pr.width / 2f, pr.width / 2f), -4f), DustID.Smoke,
                        new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-4f, -1f)), 80, default, 1.5f);
        }
        Rectangle r = CaixaMuralha(e);
        // barra tiros inimigos e empurra quem encosta
        foreach (Projectile q in Main.ActiveProjectiles)
        {
            if (!q.hostile || q.damage <= 0 || q.width > 160 || !r.Intersects(q.Hitbox)) continue;
            if (!Main.dedServ) Vfx.Estouro(q.Center, cor, 14f, 5, false);
            q.Kill();
        }
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (n.friendly || n.boss || n.knockBackResist <= 0f || !r.Intersects(n.Hitbox)) continue;
            n.velocity.X = (n.Center.X < e.MP1.X ? -1f : 1f) * 4f * n.knockBackResist;
        }
        Lighting.AddLight(e.MP1 - new Vector2(0f, pr.height * 0.5f), cor.ToVector3() * 0.6f);
    }

    static void AIChuva(ProjEfeito e, Projectile pr)
    {
        float g = G(Def(e));
        Color cor = Cor(e);
        int t = e.MT;
        if (t < e.MGiro * 6 && t % 6 == 0)
        {
            float x = pr.Center.X + Main.rand.NextFloat(-120f, 120f) * g;
            e.MPts.Add(new Vector2(x - e.MP1.X * 34f, e.MB - 660f));
            if (t == 0) Som(e, pr.Center, 0.6f, -0.2f);
        }
        for (int i = e.MPts.Count - 1; i >= 0; i--)
        {
            Vector2 q = e.MPts[i] + e.MP1;
            if (q.Y >= e.MB - 10f || (q.Y > e.MB - 300f && Collision.SolidCollision(q - new Vector2(6f), 12, 12)))
            {
                if (!Main.dedServ)
                {
                    FxTema.Explosao(q, Vis(e), cor, 14f * g, Semente(e) + i);
                    float dist = Vector2.Distance(Main.LocalPlayer.Center, q);
                    if (dist < 900f) TremorTela.Somar(1.5f * (1f - dist / 900f));
                }
                if (i % 2 == 0) Som(e, q, 0.45f, 0.2f);
                e.MPts.RemoveAt(i);
                continue;
            }
            e.MPts[i] = q;
            Lighting.AddLight(q, cor.ToVector3() * 0.7f);
        }
        if (t > e.MGiro * 6 && e.MPts.Count == 0) pr.Kill();
    }

    static void AIMao(ProjEfeito e, Projectile pr)
    {
        int t = e.MT;
        float g = G(Def(e));
        NPC alvo = e.MAlvo >= 0 && e.MAlvo < Main.maxNPCs ? Main.npc[e.MAlvo] : default;
        bool preso = !alvo.IsNull && alvo.active && !alvo.friendly && alvo.life > 0;
        // a mão sobe do chão até o alvo e o segura; no fim fecha e esmaga
        Vector2 quer = preso ? alvo.Center : e.MP1 - new Vector2(0f, 46f * g);
        if (t < 10) pr.Center = Vector2.Lerp(e.MP1, quer, t / 10f);
        else pr.Center = Vector2.Lerp(pr.Center, quer, 0.3f);
        if (preso && t >= 6 && t < 46 && !alvo.boss && alvo.knockBackResist > 0f) alvo.velocity *= 0.15f;
        if (t == 6) { pr.friendly = true; Som(e, pr.Center, 0.6f, -0.3f); }
        if (t == 12) pr.friendly = false;
        if (t == 44) { pr.damage = (int)(e.MB * 3.2f); pr.friendly = true; }
        if (t == 46)
        {
            Som(e, pr.Center, 1f, -0.5f);
            if (!Main.dedServ)
            {
                FxTema.Explosao(pr.Center, Vis(e), Cor(e), 22f * g, Semente(e));
                float dist = Vector2.Distance(Main.LocalPlayer.Center, pr.Center);
                if (dist < 1000f) TremorTela.Somar(4f * (1f - dist / 1000f));
            }
        }
        if (t == 52) pr.friendly = false;
        Lighting.AddLight(pr.Center, Cor(e).ToVector3() * 0.6f);
    }

    static void AIArmadilha(ProjEfeito e, Projectile pr)
    {
        float g = G(Def(e));
        Color cor = Cor(e);
        if (e.MEstado == 0)
        {
            Lighting.AddLight(e.MP1 - new Vector2(0f, 10f), cor.ToVector3() * 0.35f);
            if (e.MT < 12) return;   // arma depois de um instante
            foreach (NPC n in Main.ActiveNPCs)
            {
                if (!n.CanBeChasedBy() || Vector2.Distance(n.Center, e.MP1 - new Vector2(0f, 20f)) > 100f * g + n.width * 0.5f) continue;
                e.MEstado = 1;
                e.MC = e.MT;
                Vector2 c = e.MP1 - new Vector2(0f, 30f);
                pr.Resize((int)(320 * g), (int)(320 * g));
                pr.Center = c;
                pr.friendly = true;
                pr.timeLeft = 14;
                Som(e, c, 1f, -0.4f);
                if (!Main.dedServ)
                {
                    FxTema.Explosao(c, Vis(e), cor, 30f * g, Semente(e));
                    Vfx.Choque(c, cor, 220f * g, 22, 2);
                    float dist = Vector2.Distance(Main.LocalPlayer.Center, c);
                    if (dist < 1200f) TremorTela.Somar(5f * (1f - dist / 1200f));
                }
                break;
            }
        }
        else if (e.MT - e.MC > 6) pr.friendly = false;
    }

    // ---------------------------------------------------------------- colisão
    public static bool? Colide(ProjEfeito e, Rectangle alvo)
    {
        Projectile pr = e.Projectile;
        float g = G(Def(e));
        Vector2 c = new(alvo.Center.X, alvo.Center.Y);
        float meio = Math.Max(alvo.Width, alvo.Height) * 0.5f;
        switch ((int)pr.ai[0])
        {
            case Feixe:
            {
                Vector2 dir = e.MA.ToRotationVector2();
                return Segmento(pr.Center, pr.Center + dir * e.MB, 26f * g, alvo);
            }
            case Sopro:
            {
                Vector2 d = c - pr.Center;
                float dist = d.Length();
                if (dist > e.MB + meio || dist < 1f) return dist < meio + 20f;
                float abre = 0.38f + (float)Math.Atan2(meio, dist);
                return Math.Abs(MathHelper.WrapAngle(d.ToRotation() - e.MA)) < abre;
            }
            case Coluna:
            {
                float f = FatorColuna(e);
                if (f < 0.4f) return false;
                float h = AlturaColuna(e) * f, w = 64f * g;
                var r = new Rectangle((int)(e.MP1.X - w / 2f), (int)(e.MP1.Y - h), (int)w, (int)h);
                return r.Intersects(alvo);
            }
            case Corrente:
            {
                if (e.MVisto == null || e.MPts == null) return false;
                if (e.MVisto.Count == 0) return e.MPts.Count > 1 && Segmento(e.MPts[0], e.MPts[1], 20f, alvo);
                foreach (int i in e.MVisto)
                    if (Main.npc[i].active && Main.npc[i].Hitbox.Intersects(alvo)) return true;
                return false;
            }
            case Vortice:
                return Vector2.Distance(c, pr.Center) < 60f * g + meio;
            case Muralha:
                return CaixaMuralha(e).Intersects(alvo);
            case Chuva:
                if (e.MPts == null) return false;
                foreach (Vector2 q in e.MPts)
                    if (Vector2.Distance(q, c) < 28f * g + meio) return true;
                return false;
            case Mao:
                return Vector2.Distance(c, pr.Center) < 56f * g + meio;
            case Armadilha:
                return e.MEstado == 1 && Vector2.Distance(c, pr.Center) < 160f * g + meio;
        }
        return null;
    }

    static bool Segmento(Vector2 a, Vector2 b, float largura, Rectangle alvo)
    {
        Rectangle r = alvo;
        r.Inflate((int)(largura / 2f), (int)(largura / 2f));
        int passos = Math.Max(4, (int)(Vector2.Distance(a, b) / 24f));
        for (int i = 0; i <= passos; i++)
        {
            Vector2 q = Vector2.Lerp(a, b, i / (float)passos);
            if (r.Contains((int)q.X, (int)q.Y)) return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- acertos
    public static void Acertou(ProjEfeito e, NPC alvo, int dano)
    {
        Projectile pr = e.Projectile;
        DefItem d = Def(e);
        Color cor = Cor(e);
        int modo = (int)pr.ai[0];
        if (d != null)
        {
            int conj = Conj(d);
            int mal = conj == 7 ? BuffID.Electrified : conj == 10 ? BuffID.Wet : d.Tema.Debuff;
            if (modo == Sopro || modo == Vortice || Main.rand.NextBool(3)) alvo.AddBuff(mal, modo == Sopro ? 150 : 120);
        }
        if (modo == Erupcao && !alvo.boss && alvo.knockBackResist > 0f) alvo.velocity.Y = Math.Min(alvo.velocity.Y, -7f * alvo.knockBackResist);
        if (!Main.dedServ && modo != Sopro && modo != Feixe) Vfx.Estouro(alvo.Center, cor, 14f, 5, false);
    }

    // ---------------------------------------------------------------- desenho
    public static void Desenhar(ProjEfeito e, Color luz)
    {
        Projectile pr = e.Projectile;
        switch ((int)pr.ai[0])
        {
            case Feixe: DesenharFeixe(e, pr); break;
            case Sopro: DesenharSopro(e, pr); break;
            case Coluna: DesenharColuna(e, pr); break;
            case Erupcao: DesenharErupcao(e, pr); break;
            case Corrente: DesenharCorrente(e, pr); break;
            case Laminas: DesenharLamina(e, pr); break;
            case Vortice: DesenharVortice(e, pr); break;
            case Muralha: DesenharMuralha(e, pr, luz); break;
            case Chuva: DesenharChuva(e, pr); break;
            case Mao: DesenharMao(e, pr, luz); break;
            case Armadilha: DesenharArmadilha(e, pr); break;
        }
    }

    static void Linha(Vector2 a, Vector2 b, Color c, float larg) => ArteChefe.Linha(a, b, c, larg);

    // losango comprido de a (base) até b (ponta), feito de linhas que fecham na ponta
    static void Losango(Vector2 a, Vector2 b, float larg, Color cor, Color miolo)
    {
        Vector2 d = b - a;
        Vector2 n = new Vector2(-d.Y, d.X).SafeNormalize(Vector2.UnitY);
        Vector2 ombro = a + d * 0.28f;
        for (int k = -3; k <= 3; k++)
        {
            float f = k / 3f;
            Vector2 lado = ombro + n * larg * 0.5f * f;
            Linha(a, lado, cor, larg * 0.32f);
            Linha(lado, b, cor, larg * 0.32f * (1f - Math.Abs(f) * 0.5f));
        }
        Linha(a, b, miolo, Math.Max(2f, larg * 0.16f));
    }

    static void DesenharFeixe(ProjEfeito e, Projectile pr)
    {
        DefItem d = Def(e);
        float g = G(d);
        Color cor = Cor(e), claro = Claro(cor);
        Vector2 dir = e.MA.ToRotationVector2();
        Vector2 a = pr.Center, b = pr.Center + dir * e.MB;
        float abre = Math.Min(1f, e.MT / 5f) * Math.Min(1f, pr.timeLeft / 6f);
        float pulso = 1f + 0.12f * (float)Math.Sin(e.MT * 0.6f);
        float w = 30f * g * abre * pulso;
        int conj = Conj(e);
        if (conj == 7)
        {
            // feixe elétrico: dois relâmpagos que se trocam a cada poucos tiques
            int s = pr.whoAmI * 13 + e.MT / 3;
            Vfx.Relampago(a, b, cor, w * 1.2f, s, 14, 0.55f);
            Vfx.Relampago(a, b, Color.White, w * 0.35f, s, 14, 0.9f);
            Vfx.Relampago(a, b, claro, w * 0.5f, s + 5, 14, 0.4f);
        }
        else
        {
            Vfx.Feixe(a, b, cor, w * 2.2f, 0.35f);
            Vfx.Feixe(a, b, cor, w * 1.2f, 0.8f);
            Vfx.Feixe(a, b, claro, w * 0.55f, 0.95f);
            Vfx.Feixe(a, b, Color.White, w * 0.22f, 1f);
            if (conj == 10 || conj == 8)
            {
                // água: ondinhas correndo pelo jato
                Vector2 n = new(-dir.Y, dir.X);
                for (float k = (e.MT * 9f) % 40f; k < e.MB; k += 40f)
                    Linha(a + dir * k + n * w * 0.5f, a + dir * (k + 16f) - n * w * 0.5f, Vfx.Soma(Color.White, 0.35f * abre), 2f);
            }
            if (conj == 4 || conj == 0)
            {
                // prisma / cósmico: listras de cores girando no miolo
                for (int i = 0; i < 3; i++)
                {
                    Color arco = Main.hslToRgb((e.MT * 0.01f + i / 3f) % 1f, 0.9f, 0.65f);
                    Vector2 n = new Vector2(-dir.Y, dir.X) * (float)Math.Sin(e.MT * 0.2f + i * 2.1f) * w * 0.35f;
                    Vfx.Feixe(a + n, b + n, arco, w * 0.18f, 0.6f * abre);
                }
            }
        }
        Vfx.Glow(a, cor, 34f * g * abre, 0.9f);
        Vfx.Glow(b, cor, 52f * g * abre * pulso, 0.9f);
        Vfx.Glow(b, Color.White, 20f * g * abre, 0.9f);
        Vfx.Estrela(b, claro, 46f * g * abre, e.MT * 0.15f, 0.8f);
    }

    static void DesenharSopro(ProjEfeito e, Projectile pr)
    {
        float g = G(Def(e));
        Color cor = Cor(e);
        float abre = Math.Min(1f, e.MT / 6f) * Math.Min(1f, pr.timeLeft / 8f);
        float larg = (float)Math.Tan(0.38f) * 2f * e.MB;
        Vfx.Cone(pr.Center, e.MA, cor, e.MB, larg, 0.45f * abre);
        Vfx.Cone(pr.Center, e.MA, Claro(cor, 0.4f), e.MB * 0.65f, larg * 0.6f, 0.4f * abre);
        Vfx.Glow(pr.Center, Claro(cor), 26f * g * abre, 0.8f);
    }

    static void DesenharColuna(ProjEfeito e, Projectile pr)
    {
        DefItem d = Def(e);
        float g = G(d);
        Color cor = Cor(e), claro = Claro(cor);
        Vector2 b = e.MP1;
        int t = e.MT;
        float h = AlturaColuna(e), w = 64f * g;
        int conj = Conj(e);
        if (t < 14)
        {
            // aviso: marca no chão e duas linhas finas
            float pisca = 0.5f + 0.5f * (float)Math.Sin(t * 0.9f);
            Vfx.Tex(Vfx.BrilhoT, b, cor, w * 2.2f, 26f, 0f, 0.6f * pisca);
            for (int s = -1; s <= 1; s += 2)
                Linha(b + new Vector2(s * w * 0.5f, 0f), b + new Vector2(s * w * 0.5f, -h), Vfx.Soma(cor, 0.3f * pisca), 2f);
            return;
        }
        float f = FatorColuna(e);
        if (f <= 0.01f) return;
        float alt = h * (e.MEstado == 1 ? f : 1f);
        Vector2 topo = b - new Vector2(0f, alt);
        if (e.MEstado == 1 && conj != 10)
        {
            // espinhos que sobem do chão (gelo, cristal, pedra)
            int n = 5;
            for (int i = 0; i < n; i++)
            {
                float u = (i - (n - 1) / 2f) / ((n - 1) / 2f);
                float hi = alt * (1f - Math.Abs(u) * 0.45f);
                Vector2 pe = b + new Vector2(u * w * 0.55f, 6f);
                Vector2 ponta = pe + new Vector2(u * w * 0.25f, -hi);
                Color ce = conj == 9 ? new Color(150, 120, 90) : cor;
                Losango(pe, ponta, w * 0.42f, conj == 9 ? ce * f : Vfx.Soma(ce, 0.75f * f), Vfx.Soma(Color.White, 0.6f * f));
            }
            Vfx.Glow(b - new Vector2(0f, 20f), cor, w * 1.2f, 0.6f * f);
            return;
        }
        if (conj == 7)
        {
            int s = pr.whoAmI * 7 + t / 2;
            Vfx.Relampago(topo, b, cor, w * 0.9f * f, s, 12, 0.6f);
            Vfx.Relampago(topo, b, Color.White, w * 0.3f * f, s, 12, 1f);
        }
        else
        {
            Vfx.Feixe(topo, b, cor, w * 1.6f * f, 0.35f);
            Vfx.Feixe(topo, b, cor, w * f, 0.8f);
            Vfx.Feixe(topo, b, claro, w * 0.5f * f, 0.95f);
            Vfx.Feixe(topo, b, Color.White, w * 0.2f * f, 1f);
        }
        Vfx.Glow(b, cor, w * 1.6f * f, 0.9f);
        Vfx.Glow(topo, cor, w * f, 0.6f);
        if (conj == 3 || conj == 4)
            Vfx.Estrela(b - new Vector2(0f, 30f), claro, w * 1.4f * f, t * 0.1f, 0.8f);
    }

    static void DesenharErupcao(ProjEfeito e, Projectile pr)
    {
        if (e.MPts == null) return;
        float g = G(Def(e));
        Color cor = Cor(e), claro = Claro(cor);
        int conj = Conj(e);
        bool pedra = conj is 9 or 11 or 4 or 6 or 12 or 13;
        for (int i = 0; i < e.MPts.Count; i++)
        {
            int idade = e.MT - i * 4;
            if (idade < 0 || idade > 24) continue;
            float k = idade < 5 ? idade / 5f : Math.Max(0f, 1f - (idade - 5) / 19f);
            Vector2 pe = e.MPts[i];
            float h = 96f * g * k;
            if (pedra)
            {
                Color ce = conj == 9 ? new Color(150, 118, 86) : conj == 13 ? new Color(110, 170, 70) : conj == 12 ? new Color(200, 40, 60) : cor;
                bool solido = conj is 9 or 13;
                for (int s = -1; s <= 1; s++)
                {
                    float hh = h * (s == 0 ? 1f : 0.62f);
                    Vector2 base_ = pe + new Vector2(s * 20f * g, 4f);
                    Vector2 ponta = base_ + new Vector2(s * 12f * g, -hh);
                    Losango(base_, ponta, 26f * g, solido ? ce * k : Vfx.Soma(ce, 0.8f * k), Vfx.Soma(Color.White, 0.4f * k));
                }
            }
            else
            {
                // labareda / gêiser / luz: um jorro de brilho que sobe
                Vector2 topo = pe - new Vector2(0f, h * 1.3f);
                Vfx.Feixe(pe, topo, cor, 46f * g * k, 0.55f);
                Vfx.Feixe(pe, topo, claro, 20f * g * k, 0.9f);
                Vfx.Glow(topo, cor, 30f * g * k, 0.7f);
            }
            Vfx.Glow(pe - new Vector2(0f, 8f), cor, 46f * g * k, 0.6f);
        }
    }

    static void DesenharCorrente(ProjEfeito e, Projectile pr)
    {
        if (e.MPts == null || e.MPts.Count < 2) return;
        float k = Math.Min(1f, pr.timeLeft / 12f);
        Color cor = Cor(e), claro = Claro(cor);
        int conj = Conj(e);
        for (int i = 0; i + 1 < e.MPts.Count; i++)
        {
            Vector2 a = e.MPts[i], b = e.MPts[i + 1];
            if (conj == 11)
            {
                // correntes de metal: elos alternados
                Vector2 d = b - a;
                float l = d.Length();
                Vector2 u = d / Math.Max(1f, l);
                Vector2 n = new(-u.Y, u.X);
                for (float s = 0f; s < l; s += 14f)
                {
                    Vector2 m = a + u * s;
                    bool deitado = ((int)(s / 14f)) % 2 == 0;
                    if (deitado) Linha(m, m + u * 12f, new Color(200, 205, 215) * k, 5f);
                    else Linha(m + u * 6f - n * 4f, m + u * 6f + n * 4f, new Color(150, 155, 170) * k, 4f);
                }
                Vfx.Feixe(a, b, cor, 18f, 0.35f * k);
            }
            else
            {
                int s = pr.whoAmI * 17 + i * 5 + e.MT / 2;
                Vfx.Relampago(a, b, cor, 22f, s, 10, 0.6f * k);
                Vfx.Relampago(a, b, Color.White, 6f, s, 10, 0.9f * k);
                Vfx.Relampago(a, b, claro, 10f, s + 3, 10, 0.35f * k);
            }
            Vfx.Glow(b, cor, 34f, 0.8f * k);
        }
    }

    static void DesenharLamina(ProjEfeito e, Projectile pr)
    {
        float g = G(Def(e));
        Color cor = Cor(e), claro = Claro(cor);
        float a = 1f - pr.alpha / 255f;
        int conj = Conj(e);
        Vector2 dir = pr.rotation.ToRotationVector2();
        float comp = 64f * g;
        Vector2 cabo = pr.Center - dir * comp * 0.5f, ponta = pr.Center + dir * comp * 0.5f;
        if (e.MEstado == 1)
            for (int k = 1; k <= 3; k++)   // rastro
                Vfx.Feixe(cabo - pr.velocity * k * 0.7f, cabo, cor, 20f * g / k, 0.35f * a);
        Vfx.Glow(pr.Center, cor, 40f * g, 0.45f * a);
        if (conj == 11 || conj == 3)
        {
            // espada (metal ou luz): lâmina, guarda e cabo
            Vector2 n = new(-dir.Y, dir.X);
            Vector2 guarda = cabo + dir * comp * 0.22f;
            Color lam = conj == 11 ? Color.Lerp(new Color(210, 215, 225), cor, 0.25f) * a : Vfx.Soma(claro, 0.9f * a);
            Losango(guarda, ponta, 14f * g, lam, Vfx.Soma(Color.White, 0.7f * a));
            Linha(guarda - n * 12f * g, guarda + n * 12f * g, Vfx.Soma(cor, 0.9f * a), 5f * g);
            Linha(cabo, guarda, (conj == 11 ? new Color(120, 90, 70) : claro) * a, 5f * g);
        }
        else Losango(cabo, ponta, 22f * g, Vfx.Soma(cor, 0.85f * a), Vfx.Soma(Color.White, 0.8f * a));
    }

    static void DesenharVortice(ProjEfeito e, Projectile pr)
    {
        float g = G(Def(e));
        Color cor = Cor(e), claro = Claro(cor);
        float abre = Math.Min(1f, e.MT / 10f) * Math.Min(1f, pr.timeLeft / 15f);
        float r = 80f * g * abre;
        int conj = Conj(e);
        bool escuro = conj is 0 or 2 or 8;
        for (int braco = 0; braco < 3; braco++)
        {
            Vector2 ant = pr.Center;
            for (int i = 1; i <= 14; i++)
            {
                float u = i / 14f;
                float ang = pr.rotation + braco * MathHelper.TwoPi / 3f + u * 3.2f;
                Vector2 p = pr.Center + ang.ToRotationVector2() * r * u;
                Linha(ant, p, Vfx.Soma(Color.Lerp(claro, cor, u), (1f - u) * 0.9f * abre), (1f - u * 0.6f) * 8f * g);
                ant = p;
            }
        }
        Vfx.Anel(pr.Center, cor, r * 1.1f, 0.35f * abre);
        if (escuro)
        {
            // buraco: miolo escuro com borda brilhante
            Main.spriteBatch.Draw(Vfx.BrilhoT, pr.Center - Main.screenPosition, null, Color.Black * (0.8f * abre), 0f, Vfx.BrilhoT.Size() / 2f,
                r * 0.9f / Vfx.BrilhoT.Width, SpriteEffects.None, 0f);
            Vfx.Anel(pr.Center, claro, r * 0.32f, 0.9f * abre);
        }
        else Vfx.Glow(pr.Center, claro, r * 0.45f, 0.8f * abre);
    }

    static void DesenharMuralha(ProjEfeito e, Projectile pr, Color luz)
    {
        float g = G(Def(e));
        Color cor = Cor(e), claro = Claro(cor);
        Rectangle r = CaixaMuralha(e);
        float f = FatorMuralha(e);
        if (r.Height < 4) return;
        int conj = Conj(e);
        bool solida = conj is 9 or 13;
        float x0 = r.Left, x1 = r.Right, y1 = r.Bottom;
        int blocos = Math.Max(1, (int)(r.Height / (22f * g)));
        float bh = r.Height / (float)blocos;
        for (int i = 0; i < blocos; i++)
        {
            float y = y1 - (i + 1) * bh;
            float des = i % 2 == 0 ? 0f : (x1 - x0) * 0.25f;
            if (solida)
            {
                // pedra (ou madeira com espinhos): blocos opacos com a luz do lugar
                Color pedra = conj == 9 ? new Color(140, 112, 84) : new Color(96, 140, 66);
                Color c = ArteChefe.Mult(pedra, Color.Lerp(luz, Color.White, 0.35f));
                Linha(new Vector2(x0, y + bh * 0.5f), new Vector2(x1, y + bh * 0.5f), c, bh - 2f);
                Linha(new Vector2(x0 + des, y), new Vector2(x0 + des, y + bh), c * 0.6f, 2f);
                Linha(new Vector2(x0, y), new Vector2(x1, y), Color.Black * 0.3f, 2f);
                if (conj == 13 && i % 2 == 1)
                    Linha(new Vector2(x1, y + bh * 0.5f), new Vector2(x1 + 10f * g, y + bh * 0.3f), new Color(160, 210, 110) * 0.9f, 3f);
            }
            else
            {
                // energia, gelo ou cristal: placas translúcidas com borda clara
                Linha(new Vector2(x0, y + bh * 0.5f), new Vector2(x1, y + bh * 0.5f), Vfx.Soma(cor, 0.35f * f), bh - 2f);
                Linha(new Vector2(x0, y), new Vector2(x1, y), Vfx.Soma(claro, 0.6f * f), 2f);
                Linha(new Vector2(x0 + des, y), new Vector2(x0 + des, y + bh), Vfx.Soma(claro, 0.4f * f), 2f);
            }
        }
        if (!solida)
        {
            Linha(new Vector2(x0, y1), new Vector2(x0, r.Top), Vfx.Soma(claro, 0.8f * f), 3f);
            Linha(new Vector2(x1, y1), new Vector2(x1, r.Top), Vfx.Soma(claro, 0.8f * f), 3f);
            float brilhoY = r.Top + (e.MT * 6f % Math.Max(1, r.Height));
            Linha(new Vector2(x0, brilhoY), new Vector2(x1, brilhoY - 10f), Vfx.Soma(Color.White, 0.45f * f), 3f);
            Vfx.Glow(new Vector2((x0 + x1) / 2f, r.Top), cor, 40f * g, 0.5f * f);
        }
        else Linha(new Vector2(x0, r.Top), new Vector2(x1, r.Top), Color.Black * 0.35f, 3f);
    }

    static void DesenharChuva(ProjEfeito e, Projectile pr)
    {
        if (e.MPts == null) return;
        DefItem d = Def(e);
        float g = G(d);
        Color cor = Cor(e);
        int conj = Conj(e);
        int semente = Semente(e);
        float rot = e.MP1.ToRotation();
        // as magias com volume do item caindo do céu
        for (int i = 0; i < e.MPts.Count; i++)
        {
            Vector2 q = e.MPts[i];
            Texture2D t = Magia.Textura(conj, semente, e.MT + i * 5, out Rectangle quadro, out float frente);
            float esc = 64f * g / Math.Max(quadro.Width, quadro.Height);
            Vfx.Feixe(q - e.MP1 * 4f, q, cor, 26f * g, 0.35f);
            Vfx.Glow(q, cor, 44f * g, 0.5f);
            Main.spriteBatch.Draw(t, q - Main.screenPosition, quadro, Color.White, rot - frente, quadro.Size() / 2f, esc, SpriteEffects.None, 0f);
        }
        // a marca no chão onde a chuva cai
        if (e.MT < e.MGiro * 6 + 20)
            Vfx.Tex(Vfx.BrilhoT, new Vector2(pr.Center.X, e.MB), cor, 260f * g, 24f, 0f, 0.35f);
    }

    static void DesenharMao(ProjEfeito e, Projectile pr, Color luz)
    {
        float g = G(Def(e));
        Color cor = Cor(e), claro = Claro(cor);
        int t = e.MT;
        int conj = Conj(e);
        float some = pr.timeLeft < 14 ? pr.timeLeft / 14f : 1f;
        float fecha = t < 10 ? 0f : Math.Min(1f, (t - 10) / 34f);
        if (t >= 44) fecha = 1f;
        Vector2 c = pr.Center;
        float tam = 52f * g;
        bool vinha = conj == 13 || conj == 1;
        bool pedra = conj == 9;
        Color mao = pedra ? ArteChefe.Mult(new Color(150, 120, 92), Color.Lerp(luz, Color.White, 0.4f)) * some
            : vinha ? new Color(90, 160, 60) * some : Vfx.Soma(cor, 0.85f * some);
        Color fio = pedra ? Color.Black * (0.3f * some) : Vfx.Soma(claro, 0.9f * some);
        // braço até o chão
        Vector2 pulso = c + new Vector2(0f, tam * 0.9f);
        if (vinha)
        {
            for (int k = 0; k < 3; k++)
            {
                Vector2 ant = e.MP1 + new Vector2((k - 1) * 14f * g, 0f);
                for (int i = 1; i <= 8; i++)
                {
                    float u = i / 8f;
                    Vector2 p = Vector2.Lerp(e.MP1, pulso, u) + new Vector2((float)Math.Sin(u * 6f + k * 2f + t * 0.15f) * 16f * g, 0f);
                    Linha(ant, p, mao, (7f - u * 3f) * g);
                    ant = p;
                }
            }
        }
        else Linha(e.MP1, pulso, mao, tam * 0.5f);
        // palma e dedos: abertos no começo, fecham sobre o alvo
        Vfx.Glow(c, cor, tam * 1.3f, 0.35f * some);
        if (!pedra && !vinha) Vfx.Glow(c, claro, tam * 0.7f, 0.5f * some);
        Linha(c + new Vector2(-tam * 0.45f, tam * 0.2f), c + new Vector2(tam * 0.45f, tam * 0.2f), mao, tam * 0.7f);
        for (int i = 0; i < 5; i++)
        {
            bool polegar = i == 4;
            float baseX = polegar ? tam * 0.55f : -tam * 0.42f + i * tam * 0.28f;
            Vector2 raiz = c + new Vector2(baseX, polegar ? 0f : -tam * 0.1f);
            float abre = polegar ? -0.6f : -MathHelper.PiOver2 + (i - 1.5f) * 0.22f;
            float fechado = polegar ? -2.4f : MathHelper.PiOver2 * 0.15f + (i - 1.5f) * 0.1f;
            float ang = MathHelper.Lerp(abre, fechado, fecha);
            float l1 = tam * (polegar ? 0.45f : 0.62f);
            Vector2 meio = raiz + ang.ToRotationVector2() * l1;
            Vector2 ponta = meio + (ang + 0.9f * fecha).ToRotationVector2() * l1 * 0.8f;
            Linha(raiz, meio, mao, tam * 0.2f);
            Linha(meio, ponta, mao, tam * 0.17f);
            if (!pedra) Linha(meio, ponta, fio, 2f);
            if (vinha) Linha(ponta, ponta + new Vector2(6f, -4f) * g, new Color(170, 220, 120) * some, 3f);
        }
        if (t >= 44 && t < 52) Vfx.Glow(c, Color.White, tam * 1.6f * (1f - (t - 44) / 8f), 0.9f);
    }

    static void DesenharArmadilha(ProjEfeito e, Projectile pr)
    {
        float g = G(Def(e));
        Color cor = Cor(e), claro = Claro(cor);
        Vector2 b = e.MP1 - new Vector2(0f, 4f);
        if (e.MEstado == 1)
        {
            float k = 1f - (e.MT - e.MC) / 14f;
            Vfx.Anel(b - new Vector2(0f, 26f), cor, 160f * g * (1.2f - k * 0.5f), 0.8f * k);
            return;
        }
        float arma = Math.Min(1f, e.MT / 12f);
        float pulso = 0.6f + 0.4f * (float)Math.Sin(e.MT * 0.12f);
        float r = 54f * g;
        // círculo achatado no chão (perspectiva) com um hexagrama girando
        Vfx.Tex(Vfx.AnelFinoT, b, cor, r * 2.2f, r * 0.7f, 0f, 0.8f * arma * pulso);
        Vfx.Tex(Vfx.BrilhoT, b, cor, r * 2.4f, r * 0.6f, 0f, 0.25f * arma);
        for (int tri = 0; tri < 2; tri++)
            for (int i = 0; i < 3; i++)
            {
                float a0 = e.MT * 0.03f + tri * MathHelper.Pi / 3f + i * MathHelper.TwoPi / 3f;
                float a1 = a0 + MathHelper.TwoPi / 3f;
                Vector2 p0 = b + new Vector2((float)Math.Cos(a0) * r * 0.95f, (float)Math.Sin(a0) * r * 0.3f);
                Vector2 p1 = b + new Vector2((float)Math.Cos(a1) * r * 0.95f, (float)Math.Sin(a1) * r * 0.3f);
                Linha(p0, p1, Vfx.Soma(claro, 0.7f * arma * pulso), 2.5f);
            }
        Vfx.Glow(b - new Vector2(0f, 6f), claro, 16f * g, 0.6f * arma * pulso);
    }
}
