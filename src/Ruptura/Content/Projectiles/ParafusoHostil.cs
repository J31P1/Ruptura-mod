using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Projectiles;

// Parafuso que a Ferromandíbula cospe em leque. Cai com a gravidade.
public class ParafusoHostil : ModProjectile
{
    public override void SetDefaults()
    {
        Projectile.width = 12;
        Projectile.height = 12;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 240;
    }

    public override void AI()
    {
        Projectile.velocity.Y = System.Math.Min(Projectile.velocity.Y + 0.18f, 12f);
        Projectile.rotation += 0.3f;
    }

    public override void OnKill(int timeLeft)
    {
        for (int i = 0; i < 4; i++)
            Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Iron);
    }
}
