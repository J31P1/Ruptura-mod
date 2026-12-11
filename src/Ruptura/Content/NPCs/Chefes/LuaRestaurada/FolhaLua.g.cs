// Gerado por tools/lua_folha.py: não editar à mão.
using Microsoft.Xna.Framework;

namespace Ruptura.Content.NPCs.Chefes.LuaRestaurada;

public static class FolhaLua
{
    public const int L = 256, A = 255, Colunas = 8, EscalaDesenho = 8;
    public static readonly Anim Idle = new(0, 9);
    public static readonly Anim Rugido = new(9, 9);
    public static readonly Anim Pilares = new(18, 9);
    public static readonly Anim Morte = new(27, 17);
    // desvio do desenho em relação ao centro da caixa (tronco), já na escala do jogo
    public static Vector2 Desvio => new(0.0f, 132.0f);
    // pontos do corpo em relação ao centro da caixa, já na escala do jogo (olhando para a frente)
    public static Vector2 Cabeca => new(0.0f, -496.0f);
    public static Vector2 Coracao => new(0.0f, -144.0f);
    public static Vector2 MaoE => new(-624.0f, 200.0f);
    public static Vector2 MaoD => new(616.0f, 200.0f);
    public static Vector2 Tentaculos => new(0.0f, 424.0f);
    public static readonly string[] Sons = { "acoite", "agarrar", "arrastar", "dano", "lua_cai", "morte", "raio_peito", "rugido" };
}
