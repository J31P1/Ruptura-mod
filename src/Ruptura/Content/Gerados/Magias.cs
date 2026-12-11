using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace Ruptura.Content.Gerados;

// Magias com volume (0.7.4, PixelLab Pro a 64 px): os tiros das armas de magia e do Bruxo usam o desenho do elemento
// do item no lugar da folha de projéteis. 14 conjuntos de 8 desenhos parados (M{conjunto}_{n}) e 2 animados em 8
// quadros por conjunto (A{conjunto}_{n}: tira horizontal). Os conjuntos 0 a 11 seguem o enum Visual; 12 é sangue
// (Chaga Bifronte) e 13 é natureza (Floresta Petrificada e Rainha Micélia), no lugar do venenoso dessas origens.
// Os desenhos já vêm recortados; o tamanho na tela sai do maior lado de cada um. Quase todos apontam para a direita;
// os que vieram inclinados (rastro embaixo à esquerda) têm o ângulo da frente guardado em graus, para o giro descontar.
public static class Magia
{
    public const int Conjuntos = 14, Parados = 8, Animados = 2, Quadros = 8;
    public const int Sangue = 12, Natureza = 13;
    const string Pasta = "Ruptura/Content/Gerados/Magias/";

    static readonly sbyte[][] FrenteParados =
    {
        new sbyte[] { 0, 0, 0, 0, 0, 0, 0, 0 },            // cósmico
        new sbyte[] { 0, 0, 0, 0, 0, 0, 0, 0 },            // venenoso
        new sbyte[] { 0, 0, 0, 0, 0, -35, 0, 0 },          // corrompido
        new sbyte[] { -40, 0, -30, -30, -40, -15, -12, 0 },// sagrado
        new sbyte[] { 0, 0, 0, 0, 0, 0, 0, 0 },            // puro
        new sbyte[] { 0, 0, 0, 0, 0, 0, 0, 0 },            // ígneo
        new sbyte[] { 0, 0, 0, 0, 0, 0, 0, 0 },            // glacial
        new sbyte[] { 0, 0, 0, 0, 0, 0, 0, 0 },            // elétrico
        new sbyte[] { 0, 0, 0, 0, 0, 0, 0, 0 },            // abissal
        new sbyte[] { -25, -30, -25, -35, -18, -18, -8, -25 }, // telúrico
        new sbyte[] { 0, 0, -8, 0, 0, 0, 0, 0 },           // aquático
        new sbyte[] { 0, 0, 0, 0, 0, 0, 0, 0 },            // metálico
        new sbyte[] { 0, -35, 0, -15, 0, 0, 0, 0 },        // sangue
        new sbyte[] { 0, -12, 0, -25, -30, -30, 0, 0 },    // natureza
    };
    static readonly sbyte[][] FrenteAnimados =
    {
        new sbyte[] { 0, 0 }, new sbyte[] { 0, 0 }, new sbyte[] { 0, 0 }, new sbyte[] { -38, -12 }, new sbyte[] { 0, 0 },
        new sbyte[] { 0, 0 }, new sbyte[] { 0, 0 }, new sbyte[] { 0, 0 }, new sbyte[] { 0, 0 }, new sbyte[] { -18, -15 },
        new sbyte[] { 0, 0 }, new sbyte[] { 0, 0 }, new sbyte[] { 0, 0 }, new sbyte[] { 0, 0 },
    };

    static Texture2D T(string n) => ModContent.Request<Texture2D>(Pasta + n, AssetRequestMode.ImmediateLoad).Value;

    public static bool Usa(DefItem d) => d != null && d.Familia is Familia.CajadoMagico or Familia.TomoMagico or Familia.Orbe
        or Familia.TomoMaldito or Familia.Totem or Familia.Talisma;

    public static int Conjunto(Visual v, Origem o)
    {
        if (v == Visual.Venenoso && o == Origem.ChagaBifronte) return Sangue;
        if (v == Visual.Venenoso && (o == Origem.FlorestaPetrificada || o == Origem.RainhaMicelia)) return Natureza;
        return Math.Clamp((int)v, 0, 11);
    }

    // um em cada quatro itens usa um dos desenhos animados; o resto, um dos 8 parados
    // frente: para onde o desenho aponta, em radianos (0 = direita); quem desenha gira pela velocidade menos isso
    public static Texture2D Textura(int conjunto, int semente, int tique, out Rectangle quadro, out float frente)
    {
        int c = Math.Clamp(conjunto, 0, Conjuntos - 1);
        int s = semente & 0x7fffffff;
        if ((s >> 4) % 4 == 0)
        {
            int n = (s >> 6) % Animados;
            Texture2D a = T($"A{c:00}_{n}");
            int w = a.Width / Quadros;
            quadro = new Rectangle((tique / 4 % Quadros) * w, 0, w, a.Height);
            frente = MathHelper.ToRadians(FrenteAnimados[c][n]);
            return a;
        }
        int m = (s >> 6) % Parados;
        Texture2D t = T($"M{c:00}_{m}");
        quadro = new Rectangle(0, 0, t.Width, t.Height);
        frente = MathHelper.ToRadians(FrenteParados[c][m]);
        return t;
    }
}
