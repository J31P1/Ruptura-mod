using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes.LuaRestaurada;

// Efeitos do Senhor da Lua Restaurado. No Bunny Loader o BlendState passado ao SpriteBatch não muda nada, então todo brilho
// é somado com o truque do alfa pré-multiplicado: tinta com alfa 0 soma a cor ao que já está na tela.
static class VfxLua
{
    public static Texture2D Brilho => ArteLua.T("Brilho");
    public static Texture2D FeixeT => ArteLua.T("Feixe");
    public static Texture2D EstrelaT => ArteLua.T("Estrela");
    public static Color Soma(Color c, float k = 1f) =>
        new Color((int)Math.Min(255, c.R * k), (int)Math.Min(255, c.G * k), (int)Math.Min(255, c.B * k), 0);

    public static void Glow(Vector2 mundo, Color c, float raio, float k = 1f) => Glow(Brilho, mundo, c, raio, k, 0f);

    public static void Glow(Texture2D tex, Vector2 mundo, Color c, float raio, float k, float rot)
    {
        Main.spriteBatch.Draw(tex, mundo - Main.screenPosition, null, Soma(c, k), rot, tex.Size() / 2f, raio * 2f / tex.Width, SpriteEffects.None, 0f);
    }

    // feixe macio de a até b, com largura em pixels
    public static void Feixe(Vector2 a, Vector2 b, Color c, float largura, float k = 1f)
    {
        Texture2D t = FeixeT;
        Vector2 d = b - a;
        Main.spriteBatch.Draw(t, a - Main.screenPosition, null, Soma(c, k), d.ToRotation(), new Vector2(0f, t.Height / 2f),
            new Vector2(d.Length() / t.Width, largura / t.Height), SpriteEffects.None, 0f);
    }

    public static Color Arco(float h)
    {
        h = (h % 1f + 1f) % 1f;
        return Main.hslToRgb(h, 1f, 0.62f);
    }

    public static Texture2D? Vanilla(int id)
    {
        try
        {
            Main.instance.LoadProjectile(id);
            Texture2D t = TextureAssets.Projectile[id].Value;
            return t.IsNull ? null : t;
        }
        catch (Exception) { return null; }
    }
}

