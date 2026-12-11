using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.NPCs.Chefes;
using Terraria;

namespace Ruptura.Content.Gerados;

// 0.7.2: o "visual" de cada item. Cada origem tem um estilo principal e um secundário (cósmico, venenoso, corrompido,
// sagrado, puro...) e cada item escolhe um deles e um tom de cor próprio a partir do nome. As explosões, rastros e auras
// abaixo são todas desenhadas em código com as texturas da pasta Vfx: nada copiado de outro jogo ou site.
// Os tamanhos seguem o escopo do Vfx (Vfx.Mult): quem chama passa o tamanho base e o escopo aumenta.
public enum Visual { Cosmico, Venenoso, Corrompido, Sagrado, Puro, Igneo, Glacial, Eletrico, Abissal, Telurico, Aquatico, Metalico }

public static class FxTema
{
    // (principal, secundário) por origem, na ordem do enum Origem
    static readonly (Visual a, Visual b)[] porOrigem =
    {
        (Visual.Metalico, Visual.Telurico),     // Ferromandíbula
        (Visual.Puro, Visual.Cosmico),          // Coro de Quartzo
        (Visual.Glacial, Visual.Aquatico),      // Mãe das Marés Paradas
        (Visual.Venenoso, Visual.Corrompido),   // Pântano de Ferrugem
        (Visual.Puro, Visual.Abissal),          // Geodo Uivante
        (Visual.Cosmico, Visual.Aquatico),      // Sonho Afogado
        (Visual.Igneo, Visual.Sagrado),         // Mariposa da Vela Morta
        (Visual.Telurico, Visual.Sagrado),      // Escaravelho das Areias
        (Visual.Cosmico, Visual.Puro),          // Senhor da Lua Restaurado
        (Visual.Sagrado, Visual.Metalico),      // Cavaleiro do Limiar
        (Visual.Igneo, Visual.Corrompido),      // Lanterneira
        (Visual.Aquatico, Visual.Cosmico),      // Masmorra e Sonho
        (Visual.Aquatico, Visual.Eletrico),     // Sineiro Afogado
        (Visual.Glacial, Visual.Puro),          // Matriarca da Geada
        (Visual.Abissal, Visual.Cosmico),       // Leviatã de Cordas
        (Visual.Igneo, Visual.Corrompido),      // Hidra de Fuligem
        (Visual.Metalico, Visual.Igneo),        // Ferreiro Cego
        (Visual.Cosmico, Visual.Eletrico),      // Cicatriz Celeste
        (Visual.Igneo, Visual.Metalico),        // Forja Sem Sol
        (Visual.Puro, Visual.Sagrado),          // Rainha Espelho
        (Visual.Corrompido, Visual.Abissal),    // Carcereiro do Véu
        (Visual.Venenoso, Visual.Cosmico),      // Rainha Micélia
        (Visual.Eletrico, Visual.Cosmico),      // Arauto da Cicatriz
        (Visual.Corrompido, Visual.Igneo),      // Eclipse Vivo
        (Visual.Telurico, Visual.Sagrado),      // Colosso Petrificado
        (Visual.Telurico, Visual.Venenoso),     // Floresta Petrificada
        (Visual.Corrompido, Visual.Venenoso),   // Chaga Bifronte
        (Visual.Puro, Visual.Eletrico),         // Serpente de Vidro
        (Visual.Aquatico, Visual.Corrompido),   // Almirante Afogado
        (Visual.Metalico, Visual.Eletrico),     // Engrenagem Primeva
        (Visual.Cosmico, Visual.Puro),          // Fiandeiros
        (Visual.Abissal, Visual.Cosmico),       // Tear Vazio
        (Visual.Puro, Visual.Sagrado),          // Tecelã Sem Rosto
        (Visual.Sagrado, Visual.Cosmico),       // Primeiro Fio
    };

    public static Visual De(Origem o, int semente)
    {
        var par = porOrigem[Math.Clamp((int)o, 0, porOrigem.Length - 1)];
        // 2 em cada 3 itens usam o principal
        return ((semente >> 3) % 3) == 2 ? par.b : par.a;
    }

    public static Visual De(DefItem d) => d == null ? Visual.Puro : De(d.Origem, Arte.Hash(d.Id));

