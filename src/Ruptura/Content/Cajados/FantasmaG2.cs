using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.ID;

namespace Ruptura.Content.Cajados;

// 0.8.0k: golpes novos da Lanterneira (os grimórios dela e os da Masmorra e do Sonho)
public static partial class FantasmaChefe
{
    static readonly Color LuzLanterna = new(255, 190, 90);

    static void NovosG2(List<DefG> l)
    {
        Novo(l, "lanterneira.espada", 5, "Espada de Luz", "Sword of Light", "ergue os braços e uma espada de luz enorme cai em cima do alvo",
            "raises her arms and a huge sword of light falls on the target", 12, 2f, LanternEspada).B(BuffID.OnFire3, 180);
        Novo(l, "lanterneira.poder", 5, "Poder das Lanternas", "Power of the Lanterns", "dois estalos de metal e a luz das lanternas explode em volta dela",
            "two metal clanks and the light of the lanterns bursts around her", 10, 3f, LanternPoder).Emp(9f, 3f);
        Novo(l, "lanterneira.garras", 5, "Garras em Chamas", "Burning Claws", "quatro botes rasteiros que rasgam o chão em chamas",
            "four low pounces that tear the ground into flames", 8, 4f, LanternGarras).B(BuffID.OnFire, 240);
        Novo(l, "lanterneira.derreter", 5, "Derreter", "Melt", "derrete numa poça, escorre até o alvo e se ergue numa erupção de cera",
            "melts into a puddle, flows to the target and rises in an eruption of wax", 10, 3f, LanternDerreter).B(BuffID.OnFire, 300);
        Novo(l, "lanterneira.esfera", 5, "Esfera de Luz", "Sphere of Light", "bate uma esfera de luz no chão e uma onda rasteira corre até o alvo",
            "slams a sphere of light into the ground and a low wave runs to the target", 10, 3f, LanternEsfera).Sobe(8f);
        Novo(l, "lanterneira.contra", 5, "Contra-Ataque", "Counterstrike", "dardos prismáticos em leque e um corte largo para os dois lados",
            "fans of prismatic darts and a wide slash to both sides", 8, 5f, LanternContra);
        Novo(l, "lanterneira.varridas", 5, "Varridas", "Sweeps", "quatro varridas de braço avançando; a última deixa o inimigo sem defesa",
            "four advancing arm sweeps; the last leaves the enemy defenseless", 8, 4f, LanternVarridas).B(BuffID.Ichor, 240);
        Novo(l, "lanterneira.botes", 5, "Botes de Garra", "Claw Lunges", "três botes de garra que deixam o inimigo confuso",
            "three claw lunges that leave the enemy confused", 8, 3f, LanternBotes).B(BuffID.Confused, 120);
        Novo(l, "lanterneira.sumir", 5, "Passo de Fumaça", "Smoke Step", "some na fumaça e reaparece duas vezes junto do alvo com um anel de luz",
            "vanishes in smoke and twice reappears beside the target with a ring of light", 10, 3f, LanternSumir);
    }

