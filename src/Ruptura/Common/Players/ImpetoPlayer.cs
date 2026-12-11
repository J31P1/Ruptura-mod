using Microsoft.Xna.Framework;
using Ruptura.Common.Classes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Common.Players;

// Ímpeto: acertos de Ladino enchem a barra; cheia, o próximo arremesso vira um Golpe de Ímpeto.
// Ficar 3 segundos sem acertar faz a barra esvaziar aos poucos.
public class ImpetoPlayer : ModPlayer
{
    public const float Max = 100f;
    public float Impeto;
    public float GanhoPorAcerto;
    private int semAcertar;

    public bool Cheio => Impeto >= Max;

    public override void ResetEffects()
    {
        GanhoPorAcerto = 8f;
    }

    public override void UpdateDead()
    {
        Impeto = 0f;
        semAcertar = 0;
    }

    public override void PostUpdate()
    {
        if (semAcertar < 180)
            semAcertar++;
        else if (Impeto > 0f)
            Impeto = System.Math.Max(0f, Impeto - 0.5f);
    }

    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!proj.DamageType.CountsAsClass<LadinoDamageClass>())
            return;
        semAcertar = 0;
        bool estavaCheio = Cheio;
        Impeto = System.Math.Min(Max, Impeto + GanhoPorAcerto);
        if (!estavaCheio && Cheio && Player.whoAmI == Main.myPlayer)
            SoundEngine.PlaySound(SoundID.MaxMana, Player.Center);
    }

    // Gasta a barra cheia. Retorna true se havia um Golpe de Ímpeto disponível.
    public bool ConsumirGolpe()
    {
        if (!Cheio)
            return false;
        Impeto = 0f;
        for (int i = 0; i < 12; i++)
        {
            Dust d = Dust.NewDustPerfect(Player.Center, DustID.Torch, Main.rand.NextVector2Circular(4f, 4f), 0, default, 1.4f);
            d.noGravity = true;
        }
        return true;
    }
}
