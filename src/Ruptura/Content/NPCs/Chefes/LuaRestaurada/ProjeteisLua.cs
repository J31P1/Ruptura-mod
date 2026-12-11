using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes.LuaRestaurada;

static class ArteLua
{
    public static readonly Color Ciano = new(120, 255, 210);
    public static Texture2D T(string nome) =>
        ModContent.Request<Texture2D>("Ruptura/Content/NPCs/Chefes/LuaRestaurada/" + nome, AssetRequestMode.ImmediateLoad).Value;
    public static SoundStyle Som(string nome, float volume = 1f) =>
        new("Ruptura/Assets/Sons/Chefes/SenhorDaLuaRestaurado/" + nome) { Volume = volume, MaxInstances = 3 };

    public static void Tocar(string nome, Vector2 pos, float volume = 1f)
    {
        if (Main.dedServ)
            return;
        try { SoundEngine.PlaySound(Som(nome, volume), pos); }
        catch (Exception) { SoundEngine.PlaySound(SoundID.Item122, pos); }
    }

    public static SenhorDaLuaRestaurado Chefe(float indice)
    {
        int i = (int)indice;
        if (i < 0 || i >= Main.maxNPCs)
            return null;
        NPC n = Main.npc[i];
        return n.active && n.ModNPC is SenhorDaLuaRestaurado s ? s : null;
    }
}

// Tentáculo que sai do quadril do chefe e bate no chão no ponto do projétil. Na batida solta duas ondas de choque.
// ai[0] = chefe, ai[1] = batida (só para o ritmo do som)
public class ProjTentaculo : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    const int Desce = 18, Segura = 14, Some = 12;
    Vector2 pivo, ponta;
    float ang;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 20;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = Desce + Segura + Some;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    int T => Desce + Segura + Some - Projectile.timeLeft;

    // largura do tentáculo: cresce com o comprimento e com o tamanho do chefe, e incha na batida
    float Largura
    {
        get
        {
            float comp = Vector2.Distance(pivo, ponta);
            float baseL = Math.Max(90f, comp * 0.16f);
            float inchar = T >= Desce && T < Desce + 8 ? 1f + 0.45f * (1f - (T - Desce) / 8f) : 1f;
            return baseL * inchar;
        }
    }

    public override void AI()
    {
        var chefe = ArteLua.Chefe(Projectile.ai[0]);
        if (chefe == null)
        {
            Projectile.Kill();
            return;
        }
        Projectile.velocity = Vector2.Zero;
        pivo = chefe.NPC.Center + FolhaLua.Tentaculos * chefe.NPC.scale;
        Vector2 d = Projectile.Center - pivo;
        float fim = d.ToRotation();
        float lado = d.X >= 0 ? 1f : -1f;
        float k = Math.Min(1f, T / (float)Desce);
        ang = fim - lado * 1.7f * (1f - k * k);
        ponta = pivo + ang.ToRotationVector2() * (d.Length() + 12f);
        if (T == Desce)
        {
            if (!Main.dedServ)
            {
                float dist = Vector2.Distance(Main.LocalPlayer.Center, Projectile.Center);
                if (dist < 2400f)
                    TremorTela.Somar(18f * (1f - dist / 2400f));
                // terra e luz voando para todo lado
                for (int i = 0; i < 90; i++)
                {
                    Dust pd = Dust.NewDustDirect(Projectile.Center - new Vector2(160f, 20f), 320, 30, i % 3 == 0 ? DustID.Dirt : DustID.Vortex,
                        Main.rand.NextFloat(-14f, 14f), -Main.rand.NextFloat(4f, 18f), 0, default, i % 3 == 0 ? 1.8f : 2.4f);
                    pd.noGravity = i % 3 != 0;
                }
                ArteLua.Tocar("acoite", Projectile.Center, 1f);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
            }
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                for (int s = -1; s <= 1; s += 2)
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ProjChoque>(),
                        Projectile.damage, 0f, Main.myPlayer, s);
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ProjImpactoLunar>(),
                    Projectile.damage, 0f, Main.myPlayer);
                // pedaços de chão arremessados
                for (int i = 0; i < 6; i++)
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center - new Vector2(0f, 20f),
                        new Vector2(Main.rand.NextFloat(-9f, 9f), -Main.rand.NextFloat(10f, 17f)), ModContent.ProjectileType<ProjChefe>(),
                        Projectile.damage / 2, 0f, Main.myPlayer, 88 + Main.rand.Next(4), ProjChefe.Gravidade | ProjChefe.Gira | ProjChefe.Brilho | ProjChefe.Cor(7), 1.6f);
            }
        }
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (T < 8 || T > Desce + Segura)
            return false;
        float _ = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), pivo, ponta, Largura * 0.7f, ref _);
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        if (pivo == Vector2.Zero)
            return false;
        Texture2D t = ArteLua.T("Tentaculo");
        float comp = Vector2.Distance(pivo, ponta);
        float a = Projectile.timeLeft < Some ? Projectile.timeLeft / (float)Some : 1f;
        Color c = Color.Lerp(lightColor, Color.White, 0.6f) * a;
        // o sprite aponta para baixo: gira para seguir o ângulo, estica até a ponta e engrossa junto (incha no impacto)
        float sx = Largura / t.Width;
        Main.spriteBatch.Draw(t, pivo - Main.screenPosition, null, c, ang - MathHelper.PiOver2, new Vector2(t.Width / 2f, 0f),
            new Vector2(sx, comp / t.Height), SpriteEffects.None, 0f);
        if (T >= Desce - 2 && T < Desce + 10)
        {
            float k = 1f - Math.Abs(T - Desce) / 10f;
            VfxLua.Glow(ponta, ArteLua.Ciano, 160f * k + 40f, 0.9f * k);
        }
        return false;
    }
}

