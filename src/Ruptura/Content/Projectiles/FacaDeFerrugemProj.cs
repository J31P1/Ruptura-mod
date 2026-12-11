using Microsoft.Xna.Framework;
using Ruptura.Common.Classes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Projectiles;

// ai[0] = 1 quando a faca veio de um Golpe de Ímpeto: ricocheteia até 3 vezes e solta faíscas.
public class FacaDeFerrugemProj : ModProjectile
{
    private bool Golpe => Projectile.ai[0] == 1f;

    public override void SetDefaults()
    {
        Projectile.width = 14;
        Projectile.height = 14;
        Projectile.friendly = true;
        Projectile.DamageType = ModContent.GetInstance<LadinoDamageClass>();
        Projectile.penetrate = 2;
        Projectile.timeLeft = 300;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 12;
    }

    public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
    {
        if (Golpe)
            Projectile.penetrate = 4;
    }

    public override void AI()
    {
        Projectile.ai[1]++;
        if (Projectile.ai[1] > 20f)
            Projectile.velocity.Y = System.Math.Min(Projectile.velocity.Y + 0.25f, 14f);
        Projectile.rotation += 0.45f * Projectile.direction;
        if (Golpe && Main.rand.NextBool(2))
        {
            Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Torch, 0f, 0f, 100, default, 1.1f);
            d.noGravity = true;
            d.velocity *= 0.3f;
        }
    }

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        if (Golpe && Projectile.localAI[0] < 3f)
        {
            Projectile.localAI[0]++;
            if (Projectile.velocity.X != oldVelocity.X) Projectile.velocity.X = -oldVelocity.X * 0.85f;
            if (Projectile.velocity.Y != oldVelocity.Y) Projectile.velocity.Y = -oldVelocity.Y * 0.85f;
            SoundEngine.PlaySound(SoundID.Dig, Projectile.Center);
            return false;
        }
        return true;
    }

    public override void OnKill(int timeLeft)
    {
        for (int i = 0; i < 5; i++)
            Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Iron, Projectile.velocity.X * 0.2f, Projectile.velocity.Y * 0.2f);
    }
}
