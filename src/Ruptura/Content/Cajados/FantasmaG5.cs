using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.ID;

namespace Ruptura.Content.Cajados;

// 0.8.0k: golpes novos do Eclipse Vivo, do Colosso Petrificado e da Serpente de Vidro (os dois últimos também nos
// grimórios da Floresta Petrificada). Nada aqui desenha direto no AI; o cone do Olhar é desenhado no Fundo.
public static partial class FantasmaChefe
{
    static readonly Color CorPedra = new(150, 130, 110);

    static void NovosG5(List<DefG> l)
    {
        Novo(l, "eclipse.devorar", 17, "Devorar a Luz", "Devour the Light", "tudo escurece e é puxado para ele; no fim estoura em nova, três ondas com brechas trocadas",
            "everything darkens and is pulled toward it; then it bursts in a nova of three waves with shifting gaps", 8, 5f, EclipseDevorar).B(BuffID.OnFire3, 240);
        Novo(l, "eclipse.proeminencias", 17, "Proeminências", "Prominences", "arcos de plasma saem da borda dele e descem até o chão perto do alvo, onde o fogo estoura",
            "arcs of plasma leave its rim and fall to the ground near the target, where the fire bursts", 8, 5f, EclipseProeminencias).B(BuffID.OnFire3, 240);
        Novo(l, "eclipse.chicote", 17, "Chicote de Tentáculos", "Tentacle Lash", "os tentáculos chicoteiam de longe e cada chicotada solta uma fileira de labaredas que varre em arco",
            "its tentacles lash from afar, and each lash throws a row of flames that sweeps in an arc", 8, 5f, EclipseChicote).B(BuffID.OnFire, 240);
        Novo(l, "eclipse.calor", 17, "Onda de Calor", "Heat Wave", "vira um sol e solta uma onda de calor que queima tudo em volta por um tempo",
            "becomes a sun and gives off a heat wave that burns everything around it for a while", 10, 6f, EclipseCalor).B(BuffID.OnFire3, 300);
        Novo(l, "eclipse.olhar", 17, "Olhar que Apaga", "Extinguishing Gaze", "um cone de escuridão sai do olho e segue o alvo; dentro dele brasas acendem no ar e disparam",
            "a cone of darkness leaves its eye and follows the target; embers kindle inside it and shoot out", 8, 6f, EclipseOlhar).B(BuffID.OnFire3, 180)
            .Fu(f => { if (f.T >= 20 && f.T < 96) Vfx.Cone(f.Pos, f.A, new Color(255, 110, 60), 520f, 150f, 0.16f); });

        Novo(l, "colosso.desabar", 19, "Desabamento", "Collapse", "o corpo desmorona: chove pedra em volta do alvo e o chão treme jogando os inimigos para cima",
            "its body crumbles: stone rains around the target and the ground quakes, tossing enemies upward", 10, 6f, ColossoDesabar).Sobe(10f);
        Novo(l, "colosso.pisao", 19, "Passos de Pedra", "Stone Stride", "avança a passos pesados até o alvo e termina com um pisão: onda de choque e colunas de pedra",
            "advances in heavy steps toward the target and ends with a stomp: a shockwave and stone columns", 10, 4f, ColossoPisao).Sobe(12f);
        Novo(l, "colosso.arremesso", 19, "Arremesso de Pedregulhos", "Boulder Toss", "arranca pedregulhos da montanha das costas e joga em arco no alvo; eles se partem em pedras que quicam",
            "tears boulders from the mountain on its back and hurls them at the target; they break into bouncing rocks", 10, 4f, ColossoArremesso).Emp(8f, 4f);
        Novo(l, "colosso.runas", 19, "Pegadas de Pedra", "Stone Footprints", "o chão debaixo dos inimigos vira runa e acende numa coluna de âmbar que racha a defesa",
            "the ground beneath enemies turns to runes that flare into amber columns which crack their defense", 8, 4f, ColossoRunas).B(BuffID.Slow, 180).B2(BuffID.Ichor, 180);
        Novo(l, "colosso.varrer", 19, "Varrida de Braço", "Arm Sweep", "varre o braço em arco na frente dele, ida e volta, soltando lascas de âmbar",
            "sweeps its arm in an arc in front, there and back, shedding amber shards", 8, 4f, ColossoVarrer).Emp(10f, 5f);
        Novo(l, "colosso.transformacao", 19, "Transformação", "Transformation", "o corpo incha em três arrancos, cada um soltando pedra e uma onda de luz de âmbar",
            "its body swells in three surges, each throwing stone and a wave of amber light", 10, 5f, ColossoTransformacao).Emp(9f, 4f);
        Novo(l, "colosso.estatuas", 19, "Estátuas Andantes", "Walking Statues", "ergue três estátuas de pedra que andam até o alvo e se quebram em colunas",
            "raises three stone statues that walk to the target and shatter into columns", 10, 4f, ColossoEstatuas).Sobe(8f);

        Novo(l, "serpente.lente", 18, "Lente", "Lens", "enrola-se num anel acima do alvo e junta a luz num ponto que persegue o inimigo, esquenta e estoura",
            "coils into a ring above the target and gathers light into a point that chases the enemy, heats up and bursts", 8, 6f, SerpenteLente).B(BuffID.OnFire3, 240);
        Novo(l, "serpente.refracao", 18, "Refração", "Refraction", "acende quatro prismas em volta do alvo e dispara um feixe em cada um; todos devolvem a luz no alvo",
            "lights four prisms around the target and fires a beam into each; they all bend the light onto the target", 8, 5f, SerpenteRefracao).B(BuffID.OnFire, 180);
        Novo(l, "serpente.enrolar", 18, "Enrolar", "Coil", "dá voltas em volta do alvo fechando um anel de vidro, e os gomos atiram para dentro em ondas",
            "circles the target closing a ring of glass, while its segments fire inward in waves", 8, 5f, SerpenteEnrolar).B(BuffID.Bleeding, 240);
        Novo(l, "serpente.investida", 18, "Investida de Vidro", "Glass Charge", "marca a linha e atravessa o alvo soltando cacos para os dois lados",
            "marks its line and charges through the target, shedding shards to both sides", 8, 4f, SerpenteInvestida).Emp(9f, 3f).B(BuffID.Bleeding, 180);
        Novo(l, "serpente.cacos", 18, "Paredes de Cacos", "Shard Walls", "passa por cima do alvo de um lado ao outro e os gomos disparam paredes de dardos de cristal",
            "passes over the target from side to side while its segments fire walls of crystal darts", 8, 6f, SerpenteCacos).B(BuffID.Bleeding, 240);
    }

