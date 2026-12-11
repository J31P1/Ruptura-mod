#if RUPTURA_TESTE
using Terraria;
using Terraria.ModLoader;

namespace Ruptura.Common.Players;

// Só no teste técnico: "/ruptura deus" deixa o jogador imune para assistir aos golpes dos chefes.
public class DeusTeste : ModPlayer
{
    public static bool Ativo;

    public override void PostUpdate()
    {
        if (!Ativo || Player.whoAmI != Main.myPlayer)
            return;
        Player eu = Player;
        eu.immune = true;
        eu.immuneTime = 4;
        eu.statLife = eu.statLifeMax2;
    }
}
#endif