// Onda de choque que corre rente ao chão. ai[0] = direção (-1 ou 1). Pule por cima.
public class ProjChoque : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetDefaults()
    {
        Projectile.width = 120;
        Projectile.height = 340;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 100;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        Projectile.velocity = new Vector2((Projectile.ai[0] >= 0 ? 1f : -1f) * 12f, 0f);
        // acompanha o relevo: procura o topo do chão perto do pé da onda
        int x = (int)((Projectile.Center.X + Projectile.velocity.X) / 16f);
        int y0 = (int)((Projectile.position.Y + Projectile.height) / 16f) - 4;
        bool achou = false;
        for (int y = y0; y < y0 + 10; y++)
        {
            if (!WorldGen.InWorld(x, y, 2))
                break;
            Tile t = Main.tile[x, y];
            if (t.HasTile && (Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]))
            {
                Projectile.position.Y = y * 16f - Projectile.height;
                achou = true;
                break;
            }
        }
        if (!achou && Projectile.timeLeft > 12)
            Projectile.timeLeft = 12;
        if (!Main.dedServ && Main.rand.NextBool(2))
            for (int q = 0; q < 3; q++) Dust.NewDustDirect(new Vector2(Projectile.position.X, Projectile.position.Y + Projectile.height - 8), Projectile.width, 8, DustID.Vortex, 0f, -6f, 0, default, 2.2f).noGravity = true;
        Lighting.AddLight(Projectile.Center, 0.2f, 0.7f, 0.55f);
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        float a = Projectile.timeLeft < 12 ? Projectile.timeLeft / 12f : 1f;
        Vector2 pe = new(Projectile.Center.X, Projectile.position.Y + Projectile.height);
        Color cor2 = Color.Lerp(ArteLua.Ciano, VfxLua.Arco(Main.GameUpdateCount * 0.01f), 0.4f);
        VfxLua.Glow(pe - new Vector2(0f, Projectile.height * 0.4f), cor2, Projectile.height * 0.75f, 0.35f * a);
        for (int k = -5; k <= 5; k++)
        {
            float alt = Projectile.height * (0.5f + 0.5f * (float)Math.Abs(Math.Sin(Main.GameUpdateCount * 0.3f + k)));
            Vector2 b = pe + new Vector2(k * 12f, 0f);
            VfxLua.Feixe(b, b - new Vector2(-Projectile.velocity.X * 1.6f, alt), k % 2 == 0 ? ArteLua.Ciano : cor2, 44f, 0.7f * a);
        }
        VfxLua.Feixe(pe, pe - new Vector2(0f, Projectile.height * 0.95f), Color.White, 26f, a);
        VfxLua.Glow(VfxLua.EstrelaT, pe - new Vector2(0f, Projectile.height * 0.95f), cor2, 110f, 0.8f * a, Main.GameUpdateCount * 0.1f);
        VfxLua.Glow(pe, ArteLua.Ciano, 240f, 0.8f * a);
        VfxLua.Glow(pe, Color.White, 80f, 0.8f * a);
        return false;
    }
}

