using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes;

// Efeitos que os chefes da V2 aplicam no jogador: gravidade invertida (Sineiro), vento da nevasca (Matriarca).
// Cada efeito é um contador de ticks; o chefe só liga, o jogador desliga sozinho quando o tempo acaba ou morre.
public class EfeitosChefesPlayer : ModPlayer
{
    public int GravInvertida;
    public int Graca;          // depois da gravidade invertida, a queda não machuca por um tempo
    public float Vento;
    public int VentoTempo;

    public static void Inverter(Player p, int ticks)
    {
        if (p.IsNull || !p.active || p.dead) return;
        var e = p.GetModPlayer<EfeitosChefesPlayer>();
        e.GravInvertida = Math.Max(e.GravInvertida, ticks);
    }

    public static void Soprar(Player p, float forca, int ticks)
    {
        if (p.IsNull || !p.active || p.dead) return;
        var e = p.GetModPlayer<EfeitosChefesPlayer>();
        e.Vento = forca;
        e.VentoTempo = Math.Max(e.VentoTempo, ticks);
    }

    public override void PreUpdateMovement()
    {
        if (GravInvertida > 0)
        {
            GravInvertida--;
            Player.gravDir = GravInvertida > 0 ? -1f : 1f;
            // flutua devagar para cima em vez de despencar no céu
            if (Player.velocity.Y * Player.gravDir > 4f) Player.velocity.Y = 4f * Player.gravDir;
            if (GravInvertida == 0) Player.velocity.Y = Math.Min(Player.velocity.Y, 2f);
            Graca = 150;
        }
        if (Graca > 0)
        {
            Graca--;
            Player.fallStart = (int)(Player.position.Y / 16f);
        }
        if (VentoTempo > 0)
        {
            VentoTempo--;
            // empurra mas não arrasta quem está segurando contra o vento
            if (Math.Abs(Player.velocity.X) < 9f || Math.Sign(Player.velocity.X) != Math.Sign(Vento))
                Player.velocity.X += Vento * (Player.velocity.Y == 0f ? 0.6f : 1f);
            if (!Main.dedServ && Main.rand.NextBool(2))
            {
                Vector2 p = Player.Center + new Vector2(-Math.Sign(Vento) * Main.rand.NextFloat(200f, 700f), Main.rand.NextFloat(-300f, 300f));
                Dust d = Dust.NewDustPerfect(p, DustID.Snow, new Vector2(Vento * 18f, Main.rand.NextFloat(-0.5f, 1f)), 80, default, 1.2f);
                d.noGravity = true;
            }
        }
    }

    public override void UpdateDead()
    {
        if (GravInvertida > 0) { GravInvertida = 0; Player.gravDir = 1f; }
        VentoTempo = 0;
    }

    public override void OnEnterWorld()
    {
        GravInvertida = 0;
        VentoTempo = 0;
    }
}

public static class UtilV2
{
    // topo do primeiro bloco sólido abaixo de "de" (em pixels); se não achar em 50 blocos, devolve um palpite
    public static float Chao(Vector2 de, int maxBlocos = 50)
    {
        int x = (int)(de.X / 16f);
        int y = Math.Max(10, (int)(de.Y / 16f));
        for (int k = 0; k < maxBlocos; k++, y++)
        {
            if (!WorldGen.InWorld(x, y, 10)) break;
            Tile t = Main.tile[x, y];
            if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])
                return y * 16f;
        }
        return de.Y + 320f;
    }

    public static int Contar(int tipo)
    {
        int n = 0;
        for (int i = 0; i < Main.maxNPCs; i++) if (Main.npc[i].active && Main.npc[i].type == tipo) n++;
        return n;
    }

    // brilho macio somado à tela (auras, bocas de raio, núcleos)
    public static void Brilho(Vector2 centro, float raio, Color cor)
    {
        Vfx.Glow(centro, cor, raio * 1.5f, 0.9f);
        Vfx.Glow(centro, Color.Lerp(cor, Color.White, 0.5f), raio * 0.6f, 0.7f);
    }
}