    // ergue os braços; a espada de luz desce do céu no alvo e estoura, soltando lascas de luz para cima
    static void LanternEspada(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 76; f.Duracao = 110; f.P1 = NoChao(f.Alvo); }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t >= 14 && t < 34)
        {
            if (t == 14) Aviso(f, f.P1 + new Vector2(0f, -10f), 110f, LuzLanterna, 22);
            Vfx.Carga(f.Pos + new Vector2(0f, -f.Hc * 0.5f), LuzLanterna, 60f, 1);
            if (t % 3 == 0) Vfx.Soltar(Vfx.PEstrela, f.P1 + new Vector2(Main.rand.NextFloat(-20f, 20f), -Main.rand.NextFloat(40f, 500f)), new Vector2(0f, 3f), LuzLanterna, 10f, 14);
        }
        if (t == 34)
        {
            Bala b = Tiro(f, f.P1 + new Vector2(0f, -620f), new Vector2(0f, 34f), 130, 4.2f, 46f, 30, 1);
            b.Cor = new Color(255, 240, 200);
            Som(f, 2);
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 1) continue;
            Luz(b.Pos, LuzLanterna, 60f, 0.5f);
            Linha(f, b.Pos - new Vector2(0f, 120f), b.Pos, 40f);
            if (b.Pos.Y < f.P1.Y - 30f) continue;
            b.Viva = false;
            Tremor(f, 7f);
            Golpe(f, f.P1 - new Vector2(0f, 30f), 150f, 4);
            Onda(f, f.P1 - new Vector2(0f, 20f), 260f, LuzLanterna, 16);
            Vfx.Estouro(f.P1, LuzLanterna, 80f, 18);
            Som(f, 3);
            for (int i = 0; i < 9; i++)
            {
                float a = -MathHelper.PiOver2 + (i - 4) * 0.22f;
                Bala s = Tiro(f, f.P1 - new Vector2(0f, 20f), a.ToRotationVector2() * Main.rand.NextFloat(9f, 13f), 152 + i % 8, 1.2f, 12f, 50);
                s.Grav = 0.25f;
            }
        }
    }

    // dois estalos (as lanternas do peito juntam luz) e cinco explosões de luz se abrem em leque na direção do alvo
    static void LanternPoder(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 80; f.Duracao = 104; }
        if (t == 12 || t == 22) { Ataca(f); Som(f, 1, 0.5f, t == 12 ? 0f : 0.25f); Vfx.Choque(f.Pos, LuzLanterna, 70f, 10); }
        Vector2 peito = f.Pos + new Vector2(f.Lado * f.Hc * 0.08f, -f.Hc * 0.12f);
        if (t >= 12 && t < 36)
            for (int k = 0; k < 5; k++)
                if (Main.rand.NextBool(3)) Vfx.Carga(peito + new Vector2((k - 2) * 12f, 0f), LuzLanterna, 30f, 1);
        if (t == 36)
        {
            Som(f, 3, 0.6f);
            Tremor(f, 4f);
            Onda(f, peito, 240f, LuzLanterna, 14);
            float a0 = (f.Alvo - peito).ToRotation();
            for (int k = 0; k < 5; k++)
            {
                float a = a0 + (k - 2) * 0.45f;
                Vector2 c = peito + a.ToRotationVector2() * (150f + Math.Abs(k - 2) * -18f + Vector2.Distance(peito, f.Alvo) * 0.4f);
                Golpe(f, c, 96f, 4);
                Vfx.Estouro(c, LuzLanterna, 56f, 12);
                Vfx.Choque(c, Color.White, 90f, 14);
            }
        }
        if (t == 46)
            for (int k = 0; k < 5; k++)
            {
                Bala a = Tiro(f, peito, new Vector2((k - 2) * 2.5f, -5f), 97 + k, 1.2f, 16f, 80);
                a.K = 0.12f;
            }
    }

    // quatro botes baixos para a frente; cada pouso rasga o chão em chamas
    static void LanternGarras(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 120; f.N = f.Alvo.X >= f.Pe.X ? 1 : -1; f.Lado = f.N; }
        int i = t - 14;
        if (i < 0 || i >= 72) return;
        int k = i / 18, dt = i % 18;
        if (dt == 0)
        {
            Ataca(f); Som(f, 1 + k % 2, 0.5f, 0.1f * k);
            f.P1 = f.Pe;
            float alvoX = f.Alvo.X + f.N * 30f;
            f.P2 = new Vector2(f.Pe.X + f.N * Math.Clamp(Math.Abs(alvoX - f.Pe.X), 60f, 150f), f.Pe.Y);
            f.P2 = new Vector2(f.P2.X, ChaoY(f.P2.X, f.Pe.Y - 60f, f.Pe.Y));
        }
        if (dt < 10)
        {
            float p = (dt + 1) / 10f;
            Vector2 antes = f.Pos;
            f.PorPe(Vector2.Lerp(f.P1, f.P2, p) + new Vector2(0f, -MathF.Sin(p * MathHelper.Pi) * 50f));
            Linha(f, antes, f.Pos, f.Hc * 0.4f);
        }
        if (dt == 10)
        {
            Tremor(f, 2.5f);
            Golpe(f, f.Pos + new Vector2(f.N * f.Hc * 0.3f, f.Hc * 0.2f), f.Hc * 0.6f, 3);
            for (int j = 0; j < 4; j++) Fogo(f, new Vector2(f.P2.X + f.N * (j * 26f - 20f), f.P2.Y - 8f), Vfx.Fogo, 50 + j * 4, 1.1f);
            Vfx.Estouro(f.P2, Vfx.Fogo, 34f, 8);
        }
    }

    // derrete (o corpo some numa poça de cera), escorre rente ao chão até o alvo e se ergue numa erupção
    static void LanternDerreter(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 120; f.P1 = f.Pe; f.P2 = NoChao(f.Alvo); }
        if (t == 12) { Ataca(f); Som(f, 1); }
        if (t >= 14 && t < 56)
        {
            f.Alfa = t < 24 ? 1f - (t - 14) / 10f : t < 46 ? 0f : (t - 46) / 10f;
            if (t >= 24 && t < 48)
            {
                float p = (t - 23) / 24f;
                Vector2 antes = f.Pe;
                Vector2 pe = Vector2.Lerp(f.P1, f.P2, Suave(p));
                pe.Y = ChaoY(pe.X, pe.Y - 40f, pe.Y);
                f.PorPe(pe);
                Linha(f, antes + new Vector2(0f, -10f), pe + new Vector2(0f, -10f), 30f);
                if (t % 3 == 0) Fogo(f, pe + new Vector2(0f, -6f), Vfx.Fogo, 40, 0.8f);
            }
            Luz(f.Pe + new Vector2(0f, -6f), LuzLanterna, 50f, 0.4f);
            if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PFumaca, f.Pe, new Vector2(0f, -1f), new Color(60, 40, 30) * 0.4f, 36f, 26, 1f);
        }
        if (t == 48)
        {
            Tremor(f, 5f);
            Som(f, 3);
            Coluna(f, f.Pe.X, f.Pe.Y, 230f, 40f, LuzLanterna, 18, 1.4f);
            Golpe(f, f.Pos, f.Hc * 0.8f, 4);
            Vfx.Estouro(f.Pe, LuzLanterna, 60f, 14);
            for (int j = 0; j < 10; j++)
            {
                Bala b = Tiro(f, f.Pe + new Vector2(0f, -20f), new Vector2(Main.rand.NextFloat(-6f, 6f), -Main.rand.NextFloat(8f, 13f)), 185 + j % 7, 1.3f, 13f, 70);
                b.Grav = 0.35f;
            }
        }
    }

    // a esfera junta na mão, ela bate no chão e a onda de luz corre rente ao terreno até passar do alvo
    static void LanternEsfera(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 80; f.Duracao = 120; f.N = f.Alvo.X >= f.Pe.X ? 1 : -1; f.Lado = f.N; }
        Vector2 mao = f.Pos + new Vector2(f.N * f.Hc * 0.35f, -f.Hc * 0.1f);
        if (t == 12) { Ataca(f); Som(f, 1); }
        if (t >= 12 && t < 32)
        {
            float r = (t - 12) / 20f;
            Luz(mao, LuzLanterna, 20f + r * 40f, 0.7f);
            Vfx.Carga(mao, LuzLanterna, 50f, 1);
        }
        if (t == 32)
        {
            Vector2 chao = NoChao(mao);
            Tremor(f, 4f);
            Som(f, 2);
            Golpe(f, chao, 90f, 3);
            Vfx.Estouro(chao, LuzLanterna, 50f, 12);
            Bala o = Tiro(f, chao + new Vector2(0f, -22f), new Vector2(f.N * 11f, 0f), 97, 2.2f, 34f, 70, 1);
            o.Cor = Color.White;
        }
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo != 1) continue;
            float gy = ChaoY(b.Pos.X, b.Pos.Y - 30f, b.Pos.Y + 60f);
            b.Pos.Y = gy - 22f;
            Linha(f, new Vector2(b.Pos.X, gy), new Vector2(b.Pos.X, gy - 70f), 26f);
            Luz(b.Pos, LuzLanterna, 40f, 0.5f);
            if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PEstrela, new Vector2(b.Pos.X, gy - Main.rand.NextFloat(70f)), new Vector2(-f.N * 2f, -2f), LuzLanterna, 10f, 16);
            if (Solido(b.Pos + new Vector2(f.N * 16f, -10f))) { b.Vida = Math.Min(b.Vida, 2); Vfx.Estouro(b.Pos, LuzLanterna, 40f, 8); }
        }
    }

    // três leques de dardos prismáticos e um corte largo para os dois lados
    static void LanternContra(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 76; f.Duracao = 100; }
        if (t == 12) { Ataca(f); Som(f, 1); }
        if (t == 16 || t == 22 || t == 28)
        {
            Vector2 de = f.Pos + new Vector2(f.Lado * f.Hc * 0.2f, -f.Hc * 0.15f);
            Vector2 dir = (f.Alvo - de).SafeNormalize(new Vector2(f.Lado, 0f));
            for (int i = 0; i < 7; i++)
            {
                float a = dir.ToRotation() + (i - 3) * 0.13f + (t - 22) * 0.02f;
                Bala b = Tiro(f, de, a.ToRotationVector2() * 14f, 152 + i % 8, 1.1f, 10f, 46);
                b.Cor = Color.Lerp(Color.White, Main.hslToRgb((i / 7f + t * 0.01f) % 1f, 1f, 0.7f), 0.6f);
            }
            Som(f, 2, 0.3f, 0.2f);
        }
        if (t == 40)
        {
            Ataca(f); Som(f, 3);
            Vfx.Choque(f.Pos, Color.White, 220f, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 a = f.Pos + new Vector2(s * f.Hc * 0.2f, 0f), b = f.Pos + new Vector2(s * 300f, 0f);
                Feixe(f, a, b, 34f, LuzLanterna, 10, 1.6f);
                for (int i = 0; i < 6; i++) Vfx.Soltar(Vfx.PFaisca, Vector2.Lerp(a, b, i / 6f), new Vector2(s * 6f, Main.rand.NextFloat(-2f, 2f)), Color.White, 16f, 14);
            }
        }
    }

    // quatro varridas de braço, dando um passo a cada uma; a quarta é a maior
    static void LanternVarridas(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 112; f.N = f.Alvo.X >= f.Pe.X ? 1 : -1; f.Lado = f.N; }
        int i = t - 14;
        if (i < 0 || i >= 72) { f.Andando = false; return; }
        int k = i / 18, dt = i % 18;
        if (dt < 6) { f.Andando = true; Passo(f, f.N * 7f); } else f.Andando = false;
        if (dt == 6)
        {
            Ataca(f); Som(f, 1 + k % 2, 0.5f, 0.1f * k);
            float r = k == 3 ? 1.5f : 1f;
            Vector2 c = f.Pos + new Vector2(f.N * f.Hc * 0.45f * r, 0f);
            float baixo = k % 2 == 0 ? -1f : 1f;
            for (int j = 0; j <= 6; j++)
            {
                float a = (f.N > 0 ? 0f : MathHelper.Pi) + f.N * baixo * (-1.2f + j * 0.4f);
                Vector2 p = f.Pos + a.ToRotationVector2() * f.Hc * 0.75f * r;
                Area(f, p, 30f * r);
                Vfx.Soltar(Vfx.PFumacaEscura, p, a.ToRotationVector2() * 3f, new Color(40, 30, 50) * 0.6f, 40f * r, 26, 1f);
            }
            Golpe(f, c, f.Hc * 0.5f * r, 3);
            if (k == 3) { Tremor(f, 3f); Vfx.Estouro(c, new Color(120, 80, 160), 50f, 10); }
        }
    }

    // três botes curtos de garra na direção do alvo; o terceiro é maior
    static void LanternBotes(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 86; f.Duracao = 104; }
        int i = t - 14;
        if (i < 0 || i >= 60) return;
        int k = i / 20, dt = i % 20;
        if (dt == 0)
        {
            Ataca(f); Som(f, 1 + k, 0.5f, 0.1f * k);
            f.N = f.Alvo.X >= f.Pe.X ? 1 : -1; f.Lado = f.N;
        }
        if (dt >= 4 && dt < 12)
        {
            Vector2 antes = f.Pos;
            Passo(f, f.N * (k == 2 ? 18f : 13f));
            Linha(f, antes, f.Pos, f.Hc * 0.45f);
        }
        if (dt == 10)
        {
            Vector2 c = f.Pos + new Vector2(f.N * f.Hc * 0.45f, -f.Hc * 0.05f);
            float r = k == 2 ? 1.5f : 1f;
            Golpe(f, c, f.Hc * 0.45f * r, 3);
            for (int j = 0; j < 3; j++)
            {
                Vector2 o = new Vector2(0f, (j - 1) * 18f * r);
                Feixe(f, c + o - new Vector2(f.N * 50f * r, 40f * r), c + o + new Vector2(f.N * 50f * r, 40f * r), 8f, new Color(200, 160, 255), 8, 0.6f);
            }
            if (k == 2) Vfx.Estouro(c, new Color(200, 160, 255), 40f, 8);
        }
    }

    // some na fumaça, marca o chão perto do alvo e reaparece ali com um anel de luz; duas vezes
    static void LanternSumir(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 118; }
        for (int k = 0; k < 2; k++)
        {
            int t0 = 14 + k * 34;
            if (t == t0)
            {
                Som(f, 1, 0.5f, 0.1f * k);
                for (int i = 0; i < 12; i++)
                    Vfx.Soltar(Vfx.PFumacaEscura, f.Pos + Main.rand.NextVector2Circular(f.Hc * 0.3f, f.Hc * 0.4f), Main.rand.NextVector2Circular(2f, 2f), new Color(30, 25, 35) * 0.7f, 50f, 40, 1f);
                float lado = k == 0 ? -f.Lado : f.Lado;
                f.P1 = NoChao(f.Alvo + new Vector2(lado * 70f, 0f));
                Aviso(f, f.P1 + new Vector2(0f, -8f), 90f, LuzLanterna, 18);
            }
            if (t > t0 && t < t0 + 18) f.Alfa = 0f;
            if (t == t0 + 18)
            {
                f.PorPe(f.P1);
                f.Lado = f.Alvo.X >= f.Pos.X ? 1 : -1;
                Ataca(f);
                Som(f, 3, 0.55f);
                Onda(f, f.Pos, 210f, LuzLanterna, 14);
                Golpe(f, f.Pos, 110f, 4);
                Vfx.Estouro(f.Pos, LuzLanterna, 50f, 12);
                AnelTiros(f, f.Pos, 8, 7f, 97 + k, 1.2f, 14f, 50, k * 0.4f, 0, 0.05f);
            }
        }
    }
}
