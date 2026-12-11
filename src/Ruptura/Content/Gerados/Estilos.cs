using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Players;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Gerados;

// 0.7.0: o jeito de usar cada família de arma do catálogo. Golpes de espada com combo e finalizador, estocadas,
// sigilos que carregam feitiços, runas que orbitam, orbes, espectros, facas que ficam presas e explodem...
// Tudo roda como modos do ProjEfeito (300 em diante): nenhum tipo novo de projétil.
public enum Elemento { Fogo, Gelo, Raio, Vazio, Cristal, Veneno, Agua, Terra, Metal, Luz }

public static class Estilo
{
    public static int TipoEfeito => ModContent.ProjectileType<ProjEfeito>();

    static readonly Elemento[] elementos =
    {
        Elemento.Metal, Elemento.Cristal, Elemento.Gelo, Elemento.Veneno, Elemento.Cristal, Elemento.Agua, Elemento.Fogo, Elemento.Terra,
        Elemento.Luz, Elemento.Luz, Elemento.Fogo, Elemento.Agua, Elemento.Agua, Elemento.Gelo, Elemento.Vazio, Elemento.Fogo,
        Elemento.Fogo, Elemento.Raio, Elemento.Fogo, Elemento.Cristal, Elemento.Vazio, Elemento.Veneno, Elemento.Raio, Elemento.Fogo,
        Elemento.Terra, Elemento.Terra, Elemento.Veneno, Elemento.Cristal, Elemento.Agua, Elemento.Metal, Elemento.Vazio, Elemento.Vazio,
        Elemento.Luz, Elemento.Luz,
    };

    public static Elemento ElementoDe(Origem o) => elementos[Math.Clamp((int)o, 0, elementos.Length - 1)];

    // famílias que viram golpe desenhado (o item não fere sozinho: quem fere é o golpe)
    public static bool EhGolpe(Familia f) => f is Familia.Espada or Familia.EspadaPesada or Familia.Machado or Familia.Martelo or Familia.Foice;
    public static bool EhEstocada(Familia f) => f is Familia.Lanca or Familia.Escudo;

    // dano de um poder de acessório/armadura (os acessórios não têm dano próprio)
    public static int DanoPoder(DefItem d, float mult = 1f) =>
        (int)((10 + d.Estagio * 7) * (1f + 0.25f * d.Nivel) * ItemGerado.MultPosLua(d.Estagio) * mult);

    public static int Novo(Player p, int modo, Vector2 pos, Vector2 vel, int dano, int item, float extra, DamageClass classe, bool principal = false, float recuo = 3f)
    {
        if (p.whoAmI != Main.myPlayer) return -1;
        int i = Projectile.NewProjectile(p.GetSource_FromThis(), pos, vel, TipoEfeito, Math.Max(1, dano), recuo, p.whoAmI, modo, item, extra);
        if (i < 0 || i >= Main.maxProjectiles) return -1;
        Projectile pr = Main.projectile[i];
        pr.DamageType = classe;
        GeradosProjetil g = pr.GetGlobalProjectile<GeradosProjetil>();
        g.DeEfeito = !principal;
        if (principal) g.Arma = Arte.Def(item);
        return i;
    }

    // tiro com o sprite da origem (ProjDisparo), marcado como efeito
    public static int Tiro(Player p, DefItem d, Vector2 pos, Vector2 vel, int dano, int bandeiras, int sprite = -1)
    {
        if (p.whoAmI != Main.myPlayer) return -1;
        int s = sprite >= 0 ? sprite : d.Tema.Projetil(Arte.Hash(d.Id) + 7);
        int i = Projectile.NewProjectile(p.GetSource_FromThis(), pos, vel, ModContent.ProjectileType<ProjDisparo>(), Math.Max(1, dano), 2f, p.whoAmI,
            s, bandeiras | ProjDisparo.Efeito | ProjDisparo.DaOrigem(d.Origem), 0);
        if (i >= 0 && i < Main.maxProjectiles) Main.projectile[i].DamageType = ItemGerado.Classe(d.Grupo, d.Familia);
        return i;
    }

    public static int Contar(Player p, int modo, int item = -1)
    {
        int n = 0, tipo = TipoEfeito;
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == p.whoAmI && q.type == tipo && (int)q.ai[0] == modo && (item < 0 || (int)q.ai[1] == item)) n++;
        return n;
    }

    public static Vector2 Chao(Vector2 de, int max = 30)
    {
        int x = (int)(de.X / 16f), y = (int)(de.Y / 16f);
        for (int i = 0; i < max && y < Main.maxTilesY - 10; i++, y++)
            if (y > 0 && WorldGen.SolidTile(x, y)) return new Vector2(de.X, y * 16f);
        return de;
    }

    // ------------------------------------------------------------------ feitiços (cajados mágicos, emblemas)
    public static void Feitico(Player p, DefItem d, int item, Vector2 pos, int dano, float forca)
    {
        if (p.whoAmI != Main.myPlayer) return;
        DamageClass c = ItemGerado.Classe(d.Grupo, d.Familia);
        int e = (int)ElementoDe(d.Origem);
        int principal = (int)(dano * (1.2f + 2.3f * forca));
        switch ((Elemento)e)
        {
            case Elemento.Fogo:
            {
                Vector2 de = pos + new Vector2(-p.direction * 220f, -560f);
                Novo(p, EstiloProj.Queda, de, (pos - de).SafeNormalize(Vector2.UnitY) * 15f, principal, item, 70f + 50f * forca, c);
                break;
            }
            case Elemento.Terra:
                for (int i = 0; i < 4; i++)
                {
                    Vector2 alvo = pos + new Vector2((i - 1.5f) * 46f, 0f);
                    Vector2 de = alvo + new Vector2(Main.rand.NextFloat(-80f, 80f), -520f - i * 40f);
                    Novo(p, EstiloProj.Queda, de, (alvo - de).SafeNormalize(Vector2.UnitY) * 13f, principal / 3, item, 50f + 20f * forca, c);
                }
                break;
            case Elemento.Raio:
                Novo(p, EstiloProj.Raio, pos, Vector2.Zero, principal, item, 0f, c);
                break;
            case Elemento.Luz:
                for (int i = -1; i <= 1; i++)
                    Novo(p, EstiloProj.Raio, pos + new Vector2(i * 70f * (0.6f + forca), 0f), Vector2.Zero, (int)(principal * (i == 0 ? 0.6f : 0.35f)), item, 0f, c);
                break;
            case Elemento.Agua:
                Novo(p, EstiloProj.Raio, Chao(pos), Vector2.Zero, principal, item, 1f, c);
                break;
            case Elemento.Gelo:
            {
                Vector2 chao = Chao(pos);
                int n = 3 + (int)(forca * 4f);
                for (int i = 0; i < n; i++)
                    Tiro(p, d, chao + new Vector2((i - (n - 1) / 2f) * 26f, 6f), new Vector2(0f, -11f - i % 2 * 2f), principal / 3, ProjDisparo.Atravessa);
                Vfx.Choque(chao, d.Tema.Cor, 120f, 22, 1);
                break;
            }
            case Elemento.Cristal:
            {
                int n = 6 + (int)(forca * 6f);
                for (int i = 0; i < n; i++)
                    Tiro(p, d, pos, (MathHelper.TwoPi * i / n).ToRotationVector2() * 9f, principal / 4, ProjDisparo.Atravessa);
                Vfx.Estouro(pos, d.Tema.Cor, 50f, 12);
                break;
            }
            case Elemento.Veneno:
                Novo(p, EstiloProj.Nuvem, pos, Vector2.Zero, Math.Max(1, principal / 5), item, 80f + 60f * forca, c);
                break;
            case Elemento.Vazio:
                Novo(p, EstiloProj.Nuvem, pos, Vector2.Zero, Math.Max(1, principal / 5), item, 70f + 40f * forca, c);
                if (p.whoAmI == Main.myPlayer)
                    Projectile.NewProjectile(p.GetSource_FromThis(), pos, Vector2.Zero, TipoEfeito, 0, 0f, p.whoAmI, (int)ModoEfeito.Fenda, (int)d.Origem, 0);
                break;
            case Elemento.Metal:
            {
                int n = 4 + (int)(forca * 4f);
                for (int i = 0; i < n; i++)
                    Novo(p, EstiloProj.Lamina, pos, (MathHelper.TwoPi * i / n).ToRotationVector2() * 10f, principal / 3, item, 0f, c);
                break;
            }
        }
        SonsItens.Tocar(d, pos, 0.9f, -0.25f);
    }

    // golpe vindo do céu (emblemas e chuva dos arcos)
    public static void DoCeu(Player p, DefItem d, int item, Vector2 alvo, int dano)
    {
        if (p.whoAmI != Main.myPlayer) return;
        DamageClass c = ItemGerado.Classe(d.Grupo, d.Familia);
        switch (ElementoDe(d.Origem))
        {
            case Elemento.Fogo: case Elemento.Terra:
            {
                Vector2 de = alvo + new Vector2(Main.rand.NextFloat(-120f, 120f), -540f);
                Novo(p, EstiloProj.Queda, de, (alvo - de).SafeNormalize(Vector2.UnitY) * 15f, dano, item, 56f, c);
                break;
            }
            case Elemento.Raio: case Elemento.Luz: case Elemento.Agua:
                Novo(p, EstiloProj.Raio, alvo, Vector2.Zero, dano, item, 0f, c);
                break;
            case Elemento.Veneno: case Elemento.Vazio:
                Novo(p, EstiloProj.Nuvem, alvo, Vector2.Zero, Math.Max(1, dano / 4), item, 60f, c);
                break;
            default:
                for (int i = 0; i < 3; i++)
                {
                    Vector2 de = alvo + new Vector2(Main.rand.NextFloat(-90f, 90f), -420f - i * 30f);
                    Tiro(p, d, de, (alvo - de).SafeNormalize(Vector2.UnitY) * 14f, dano / 2, ProjDisparo.Atravessa);
                }
                break;
        }
    }
}