// Coluna que sobe do chão (erupção de fogo, espinho de gelo, jato d'água): aviso fino, depois a coluna cresce, fere e some.
// ai[0] = altura em px, ai[1] = ticks de aviso, ai[2] = cor (paleta). O centro do projétil fica no chão.
public class ProjColuna : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    float Altura => Projectile.ai[0] <= 0 ? 360f : Projectile.ai[0];
    int Aviso => Math.Max(6, (int)Projectile.ai[1]);
    Color Cor => ArteChefe.Paleta[Math.Clamp((int)Projectile.ai[2], 0, ArteChefe.Paleta.Length - 1)];
    int T => (int)Projectile.localAI[0];
    const int Vida = 34;
    float Fator => T < Aviso ? 0f : Math.Min(1f, (T - Aviso) / 6f) * (T > Aviso + Vida - 10 ? (Aviso + Vida - T) / 10f : 1f);

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 300;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        Projectile.velocity = Vector2.Zero;
        Projectile.localAI[0]++;
        if (T >= Aviso + Vida) Projectile.Kill();
        if (T == Aviso && !Main.dedServ)
        {
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item74, Projectile.Center);
            for (int i = 0; i < 14; i++)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center + new Vector2(Main.rand.NextFloat(-24f, 24f), 0f), DustID.TintableDustLighted,
                    new Vector2(Main.rand.NextFloat(-2f, 2f), -Main.rand.NextFloat(4f, 12f)), 80, Cor, 1.5f);
                d.noGravity = true;
            }
        }
        if (T >= Aviso)
        {
            Lighting.AddLight(Projectile.Center - new Vector2(0, Altura / 2f), Cor.R / 300f, Cor.G / 300f, Cor.B / 300f);
            if (!Main.dedServ && T % 2 == 0 && T < Aviso + Vida - 8)
                Vfx.Soltar(Vfx.PFaisca, Projectile.Center + new Vector2(Main.rand.NextFloat(-20f, 20f), -Main.rand.NextFloat(Altura)),
                    new Vector2(Main.rand.NextFloat(-3f, 3f), -Main.rand.NextFloat(4f, 10f)), Cor, 36f, 14, 0f, 0.93f);
        }
        if (T == Aviso && !Main.dedServ) Vfx.Choque(Projectile.Center, Cor, 120f, 18);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (T < Aviso + 2 || Fator < 0.5f) return false;
        var r = new Rectangle((int)(Projectile.Center.X - 22), (int)(Projectile.Center.Y - Altura * Fator), 44, (int)(Altura * Fator));
        return r.Intersects(targetHitbox);
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        Vector2 base_ = Projectile.Center;
        if (T < Aviso)
        {
            float pisca = 0.3f + 0.3f * (float)Math.Sin(T * 0.8f);
            ArteChefe.Linha(base_, base_ - new Vector2(0, Altura), Cor * pisca, 3f);
            ArteChefe.Linha(base_ - new Vector2(26, 0), base_ + new Vector2(26, 0), Cor * (pisca + 0.2f), 4f);
            Vfx.Feixe(base_, base_ - new Vector2(0, Altura), Cor, 60f, pisca * 0.4f);
            Vfx.Tex(Vfx.LosangoT, base_, Cor, 80f, 20f, 0f, pisca + 0.3f);
            return false;
        }
        float f = Fator;
        float h = Altura * f;
        float onda = (float)Math.Sin(T * 0.5f) * 4f;
        Vfx.Feixe(base_, base_ - new Vector2(0, h * 1.05f), Cor, 150f, 0.45f * f);
        Vfx.Glow(base_, Cor, 90f * f, f);
        ArteChefe.Linha(base_, base_ - new Vector2(onda, h), Cor * (0.35f * f), 52f);
        ArteChefe.Linha(base_, base_ - new Vector2(-onda, h), Cor * (0.6f * f), 30f);
        ArteChefe.Linha(base_, base_ - new Vector2(0, h), Color.White * (0.85f * f), 12f);
        return false;
    }
}
