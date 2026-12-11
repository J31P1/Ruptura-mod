using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Ruptura.Content.Miticos;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Espadas;

// Os poderes das espadas mágicas, como modos do ProjEfeito (600 em diante). ai[1] = tipo do item da espada,
// ai[2] = parâmetro do modo. As lâminas voadoras, as que giram e a gigante são desenhadas com o ícone da própria espada.
public static class EspadaProj
{
    public const int Voadora = 600, Orbital = 601, Gigante = 602, Redemoinho = 603, Fenda = 604, Coluna = 605, Espelho = 606;

    static Player Dono(Projectile pr) => Main.player[pr.owner];
    static bool Meu(Projectile pr) => pr.owner == Main.myPlayer;
    static DefEspada Def(Projectile pr) => Espadas.DoItem((int)pr.ai[1]);
    static Color Cor(Projectile pr) => Def(pr)?.Cor ?? global::Ruptura.Content.Reliquias.Reliquias.DoItem((int)pr.ai[1])?.Cor ?? Color.White;
    static Tema TemaDe(Projectile pr) => Def(pr)?.Tema ?? global::Ruptura.Content.Reliquias.Reliquias.TemaDoItem((int)pr.ai[1]);
    static Texture2D Icone(Projectile pr) => Arte.Icone((int)pr.ai[1]);

    // o ícone tem a lâmina apontando para cima e para a direita (-45°): somar isto faz a ponta seguir o ângulo
    const float Diagonal = MathHelper.PiOver4;

    public static void Nascer(ProjEfeito e)
    {
        Projectile pr = e.Projectile;
        pr.friendly = true;
        pr.penetrate = -1;
        pr.tileCollide = false;
        pr.usesLocalNPCImmunity = true;
        pr.localNPCHitCooldown = 20;
        switch ((int)pr.ai[0])
        {
            case Voadora:
                pr.timeLeft = 80; pr.Resize(26, 26);
                pr.penetrate = (int)pr.ai[2] == 1 ? 1 : 4;
                if (Meu(pr)) e.MP1 = Main.MouseWorld;
                break;
            case Orbital:
                pr.timeLeft = 1200; pr.Resize(24, 24); pr.localNPCHitCooldown = 30;
                break;
            case Gigante:
                pr.timeLeft = 140; pr.Resize(40, 40);
                break;
            case Redemoinho:
                pr.timeLeft = 120; pr.Resize(170, 170); pr.localNPCHitCooldown = 15;
                break;
            case Fenda:
                pr.timeLeft = 44; pr.Resize(16, 16); pr.localNPCHitCooldown = 60;
                e.MA = pr.velocity.ToRotation(); e.MB = Math.Max(80f, pr.ai[2]); e.MP1 = pr.Center;
                pr.velocity = Vector2.Zero;
                break;
            case Coluna:
                pr.timeLeft = 52; pr.Resize(20, 20); pr.localNPCHitCooldown = 8;
                break;
            case Espelho:
                pr.timeLeft = 30; pr.Resize(22, 22); pr.localNPCHitCooldown = 24;
                break;
        }
    }

    public static void AI(ProjEfeito e)
    {
        Projectile pr = e.Projectile;
        Color cor = Cor(pr);
        switch ((int)pr.ai[0])
        {
            case Voadora: AIVoadora(e, pr, cor); break;
            case Orbital: AIOrbital(e, pr, cor); break;
            case Gigante: AIGigante(e, pr, cor); break;
            case Redemoinho: AIRedemoinho(e, pr, cor); break;
            case Espelho: AIEspelho(e, pr, cor); break;
            case Fenda:
                if (e.MT == 18)
                {
                    Vfx.Clarao(cor, 0.12f);
                    TremorTela.Somar(3f);
                    SoundEngine.PlaySound(SoundID.Item71, e.MP1, -0.3f, 0.9f);
                    for (int i = 0; i <= 16; i++)
                        Vfx.Soltar(Vfx.PFaisca, e.MP1 + e.MA.ToRotationVector2() * e.MB * (i / 16f), Main.rand.NextVector2Circular(4f, 4f), cor, 14f, 20);
                }
                break;
            case Coluna:
                if (e.MT == 20)
                {
                    TremorTela.Somar(2.5f);
                    SoundEngine.PlaySound(SoundID.Item122, pr.Center, 0f, 0.7f);
                }
                if (e.MT >= 20 && Main.rand.NextBool(2))
                    Vfx.Soltar(Vfx.PChama, pr.Center + new Vector2(Main.rand.NextFloat(-24f, 24f), Main.rand.NextFloat(-260f, 120f)), new Vector2(0f, -3f), Vfx.Fogo, 16f, 18);
                break;
        }
        e.MT++;
    }

