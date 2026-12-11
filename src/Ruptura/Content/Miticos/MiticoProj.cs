using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Common.Players;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Miticos;

// Modos do ProjEfeito usados pelos itens míticos. ai[0] = modo, ai[1] = número do item, ai[2] = parâmetro.
public static class MP
{
    public const int Placa = 100, Seguro = 101, Marca = 102, Bala = 103, Parada = 104, Bolha = 105, Parede = 106, Sentinela = 107,
        Anel = 108, Linha = 109, Queda = 110, Serpente = 111, Rolo = 112, Fio = 113, Poco = 114, Nuvem = 115, Ovo = 116, Soco = 117;
}

// Os ataques dos itens míticos. Tudo roda dentro do ProjEfeito (nenhum tipo novo de projétil): cada modo é um
// comportamento, e o número do item decide os detalhes. Os sprites ficam em Content/Miticos/Efeitos.
public static class MiticoProj
{
    public static Texture2D E(string nome) =>
        ModContent.Request<Texture2D>("Ruptura/Content/Miticos/Efeitos/" + nome, AssetRequestMode.ImmediateLoad).Value;

    // 0.7.2: os tiros míticos são desenhados 2x maiores (ProjEfeito liga isto só enquanto desenha um mítico)
    public static float EscalaSprite = 1f;

    public static void Sprite(Texture2D t, Vector2 mundo, Color cor, float rot, float escala, SpriteEffects fx = SpriteEffects.None, int quadros = 1, int q = 0)
    {
        escala *= EscalaSprite;
        int a = t.Height / Math.Max(1, quadros);
        Rectangle r = new Rectangle(0, a * (q % Math.Max(1, quadros)), t.Width, a);
        Main.EntitySpriteDraw(t, mundo - Main.screenPosition, r, cor, rot, new Vector2(t.Width / 2f, a / 2f), escala, fx, 0);
    }

    static Color Luz(Color luz, float k = 0.5f) => Color.Lerp(luz, Color.White, k);

    static float Girar(float de, float para, float max)
    {
        float dif = MathHelper.WrapAngle(para - de);
        return de + Math.Clamp(dif, -max, max);
    }