// Raio mortal genérico: núcleo branco, corpo colorido e um halo largo, com clarão na boca e faíscas no fim.
// ai[0] = chefe (ou -1), ai[1] = ângulo inicial, ai[2] = giro por tique
public abstract class RaioLunarBase : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    protected virtual float Largura => 70f;
    protected virtual int Duracao => 150;
    protected virtual float Comp => 3200f;
    protected virtual Color Cor => ArteLua.Ciano;
    protected virtual bool DoisLados => false;
    protected virtual bool Ancorado => true;
    protected virtual Vector2 Origem(SenhorDaLuaRestaurado c) => c.PontoCoracao;
    protected virtual float Angulo(SenhorDaLuaRestaurado c) => Projectile.ai[1] + Projectile.ai[2] * Projectile.localAI[0];
    protected int T => (int)Projectile.localAI[0];

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 20;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = Duracao;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.hide = false;
    }

    protected float Abre => Math.Min(1f, Projectile.localAI[0] / 8f) * (Projectile.timeLeft < 14 ? Projectile.timeLeft / 14f : 1f);
    protected Vector2 Inicio => DoisLados ? Projectile.Center - Projectile.rotation.ToRotationVector2() * Comp : Projectile.Center;
    protected Vector2 Fim => Projectile.Center + Projectile.rotation.ToRotationVector2() * Comp;

    public override void AI()
    {
        SenhorDaLuaRestaurado c = ArteLua.Chefe(Projectile.ai[0]);
        if (Ancorado)
        {
            if (c == null) { Projectile.Kill(); return; }
            Projectile.Center = Origem(c);
        }
        Projectile.velocity = Vector2.Zero;
        Projectile.rotation = c != null || !Ancorado ? Angulo(c) : Projectile.ai[1];
        Projectile.localAI[0]++;
        Extra(c);
        if (!Main.dedServ)
        {
            Vector2 a = Inicio, b = Fim;
            for (int k = 0; k < 14; k++)
                Lighting.AddLight(Vector2.Lerp(a, b, k / 14f), Cor.R / 320f, Cor.G / 320f, Cor.B / 320f);
            for (int k = 0; k < 3; k++)
            {
                Vector2 v = Projectile.rotation.ToRotationVector2().RotatedByRandom(0.9) * Main.rand.NextFloat(8f, 22f);
                Dust f = Dust.NewDustPerfect(Projectile.Center, k == 0 ? DustID.RainbowMk2 : DustID.Vortex, v, 0, k == 0 ? Main.hslToRgb(Main.rand.NextFloat(), 1f, 0.7f) : default, 2.2f);
                f.noGravity = true;
            }
            for (int k = 0; k < 2; k++)
            {
                Vector2 p = Vector2.Lerp(a, b, Main.rand.NextFloat());
                Dust d = Dust.NewDustPerfect(p + Main.rand.NextVector2Circular(Largura * 0.4f, Largura * 0.4f), DustID.Vortex,
                    Projectile.rotation.ToRotationVector2().RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-4f, 4f), 0, default, 1.8f);
                d.noGravity = true;
            }
        }
    }

    protected virtual void Extra(SenhorDaLuaRestaurado c) { }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (Projectile.localAI[0] < 6 || Projectile.timeLeft < 8)
            return false;
        float _ = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Inicio, Fim, Largura * 0.55f, ref _);
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info) => target.AddBuff(BuffID.OnFire3, 180);

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        float w = Largura * Abre;
        if (w <= 0.5f)
            return false;
        uint g = Main.GameUpdateCount;
        float pul = 1f + 0.14f * (float)Math.Sin(g * 0.7f + Projectile.whoAmI);
        Vector2 a = Inicio, b = Fim;
        Vector2 dir = Projectile.rotation.ToRotationVector2();
        Vector2 nor = dir.RotatedBy(MathHelper.PiOver2);
        Color cor = Cor;
        Color cor2 = Color.Lerp(cor, VfxLua.Arco(g * 0.006f + Projectile.whoAmI * 0.13f), 0.45f);
        float L = Vector2.Distance(a, b);

        // corpo em cinco camadas: névoa larga colorida, corpo, miolo e núcleo branco
        VfxLua.Feixe(a, b, cor2, w * 4.4f * pul, 0.3f);
        VfxLua.Feixe(a, b, cor, w * 2.7f * pul, 0.6f);
        VfxLua.Feixe(a, b, cor, w * 1.4f * pul, 1f);
        VfxLua.Feixe(a, b, Color.White, w * 0.65f, 1f);
        VfxLua.Feixe(a, b, Color.White, w * 0.3f, 1f);

        // só o trecho do raio que aparece na tela recebe os efeitos por ponto
        Vector2 centroTela = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) / 2f;
        float meio = Vector2.Dot(centroTela - a, dir);
        float raioTela = (Main.screenWidth + Main.screenHeight) * 0.6f;
        float s0 = Math.Max(0f, meio - raioTela), s1 = Math.Min(L, meio + raioTela);
        if (s1 > s0)
        {
            // hélice dupla girando em volta do raio
            const float Passo = 44f;
            float desl = (g * 20f) % Passo;
            for (float s = s0 - desl; s < s1; s += Passo)
            {
                if (s < 0f)
                    continue;
                Vector2 p = a + dir * s;
                float onda = (float)Math.Sin(s * 0.011f - g * 0.25f) * w * 1.05f;
                VfxLua.Glow(p + nor * onda, cor2, w * 0.36f, 0.8f);
                VfxLua.Glow(p - nor * onda, cor, w * 0.36f, 0.8f);
            }
            // descargas elétricas em ziguezague, refeitas a cada 3 quadros
            var rng = new Random((int)(g / 3) * 31 + Projectile.whoAmI * 7);
            for (int r = 0; r < 3; r++)
            {
                Vector2 ant = a + dir * s0 + nor * (float)(rng.NextDouble() - 0.5) * w;
                float s = s0;
                while (s < s1)
                {
                    s += 50f + (float)rng.NextDouble() * 90f;
                    Vector2 prox = a + dir * Math.Min(s, s1) + nor * (float)(rng.NextDouble() - 0.5) * w * 2.4f;
                    VfxLua.Feixe(ant, prox, cor2, 12f, 0.9f);
                    VfxLua.Feixe(ant, prox, Color.White, 4f, 1f);
                    ant = prox;
                }
            }
            // anéis de energia correndo pelo raio
            float fase = (g * 34f) % 260f;
            for (float s = fase; s < s1 + w; s += 260f)
            {
                if (s < s0 - w)
                    continue;
                VfxLua.Glow(a + dir * s, cor, w * 1.9f, 0.3f);
                VfxLua.Glow(a + dir * s, Color.White, w * 1.1f, 0.45f);
            }
        }

        // boca do raio: clarão em camadas, duas estrelas girando ao contrário e pulsos que se abrem
        VfxLua.Glow(Projectile.Center, cor2, w * 4.2f * pul, 0.55f);
        VfxLua.Glow(Projectile.Center, cor, w * 2.5f * pul, 1f);
        VfxLua.Glow(Projectile.Center, Color.White, w * 1.15f, 1f);
        VfxLua.Glow(VfxLua.EstrelaT, Projectile.Center, cor, w * 4.6f * pul, 0.9f, g * 0.05f);
        VfxLua.Glow(VfxLua.EstrelaT, Projectile.Center, cor2, w * 3.2f, 0.85f, -g * 0.08f + 0.4f);
        for (int k = 0; k < 3; k++)
        {
            float q = ((g + k * 10) % 30) / 30f;
            VfxLua.Glow(Projectile.Center, cor2, w * (1.2f + 5.5f * q), 0.45f * (1f - q));
        }
        return false;
    }
}

