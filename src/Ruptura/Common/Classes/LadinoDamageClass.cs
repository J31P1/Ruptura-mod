using Terraria;
using Terraria.ModLoader;

namespace Ruptura.Common.Classes;

// Classe Ladino: armas de arremesso. Herda os bônus universais e os de Arremesso.
public class LadinoDamageClass : DamageClass
{
    public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
    {
        if (damageClass == Generic || damageClass == Throwing)
            return StatInheritanceData.Full;
        return StatInheritanceData.None;
    }

    public override bool GetEffectInheritance(DamageClass damageClass) => damageClass == Throwing;

    public override void SetDefaultStats(Player player)
    {
        player.GetCritChance<LadinoDamageClass>() += 4;
    }
}
