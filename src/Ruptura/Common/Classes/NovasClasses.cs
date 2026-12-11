using Terraria;
using Terraria.ModLoader;

namespace Ruptura.Common.Classes;

// Necromante: cajados, foices e grimórios de ossos. Herda os bônus universais e metade dos de invocação.
public class NecromanteDamageClass : DamageClass
{
    public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
    {
        if (damageClass == Generic)
            return StatInheritanceData.Full;
        if (damageClass == Summon)
            return new StatInheritanceData(0.5f, 0.5f, 0.5f, 0.5f, 0.5f);
        return StatInheritanceData.None;
    }
}

// Paladino: martelos, espadas pesadas e escudos. Herda tudo do corpo a corpo.
public class PaladinoDamageClass : DamageClass
{
    public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
    {
        if (damageClass == Generic || damageClass == Melee)
            return StatInheritanceData.Full;
        return StatInheritanceData.None;
    }

    public override bool GetEffectInheritance(DamageClass damageClass) => damageClass == Melee;
}

// Bruxo: feitiços amaldiçoados, totens e maldições. Herda os bônus de magia, mas paga com vida.
public class BruxoDamageClass : DamageClass
{
    public override StatInheritanceData GetModifierInheritance(DamageClass damageClass)
    {
        if (damageClass == Generic || damageClass == Magic)
            return StatInheritanceData.Full;
        return StatInheritanceData.None;
    }

    public override void SetDefaultStats(Player player)
    {
        player.GetCritChance<BruxoDamageClass>() += 2;
    }
}
