namespace Ruptura.Content.NPCs.Chefes;

// Régua de tamanho dos chefes do Hardmode em diante. O número é a escala do desenho: 1 pixel da arte = N pixels do jogo.
// Referência: o Senhor da Lua do jogo base tem uns 800 px de altura. A Hidra de Fuligem fica desse tamanho (100%) e os
// outros são medidos em relação a ela pelo que cada um é na história. O Senhor da Lua Restaurado continua sendo 200%.
public static class Porte
{
    public const float RainhaEspelho = 3f;    //  45%: duelista ágil, quem enche a tela são os espelhos
    public const float Micelia = 3.5f;        //  50%: rainha cogumelo
    public const float Ferreiro = 1f;         //  ~3x a altura do jogador (pedido do jogador)
    public const float Carcereiro = 2.2f;     //  perto do tamanho do Golem (pedido do jogador)
    public const float Arauto = 3.5f;         //  65% com as asas abertas
    public const float Chaga = 4.5f;          //  70%: fera de duas cabeças
    public const float Eclipse = 6f;          //  80%: um astro vivo
    public const float Engrenagem = 5f;       //  90%: esfera de latão do tamanho de uma casa
    public const float Hidra = 6f;            // 100%: do tamanho do Senhor da Lua
    public const float Almirante = 5.5f;      // 105%: um navio fantasma inteiro
    public const float Colosso = 7f;          // 130%: o maior chefe antes do Senhor da Lua
    public const float Serpente = 2.5f;       // cada gomo com uns 160 px de grossura
    // V5, depois do Senhor da Lua: crescem até encostar no Senhor da Lua Restaurado
    public const float Fiandeiros = 4f;       //  65% cada um (lutam em grupo)
    public const float Juiz = 5.5f;           // 110%
    public const float Estrela = 3.25f;       //  60%: metade do que era (pedido do jogador)
    public const float Tecela = 10f;          // 150% (arte de 128 px desde a 0.8.0n; antes 7,5 com a de 192 px)
    public const float PrimeiroFio = 8f;      // 200%: igual ao Senhor da Lua Restaurado

    // projéteis e lacaios crescem junto com o chefe, mas menos que o corpo
    public static float Tiro(float esc) => 1f + (esc - 1.3f) * 0.34f;
    public static float Lacaio(float esc) => 1.2f + (esc - 1.3f) * 0.2f;
}
