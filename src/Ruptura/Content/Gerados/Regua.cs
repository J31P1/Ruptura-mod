using System;
using Ruptura.Content.NPCs.Chefes;

namespace Ruptura.Content.Gerados;

// 0.7.2: régua de tamanhos medida em "players". Um player tem 42 px de altura (2,6 blocos) e 20 px de largura.
// Tudo o que os itens soltam (efeitos, magias, lacaios) é pensado nessa régua; a tabela completa está no documento
// "Ruptura: escala de tamanho" e em Regua.Tabela, abaixo.
public static class Regua
{
    public const float Player = 42f;           // altura do jogador, em pixels do mundo
    public const float LarguraPlayer = 20f;

    // n players de altura, em pixels
    public static float P(float players) => players * Player;
    // pixels, em players
    public static float EmPlayers(float px) => px / Player;

    // efeitos dos itens: 5 vezes o tamanho que tinham na 0.7.1
    public const float Efeito = 5f;
    // magias e tiros: o sprite dobra e o brilho em volta dele cresce o resto, para o conjunto ficar 5 vezes maior
    public const float Tiro = 2f;
    // lacaios dos cajados, servos e espectros
    public const float Lacaio = 2f;
    // armas de assinatura de chefe: os poderes têm o tamanho dos ataques do chefe (mais 60% em cima dos 5x)
    public const float Assinatura = 1.6f;

    public static float DoItem(DefItem d) => d != null && d.Nivel >= 2 ? Efeito * Assinatura : Efeito;

    // abre o escopo de escala do Vfx; usar sempre com try/finally (Fechar)
    public static float Abrir(float mult)
    {
        float antes = Vfx.Mult;
        Vfx.Mult = mult;
        return antes;
    }

    public static void Fechar(float antes) => Vfx.Mult = antes;

    // a régua, para o comando de diagnóstico e o documento
    public static readonly (string nome, float players)[] Tabela =
    {
        ("Jogador", 1f),
        ("Lodo verde", 0.5f),
        ("Zumbi", 1.1f),
        ("Servo de cajado do catálogo (0.7.2)", 1.9f), ("Chefe em miniatura de cajado de chefe (0.7.2)", 3.6f),
        ("Faísca de acerto (0.7.2)", 2f),
        ("Tiro de magia com brilho (0.7.2)", 1.5f),
        ("Explosão de efeito comum (0.7.2)", 5f),
        ("Finalizador de martelo (0.7.2)", 9f),
        ("Poder de arma de assinatura (0.7.2)", 14f),
        ("Inimigo comum dos biomas do mod", 1.2f),
        ("Ferreiro Cego (o menor chefe)", 3.2f),
        ("Mãe das Marés Paradas", 8.2f),
        ("Hidra de Fuligem (maior fase)", 19.3f),
        ("Senhor da Lua Restaurado", 20f),
        ("Almirante Afogado", 20.6f),
        ("Tecelã Sem Rosto na forma final", 34.3f),
        ("O Primeiro Fio na forma final", 36.6f),
        ("Raio de coluna de um chefe", 18f),
    };
}