// Raio mortal da cabeça (o do Senhor da Lua original, bem mais largo): varre devagar.
public class ProjRaioCabeca : RaioLunarBase
{
    protected override float Largura => 210f;
    protected override int Duracao => 110;
    protected override Vector2 Origem(SenhorDaLuaRestaurado c) => c.PontoCabeca;
    protected override float Angulo(SenhorDaLuaRestaurado c)
    {
        float p = MathHelper.Clamp(Projectile.localAI[0] / Duracao, 0f, 1f);
        float s = p * p * (3f - 2f * p);
        return Projectile.ai[1] + Projectile.ai[2] * s * Duracao;
    }
}

// Coroa de raios: oito raios saem do coração e giram juntos.
public class ProjRaioCoroa : RaioLunarBase
{
    protected override float Largura => 96f;
    protected override int Duracao => 150;
    protected override float Angulo(SenhorDaLuaRestaurado c)
    {
        // acelera no começo e freia no fim
        float p = MathHelper.Clamp(Projectile.localAI[0] / Duracao, 0f, 1f);
        float s = p * p * (3f - 2f * p);
        return Projectile.ai[1] + Projectile.ai[2] * s * Duracao;
    }
}

// Grade celeste: raio parado que corta a tela inteira nos dois sentidos.
public class ProjRaioGrade : RaioLunarBase
{
    protected override float Largura => 84f;
    protected override int Duracao => 36;
    protected override float Comp => 2600f;
    protected override bool DoisLados => true;
    protected override bool Ancorado => false;
    protected override Color Cor => new(170, 140, 255);
    protected override float Angulo(SenhorDaLuaRestaurado c) => Projectile.ai[1];
}

// Raio curto de um Olho Verdadeiro, mirado no jogador.
public class ProjRaioOlhoV : RaioLunarBase
{
    protected override float Largura => 72f;
    protected override int Duracao => 44;
    protected override float Comp => 2400f;
    protected override bool Ancorado => false;
    protected override Color Cor => new(110, 255, 170);
    protected override float Angulo(SenhorDaLuaRestaurado c) => Projectile.ai[1];
}

// Prisma do fim: sete raios coloridos saem da cabeça abertos em leque e se fecham sobre o jogador.
// ai[1] = índice (0..6), ai[2] = jogador
public class ProjRaioPrisma : RaioLunarBase
{
    protected override float Largura => 64f;
    protected override int Duracao => 160;
    protected override Color Cor => VfxLua.Arco(Projectile.ai[1] / 7f + Main.GameUpdateCount * 0.004f);
    protected override Vector2 Origem(SenhorDaLuaRestaurado c) => c.PontoCabeca;