    static void AIVoadora(ProjEfeito e, Projectile pr, Color cor)
    {
        int v = (int)pr.ai[2];
        if (v >= 2)
        {
            // tesoura: as duas lâminas fazem curva e se cruzam no ponto mirado
            if (e.MT < 26)
            {
                float quer = (e.MP1 - pr.Center).ToRotation(), ang = pr.velocity.ToRotation();
                ang += Math.Clamp(MathHelper.WrapAngle(quer - ang), -0.13f, 0.13f);
                pr.velocity = ang.ToRotationVector2() * Math.Min(20f, pr.velocity.Length() + 0.4f);
            }
        }
        else if (v == 0 && e.MT > 8)
        {
            NPC alvo = Motor.MaisPerto(pr.Center, 320f, -1);
            if (!alvo.IsNull) pr.velocity = Vector2.Lerp(pr.velocity, (alvo.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 16f, 0.08f);
        }
        pr.rotation = pr.velocity.ToRotation() + Diagonal;
        if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PGlow, pr.Center, -pr.velocity * 0.1f, cor, 14f, 14);
        Lighting.AddLight(pr.Center, cor.ToVector3() * 0.5f);
    }

    static void AIOrbital(ProjEfeito e, Projectile pr, Color cor)
    {
        Player p = Dono(pr);
        if (!p.active || p.dead) { pr.Kill(); return; }
        if (pr.ai[2] >= 100f)
        {
            // lançada: segue reto e corrige um pouco para o inimigo mais perto
            NPC alvo = Motor.MaisPerto(pr.Center, 260f, -1);
            if (!alvo.IsNull) pr.velocity = Vector2.Lerp(pr.velocity, (alvo.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 20f, 0.06f);
            pr.rotation = pr.velocity.ToRotation() + Diagonal;
            if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PGlow, pr.Center, -pr.velocity * 0.1f, cor, 14f, 12);
            return;
        }
        // em volta do jogador numa elipse inclinada; só fere quando passa na frente
        float a = Main.GameUpdateCount * 0.07f + pr.ai[2] * MathHelper.TwoPi / 5f;
        e.MC = MathF.Sin(a);
        pr.Center = p.Center + new Vector2(MathF.Cos(a) * 58f, e.MC * 20f - 4f);
        pr.velocity = Vector2.Zero;
        pr.rotation = -MathHelper.PiOver2 + Diagonal + MathF.Cos(a) * 0.4f;
        pr.friendly = e.MC > -0.2f;
        if (p.HeldItem.type != (int)pr.ai[1] && pr.timeLeft > 120) pr.timeLeft = 120;
    }

    // Coroa de Espelhos (relíquia): três espelhos em volta do dono; cortam projéteis inimigos comuns e ficam baços por 1 s
    static float AnguloEspelho(Projectile pr, float atraso = 0f) => Main.GameUpdateCount * 0.055f + pr.ai[2] * MathHelper.TwoPi / 3f - atraso;

    static void AIEspelho(ProjEfeito e, Projectile pr, Color cor)
    {
        Player p = Dono(pr);
        if (!p.active || p.dead || !p.GetModPlayer<global::Ruptura.Content.Reliquias.ReliquiasPlayer>().Tem[5]) { pr.Kill(); return; }
        pr.timeLeft = 30;
        float a = AnguloEspelho(pr);
        pr.Center = p.Center + a.ToRotationVector2() * 76f;
        pr.velocity = Vector2.Zero;
        pr.rotation = a + MathHelper.PiOver2;
        if (e.MC > 0) e.MC--;
        else if (Main.netMode != NetmodeID.MultiplayerClient)
            foreach (Projectile q in Main.ActiveProjectiles)
                if (Poderes.Elegivel(q) && q.Hitbox.Intersects(pr.Hitbox))
                {
                    q.Kill();
                    e.MC = 60;
                    Vfx.Estouro(q.Center, cor, 14f, 6, false);
                    SoundEngine.PlaySound(SoundID.Item27, q.Center);
                    break;
                }
        pr.friendly = e.MC <= 30;
        Lighting.AddLight(pr.Center, cor.ToVector3() * 0.35f);
    }

