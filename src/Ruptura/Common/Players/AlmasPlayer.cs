using System;
using Ruptura.Common.Classes;
using Ruptura.Common.Medidores;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Common.Players;

// Almas (0.7.2): agora é o medidor em estrela verde musgo (Common/Medidores), que enche sozinho como a mana.
// Matar com dano de necromante ainda devolve 3 Almas, como bônus: nenhum item precisa mais de abates acumulados.
public class AlmasPlayer : ModPlayer
{
    MedidoresPlayer M => Med.De(Player);

    public int Almas
    {
        get => M.Valor(Medidor.Almas);
        set => M.Atual[(int)Medidor.Almas] = Math.Clamp(value, 0, M.Max(Medidor.Almas));
    }

    public int MaxAlmas => M.Max(Medidor.Almas);

    void Colher(NPC alvo, DamageClass classe)
    {
        if (alvo.life > 0 || !classe.CountsAsClass<NecromanteDamageClass>())
            return;
        if (alvo.friendly || alvo.CountsAsACritter || alvo.SpawnedFromStatue || alvo.lifeMax <= 5)
            return;
        if (M.Cheio(Medidor.Almas))
            return;
        M.Encher(Medidor.Almas, 3);
        for (int i = 0; i < 10; i++)
        {
            Dust d = Dust.NewDustPerfect(alvo.Center, DustID.RainbowMk2, (Player.Center - alvo.Center).SafeNormalize(Microsoft.Xna.Framework.Vector2.Zero) * Main.rand.NextFloat(2f, 6f), 0, Med.Cor(Medidor.Almas), 1.1f);
            d.noGravity = true;
        }
    }

    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) => Colher(target, proj.DamageType);

    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => Colher(target, item.DamageType);

    public bool Gastar(int custo) => M.Gastar(Medidor.Almas, custo);
}