    // tom próprio de cada item: gira o matiz um pouco para cada lado
    public static Color Tom(Color c, int semente)
    {
        float giro = (((semente >> 7) & 31) - 15.5f) / 15.5f * 0.07f;
        Vector3 hsl = Main.rgbToHsl(c);
        float h = hsl.X + giro;
        h -= MathF.Floor(h);
        Color r = Main.hslToRgb(h, Math.Clamp(hsl.Y * 1.1f, 0f, 1f), hsl.Z);
        r.A = c.A;
        return r;
    }

    public static Color CorDe(DefItem d) => d == null ? Color.White : Tom(d.Tema.Cor, Arte.Hash(d.Id));

    static Color Claro(Color c, float k = 0.5f) => Color.Lerp(c, Color.White, k);
    static Vector2 Dir(float a) => a.ToRotationVector2();
    static float R(float a, float b) => Main.rand.NextFloat(a, b);

    // ---------------------------------------------------------------- explosão temática
    public static void Explosao(Vector2 c, Visual v, Color cor, float raio, int semente = 0)
    {
        if (Main.dedServ || !Vfx.Perto(c, 1500f + raio * Vfx.Mult)) return;
        Color claro = Claro(cor);
        switch (v)
        {
            case Visual.Cosmico:
            {
                // nebulosa em três cores, núcleo branco, estrelas que cintilam, anel inclinado e cometas
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, Color.Lerp(cor, new Color(70, 40, 160), 0.5f), raio * 3.4f, 34, raio * 0.02f);
                Vfx.Soltar(Vfx.PGlow, c + Main.rand.NextVector2Circular(raio, raio) * 0.5f, Vector2.Zero, new Color(255, 90, 200) * 0.7f, raio * 2.2f, 40, raio * 0.02f);
                Vfx.Soltar(Vfx.PGlow, c + Main.rand.NextVector2Circular(raio, raio) * 0.5f, Vector2.Zero, new Color(90, 220, 255) * 0.7f, raio * 2.0f, 44, raio * 0.02f);
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, Color.White, raio * 1.0f, 10);
                Vfx.Soltar(Vfx.PEstrela, c, Vector2.Zero, Color.White, raio * 2.6f, 16, 0f, 1f, 0f, 0.03f);
                Vfx.Soltar(Vfx.PAnelFino, c, Vector2.Zero, claro, raio * 0.4f, 28, raio * 0.12f);
                Vfx.Soltar(Vfx.PAnel, c, Vector2.Zero, cor, raio * 0.3f, 22, raio * 0.17f);
                for (int i = 0; i < 14; i++)
                {
                    Vector2 q = c + Main.rand.NextVector2Circular(raio * 1.3f, raio * 1.3f);
                    Color e = (i % 3) switch { 0 => Color.White, 1 => new Color(150, 230, 255), _ => new Color(255, 170, 240) };
                    Vfx.Soltar(Vfx.PEstrela, q, Main.rand.NextVector2Circular(0.6f, 0.6f), e, raio * R(0.18f, 0.42f), Main.rand.Next(26, 52), 0f, 0.97f, 0f, R(-0.08f, 0.08f));
                }
                for (int i = 0; i < 6; i++)
                {
                    Vector2 d = Dir(MathHelper.TwoPi * i / 6f + R(-0.3f, 0.3f));
                    Vfx.Soltar(Vfx.PFaisca, c + d * raio * 0.2f, d * raio * 0.11f, claro, raio * 0.8f, 26, 0f, 0.93f);
                }
                break;
            }
            case Visual.Venenoso:
            {
                // nuvem tóxica que sobe, bolhas, gotas que caem e respingos
                for (int i = 0; i < 6; i++)
                    Vfx.Soltar(Vfx.PFumaca, c + Main.rand.NextVector2Circular(raio * 0.7f, raio * 0.5f), new Vector2(R(-0.6f, 0.6f), R(-1.2f, -0.3f)),
                        Color.Lerp(cor, new Color(90, 200, 40), 0.4f) * 0.5f, raio * R(1.0f, 1.6f), Main.rand.Next(40, 70), raio * 0.01f, 0.97f);
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, new Color(150, 255, 80), raio * 2.6f, 22, -raio * 0.03f);
                for (int i = 0; i < 10; i++)
                    Vfx.Soltar(Vfx.PAnelFino, c + Main.rand.NextVector2Circular(raio, raio * 0.6f), new Vector2(R(-0.4f, 0.4f), R(-1.6f, -0.6f)),
                        Claro(cor, 0.3f), raio * R(0.12f, 0.28f), Main.rand.Next(30, 55), raio * 0.004f, 0.98f, -0.01f);
                for (int i = 0; i < 10; i++)
                {
                    Vector2 d = new(R(-1f, 1f), R(-1.4f, -0.4f));
                    Vfx.Soltar(Vfx.PGlow, c, d * raio * 0.07f, new Color(170, 255, 90), raio * R(0.12f, 0.22f), Main.rand.Next(30, 50), 0f, 0.98f, raio * 0.004f);
                }
                for (int i = 0; i < 8; i++)
                {
                    Vector2 d = Dir(MathHelper.TwoPi * i / 8f);
                    Vfx.Soltar(Vfx.PFaisca, c, d * raio * 0.09f, Claro(cor, 0.2f), raio * 0.5f, 18, 0f, 0.9f, raio * 0.003f);
                }
                Vfx.Soltar(Vfx.PAnelFino, c, Vector2.Zero, cor, raio * 0.4f, 26, raio * 0.1f);
                break;
            }
            case Visual.Corrompido:
            {
                // fumaça escura que engole a luz, gavinhas vermelhas, olhos que se abrem no meio dela
                for (int i = 0; i < 7; i++)
                    Vfx.Soltar(Vfx.PFumacaEscura, c + Main.rand.NextVector2Circular(raio * 0.6f, raio * 0.6f), Main.rand.NextVector2Circular(1f, 1f),
                        new Color(24, 6, 34), raio * R(1.2f, 1.9f), Main.rand.Next(40, 70), raio * 0.012f, 0.96f);
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, Color.Lerp(cor, new Color(160, 20, 60), 0.5f), raio * 2.4f, 18, -raio * 0.02f);
                Vfx.Soltar(Vfx.PAnel, c, Vector2.Zero, new Color(200, 30, 80), raio * 0.3f, 22, raio * 0.15f);
                for (int i = 0; i < 12; i++)
                {
                    Vector2 d = Dir(R(0f, MathHelper.TwoPi));
                    Vfx.Soltar(Vfx.PChama, c + d * raio * 0.2f, d * raio * R(0.05f, 0.11f), Color.Lerp(new Color(220, 30, 90), cor, R(0f, 0.4f)), raio * R(0.4f, 0.7f), Main.rand.Next(18, 30), 0f, 0.93f);
                }
                for (int i = 0; i < 3; i++)
                {
                    Vector2 q = c + Main.rand.NextVector2Circular(raio * 0.9f, raio * 0.7f);
                    int vida = Main.rand.Next(36, 54);
                    Vfx.Soltar(Vfx.PGlow, q - new Vector2(raio * 0.08f, 0f), Vector2.Zero, new Color(255, 40, 60), raio * 0.16f, vida, 0f, 1f);
                    Vfx.Soltar(Vfx.PGlow, q + new Vector2(raio * 0.08f, 0f), Vector2.Zero, new Color(255, 40, 60), raio * 0.16f, vida, 0f, 1f);
                }
                break;
            }
            case Visual.Sagrado:
            {
                // cruz de luz, raios dourados que sobem, auréola e penas brancas que descem devagar
                Vfx.Soltar(Vfx.PEstrela, c, Vector2.Zero, new Color(255, 245, 200), raio * 3.4f, 20, 0f, 1f, 0f, 0f);
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, new Color(255, 220, 120), raio * 2.8f, 22, -raio * 0.02f);
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, Color.White, raio * 1.2f, 12);
                Vfx.Soltar(Vfx.PAnelFino, c, Vector2.Zero, new Color(255, 230, 140), raio * 0.5f, 30, raio * 0.1f);
                Vfx.Soltar(Vfx.PAnelFino, c - new Vector2(0f, raio * 0.9f), Vector2.Zero, Color.White, raio * 0.6f, 36, raio * 0.02f);
                for (int i = 0; i < 9; i++)
                {
                    Vector2 q = c + new Vector2((i - 4) * raio * 0.22f, R(-raio * 0.2f, raio * 0.2f));
                    Vfx.Soltar(Vfx.PFaisca, q, new Vector2(0f, -raio * R(0.08f, 0.14f)), Claro(new Color(255, 215, 110), 0.3f), raio * R(0.9f, 1.4f), Main.rand.Next(20, 30), 0f, 0.95f);
                }
                for (int i = 0; i < 8; i++)
                    Vfx.Soltar(Vfx.PChama, c + Main.rand.NextVector2Circular(raio * 0.8f, raio * 0.5f), new Vector2(R(-0.8f, 0.8f), R(-1.4f, 0f)),
                        Color.White, raio * R(0.25f, 0.4f), Main.rand.Next(40, 70), 0f, 0.97f, 0.015f);
                break;
            }
            case Visual.Puro:
            {
                // estilhaços de cristal, três anéis de prisma e brilhos brancos
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, Color.White, raio * 1.6f, 10);
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, claro, raio * 2.6f, 18, -raio * 0.03f);
                Color[] prisma = { new(120, 240, 255), new(255, 150, 230), new(255, 240, 150) };
                for (int i = 0; i < 3; i++)
                    Vfx.Soltar(Vfx.PAnelFino, c, Vector2.Zero, prisma[i], raio * (0.3f + 0.1f * i), 24 + i * 5, raio * (0.13f - 0.02f * i));
                for (int i = 0; i < 14; i++)
                {
                    Vector2 d = Dir(MathHelper.TwoPi * i / 14f + R(-0.15f, 0.15f));
                    Vfx.Soltar(Vfx.PFaisca, c + d * raio * 0.15f, d * raio * R(0.1f, 0.16f), i % 2 == 0 ? Color.White : claro, raio * R(0.35f, 0.6f), Main.rand.Next(16, 26), 0f, 0.9f);
                }
                for (int i = 0; i < 10; i++)
                    Vfx.Soltar(Vfx.PEstrela, c + Main.rand.NextVector2Circular(raio * 1.4f, raio * 1.4f), Vector2.Zero, Color.White, raio * R(0.15f, 0.35f),
                        Main.rand.Next(20, 40), 0f, 1f, 0f, R(-0.1f, 0.1f));
                break;
            }
            case Visual.Igneo:
            {
                Vfx.Estouro(c, cor, raio * 0.9f, 8);
                for (int i = 0; i < 12; i++)
                {
                    Vector2 d = Dir(R(0f, MathHelper.TwoPi));
                    d.Y -= 0.5f;
                    Vfx.Soltar(Vfx.PChama, c + d * raio * 0.2f, d * raio * R(0.05f, 0.1f), Color.Lerp(cor, new Color(255, 230, 140), R(0f, 0.6f)), raio * R(0.6f, 1.0f), Main.rand.Next(18, 30), -raio * 0.01f, 0.94f, -0.04f);
                }
                for (int i = 0; i < 10; i++)
                    Vfx.Soltar(Vfx.PGlow, c + Main.rand.NextVector2Circular(raio, raio * 0.5f), new Vector2(R(-1f, 1f), R(-3f, -1f)), new Color(255, 160, 60), raio * R(0.08f, 0.16f), Main.rand.Next(30, 60), 0f, 0.98f);
                for (int i = 0; i < 4; i++)
                    Vfx.Soltar(Vfx.PFumacaEscura, c + Main.rand.NextVector2Circular(raio * 0.5f, raio * 0.5f), new Vector2(R(-0.5f, 0.5f), -1.2f), new Color(40, 30, 30), raio * R(1f, 1.5f), 60, raio * 0.01f, 0.97f);
                break;
            }
            case Visual.Glacial:
            {
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, new Color(170, 235, 255), raio * 2.6f, 20, -raio * 0.03f);
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, Color.White, raio * 1.1f, 10);
                Vfx.Soltar(Vfx.PAnelFino, c, Vector2.Zero, Color.White, raio * 0.4f, 26, raio * 0.11f);
                for (int i = 0; i < 12; i++)
                {
                    Vector2 d = Dir(MathHelper.TwoPi * i / 12f);
                    Vfx.Soltar(Vfx.PFaisca, c + d * raio * 0.1f, d * raio * 0.12f, Claro(new Color(150, 230, 255), 0.4f), raio * R(0.6f, 1.0f), 22, 0f, 0.88f);
                }
                for (int i = 0; i < 12; i++)
                    Vfx.Soltar(Vfx.PGlow, c + Main.rand.NextVector2Circular(raio * 1.4f, raio), new Vector2(R(-0.4f, 0.4f), R(0.2f, 0.8f)), Color.White, raio * R(0.06f, 0.12f), Main.rand.Next(40, 80), 0f, 0.99f);
                for (int i = 0; i < 4; i++)
                    Vfx.Soltar(Vfx.PFumaca, c + Main.rand.NextVector2Circular(raio * 0.6f, raio * 0.4f), Main.rand.NextVector2Circular(0.8f, 0.4f), new Color(180, 230, 255) * 0.4f, raio * R(1f, 1.4f), 50, raio * 0.01f, 0.97f);
                break;
            }
            case Visual.Eletrico:
            {
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, Color.White, raio * 1.4f, 8);
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, claro, raio * 2.8f, 14, -raio * 0.05f);
                Vfx.Soltar(Vfx.PAnel, c, Vector2.Zero, claro, raio * 0.3f, 16, raio * 0.2f);
                // arcos curtos em zigue-zague: cada arco é uma corrente de faíscas que muda de direção
                for (int a = 0; a < 5; a++)
                {
                    Vector2 q = c;
                    float ang = R(0f, MathHelper.TwoPi);
                    for (int k = 0; k < 4; k++)
                    {
                        ang += R(-0.9f, 0.9f);
                        Vector2 d = Dir(ang);
                        Vfx.Soltar(Vfx.PFaisca, q + d * raio * 0.18f, d * 0.5f, k % 2 == 0 ? Color.White : claro, raio * 0.42f, Main.rand.Next(8, 14), 0f, 0.8f);
                        q += d * raio * 0.32f;
                    }
                }
                for (int i = 0; i < 8; i++)
                    Vfx.Soltar(Vfx.PGlow, c + Main.rand.NextVector2Circular(raio * 1.2f, raio * 1.2f), Vector2.Zero, Color.White, raio * 0.1f, Main.rand.Next(6, 14));
                break;
            }
            case Visual.Abissal:
            {
                // primeiro tudo é puxado para dentro, depois um anel escuro abre
                for (int i = 0; i < 14; i++)
                {
                    Vector2 o = Dir(R(0f, MathHelper.TwoPi)) * raio * R(1.1f, 1.6f);
                    int vida = Main.rand.Next(14, 22);
                    Vfx.Soltar(Vfx.PFaisca, c + o, -o / vida, Claro(cor, 0.2f), raio * 0.4f, vida, 0f, 1f);
                }
                Vfx.Soltar(Vfx.PAnelFino, c, Vector2.Zero, cor, raio * 2.8f, 18, -raio * 0.14f);
                Vfx.Soltar(Vfx.PFumacaEscura, c, Vector2.Zero, new Color(8, 4, 16), raio * 1.6f, 50, raio * 0.02f, 1f);
                Vfx.Soltar(Vfx.PFumacaEscura, c, Vector2.Zero, new Color(8, 4, 16), raio * 1.2f, 46, raio * 0.025f, 1f);
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, Color.Lerp(cor, new Color(120, 60, 255), 0.4f), raio * 2.4f, 30, raio * 0.03f);
                Vfx.Soltar(Vfx.PAnel, c, Vector2.Zero, new Color(150, 100, 255), raio * 0.2f, 30, raio * 0.13f);
                break;
            }
            case Visual.Telurico:
            {
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, cor, raio * 2.0f, 14, -raio * 0.03f);
                Vfx.Soltar(Vfx.PAnel, c, Vector2.Zero, Claro(cor, 0.2f), raio * 0.3f, 20, raio * 0.15f);
                for (int i = 0; i < 12; i++)
                {
                    Vector2 d = new(R(-1f, 1f), R(-1.6f, -0.3f));
                    Vfx.Soltar(Vfx.PFumaca, c, d * raio * 0.08f, Color.Lerp(new Color(120, 90, 60), cor, 0.3f), raio * R(0.15f, 0.3f), Main.rand.Next(30, 46), 0f, 0.99f, raio * 0.006f, R(-0.2f, 0.2f));
                }
                for (int i = 0; i < 6; i++)
                    Vfx.Soltar(Vfx.PFumaca, c + new Vector2(R(-raio, raio), R(-raio * 0.2f, raio * 0.2f)), new Vector2(R(-1f, 1f), -0.6f), new Color(160, 130, 90) * 0.5f, raio * R(1f, 1.6f), 60, raio * 0.012f, 0.97f);
                for (int i = 0; i < 6; i++)
                {
                    Vector2 d = Dir(R(MathHelper.Pi, MathHelper.TwoPi));
                    Vfx.Soltar(Vfx.PFaisca, c, d * raio * 0.12f, new Color(230, 210, 170), raio * 0.4f, 16, 0f, 0.9f, raio * 0.004f);
                }
                break;
            }
            case Visual.Aquatico:
            {
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, cor, raio * 2.4f, 16, -raio * 0.03f);
                Vfx.Soltar(Vfx.PAnelFino, c, Vector2.Zero, Color.White, raio * 0.3f, 24, raio * 0.12f);
                Vfx.Soltar(Vfx.PAnelFino, c, Vector2.Zero, cor, raio * 0.2f, 32, raio * 0.09f);
                for (int i = 0; i < 14; i++)
                {
                    Vector2 d = new(R(-1f, 1f), R(-1.8f, -0.5f));
                    Vfx.Soltar(Vfx.PGlow, c, d * raio * 0.08f, i % 3 == 0 ? Color.White : Claro(cor, 0.3f), raio * R(0.1f, 0.2f), Main.rand.Next(30, 50), 0f, 0.99f, raio * 0.006f);
                }
                for (int i = 0; i < 8; i++)
                    Vfx.Soltar(Vfx.PAnelFino, c + Main.rand.NextVector2Circular(raio, raio * 0.6f), new Vector2(R(-0.3f, 0.3f), R(-1.2f, -0.4f)), Color.White, raio * R(0.08f, 0.18f), Main.rand.Next(30, 50), 0f, 0.98f);
                for (int i = 0; i < 3; i++)
                    Vfx.Soltar(Vfx.PFumaca, c + Main.rand.NextVector2Circular(raio * 0.5f, raio * 0.3f), Main.rand.NextVector2Circular(0.8f, 0.5f), Color.White * 0.3f, raio * R(1f, 1.4f), 40, raio * 0.01f, 0.97f);
                break;
            }
            default: // Metálico
            {
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, Color.White, raio * 1.2f, 8);
                Vfx.Soltar(Vfx.PGlow, c, Vector2.Zero, new Color(255, 180, 90), raio * 2.2f, 14, -raio * 0.03f);
                Vfx.Soltar(Vfx.PAnel, c, Vector2.Zero, new Color(220, 225, 235), raio * 0.3f, 18, raio * 0.17f);
                for (int i = 0; i < 16; i++)
                {
                    Vector2 d = Dir(R(0f, MathHelper.TwoPi));
                    d.Y -= 0.4f;
                    Vfx.Soltar(Vfx.PFaisca, c, d * raio * R(0.08f, 0.16f), Color.Lerp(new Color(255, 200, 110), Color.White, R(0f, 0.6f)), raio * R(0.3f, 0.55f), Main.rand.Next(18, 32), 0f, 0.96f, raio * 0.006f);
                }
                for (int i = 0; i < 3; i++)
                    Vfx.Soltar(Vfx.PFumaca, c + Main.rand.NextVector2Circular(raio * 0.4f, raio * 0.4f), new Vector2(0f, -0.8f), new Color(120, 120, 130) * 0.4f, raio * R(0.8f, 1.2f), 44, raio * 0.01f, 0.97f);
                break;
            }
        }
    }

    // ---------------------------------------------------------------- rastro: uma partícula por chamada
    public static void Rastro(Vector2 p, Vector2 vel, Visual v, Color cor, float tam)
    {
        if (Main.dedServ || !Vfx.Perto(p)) return;
        Vector2 jit = Main.rand.NextVector2Circular(tam * 0.3f, tam * 0.3f);
        switch (v)
        {
            case Visual.Cosmico:
                if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PEstrela, p + jit, vel * 0.2f, Main.rand.NextBool(3) ? new Color(255, 170, 240) : Color.White, tam * R(0.6f, 1.1f), Main.rand.Next(16, 30), 0f, 0.95f, 0f, 0.08f);
                else Vfx.Soltar(Vfx.PGlow, p + jit, vel * 0.1f, Color.Lerp(cor, new Color(80, 50, 180), 0.4f) * 0.6f, tam * 2f, 24, tam * 0.02f);
                break;
            case Visual.Venenoso:
                if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PGlow, p + jit, vel * 0.15f + new Vector2(0f, 0.5f), new Color(160, 255, 80), tam * 0.6f, 30, 0f, 0.98f, 0.12f);
                else Vfx.Soltar(Vfx.PAnelFino, p + jit, new Vector2(0f, -0.8f), Claro(cor, 0.3f), tam * 0.7f, 28, tam * 0.01f, 0.98f);
                break;
            case Visual.Corrompido:
                if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PFumacaEscura, p + jit, vel * 0.1f, new Color(26, 8, 36), tam * 1.8f, 30, tam * 0.03f, 0.96f);
                else Vfx.Soltar(Vfx.PChama, p + jit, vel * 0.2f, new Color(220, 40, 90), tam * 0.9f, 18);
                break;
            case Visual.Sagrado:
                if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PFaisca, p + jit, new Vector2(0f, -2.5f), new Color(255, 225, 130), tam * 1.4f, 18, 0f, 0.95f);
                else Vfx.Soltar(Vfx.PChama, p + jit, new Vector2(R(-0.6f, 0.6f), 0.3f), Color.White, tam * 0.8f, 40, 0f, 0.98f, 0.01f);
                break;
            case Visual.Puro:
                Vfx.Soltar(Vfx.PEstrela, p + jit, vel * 0.15f, Main.rand.NextBool(2) ? Color.White : Claro(cor), tam * R(0.6f, 1f), Main.rand.Next(14, 24), 0f, 0.95f, 0f, 0.1f);
                break;
            case Visual.Igneo:
                Vfx.Soltar(Vfx.PChama, p + jit, vel * 0.15f + new Vector2(0f, -1f), Color.Lerp(cor, new Color(255, 230, 140), R(0f, 0.5f)), tam * R(0.9f, 1.4f), Main.rand.Next(14, 22), -tam * 0.02f, 0.94f, -0.04f);
                break;
            case Visual.Glacial:
                if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PGlow, p + jit, new Vector2(R(-0.3f, 0.3f), 0.5f), Color.White, tam * 0.4f, 40, 0f, 0.99f);
                else Vfx.Soltar(Vfx.PFaisca, p + jit, vel * 0.2f, new Color(180, 240, 255), tam * 1.1f, 14, 0f, 0.9f);
                break;
            case Visual.Eletrico:
                Vfx.Soltar(Vfx.PFaisca, p + jit, Main.rand.NextVector2Circular(2f, 2f), Main.rand.NextBool(2) ? Color.White : Claro(cor), tam * R(0.8f, 1.3f), Main.rand.Next(5, 10), 0f, 0.8f);
                break;
            case Visual.Abissal:
                if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PFumacaEscura, p + jit, vel * 0.05f, new Color(8, 4, 16), tam * 1.6f, 28, tam * 0.03f, 0.95f);
                else Vfx.Soltar(Vfx.PGlow, p + jit, -jit * 0.05f, Color.Lerp(cor, new Color(130, 80, 255), 0.4f), tam * 1.2f, 20);
                break;
            case Visual.Telurico:
                Vfx.Soltar(Vfx.PFumaca, p + jit, vel * 0.1f + new Vector2(0f, -0.3f), Color.Lerp(new Color(140, 110, 70), cor, 0.3f) * 0.6f, tam * 0.7f, 30, 0f, 0.98f, 0.1f, 0.1f);
                break;
            case Visual.Aquatico:
                if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PGlow, p + jit, vel * 0.1f + new Vector2(0f, -0.5f), Claro(cor, 0.3f), tam * 0.5f, 30, 0f, 0.98f, 0.12f);
                else Vfx.Soltar(Vfx.PAnelFino, p + jit, new Vector2(0f, -0.6f), Color.White, tam * 0.6f, 26);
                break;
            default:
                Vfx.Soltar(Vfx.PFaisca, p + jit, vel * 0.2f + Main.rand.NextVector2Circular(1.5f, 1.5f), new Color(255, 200, 120), tam * 0.9f, 16, 0f, 0.95f, 0.12f);
                break;
        }
    }

    // ---------------------------------------------------------------- aura desenhada (dentro de um PreDraw)
    public static void Aura(Vector2 c, Visual v, Color cor, float raio, float k, int semente)
    {
        if (k <= 0.01f) return;
        float g = Main.GameUpdateCount;
        Color claro = Claro(cor);
        switch (v)
        {
            case Visual.Cosmico:
                Vfx.Glow(c, Color.Lerp(cor, new Color(70, 40, 160), 0.4f), raio * 1.3f, 0.45f * k);
                Vfx.Glow(c, Color.White, raio * 0.35f, 0.7f * k);
                Vfx.Estrela(c, Color.White, raio * 0.8f, g * 0.03f, 0.55f * k);
                for (int i = 0; i < 3; i++)
                {
                    float a = g * 0.08f + i * 2.09f + semente;
                    Vector2 q = c + new Vector2(MathF.Cos(a) * raio * 0.9f, MathF.Sin(a) * raio * 0.3f);
                    Vfx.Glow(q, i == 0 ? new Color(255, 160, 240) : new Color(150, 230, 255), raio * 0.14f, 0.9f * k);
                }
                break;
            case Visual.Venenoso:
                Vfx.Glow(c, new Color(130, 255, 70), raio * 1.2f, 0.4f * k);
                Vfx.Anel(c, Claro(cor, 0.2f), raio * (0.55f + 0.08f * MathF.Sin(g * 0.2f)), 0.5f * k);
                Vfx.Glow(c, claro, raio * 0.4f, 0.6f * k);
                break;
            case Visual.Corrompido:
                Vfx.Glow(c, new Color(170, 20, 70), raio * 1.2f, 0.45f * k);
                Vfx.Estrela(c, new Color(255, 60, 100), raio * 0.7f, -g * 0.05f, 0.5f * k);
                Vfx.Glow(c, new Color(255, 80, 120), raio * 0.3f, 0.8f * k);
                break;
            case Visual.Sagrado:
                Vfx.Glow(c, new Color(255, 220, 120), raio * 1.3f, 0.45f * k);
                Vfx.Estrela(c, Color.White, raio * 1.1f, 0f, 0.6f * k);
                Vfx.Anel(c, new Color(255, 235, 160), raio * 0.7f, 0.5f * k);
                break;
            case Visual.Puro:
                Vfx.Glow(c, claro, raio * 1.2f, 0.4f * k);
                Vfx.Estrela(c, Color.White, raio * 0.9f, g * 0.06f, 0.6f * k);
                Vfx.Estrela(c, new Color(150, 240, 255), raio * 0.6f, -g * 0.04f + 0.4f, 0.5f * k);
                break;
            case Visual.Igneo:
                Vfx.Glow(c, new Color(255, 120, 40), raio * 1.3f, 0.5f * k);
                Vfx.Glow(c, new Color(255, 230, 150), raio * 0.45f, 0.8f * k);
                break;
            case Visual.Glacial:
                Vfx.Glow(c, new Color(160, 230, 255), raio * 1.2f, 0.45f * k);
                Vfx.Estrela(c, Color.White, raio * 0.8f, MathHelper.PiOver4, 0.55f * k);
                break;
            case Visual.Eletrico:
                Vfx.Glow(c, claro, raio * (1.1f + 0.2f * MathF.Sin(g * 0.9f)), 0.5f * k);
                Vfx.Glow(c, Color.White, raio * 0.35f, 0.9f * k);
                break;
            case Visual.Abissal:
                Vfx.Glow(c, Color.Lerp(cor, new Color(110, 60, 255), 0.4f), raio * 1.3f, 0.45f * k);
                Vfx.Anel(c, new Color(170, 120, 255), raio * 0.6f, 0.7f * k);
                break;
            case Visual.Telurico:
                Vfx.Glow(c, cor, raio * 1.1f, 0.4f * k);
                Vfx.Glow(c, Claro(cor, 0.3f), raio * 0.4f, 0.6f * k);
                break;
            case Visual.Aquatico:
                Vfx.Glow(c, cor, raio * 1.2f, 0.4f * k);
                Vfx.Anel(c, Color.White, raio * (0.5f + 0.1f * MathF.Sin(g * 0.15f)), 0.4f * k);
                break;
            default:
                Vfx.Glow(c, new Color(255, 190, 110), raio * 1.1f, 0.4f * k);
                Vfx.Glow(c, Color.White, raio * 0.3f, 0.7f * k);
                break;
        }
    }
}
