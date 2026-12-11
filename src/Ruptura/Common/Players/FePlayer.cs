using Microsoft.Xna.Framework;
using Ruptura.Common.Classes;
using Ruptura.Common.Medidores;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Common.Players;

// Fé (0.7.2): é o medidor em estrela dourada (Common/Medidores), que enche sozinho como a mana.
// Segurando uma arma de paladino, ser atingido logo no começo de um golpe conta como aparar: anula o dano e enche
// parte da Fé. O Julgamento gasta metade do medidor (no mínimo 20): o golpe solta uma onda e uma aura que protege o grupo.
public class FePlayer : ModPlayer
{
    public const int JanelaAparar = 14;
    public float GanhoPorAparar;   // % do medidor de Fé que cada aparar enche
    public int AuraTempo;

    MedidoresPlayer M => Med.De(Player);
    public float Fe => M.Atual[(int)Medidor.Fe];
    public bool Cheia => M.Cheio(Medidor.Fe);
    public int CustoJulgamento => System.Math.Max(20, M.Max(Medidor.Fe) / 2);

    public override void ResetEffects()
    {
        GanhoPorAparar = 34f;
    }

    public override void UpdateDead()
    {
        AuraTempo = 0;
    }

    bool NaJanela()
    {
        Item it = Player.HeldItem;
        if (it.IsAir || !it.DamageType.CountsAsClass<PaladinoDamageClass>() || Player.itemAnimation <= 0)
            return false;
        return Player.itemAnimationMax - Player.itemAnimation < JanelaAparar;
    }

    public override bool FreeDodge(Player.HurtInfo info)
    {
        if (!NaJanela())
            return false;
        bool antes = Cheia;
        M.Encher(Medidor.Fe, M.Max(Medidor.Fe) * GanhoPorAparar / 100f);
        Player.SetImmuneTimeForAllTypes(40);
        SoundEngine.PlaySound(SoundID.Item37, Player.Center);
        for (int i = 0; i < 16; i++)
        {
            Dust d = Dust.NewDustPerfect(Player.Center, DustID.GoldFlame, Main.rand.NextVector2Circular(5f, 5f), 0, default, 1.3f);
            d.noGravity = true;
        }
        if (!antes && Cheia && Player.whoAmI == Main.myPlayer)
            SoundEngine.PlaySound(SoundID.MaxMana, Player.Center);
        Player.GetModPlayer<global::Ruptura.Content.Gerados.GeradosPlayer>().Aparou();
        global::Ruptura.Content.Miticos.Poderes.Aparou(Player);
        return true;
    }

    // Gasta metade da Fé (no mínimo 20) e liga a aura por 6 segundos. Um Julgamento por aura.
    public bool ConsumirJulgamento()
    {
        if (AuraTempo > 0 || !M.Gastar(Medidor.Fe, CustoJulgamento, true))
            return false;
        AuraTempo = 360;
        return true;
    }

    public override void PostUpdate()
    {
        if (AuraTempo <= 0)
            return;
        AuraTempo--;
        // Aura: aliados a até 25 blocos ganham defesa e regeneração.
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player p = Main.player[i];
            if (!p.active || p.dead || p.team != Player.team && i != Player.whoAmI || p.Distance(Player.Center) > 400f)
                continue;
            p.statDefense += 8;
            p.lifeRegen += 6;
        }
        if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(3))
        {
            Vector2 pos = Player.Center + Main.rand.NextVector2CircularEdge(400f, 400f) * Main.rand.NextFloat(0.2f, 1f);
            Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, new Vector2(0, -1f), 100, default, 0.9f);
            d.noGravity = true;
        }
    }
}