    protected override float Angulo(SenhorDaLuaRestaurado c)
    {
        Player p = Main.player[Math.Clamp((int)Projectile.ai[2], 0, Main.maxPlayers - 1)];
        float alvo = (p.Center - Projectile.Center).ToRotation();
        if (Projectile.localAI[1] == 0f)
            Projectile.localAI[1] = alvo + 0.0001f;
        // a mira segue o jogador com atraso; o leque fecha de 70° até 4°
        float mira = Projectile.localAI[1];
        float dif = MathHelper.WrapAngle(alvo - mira);
        Projectile.localAI[1] = mira + dif * 0.06f;
        float p01 = MathHelper.Clamp(Projectile.localAI[0] / 75f, 0f, 1f);
        float leque = MathHelper.Lerp(1.2f, 0.07f, p01 * p01);
        return Projectile.localAI[1] + (Projectile.ai[1] - 3f) / 3f * leque;
    }
}

// Projéteis fantasmagóricos do Senhor da Lua original: olho que persegue, esfera que espera e dispara, e raio rápido.
// ai[0] = tipo (0 olho, 1 esfera, 2 raio), ai[1] = jogador, ai[2] = espera antes de atacar
public class ProjFantasma : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 8;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 28;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 420;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    int Tipo => (int)Projectile.ai[0];
    Player Alvo => Main.player[Math.Clamp((int)Projectile.ai[1], 0, Main.maxPlayers - 1)];

    public override void AI()
    {
        Projectile.localAI[0]++;
        float t = Projectile.localAI[0];
        float espera = Projectile.ai[2];
        if (t == 1f)
        {
            Vector2 c0 = Projectile.Center;
            Projectile.width = Projectile.height = Tipo == 1 ? 76 : Tipo == 0 ? 58 : 44;
            Projectile.Center = c0;
        }
        switch (Tipo)
        {
            case 0: // olho: sai em arco, freia e depois persegue
                if (t < espera)
                    Projectile.velocity *= 0.965f;
                else if (t < espera + 70)
                {
                    Vector2 quer = (Alvo.Center - Projectile.Center).SafeNormalize(Vector2.UnitY) * 17f;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, quer, 0.07f);
                }
                Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
                break;
            case 1: // esfera: parada até a hora, depois dispara reto onde o jogador estava
                if (t < espera)
                    Projectile.velocity *= 0.9f;
                else if (t == espera || Projectile.localAI[1] == 0f && t > espera)
                {
                    Projectile.localAI[1] = 1f;
                    Projectile.velocity = (Alvo.Center - Projectile.Center).SafeNormalize(Vector2.UnitY) * 4f;
                    if (!Main.dedServ)
                        Terraria.Audio.SoundEngine.PlaySound(SoundID.Item125, Projectile.Center);
                }
                else if (Projectile.velocity.Length() < 28f)
                    Projectile.velocity *= 1.08f;
                Projectile.rotation += 0.1f;
                break;
            default: // raio fantasma: reto e rápido
                Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
                break;
        }
        if (!Main.dedServ)
        {
            Lighting.AddLight(Projectile.Center, 0.2f, 0.7f, 0.6f);
            if (Main.rand.NextBool(3))
                Dust.NewDustPerfect(Projectile.Center, DustID.Vortex, -Projectile.velocity * 0.2f, 0, default, 1.2f).noGravity = true;
        }
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        int id = Tipo == 0 ? ProjectileID.PhantasmalEye : Tipo == 1 ? ProjectileID.PhantasmalSphere : ProjectileID.PhantasmalBolt;
        Texture2D? texN = VfxLua.Vanilla(id);
        float s = Tipo == 1 ? 3.3f : Tipo == 0 ? 2.6f : 2.3f;
        float pul = 1f + 0.15f * (float)Math.Sin(Main.GameUpdateCount * 0.4f + Projectile.whoAmI);
        Color cor2 = Color.Lerp(ArteLua.Ciano, VfxLua.Arco(Main.GameUpdateCount * 0.008f + Projectile.whoAmI * 0.1f), 0.35f);
        // rastro de brilho largo
        for (int i = Projectile.oldPos.Length - 1; i >= 0; i--)
        {
            if (Projectile.oldPos[i] == Vector2.Zero)
                continue;
            float k = 1f - i / (float)Projectile.oldPos.Length;
            VfxLua.Glow(Projectile.oldPos[i] + Projectile.Size / 2f, i % 2 == 0 ? ArteLua.Ciano : cor2, 26f * k * s, 0.55f * k);
        }
        VfxLua.Glow(Projectile.Center, cor2, 64f * s * pul, 0.45f);
        VfxLua.Glow(Projectile.Center, ArteLua.Ciano, 38f * s, 0.9f);
        VfxLua.Glow(VfxLua.EstrelaT, Projectile.Center, cor2, 54f * s * pul, 0.75f, Main.GameUpdateCount * 0.07f + Projectile.whoAmI);
        if (texN.HasValue)
        {
            Texture2D tex = texN.Value;
            Rectangle src = new(0, 0, tex.Width, tex.Height);
            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, src, Color.White, Projectile.rotation, src.Size() / 2f, s, SpriteEffects.None, 0f);
        }
        VfxLua.Glow(Projectile.Center, Color.White, 12f * s, 0.85f);
        return false;
    }
}