// Braço espectral que varre a arena. Quem é pego vai até o coração do chefe (GarraPlayer). ai[0] = chefe
public class ProjMao : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    const float Esc = 1.8f;

    public override void SetDefaults()
    {
        Projectile.width = 110;
        Projectile.height = 80;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 160;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        if (ArteLua.Chefe(Projectile.ai[0]) == null)
        {
            Projectile.Kill();
            return;
        }
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (!Main.dedServ && Main.rand.NextBool(2))
            Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Vortex, -Projectile.velocity.X * 0.2f, 0f, 100, default, 1.4f).noGravity = true;
        Lighting.AddLight(Projectile.Center, 0.3f, 0.9f, 0.7f);
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info)
    {
        if (target.whoAmI == Main.myPlayer)
            target.GetModPlayer<GarraPlayer>().Agarrar((int)Projectile.ai[0]);
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        Texture2D t = ArteLua.T("Braco");
        Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        // a mão (ponta de baixo do sprite) vai na frente; o ombro fica para trás
        Vector2 centro = Projectile.Center - dir * (t.Height * Esc / 2f - 30f);
        float rot = Projectile.rotation - MathHelper.PiOver2;
        float a = Projectile.timeLeft < 20 ? Projectile.timeLeft / 20f : 1f;
        Vector2 o = t.Size() / 2f;
        Main.spriteBatch.Draw(t, centro - Main.screenPosition, null, ArteLua.Ciano * (0.35f * a), rot, o, Esc * 1.12f, SpriteEffects.None, 0f);
        Main.spriteBatch.Draw(t, centro - Main.screenPosition, null, Color.Lerp(Color.White, ArteLua.Ciano, 0.45f) * (0.85f * a), rot, o, Esc, SpriteEffects.None, 0f);
        return false;
    }
}

// Quem foi agarrado: é puxado até o coração. Se o chefe perder 2% da vida nesse tempo, solta; senão, raio à queima-roupa.
public class GarraPlayer : ModPlayer
{
    int chefe = -1, tempo, vidaInicio;
    public bool Preso => chefe >= 0;

    public void Agarrar(int npc)
    {
        if (chefe >= 0 || Player.dead)
            return;
        var s = ArteLua.Chefe(npc);
        if (s == null)
            return;
        chefe = npc;
        tempo = 0;
        vidaInicio = s.NPC.life;
        ArteLua.Tocar("agarrar", Player.Center, 0.9f);
        CombatText.NewText(Player.getRect(), ArteLua.Ciano, SenhorDaLuaRestaurado.TextoAcerte.Value, true);
    }

