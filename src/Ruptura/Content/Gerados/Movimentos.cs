using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace Ruptura.Content.Gerados;

// 0.7.2: os movimentos dos golpes. Cada arma de golpe tem um combo de 3 movimentos tirado do nome dela, entre os
// movimentos que a família aceita, e um dos 4 finalizadores da família. Com 12 movimentos, 12 visuais e o tom de cor
// de cada item, duas armas nunca se mexem e brilham do mesmo jeito.
public enum Mov { Corte, Reverso, Giro, Duplo, Ascendente, Machadada, Oito, EstocadaCorte, Ciclone, MeiaLuaBaixa, Lancado, Xis }

public static class Movimento
{
    public static readonly string[] NomesPt =
    {
        "corte", "corte reverso", "giro completo", "corte duplo", "corte ascendente", "machadada", "oito", "estocada e corte",
        "ciclone", "meia-lua baixa", "lâmina lançada", "corte em X",
    };
    public static readonly string[] NomesEn =
    {
        "slash", "reverse slash", "full spin", "double slash", "rising slash", "overhead chop", "figure eight", "thrust and slash",
        "cyclone", "low crescent", "thrown blade", "X slash",
    };

    static readonly Mov[] espada = { Mov.Corte, Mov.Reverso, Mov.Giro, Mov.Duplo, Mov.Ascendente, Mov.Oito, Mov.EstocadaCorte, Mov.Lancado, Mov.Xis };
    static readonly Mov[] pesada = { Mov.Corte, Mov.Reverso, Mov.Giro, Mov.Machadada, Mov.Ascendente, Mov.Ciclone, Mov.MeiaLuaBaixa, Mov.Xis };
    static readonly Mov[] machado = { Mov.Corte, Mov.Reverso, Mov.Machadada, Mov.Giro, Mov.Lancado, Mov.Duplo, Mov.MeiaLuaBaixa };
    static readonly Mov[] martelo = { Mov.Machadada, Mov.Corte, Mov.Giro, Mov.Ciclone, Mov.Ascendente, Mov.MeiaLuaBaixa, Mov.Reverso };
    static readonly Mov[] foice = { Mov.Giro, Mov.Ciclone, Mov.Corte, Mov.Reverso, Mov.Oito, Mov.Duplo, Mov.Lancado, Mov.Xis };

    static Mov[] Lista(Familia f) => f switch
    {
        Familia.EspadaPesada => pesada,
        Familia.Machado => machado,
        Familia.Martelo => martelo,
        Familia.Foice => foice,
        _ => espada,
    };

    // o movimento de cada passo do combo (0, 1, 2) de uma arma
    public static Mov DoPasso(Familia f, int semente, int passo)
    {
        Mov[] l = Lista(f);
        int a = (semente >> 2) % l.Length;
        int b = (semente >> 9) % l.Length;
        if (b == a) b = (b + 1) % l.Length;
        int c = (semente >> 15) % l.Length;
        return l[passo == 0 ? a : passo == 1 ? b : c];
    }

    // qual dos 4 finalizadores da família a arma usa
    public static int Finalizador(int semente) => (semente >> 20) & 3;

    // movimentos que passam duas vezes pelo mesmo inimigo (o tempo entre acertos cai pela metade)
    public static bool DuasPassadas(Mov m) => m is Mov.Duplo or Mov.Xis or Mov.Oito or Mov.Ciclone;

    // a curva do golpe: recua um pouco, desce rápido e acompanha no fim
    public static float Curva(float p)
    {
        if (p < 0.15f) return -0.08f * (p / 0.15f);
        if (p < 0.70f) { float t = (p - 0.15f) / 0.55f; return -0.08f + 1.13f * (1f - (1f - t) * (1f - t) * (1f - t)); }
        float u = (p - 0.70f) / 0.30f;
        return 1.05f - 0.05f * u;
    }

