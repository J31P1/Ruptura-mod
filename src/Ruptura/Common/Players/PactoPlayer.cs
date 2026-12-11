using Ruptura.Common.Classes;
using Ruptura.Common.Medidores;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Ruptura.Common.Players;

// Pacto: feitiços de bruxo custam Feitiçaria (medidor rosa, 0.7.2) e sobem a Corrupção.
// Com a Corrupção no máximo, entra em Transe: dano de bruxo dobrado e perda de vida por segundo, até a barra zerar.
public class PactoPlayer : ModPlayer
{
    public const float Max = 100f;
    public float Corrupcao;
    public bool Transe;

    public override void UpdateDead()
    {
        Corrupcao = 0f;
        Transe = false;
    }

    // Paga o feitiço com Feitiçaria (o medidor rosa). Retorna false se não há o bastante.
    public bool Pagar(int custo, float corrupcao)
    {
        if (!Med.De(Player).Gastar(Medidor.Feiticaria, custo))
            return false;
        if (!Transe)
        {
            Corrupcao = System.Math.Min(Max, Corrupcao + corrupcao);
            if (Corrupcao >= Max)
            {
                Transe = true;
                SoundEngine.PlaySound(SoundID.Zombie105, Player.Center);
            }
        }
        return true;
    }

    public override void PostUpdate()
    {
        if (Transe)
        {
            Corrupcao -= Max / (8f * 60f); // o Transe dura 8 segundos
            if (Corrupcao <= 0f)
            {
                Corrupcao = 0f;
                Transe = false;
            }
            if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(2))
                Dust.NewDust(Player.position, Player.width, Player.height, DustID.Shadowflame, 0, -1.5f, 100, default, 1.2f);
        }
        else if (Corrupcao > 0f)
            Corrupcao = System.Math.Max(0f, Corrupcao - 0.05f);
    }

    public override void UpdateBadLifeRegen()
    {
        if (!Transe)
            return;
        if (Player.lifeRegen > 0)
            Player.lifeRegen = 0;
        Player.lifeRegenTime = 0;
        Player.lifeRegen -= 10; // 5 de vida por segundo
    }

    public override void PostUpdateEquips()
    {
        if (Transe)
            Player.GetDamage<BruxoDamageClass>() += 1f;
    }
}