// ------------------------------------------------------------------ sons dos itens
// 144 sons de arma gerados para as origens (6 por origem: melee, distancia, ladino, necro, paladino, bruxo) e alguns sons de classe.
public static class SonsItens
{
    static readonly string[] pastas =
    {
        "ferromandibula", "coro", "mae", "pantano", "geodo", "sonho", "lanterneira", "colosso", "cicatriz", "cavaleiro", "lanterneira",
        "masmorra", "sineiro", "mae", "fiandeiros", "hidra", "ferreiro", "cicatriz", "forja", "rainha", "tear", "pantano", "arauto",
        "eclipse", "colosso", "floresta", "hidra", "rainha", "masmorra", "engrenagem", "fiandeiros", "tear", "teceloa", "primeiro",
    };

    public static string Pasta(Origem o) => pastas[Math.Clamp((int)o, 0, pastas.Length - 1)];

    // qual dos 6 sons cada família usa, e um ajuste de tom para variar entre famílias que dividem o mesmo som
    public static string Categoria(DefItem d, out float tom)
    {
        tom = 0f;
        switch (d.Familia)
        {
            case Familia.Martelo: case Familia.EspadaPesada: case Familia.Escudo: return "paladino";
            case Familia.Espada: case Familia.Lanca: return "melee";
            case Familia.Machado: tom = -0.15f; return "melee";
            case Familia.Foice: tom = -0.2f; return "melee";
            case Familia.Mangual: tom = -0.25f; return "paladino";
            case Familia.Chicote: tom = 0.25f; return "melee";
            case Familia.Arco: case Familia.ArmaFogo: return "distancia";
            case Familia.CajadoOsso: case Familia.GrimorioOsso: return "necro";
            case Familia.TomoMaldito: case Familia.Totem: case Familia.Talisma: return "bruxo";
            case Familia.CajadoMagico: case Familia.TomoMagico: case Familia.Instrumento: tom = 0.3f; return "bruxo";
            case Familia.Orbe: tom = 0.15f; return "necro";
            case Familia.CajadoInvocacao: tom = -0.1f; return "necro";
            default: return "ladino";
        }
    }

    public static SoundStyle Estilo(DefItem d, float volume = 0.7f, float tom = 0f)
    {
        string cat = Categoria(d, out float t);
        return new SoundStyle($"Ruptura/Assets/Sons/Armas/{Pasta(d.Origem)}/{cat}")
        {
            Volume = volume, Pitch = Math.Clamp(t + tom, -1f, 1f), PitchVariance = 0.16f, MaxInstances = 4,
        };
    }

    public static void Tocar(DefItem d, Vector2 onde, float volume = 0.7f, float tom = 0f)
    {
        if (Main.dedServ || d == null) return;
        SoundEngine.PlaySound(Estilo(d, volume, tom), onde);
    }

    public static void Classe(string nome, Vector2 onde, float volume = 0.7f, float tom = 0f)
    {
        if (Main.dedServ) return;
        SoundEngine.PlaySound(new SoundStyle("Ruptura/Assets/Sons/Itens/" + nome) { Volume = volume, Pitch = tom, PitchVariance = 0.08f, MaxInstances = 2 }, onde);
    }
}

// ------------------------------------------------------------------ os modos
public static class EstiloProj
{
    public const int Golpe = 300, Estocada = 301, Lamina = 302, Rombo = 303, Presa = 304, Nuvem = 305, Sigilo = 306, Raio = 307,
        Runa = 308, Orbe = 309, Espectro = 310, Orbita = 311, Granada = 312, Queda = 313, Fissura = 314,
        Fantasma = 315;   // 0.7.3: o fantasma do chefe que os grimórios de Necromante chamam (Content/Cajados/FantasmaChefe.cs)

    const int HistLen = 10;

    static Player Dono(Projectile pr) => Main.player[pr.owner];
    static bool Meu(Projectile pr) => pr.owner == Main.myPlayer;

    static DefItem Def(ProjEfeito e)
    {
        if (e.ED == null) e.ED = Arte.Def((int)e.Projectile.ai[1]);
        return e.ED;
    }

    // 0.7.2: o tamanho dos efeitos deste projétil (5x; 8x nas armas de assinatura)
    public static float Mult(ProjEfeito e) => Regua.DoItem(Def(e));

    // escala usada no desenho: golpes, estocadas, ondas de corte e facas presas já desenham no tamanho certo
    public static float MultDesenho(ProjEfeito e) => (int)e.Projectile.ai[0] switch
    {
        Golpe or Estocada or Lamina or Presa => 1f,
        >= PoderMagico.Feixe and <= PoderMagico.Armadilha => 1f,   // 0.7.4: os poderes de magia desenham no tamanho certo
        _ => Mult(e),
    };

    static Tema T(ProjEfeito e) => Def(e)?.Tema ?? global::Ruptura.Content.Espadas.Espadas.TemaDoItem((int)e.Projectile.ai[1]) ?? Tema.De(Origem.Ferromandibula);
    static Color Cor(ProjEfeito e) => T(e).Cor;

    // ---------------------------------------------------------------- nascer
    public static void Nascer(ProjEfeito e)
    {
        Projectile pr = e.Projectile;
        Player p = Dono(pr);
        DefItem d = Def(e);
        int modo = (int)pr.ai[0];
        pr.friendly = true;
        pr.penetrate = -1;
        pr.tileCollide = false;
        pr.usesLocalNPCImmunity = true;
        pr.localNPCHitCooldown = 20;
        switch (modo)
        {
            case Golpe:
            case Estocada:
            {
                pr.timeLeft = 600;
                pr.Resize(16, 16);
                pr.ownerHitCheck = true;
                int passo = (int)pr.ai[2];
                if (passo == 2)
                {
                    // finalizador: mais lento e maior
                    int n = (int)(p.itemAnimationMax * 1.35f);
                    p.itemAnimationMax = p.itemAnimation = n;
                    p.itemTime = Math.Max(p.itemTime, n);
                }
                pr.localNPCHitCooldown = Math.Max(6, p.itemAnimationMax);
                e.MA = pr.velocity.ToRotation();
                pr.velocity = Vector2.Zero;
                int dir = Math.Cos(e.MA) >= 0 ? 1 : -1;
                p.ChangeDir(dir);
                e.MGiro = dir;
                Texture2D t = Arte.Icone((int)pr.ai[1]);
                float diag = MathF.Sqrt(t.Width * t.Width + t.Height * t.Height);
                float esc = p.GetAdjustedItemScale(p.HeldItem) * (passo == 2 ? 1.25f : 1f);
                if (d != null && d.Familia is Familia.EspadaPesada or Familia.Martelo) esc *= 1.1f;
                e.MEscala = esc;
                e.MB = diag * esc;           // comprimento da lâmina
                float arco = 2.7f;
                if (d != null)
                    arco = d.Familia switch { Familia.EspadaPesada => 3.0f, Familia.Martelo => 2.5f, Familia.Foice => 3.4f, Familia.Machado => 2.8f, _ => 2.7f };
                // 0.7.2: cada arma tem o seu combo de movimentos (ver Movimentos.cs)
                int semente = d != null ? Arte.Hash(d.Id) : Arte.Hash("espada" + (int)pr.ai[1]);
                Familia fam = d?.Familia ?? Familia.Espada;
                Mov mv = Movimento.DoPasso(fam, semente, passo);
                e.MAlvo = (int)mv;
                e.MP1 = new Vector2(arco, 0f);
                e.MC = 1f;
                e.MP2 = Vector2.Zero;
                Movimento.Pose(mv, 0f, e.MA, dir, arco, e.MB, out float ini, out _, out _);
                e.EAng = new float[HistLen];
                for (int i = 0; i < HistLen; i++) e.EAng[i] = ini;
                if (modo == Golpe && Movimento.DuasPassadas(mv)) pr.localNPCHitCooldown = Math.Max(5, p.itemAnimationMax / 2);
                if (modo == Estocada) pr.localNPCHitCooldown = Math.Max(6, p.itemAnimationMax / 2);
                break;
            }
            case Lamina:
                pr.timeLeft = 42; pr.scale = 2.5f; pr.Resize(110, 110); pr.penetrate = 3; pr.localNPCHitCooldown = 30;
                pr.rotation = pr.velocity.ToRotation();
                break;
            case Rombo:
            {
                // 0.7.2: ai[2] é o raio base; o desenho fica Mult vezes maior e a caixa acompanha
                float r = Math.Max(20f, pr.ai[2]);
                e.MB = r;
                float rh = r * Mult(e) * 0.8f;
                pr.timeLeft = 26; pr.Resize((int)(rh * 2f), (int)(rh * 2f)); pr.localNPCHitCooldown = 60;
                break;
            }
            case Fissura:
                pr.timeLeft = 34; pr.Resize(40, 40); pr.friendly = false; pr.localNPCHitCooldown = 30;
                break;
            case Presa:
                pr.timeLeft = 240; pr.friendly = false; pr.Resize(10, 10);
                break;
            case Nuvem:
            {
                float r = Math.Max(30f, pr.ai[2]);
                e.MB = r;
                float rh = r * Math.Min(4f, Mult(e)) * 0.8f;
                pr.timeLeft = 200; pr.Resize((int)(rh * 2f), (int)(rh * 1.6f)); pr.localNPCHitCooldown = 24;
                break;
            }
            case Sigilo:
                pr.timeLeft = 1200; pr.friendly = false; pr.Resize(20, 20);
                break;
            case Raio:
                pr.timeLeft = 26; pr.Resize(44, 44); pr.localNPCHitCooldown = 60;
                break;
            case Runa:
                pr.timeLeft = 600; pr.friendly = false; pr.Resize(18, 18); pr.penetrate = 1;
                break;
            case Orbe:
                pr.timeLeft = 150; pr.friendly = false; pr.Resize(24, 24);
                break;
            case Espectro:
                pr.timeLeft = 360; pr.Resize(44, 44); pr.localNPCHitCooldown = 24;
                break;
            case Orbita:
                pr.timeLeft = 30; pr.Resize(20, 20); pr.localNPCHitCooldown = 24;
                break;
            case Granada:
                pr.timeLeft = 90; pr.Resize(24, 24); pr.tileCollide = true; pr.penetrate = 1;
                break;
            case Fantasma:
                global::Ruptura.Content.Cajados.FantasmaChefe.Nascer(e);
                break;
            case Queda:
                pr.timeLeft = 120; pr.Resize(60, 60); pr.penetrate = -1; pr.friendly = false;
                e.MP1 = pr.Center + pr.velocity.SafeNormalize(Vector2.UnitY) * 520f;   // onde vai cair
                break;
        }
        if (PoderMagico.Eh(modo)) PoderMagico.Nascer(e);   // 0.7.4: poderes de magia (PoderesMagicos.cs)
    }

