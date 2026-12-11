// Ferramenta de desenvolvimento: não entra em nenhuma versão entregue.
#if RUPTURA_DEV
using System;
using System.IO;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace Ruptura.Common.Commands;

// Ferramenta de desenvolvimento: "/rupturatex" salva em PNG as texturas dos chefes do jogo base,
// para servirem de primeiro quadro das animações novas. Não vai na versão final.
public class ExtrairTexturasCommand : ModCommand
{
    public override CommandType Type => CommandType.Chat;

    public override string Command => "rupturatex";

    public override string Description => "Salva as texturas dos chefes do jogo base (ferramenta de desenvolvimento)";

    static readonly int[] Ids =
    {
        50, 4, 13, 14, 15, 266, 267, 222, 35, 36, 668, 113, 114, 115, 657, 125, 126, 134, 135, 136, 139,
        127, 128, 129, 130, 131, 262, 263, 264, 245, 246, 247, 248, 370, 636, 439, 396, 397, 398,
        325, 327, 344, 345, 346, 564, 576, 551, 491, 392, 393, 394, 395, 517, 422, 493, 507,
    };

    public override void Action(CommandCaller caller, string input, string[] args)
    {
        string[] destinos =
        {
            "/mnt/windows/BstSharedFolder/RupturaTex",
            "/storage/emulated/0/windows/BstSharedFolder/RupturaTex",
            "/sdcard/Download/RupturaTex",
            Path.Combine(Main.SavePath, "RupturaTex"),
        };
        foreach (string pasta in destinos)
        {
            try
            {
                Directory.CreateDirectory(pasta);
                int n = 0;
                foreach (int id in Ids)
                {
                    Main.instance.LoadNPC(id);
                    var tex = TextureAssets.Npc[id].Value;
                    using var fs = File.Create(Path.Combine(pasta, $"NPC_{id}.png"));
                    tex.SaveAsPng(fs, tex.Width, tex.Height);
                    n++;
                }
                caller.Reply($"{n} texturas salvas em {pasta}", Microsoft.Xna.Framework.Graphics.Color.LightGreen);
            }
            catch (Exception e)
            {
                caller.Reply($"Falhou em {pasta}: {e.GetType().Name}", Microsoft.Xna.Framework.Graphics.Color.Gray);
            }
        }
    }
}
#endif