    static float Rapida(float p) => 1f - MathF.Pow(1f - Math.Clamp(p, 0f, 1f), 3f);

    // pose da arma num ponto do golpe: ângulo da lâmina, alcance (1 = comprimento da arma) e deslocamento do cabo
    public static void Pose(Mov m, float prog, float mira, int dir, float arco, float lamina, out float ang, out float alcance, out Vector2 desloc)
    {
        alcance = 1f;
        desloc = Vector2.Zero;
        float c = Curva(prog);
        float meio = arco / 2f;
        switch (m)
        {
            case Mov.Reverso:
                ang = MathHelper.Lerp(mira + dir * meio, mira - dir * meio, c);
                break;
            case Mov.Giro:
                ang = mira - dir * MathHelper.Pi + dir * MathHelper.TwoPi * Rapida(prog);
                break;
            case Mov.Duplo:
                ang = prog < 0.5f ? MathHelper.Lerp(mira - dir * meio, mira + dir * meio, Curva(prog * 2f))
                                  : MathHelper.Lerp(mira + dir * meio, mira - dir * meio, Curva((prog - 0.5f) * 2f));
                break;
            case Mov.Ascendente:
                ang = MathHelper.Lerp(mira + dir * 1.9f, mira - dir * 1.7f, c);
                alcance = 0.9f + 0.25f * c;
                break;
            case Mov.Machadada:
                ang = MathHelper.Lerp(mira - dir * 2.5f, mira + dir * 1.2f, Rapida(Math.Max(0f, prog - 0.12f) * 1.3f));
                alcance = 1.05f;
                break;
            case Mov.Oito:
                ang = mira + dir * 1.25f * MathF.Sin(MathHelper.TwoPi * prog);
                alcance = 1f - 0.22f * MathF.Abs(MathF.Cos(MathHelper.TwoPi * prog));
                break;
            case Mov.EstocadaCorte:
                if (prog < 0.4f)
                {
                    ang = mira;
                    alcance = 0.6f + 0.8f * Rapida(prog / 0.4f);
                }
                else
                {
                    ang = MathHelper.Lerp(mira, mira + dir * 1.8f, Rapida((prog - 0.4f) / 0.6f));
                    alcance = 1.4f - 0.4f * (prog - 0.4f) / 0.6f;
                }
                break;
            case Mov.Ciclone:
                ang = mira - dir * MathHelper.Pi + dir * MathHelper.TwoPi * 2f * Rapida(prog);
                alcance = 0.85f + 0.4f * prog;
                break;
            case Mov.MeiaLuaBaixa:
            {
                float a = MathHelper.Lerp(2.7f, 0.25f, c);
                ang = dir > 0 ? a : MathHelper.Pi - a;
                alcance = 1.1f;
                break;
            }
            case Mov.Lancado:
            {
                // a lâmina sai girando na direção da mira e volta para a mão
                float ida = MathF.Sin(MathHelper.Pi * Math.Clamp(prog, 0f, 1f));
                desloc = mira.ToRotationVector2() * lamina * 2.6f * ida;
                ang = mira + dir * MathHelper.TwoPi * 2f * prog;
                alcance = 0.8f;
                break;
            }
            case Mov.Xis:
            {
                Vector2 lado = (mira + MathHelper.PiOver2).ToRotationVector2() * lamina * 0.22f;
                if (prog < 0.5f)
                {
                    ang = MathHelper.Lerp(mira - dir * 1.2f, mira + dir * 1.2f, Curva(prog * 2f));
                    desloc = -lado;
                }
                else
                {
                    // a segunda passada sobe pelo outro lado: as duas se cruzam na frente
                    ang = MathHelper.Lerp(mira + dir * 1.2f, mira - dir * 1.2f, Curva((prog - 0.5f) * 2f));
                    desloc = lado;
                }
                break;
            }
            default: // Corte
                ang = MathHelper.Lerp(mira - dir * meio, mira + dir * meio, c);
                break;
        }
    }
}