    // ---------------------------------------------------------------- AI
    public static void AI(ProjEfeito e)
    {
        Projectile pr = e.Projectile;
        switch ((int)pr.ai[0])
        {
            case Golpe: AIGolpe(e, pr); break;
            case Estocada: AIEstocada(e, pr); break;
            case Lamina: AILamina(e, pr); break;
            case Rombo: AIRombo(e, pr); break;
            case Presa: AIPresa(e, pr); break;
            case Nuvem: AINuvem(e, pr); break;
            case Sigilo: AISigilo(e, pr); break;
            case Raio: AIRaio(e, pr); break;
            case Runa: AIRuna(e, pr); break;
            case Orbe: AIOrbe(e, pr); break;
            case Espectro: AIEspectro(e, pr); break;
            case Orbita: AIOrbita(e, pr); break;
            case Granada: AIGranada(e, pr); break;
            case Queda: AIQueda(e, pr); break;
            case Fissura: AIFissura(e, pr); break;
            case Fantasma: global::Ruptura.Content.Cajados.FantasmaChefe.AI(e); break;
            default: if (PoderMagico.Eh((int)pr.ai[0])) PoderMagico.AI(e); break;
        }
        e.MT++;
    }

    // a curva do golpe: recua um pouco, desce rápido e acompanha no fim
    static float Curva(float p)
    {
        if (p < 0.15f) return -0.08f * (p / 0.15f);
        if (p < 0.70f) { float t = (p - 0.15f) / 0.55f; return -0.08f + 1.13f * (1f - (1f - t) * (1f - t) * (1f - t)); }
        float u = (p - 0.70f) / 0.30f;
        return 1.05f - 0.05f * u;
    }

    static float Progresso(Player p) => Math.Clamp(1f - (p.itemAnimation - 1f) / Math.Max(1, p.itemAnimationMax), 0f, 1f);

    // o golpe acaba quando a animação do item acaba; com uso automático a animação recomeça no mesmo quadro,
    // então um salto para cima no contador também encerra este golpe (o próximo já nasceu)
    static bool SegurandoAinda(Player p, Projectile pr)
    {
        if (!p.active || p.dead || p.CCed || p.HeldItem.type != (int)pr.ai[1] || p.itemAnimation <= 0) return false;
        float antes = pr.localAI[0];
        pr.localAI[0] = p.itemAnimation;
        return !(antes > 0f && p.itemAnimation > antes);
    }

    // onde fica o cabo da arma neste quadro (a lâmina lançada sai da mão)
    static Vector2 Cabo(ProjEfeito e, Projectile pr) => pr.Center + e.MP2;