    public static float DistRet(Vector2 c, Rectangle r)
    {
        float dx = Math.Max(Math.Max(r.Left - c.X, 0f), c.X - r.Right);
        float dy = Math.Max(Math.Max(r.Top - c.Y, 0f), c.Y - r.Bottom);
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    // até onde um raio vai antes de bater em bloco
    public static Vector2 FimDoRaio(Vector2 de, Vector2 dir, float max)
    {
        for (float k = 16f; k < max; k += 16f)
        {
            Vector2 pt = de + dir * k;
            if (Collision.SolidCollision(pt - new Vector2(4f, 4f), 8, 8)) return pt;
        }
        return de + dir * max;
    }

    static NPC Npc(int i) => i >= 0 && i < Main.maxNPCs ? Main.npc[i] : default;
    static bool Vivo(NPC n) => !n.IsNull && n.active && n.life > 0;

    // ================================================================== nascer
    public static void Nascer(ProjEfeito e)
    {
        if (e.MInit) return;
        e.MInit = true;
        Projectile pr = e.Projectile;
        DefMitico d = Miticos.Def((int)pr.ai[1]);
        if (d == null) { pr.Kill(); return; }
        int num = d.Num;
        Vector2 centro = pr.Center;
        pr.localNPCHitCooldown = 20;
        switch ((int)pr.ai[0])
        {
            case MP.Placa:
                pr.Resize(20, 20); pr.timeLeft = 600; e.MA = pr.ai[2];
                break;
            case MP.Seguro:
                pr.timeLeft = 3600;
                if (num == 1) { pr.Resize(26, 26); pr.localNPCHitCooldown = 10; }
                else if (num == 51) { pr.Resize(40, 40); pr.localNPCHitCooldown = 20; }
                else { pr.Resize(16, 16); pr.localNPCHitCooldown = 6; e.MB = pr.velocity.ToRotation(); }
                break;
            case MP.Marca:
                pr.friendly = false;
                e.MAlvo = (int)pr.ai[2];
                pr.timeLeft = num switch { 3 => 300, 15 => 360, 24 => 300, 33 => 240, _ => 180 };
                break;
            case MP.Bala:
                CfgBala(e, pr, d, (int)pr.ai[2]);
                break;
            case MP.Parada:
                pr.Resize(14, 14); pr.timeLeft = 700; pr.tileCollide = true; pr.localNPCHitCooldown = 30;
                break;
            case MP.Bolha:
                pr.friendly = false; pr.timeLeft = 240;
                break;
            case MP.Parede:
                if (num == 14) { pr.Resize(28, 96); pr.timeLeft = 120; }
                else { pr.Resize(22, 64); pr.timeLeft = 50; pr.localNPCHitCooldown = -1; }
                pr.position = new Vector2(centro.X - pr.width / 2f, centro.Y - pr.height);
                break;
            case MP.Sentinela:
                pr.friendly = false; pr.Resize(20, 24);
                pr.timeLeft = num switch { 16 => 600, 30 => 480, 37 => 600, 45 => 480, _ => 1200 };
                e.MT = Main.rand.Next(20);
                break;
            case MP.Anel:
                pr.timeLeft = 22; pr.localNPCHitCooldown = -1; e.MA = Math.Max(40f, pr.ai[2]);
                break;
            case MP.Linha:
                e.MP1 = centro; e.MP2 = centro + pr.velocity; pr.velocity = Vector2.Zero;
                pr.timeLeft = num is 78 or 81 ? 180 : 14;
                pr.localNPCHitCooldown = num is 78 or 81 ? 30 : -1;
                if (num == 54) MontarPrisma(e, pr, d);
                break;
            case MP.Queda:
                pr.friendly = false; pr.Resize(40, 40); pr.timeLeft = 150; e.MA = pr.ai[2];
                break;
            case MP.Serpente:
                pr.Resize(14, 14); pr.timeLeft = 240; pr.localNPCHitCooldown = -1; e.MVisto = new List<int>(); e.MPts = new List<Vector2>();
                break;
            case MP.Rolo:
                pr.Resize(24, 24); pr.timeLeft = 480; pr.tileCollide = true; pr.localNPCHitCooldown = 12;
                e.MB = pr.velocity.X >= 0f ? 1f : -1f;
                break;
            case MP.Fio:
                pr.friendly = false; pr.timeLeft = 10;
                break;
            case MP.Poco:
                pr.friendly = false; pr.timeLeft = num == 66 ? 300 : 50;
                break;
            case MP.Nuvem:
                pr.Resize(56, 56); pr.timeLeft = 240; e.MA = Main.rand.NextFloat(MathHelper.TwoPi);
                break;
            case MP.Ovo:
                pr.friendly = false; pr.timeLeft = 45; e.MAlvo = (int)pr.ai[2];
                break;
            case MP.Soco:
            {
                // Punho do Colosso: estocada de espada curta. ai[2] = tamanho do punho (1 a 3)
                int tam = Math.Clamp((int)pr.ai[2], 1, 3);
                e.MEscala = tam == 3 ? 1.9f : tam == 2 ? 1.5f : 1.15f;
                int ld = (int)(28f * e.MEscala);
                pr.Resize(ld, ld);
                e.MA = Math.Clamp(Main.player[pr.owner].itemAnimationMax, 10, 60);
                pr.timeLeft = (int)e.MA;
                pr.localNPCHitCooldown = -1;
                pr.ownerHitCheck = true;
                break;
            }
        }
    }

    static void CfgBala(ProjEfeito e, Projectile pr, DefMitico d, int sub)
    {
        int lado = 12, pen = 1, vida = 150;
        bool tile = true;
        e.MTex = "caco";
        switch (d.Num)
        {
            case 3: e.MTex = "chama_cera"; e.MGrav = 0.04f; e.MGiro = 2; break;
            case 10: e.MTex = "besouro"; e.MHoming = 0.09f; vida = 160; e.MQuadros = 2; break;
            case 15: e.MTex = "pavio"; e.MGiro = 2; break;
            case 16: e.MTex = "chama_fantasma"; pen = 2; e.MGiro = 2; if (sub == 1) e.MHoming = 0.05f; break;
            case 20: e.MTex = "crescente"; lado = 22; pen = -1; tile = false; vida = 84; break;
            case 24: e.MTex = "arpao"; lado = 14; vida = 80; break;
            case 30: case 32: e.MTex = "caco"; pen = 2; e.MGiro = 1; break;
            case 33: e.MTex = "chave_luz"; break;
            case 36: case 77:
                e.MTex = sub == 0 ? "goela_fogo" : sub == 1 ? "goela_gelo" : "goela_raio";
                if (d.Num == 77) e.MHoming = 0.05f;
                break;
            case 37: e.MTex = "goela_fogo"; break;
            case 39: e.MTex = "agulha_fundida"; pen = 3; vida = 70; break;
            case 41: e.MTex = "gota"; e.MGrav = 0.3f; vida = 120; break;
            case 43:
                if (sub == 0) { e.MTex = "bola_maldita"; e.MGiro = 1; }
                else { e.MTex = "icor"; e.MGrav = 0.1f; pen = 2; }
                break;
            case 45: e.MTex = "esporo"; e.MGiro = 1; break;
            case 48: e.MTex = "pena"; vida = 60; break;
            case 49: e.MTex = "nota_fenda"; e.MGiro = 2; pen = 2; break;
            case 50: e.MTex = "pena"; tile = false; pen = 2; vida = 90; e.MA = pr.ai[2]; break;
            case 52: e.MTex = "devora_luz"; e.MGiro = 1; break;
            case 59: e.MTex = "lasca"; vida = 90; pr.extraUpdates = 1; break;
            case 60: case 62:
                if (sub == 1) { e.MTex = "corrente_bala"; lado = 28; pen = 4; e.MGiro = 1; }
                else { e.MTex = "bala_fantasma"; lado = 14; e.MGrav = 0.05f; e.MGiro = 1; }
                break;
            case 65: e.MTex = "dente"; pen = 2; e.MGiro = 1; break;
            case 66: e.MTex = "estrelinha"; e.MHoming = 0.12f; pen = 2; tile = false; e.MGiro = 1; break;
            case 68: e.MTex = "cometa"; lado = 14; pen = -1; tile = false; vida = 300; break;
            case 72: e.MTex = "corte"; lado = 26; pen = 3; tile = false; vida = 26; break;
            case 73: e.MTex = "fuso"; break;
            case 82: e.MTex = "no"; lado = 14; pen = -1; tile = false; vida = 240; e.MGiro = 1; e.MVisto = new List<int>(); break;
        }
        pr.Resize(lado, lado);
        pr.penetrate = pen;
        pr.timeLeft = vida;
        pr.tileCollide = tile;
        pr.localNPCHitCooldown = d.Num == 20 ? 20 : -1;
    }

    // Prisma Vivo: o raio vai até o primeiro inimigo (ou a parede) e ali se parte em dois, por dois níveis
    static void MontarPrisma(ProjEfeito e, Projectile pr, DefMitico d)
    {
        int nivel = (int)pr.ai[2];
        Vector2 a = e.MP1, dir = (e.MP2 - e.MP1).SafeNormalize(Vector2.UnitX);
        float max = (e.MP2 - e.MP1).Length();
        Vector2 fim = FimDoRaio(a, dir, max);
        float melhor = (fim - a).Length();
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy()) continue;
            float t = 0f;
            if (Collision.CheckAABBvLineCollision(n.position, n.Size, a, fim, 10f, ref t) && t > 24f && t < melhor) melhor = t;
        }
        e.MP2 = a + dir * melhor;
        if (nivel >= 2 || pr.owner != Main.myPlayer) return;
        Player p = Main.player[pr.owner];
        for (int s = -1; s <= 1; s += 2)
        {
            Vector2 d2 = dir.RotatedBy(0.55f * s);
            Poderes.Proj(p, d, MP.Linha, e.MP2 + d2 * 20f, d2 * (nivel == 0 ? 300f : 200f), (int)(pr.damage * 0.7f), 1f, nivel + 1);
        }
    }

    // ================================================================== IA
    public static void AI(ProjEfeito e)
    {
        Nascer(e);
        Projectile pr = e.Projectile;
        DefMitico d = Miticos.Def((int)pr.ai[1]);
        if (d == null) { pr.Kill(); return; }
        Player p = Main.player[pr.owner];
        bool meu = pr.owner == Main.myPlayer;
        e.MT++;
        switch ((int)pr.ai[0])
        {
            case MP.Placa:
            {
                if (!p.active || p.dead) { pr.Kill(); return; }
                float ang = e.MT * 0.09f + e.MA;
                pr.Center = p.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 52f;
                pr.rotation = ang + MathHelper.PiOver2;
                break;
            }
            case MP.Seguro: AISeguro(e, pr, p, d, meu); break;
            case MP.Marca: AIMarca(e, pr, p, d, meu); break;
            case MP.Bala: AIBala(e, pr, p, d, meu); break;
            case MP.Parada: AIParada(e, pr, p, d, meu); break;
            case MP.Bolha:
            {
                const float raio = 120f;
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (n.friendly || n.dontTakeDamage || Vector2.Distance(n.Center, pr.Center) > raio + n.width * 0.5f) continue;
                    if (n.boss) n.GetGlobalNPC<MiticosNPC>().Lentidao(3, 0.6f);
                    else
                    {
                        GeradosNPC g = n.GetGlobalNPC<GeradosNPC>();
                        g.Parado = Math.Max(g.Parado, 2);
                    }
                    if (meu && e.MT % 30 == 0) Poderes.Ferir(p, n, pr.damage);
                }
                foreach (Projectile q in Main.ActiveProjectiles)
                    if (Poderes.Elegivel(q) && Vector2.Distance(q.Center, pr.Center) < raio) q.position -= q.velocity * 0.7f;
                if (e.MT % 6 == 0) Vfx.Soltar(Vfx.PGlow, pr.Center + Main.rand.NextVector2Circular(raio, raio), Vector2.Zero, d.Cor, 10f, 30);
                Lighting.AddLight(pr.Center, d.Cor.ToVector3() * 0.6f);
                break;
            }
            case MP.Parede:
                if (d.Num == 14)
                {
                    // barra projéteis fracos
                    foreach (Projectile q in Main.ActiveProjectiles)
                        if (Poderes.Elegivel(q) && q.damage <= 60 && pr.Hitbox.Intersects(q.Hitbox))
                        {
                            Vfx.Estouro(q.Center, d.Cor, 18f, 5, false);
                            q.Kill();
                        }
                    if (e.MT % 3 == 0)
                        Vfx.Soltar(Vfx.PFaisca, pr.Bottom + new Vector2(Main.rand.NextFloat(-12f, 12f), 0f), new Vector2(0f, -4f), d.Cor, 14f, 20, 0f, 0.96f);
                }
                else if (e.MT == 1)
                {
                    SoundEngine.PlaySound(SoundID.Item70, pr.Center);
                    Vfx.Estouro(pr.Bottom, d.Cor, 26f, 6);
                }
                break;
            case MP.Sentinela: AISentinela(e, pr, p, d, meu); break;
            case MP.Anel:
            {
                float k = Math.Min(1f, e.MT / 14f);
                e.MB = e.MA * (1f - (1f - k) * (1f - k));
                if (e.MT == 1) Vfx.Choque(pr.Center, d.Cor, e.MA, 20, 2);
                break;
            }
            case MP.Linha:
                if (d.Num is 78 or 81 && e.MT == 10) pr.damage = Math.Max(1, (int)(pr.damage * 0.35f));
                if (e.MT == 1 && d.Num is 27 or 54) SoundEngine.PlaySound(SoundID.Item72, e.MP1);
                Lighting.AddLight(Vector2.Lerp(e.MP1, e.MP2, 0.5f), d.Cor.ToVector3() * 0.5f);
                break;
            case MP.Queda:
            {
                pr.velocity = new Vector2(0f, 18f);
                pr.rotation += 0.03f;
                Vfx.Soltar(Vfx.PGlow, pr.Center - new Vector2(0f, 20f), new Vector2(0f, -2f), d.Cor, 36f, 14);
                if (pr.Center.Y >= e.MA || (e.MT > 6 && Collision.SolidCollision(pr.position, pr.width, pr.height)))
                {
                    if (meu) Poderes.Explodir(p, d, pr.Center, 150f, pr.damage, d.Cor);
                    Vfx.Choque(pr.Center, Color.White, 260f, 30, 3);
                    Vfx.Clarao(d.Cor, 0.35f);
                    SoundEngine.PlaySound(SoundID.Item62, pr.Center);
                    pr.Kill();
                }
                break;
            }
            case MP.Serpente:
            {
                NPC alvo = default;
                float melhor = 520f;
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (!n.CanBeChasedBy() || e.MVisto.Contains(n.whoAmI)) continue;
                    float dist = Vector2.Distance(n.Center, pr.Center);
                    if (dist < melhor) { melhor = dist; alvo = n; }
                }
                if (!alvo.IsNull)
                    pr.velocity = Vector2.Lerp(pr.velocity, (alvo.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 15f, 0.22f);
                else if (e.MVisto.Count > 0 && pr.timeLeft > 20) pr.timeLeft = 20;
                // o corpo ondula atrás da cabeça
                pr.velocity = pr.velocity.RotatedBy(MathF.Sin(e.MT * 0.5f) * 0.05f);
                pr.rotation = pr.velocity.ToRotation();
                e.MPts.Insert(0, pr.Center);
                if (e.MPts.Count > 14) e.MPts.RemoveAt(e.MPts.Count - 1);
                break;
            }
            case MP.Rolo: AIRolo(e, pr, p, d); break;
            case MP.Fio:
            {
                bool ha = false;
                foreach (NPC n in Main.ActiveNPCs)
                    if (n.GetGlobalNPC<MiticosNPC>().Teia > 0) { ha = true; break; }
                if (ha) pr.timeLeft = 3;
                pr.Center = p.Center;
                break;
            }
            case MP.Poco: AIPoco(e, pr, p, d, meu); break;
            case MP.Nuvem:
                pr.velocity *= 0.95f;
                pr.rotation += 0.01f;
                if (e.MT % 5 == 0)
                    Vfx.Soltar(Vfx.PFumaca, pr.Center + Main.rand.NextVector2Circular(22f, 22f), Main.rand.NextVector2Circular(0.6f, 0.6f), d.Cor * 0.4f, 34f, 40, 0.3f, 0.97f);
                if (Main.rand.NextBool(4))
                    Dust.NewDustDirect(pr.position, pr.width, pr.height, DustID.GlowingMushroom, 0, -0.4f, 120, default, 0.9f).noGravity = true;
                break;
            case MP.Ovo:
            {
                NPC n = Npc(e.MAlvo);
                if (Vivo(n)) pr.Center = n.Center;
                if (e.MT % 8 == 0) Vfx.Soltar(Vfx.PAnelFino, pr.Center, Vector2.Zero, d.Cor, 40f - e.MT * 0.6f, 8);
                break;
            }
            case MP.Soco:
            {
                if (!p.active || p.dead) { pr.Kill(); return; }
                Vector2 dir = pr.velocity.SafeNormalize(Vector2.UnitX * p.direction);
                float t = Math.Clamp(e.MT / Math.Max(6f, e.MA), 0f, 1f);
                // sai depressa e recolhe devagar, como a estocada de uma espada curta
                float k = t < 0.3f ? t / 0.3f : 1f - (t - 0.3f) / 0.7f;
                k = MathF.Sin(Math.Clamp(k, 0f, 1f) * MathHelper.PiOver2);
                e.MB = k;
                pr.Center = p.MountedCenter + dir * (12f + (30f + 20f * e.MEscala) * k) - pr.velocity;
                pr.rotation = dir.ToRotation();
                p.heldProj = pr.whoAmI;
                p.ChangeDir(dir.X >= 0f ? 1 : -1);
                p.itemRotation = MathF.Atan2(dir.Y * p.direction, dir.X * p.direction);
                if (t < 0.4f && Main.rand.NextBool(2))
                    Dust.NewDustPerfect(pr.Center + dir * 10f + Main.rand.NextVector2Circular(8f, 8f), DustID.Stone, -dir * Main.rand.NextFloat(1f, 3f), 100, default, 1.1f).noGravity = true;
                break;
            }
        }
    }

    // ---- projéteis seguros na mão (canalizados): Broca, Coroa do Sol Negro, Olho Verdadeiro
    static void AISeguro(ProjEfeito e, Projectile pr, Player p, DefMitico d, bool meu)
    {
        if (e.MEstado == 1) { pr.velocity = Vector2.Zero; return; }
        bool solta = !p.active || p.dead || !p.channel || Miticos.DoItem(p.HeldItem) != d;
        if (!solta && d.Grupo == Grupo.Mago && meu && e.MT % (d.Num == 69 ? 12 : 20) == 0 && !p.CheckMana(d.Custo, true)) solta = true;
        if (solta)
        {
            if (d.Num == 51)
            {
                if (e.MA >= 1f && meu)
                {
                    // supernova: o sol cheio estoura
                    Poderes.Proj(p, d, MP.Anel, pr.Center, Vector2.Zero, pr.damage * 12, 6f, 260f);
                    Vfx.Clarao(d.Cor, 0.5f);
                    SoundEngine.PlaySound(SoundID.Item74, pr.Center);
                }
                e.MEstado = 1; pr.timeLeft = 14; pr.friendly = false;
                return;
            }
            pr.Kill();
            return;
        }
        pr.timeLeft = 3;
        p.itemTime = p.itemAnimation = 2;
        p.heldProj = pr.whoAmI;
        if (meu)
        {
            Vector2 mira = (Main.MouseWorld - p.MountedCenter).SafeNormalize(Vector2.UnitX * p.direction);
            if (Vector2.DistanceSquared(mira, pr.velocity) > 0.0004f) { pr.velocity = mira; pr.netUpdate = true; }
        }
        Vector2 dir = pr.velocity.SafeNormalize(Vector2.UnitX * p.direction);
        p.ChangeDir(dir.X >= 0f ? 1 : -1);
        p.itemRotation = MathF.Atan2(dir.Y * p.direction, dir.X * p.direction);
        switch (d.Num)
        {
            case 1:
                pr.Center = p.MountedCenter + dir * 30f - pr.velocity;
                pr.rotation = dir.ToRotation();
                if (e.MT % 18 == 1) SoundEngine.PlaySound(SoundID.Item22, pr.Center);
                if (Main.rand.NextBool(3))
                    Dust.NewDustPerfect(pr.Center + dir * 14f, DustID.Iron, dir.RotatedByRandom(0.8f) * Main.rand.NextFloat(1f, 3f), 80, default, 0.9f).noGravity = true;
                break;
            case 51:
            {
                Vector2 alvo = p.MountedCenter + new Vector2(0f, -110f) + dir * 40f;
                pr.Center = Vector2.Lerp(pr.Center, alvo, 0.2f) - pr.velocity;
                e.MA = Math.Min(1f, e.MA + 1f / 150f);
                e.MB = 20f + 60f * e.MA;
                Vfx.Carga(pr.Center, d.Cor, e.MB + 50f, 1);
                if (e.MA >= 1f && e.MT % 30 == 0) Vfx.Choque(pr.Center, d.Cor, e.MB + 30f, 16);
                Lighting.AddLight(pr.Center, d.Cor.ToVector3() * (0.5f + e.MA));
                break;
            }
            default:   // 69: o olho paira sobre a cabeça e o raio vira devagar até a mira
            {
                pr.Center = p.MountedCenter + new Vector2(0f, -52f) - pr.velocity;
                Vector2 olho = p.MountedCenter + new Vector2(0f, -52f);
                Vector2 paraMira = meu ? Main.MouseWorld - olho : dir;
                e.MB = Girar(e.MB, paraMira.ToRotation(), 0.045f);
                Vector2 dr = e.MB.ToRotationVector2();
                e.MP1 = olho + dr * 12f;
                e.MP2 = FimDoRaio(e.MP1, dr, 900f);
                if (e.MT % 20 == 1) SoundEngine.PlaySound(SoundID.Item15, olho);
                if (e.MT % 2 == 0) Vfx.Soltar(Vfx.PFaisca, e.MP2, Main.rand.NextVector2Circular(4f, 4f), d.Cor, 16f, 14);
                Lighting.AddLight(e.MP2, d.Cor.ToVector3() * 0.8f);
                break;
            }
        }
    }

    // ---- marcas presas a um inimigo: vela, pavio, corda do arpão, gaiola, elo da corrente
    static void AIMarca(ProjEfeito e, Projectile pr, Player p, DefMitico d, bool meu)
    {
        NPC n = Npc(e.MAlvo);
        if (!Vivo(n)) { pr.Kill(); return; }
        pr.Center = n.Center;
        pr.velocity = Vector2.Zero;
        MiticosNPC mn = n.GetGlobalNPC<MiticosNPC>();
        switch (d.Num)
        {
            case 3:   // Vela que Não Apaga: as mariposas vêm à chama
                Lighting.AddLight(n.Top, 1f, 0.75f, 0.35f);
                if (e.MT % 30 == 0)
                {
                    if (meu) Poderes.Ferir(p, n, pr.damage);
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 de = n.Center + Main.rand.NextVector2CircularEdge(70f, 70f);
                        Vfx.Soltar(Vfx.PFaisca, de, (n.Center - de) / 12f, new Color(255, 220, 160), 12f, 12, 0f, 1f);
                    }
                }
                break;
            case 15:  // Pavio Eterno
                Lighting.AddLight(n.Top, 1f, 0.6f, 0.25f);
                if (n.boss) mn.Ampliar(3, 0.12f);
                else if (e.MT % 60 == 1) n.AddBuff(BuffID.Confused, 90);
                if (e.MT % 30 == 0 && meu) Poderes.Ferir(p, n, pr.damage);
                if (e.MT % 4 == 0) Vfx.Labareda(n.Top - new Vector2(0f, 10f), new Vector2(0f, -1f), d.Cor, 10f);
                break;
            case 24:  // Arpão do Titereiro
            {
                MiticosPlayer mp = p.GetModPlayer<MiticosPlayer>();
                mp.CordasCont++;
                float dist = Vector2.Distance(n.Center, p.Center);
                if (dist > 900f) { pr.Kill(); return; }
                if (!n.boss && n.knockBackResist > 0f && dist > 110f)
                    n.velocity = Vector2.Lerp(n.velocity, (p.Center - n.Center).SafeNormalize(Vector2.Zero) * 5f, 0.08f);
                if (e.MT % 20 == 0 && meu) Poderes.Ferir(p, n, pr.damage);
                break;
            }
            case 33:  // Gaiola de Luz
                mn.Gaiola = 3;
                e.MA = mn.Acumulado;
                if (n.boss) { mn.Lentidao(3, 0.2f); }
                else
                {
                    GeradosNPC g = n.GetGlobalNPC<GeradosNPC>();
                    g.Parado = Math.Max(g.Parado, 2);
                }
                mn.Ampliar(3, 0.2f);
                Lighting.AddLight(n.Center, d.Cor.ToVector3() * 0.7f);
                break;
            case 34:  // Corrente do Carcereiro: o elo com o segundo inimigo
            {
                NPC outro = Npc(mn.Elo);
                if (!Vivo(outro) || mn.EloT <= 0) { pr.Kill(); return; }
                e.MP1 = outro.Center;
                break;
            }
        }
    }

    // ---- disparos
    static void AIBala(ProjEfeito e, Projectile pr, Player p, DefMitico d, bool meu)
    {
        int num = d.Num, sub = (int)pr.ai[2];
        if (e.MGrav != 0f) pr.velocity.Y = Math.Min(pr.velocity.Y + e.MGrav, 16f);
        if (e.MHoming > 0f && e.MT > 6)
        {
            NPC alvo = Motor.MaisPerto(pr.Center, 520f, -1);
            if (!alvo.IsNull)
                pr.velocity = Vector2.Lerp(pr.velocity, (alvo.Center - pr.Center).SafeNormalize(Vector2.Zero) * Math.Max(9f, pr.velocity.Length()), e.MHoming);
        }
        switch (num)
        {
            case 20:  // Eco Submerso: o som vai e volta
                if (e.MT == 42) { pr.velocity = -pr.velocity; pr.ResetLocalNPCHitImmunity(); Vfx.Choque(pr.Center, d.Cor, 40f, 14); }
                if (e.MT % 6 == 0) Vfx.Soltar(Vfx.PAnelFino, pr.Center, -pr.velocity * 0.1f, d.Cor, 18f * e.MEscala, 12, 1.5f);
                break;
            case 49:  // Canto para o Outro Lado: metade das notas some e reaparece atrás do alvo
                if (sub == 1 && e.MT == 10)
                {
                    Vector2 dir = pr.velocity.SafeNormalize(Vector2.UnitX);
                    NPC alvo = Motor.MaisPerto(pr.Center + dir * 160f, 460f, -1);
                    if (!alvo.IsNull)
                    {
                        Vfx.Soltar(Vfx.PAnelFino, pr.Center, Vector2.Zero, d.Cor, 60f, 14, -4f);
                        pr.Center = alvo.Center + dir * 120f;
                        pr.velocity = -pr.velocity;
                        Vfx.Soltar(Vfx.PAnelFino, pr.Center, Vector2.Zero, d.Cor, 10f, 14, 4f);
                        Vfx.Estrela(pr.Center, Color.White, 16f);
                    }
                }
                break;
            case 50:
                if (pr.Center.Y > e.MA) pr.tileCollide = true;
                break;
            case 68:  // Cauda de Cometa
                AICometa(e, pr, d);
                return;
            case 72:  // Tesoura da Irmã: os dois cortes se cruzam
                if (e.MT <= 10) pr.velocity = pr.velocity.RotatedBy(-0.07f * pr.ai[2]);
                break;
            case 82:  // O Nó: depois do primeiro inimigo, pula para o seguinte
                if (e.MVisto.Count > 0)
                {
                    NPC alvo = default;
                    float melhor = 380f;
                    foreach (NPC n in Main.ActiveNPCs)
                    {
                        if (!n.CanBeChasedBy() || e.MVisto.Contains(n.whoAmI)) continue;
                        float dist = Vector2.Distance(n.Center, pr.Center);
                        if (dist < melhor) { melhor = dist; alvo = n; }
                    }
                    if (alvo.IsNull) { pr.Kill(); return; }
                    pr.velocity = Vector2.Lerp(pr.velocity, (alvo.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 16f, 0.3f);
                }
                break;
        }
        pr.rotation = e.MGiro == 1 ? pr.rotation + 0.3f * (pr.velocity.X >= 0f ? 1f : -1f) : e.MGiro == 2 ? 0f : pr.velocity.ToRotation();
        if (e.MT % 4 == 0) Vfx.Soltar(Vfx.PGlow, pr.Center, -pr.velocity * 0.05f, CorDaBala(d, sub), pr.width * 1.1f, 10);
        Lighting.AddLight(pr.Center, CorDaBala(d, sub).ToVector3() * 0.4f);
    }

    static Color CorDaBala(DefMitico d, int sub)
    {
        if (d.Num is 36 or 77 or 37) return sub == 1 ? Vfx.Gelo : sub == 2 ? Vfx.Raio : Vfx.Fogo;
        if (d.Num == 43) return sub == 0 ? new Color(150, 255, 90) : new Color(255, 215, 90);
        return d.Cor;
    }

    // dá uma volta no inimigo acertado e se lança no seguinte, mais forte
    static void AICometa(ProjEfeito e, Projectile pr, DefMitico d)
    {
        if (e.MEstado == 1)
        {
            NPC n = Npc(e.MAlvo);
            if (!Vivo(n)) { e.MEstado = 2; e.MB = 0f; }
            else
            {
                e.MB += MathHelper.TwoPi / 44f;
                Vector2 novo = n.Center + (e.MA + e.MB).ToRotationVector2() * 58f;
                pr.velocity = novo - pr.Center;
                if (e.MB >= MathHelper.TwoPi)
                {
                    // estilingue: sai na direção do próximo inimigo
                    NPC prox = Motor.MaisPerto(pr.Center, 600f, n.whoAmI);
                    Vector2 dir = !prox.IsNull ? (prox.Center - pr.Center).SafeNormalize(Vector2.UnitX) : pr.velocity.SafeNormalize(Vector2.UnitX);
                    pr.velocity = dir * 20f;
                    pr.damage = (int)(pr.damage * 1.5f);
                    e.MEstado = 2;
                    e.MC++;
                    pr.ResetLocalNPCHitImmunity();
                    pr.timeLeft = Math.Max(pr.timeLeft, 90);
                    SoundEngine.PlaySound(SoundID.Item9, pr.Center);
                }
            }
        }
        pr.rotation = pr.velocity.ToRotation();
        if (e.MT % 2 == 0) Vfx.Soltar(Vfx.PGlow, pr.Center, -pr.velocity * 0.1f, d.Cor, 16f, 14);
        if (e.MT % 3 == 0) Vfx.Soltar(Vfx.PFaisca, pr.Center, -pr.velocity * 0.3f + Main.rand.NextVector2Circular(1f, 1f), Color.White, 10f, 12);
        Lighting.AddLight(pr.Center, d.Cor.ToVector3() * 0.6f);
    }

    // ---- Ampulheta de Maré: a faca para no ar; na sexta, todas disparam juntas
    static void AIParada(ProjEfeito e, Projectile pr, Player p, DefMitico d, bool meu)
    {
        switch (e.MEstado)
        {
            case 0:
                pr.velocity *= 0.9f;
                pr.rotation += 0.35f * (pr.velocity.X >= 0f ? 1f : -1f);
                if (e.MT >= 18) Parar(e, pr, p, meu);
                break;
            case 1:
                pr.velocity = Vector2.Zero;
                pr.rotation = MathHelper.PiOver4 + MathF.Sin(e.MT * 0.08f) * 0.1f;
                if (e.MT > 500 && meu) Soltar(e, pr, 0);
                break;
            default:
                pr.rotation = pr.velocity.ToRotation() + MathHelper.PiOver4;
                if (e.MT % 3 == 0) Vfx.Soltar(Vfx.PGlow, pr.Center, Vector2.Zero, d.Cor, 12f, 10);
                break;
        }
    }

    static void Parar(ProjEfeito e, Projectile pr, Player p, bool meu)
    {
        e.MEstado = 1;
        pr.velocity = Vector2.Zero;
        pr.tileCollide = false;
        pr.penetrate = -1;
        if (!meu) return;
        var paradas = new List<ProjEfeito>();
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == pr.owner && q.ModProjectile is ProjEfeito o && (int)q.ai[0] == MP.Parada && o.MEstado == 1) paradas.Add(o);
        if (paradas.Count < 6) return;
        foreach (ProjEfeito o in paradas) Soltar(o, o.Projectile, paradas.Count);
        SoundEngine.PlaySound(SoundID.Item28, p.Center);
    }

    static void Soltar(ProjEfeito e, Projectile pr, int juntas)
    {
        e.MEstado = 2;
        NPC alvo = pr.owner == Main.myPlayer ? Motor.MaisPerto(Main.MouseWorld, 360f, -1) : default;
        if (alvo.IsNull) alvo = Motor.MaisPerto(pr.Center, 640f, -1);
        Vector2 para = !alvo.IsNull ? alvo.Center : pr.owner == Main.myPlayer ? Main.MouseWorld : pr.Center + Vector2.UnitY * 100f;
        pr.velocity = (para - pr.Center).SafeNormalize(Vector2.UnitY) * 20f;
        pr.damage = (int)(pr.damage * (1f + 0.25f * juntas));
        pr.penetrate = 2;
        pr.timeLeft = 90;
        pr.localNPCHitCooldown = -1;
        pr.ResetLocalNPCHitImmunity();
        pr.netUpdate = true;
    }

    // ---- sentinelas paradas: lanterna, espelho, cabeça de hidra, cogumelo, engrenagem
    static void AISentinela(ProjEfeito e, Projectile pr, Player p, DefMitico d, bool meu)
    {
        pr.velocity = Vector2.Zero;
        Lighting.AddLight(pr.Center, d.Cor.ToVector3() * 0.5f);
        switch (d.Num)
        {
            case 16:  // Lanterna dos Mortos
                if (e.MT % 45 == 0 && meu)
                {
                    NPC a = Motor.MaisPerto(pr.Center, 480f, -1);
                    if (!a.IsNull) Poderes.Proj(p, d, MP.Bala, pr.Center, (a.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 9f, pr.damage, 1f, 1f);
                }
                if (e.MT > 30 && Vector2.Distance(p.Center, pr.Center) < 30f && !p.dead)
                {
                    global::Ruptura.Common.Medidores.Med.De(p).Encher(global::Ruptura.Common.Medidores.Medidor.Almas, 3);
                    SoundEngine.PlaySound(SoundID.Item4, pr.Center);
                    pr.Kill();
                }
                break;
            case 30:  // Reflexo Verdadeiro: o espelho devolve o que toca nele
                foreach (Projectile q in Main.ActiveProjectiles)
                {
                    if (!Poderes.Elegivel(q) || Vector2.Distance(q.Center, pr.Center) > 30f) continue;
                    Vector2 volta = -q.velocity.SafeNormalize(Vector2.UnitX) * 12f;
                    Vfx.Estouro(q.Center, d.Cor, 20f, 6, false);
                    q.Kill();
                    if (meu) Poderes.Proj(p, d, MP.Bala, pr.Center, volta, pr.damage, 1f);
                }
                break;
            case 37:  // Pescoço Cortado: a cabeça que nasceu continua mordendo
                if (e.MT % 40 == 0 && meu)
                {
                    NPC a = Motor.MaisPerto(pr.Center, 520f, -1);
                    if (!a.IsNull)
                    {
                        e.MB = a.Center.X < pr.Center.X ? -1f : 1f;
                        e.MC = 10f;
                        Poderes.Proj(p, d, MP.Bala, pr.Center - new Vector2(0f, 6f), (a.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 11f, pr.damage, 2f);
                    }
                }
                if (e.MC > 0f) e.MC--;
                break;
            case 45:  // Esporo Mãe: o cogumelo levanta servos de esporos
                if (e.MT % 120 == 60 && meu && Poderes.ServosTemporarios(p) < 6)
                    Poderes.Servo(p, d, pr.Center - new Vector2(0f, 10f), pr.damage, true, 300);
                if (Main.rand.NextBool(6))
                    Dust.NewDustDirect(pr.position, pr.width, pr.height, DustID.GlowingMushroom, 0, -1f, 120, default, 0.8f).noGravity = true;
                break;
            default:  // 65 Coração que Gira Sozinho: engrenagens vizinhas giram mais depressa
            {
                bool vizinha = false;
                foreach (Projectile q in Main.ActiveProjectiles)
                    if (q.whoAmI != pr.whoAmI && q.owner == pr.owner && q.ModProjectile is ProjEfeito && (int)q.ai[0] == MP.Sentinela && (int)q.ai[1] == 65
                        && Vector2.Distance(q.Center, pr.Center) < 200f) { vizinha = true; break; }
                e.MB = vizinha ? 1f : 0f;
                pr.rotation += vizinha ? 0.12f : 0.07f;
                if (e.MT % (vizinha ? 33 : 50) == 0 && meu)
                {
                    NPC a = Motor.MaisPerto(pr.Center, 500f, -1);
                    if (!a.IsNull) Poderes.Proj(p, d, MP.Bala, pr.Center, (a.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 12f, pr.damage, 2f);
                }
                break;
            }
        }
    }

    // ---- Dente da Primeira Máquina: a serra cai, rola pelo chão, sobe degraus e paredes e volta
    static void AIRolo(ProjEfeito e, Projectile pr, Player p, DefMitico d)
    {
        if (e.MEstado < 2 && (e.MT > 150 || Vector2.Distance(pr.Center, p.Center) > 760f || e.MC > 40f)) { e.MEstado = 2; pr.tileCollide = false; }
        if (e.MEstado == 2)
        {
            Vector2 ate = p.Center - pr.Center;
            if (ate.Length() < 26f || !p.active || p.dead) { pr.Kill(); return; }
            pr.velocity = Vector2.Lerp(pr.velocity, ate.SafeNormalize(Vector2.Zero) * 17f, 0.2f);
        }
        else
        {
            pr.velocity.Y = Math.Min(pr.velocity.Y + 0.4f, 14f);
            if (e.MEstado == 1) pr.velocity.X = e.MB * 7.5f;
        }
        pr.rotation += 0.45f * (pr.velocity.X >= 0f ? 1f : -1f);
        if (e.MEstado == 1 && Main.rand.NextBool(2))
            Dust.NewDustPerfect(pr.Bottom, DustID.GoldFlame, new Vector2(-e.MB * 2f, -2f) + Main.rand.NextVector2Circular(1f, 1f), 80, default, 0.9f).noGravity = true;
        if (e.MT % 14 == 0) SoundEngine.PlaySound(SoundID.Item22, pr.Center);
    }

    // ---- poços: Estômago de Estrela (engole tiros) e a fenda da Pena da Cicatriz (puxa e desaba)
    static void AIPoco(ProjEfeito e, Projectile pr, Player p, DefMitico d, bool meu)
    {
        pr.velocity = Vector2.Zero;
        float puxa = d.Num == 66 ? 240f : 200f;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (n.friendly || n.dontTakeDamage) continue;
            float dist = Vector2.Distance(n.Center, pr.Center);
            if (!n.boss && n.knockBackResist > 0f && dist < puxa && dist > 10f)
                n.velocity = Vector2.Lerp(n.velocity, (pr.Center - n.Center).SafeNormalize(Vector2.Zero) * 6f, 0.14f);
            if (d.Num == 66 && meu && e.MT % 15 == 0 && dist < 100f + n.width * 0.5f) Poderes.Ferir(p, n, pr.damage);
        }
        if (d.Num == 66)
        {
            if (e.MC > 0f) e.MC--;
            foreach (Projectile q in Main.ActiveProjectiles)
            {
                if (!Poderes.Elegivel(q)) continue;
                float dist = Vector2.Distance(q.Center, pr.Center);
                if (dist < 150f) q.velocity = Vector2.Lerp(q.velocity, (pr.Center - q.Center).SafeNormalize(Vector2.Zero) * q.velocity.Length(), 0.2f);
                if (dist > 44f) continue;
                Vfx.Estouro(q.Center, d.Cor, 16f, 4, false);
                q.Kill();
                // cada tiro engolido volta como estrela
                if (meu && e.MC <= 0f)
                {
                    e.MC = 6f;
                    NPC a = Motor.MaisPerto(pr.Center, 700f, -1);
                    Vector2 v = !a.IsNull ? (a.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 12f : Main.rand.NextVector2CircularEdge(10f, 10f);
                    Poderes.Proj(p, d, MP.Bala, pr.Center, v, pr.damage * 2, 2f);
                }
            }
        }
        if (e.MT % 8 == 0) Vfx.Soltar(Vfx.PAnelFino, pr.Center, Vector2.Zero, d.Cor, puxa * 0.9f, 16, -puxa * 0.05f);
        Vfx.Carga(pr.Center, d.Cor, 100f, 1);
        Lighting.AddLight(pr.Center, d.Cor.ToVector3() * 0.6f);
    }

    // ================================================================== colisão e dano
    public static bool? Colide(ProjEfeito e, Rectangle proj, Rectangle alvo)
    {
        Projectile pr = e.Projectile;
        int num = (int)pr.ai[1];
        float _ = 0f;
        switch ((int)pr.ai[0])
        {
            case MP.Anel: return DistRet(pr.Center, alvo) <= e.MB;
            case MP.Linha:
                // os raios partidos do Prisma não ferem de novo o inimigo em que o raio anterior parou
                if (num == 54 && pr.ai[2] > 0f && DistRet(e.MP1, alvo) < 26f) return false;
                return Collision.CheckAABBvLineCollision(alvo.TopLeft(), alvo.Size(), e.MP1, e.MP2, num == 27 ? 26f : num == 81 ? 18f : 12f, ref _);
            case MP.Seguro:
                if (num == 51) return DistRet(pr.Center, alvo) <= e.MB;
                if (num == 69) return Collision.CheckAABBvLineCollision(alvo.TopLeft(), alvo.Size(), e.MP1, e.MP2, 22f, ref _);
                return null;
            case MP.Nuvem: return DistRet(pr.Center, alvo) <= 34f;
        }
        return null;
    }

    public static bool? PodeFerir(ProjEfeito e)
    {
        Projectile pr = e.Projectile;
        switch ((int)pr.ai[0])
        {
            case MP.Seguro: if (e.MEstado != 0) return false; break;
            case MP.Bala: if ((int)pr.ai[1] == 68 && e.MEstado == 1) return false; break;
            case MP.Anel: if (e.MT > 15) return false; break;
            case MP.Parede: if ((int)pr.ai[1] == 57 && e.MT > 14) return false; break;
            case MP.Soco: if (e.MT > e.MA * 0.75f) return false; break;
        }
        return null;
    }

    public static void Acertou(ProjEfeito e, NPC alvo, NPC.HitInfo hit, int dano)
    {
        Projectile pr = e.Projectile;
        DefMitico d = Miticos.Def((int)pr.ai[1]);
        if (d == null) return;
        Player p = Main.player[pr.owner];
        MiticosNPC mn = alvo.GetGlobalNPC<MiticosNPC>();
        int sub = (int)pr.ai[2];
        bool comum = !alvo.boss && alvo.knockBackResist > 0f;
        switch ((int)pr.ai[0])
        {
            case MP.Seguro:
                if (d.Num == 1)
                {
                    mn.Ferrugem = Math.Min(15, mn.Ferrugem + 1);
                    mn.FerrugemT = 300;
                }
                else if (d.Num == 69)
                {
                    mn.FogoNegro = Math.Max(mn.FogoNegro, 180);
                    mn.FogoNegroDps = Math.Max(mn.FogoNegroDps, d.DanoBase(0.3f));
                }
                break;
            case MP.Anel:
                if (d.Num == 8) alvo.AddBuff(BuffID.Confused, 180);
                else if (d.Num == 19 && comum) alvo.velocity = (alvo.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 9f * alvo.knockBackResist + new Vector2(0f, -3f);
                else if (d.Num is 53 or 51) alvo.AddBuff(BuffID.OnFire3, 240);
                break;
            case MP.Nuvem:
                alvo.AddBuff(BuffID.Venom, 180);
                break;
            case MP.Serpente:
                e.MVisto.Add(alvo.whoAmI);
                if (e.MVisto.Count >= 5) pr.Kill();
                break;
            case MP.Parada:
                if (e.MEstado == 2) alvo.AddBuff(BuffID.Frostburn, 120);
                break;
            case MP.Bala:
                if (d.Num != 68) e.MAlvo = alvo.whoAmI;   // o estouro ao sumir não fere de novo quem levou o tiro
                BalaAcertou(e, pr, p, d, alvo, mn, sub, dano, comum);
                break;
        }
    }

    static void BalaAcertou(ProjEfeito e, Projectile pr, Player p, DefMitico d, NPC alvo, MiticosNPC mn, int sub, int dano, bool comum)
    {
        switch (d.Num)
        {
            case 3: Poderes.Marcar(p, d, alvo, Math.Max(1, (int)(pr.damage * 0.4f))); break;
            case 15: Poderes.Marcar(p, d, alvo, Math.Max(1, (int)(pr.damage * 0.3f))); break;
            case 24:
                if (p.GetModPlayer<MiticosPlayer>().Cordas < 3 || Poderes.TemMarca(p, 24, alvo.whoAmI))
                    Poderes.Marcar(p, d, alvo, Math.Max(1, (int)(pr.damage * 0.35f)));
                break;
            case 33:
                if (!Poderes.TemMarca(p, 33, alvo.whoAmI)) mn.Acumulado = 0;
                Poderes.Marcar(p, d, alvo, pr.damage);
                break;
            case 36:
                alvo.AddBuff(sub == 0 ? BuffID.OnFire3 : sub == 1 ? BuffID.Frostburn2 : BuffID.Electrified, 240);
                mn.Goelas |= 1 << sub;
                mn.GoelasT = 300;
                if (mn.Goelas == 7)
                {
                    // as três goelas no mesmo inimigo: explosão de fuligem
                    mn.Goelas = 0;
                    Poderes.Explodir(p, d, alvo.Center, 110f, (int)(pr.damage * 1.5f), Vfx.Fuligem);
                    for (int i = 0; i < 8; i++)
                        Vfx.Soltar(Vfx.PFumacaEscura, alvo.Center + Main.rand.NextVector2Circular(40f, 40f), Main.rand.NextVector2Circular(2f, 2f), new Color(40, 30, 50), 60f, 50, 1f, 0.96f);
                }
                break;
            case 37: alvo.AddBuff(BuffID.OnFire3, 180); break;
            case 41: alvo.AddBuff(BuffID.OnFire3, 240); break;
            case 43:
                if (sub == 0) { mn.BifA = 30; alvo.AddBuff(BuffID.CursedInferno, 240); }
                else { mn.BifB = 30; alvo.AddBuff(BuffID.Ichor, 240); }
                if (mn.BifA > 0 && mn.BifB > 0)
                {
                    // as duas faces no mesmo inimigo: metade a mais de dano e a Feitiçaria paga volta
                    mn.BifA = mn.BifB = 0;
                    Poderes.Ferir(p, alvo, dano / 2);
                    global::Ruptura.Common.Medidores.Med.De(p).Encher(global::Ruptura.Common.Medidores.Medidor.Feiticaria, d.Custo);
                    Vfx.Estouro(alvo.Center, new Color(200, 235, 90), 30f, 8, false);
                }
                break;
            case 45: alvo.AddBuff(BuffID.Poisoned, 300); break;
            case 52:
                if (mn.Eclipsado <= 0 && mn.EclipseCd <= 0)
                {
                    mn.Eclipse++;
                    mn.EclipseT = 360;
                    if (mn.Eclipse >= 5)
                    {
                        mn.Eclipse = 0;
                        mn.Eclipsado = 180;
                        mn.EclipseCd = alvo.boss ? 480 : 180;
                        Vfx.Choque(alvo.Center, d.Cor, 90f, 20, 2);
                        SoundEngine.PlaySound(SoundID.Item104, alvo.Center);
                    }
                }
                break;
            case 59:
                if (mn.Runas < 5) { mn.Runas++; mn.RunaDano += dano; }
                mn.RunasT = 480;
                break;
            case 68:
                if (e.MC < 3f)
                {
                    e.MEstado = 1;
                    e.MAlvo = alvo.whoAmI;
                    e.MA = (pr.Center - alvo.Center).ToRotation();
                    e.MB = 0f;
                    pr.timeLeft = Math.Max(pr.timeLeft, 120);
                }
                else pr.Kill();
                break;
            case 72:
                // executa quem está por um fio
                if (alvo.active && alvo.life > 0 && alvo.life < alvo.lifeMax * (alvo.boss ? 0.03f : 0.12f) && !alvo.immortal)
                {
                    Vfx.Estouro(alvo.Center, Color.White, 36f, 10, false);
                    Poderes.Ferir(p, alvo, alvo.life + alvo.defense + 10);
                }
                break;
            case 73: Poderes.Tecer(p, d, alvo); break;
            case 77:
                alvo.AddBuff(sub == 0 ? BuffID.OnFire3 : sub == 1 ? BuffID.Frostburn2 : BuffID.Electrified, 180);
                break;
            case 82:
                e.MVisto.Add(alvo.whoAmI);
                Poderes.Explodir(p, d, alvo.Center, 80f, (int)(pr.damage * 0.6f), d.Cor, alvo.whoAmI);
                pr.damage = (int)(pr.damage * 1.15f);
                if (e.MVisto.Count >= 5) pr.Kill();
                break;
        }
    }

    public static bool Bateu(ProjEfeito e, Vector2 velAntiga)
    {
        Projectile pr = e.Projectile;
        switch ((int)pr.ai[0])
        {
            case MP.Parada:
                if (e.MEstado == 0) { Parar(e, pr, Main.player[pr.owner], pr.owner == Main.myPlayer); return false; }
                return true;
            case MP.Rolo:
                if (e.MEstado == 2) return false;
                if (pr.velocity.Y != velAntiga.Y && velAntiga.Y > 0f) e.MEstado = 1;   // tocou o chão: começa a rolar
                if (pr.velocity.X != velAntiga.X)
                {
                    // parede ou degrau: sobe
                    pr.position.Y -= 17f;
                    pr.velocity.X = e.MB * 7.5f;
                    pr.velocity.Y = -2f;
                    e.MC++;
                }
                return false;
            case MP.Nuvem: return false;
        }
        return true;
    }

    public static void Morreu(ProjEfeito e, int restante)
    {
        Projectile pr = e.Projectile;
        DefMitico d = Miticos.Def((int)pr.ai[1]);
        if (d == null) return;
        Player p = Main.player[pr.owner];
        bool meu = pr.owner == Main.myPlayer;
        switch ((int)pr.ai[0])
        {
            case MP.Bala:
                switch (d.Num)
                {
                    case 10: if (meu) Poderes.Explodir(p, d, pr.Center, 48f, pr.damage, d.Cor, e.MAlvo); break;
                    case 48: if (meu) Poderes.Proj(p, d, MP.Poco, pr.Center, Vector2.Zero, pr.damage * 2, 3f); break;
                    case 60: case 62:
                        if (meu && (int)pr.ai[2] != 1) Poderes.Explodir(p, d, pr.Center, d.Num == 60 ? 60f : 46f, (int)(pr.damage * 0.6f), d.Cor, e.MAlvo);
                        break;
                    default:
                        Vfx.Estouro(pr.Center, CorDaBala(d, (int)pr.ai[2]), 14f, 5, false);
                        break;
                }
                break;
            case MP.Marca:
                if (d.Num == 33 && meu && e.MA > 0f)
                {
                    // a gaiola estoura com parte do dano que o preso sofreu
                    Poderes.Explodir(p, d, pr.Center, 110f, Math.Max(1, (int)(e.MA * 0.3f)), d.Cor);
                    SoundEngine.PlaySound(SoundID.Shatter, pr.Center);
                }
                break;
            case MP.Ovo:
                if (meu) Poderes.Explodir(p, d, pr.Center, 70f, pr.damage, d.Cor);
                break;
            case MP.Poco:
                if (d.Num == 48 && meu) Poderes.Explodir(p, d, pr.Center, 110f, pr.damage, d.Cor);
                break;
            case MP.Sentinela:
            case MP.Parede:
                Vfx.Estouro(pr.Center, d.Cor, 22f, 6);
                break;
            case MP.Parada:
            case MP.Serpente:
            case MP.Placa:
                Vfx.Estouro(pr.Center, d.Cor, 14f, 5, false);
                break;
        }
    }

    // ================================================================== desenho
    public static void Desenhar(ProjEfeito e, Color luz)
    {
        Projectile pr = e.Projectile;
        DefMitico d = Miticos.Def((int)pr.ai[1]);
        if (d == null || !e.MInit) return;
        Vector2 c = pr.Center;
        float g = Main.GameUpdateCount;
        Color cor = d.Cor;
        int num = d.Num;
        switch ((int)pr.ai[0])
        {
            case MP.Placa:
                Vfx.Glow(c, cor, 14f, 0.35f);
                Sprite(E("placa"), c, Luz(luz), pr.rotation, 1f);
                break;
            case MP.Seguro:
                if (num == 1)
                {
                    Sprite(E("broca"), c, Luz(luz, 0.3f), pr.rotation, 1f, SpriteEffects.None, 2, e.MT / 3);
                }
                else if (num == 51)
                {
                    float k = e.MEstado == 1 ? pr.timeLeft / 14f : 1f;
                    float r = e.MB;
                    Vfx.Glow(c, cor, r * 2.2f, 0.5f * k);
                    Vfx.Anel(c, cor, r * 1.15f + 3f * MathF.Sin(g * 0.3f), 0.9f * k, false);
                    Vfx.Estrela(c, cor, r * 1.9f, g * 0.02f, 0.5f * k);
                    Texture2D t = E("sol_negro");
                    Main.EntitySpriteDraw(t, c - Main.screenPosition, null, Color.White * k, g * 0.01f, t.Size() / 2f, r * 2f / t.Width, SpriteEffects.None, 0);
                }
                else
                {
                    float k = 0.85f + 0.15f * MathF.Sin(g * 0.6f);
                    Vfx.Feixe(e.MP1, e.MP2, cor, 30f, 0.7f * k);
                    Vfx.Feixe(e.MP1, e.MP2, Color.White, 10f, 0.9f * k);
                    Vfx.Glow(e.MP2, cor, 26f, 0.8f);
                    Vfx.Glow(e.MP1, cor, 20f, 0.6f);
                    Sprite(E("olho_lua"), c, Color.White, 0f, 1f);
                }
                break;
            case MP.Marca:
                DesenharMarca(e, pr, d, luz, g);
                break;
            case MP.Bala:
            {
                int sub = (int)pr.ai[2];
                Texture2D t = E(e.MTex);
                Color cb = CorDaBala(d, sub);
                Vfx.Glow(c, cb, pr.width * 1.2f, 0.4f);
                SpriteEffects fx = e.MGiro == 0 && pr.velocity.X < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
                Sprite(t, c, Luz(luz, 0.7f), pr.rotation, e.MEscala, fx, e.MQuadros, e.MT / 4);
                break;
            }
            case MP.Parada:
            {
                Texture2D t = Arte.Icone(Miticos.Tipo(12));
                float esc = 24f / Math.Max(t.Width, t.Height);
                if (e.MEstado == 1)
                {
                    Vfx.Anel(c, cor, 12f + 2f * MathF.Sin(g * 0.15f + pr.whoAmI), 0.6f);
                    Vfx.Glow(c, cor, 14f, 0.35f);
                }
                Sprite(t, c, Luz(luz), pr.rotation, esc);
                break;
            }
            case MP.Bolha:
            {
                float k = Math.Min(1f, pr.timeLeft / 30f) * Math.Min(1f, e.MT / 10f);
                Vfx.Glow(c, cor, 130f, 0.18f * k);
                Vfx.Anel(c, cor, 120f, 0.8f * k);
                Vfx.Anel(c, Color.White, 116f + 2f * MathF.Sin(g * 0.1f), 0.25f * k);
                Sprite(E("perola"), c, Color.White * k, 0f, 1f);
                break;
            }
            case MP.Parede:
                if (num == 14)
                {
                    float k = Math.Min(1f, pr.timeLeft / 20f) * Math.Min(1f, e.MT / 6f);
                    Vfx.Feixe(pr.Bottom, pr.Top, cor, 40f, 0.3f * k);
                    Sprite(E("onda"), c, Luz(luz, 0.6f) * k, 0f, 1.5f, SpriteEffects.None, 3, e.MT / 5);
                }
                else
                {
                    // o pilar sobe do chão e afunda de novo
                    float sobe = Math.Min(1f, e.MT / 8f) * Math.Min(1f, pr.timeLeft / 10f);
                    Texture2D t = E("pilar");
                    int alt = (int)(t.Height * sobe);
                    if (alt > 0)
                    {
                        Rectangle r = new Rectangle(0, 0, t.Width, alt);
                        Main.EntitySpriteDraw(t, new Vector2(c.X, pr.Bottom.Y) - Main.screenPosition, r, Luz(luz, 0.4f), 0f, new Vector2(t.Width / 2f, alt), 1f, SpriteEffects.None, 0);
                    }
                    Vfx.Glow(pr.Bottom, cor, 24f, 0.5f * sobe);
                }
                break;
            case MP.Sentinela:
                DesenharSentinela(e, pr, d, luz, g);
                break;
            case MP.Anel:
            {
                float k = Math.Min(1f, pr.timeLeft / 10f);
                Vfx.Anel(c, cor, e.MB, 0.9f * k, false);
                Vfx.Anel(c, Color.White, e.MB * 0.92f, 0.4f * k);
                Vfx.Glow(c, cor, e.MB * 0.9f, 0.15f * k);
                break;
            }
            case MP.Linha:
                DesenharLinha(e, pr, d, g);
                break;
            case MP.Queda:
                Vfx.Glow(c, cor, 60f, 0.6f);
                Vfx.Feixe(c, c - new Vector2(0f, 150f), cor, 34f, 0.35f);
                Sprite(E("lua"), c, Color.White, pr.rotation, 1f);
                break;
            case MP.Serpente:
            {
                Texture2D seg = E("cobra_seg");
                for (int i = e.MPts.Count - 1; i > 0; i -= 1)
                {
                    float k = 1f - i / (float)e.MPts.Count;
                    Sprite(seg, e.MPts[i], Luz(luz, 0.6f) * (0.5f + 0.5f * k), 0f, 0.6f + 0.4f * k);
                }
                Vfx.Glow(c, cor, 14f, 0.4f);
                Sprite(E("cobra_cabeca"), c, Luz(luz, 0.7f), pr.rotation, 1f, pr.velocity.X < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None);
                break;
            }
            case MP.Rolo:
                Vfx.Glow(c, cor, 18f, 0.3f);
                Sprite(E("serra"), c, Luz(luz, 0.4f), pr.rotation, 1f);
                break;
            case MP.Fio:
            {
                // os fios da teia entre os inimigos ligados
                Vector2 ant = Vector2.Zero;
                bool tem = false;
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (n.GetGlobalNPC<MiticosNPC>().Teia <= 0) continue;
                    if (tem)
                    {
                        Vfx.Feixe(ant, n.Center, cor, 5f, 0.8f);
                        Vfx.Feixe(ant, n.Center, Color.White, 2f, 0.6f);
                    }
                    Sprite(E("no"), n.Center, Color.White * 0.9f, g * 0.05f, 0.7f);
                    ant = n.Center;
                    tem = true;
                }
                break;
            }
            case MP.Poco:
            {
                float k = Math.Min(1f, pr.timeLeft / 15f) * Math.Min(1f, e.MT / 8f);
                Vfx.Glow(c, cor, 60f, 0.5f * k);
                Vfx.Anel(c, cor, 30f + 4f * MathF.Sin(g * 0.3f), 0.8f * k);
                Texture2D t = E("poco");
                Main.EntitySpriteDraw(t, c - Main.screenPosition, null, Color.White * k, -g * 0.12f, t.Size() / 2f, num == 66 ? 1.3f : 1f, SpriteEffects.None, 0);
                break;
            }
            case MP.Nuvem:
            {
                float k = Math.Min(1f, pr.timeLeft / 40f) * Math.Min(1f, e.MT / 10f);
                Vfx.Tex(Vfx.FumacaT, c, cor, 90f, 90f, e.MA + pr.rotation, 0.28f * k);
                Vfx.Tex(Vfx.FumacaT, c + new Vector2(10f, -6f), new Color(170, 255, 190), 64f, 64f, -e.MA - pr.rotation * 1.4f, 0.22f * k);
                break;
            }
            case MP.Ovo:
            {
                float pulso = 1f + 0.15f * MathF.Sin(e.MT * 0.6f);
                Vfx.Glow(c, cor, 16f, 0.5f);
                Sprite(E("ovo"), c, Luz(luz, 0.6f), MathF.Sin(e.MT * 0.9f) * 0.15f, pulso);
                break;
            }
            case MP.Soco:
            {
                // o punho aponta para a direita no desenho; mirando para a esquerda ele vira de cabeça para baixo para o polegar ficar embaixo
                Texture2D t = E("punho");
                Vector2 dir = pr.rotation.ToRotationVector2();
                SpriteEffects fx = dir.X < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
                for (int i = 3; i >= 1; i--)
                    Sprite(t, c - dir * (9f * i * e.MB), Luz(luz, 0.2f) * (0.22f * e.MB), pr.rotation, e.MEscala, fx);
                if (e.MEscala > 1.8f) Vfx.Glow(c, cor, 34f, 0.3f);
                Sprite(t, c, Luz(luz, 0.25f), pr.rotation, e.MEscala, fx);
                break;
            }
        }
    }

    static void DesenharMarca(ProjEfeito e, Projectile pr, DefMitico d, Color luz, float g)
    {
        NPC n = Npc(e.MAlvo);
        if (!Vivo(n)) return;
        Player p = Main.player[pr.owner];
        Color cor = d.Cor;
        float some = Math.Min(1f, pr.timeLeft / 20f);
        switch (d.Num)
        {
            case 3:
            {
                Vector2 topo = n.Top - new Vector2(0f, 14f);
                Vfx.Glow(topo, cor, 18f, 0.5f * some);
                Sprite(E("vela"), topo, Color.White * some, 0f, 1f, SpriteEffects.None, 2, (int)(g / 6));
                // duas mariposas rondando a chama
                for (int i = 0; i < 2; i++)
                {
                    float a = g * 0.11f + i * MathHelper.Pi;
                    Vector2 m = topo + new Vector2(MathF.Cos(a) * 22f, MathF.Sin(a * 1.7f) * 10f - 4f);
                    Sprite(E("mariposa"), m, Color.White * some, 0f, 1f, MathF.Cos(a) > 0f ? SpriteEffects.None : SpriteEffects.FlipHorizontally, 2, (int)(g / 4) + i);
                }
                break;
            }
            case 15:
            {
                Vector2 topo = n.Top - new Vector2(0f, 14f);
                Vfx.Glow(topo, cor, 22f, 0.6f * some);
                Sprite(E("pavio"), topo, Color.White * some, 0f, 1.3f);
                break;
            }
            case 24:
            {
                // a corda do titereiro, com uma barriga que balança
                Vector2 a = p.MountedCenter, b = n.Center;
                Vector2 meio = Vector2.Lerp(a, b, 0.5f) + new Vector2(0f, 14f + 6f * MathF.Sin(g * 0.2f + pr.whoAmI));
                Color cc = Color.Lerp(cor, Color.White, 0.3f);
                Vfx.Feixe(a, meio, cc, 4f, 0.9f * some);
                Vfx.Feixe(meio, b, cc, 4f, 0.9f * some);
                Sprite(E("arpao"), b, Luz(luz, 0.5f) * some, (b - meio).ToRotation(), 1f);
                break;
            }
            case 33:
            {
                float esc = Math.Clamp(Math.Max(n.width, n.height) / 34f, 1f, 3f);
                Vfx.Glow(n.Center, cor, 30f * esc, 0.3f * some);
                Sprite(E("gaiola"), n.Center, Color.White * (0.9f * some), 0f, esc);
                break;
            }
            case 34:
            {
                // elos de corrente entre os dois presos
                Texture2D elo = E("elo");
                Vector2 a = n.Center, b = e.MP1;
                float comp = Vector2.Distance(a, b);
                int qt = Math.Clamp((int)(comp / 10f), 1, 60);
                float rot = (b - a).ToRotation();
                for (int i = 0; i <= qt; i++)
                    Sprite(elo, Vector2.Lerp(a, b, i / (float)qt), Luz(luz, 0.5f) * some, rot + (i % 2) * MathHelper.PiOver2, 1f);
                break;
            }
        }
    }

    static void DesenharSentinela(ProjEfeito e, Projectile pr, DefMitico d, Color luz, float g)
    {
        Vector2 c = pr.Center;
        Color cor = d.Cor;
        float some = Math.Min(1f, pr.timeLeft / 20f) * Math.Min(1f, e.MT / 8f);
        switch (d.Num)
        {
            case 16:
                c.Y += MathF.Sin(g * 0.07f + pr.whoAmI) * 4f;
                Vfx.Glow(c, cor, 26f, 0.45f * some);
                Sprite(E("lanterna"), c, Color.White * some, MathF.Sin(g * 0.05f + pr.whoAmI) * 0.12f, 1f, SpriteEffects.None, 2, (int)(g / 8));
                break;
            case 30:
                Vfx.Glow(c, cor, 26f, 0.3f * some);
                Sprite(E("espelho"), c, Color.White * (0.9f * some), 0f, 1f);
                Vfx.Estrela(c + new Vector2(-4f, -10f), Color.White, 8f + 3f * MathF.Sin(g * 0.2f), 0f, 0.6f * some);
                break;
            case 37:
                Sprite(E("cabeca_hidra"), c, Luz(luz, 0.4f) * some, 0f, 1f, e.MB > 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 2, e.MC > 0f ? 1 : 0);
                break;
            case 45:
                Vfx.Glow(c, cor, 20f, 0.35f * some);
                Sprite(E("cogumelo"), c, Luz(luz, 0.6f) * some, 0f, 1f + 0.05f * MathF.Sin(g * 0.1f), SpriteEffects.None, 2, e.MT % 120 > 50 && e.MT % 120 < 70 ? 1 : 0);
                break;
            default:
                Vfx.Glow(c, cor, 22f, (e.MB > 0f ? 0.5f : 0.3f) * some);
                Sprite(E("torreta"), c, Luz(luz, 0.5f) * some, pr.rotation, 1f);
                break;
        }
    }

    static void DesenharLinha(ProjEfeito e, Projectile pr, DefMitico d, float g)
    {
        Vector2 a = e.MP1, b = e.MP2;
        Color cor = d.Cor;
        switch (d.Num)
        {
            case 27:
            {
                float k = pr.timeLeft / 14f;
                Vfx.Feixe(a, b, cor, 46f * k, 0.8f);
                Vfx.Feixe(a, b, Color.White, 16f * k, 0.9f);
                Vfx.Glow(a, cor, 30f, 0.6f * k);
                break;
            }
            case 54:
            {
                int nivel = (int)pr.ai[2];
                float k = pr.timeLeft / 14f;
                Color cn = nivel == 0 ? Color.White : nivel == 1 ? new Color(120, 230, 255) : new Color(255, 150, 240);
                Vfx.Feixe(a, b, cn, (18f - nivel * 4f) * k, 0.8f);
                Vfx.Feixe(a, b, Color.White, 5f * k, 0.9f);
                Vfx.Estrela(b, cn, 18f - nivel * 4f, g * 0.2f, 0.8f * k);
                break;
            }
            case 78:
            {
                // a costura: um fio fino com pontos atravessados
                float k = Math.Min(1f, pr.timeLeft / 30f);
                Vfx.Feixe(a, b, cor, 4f, 0.9f * k);
                Texture2D pt = E("ponto");
                float comp = Vector2.Distance(a, b);
                int qt = Math.Max(1, (int)(comp / 22f));
                float rot = (b - a).ToRotation();
                for (int i = 0; i <= qt; i++)
                    Sprite(pt, Vector2.Lerp(a, b, i / (float)qt), Color.White * k, rot, 1f);
                if (e.MT < 10) Vfx.Feixe(a, b, Color.White, 14f * (1f - e.MT / 10f), 0.9f);
                break;
            }
            default:  // 81 Fio da Origem
            {
                float k = Math.Min(1f, pr.timeLeft / 30f);
                float tremor = 1f + 0.2f * MathF.Sin(g * 0.5f + pr.whoAmI);
                Vfx.Feixe(a, b, cor, 12f * tremor, 0.5f * k);
                Vfx.Feixe(a, b, Color.White, 3f, 0.9f * k);
                if (e.MT < 10)
                {
                    Vfx.Feixe(a, b, cor, 44f * (1f - e.MT / 10f), 0.8f);
                    Vfx.Feixe(a, b, Color.White, 16f * (1f - e.MT / 10f), 0.9f);
                }
                break;
            }
        }
    }
}