    public override void PostUpdate()
    {
        if (chefe < 0)
            return;
        var s = ArteLua.Chefe(chefe);
        if (s == null || Player.dead)
        {
            chefe = -1;
            return;
        }
        tempo++;
        Vector2 alvo = s.PontoCoracao + new Vector2(0f, 30f);
        Player eu = Player;   // Player é um ponteiro: a cópia mexe no mesmo jogador
        eu.Center = Vector2.Lerp(eu.Center, alvo, 0.14f);
        Player.velocity = Vector2.Zero;
        Player.fallStart = (int)(Player.position.Y / 16f);
        if (Main.rand.NextBool(2))
            Dust.NewDustPerfect(Vector2.Lerp(Player.Center, s.PontoCoracao, Main.rand.NextFloat()), DustID.Vortex, Vector2.Zero, 0, default, 1.2f).noGravity = true;
        if (vidaInicio - s.NPC.life >= s.NPC.lifeMax * 0.02f)
        {
            // acertou o olho a tempo: escapa
            chefe = -1;
            Player.velocity = (Player.Center - s.NPC.Center).SafeNormalize(Vector2.UnitY) * 13f;
            CombatText.NewText(Player.getRect(), Color.White, SenhorDaLuaRestaurado.TextoLivre.Value, true);
            SoundEngine.PlaySound(SoundID.Item29, Player.Center);
            return;
        }
        if (tempo >= 120)
        {
            chefe = -1;
            ArteLua.Tocar("raio_peito", Player.Center);
            for (int i = 0; i < 30; i++)
                Dust.NewDustPerfect(Vector2.Lerp(s.PontoCoracao, Player.Center, i / 30f), DustID.Vortex, Main.rand.NextVector2Circular(2f, 2f), 0, default, 2f).noGravity = true;
            int dano = (int)(130 * Escala.Dano);
            Player.Hurt(PlayerDeathReason.ByNPC(s.NPC.whoAmI), dano, Player.Center.X < s.NPC.Center.X ? -1 : 1);
            Player.velocity = (Player.Center - s.NPC.Center).SafeNormalize(Vector2.UnitY) * 15f;
        }
    }
}

// Redemoinho do pilar do vórtice: puxa quem está perto e solta raios. ai[0] = duração
public class ProjVortice : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 70;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 600;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        if (Projectile.localAI[0] == 0f)
        {
            Projectile.localAI[0] = 1f;
            Projectile.timeLeft = (int)Math.Max(60f, Projectile.ai[0]);
            ArteLua.Tocar("arrastar", Projectile.Center, 0.8f);
        }
        Projectile.localAI[1]++;
        Projectile.velocity = Vector2.Zero;
        float forca = Math.Min(1f, Projectile.localAI[1] / 30f) * (Projectile.timeLeft < 30 ? Projectile.timeLeft / 30f : 1f);
        if (!Main.dedServ)
        {
            Player p = Main.LocalPlayer;
            float d = p.Distance(Projectile.Center);
            if (!p.dead && d < 760f && d > 20f && !p.GetModPlayer<GarraPlayer>().Preso)
                p.velocity += (Projectile.Center - p.Center).SafeNormalize(Vector2.Zero) * 0.42f * forca * (1f - d / 760f);
            for (int i = 0; i < 2; i++)
            {
                Vector2 de = Projectile.Center + Main.rand.NextVector2CircularEdge(180f, 180f);
                Dust.NewDustPerfect(de, DustID.Vortex, (Projectile.Center - de).RotatedBy(1.2) * 0.05f, 0, default, 1.4f).noGravity = true;
            }
        }
        if (Main.netMode != NetmodeID.MultiplayerClient && Projectile.localAI[1] % 30 == 15)
        {
            Player alvo = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
            Vector2 v = (alvo.Center - Projectile.Center).SafeNormalize(Vector2.UnitY) * 12f;
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, v, ModContent.ProjectileType<ProjChefe>(), Projectile.damage, 0f,
                Main.myPlayer, 44, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2), 1.3f);
        }
        Lighting.AddLight(Projectile.Center, 0.3f * forca, 1f * forca, 0.8f * forca);
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        float a = Math.Min(1f, Projectile.localAI[1] / 20f) * (Projectile.timeLeft < 30 ? Projectile.timeLeft / 30f : 1f);
        float giro = Main.GameUpdateCount * 0.12f;
        for (int anel = 0; anel < 3; anel++)
        {
            float r = 50f + anel * 45f;
            int n = 28;
            Vector2 ant = Vector2.Zero;
            for (int i = 0; i <= n; i++)
            {
                float ang = giro * (1f + anel * 0.4f) + MathHelper.TwoPi * i / n;
                float rr = r * (0.85f + 0.15f * (float)Math.Sin(ang * 3f + giro));
                Vector2 p = Projectile.Center + new Vector2((float)Math.Cos(ang) * rr, (float)Math.Sin(ang) * rr * 0.55f);
                if (i > 0)
                    ArteChefe.Linha(ant, p, ArteLua.Ciano * (a * (0.8f - anel * 0.2f)), 3f);
                ant = p;
            }
        }
        return false;
    }
}

