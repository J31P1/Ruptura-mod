using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace Ruptura.Common.Configs;

public enum TamanhoMundo { Grande, Enorme, Colossal }

// Opções do lado do jogador. "Mundo grande" troca o tamanho Grande da criação de mundo.
public class RupturaConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(TamanhoMundo.Grande)]
    public TamanhoMundo MundoGrande { get; set; } = TamanhoMundo.Grande;
}