// Olho Verdadeiro de Cthulhu flutuando ao redor do jogador. Mira, avisa e solta um raio; depois some.
// ai[0] = chefe, ai[1] = ângulo inicial na órbita, ai[2] = atraso do disparo
public class ProjOlhoVerdadeiro : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    const int Vida = 250;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 60;
        Projectile.hostile = false;
        Projectile.friendly = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = Vida;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override bool? CanDamage() => false;

    public override void AI()
    {
        var c = ArteLua.Chefe(Projectile.ai[0]);
        if (c == null) { Projectile.Kill(); return; }
        Player p = Main.player[c.NPC.target];
        float t = ++Projectile.localAI[0];
        float ang = Projectile.ai[1] + t * 0.012f;
        Vector2 quer = p.Center + ang.ToRotationVector2() * 560f;
        Projectile.Center = Vector2.Lerp(Projectile.Center, quer, 0.08f);
        Projectile.rotation = (p.Center - Projectile.Center).ToRotation();
        int disparo = (int)Projectile.ai[2];
        // dois disparos por olho
        for (int n = 0; n < 2; n++)
        {
            int ti = disparo + n * 85;
            if (t == ti - 30 && Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ProjAviso>(), 0, 0f,
                    Main.myPlayer, 2400f, Projectile.rotation, 7);
            if (t == ti - 30)
                Projectile.localAI[1] = Projectile.rotation;
            if (t == ti && Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ProjRaioOlhoV>(),
                    Projectile.damage, 0f, Main.myPlayer, -1, Projectile.localAI[1], 0f);
            if (t == ti)
                ArteLua.Tocar("raio_peito", Projectile.Center, 0.5f);
            if (t >= ti - 30 && t < ti + 40)
                Projectile.rotation = Projectile.localAI[1];
        }
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        float a = Math.Min(1f, Projectile.localAI[0] / 20f) * Math.Min(1f, Projectile.timeLeft / 20f);
        VfxLua.Glow(Projectile.Center, new Color(110, 255, 170), 90f, 0.7f * a);
        Texture2D tex = default;
        bool tem = false;
        try
        {
            Main.instance.LoadNPC(NPCID.MoonLordFreeEye);
            tex = TextureAssets.Npc[NPCID.MoonLordFreeEye].Value;
            tem = !tex.IsNull;
        }
        catch (Exception) { }
        if (tem)
        {
            int q = Math.Max(1, Main.npcFrameCount[NPCID.MoonLordFreeEye]);
            Rectangle src = new(0, 0, tex.Width, tex.Height / q);
            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, src, Color.White * a, Projectile.rotation - MathHelper.PiOver2,
                src.Size() / 2f, 1.3f, SpriteEffects.None, 0f);
        }
        VfxLua.Glow(Projectile.Center + Projectile.rotation.ToRotationVector2() * 18f, Color.White, 18f, a);
        return false;
    }
}