    static void AIGigante(ProjEfeito e, Projectile pr, Color cor)
    {
        if (e.MEstado == 1)
        {
            pr.velocity = Vector2.Zero;
            pr.friendly = e.MT - e.MAlvo < 5;
            return;
        }
        pr.velocity.Y = Math.Min(28f, pr.velocity.Y + 0.9f);
        pr.rotation = MathHelper.PiOver2 + Diagonal;   // ponta para baixo
        Vfx.Labareda(pr.Center + new Vector2(0f, -30f), new Vector2(0f, -3f), cor, 18f);
        bool chegou = pr.Center.Y >= pr.ai[2] || (e.MT > 10 && Collision.SolidCollision(pr.position, pr.width, pr.height));
        if (!chegou && pr.timeLeft > 2) return;
        e.MEstado = 1; e.MAlvo = e.MT;
        Vector2 c = pr.Center;
        pr.Resize(240, 150);
        pr.Center = c;
        pr.timeLeft = 30;
        Vfx.Estouro(c, cor, 60f, 20);
        Vfx.Choque(c, cor, 160f, 26, 2);
        for (int i = -5; i <= 5; i++)
            Vfx.Soltar(Vfx.PFumaca, c + new Vector2(i * 22f, 10f), new Vector2(i * 0.4f, -Main.rand.NextFloat(3f, 7f)), new Color(150, 130, 100) * 0.7f, 34f, 40, 0.6f, 0.93f, 0.12f);
        TremorTela.Somar(7f);
        SoundEngine.PlaySound(SoundID.Item14, c);
        SoundEngine.PlaySound(SoundID.Item70, c, -0.2f, 0.9f);
    }