    // ---------------------------------------------------------------- Eclipse Vivo (fica longe, no céu; não investe)
    static Vector2 BordaEclipse(Fan f, int i) => f.Pos + new Vector2((i % 2 == 0 ? -1 : 1) * f.Hc * (0.18f + 0.06f * (i / 2)), -f.Hc * 0.36f);

    static Vector2 Bezier(Vector2 a, Vector2 c, Vector2 b, float p) => Vector2.Lerp(Vector2.Lerp(a, c, p), Vector2.Lerp(c, b, p), p);

    static void EclipseDevorar(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 112; f.Duracao = 132; f.A = Main.rand.NextFloat(MathHelper.TwoPi); }
        if (t == 12) { Ataca(f, true); Som(f, 1, 0.6f, -0.3f); }
        if (t >= 14 && t < 64)
        {
            Puxar(f, f.Pos, 520f, 7f);
            Area(f, f.Pos, f.Hc * 0.42f);
            for (int i = 0; i < 2; i++)
            {
                Vector2 de = f.Pos + Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(240f, 480f);
                Vfx.Soltar(Vfx.PFumacaEscura, de, (f.Pos - de) / 20f, new Color(30, 20, 40) * 0.6f, 44f, 20, -1f, 1f);
            }
            if (t % 3 == 0) Vfx.Soltar(Vfx.PChama, f.Pos + Main.rand.NextVector2CircularEdge(f.Hc * 0.45f, f.Hc * 0.45f), Vector2.Zero, Vfx.Fogo, 16f, 16);
            if (t % 12 == 0) Som(f, 2, 0.3f, -0.2f);
        }
        int k = t == 66 ? 0 : t == 78 ? 1 : t == 90 ? 2 : -1;
        if (k < 0) return;
        Som(f, 3, 0.7f, 0.1f * k);
        Tremor(f, 4f);
        Onda(f, f.Pos, 340f, Vfx.Fogo, 18);
        Vfx.Estouro(f.Pos, k == 1 ? Color.White : Vfx.Fogo, 80f, 16);
        float brecha = f.A + k * 2.1f;
        for (int i = 0; i < 24; i++)
        {
            float a = i * MathHelper.TwoPi / 24f;
            if (Math.Abs(MathHelper.WrapAngle(a - brecha)) < 0.4f) continue;
            Tiro(f, f.Pos, a.ToRotationVector2() * (7f + k), 264 + i % 5, 1.3f, 14f, 70);
        }
    }

    static void EclipseProeminencias(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 104; f.Duracao = 130;
            f.Pts = new Vector2[4];
            float[] dx = { -150f, 150f, -40f, 60f };
            for (int i = 0; i < 4; i++) f.Pts[i] = NoChao(f.Alvo + new Vector2(dx[i], 0f));
        }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (f.Pts == null) return;
        for (int i = 0; i < 4; i++)
        {
            int dt = t - (18 + i * 14);
            if (dt < 0 || dt > 30) continue;
            Vector2 a = BordaEclipse(f, i), b = f.Pts[i];
            Vector2 c = new Vector2((a.X + b.X) * 0.5f, Math.Min(a.Y, b.Y) - 180f);
            if (dt == 0) { Aviso(f, b - new Vector2(0f, 8f), 60f, Vfx.Fogo, 30); Som(f, 2, 0.4f, 0.1f * i); }
            // a trilha de brilho avisa o arco
            if (dt < 12 && dt % 2 == 0) Vfx.Soltar(Vfx.PGlow, Bezier(a, c, b, dt / 12f), Vector2.Zero, Vfx.Fogo * 0.5f, 26f, 20);
            if (dt >= 14 && dt < 26)
            {
                Bala s = Tiro(f, Bezier(a, c, b, (dt - 13) / 12f), Vector2.Zero, 192 + dt % 8, 1.4f, 16f, 24);
                s.Parada = true;
                Vfx.Labareda(s.Pos, Vector2.Zero, Vfx.Fogo, 24f);
            }
            if (dt == 26)
            {
                Golpe(f, b - new Vector2(0f, 24f), 80f, 3);
                Vfx.Estouro(b, Vfx.Fogo, 60f, 14);
                Tremor(f, 3f);
                Som(f, 3, 0.5f, 0.1f * i, b);
                Fogo(f, b + new Vector2(-24f, -10f), Vfx.Fogo, 70, 1.2f);
                Fogo(f, b + new Vector2(24f, -10f), Vfx.Fogo, 70, 1.2f);
            }
        }
    }

    static void EclipseChicote(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 124; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        int k = t < 40 ? 0 : t < 62 ? 1 : 2;
        int dt = t - (18 + k * 22);
        if (dt < 0 || dt >= 14) return;
        float a0 = (f.Alvo - f.Pos).ToRotation();
        float s = (k % 2 == 0 ? 1f : -1f) * (f.Lado > 0 ? 1f : -1f);   // de cima para baixo, depois de baixo para cima
        float a = a0 + s * MathHelper.Lerp(-0.9f, 0.9f, dt / 13f);
        Vector2 raiz = f.Pos + a.ToRotationVector2() * f.Hc * 0.3f;
        Vector2 ponta = raiz + a.ToRotationVector2() * 240f;
        Manter(ref f.Ref, f, raiz, ponta, 14f, new Color(110, 40, 60), 2.2f, -9);
        if (dt == 0) Som(f, 2, 0.5f, 0.1f * k);
        Bala b = Tiro(f, ponta, a.ToRotationVector2() * 11f, 64 + dt % 8, 1.4f, 15f, 46);
        b.Cor = new Color(255, 200, 160);
    }

    static void EclipseCalor(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 112; f.Duracao = 130; }
        if (t == 12) { Ataca(f, true); Som(f, 1, 0.6f, -0.2f); }
        if (t >= 12 && t < 44)
        {
            float k = (t - 12) / 32f;
            Luz(f.Pos, Vfx.Fogo, f.Hc * (0.4f + k * 0.6f), 0.3f + k * 0.4f);
            Vfx.Carga(f.Pos, Vfx.Brasa, f.Hc * 0.8f, 2);
        }
        if (t == 44)
        {
            Zona(f, f.Pos, 300f, new Color(255, 140, 60), 62);
            Vfx.Choque(f.Pos, Vfx.Fogo, 300f, 26, 2);
            Som(f, 2, 0.7f, -0.3f);
            Tremor(f, 3f);
        }
        if (t >= 44 && t < 106)
        {
            for (int i = 0; i < 2; i++)
                Vfx.Soltar(Vfx.PFumaca, f.Pos + Main.rand.NextVector2Circular(300f, 300f), new Vector2(0f, -1.6f), new Color(255, 150, 80) * 0.18f, 40f, 30, 1f, 0.97f);
            if (t % 4 == 0) Vfx.Soltar(Vfx.PChama, f.Pos + Main.rand.NextVector2CircularEdge(f.Hc * 0.5f, f.Hc * 0.5f), new Vector2(0f, -2f), Vfx.Fogo, 18f, 20);
            if (t % 20 == 4) Som(f, 3, 0.3f, 0.2f);
        }
    }

    static void EclipseOlhar(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 128; f.A = (f.Alvo - f.Pos).ToRotation(); f.P2 = f.Alvo; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        foreach (Bala b in f.Balas)
            if (b.Tipo == 61 && b.Q >= 16)
            {
                b.Tipo = 62; b.Parada = false; b.K = 0.08f;
                NPC quem = Perto(b.Pos, 500f);
                b.Vel = ((quem.IsNull ? f.P2 : quem.Center) - b.Pos).SafeNormalize(Vector2.UnitY) * 11f;
            }
        if (t < 20 || t >= 96) return;
        // o cone segue devagar o inimigo mais perto do ponto mirado
        NPC n = Perto(f.P2, 500f);
        if (!n.IsNull) f.P2 = Vector2.Lerp(f.P2, n.Center, 0.05f);
        f.A += MathHelper.Clamp(MathHelper.WrapAngle((f.P2 - f.Pos).ToRotation() - f.A), -0.025f, 0.025f);
        for (int j = -1; j <= 1; j++) Linha(f, f.Pos, f.Pos + (f.A + j * 0.13f).ToRotationVector2() * 520f, 20f);
        if (t % 2 == 0)
        {
            Vector2 p = f.Pos + (f.A + Main.rand.NextFloat(-0.2f, 0.2f)).ToRotationVector2() * Main.rand.NextFloat(80f, 500f);
            Vfx.Soltar(Vfx.PFumacaEscura, p, Vector2.Zero, new Color(30, 15, 30) * 0.5f, 40f, 20, 0.5f, 0.95f);
        }
        if (t % 8 == 0)
        {
            // a brasa acende no ar dentro do cone, para um instante e depois dispara
            Vector2 p = f.Pos + (f.A + Main.rand.NextFloat(-0.2f, 0.2f)).ToRotationVector2() * Main.rand.NextFloat(140f, 460f);
            Bala b = Tiro(f, p, Vector2.Zero, 160 + t % 8, 1.2f, 12f, 70, 61);
            b.Parada = true;
            Vfx.Estouro(p, Vfx.Brasa, 12f, 3, false);
            if (t % 24 == 0) Som(f, 2, 0.3f, 0.3f);
        }
    }

    // ---------------------------------------------------------------- Colosso Petrificado (terrestre, gigante)
    static void PilarPedra(Fan f, float x, float y, int n, int vida = 16)
    {
        float chao = ChaoY(x, y - 60f, y);
        int semente = Math.Abs((int)x);
        for (int i = 0; i < n; i++)
        {
            Bala b = Tiro(f, new Vector2(x + Main.rand.NextFloat(-4f, 4f), chao - 18f - i * 34f), Vector2.Zero, 272 + (i + semente) % 3, 1.6f, 20f, vida + i * 2);
            b.Parada = true; b.Rot = Main.rand.NextFloat(MathHelper.TwoPi);
        }
        Poeira(new Vector2(x, chao), CorPedra, 3, 20f);
    }

    static void ColossoDesabar(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 132; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 18 && t < 100 && t % 3 == 0)
        {
            float x = f.Alvo.X + Main.rand.NextFloat(-320f, 320f);
            Bala b = Tiro(f, new Vector2(x, f.Alvo.Y - 560f), new Vector2(Main.rand.NextFloat(-1f, 1f), 4f), Main.rand.NextBool(4) ? 280 : 272 + Main.rand.Next(3),
                Main.rand.NextFloat(1.2f, 1.8f), 18f, 90, 63);
            b.Grav = 0.4f; b.Giro = Main.rand.NextFloat(-0.15f, 0.15f); b.Ini = NoChao(new Vector2(x, f.Alvo.Y));
        }
        foreach (Bala b in f.Balas)
            if (b.Tipo == 63 && b.Pos.Y >= b.Ini.Y - 14f)
            {
                b.Viva = false;
                Poeira(b.Pos, CorPedra, 2, 20f);
                Faiscas(b.Pos, Vfx.Ambar, 3, 3f);
            }
        if (t >= 30 && t < 100 && (t - 30) % 24 == 0)
        {
            // o chão treme: a onda corre rente ao terreno e joga para cima quem pisa nele
            Tremor(f, 6f);
            Som(f, 2, 0.6f, -0.3f);
            Vector2 c = NoChao(f.Alvo);
            Onda(f, c - new Vector2(0f, 10f), 360f, Vfx.Ambar, 16);
            Poeira(c, CorPedra, 10, 300f);
        }
    }

    static void ColossoPisao(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 120; f.N = f.Alvo.X >= f.Pe.X ? 1 : -1; f.Lado = f.N; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 14 && t < 54)
        {
            int dt = (t - 14) % 10;
            if (dt < 6 && Math.Abs(f.Alvo.X - f.Pe.X) > 60f) Correr(f, f.Alvo.X, 9f);
            if (dt == 6)
            {
                Tremor(f, 4f);
                Som(f, 2, 0.5f, -0.2f);
                Golpe(f, f.Pe - new Vector2(0f, 20f), 70f, 3);
                Poeira(f.Pe, CorPedra, 5, 60f);
                Fio(f, f.Pe + new Vector2(-40f, -2f), f.Pe + new Vector2(40f, -2f), 0f, Vfx.Ambar, 30, 1.5f);   // a rachadura
            }
        }
        if (t == 62)
        {
            Tremor(f, 9f);
            Som(f, 3, 0.8f, -0.3f);
            Golpe(f, f.Pe - new Vector2(0f, 40f), 140f, 4);
            Onda(f, f.Pe - new Vector2(0f, 10f), 280f, Vfx.Ambar, 16);
            Vfx.Estouro(f.Pe, Vfx.Ambar, 70f, 16);
        }
        if (t > 62 && t <= 86 && (t - 62) % 4 == 0)
        {
            int k = (t - 62) / 4;
            for (int s = -1; s <= 1; s += 2) PilarPedra(f, f.Pe.X + s * (60f + k * 56f), f.Pe.Y, 2 + k / 2);
        }
    }

    static void ColossoArremesso(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 92; f.Duracao = 130; }
        Vector2 mao = f.Pos + new Vector2(f.Lado * f.Hc * 0.15f, -f.Hc * 0.42f);
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        int k = t == 20 ? 0 : t == 38 ? 1 : t == 56 ? 2 : -1;
        if (k >= 0)
        {
            Som(f, 2, 0.6f, -0.1f * k);
            Vector2 para = NoChao(f.Alvo + new Vector2((k - 1) * 110f, 0f));
            Bala b = Tiro(f, mao, Arco(mao, para, 36f, 0.32f), k == 1 ? 280 : 272 + k, 2.6f, 30f, 80, 64);
            b.Grav = 0.32f; b.Giro = 0.12f * f.Lado; b.Ini = para;
            Aviso(f, para - new Vector2(0f, 10f), 80f, Vfx.Ambar, 36);
            Poeira(mao, CorPedra, 4, 30f);
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 64) continue;
            bool bateu = b.Q > 10 && Solido(b.Pos);
            if (b.Q < 36 && !bateu) continue;
            b.Viva = false;
            Vector2 c = bateu ? new Vector2(b.Pos.X, Chao(b.Pos)) : b.Ini;
            Tremor(f, 5f);
            Som(f, 3, 0.6f, 0f, c);
            Golpe(f, c - new Vector2(0f, 30f), 100f, 3);
            Vfx.Estouro(c, Vfx.Ambar, 60f, 14);
            Poeira(c, CorPedra, 10, 70f);
            for (int i = 0; i < 5; i++)
            {
                Bala r = Tiro(f, c - new Vector2(0f, 30f), new Vector2(Main.rand.NextFloat(-6f, 6f), -Main.rand.NextFloat(5f, 9f)), 272 + i % 3, 1.1f, 14f, 60);
                r.Grav = 0.35f; r.Quica = true; r.Giro = 0.2f;
            }
        }
    }

    static void MarcaRuna(Fan f, Vector2 p)
    {
        Bala b = Tiro(f, p - new Vector2(0f, 4f), Vector2.Zero, -8, 46f, 0f, 30, 65);
        b.Cor = Vfx.Ambar;
        Tiro(f, p - new Vector2(0f, 6f), Vector2.Zero, 261 + Main.rand.Next(3), 1.4f, 0f, 30).Parada = true;
    }

    static void ColossoRunas(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 130; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t == 18 || t == 46 || t == 74)
        {
            Som(f, 2, 0.5f, 0.1f);
            int n = 0;
            foreach (NPC alvo in Main.ActiveNPCs)
            {
                if (n >= 5) break;
                if (!alvo.CanBeChasedBy() || Vector2.Distance(alvo.Center, f.Alvo) > 600f) continue;
                MarcaRuna(f, NoChao(alvo.Bottom - new Vector2(0f, 8f)));
                n++;
            }
            if (n == 0) MarcaRuna(f, NoChao(f.Alvo));
            // lascas de âmbar para quem parou em cima
            Leque(f, f.Pos + new Vector2(f.Lado * f.Hc * 0.2f, -f.Hc * 0.2f), f.Alvo - f.Pos, 5, 0.6f, 10f, 275, 1.3f, 13f, 50);
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 65 || b.Q < 26) continue;
            b.Viva = false;
            Golpe(f, b.Pos - new Vector2(0f, 24f), 64f, 4);
            Feixe(f, b.Pos, b.Pos - new Vector2(0f, 120f), 0f, Vfx.Ambar, 14, 1.4f);
            Vfx.Estouro(b.Pos, Vfx.Ambar, 40f, 10);
            Som(f, 3, 0.4f, 0.2f, b.Pos);
        }
    }

    static void ColossoVarrer(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 120; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        Vector2 ombro = f.Pos + new Vector2(f.Lado * f.Hc * 0.12f, -f.Hc * 0.25f);
        float comp = f.Hc * 0.6f + 90f;
        int k = t < 50 ? 0 : 1;
        int dt = t - (k == 0 ? 22 : 56);
        if (dt < 0 || dt >= 18) return;
        float p = Suave(dt / 17f);
        float rel = k == 0 ? MathHelper.Lerp(-1.7f, 0.7f, p) : MathHelper.Lerp(0.7f, -1.7f, p);
        float a = f.Lado > 0 ? rel : MathHelper.Pi - rel;
        Vector2 mao = ombro + a.ToRotationVector2() * comp;
        Manter(ref f.Ref, f, ombro, mao, 30f, CorPedra, 4f, -9);
        Area(f, mao, 40f);
        if (dt == 0) Som(f, 2, 0.7f, -0.2f * k);
        if (dt % 2 == 0)
        {
            Vector2 tang = (a + MathHelper.PiOver2 * f.Lado * (k == 0 ? 1 : -1)).ToRotationVector2();
            Bala b = Tiro(f, mao, tang * 10f + a.ToRotationVector2() * 3f, 275 + dt / 2 % 2, 1.3f, 13f, 50);
            b.Grav = 0.1f;
        }
        Poeira(mao, CorPedra, 1, 20f);
    }

    static void ColossoTransformacao(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 124; }
        Vector2 peito = f.Pos + new Vector2(f.Lado * f.Hc * 0.04f, -f.Hc * 0.08f);
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        for (int k = 0; k < 3; k++)
        {
            int at = 30 + k * 24;
            if (t >= at - 14 && t < at)
            {
                Vfx.Carga(peito, Vfx.Ambar, 70f + k * 20f, 2);
                Luz(peito, Vfx.Ambar, 30f + (t - at + 14) * 3f, 0.5f);
            }
            if (t != at) continue;
            Tremor(f, 5f + k * 2f);
            Som(f, 2 + k % 2, 0.7f, -0.2f + 0.1f * k);
            Golpe(f, f.Pos, f.Hc * 0.6f + k * 30f, 4);
            Onda(f, peito, 220f + k * 70f, Vfx.Ambar, 16);
            Vfx.Estouro(peito, Vfx.Ambar, 70f + k * 15f, 16);
            AnelTiros(f, peito, 10 + k * 2, 8f, 275, 1.3f, 13f, 50, k * 0.3f);
            for (int i = 0; i < 6; i++)
            {
                Bala r = Tiro(f, f.Pos + Main.rand.NextVector2Circular(f.Hc * 0.3f, f.Hc * 0.3f), new Vector2(Main.rand.NextFloat(-7f, 7f), -Main.rand.NextFloat(6f, 11f)),
                    272 + i % 3, 1.3f, 15f, 70);
                r.Grav = 0.35f; r.Giro = 0.15f;
            }
        }
    }

    static void ColossoEstatuas(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 70; f.Duracao = 140; }
        if (t == 12) { Ataca(f); Som(f, 1); }
        if (t == 22)
        {
            Som(f, 2, 0.6f, -0.3f);
            Tremor(f, 4f);
            for (int i = 0; i < 3; i++)
            {
                Vector2 c = NoChao(new Vector2(f.Pe.X + f.Lado * (40f + i * 50f), f.Pe.Y));
                Bala b = Tiro(f, c - new Vector2(0f, 26f), Vector2.Zero, 280, 1.9f, 24f, 110, 66);
                b.Parada = true; b.N2 = i; b.Ini = c;
                Poeira(c, CorPedra, 6, 30f);
            }
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 66) continue;
            // a estátua anda aos pulinhos até o alvo
            int dir = f.Alvo.X >= b.Pos.X ? 1 : -1;
            float nx = b.Pos.X + dir * 3.2f;
            float gy = ChaoY(nx, b.Pos.Y - 30f, b.Ini.Y);
            float pulo = Math.Abs(MathF.Sin((b.Q + b.N2 * 7) * 0.25f)) * 14f;
            b.Pos = new Vector2(nx, gy - 26f - pulo);
            b.Rot = MathF.Sin(b.Q * 0.25f) * 0.15f;
            if (Math.Abs(f.Alvo.X - b.Pos.X) > 26f && b.Q < 90) continue;
            b.Viva = false;
            Vector2 c = new Vector2(b.Pos.X, gy);
            Golpe(f, c - new Vector2(0f, 30f), 90f, 3);
            Vfx.Estouro(c - new Vector2(0f, 20f), Vfx.Ambar, 50f, 12);
            Tremor(f, 3f);
            Som(f, 3, 0.5f, 0.1f * b.N2, c);
            PilarPedra(f, c.X, c.Y, 3);
        }
    }

    // ---------------------------------------------------------------- Serpente de Vidro (a cabeça anda e os gomos seguem)
    static void CorpoSegue(Fan f)
    {
        if (f.Pts == null) return;
        Vector2 ant = f.Pos;
        float passo = f.Hc * 0.5f;
        for (int i = 0; i < f.Pts.Length; i++)
        {
            Vector2 d = f.Pts[i] - ant;
            f.Pts[i] = ant + (d.LengthSquared() < 1f ? -f.Mira : d.SafeNormalize(-f.Mira)) * passo;
            ant = f.Pts[i];
        }
    }

    // a cabeça vai para `para`, aponta para onde anda, e o corpo segue como uma corda
    static void MoverSerpente(Fan f, Vector2 para)
    {
        Vector2 d = para - f.Pos;
        if (d.LengthSquared() > 0.25f)
        {
            f.Mira = d.SafeNormalize(f.Mira);
            f.Ang = f.Mira.ToRotation();
            f.Perp = f.Mira.RotatedBy(MathHelper.PiOver2);
            f.Lado = d.X >= 0f ? 1 : -1;
        }
        f.Pos = para;
        CorpoSegue(f);
    }

    static void ApontarSerpente(Fan f, Vector2 para)
    {
        f.Mira = (para - f.Pos).SafeNormalize(f.Mira);
        f.Ang = f.Mira.ToRotation();
        f.Perp = f.Mira.RotatedBy(MathHelper.PiOver2);
    }

    static void SerpenteLente(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 112; f.Duracao = 132; f.P1 = f.Pos; f.P3 = f.Alvo + new Vector2(0f, -230f); f.P2 = f.P3; f.A = (f.Pos - f.P3).ToRotation(); }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        Vector2 anel = f.P3 + (f.A + t * 0.16f).ToRotationVector2() * 64f;
        MoverSerpente(f, t < 18 ? Vector2.Lerp(f.P1, anel, Suave(t / 18f)) : anel);
        if (t < 30 || t >= 112) return;
        // o ponto de luz desce e segue o inimigo mais perto, mais devagar que ele
        NPC n = Perto(f.P2, 700f);
        Vector2 quer = n.IsNull ? NoChao(f.Alvo) - new Vector2(0f, 20f) : n.Center;
        Vector2 d = quer - f.P2;
        f.P2 += d.Length() > 2.6f ? d.SafeNormalize(Vector2.Zero) * 2.6f : d;
        Manter(ref f.Ref, f, f.P3, f.P2, 10f, new Color(255, 250, 200), 0.6f);
        Area(f, f.P2, 26f);
        if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PFaisca, f.P2, Main.rand.NextVector2Circular(3f, 3f), arcoiris[Main.rand.Next(arcoiris.Length)], 10f, 14);
        f.B += d.Length() < 30f ? 1f : 0.25f;
        Luz(f.P2, new Color(255, 240, 180), 14f + f.B, 0.5f);
        if (f.B < 34f) return;
        // esquentou: estoura e o chão embaixo pega fogo
        f.B = 0f;
        Golpe(f, f.P2, 90f, 3);
        Vfx.Estouro(f.P2, new Color(255, 240, 180), 60f, 14);
        Som(f, 3, 0.6f, 0.2f, f.P2);
        Tremor(f, 2f);
        Vector2 chao = NoChao(f.P2);
        if (chao.Y - f.P2.Y > 4f && chao.Y - f.P2.Y < 200f)
            for (int i = -1; i <= 1; i++) Fogo(f, chao + new Vector2(i * 28f, -10f), Vfx.Fogo, 90, 1.1f);
    }

    static Vector2 Prisma(Fan f, int i) => f.Alvo + (f.A + i * MathHelper.PiOver2).ToRotationVector2() * 190f;

    static void SerpenteRefracao(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 128; f.P1 = f.Pos; f.A = Main.rand.NextFloat(MathHelper.TwoPi); }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t == 16)
            for (int i = 0; i < 4; i++)
            {
                Bala p = Tiro(f, Prisma(f, i), Vector2.Zero, 281, 1.6f, 0f, 96);
                p.Parada = true; p.Rot = i * 0.7f;
                Vfx.Estouro(Prisma(f, i), Color.White, 24f, 6, false);
            }
        // ondula no lugar e a cabeça vira para o prisma da vez
        MoverSerpente(f, f.P1 + new Vector2(0f, MathF.Sin(t * 0.1f) * 20f));
        ApontarSerpente(f, Prisma(f, Math.Clamp((t - 30) / 12, 0, 3)));
        for (int i = 0; i < 4; i++)
        {
            if (t != 30 + i * 12) continue;
            Vector2 boca = BocaSerpente(f), p = Prisma(f, i);
            Color c = arcoiris[i * 2 % arcoiris.Length];
            Feixe(f, boca, p, 12f, Color.White, 10, 0.8f);
            Feixe(f, p, p + (f.Alvo - p).SafeNormalize(Vector2.UnitX) * 620f, 18f, c, 14, 1.3f);
            Vfx.Estouro(p, c, 30f, 8);
            Som(f, 2, 0.5f, 0.1f * i);
        }
        if (t == 84)
        {
            Som(f, 3, 0.8f);
            Tremor(f, 3f);
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = Prisma(f, i);
                Vector2 sai = (f.Alvo - p).SafeNormalize(Vector2.UnitX);
                for (int j = -1; j <= 1; j++) Feixe(f, p, p + sai.RotatedBy(j * 0.18f) * 600f, 14f, arcoiris[(i + j + 3) % arcoiris.Length], 16, 1f);
            }
        }
    }

    static void SerpenteEnrolar(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 110; f.Duracao = 130; f.P1 = f.Pos; f.A = (f.Pos - f.Alvo).ToRotation(); f.N = Main.rand.NextBool() ? 1 : -1; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        float raio = MathHelper.Lerp(260f, 150f, Suave(t / 60f));
        Vector2 p = f.Alvo + (f.A + f.N * t * 0.075f).ToRotationVector2() * raio;
        MoverSerpente(f, t < 14 ? Vector2.Lerp(f.P1, p, t / 14f) : p);
        Area(f, f.Pos, f.Hc * 0.3f);
        if (f.Pts != null) foreach (Vector2 g in f.Pts) Area(f, g, f.Hc * 0.22f);
        if (t < 30 || t >= 100 || (t - 30) % 14 != 0) return;
        Som(f, 2, 0.4f, 0.1f);
        if (f.Pts != null)
            for (int i = 0; i < f.Pts.Length; i += 2)
                Tiro(f, f.Pts[i], (f.Alvo - f.Pts[i]).SafeNormalize(Vector2.UnitY) * 8f, 277 + i % 3, 1.2f, 12f, 50);
        Tiro(f, f.Pos, (f.Alvo - f.Pos).SafeNormalize(Vector2.UnitY) * 9f, 284, 1.3f, 13f, 50);
    }

    static void SerpenteInvestida(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 100; f.Duracao = 124; f.P1 = f.Pos;
            f.P2 = f.Alvo + (f.Alvo - f.Pos).SafeNormalize(f.Mira) * 380f;
            ApontarSerpente(f, f.P2);
        }
        if (t == 10) { Ataca(f); Som(f, 1); Fio(f, f.Pos, f.P2, 0f, new Color(200, 240, 255), 18, 0.6f); }
        if (t < 28)
        {
            // treme no lugar mirando a linha
            Vector2 lado = (f.P2 - f.P1).SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
            MoverSerpente(f, f.P1 + lado * MathF.Sin(t * 0.6f) * 3f);
            ApontarSerpente(f, f.P2);
            return;
        }
        if (t >= 52) return;
        if (t == 28) { Som(f, 2, 0.7f); Tremor(f, 2f); }
        Vector2 antes = f.Pos;
        MoverSerpente(f, Vector2.Lerp(f.P1, f.P2, Suave((t - 28) / 24f)));
        Linha(f, antes, f.Pos, f.Hc * 0.35f);
        if (f.Pts == null || t % 3 != 0) return;
        for (int i = 1; i < f.Pts.Length; i += 2)
            for (int s = -1; s <= 1; s += 2)
                Tiro(f, f.Pts[i], f.Perp * s * 8f + f.Mira * 2f, 320 + (i + t) % 8, 1.2f, 12f, 40);
    }

    static void SerpenteCacos(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 124; f.P3 = f.Pos; f.N = f.Lado; }
        if (t == 10) { Ataca(f, true); Som(f, 1); }
        int k = t < 50 ? 0 : 1;
        int s = k == 0 ? f.N : -f.N;
        Vector2 de = f.Alvo + new Vector2(-s * 380f, -170f), para = f.Alvo + new Vector2(s * 380f, -170f);
        int t0 = k == 0 ? 16 : 54;
        if (t < 16) { MoverSerpente(f, Vector2.Lerp(f.P3, de, Suave(t / 16f))); return; }
        if (t < t0 || t >= t0 + 32) { MoverSerpente(f, f.Pos + new Vector2(s * 0.8f, 0f)); return; }
        float p = (t - t0) / 32f;
        Vector2 antes = f.Pos;
        MoverSerpente(f, Vector2.Lerp(de, para, p) + new Vector2(0f, MathF.Sin(p * MathHelper.TwoPi) * 30f));
        Linha(f, antes, f.Pos, f.Hc * 0.3f);
        if (t % 5 != 0 || f.Pts == null) return;
        Som(f, 2, 0.3f, 0.2f);
        for (int i = 0; i < f.Pts.Length; i += 3)
            for (int j = -1; j <= 1; j += 2)
                Tiro(f, f.Pts[i], new Vector2(0f, j * 9f), 277 + (i + t) % 3, 1.2f, 12f, 50);
    }
}