// Raio do Olho Verdadeiro: sai do coração e varre a tela, deixando brasas. ai[0] = chefe, ai[1] = ângulo inicial, ai[2] = varredura
public class ProjRaioOlho : RaioLunarBase
{
    protected override float Largura => 120f;
    protected override int Duracao => 150;
    protected override float Comp => 2600f;
    protected override float Angulo(SenhorDaLuaRestaurado c)
    {
        float p = MathHelper.Clamp(Projectile.localAI[0] / Duracao, 0f, 1f);
        float s = p * p * (3f - 2f * p);
        return Projectile.ai[1] + Projectile.ai[2] * s;
    }

    protected override void Extra(SenhorDaLuaRestaurado c)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient && Projectile.localAI[0] % 7 == 0)
            for (int k = 1; k <= 4; k++)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center + Projectile.rotation.ToRotationVector2() * (k * 330f), Vector2.Zero,
                    ModContent.ProjectileType<ProjBrasaLunar>(), Projectile.damage / 2, 0f, Main.myPlayer);
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info) => target.AddBuff(BuffID.OnFire3, 240);
}

// Brasa verde que fica no rastro do raio por pouco tempo.
public class ProjBrasaLunar : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 26;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 130;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        Projectile.velocity = Vector2.Zero;
        Lighting.AddLight(Projectile.Center, 0.15f, 0.55f, 0.4f);
        if (!Main.dedServ && Main.rand.NextBool(8))
            Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Vortex, 0f, -1.5f, 0, default, 1f).noGravity = true;
    }

    public override bool? CanDamage() => Projectile.timeLeft > 20;

    public override void OnHitPlayer(Player target, Player.HurtInfo info) => target.AddBuff(BuffID.OnFire3, 180);

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        Texture2D t = ArteChefe.P(66);
        float a = Projectile.timeLeft < 30 ? Projectile.timeLeft / 30f : 1f;
        float tremula = 0.9f + 0.1f * (float)Math.Sin(Projectile.timeLeft * 0.7f + Projectile.whoAmI);
        Main.spriteBatch.Draw(t, Projectile.Center - Main.screenPosition, null, ArteLua.Ciano * (0.9f * a), 0f, t.Size() / 2f, 1.1f * tremula,
            SpriteEffects.None, 0f);
        return false;
    }
}

// Impacto de um tentáculo no chão: coluna de luz, anel que se abre rente ao chão e área de dano curta.
public class ProjImpactoLunar : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    const int Vida = 34;

    public override void SetDefaults()
    {
        Projectile.width = 360;
        Projectile.height = 140;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = Vida;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        Projectile.velocity = Vector2.Zero;
        Projectile.localAI[0]++;
        Lighting.AddLight(Projectile.Center, 1.2f, 2.4f, 2f);
    }

    public override bool? CanDamage() => Projectile.localAI[0] < 10 ? null : false;

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        float p = Projectile.localAI[0] / Vida;
        float a = 1f - p;
        Vector2 c = Projectile.Center + new Vector2(0f, Projectile.height / 2f - 10f);
        // coluna de luz subindo
        VfxLua.Feixe(c, c - new Vector2(0f, 900f * (0.4f + p)), ArteLua.Ciano, 220f * a, 0.8f * a);
        VfxLua.Feixe(c, c - new Vector2(0f, 700f * (0.4f + p)), Color.White, 80f * a, a);
        // anel achatado que se abre rente ao chão
        float r = 60f + 520f * p;
        for (int i = 0; i < 28; i++)
        {
            float ang = i / 28f * MathHelper.TwoPi;
            Vector2 q = c + new Vector2((float)Math.Cos(ang) * r, (float)Math.Sin(ang) * r * 0.22f);
            VfxLua.Glow(q, VfxLua.Arco(0.42f + i / 28f * 0.15f), 46f, 0.8f * a);
        }
        VfxLua.Glow(c, Color.White, 260f * a + 40f, a);
        VfxLua.Glow(VfxLua.EstrelaT, c, ArteLua.Ciano, 700f * (0.3f + p), a, 0f);
        return false;
    }
}