    static void AIRedemoinho(ProjEfeito e, Projectile pr, Color cor)
    {
        pr.velocity = Vector2.Zero;
        float raio = 110f + pr.ai[2] * 10f;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy() || n.boss || n.knockBackResist <= 0f) continue;
            Vector2 d = pr.Center - n.Center;
            if (d.Length() > raio * 1.6f || d.Length() < 8f) continue;
            if (Meu(pr)) n.velocity = Vector2.Lerp(n.velocity, d.SafeNormalize(Vector2.Zero) * 6f + d.SafeNormalize(Vector2.Zero).RotatedBy(MathHelper.PiOver2) * 3f, 0.1f * n.knockBackResist);
        }
        if (!Main.dedServ)
            for (int i = 0; i < 2; i++)
            {
                float a = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 o = a.ToRotationVector2() * raio * Main.rand.NextFloat(0.4f, 1f);
                Vfx.Soltar(Vfx.PGlow, pr.Center + o, (-o * 0.04f).RotatedBy(1.2f), Vfx.Agua, 12f, 24);
            }
        Lighting.AddLight(pr.Center, Vfx.Agua.ToVector3() * 0.6f);
    }

    static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float l = ab.LengthSquared();
        float t = l <= 0.001f ? 0f : Math.Clamp(Vector2.Dot(p - a, ab) / l, 0f, 1f);
        return Vector2.Distance(p, a + ab * t);
    }

    public static bool? Colide(ProjEfeito e, Rectangle proj, Rectangle alvo)
    {
        Projectile pr = e.Projectile;
        switch ((int)pr.ai[0])
        {
            case Fenda:
            {
                Vector2 b = e.MP1 + e.MA.ToRotationVector2() * e.MB;
                return DistSeg(new Vector2(alvo.Center.X, alvo.Center.Y), e.MP1, b) < 24f + Math.Min(alvo.Width, alvo.Height) * 0.5f;
            }
            case Coluna:
                return Math.Abs(alvo.Center.X - pr.Center.X) < 34f + alvo.Width * 0.5f && alvo.Bottom > pr.Center.Y - 720f && alvo.Top < pr.Center.Y + 220f;
            case Redemoinho:
                return Vector2.Distance(new Vector2(alvo.Center.X, alvo.Center.Y), pr.Center) < 110f + pr.ai[2] * 10f + Math.Max(alvo.Width, alvo.Height) * 0.4f;
        }
        return null;
    }

    public static bool? PodeFerir(ProjEfeito e)
    {
        Projectile pr = e.Projectile;
        return (int)pr.ai[0] switch
        {
            Fenda => e.MT >= 18 && e.MT <= 22,
            Coluna => e.MT >= 20,
            _ => null,
        };
    }

    public static void Acertou(ProjEfeito e, NPC alvo, int dano)
    {
        Projectile pr = e.Projectile;
        DefEspada d = Def(pr);
        Color cor = Cor(pr);
        Tema tm = TemaDe(pr);
        if (tm != null && tm.Debuff > 0) alvo.AddBuff(tm.Debuff, 180);
        switch ((int)pr.ai[0])
        {
            case Voadora:
                Vfx.Estouro(alvo.Center, cor, 16f, 5, false);
                if ((int)pr.ai[2] == 1 && Meu(pr) && d != null)
                {
                    // o prisma se parte em três cacos de cor
                    for (int i = -1; i <= 1; i++)
                    {
                        int k = Projectile.NewProjectile(pr.GetSource_FromThis(), pr.Center, pr.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(i * 0.45f) * 12f,
                            ModContent.ProjectileType<ProjDisparo>(), Math.Max(1, (int)(pr.damage * 0.6f)), 2f, pr.owner, d.Tema.Projetil(i + 1),
                            ProjDisparo.Efeito | ProjDisparo.Atravessa | ProjDisparo.DaOrigem(d.Origem), 0);
                        if (k >= 0 && k < Main.maxProjectiles) Main.projectile[k].DamageType = DamageClass.Melee;
                    }
                    SoundEngine.PlaySound(SoundID.Item27, pr.Center);
                }
                break;
            case Orbital:
                Vfx.Estouro(alvo.Center, cor, 14f, 4, false);
                break;
            case Fenda:
            case Coluna:
                Vfx.Estouro(alvo.Center, cor, 22f, 6, false);
                break;
        }
    }

    public static void Morreu(ProjEfeito e)
    {
        Projectile pr = e.Projectile;
        if ((int)pr.ai[0] is Voadora or Orbital) Vfx.Estouro(pr.Center, Cor(pr), 14f, 5, false);
    }

    // ================================================================== desenho
    static void Espada(Texture2D t, Vector2 mundo, Color cor, float rot, float esc) =>
        Main.spriteBatch.Draw(t, mundo - Main.screenPosition, null, cor, rot, t.Size() / 2f, esc, SpriteEffects.None, 0f);

    public static void Desenhar(ProjEfeito e, Color luz)
    {
        Projectile pr = e.Projectile;
        Color cor = Cor(pr);
        Color claro = Color.Lerp(cor, Color.White, 0.55f);
        switch ((int)pr.ai[0])
        {
            case Voadora:
            {
                Texture2D t = Icone(pr);
                float k = Math.Min(1f, pr.timeLeft / 12f) * Math.Min(1f, e.MT / 4f + 0.4f);
                Vfx.Glow(pr.Center, cor, 24f, 0.4f * k);
                for (int i = 3; i >= 1; i--)
                    Espada(t, pr.Center - pr.velocity * i * 0.9f, Vfx.Soma(cor, 0.35f * k / i), pr.rotation, 0.95f);
                Espada(t, pr.Center, new Color(claro.R, claro.G, claro.B, 200) * (0.9f * k), pr.rotation, 0.95f);
                break;
            }
            case Orbital:
            {
                Texture2D t = Icone(pr);
                bool lancada = pr.ai[2] >= 100f;
                float k = lancada ? 1f : 0.55f + 0.45f * (e.MC + 1f) / 2f;
                Vfx.Glow(pr.Center, cor, 18f, 0.35f * k);
                if (lancada)
                    for (int i = 3; i >= 1; i--) Espada(t, pr.Center - pr.velocity * i * 0.8f, Vfx.Soma(cor, 0.3f / i), pr.rotation, 0.8f);
                Espada(t, pr.Center, Color.Lerp(luz, claro, 0.6f) * k, pr.rotation, lancada ? 0.85f : 0.7f + 0.1f * e.MC);
                break;
            }
            case Gigante:
            {
                Texture2D t = Icone(pr);
                float k = e.MEstado == 1 ? Math.Max(0f, pr.timeLeft / 30f) : 1f;
                if (e.MEstado == 0) Vfx.Feixe(pr.Center - new Vector2(0f, 140f), pr.Center, cor, 46f, 0.45f);
                Vfx.Glow(pr.Center, cor, 60f, 0.4f * k);
                Espada(t, pr.Center - new Vector2(0f, e.MEstado == 1 ? 40f : 0f), Color.White * k, pr.rotation, 3.4f);
                break;
            }
            case Redemoinho:
            {
                float r = 110f + pr.ai[2] * 10f;
                float k = Math.Min(1f, pr.timeLeft / 20f) * Math.Min(1f, e.MT / 10f);
                float g = Main.GameUpdateCount;
                Vfx.Glow(pr.Center, Vfx.Agua, r, 0.25f * k);
                for (int i = 0; i < 3; i++)
                    Vfx.Anel(pr.Center, Vfx.Agua, r * (0.35f + 0.3f * i + 0.05f * MathF.Sin(g * 0.2f + i)), 0.5f * k);
                MiticoProj.Sprite(MiticoProj.E("poco"), pr.Center, Color.White * (0.85f * k), g * 0.25f, r / 40f);
                break;
            }
            case Fenda:
            {
                Vector2 b = e.MP1 + e.MA.ToRotationVector2() * e.MB;
                if (e.MT < 18)
                {
                    float k = e.MT / 18f;
                    Vfx.Feixe(e.MP1, b, cor, 2f + 3f * k, 0.4f + 0.4f * k);
                }
                else
                {
                    float k = Math.Max(0f, pr.timeLeft / 26f);
                    Vfx.Feixe(e.MP1, b, cor, 40f * k, 0.8f * k);
                    Vfx.Feixe(e.MP1, b, Color.White, 12f * k, k);
                    ArteChefe.Linha(e.MP1, b, claro * k, 3f);
                }
                break;
            }
            case Espelho:
            {
                Texture2D t = MiticoProj.E("espelho");
                float k = e.MC > 30 ? 0.45f : 1f;
                Player dono = Dono(pr);
                Vfx.Glow(pr.Center, cor, 22f, 0.35f * k);
                for (int i = 3; i >= 1; i--)
                {
                    float a = AnguloEspelho(pr, i * 0.13f);
                    MiticoProj.Sprite(t, dono.Center + a.ToRotationVector2() * 76f, Vfx.Soma(cor, 0.3f * k / i), a + MathHelper.PiOver2, 0.8f);
                }
                MiticoProj.Sprite(t, pr.Center, Color.Lerp(luz, Color.White, 0.6f) * k, pr.rotation, 0.8f);
                if (e.MC <= 0 && Main.GameUpdateCount % 40 < 6) Vfx.Estrela(pr.Center + new Vector2(-4f, -8f).RotatedBy(pr.rotation), Color.White, 6f, 0f, 0.8f);
                break;
            }
            case Coluna:
            {
                Vector2 topo = pr.Center - new Vector2(0f, 720f), baixo = pr.Center + new Vector2(0f, 220f);
                if (e.MT < 20)
                {
                    float k = e.MT / 20f;
                    Vfx.Feixe(topo, baixo, Vfx.Fogo, 4f, 0.5f * k);
                    Vfx.Glow(pr.Center, Vfx.Fogo, 30f * k, 0.4f);
                    MiticoProj.Sprite(MiticoProj.E("sol_negro"), pr.Center - new Vector2(0f, 260f), Color.White * k, Main.GameUpdateCount * 0.05f, 0.6f + 0.4f * k);
                }
                else
                {
                    float k = Math.Min(1f, pr.timeLeft / 10f);
                    Vfx.Feixe(topo, baixo, Vfx.Brasa, 70f, 0.75f * k);
                    Vfx.Feixe(topo, baixo, new Color(255, 230, 180), 22f, 0.9f * k);
                    Vfx.Glow(pr.Center, Vfx.Fogo, 80f, 0.5f * k);
                    MiticoProj.Sprite(MiticoProj.E("sol_negro"), pr.Center - new Vector2(0f, 260f), Color.White * k, Main.GameUpdateCount * 0.05f, 1f);
                }
                break;
            }
        }
    }
}
