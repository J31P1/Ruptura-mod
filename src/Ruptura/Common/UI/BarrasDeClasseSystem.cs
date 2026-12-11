using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Classes;
using Ruptura.Common.Players;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;

namespace Ruptura.Common.UI;

// Barras das classes novas, abaixo do personagem, só com a arma da classe na mão.
// Desenhadas com o pixel do jogo: nenhuma textura extra para carregar.
[Autoload(Side = ModSide.Client)]
public class BarrasDeClasseSystem : ModSystem
{
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(l => l.Name.Equals("Vanilla: Resource Bars"));
        if (index == -1)
            return;
        layers.Insert(index, new LegacyGameInterfaceLayer("Ruptura: Barras de Classe", Desenhar, InterfaceScaleType.UI));
    }

    const int W = 120, H = 10;

    static float Pulso => 0.35f + 0.35f * (float)System.Math.Sin(Main.GlobalTimeWrappedHourly * 10f);

    static void Fundo(int x, int y) =>
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x - 2, y - 2, W + 4, H + 4), new Color(15, 10, 12, 200));

    static void Cheio(int x, int y, float q, Color cor) =>
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x, y, (int)(W * MathHelper.Clamp(q, 0f, 1f)), H), cor);

    // Tensão (Modo Ruptura e Impossível): barra fina e vermelha, logo abaixo da barra da classe
    static void Tensao(Player p, int x, int y)
    {
        var tp = p.GetModPlayer<global::Ruptura.Common.Modos.TensaoPlayer>();
        if (!tp.Mostrar) return;
        const int h = 5;
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x - 2, y - 2, W + 4, h + 4), new Color(15, 10, 12, 200));
        bool ativa = tp.Ativa > 0;
        float q = ativa ? tp.Ativa / 480f : tp.Tensao / global::Ruptura.Common.Modos.TensaoPlayer.Max;
        Color cor = ativa ? Color.Lerp(new Color(255, 90, 70), Color.White, Pulso) : Color.Lerp(new Color(110, 24, 24), new Color(235, 70, 55), q);
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(x, y, (int)(W * MathHelper.Clamp(q, 0f, 1f)), h), cor);
    }

    private static bool Desenhar()
    {
        Player p = Main.LocalPlayer;
        Item held = p.HeldItem;
        int x = Main.screenWidth / 2 - W / 2;
        int y = Main.screenHeight / 2 + 50;
        if (!p.dead) Tensao(p, x, y + 18);
        if (held.IsAir || p.dead)
            return true;
        DamageClass c = held.DamageType;

        if (c.CountsAsClass<LadinoDamageClass>())
        {
            var ip = p.GetModPlayer<ImpetoPlayer>();
            float q = ip.Impeto / ImpetoPlayer.Max;
            Fundo(x, y);
            Cheio(x, y, q, ip.Cheio ? Color.Lerp(new Color(255, 190, 70), Color.White, Pulso) : Color.Lerp(new Color(150, 70, 30), new Color(255, 190, 70), q));
        }
        // Necromante e Paladino: medidores em estrela ao lado da mana (Common/Medidores)
        else if (c.CountsAsClass<BruxoDamageClass>())
        {
            var pp = p.GetModPlayer<PactoPlayer>();
            float q = pp.Corrupcao / PactoPlayer.Max;
            Fundo(x, y);
            Cheio(x, y, q, pp.Transe ? Color.Lerp(new Color(200, 30, 60), new Color(255, 120, 200), Pulso) : Color.Lerp(new Color(70, 20, 80), new Color(190, 60, 200), q));
        }
        return true;
    }
}