// Anel de choque da Supernova: cresce a partir do coração; tem uma brecha por onde dá para passar.
// ai[0] = ângulo da brecha, ai[1] = velocidade de crescimento
public class ProjAnelSupernova : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    const float Brecha = 0.42f;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 20;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 150;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    float Raio => Projectile.localAI[0] * (Projectile.ai[1] <= 0f ? 20f : Projectile.ai[1]);

    public override void AI()
    {
        Projectile.velocity = Vector2.Zero;
        Projectile.localAI[0]++;
    }

    bool NaBrecha(float ang) => Math.Abs(MathHelper.WrapAngle(ang - Projectile.ai[0])) < Brecha;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        Vector2 c = new Vector2(targetHitbox.Center.X, targetHitbox.Center.Y);
        float d = Vector2.Distance(c, Projectile.Center);
        if (Math.Abs(d - Raio) > 60f)
            return false;
        return !NaBrecha((c - Projectile.Center).ToRotation());
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info) => target.AddBuff(BuffID.OnFire3, 180);

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        float r = Raio;
        float a = Math.Min(1f, Projectile.timeLeft / 30f);
        int n = (int)MathHelper.Clamp(r * MathHelper.TwoPi / 44f, 24, 320);
        for (int i = 0; i < n; i++)
        {
            float ang = i / (float)n * MathHelper.TwoPi;
            if (NaBrecha(ang))
                continue;
            Vector2 p = Projectile.Center + ang.ToRotationVector2() * r;
            if (Math.Abs(p.X - Main.screenPosition.X - Main.screenWidth / 2f) > Main.screenWidth || Math.Abs(p.Y - Main.screenPosition.Y - Main.screenHeight / 2f) > Main.screenHeight)
                continue;
            VfxLua.Glow(p, VfxLua.Arco(0.45f + i / (float)n * 0.25f + Main.GameUpdateCount * 0.01f), 92f, 0.55f * a);
            VfxLua.Glow(p, VfxLua.Arco(0.5f + i / (float)n * 0.25f), 50f, 0.8f * a);
            VfxLua.Glow(p, Color.White, 24f, 0.9f * a);
        }
        return false;
    }
}

// Clarão que cobre a tela por alguns quadros (Supernova, rugidos). ai[0] = força (0..1)
public class ProjClarao : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.hostile = false;
        Projectile.friendly = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 24;
        Projectile.tileCollide = false;
    }

    public override bool? CanDamage() => false;

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        float k = Projectile.ai[0] <= 0f ? 1f : Projectile.ai[0];
        float a = (Projectile.timeLeft / 24f) * k;
        Main.spriteBatch.Draw(ArteChefe.Pixel, new Rectangle(-200, -200, Main.screenWidth + 400, Main.screenHeight + 400), new Rectangle(0, 0, 1, 1),
            Color.Lerp(Color.White, ArteLua.Ciano, 0.25f) * a);
        return false;
    }
}

// Carga de energia: brilho que cresce sobre um ponto do chefe enquanto ele junta luz (ai[0] = chefe, ai[1] = duração, ai[2] = 0 coração / 1 cabeça)
public class ProjCargaLunar : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.hostile = false;
        Projectile.friendly = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 600;
        Projectile.tileCollide = false;
    }

    public override bool? CanDamage() => false;

    public override void AI()
    {
        var c = ArteLua.Chefe(Projectile.ai[0]);
        if (c == null || Projectile.localAI[0] >= Projectile.ai[1]) { Projectile.Kill(); return; }
        Projectile.localAI[0]++;
        Projectile.Center = Projectile.ai[2] == 1f ? c.PontoCabeca : c.PontoCoracao;
        if (!Main.dedServ)
        {
            float p = Projectile.localAI[0] / Math.Max(1f, Projectile.ai[1]);
            for (int k = 0; k < 3; k++)
            {
                Vector2 de = Projectile.Center + Main.rand.NextVector2CircularEdge(500f, 500f) * (1.2f - p * 0.5f);
                Dust d = Dust.NewDustPerfect(de, k == 0 ? DustID.PinkTorch : DustID.Vortex, (Projectile.Center - de) * 0.06f, 0, default, 2f);
                d.noGravity = true;
            }
            Lighting.AddLight(Projectile.Center, 1f * p, 2f * p, 1.6f * p);
        }
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        float p = Projectile.localAI[0] / Math.Max(1f, Projectile.ai[1]);
        float pul = 1f + 0.15f * (float)Math.Sin(Main.GameUpdateCount * 0.4f);
        VfxLua.Glow(Projectile.Center, ArteLua.Ciano, (60f + 260f * p) * pul, 0.8f);
        VfxLua.Glow(Projectile.Center, Color.White, (20f + 90f * p) * pul, 1f);
        VfxLua.Glow(VfxLua.EstrelaT, Projectile.Center, VfxLua.Arco(Main.GameUpdateCount * 0.01f), (120f + 500f * p), 0.6f * p, Main.GameUpdateCount * 0.03f);
        return false;
    }
}