    static void AIGolpe(ProjEfeito e, Projectile pr)
    {
        Player p = Dono(pr);
        if (!SegurandoAinda(p, pr)) { pr.Kill(); return; }
        pr.timeLeft = 2;
        p.heldProj = pr.whoAmI;
        float prog = Progresso(p);
        Mov mv = (Mov)Math.Max(0, e.MAlvo);
        Movimento.Pose(mv, prog, e.MA, e.MGiro, e.MP1.X, e.MB, out float ang, out float alcance, out Vector2 desloc);
        for (int i = HistLen - 1; i > 0; i--) e.EAng[i] = e.EAng[i - 1];
        e.EAng[0] = ang;
        pr.rotation = ang;
        pr.Center = p.RotatedRelativePoint(p.MountedCenter, false, true, 0);
        e.MC = alcance;
        // a lâmina lançada gira em torno do meio dela, não do cabo
        e.MP2 = mv == Mov.Lancado ? desloc - ang.ToRotationVector2() * e.MB * 0.5f : desloc;
        Vector2 cabo = Cabo(e, pr);
        float braco = desloc.LengthSquared() > 64f ? (cabo - pr.Center).ToRotation() : ang;
        p.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, braco - MathHelper.PiOver2);
        p.direction = e.MGiro;
        Vector2 dir = ang.ToRotationVector2();
        Vector2 ponta = cabo + dir * e.MB * alcance;
        DefItem d = Def(e);
        Color cor = Cor(e);
        bool rapido = prog > 0.12f && prog < 0.8f;
        if (rapido && !Main.dedServ)
        {
            Visual vis = Vis(e);
            if (e.MT % 2 == 0) FxTema.Rastro(ponta, dir.RotatedBy(e.MGiro * MathHelper.PiOver2) * 3f, vis, cor, 4f);
            if (e.MT % 3 == 0) Vfx.Soltar(Vfx.PFaisca, ponta, dir.RotatedBy(e.MGiro * MathHelper.PiOver2) * 3f, cor, 6f, 12, 0f, 0.9f);
            if (Main.rand.NextBool(3)) { Dust q = Dust.NewDustPerfect(Vector2.Lerp(cabo, ponta, Main.rand.NextFloat(0.4f, 1f)), T(e).Poeira, Vector2.Zero, 120, default, 1.2f); q.noGravity = true; }
            Lighting.AddLight(ponta, cor.ToVector3() * 0.8f);
        }
        // finalizador: na metade do golpe solta o poder da família
        if ((int)pr.ai[2] == 2 && prog >= 0.5f && e.MEstado == 0)
        {
            e.MEstado = 1;
            if (d != null && Meu(pr)) Finalizar(e, pr, p, d, ang, ponta);
        }
    }

    static Visual Vis(ProjEfeito e)
    {
        DefItem d = Def(e);
        if (d != null) return FxTema.De(d);
        return FxTema.De(Origem.CavaleiroDoLimiar, Arte.Hash("espada" + (int)e.Projectile.ai[1]));
    }

    // 0.7.2: cada família tem 4 finalizadores (a arma usa um, pelo nome) e todos vão para onde a mira aponta:
    // nada procura o chão, então o martelo não manda o efeito para debaixo da terra.
    static void Finalizar(ProjEfeito e, Projectile pr, Player p, DefItem d, float ang, Vector2 ponta)
    {
        int item = (int)pr.ai[1];
        DamageClass c = pr.DamageType;
        Vector2 mira = e.MA.ToRotationVector2();
        int dano = pr.damage;
        int v = Movimento.Finalizador(Arte.Hash(d.Id));
        Visual vis = FxTema.De(d);
        Color cor = FxTema.CorDe(d);
        Vector2 alvoMira = p.Center + mira * Regua.P(7f);
        switch (d.Familia)
        {
            case Familia.Espada:
                switch (v)
                {
                    case 0: OndaDeCorte(p, item, pr.Center + mira * e.MB * 0.5f, mira * 13f, (int)(dano * 0.9f), c, 3.2f); break;
                    case 1:
                        for (int i = -1; i <= 1; i++) OndaDeCorte(p, item, pr.Center + mira * e.MB * 0.5f, mira.RotatedBy(0.32f * i) * 12f, (int)(dano * 0.55f), c, 2.4f);
                        break;
                    case 2:
                        for (int i = 0; i < 5; i++)
                        {
                            Vector2 de = alvoMira + new Vector2((i - 2) * Regua.P(1.2f), -Regua.P(9f) - i % 2 * Regua.P(1f));
                            OndaDeCorte(p, item, de, (alvoMira - de).SafeNormalize(Vector2.UnitY) * 15f, (int)(dano * 0.4f), c, 2f);
                        }
                        break;
                    default: Estilo.Novo(p, Fissura, ponta, mira * 15f, (int)(dano * 0.55f), item, 1f, c); break;
                }
                break;
            case Familia.EspadaPesada:
                switch (v)
                {
                    case 0: OndaDeCorte(p, item, pr.Center + mira * e.MB * 0.5f, mira * 10f, dano, c, 4.5f, -1); break;
                    case 1: Estilo.Novo(p, Fissura, ponta, mira * 14f, (int)(dano * 0.6f), item, 0f, c); break;
                    case 2:
                        for (int i = 0; i < 3; i++) Estilo.Novo(p, Rombo, ponta + mira * Regua.P(2.2f) * i, Vector2.Zero, (int)(dano * 0.7f), item, 26f + 8f * i, c);
                        break;
                    default:
                        Estilo.Novo(p, Raio, ponta + mira * Regua.P(2f), Vector2.Zero, dano, item, 0f, c);
                        for (int s = -1; s <= 1; s += 2) OndaDeCorte(p, item, ponta, mira.RotatedBy(0.5f * s) * 11f, (int)(dano * 0.5f), c, 2.6f);
                        break;
                }
                break;
            case Familia.Machado:
                switch (v)
                {
                    case 0: Estilo.Novo(p, Lamina, pr.Center + mira * e.MB * 0.4f, mira * 9f, (int)(dano * 0.7f), item, 1f, c); break;
                    case 1:
                        for (int s = -1; s <= 1; s += 2) Estilo.Novo(p, Lamina, pr.Center, mira.RotatedBy(0.45f * s) * 9f, (int)(dano * 0.5f), item, 1f, c);
                        break;
                    case 2: Estilo.Tiro(p, d, pr.Center, mira * 13f, dano, ProjDisparo.Volta | ProjDisparo.Grande); break;
                    default:
                        Estilo.Novo(p, Rombo, ponta, Vector2.Zero, (int)(dano * 0.9f), item, 34f, c);
                        foreach (NPC n in Main.ActiveNPCs)
                            if (n.CanBeChasedBy() && Vector2.Distance(n.Center, ponta) < Regua.P(5f))
                                n.GetGlobalNPC<GeradosNPC>().Sangrar(300, Math.Max(4, dano / 6));
                        break;
                }
                break;
            case Familia.Martelo:
                switch (v)
                {
                    case 0: Estilo.Novo(p, Fissura, ponta, mira * 14f, (int)(dano * 0.6f), item, 0f, c); break;
                    case 1:
                        Estilo.Novo(p, Rombo, ponta, Vector2.Zero, (int)(dano * 1.1f), item, 40f, c);
                        for (int i = 0; i < 5; i++)
                            Estilo.Tiro(p, d, ponta, mira.RotatedBy((i - 2) * 0.2f) * Main.rand.NextFloat(9f, 13f), dano / 3, ProjDisparo.Atravessa | ProjDisparo.Grande);
                        break;
                    case 2:
                        for (int i = 0; i < 4; i++)
                            for (int s = -1; s <= 1; s += 2)
                            {
                                if (i == 0 && s > 0) continue;
                                Vector2 q = ponta + mira.RotatedBy(0.35f * s * Math.Min(1, i)) * Regua.P(2.4f) * i;
                                Estilo.Novo(p, Rombo, q, Vector2.Zero, (int)(dano * 0.5f), item, 22f + 4f * i, c);
                            }
                        break;
                    default:
                    {
                        Vector2 de = alvoMira + new Vector2(-p.direction * Regua.P(4f), -Regua.P(13f));
                        Estilo.Novo(p, Queda, de, (alvoMira - de).SafeNormalize(Vector2.UnitY) * 16f, (int)(dano * 1.4f), item, 40f, c);
                        break;
                    }
                }
                break;
            case Familia.Foice:
                switch (v)
                {
                    case 0:
                        for (int i = -1; i <= 1; i += 2)
                            Estilo.Tiro(p, d, pr.Center, mira.RotatedBy(0.35f * i) * 12f, (int)(dano * 0.6f), ProjDisparo.Volta | ProjDisparo.Teleguiado | ProjDisparo.Grande);
                        break;
                    case 1:
                        Estilo.Novo(p, Nuvem, alvoMira, Vector2.Zero, Math.Max(1, dano / 4), item, 40f, c);
                        if (Meu(pr)) Projectile.NewProjectile(p.GetSource_FromThis(), alvoMira, Vector2.Zero, Estilo.TipoEfeito, 0, 0f, p.whoAmI, (int)ModoEfeito.Fenda, (int)d.Origem, 0);
                        break;
                    case 2:
                        for (int i = 0; i < 6; i++) Estilo.Novo(p, Lamina, pr.Center, (e.MA + MathHelper.TwoPi * i / 6f).ToRotationVector2() * 10f, (int)(dano * 0.4f), item, 2f, c);
                        break;
                    default:
                        for (int s = -1; s <= 1; s += 2) OndaDeCorte(p, item, pr.Center, mira * 11f * s, (int)(dano * 0.7f), c, 3.6f);
                        break;
                }
                break;
        }
        if (!Main.dedServ)
        {
            FxTema.Explosao(ponta, vis, cor, 20f, Arte.Hash(d.Id));
            SonsItens.Tocar(d, ponta, 0.9f, -0.3f);
        }
        TremorTela.Somar(d.Familia is Familia.Martelo or Familia.EspadaPesada ? 6f : 3.5f);
    }

    // onda de corte: a meia-lua que sai da lâmina, num tamanho dado (escala 1 = a da 0.7.1)
    static void OndaDeCorte(Player p, int item, Vector2 pos, Vector2 vel, int dano, DamageClass c, float escala, int furar = 5)
    {
        int i = Estilo.Novo(p, Lamina, pos, vel, dano, item, 0f, c);
        if (i < 0) return;
        Projectile q = Main.projectile[i];
        q.scale = escala;
        Vector2 centro = q.Center;
        q.Resize((int)(44 * escala), (int)(44 * escala));
        q.Center = centro;
        q.penetrate = furar;
        q.timeLeft = 50;
        q.netUpdate = true;
    }

    static void AIEstocada(ProjEfeito e, Projectile pr)
    {
        Player p = Dono(pr);
        if (!SegurandoAinda(p, pr)) { pr.Kill(); return; }
        pr.timeLeft = 2;
        p.heldProj = pr.whoAmI;
        float prog = Progresso(p);
        // sai rápido e volta devagar
        float ida = prog < 0.35f ? prog / 0.35f : 1f - (prog - 0.35f) / 0.65f;
        ida = 1f - (1f - ida) * (1f - ida);
        e.MC = ida;
        pr.rotation = e.MA;
        pr.Center = p.RotatedRelativePoint(p.MountedCenter, false, true, 0);
        p.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, e.MA - MathHelper.PiOver2);
        p.direction = e.MGiro;
        DefItem d = Def(e);
        Vector2 mira = e.MA.ToRotationVector2();
        if (d != null && d.Familia == Familia.Escudo) { AIEscudo(e, pr, p, d, mira, ida, prog); return; }
        Vector2 ponta = pr.Center + mira * (e.MB * 0.55f + 40f * ida + e.MB * 0.45f);
        if (ida > 0.6f && Main.rand.NextBool(2) && !Main.dedServ)
            Vfx.Soltar(Vfx.PFaisca, ponta, mira * 4f, Cor(e), 9f, 10, 0f, 0.9f);
        if ((int)pr.ai[2] == 2 && e.MEstado == 0 && prog > 0.12f)
        {
            e.MEstado = 1;
            // investida: o corpo vai junto com a lança e atravessa por um instante
            if (Meu(pr))
            {
                p.velocity = new Vector2(mira.X * 11f, Math.Min(p.velocity.Y, mira.Y * 8f));
                p.GiveImmuneTimeForCollisionAttack(14);
                if (d != null)
                {
                    Estilo.Novo(p, Lamina, ponta, mira * 15f, (int)(pr.damage * 0.8f), (int)pr.ai[1], 2f, pr.DamageType);
                    SonsItens.Tocar(d, ponta, 0.9f, 0.1f);
                }
            }
        }
    }

    // escudo: a pancada empurra, o escudo à frente desfaz tiros inimigos (até 3 por pancada)
    // e a terceira é uma carga que termina num tremor
    static Vector2 CentroEscudo(ProjEfeito e, Projectile pr) => pr.Center + e.MA.ToRotationVector2() * (16f + 22f * e.MC);

    // 0.7.2: cada escudo tem a sua habilidade (Escudos.cs); ela sai em toda pancada, sem precisar acertar,
    // e mais forte na terceira, que também leva o corpo junto
    static void AIEscudo(ProjEfeito e, Projectile pr, Player p, DefItem d, Vector2 mira, float ida, float prog)
    {
        Vector2 frente = CentroEscudo(e, pr);
        bool forte = (int)pr.ai[2] == 2;
        if (forte && Meu(pr) && e.MEstado == 0 && prog > 0.08f)
        {
            e.MEstado = 1;
            p.velocity = new Vector2(mira.X * 12f, Math.Min(p.velocity.Y, mira.Y * 6f));
            p.GiveImmuneTimeForCollisionAttack(20);
        }
        if (pr.localAI[1] == 0f && ida > 0.55f)
        {
            pr.localAI[1] = 1f;
            if (Meu(pr)) Escudos.Bater(p, d, (int)pr.ai[1], frente, mira, pr.damage, pr.DamageType, forte);
            if (forte) TremorTela.Somar(3f);
        }
        if (ida > 0.4f && !Main.dedServ && e.MT % 3 == 0)
            FxTema.Rastro(frente + Main.rand.NextVector2Circular(14f, 18f), Vector2.Zero, Vis(e), Cor(e), 3f);
    }

    static void AILamina(ProjEfeito e, Projectile pr)
    {
        int v = (int)pr.ai[2];
        pr.velocity *= v == 1 ? 0.95f : 0.985f;
        pr.rotation = pr.velocity.ToRotation();
        float k = Math.Min(1f, pr.timeLeft / 12f);
        if (v == 1 && e.MT == 0) pr.scale *= 1.15f;
        if (Main.rand.NextBool(2) && !Main.dedServ)
        {
            Vfx.Soltar(Vfx.PGlow, pr.Center + Main.rand.NextVector2Circular(14f, 14f) * pr.scale, -pr.velocity * 0.1f, Cor(e) * 0.6f, 6f, 14);
            FxTema.Rastro(pr.Center + Main.rand.NextVector2Circular(10f, 10f) * pr.scale, -pr.velocity * 0.2f, Vis(e), Cor(e), 3f);
        }
        Lighting.AddLight(pr.Center, Cor(e).ToVector3() * 0.8f * k);
    }

    static void AIRombo(ProjEfeito e, Projectile pr)
    {
        if (e.MT == 0 && !Main.dedServ)
        {
            Color cor = Cor(e);
            float r = Math.Max(20f, e.MB);
            Vfx.Choque(pr.Center, cor, r * 1.3f, 24, 2);
            FxTema.Explosao(pr.Center, Vis(e), cor, r * 0.6f, (int)pr.ai[1] + pr.whoAmI);
            Tema t = T(e);
            float rh = pr.width / 2f;
            for (int i = 0; i < 18; i++)
                Dust.NewDustDirect(pr.Center - new Vector2(rh, rh) * 0.5f, (int)rh, (int)rh, t.Poeira,
                    Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-6f, 6f), 60, default, 1.6f);
            SoundEngine.PlaySound(SoundID.Item14, pr.Center);
            TremorTela.Somar(Math.Min(6f, r / 12f));
        }
        pr.friendly = e.MT < 5;
    }

    static void AIPresa(ProjEfeito e, Projectile pr)
    {
        int n = (int)pr.ai[2] & 255;
        NPC alvo = n >= 0 && n < Main.maxNPCs ? Main.npc[n] : default;
        if (alvo.IsNull || !alvo.active || alvo.life <= 0) { Explodir(e, pr, 0.5f); return; }
        if (e.MT == 0)
        {
            e.MP1 = pr.Center - alvo.Center;
            e.MP1 = e.MP1.SafeNormalize(Vector2.UnitY) * Math.Min(e.MP1.Length(), alvo.width * 0.4f);
            e.MC = Main.rand.NextFloat(MathHelper.TwoPi);
        }
        pr.Center = alvo.Center + e.MP1;
        if (e.MEstado == 1 || pr.timeLeft <= 2) { Explodir(e, pr, e.MEstado == 1 ? 1f : 0.6f); return; }
        if (Main.rand.NextBool(20) && !Main.dedServ) Vfx.Soltar(Vfx.PGlow, pr.Center, Vector2.Zero, Cor(e) * 0.5f, 10f, 12);
    }

    static void Explodir(ProjEfeito e, Projectile pr, float forca)
    {
        Player p = Dono(pr);
        DefItem d = Def(e);
        if (Meu(pr) && d != null)
            Motor.Area(p, pr.Center, 44f + 26f * forca, (int)(pr.damage * forca), pr.DamageType, d.Tema.Poeira);
        if (!Main.dedServ)
        {
            Vfx.Estouro(pr.Center, Cor(e), 26f + 18f * forca, 8);
            SoundEngine.PlaySound(SoundID.Item62, pr.Center, 0.3f, 0.5f);
        }
        pr.Kill();
    }

    static void AINuvem(ProjEfeito e, Projectile pr)
    {
        if (Main.dedServ) return;
        Color cor = Cor(e);
        float k = Math.Min(1f, Math.Min(e.MT / 15f, pr.timeLeft / 30f));
        if (e.MT % 5 == 0)
            Vfx.Soltar(Vfx.PFumaca, pr.Center + new Vector2(Main.rand.NextFloat(-pr.width / 2f, pr.width / 2f), Main.rand.NextFloat(-pr.height / 2f, pr.height / 2f)) * 0.7f,
                Main.rand.NextVector2Circular(0.6f, 0.6f), cor * (0.35f * k), Math.Max(30f, e.MB), 40, 0.4f);
        if (e.MT % 9 == 0)
            FxTema.Rastro(pr.Center + new Vector2(Main.rand.NextFloat(-pr.width / 2f, pr.width / 2f), Main.rand.NextFloat(-pr.height / 2f, pr.height / 2f)) * 0.6f,
                Vector2.Zero, Vis(e), cor, 5f);
        if (Main.rand.NextBool(4))
        {
            Dust q = Dust.NewDustDirect(pr.position, pr.width, pr.height, T(e).Poeira, 0f, -0.6f, 140, default, 0.9f);
            q.noGravity = true;
        }
    }

    static void AISigilo(ProjEfeito e, Projectile pr)
    {
        Player p = Dono(pr);
        bool segura = p.active && !p.dead && p.HeldItem.type == (int)pr.ai[1] && p.controlUseItem && !p.CCed;
        if (Meu(pr))
        {
            if (segura)
            {
                Vector2 alvo = Main.MouseWorld;
                pr.Center = e.MT == 0 ? alvo : Vector2.Lerp(pr.Center, alvo, 0.2f);
                pr.netUpdate = e.MT % 20 == 0;
            }
            else
            {
                DefItem d = Def(e);
                float forca = Math.Min(1f, e.MT / 120f);
                if (e.MT >= 40 && d != null)
                    Estilo.Feitico(p, d, (int)pr.ai[1], pr.Center, Math.Max(1, (int)pr.ai[2]), forca);
                pr.Kill();
                return;
            }
        }
        pr.timeLeft = 30;
        if (!Main.dedServ)
        {
            Color cor = Cor(e);
            if (e.MT < 120 && e.MT % 3 == 0) Vfx.Carga(pr.Center, cor, 70f, 1);
            if (e.MT == 120) { Vfx.Estouro(pr.Center, cor, 34f, 8, false); SonsItens.Classe("tensao_cheia", pr.Center, 0.6f, 0.2f); }
            Lighting.AddLight(pr.Center, cor.ToVector3() * (0.3f + Math.Min(1f, e.MT / 120f) * 0.6f));
        }
    }

    static void AIRaio(ProjEfeito e, Projectile pr)
    {
        bool deBaixo = pr.ai[2] == 1f;
        if (e.MT == 0)
        {
            // a coluna inteira fere: do céu até o ponto (ou do chão para cima)
            Vector2 c = pr.Center;
            pr.Resize(150, 460);
            pr.Center = deBaixo ? c - new Vector2(0f, 230f) : c - new Vector2(0f, 200f);
            if (!Main.dedServ)
            {
                Color cor = Cor(e);
                Vfx.Estouro(deBaixo ? c : c, cor, 40f, 12);
                FxTema.Explosao(c, Vis(e), cor, 22f, (int)pr.ai[1]);
                Vfx.Clarao(cor, 0.2f);
                SoundEngine.PlaySound(deBaixo ? SoundID.Item21 : SoundID.Item122, c, 0f, 0.7f);
                TremorTela.Somar(2f);
            }
        }
        pr.friendly = e.MT < 5;
    }

    static void AIRuna(ProjEfeito e, Projectile pr)
    {
        Player p = Dono(pr);
        if (e.MEstado == 0)
        {
            // em órbita, inclinada como um anel em perspectiva
            if (!p.active || p.dead) { pr.Kill(); return; }
            if (p.HeldItem.type == (int)pr.ai[1]) pr.timeLeft = Math.Max(pr.timeLeft, 300);
            float ang = Main.GameUpdateCount * 0.05f + pr.ai[2] * MathHelper.PiOver2;
            pr.Center = p.Center + new Vector2(MathF.Cos(ang) * 50f, MathF.Sin(ang) * 16f - 6f);
            e.MC = MathF.Sin(ang);    // profundidade
            pr.friendly = false;
            if (Main.rand.NextBool(10) && !Main.dedServ) Vfx.Soltar(Vfx.PGlow, pr.Center, Vector2.Zero, Cor(e) * 0.5f, 8f, 10);
        }
        else
        {
            // lançada: persegue o inimigo mais perto
            pr.friendly = true;
            if (e.MEstado == 1) { e.MEstado = 2; pr.timeLeft = 90; }
            NPC alvo = Motor.MaisPerto(pr.Center, 520f, -1);
            Vector2 v = !alvo.IsNull ? (alvo.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 14f : pr.velocity;
            pr.velocity = Vector2.Lerp(pr.velocity, v, 0.15f);
            e.MC = 1f;
            if (!Main.dedServ) Vfx.Soltar(Vfx.PGlow, pr.Center, -pr.velocity * 0.1f, Cor(e) * 0.5f, 10f, 10);
        }
    }

    static void AIOrbe(ProjEfeito e, Projectile pr)
    {
        Player p = Dono(pr);
        if (!p.active || p.dead) { pr.Kill(); return; }
        if (Meu(pr))
        {
            Vector2 alvo = Main.MouseWorld + new Vector2(0f, -10f);
            Vector2 ate = alvo - pr.Center;
            if (ate.Length() > 900f) pr.Center = p.Center;
            pr.velocity = Vector2.Lerp(pr.velocity, ate * 0.12f, 0.25f);
            if (pr.velocity.Length() > 18f) pr.velocity = pr.velocity.SafeNormalize(Vector2.Zero) * 18f;
            pr.netUpdate = e.MT % 20 == 0;
        }
        if (e.MGiro > 0) e.MGiro--;
        if (!Main.dedServ && e.MT % 4 == 0) Vfx.Soltar(Vfx.PGlow, pr.Center + Main.rand.NextVector2Circular(10f, 10f), Vector2.Zero, Cor(e) * 0.4f, 10f, 12);
        Lighting.AddLight(pr.Center, Cor(e).ToVector3() * 0.6f);
    }

    // chamado pelo cajado/orbe a cada uso: o orbe dispara um raio no inimigo mais perto dele
    public static void OrbeDispara(ProjEfeito e, int dano)
    {
        Projectile pr = e.Projectile;
        pr.timeLeft = 150;
        NPC alvo = Motor.MaisPerto(pr.Center, 360f, -1);
        if (alvo.IsNull) return;
        Player p = Dono(pr);
        Motor.Golpe(p, alvo, dano, pr.DamageType, 1f);
        DefItem d = Def(e);
        if (d != null && Main.rand.NextBool(3)) alvo.AddBuff(d.Tema.Debuff, 120);
        e.MP2 = alvo.Center;
        e.MGiro = 9;
        e.MAlvo = Main.rand.Next(1000);
    }

    static void AIEspectro(ProjEfeito e, Projectile pr)
    {
        Player p = Dono(pr);
        if (!p.active || p.dead) { pr.Kill(); return; }
        NPC alvo = Motor.MaisPerto(pr.Center, 460f, -1);
        if (!alvo.IsNull && e.MT % 50 < 24)
        {
            Vector2 v = (alvo.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 13f;
            pr.velocity = Vector2.Lerp(pr.velocity, v, 0.12f);
        }
        else
        {
            float ang = Main.GameUpdateCount * 0.04f + pr.ai[2] * 2.1f;
            Vector2 casa = p.Center + new Vector2(MathF.Cos(ang) * 60f, -50f + MathF.Sin(ang) * 18f);
            pr.velocity = Vector2.Lerp(pr.velocity, (casa - pr.Center) * 0.1f, 0.1f);
        }
        pr.rotation = pr.velocity.X * 0.05f;
        pr.spriteDirection = pr.velocity.X < 0 ? -1 : 1;
        if (!Main.dedServ && Main.rand.NextBool(3)) Vfx.Soltar(Vfx.PFumaca, pr.Center, -pr.velocity * 0.1f, Cor(e) * 0.25f, 18f, 20, 0.5f);
    }

    // órbita 3D: anéis (acessório), estilhaços do ioiô e o guardião da armadura
    // ai[2] = vaga + 16 * tipo (0 anel, 1 ioiô, 2 guardião) ; MAlvo = projétil central (ioiô)
    static void AIOrbita(ProjEfeito e, Projectile pr)
    {
        Player p = Dono(pr);
        int extra = (int)pr.ai[2];
        int vaga = extra & 15, tipo = extra >> 4;
        if (!p.active || p.dead) { pr.Kill(); return; }
        GeradosPlayer gp = p.GetModPlayer<GeradosPlayer>();
        Vector2 centro = p.Center;
        float raio = 58f, vel = 0.05f;
        int total = 1;
        switch (tipo)
        {
            case 0:
                if (gp.AnelDef == null || vaga >= gp.AnelQtd || gp.AnelDef.Id != Def(e)?.Id) { pr.Kill(); return; }
                total = gp.AnelQtd;
                break;
            case 1:
            {
                int c = e.MAlvo;
                if (c < 0 || c >= Main.maxProjectiles || !Main.projectile[c].active || Main.projectile[c].type != ModContent.ProjectileType<ProjIoio>()) { pr.Kill(); return; }
                centro = Main.projectile[c].Center; raio = 34f; vel = 0.12f; total = 2;
                break;
            }
            case 2:
                if (gp.GuardiaoDef == null || gp.GuardiaoDef.Id != Def(e)?.Id) { pr.Kill(); return; }
                raio = 70f; vel = 0.025f; total = 1;
                break;
        }
        pr.timeLeft = 4;
        float ang = Main.GameUpdateCount * vel + vaga * MathHelper.TwoPi / Math.Max(1, total);
        pr.Center = centro + new Vector2(MathF.Cos(ang) * raio, MathF.Sin(ang) * raio * 0.34f - (tipo == 2 ? 30f : 0f));
        e.MC = MathF.Sin(ang);
        pr.rotation = ang;
        if (tipo == 2)
        {
            pr.friendly = false;
            // o guardião atira a cada 1,5 s
            if (Meu(pr) && e.MT % 90 == 45)
            {
                NPC alvo = Motor.MaisPerto(pr.Center, 520f, -1);
                DefItem d = Def(e);
                if (!alvo.IsNull && d != null)
                {
                    Estilo.Tiro(p, d, pr.Center, (alvo.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 12f, pr.damage, ProjDisparo.Teleguiado);
                    if (!Main.dedServ) Vfx.Estouro(pr.Center, Cor(e), 16f, 5, false);
                }
            }
        }
        else pr.friendly = e.MC > -0.3f;   // só fere quando passa na frente
    }

    static void AIGranada(ProjEfeito e, Projectile pr)
    {
        pr.rotation = pr.velocity.ToRotation();
        if (e.MT > 12) pr.velocity.Y += 0.12f;
        if (!Main.dedServ && e.MT % 2 == 0) Vfx.Soltar(Vfx.PGlow, pr.Center, -pr.velocity * 0.05f, Cor(e) * 0.5f, 10f, 10);
        Lighting.AddLight(pr.Center, Cor(e).ToVector3() * 0.5f);
    }

    // fissura (0.7.2): corre na direção da mira estourando no caminho, sem procurar o chão. ai[2] = 0 estouros, 1 meias-luas
    static void AIFissura(ProjEfeito e, Projectile pr)
    {
        Player p = Dono(pr);
        DefItem d = Def(e);
        float m = Mult(e);
        pr.rotation = pr.velocity.ToRotation();
        bool ultimo = pr.timeLeft <= 2;
        if (e.MT % 5 == 0 || ultimo)
        {
            float rb = ultimo ? 26f : 15f;
            if (Meu(pr) && d != null)
                Motor.Area(p, pr.Center, rb * m * 0.8f, (int)(pr.damage * (ultimo ? 1.4f : 1f)), pr.DamageType, d.Tema.Poeira);
            if (!Main.dedServ)
            {
                Color cor = Cor(e);
                if (pr.ai[2] == 1f) Vfx.Soltar(Vfx.PAnelFino, pr.Center, Vector2.Zero, cor, rb, 20, rb * 0.12f);
                FxTema.Explosao(pr.Center, Vis(e), cor, rb * 0.7f, e.MT + (int)pr.ai[1]);
                if (e.MT % 10 == 0 || ultimo) SoundEngine.PlaySound(SoundID.Item14, pr.Center, 0f, ultimo ? 0.8f : 0.4f);
                TremorTela.Somar(ultimo ? 4f : 1.2f);
            }
            if (ultimo) { pr.Kill(); return; }
        }
        if (!Main.dedServ && e.MT % 2 == 0) FxTema.Rastro(pr.Center, -pr.velocity * 0.2f, Vis(e), Cor(e), 5f);
        Lighting.AddLight(pr.Center, Cor(e).ToVector3());
    }

    static void DesenharFissura(ProjEfeito e, Projectile pr)
    {
        Color cor = Cor(e);
        float k = Math.Min(1f, e.MT / 4f);
        Vfx.Feixe(pr.Center - pr.velocity * 4f, pr.Center, cor, 12f, 0.5f * k);
        FxTema.Aura(pr.Center, Vis(e), cor, 14f, 0.8f * k, (int)pr.ai[1]);
    }

    static void AIQueda(ProjEfeito e, Projectile pr)
    {
        pr.velocity *= 1.02f;
        if (pr.velocity.Length() > 24f) pr.velocity = pr.velocity.SafeNormalize(Vector2.UnitY) * 24f;
        pr.rotation += 0.08f;
        bool chegou = pr.Center.Y >= e.MP1.Y || (e.MT > 6 && Collision.SolidCollision(pr.position, pr.width, pr.height));
        if (!Main.dedServ)
        {
            Color cor = Cor(e);
            Vfx.Labareda(pr.Center, -pr.velocity * 0.15f, cor, 22f);
            if (e.MT % 2 == 0) Vfx.Soltar(Vfx.PFumaca, pr.Center, -pr.velocity * 0.05f, Color.Black * 0.25f, 26f, 24, 0.6f);
            Lighting.AddLight(pr.Center, cor.ToVector3() * 0.8f);
        }
        if (chegou || pr.timeLeft <= 2)
        {
            Player p = Dono(pr);
            if (Meu(pr))
                Estilo.Novo(p, Rombo, pr.Center, Vector2.Zero, pr.damage, (int)pr.ai[1], Math.Max(40f, pr.ai[2]), pr.DamageType);
            TremorTela.Somar(3f);
            pr.Kill();
        }
    }

    // ---------------------------------------------------------------- colisão
    public static bool? Colide(ProjEfeito e, Rectangle proj, Rectangle alvo)
    {
        Projectile pr = e.Projectile;
        if (PoderMagico.Eh((int)pr.ai[0])) return PoderMagico.Colide(e, alvo);
        switch ((int)pr.ai[0])
        {
            case Fantasma:
                return global::Ruptura.Content.Cajados.FantasmaChefe.Colide(e, alvo);
            case Golpe:
            {
                if (e.EAng == null) return false;
                Player p = Dono(pr);
                float prog = Progresso(p);
                if (prog < 0.08f || prog > 0.9f) return false;
                // a meia-lua de energia passa um pouco da lâmina, e o acerto acompanha o desenho
                float largura = 20f * e.MEscala;
                float comp = e.MB * Math.Max(0.5f, e.MC) * 1.3f;
                Vector2 cabo = Cabo(e, pr);
                if (Segmento(cabo, e.EAng[0], comp, largura, alvo)) return true;
                float meio = (e.EAng[0] + e.EAng[1]) * 0.5f;
                return Segmento(cabo, meio, comp, largura, alvo);
            }
            case Estocada:
            {
                if (e.MC < 0.25f) return false;
                Vector2 mira = e.MA.ToRotationVector2();
                if (Def(e)?.Familia == Familia.Escudo)
                    return SegmentoAB(pr.Center, CentroEscudo(e, pr) + mira * 10f, 30f * e.MEscala, alvo);
                Vector2 a = pr.Center + mira * (40f * e.MC);
                return SegmentoAB(a, a + mira * e.MB * 1.05f, 12f * e.MEscala, alvo);
            }
            case Nuvem:
            {
                Vector2 c = new(alvo.Center.X, alvo.Center.Y);
                Vector2 d = (c - pr.Center) / new Vector2(pr.width / 2f + alvo.Width / 2f, pr.height / 2f + alvo.Height / 2f);
                return d.LengthSquared() < 1f;
            }
            case Rombo:
            {
                Vector2 c = new(alvo.Center.X, alvo.Center.Y);
                return Vector2.Distance(c, pr.Center) < pr.width / 2f + Math.Max(alvo.Width, alvo.Height) / 2f;
            }
            case Lamina:
            {
                Vector2 c = new(alvo.Center.X, alvo.Center.Y);
                return Vector2.Distance(c, pr.Center) < pr.width / 2f + Math.Max(alvo.Width, alvo.Height) / 2f;
            }
        }
        return null;
    }

    static bool Segmento(Vector2 de, float ang, float comp, float largura, Rectangle alvo) =>
        SegmentoAB(de + ang.ToRotationVector2() * 6f, de + ang.ToRotationVector2() * comp, largura, alvo);

    static bool SegmentoAB(Vector2 a, Vector2 b, float largura, Rectangle alvo)
    {
        Rectangle r = alvo;
        r.Inflate((int)(largura / 2f), (int)(largura / 2f));
        for (int i = 0; i <= 6; i++)
        {
            Vector2 q = Vector2.Lerp(a, b, i / 6f);
            if (r.Contains((int)q.X, (int)q.Y)) return true;
        }
        return false;
    }

    public static bool PodeFerir(ProjEfeito e) => e.Projectile.friendly;

    // ---------------------------------------------------------------- acertos
    public static void Acertou(ProjEfeito e, NPC alvo, NPC.HitInfo hit, int dano)
    {
        Projectile pr = e.Projectile;
        if ((int)pr.ai[0] == Golpe) global::Ruptura.Content.Espadas.Espadas.Golpeou(pr, alvo, dano);
        DefItem d = Def(e);
        Player p = Dono(pr);
        Color cor = Cor(e);
        switch ((int)pr.ai[0])
        {
            case Golpe:
            case Estocada:
                if (!Main.dedServ)
                {
                    if ((int)pr.ai[2] == 2) { FxTema.Explosao(alvo.Center, Vis(e), cor, 12f, alvo.whoAmI); TremorTela.Somar(2f); }
                    else Vfx.Estouro(alvo.Center, cor, 14f, 5, false);
                }
                if (d != null && (int)pr.ai[2] == 2 && d.Familia == Familia.Machado)
                    alvo.GetGlobalNPC<GeradosNPC>().Sangrar(300, Math.Max(4, pr.damage / 6));
                break;
            case Lamina:
                if (pr.ai[2] == 1f) alvo.GetGlobalNPC<GeradosNPC>().Sangrar(240, Math.Max(3, pr.damage / 7));
                if (!Main.dedServ) Vfx.Estouro(alvo.Center, cor, 16f, 5, false);
                break;
            case Nuvem:
                if (d != null) alvo.AddBuff(d.Tema.Debuff, 120);
                break;
            case Raio:
                if (d != null) alvo.AddBuff(Estilo.ElementoDe(d.Origem) == Elemento.Agua ? BuffID.Wet : BuffID.Electrified, 180);
                break;
            case Rombo:
                if (d != null && Main.rand.NextBool(2)) alvo.AddBuff(d.Tema.Debuff, 150);
                break;
            case Granada:
                Explodir(e, pr, 1.2f);
                if (d != null) alvo.AddBuff(d.Tema.Debuff, 180);
                break;
            case Runa:
                if (!Main.dedServ) Vfx.Estouro(alvo.Center, cor, 22f, 6, false);
                break;
            case Fantasma:
                global::Ruptura.Content.Cajados.FantasmaChefe.Acertou(e, alvo);
                break;
            default:
                if (PoderMagico.Eh((int)pr.ai[0])) PoderMagico.Acertou(e, alvo, dano);
                break;
        }
    }

    public static bool Bateu(ProjEfeito e, Vector2 velAntiga)
    {
        Projectile pr = e.Projectile;
        if ((int)pr.ai[0] == Granada) { Explodir(e, pr, 1.2f); return false; }
        return true;
    }

    public static void Morreu(ProjEfeito e, int restante) { }

    // ---------------------------------------------------------------- desenho
    public static void Desenhar(ProjEfeito e, Color luz)
    {
        Projectile pr = e.Projectile;
        switch ((int)pr.ai[0])
        {
            case Golpe: DesenharGolpe(e, pr, luz); break;
            case Estocada: DesenharEstocada(e, pr, luz); break;
            case Lamina: DesenharLamina(e, pr); break;
            case Rombo: DesenharRombo(e, pr); break;
            case Presa: DesenharPresa(e, pr, luz); break;
            case Nuvem: DesenharNuvem(e, pr); break;
            case Sigilo: DesenharSigilo(e, pr); break;
            case Raio: DesenharRaio(e, pr); break;
            case Runa: DesenharRuna(e, pr); break;
            case Orbe: DesenharOrbe(e, pr); break;
            case Espectro: DesenharEspectro(e, pr); break;
            case Orbita: DesenharOrbita(e, pr); break;
            case Granada: DesenharGranada(e, pr); break;
            case Queda: DesenharQueda(e, pr); break;
            case Fissura: DesenharFissura(e, pr); break;
            case Fantasma: global::Ruptura.Content.Cajados.FantasmaChefe.Desenhar(e, luz); break;
            default: if (PoderMagico.Eh((int)pr.ai[0])) PoderMagico.Desenhar(e, luz); break;
        }
    }

    // o ícone na mão: o sprite vem na diagonal (cabo embaixo à esquerda, ponta em cima à direita)
    static void DesenharArma(Texture2D t, Vector2 cabo, float ang, float esc, Color cor, int dir)
    {
        bool vira = dir < 0;
        float rot = vira ? ang + 3f * MathHelper.PiOver4 : ang + MathHelper.PiOver4;
        Vector2 origem = vira ? new Vector2(t.Width * 0.86f, t.Height * 0.86f) : new Vector2(t.Width * 0.14f, t.Height * 0.86f);
        Main.EntitySpriteDraw(t, cabo - Main.screenPosition, null, cor, rot, origem, esc, vira ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

    static void DesenharGolpe(ProjEfeito e, Projectile pr, Color luz)
    {
        if (e.EAng == null) return;
        Player p = Dono(pr);
        float prog = Progresso(p);
        Texture2D t = Arte.Icone((int)pr.ai[1]);
        Color cor = Cor(e);
        Color claro = Color.Lerp(cor, Color.White, 0.55f);
        Vector2 c = Cabo(e, pr);
        float L = e.MB * Math.Max(0.5f, e.MC);
        bool fin = (int)pr.ai[2] == 2;
        float m = Mult(e);
        float energia = (fin ? 1.35f : 1.15f) * (m > Regua.Efeito ? 1.25f : 1f);
        // rastro do corte: a meia-lua da cor do item e, por fora, a meia-lua de energia (0.7.2)
        float some = prog > 0.78f ? Math.Max(0f, 1f - (prog - 0.78f) / 0.22f) : 1f;
        if (prog > 0.1f)
            for (int i = 0; i < HistLen - 1; i++)
            {
                float a0 = e.EAng[i], a1 = e.EAng[i + 1];
                if (Math.Abs(a0 - a1) < 0.005f) continue;
                float f = (1f - i / (float)(HistLen - 1)) * some;
                Vector2 d0 = a0.ToRotationVector2(), d1 = a1.ToRotationVector2();
                Vector2 m0 = c + d0 * L * 0.72f, m1 = c + d1 * L * 0.72f;
                Vector2 o0 = c + d0 * L * 0.98f, o1 = c + d1 * L * 0.98f;
                Vector2 x0 = c + d0 * L * energia, x1 = c + d1 * L * energia;
                Vfx.Feixe(Vector2.Lerp(m0, x0, 0.5f), Vector2.Lerp(m1, x1, 0.5f), cor, L * 0.9f * f, (fin ? 0.4f : 0.28f) * f);
                Vfx.Feixe(m0, m1, cor, L * 0.42f * f, (fin ? 0.65f : 0.5f) * f);
                ArteChefe.Linha(o0, o1, claro * (0.85f * f), (fin ? 5f : 3.5f) * f + 1f);
                ArteChefe.Linha(x0, x1, Color.Lerp(claro, Color.White, 0.4f) * (0.6f * f), (fin ? 4f : 2.5f) * f + 1f);
                ArteChefe.Linha(m0, m1, cor * (0.35f * f), L * 0.18f * f);
            }
        // imagens que ficam para trás
        for (int k = 3; k >= 1; k--)
        {
            int i = Math.Min(HistLen - 1, k * 2);
            DesenharArma(t, c, e.EAng[i], e.MEscala * Math.Max(0.5f, e.MC), cor * (0.12f * (4 - k) * some), e.MGiro);
        }
        Color corArma = Color.Lerp(luz, Color.White, 0.35f);
        DesenharArma(t, c, e.EAng[0], e.MEscala * Math.Max(0.5f, e.MC), corArma, e.MGiro);
        if (prog > 0.12f && prog < 0.8f)
            FxTema.Aura(c + e.EAng[0].ToRotationVector2() * L, Vis(e), cor, fin ? 34f : 22f, 0.7f, (int)pr.ai[1]);
    }

    static void DesenharEstocada(ProjEfeito e, Projectile pr, Color luz)
    {
        Texture2D t = Arte.Icone((int)pr.ai[1]);
        Color cor = Cor(e);
        Vector2 mira = e.MA.ToRotationVector2();
        if (Def(e)?.Familia == Familia.Escudo)
        {
            // o escudo vai de frente, inclinado na direção da mira
            Vector2 c = CentroEscudo(e, pr);
            bool vira = e.MGiro < 0;
            float rot = vira ? e.MA - MathHelper.Pi : e.MA;
            if (e.MC > 0.2f) FxTema.Aura(c, Vis(e), cor, 26f * e.MEscala, 0.7f * e.MC, (int)pr.ai[1]);
            Main.EntitySpriteDraw(t, c - Main.screenPosition, null, Color.Lerp(luz, Color.White, 0.3f), rot,
                new Vector2(t.Width, t.Height) * 0.5f, e.MEscala * 1.3f, vira ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
            return;
        }
        Vector2 cabo = pr.Center + mira * (40f * e.MC - e.MB * 0.15f);
        if (e.MC > 0.3f)
        {
            Vector2 ponta = cabo + mira * e.MB;
            Vfx.Feixe(cabo + mira * e.MB * 0.4f, ponta + mira * 10f, cor, 18f * e.MC, 0.45f * e.MC);
            ArteChefe.Linha(cabo + mira * e.MB * 0.5f, ponta + mira * 14f, Color.Lerp(cor, Color.White, 0.6f) * (0.7f * e.MC), 2f);
            Vfx.Glow(ponta, cor, 14f, 0.5f * e.MC);
        }
        DesenharArma(t, cabo, e.MA, e.MEscala, Color.Lerp(luz, Color.White, 0.3f), e.MGiro);
    }

    static void DesenharLamina(ProjEfeito e, Projectile pr)
    {
        Color cor = Cor(e);
        Color claro = Color.Lerp(cor, Color.White, 0.6f);
        float k = Math.Min(1f, pr.timeLeft / 12f) * Math.Min(1f, e.MT / 3f + 0.3f);
        float r = 26f * pr.scale;
        Vector2 frente = pr.rotation.ToRotationVector2();
        Vector2 c = pr.Center - frente * r * 0.5f;
        int n = 10;
        float abre = pr.ai[2] == 2f ? 0.5f : 1.15f;
        for (int i = 0; i < n; i++)
        {
            float f0 = i / (float)n, f1 = (i + 1) / (float)n;
            float a0 = pr.rotation - abre + 2f * abre * f0, a1 = pr.rotation - abre + 2f * abre * f1;
            float meio = 1f - Math.Abs(f0 + f1 - 1f);   // mais grossa no meio
            Vector2 p0 = c + a0.ToRotationVector2() * r, p1 = c + a1.ToRotationVector2() * r;
            Vfx.Feixe(p0, p1, cor, 22f * meio * pr.scale, 0.55f * k);
            ArteChefe.Linha(p0, p1, claro * (0.9f * k), 2f + 3f * meio);
        }
        Vfx.Glow(pr.Center, cor, 22f * pr.scale, 0.35f * k);
    }

    static void DesenharRombo(ProjEfeito e, Projectile pr)
    {
        float p = Math.Min(1f, e.MT / 20f);
        Color cor = Cor(e);
        float r = Math.Max(20f, e.MB);
        Vfx.Glow(pr.Center, cor, r * (0.6f + 0.6f * p), 0.5f * (1f - p));
        Vfx.Tex(Vfx.AnelFinoT, pr.Center, cor, r * 2.4f * (0.3f + p), r * 0.9f * (0.3f + p), 0f, 0.8f * (1f - p));
        FxTema.Aura(pr.Center, Vis(e), cor, r * 0.7f, 0.6f * (1f - p), (int)pr.ai[1]);
    }

    static void DesenharPresa(ProjEfeito e, Projectile pr, Color luz)
    {
        Texture2D t = Arte.Icone((int)pr.ai[1]);
        float esc = 16f / Math.Max(16f, Math.Max(t.Width, t.Height)) * 1.4f;
        float pulso = pr.timeLeft < 60 ? 0.5f + 0.5f * MathF.Sin(pr.timeLeft * 0.5f) : 0f;
        Arte.Desenhar(t, pr.Center, Color.Lerp(luz, Cor(e), pulso), e.MC, esc);
        if (pulso > 0f) Vfx.Glow(pr.Center, Cor(e), 12f, 0.5f * pulso);
    }

    static void DesenharNuvem(ProjEfeito e, Projectile pr)
    {
        Color cor = Cor(e);
        float k = Math.Min(1f, Math.Min(e.MT / 15f, pr.timeLeft / 30f));
        float g = Main.GameUpdateCount * 0.02f;
        float w = pr.width / Vfx.Mult, h = pr.height / Vfx.Mult;
        for (int i = 0; i < 5; i++)
        {
            float a = g + i * 1.26f;
            Vector2 q = pr.Center + new Vector2(MathF.Cos(a) * pr.width * 0.22f, MathF.Sin(a * 1.3f) * pr.height * 0.18f);
            Vfx.Glow(q, cor, w * 0.4f, 0.22f * k);
        }
        Vfx.Tex(Vfx.AnelFinoT, pr.Center, cor, w * 1.25f, h * 1.25f, 0f, 0.25f * k);
        FxTema.Aura(pr.Center, Vis(e), cor, w * 0.3f, 0.5f * k, (int)pr.ai[1]);
    }

    static void DesenharSigilo(ProjEfeito e, Projectile pr)
    {
        Color cor = Cor(e);
        float carga = Math.Min(1f, e.MT / 120f);
        float g = Main.GameUpdateCount;
        float r = 26f + 30f * carga;
        float pulso = carga >= 1f ? 0.85f + 0.15f * MathF.Sin(g * 0.3f) : 1f;
        Vector2 c = pr.Center;
        // dois anéis inclinados que giram em sentidos opostos (um disco visto em perspectiva)
        Vfx.Tex(Vfx.AnelFinoT, c, cor, r * 2.2f, r * 0.8f, 0f, 0.8f * pulso);
        Vfx.Tex(Vfx.AnelFinoT, c, Color.White, r * 1.5f, r * 0.55f, 0f, 0.5f * carga);
        Vfx.Estrela(c, cor, r * 0.55f, g * 0.05f, 0.6f * pulso);
        // runas correndo pela borda, mais claras na frente
        int n = 6;
        for (int i = 0; i < n; i++)
        {
            float a = g * 0.04f + i * MathHelper.TwoPi / n;
            float prof = MathF.Sin(a);
            Vector2 q = c + new Vector2(MathF.Cos(a) * r * 1.1f, prof * r * 0.4f);
            Vfx.Tex(Vfx.LosangoT, q, cor, 10f + 4f * prof, 10f + 4f * prof, 0f, 0.5f + 0.4f * prof);
        }
        Vfx.Glow(c, cor, r * (0.7f + carga), 0.3f + 0.3f * carga);
    }

    static void DesenharRaio(ProjEfeito e, Projectile pr)
    {
        Color cor = Cor(e);
        bool deBaixo = pr.ai[2] == 1f;
        float k = Math.Min(1f, pr.timeLeft / 14f);
        Vector2 baixo = pr.Bottom, alto = deBaixo ? pr.Top - new Vector2(0f, 40f) : pr.Top - new Vector2(0f, 420f);
        if (deBaixo)
        {
            // gêiser: coluna de água que sobe
            Vfx.Feixe(baixo, alto, cor, 46f, 0.7f * k);
            Vfx.Feixe(baixo, alto, Color.White, 16f, 0.6f * k);
        }
        else
        {
            Vfx.Relampago(alto, baixo, cor, 26f * k + 6f, (int)pr.ai[1] + pr.whoAmI * 7, 14, 0.9f * k);
            Vfx.Relampago(alto, baixo, Color.White, 8f, (int)pr.ai[1] + pr.whoAmI * 7, 14, 0.8f * k);
        }
        Vfx.Glow(baixo, cor, 50f, 0.6f * k);
    }

    static void DesenharRuna(ProjEfeito e, Projectile pr)
    {
        Color cor = Cor(e);
        float prof = e.MC;
        float esc = 0.75f + 0.25f * prof;
        float k = 0.55f + 0.45f * prof;
        DefItem d = Def(e);
        int s = d != null ? d.Tema.Projetil(Arte.Hash(d.Id) + 11 + (int)pr.ai[2]) : 0;
        Texture2D t = Arte.Projetil(s);
        Vfx.Glow(pr.Center, cor, 16f * esc, 0.45f * k);
        Vfx.Tex(Vfx.AnelFinoT, pr.Center, cor, 22f * esc, 9f * esc, Main.GameUpdateCount * 0.05f, 0.6f * k);
        Arte.Desenhar(t, pr.Center, Color.White * k, 0f, 0.7f * esc);
    }

    static void DesenharOrbe(ProjEfeito e, Projectile pr)
    {
        Color cor = Cor(e);
        float g = Main.GameUpdateCount;
        Vector2 c = pr.Center;
        Vfx.Glow(c, cor, 30f, 0.55f);
        Vfx.Glow(c, Color.White, 10f, 0.7f);
        // modelo de átomo: três órbitas inclinadas, cada uma com um elétron
        for (int i = 0; i < 3; i++)
        {
            float rot = i * MathHelper.Pi / 3f + g * 0.01f;
            Vfx.Tex(Vfx.AnelFinoT, c, cor, 52f, 16f, rot, 0.55f);
            float a = g * 0.09f + i * 2.1f;
            Vector2 local = new(MathF.Cos(a) * 24f, MathF.Sin(a) * 7f);
            Vector2 q = c + local.RotatedBy(rot);
            Vfx.Glow(q, Color.White, 5f + 2f * MathF.Sin(a), 0.8f);
        }
        if (e.MGiro > 0)
        {
            float k = e.MGiro / 9f;
            Vfx.Relampago(c, e.MP2, cor, 14f * k + 4f, e.MAlvo, 10, 0.9f * k);
            Vfx.Relampago(c, e.MP2, Color.White, 4f, e.MAlvo, 10, 0.8f * k);
            Vfx.Glow(e.MP2, cor, 20f, 0.6f * k);
        }
    }

    static void DesenharEspectro(ProjEfeito e, Projectile pr)
    {
        Color cor = Cor(e);
        DefItem d = Def(e);
        int s = d != null ? d.Tema.Projetil(Arte.Hash(d.Id) + 5) : 0;
        Texture2D t = Arte.Projetil(s);
        float k = Math.Min(1f, pr.timeLeft / 40f) * Math.Min(1f, e.MT / 15f);
        Vfx.Glow(pr.Center, cor, 24f, 0.45f * k);
        SpriteEffects fx = pr.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        for (int i = 3; i >= 1; i--)
        {
            Vector2 q = pr.Center - pr.velocity * i * 1.6f;
            Main.EntitySpriteDraw(t, q - Main.screenPosition, null, cor * (0.15f * (4 - i) * k), pr.rotation, t.Size() / 2f, 1.1f, fx, 0);
        }
        Main.EntitySpriteDraw(t, pr.Center - Main.screenPosition, null, Color.Lerp(cor, Color.White, 0.5f) * (0.85f * k), pr.rotation, t.Size() / 2f, 1.1f, fx, 0);
    }

    static void DesenharOrbita(ProjEfeito e, Projectile pr)
    {
        Color cor = Cor(e);
        int tipo = (int)pr.ai[2] >> 4;
        float prof = e.MC;
        float esc = (tipo == 2 ? 1.25f : 0.8f) * (0.8f + 0.25f * prof);
        float k = 0.45f + 0.55f * (prof * 0.5f + 0.5f);
        DefItem d = Def(e);
        int s = d != null ? d.Tema.Projetil(Arte.Hash(d.Id) + 3 + ((int)pr.ai[2] & 15)) : 0;
        Texture2D t = Arte.Projetil(s);
        Vfx.Glow(pr.Center, cor, (tipo == 2 ? 26f : 14f) * esc, 0.4f * k);
        if (tipo == 2) Vfx.Tex(Vfx.AnelFinoT, pr.Center, cor, 40f, 14f, 0f, 0.5f * k);
        float rot = ArteChefe.EmPe(s) ? 0f : pr.rotation + MathHelper.PiOver2 + ArteChefe.Giro(s);
        Arte.Desenhar(t, pr.Center, Color.Lerp(Color.Gray, Color.White, k), rot, esc);
    }

    static void DesenharGranada(ProjEfeito e, Projectile pr)
    {
        Color cor = Cor(e);
        Vfx.Feixe(pr.Center - pr.velocity * 2.5f, pr.Center, cor, 10f, 0.6f);
        Vfx.Glow(pr.Center, cor, 12f, 0.7f);
        Vfx.Glow(pr.Center, Color.White, 5f, 0.9f);
    }

    static void DesenharQueda(ProjEfeito e, Projectile pr)
    {
        Color cor = Cor(e);
        DefItem d = Def(e);
        int s = d != null ? d.Tema.Projetil(Arte.Hash(d.Id) + 9) : 0;
        Texture2D t = Arte.Projetil(s);
        float esc = 1.3f + pr.ai[2] / 120f;
        Vfx.Feixe(pr.Center - pr.velocity * 5f, pr.Center, cor, 26f * esc, 0.5f);
        Vfx.Glow(pr.Center, cor, 30f * esc, 0.5f);
        Arte.Desenhar(t, pr.Center, Color.White, pr.rotation, esc);
    }
}
