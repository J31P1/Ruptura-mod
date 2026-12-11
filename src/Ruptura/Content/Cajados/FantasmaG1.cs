using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.ID;

namespace Ruptura.Content.Cajados;

// 0.8.0k: golpes novos da Ferromandíbula, do Coro de Quartzo, da Mãe das Marés, do Cavaleiro do Limiar e do Sineiro Afogado
public static partial class FantasmaChefe
{
    static void NovosG1(List<DefG> l)
    {
        Novo(l, "ferro.investida", 0, "Investida Dupla", "Double Charge", "investe rente ao chão duas vezes, ida e volta, soltando faíscas",
            "charges along the ground twice, there and back, throwing sparks", 8, 2.5f, FerroInvestida).Emp(10f, 3f);
        Novo(l, "ferro.parafusos", 0, "Cuspe de Parafusos", "Bolt Spit", "três leques de parafusos enferrujados que quicam no chão",
            "three fans of rusty bolts that bounce on the ground", 8, 5f, FerroParafusos).B(BuffID.Bleeding, 240);
        Novo(l, "coro.coral", 2, "Coral", "Choir", "a cabeça do meio varre um feixe de cristal e as dos lados cantam notas no compasso",
            "the middle head sweeps a crystal beam while the side heads sing notes on the beat", 8, 5f, CoroCoral);
        Novo(l, "coro.redemoinho", 2, "Redemoinho de Cristal", "Crystal Whirl", "dois cristais caem e abrem tornados de cristal que puxam",
            "two crystals fall and open pulling crystal tornadoes", 10, 5f, CoroRedemoinho);
        Novo(l, "mae.tempo", 4, "Tempo Parado", "Stopped Time", "um anel de pérolas para em volta do alvo e fecha no centro quando o tempo volta",
            "a ring of pearls stops around the target and closes in when time resumes", 8, 4f, MaeTempo).B(BuffID.Slow, 120);
        Novo(l, "mae.aceleracao", 4, "Aceleração", "Acceleration", "metralha gotas no tempo rápido e cerca o alvo de gotas lentas no tempo lento",
            "machine-guns droplets in fast time, then surrounds the target with slow droplets", 6, 6f, MaeAceleracao).B(BuffID.Wet, 300);
        Novo(l, "cavaleiro.linha", 9, "Linha do Limiar", "Threshold Line", "finca a espada e risca uma parede de fogo; depois atravessa a linha num corte",
            "plants its sword and draws a wall of fire, then dashes across it with a slash", 10, 4f, CavaleiroLinha).B(BuffID.OnFire3, 240);
        Novo(l, "cavaleiro.chaves", 9, "Chaves em Chamas", "Burning Keys", "seis chaves acesas orbitam o cavaleiro e saem uma de cada vez",
            "six burning keys orbit the knight and fly out one at a time", 8, 4f, CavaleiroChaves).B(BuffID.OnFire, 240);
        Novo(l, "cavaleiro.desarme", 9, "Desarme", "Disarm", "dois ganchos de lâminas sobem por baixo; as do segundo param no ar e voltam",
            "two hooks of blades rise from below; the second ones stop in the air and come back", 8, 4f, CavaleiroDesarme).B(BuffID.Ichor, 240);
        Novo(l, "sineiro.jorro", 6, "Jorro do Sino", "Bell Spout", "o sino vira mangueira: o jato varre em arco e onde a água cai sobe um repuxo",
            "the bell becomes a hose: the jet sweeps in an arc and a spout rises where the water lands", 8, 5f, SineiroJorro).B(BuffID.Wet, 300);
        Novo(l, "sineiro.sinonochao", 6, "Sino no Chão", "Bell Slam", "gira o sino e bate no chão: gêiseres correm para os dois lados e o sino solta anéis de som",
            "spins its bell and slams it down: geysers run both ways and the bell releases sound rings", 10, 4f, SineiroSinoNoChao).Sobe(9f);
        Novo(l, "sineiro.badalofinal", 6, "Badalo Final", "Final Toll", "três anéis de som com brechas trocadas e uma chuva que cai para cima",
            "three sound rings with shifting gaps and a rain that falls upward", 8, 5f, SineiroBadaloFinal).B(BuffID.Confused, 90);
    }

    // ---------------------------------------------------------------- Ferromandíbula
    // investe rente ao chão até passar do alvo, freia, vira e investe de volta (a fase 2 da luta investe duas vezes)
    static void FerroInvestida(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 92; f.Duracao = 108; f.N = f.Alvo.X >= f.Pe.X ? 1 : -1; f.Lado = f.N; f.A = f.Alvo.X + f.N * 140f; f.B = 0f; }
        if (t == 10) { Ataca(f); Som(f, 1); }
        if (t < 20)
        {
            if (t % 3 == 0) Vfx.Soltar(Vfx.PFumaca, f.Pe + new Vector2(-f.N * f.Hc * 0.3f, -4f), new Vector2(-f.N * 2f, -1f), new Color(120, 90, 60) * 0.5f, 34f, 30, 1f);
            return;
        }
        if (t == 54) { f.N = -f.N; f.Lado = f.N; f.A = f.Pe.X + f.N * 320f; f.B = 0f; Ataca(f); Som(f, 2); }
        bool correndo = (t >= 20 && t < 50) || (t >= 60 && t < 88);
        if (!correndo || f.B > 0f) { f.Andando = false; return; }
        Vector2 antes = f.Pos;
        f.Andando = true;
        bool bateu = !Passo(f, f.N * 15f);
        Linha(f, antes, f.Pos, f.Hc * 0.42f);
        if (t % 2 == 0) Faiscas(f.Pe + new Vector2(-f.N * f.Hc * 0.2f, -4f), Vfx.Brasa, 2, 4f);
        if (bateu || (f.N > 0 ? f.Pe.X >= f.A : f.Pe.X <= f.A))
        {
            f.B = 1f;
            f.Andando = false;
            Tremor(f, 3f);
            Vector2 frente = f.Pos + new Vector2(f.N * f.Hc * 0.4f, 0f);
            Vfx.Estouro(frente, Vfx.Brasa, 36f, 8);
            Golpe(f, frente, f.Hc * 0.5f, 3);
        }
    }

    // três leques de parafusos (cinco, depois sete, depois cinco) que quicam no chão
    static void FerroParafusos(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 72; f.Duracao = 120; }
        int k = t == 18 ? 0 : t == 32 ? 1 : t == 46 ? 2 : -1;
        if (k >= 0)
        {
            Ataca(f);
            Som(f, 2, 0.5f, 0.1f * k);
            Vector2 boca = Boca(f);
            Vector2 dir = Rel(f, boca, f.Alvo, 1f).ToRotationVector2();
            int n = k == 1 ? 7 : 5;
            for (int i = 0; i < n; i++)
            {
                float a = dir.ToRotation() + (i / (float)(n - 1) - 0.5f) * 0.8f;
                Bala b = Tiro(f, boca, a.ToRotationVector2() * Main.rand.NextFloat(10f, 13f), i % 8, 1.25f, 14f, 90);
                b.Grav = 0.25f; b.Quica = true; b.Giro = 0.3f;
            }
            Vfx.Estouro(boca, new Color(200, 140, 90), 24f, 6);
        }
        foreach (Bala b in f.Balas) if (b.Batidas >= 3) b.Vida = Math.Min(b.Vida, 6);
    }

    // ---------------------------------------------------------------- Coro de Quartzo
    // o feixe da cabeça do meio desce do alto até o alvo e passa um pouco dele; as cabeças dos lados cantam leques de notas
    static void CoroCoral(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 88; f.Duracao = 104; }
        if (t == 14) { Ataca(f, true); Som(f, 2, 0.6f); }
        Vector2 boca = f.Pos + new Vector2(0f, f.Hc * 0.1f);
        if (t >= 14 && t < 26) Vfx.Carga(boca, f.D.Cor, 60f, 2);
        if (t < 26 || t >= 70) return;
        float p = (t - 26) / 44f;
        float a0 = (f.Alvo - boca).ToRotation();
        float ang = a0 - f.Lado * (0.9f - 1.3f * Suave(p));
        Vector2 fim = boca + ang.ToRotationVector2() * 620f;
        Manter(ref f.Ref, f, boca, fim, 20f, f.D.Cor, 1.2f);
        if (t % 3 == 0) Vfx.Soltar(Vfx.PEstrela, Vector2.Lerp(boca, fim, Main.rand.NextFloat()), Main.rand.NextVector2Circular(2f, 2f), Color.White, 10f, 16);
        if (t % 10 == 6)
        {
            int lado = (t / 10) % 2 == 0 ? -1 : 1;
            Vector2 cab = f.Pos + new Vector2(lado * f.Hc * 0.4f, -f.Hc * 0.15f);
            Leque(f, cab, (f.Alvo - cab).SafeNormalize(Vector2.UnitX), 4, 0.7f, 8f, 24 + t % 8, 1.2f, 14f, 60);
            Som(f, 1, 0.4f, 0.2f + lado * 0.1f);
        }
    }

    // dois cristais saem em arco para os lados do alvo; onde batem, sobe um tornado de cristal que puxa e corta
    static void CoroRedemoinho(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 64; f.Duracao = 140; f.Fs = new float[] { -1f, -1f }; f.Pts = new Vector2[2]; }
        if (t == 16 || t == 26)
        {
            int k = t == 16 ? 0 : 1;
            Ataca(f); Som(f, 1, 0.5f, 0.3f * k);
            Vector2 para = NoChao(f.Alvo + new Vector2((k == 0 ? -1 : 1) * 110f, 0f));
            Bala b = Tiro(f, f.Pos, Arco(f.Pos, para, 30f, 0.35f), 32 + k * 3, 1.6f, 16f, 80, 1);
            b.Grav = 0.35f; b.N2 = k;
        }
        foreach (Bala b in f.Balas)
            if (b.Tipo == 1 && b.Viva && b.Q > 6 && (Solido(b.Pos) || b.Vida <= 1))
            {
                int k = b.N2;
                f.Pts[k] = new Vector2(b.Pos.X, Chao(b.Pos));
                f.Fs[k] = t;
                b.Viva = false;
                Vfx.Estouro(f.Pts[k], f.D.Cor, 40f, 10);
                Som(f, 3, 0.45f);
            }
        for (int k = 0; k < 2; k++)
        {
            if (f.Fs == null || f.Fs[k] < 0f) continue;
            float dt = t - f.Fs[k];
            if (dt >= 64f) continue;
            float h = 240f * Math.Min(1f, dt / 10f) * Math.Min(1f, (64f - dt) / 10f);
            Vector2 pe = f.Pts[k];
            Linha(f, pe, pe - new Vector2(0f, h), 34f);
            Puxar(f, pe - new Vector2(0f, h * 0.5f), 260f, 5f);
            for (int i = 0; i < 2; i++)
            {
                float y = Main.rand.NextFloat(h), r = 18f + y * 0.25f, a = t * 0.4f + i * MathHelper.Pi;
                Vfx.Soltar(Vfx.PEstrela, pe + new Vector2(MathF.Cos(a) * r, -y), new Vector2(-MathF.Sin(a) * 3f, -1f), Main.rand.NextBool() ? f.D.Cor : Color.White, 10f, 14);
            }
            if (t % 3 == 0) Vfx.Soltar(Vfx.PFumaca, pe - new Vector2(0f, Main.rand.NextFloat(h)), new Vector2(0f, -2f), f.D.Cor * 0.3f, 50f, 24, 1f);
            if ((int)dt % 12 == 6) Tiro(f, pe - new Vector2(0f, Main.rand.NextFloat(h)), new Vector2(Main.rand.NextBool() ? 6f : -6f, -1f), 32 + (int)dt % 8, 1.1f, 12f, 30);
        }
    }

    // ---------------------------------------------------------------- Mãe das Marés Paradas
    // doze pérolas param em anel em volta do alvo, uma por vez; o relógio bate e todas fecham no centro
    static void MaeTempo(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 84; f.Duracao = 104; f.P1 = f.Alvo; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t >= 14 && t < 38 && (t - 14) % 2 == 0)
        {
            int k = (t - 14) / 2;
            Vector2 p = f.P1 + (k * MathHelper.TwoPi / 12f).ToRotationVector2() * 230f;
            Bala b = Tiro(f, f.Pos, (p - f.Pos) / 10f, 48 + k % 8, 1.3f, 16f, 90, 1);
            b.Ini = p;
        }
        foreach (Bala b in f.Balas)
            if (b.Tipo == 1 && !b.Parada && b.Q >= 10 && t < 52) { b.Pos = b.Ini; b.Vel = Vector2.Zero; b.Parada = true; }
        if (t == 40) Aviso(f, f.P1, 230f, Vfx.Gelo, 14);
        if (t == 52)
        {
            Som(f, 2, 0.55f, -0.3f);
            Vfx.Choque(f.P1, Vfx.Gelo, 240f, 18);
            foreach (Bala b in f.Balas) if (b.Tipo == 1) { b.Parada = false; b.Vel = (f.P1 - b.Pos) / 12f; b.Vida = 13; }
        }
        if (t == 65)
        {
            Golpe(f, f.P1, 110f, 4);
            Vfx.Estouro(f.P1, Vfx.Gelo, 60f, 16);
            Tremor(f, 3f);
            Som(f, 3);
        }
    }

    // tempo rápido: metralha gotas no alvo; tempo lento: um anel de gotas vem devagar de todos os lados
    static void MaeAceleracao(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 94; f.Duracao = 130; }
        if (t == 12) { Ataca(f, true); Som(f, 1, 0.5f, 0.4f); Vfx.Choque(f.Pos, Color.White, 120f, 12); }
        if (t >= 14 && t < 46 && t % 2 == 0)
        {
            Vector2 de = f.Pos + f.Mira * 24f;
            Vector2 dir = (f.Alvo - de).SafeNormalize(f.Mira).RotatedBy(Main.rand.NextFloat(-0.12f, 0.12f));
            Tiro(f, de, dir * 19f, 48 + Main.rand.Next(8), 1.1f, 12f, 50);
        }
        if (t == 52) { Som(f, 2, 0.5f, -0.5f); Vfx.Choque(f.Alvo, Vfx.Gelo, 280f, 30); }
        if (t >= 52 && t < 76 && t % 4 == 0)
        {
            int k = (t - 52) / 4;
            for (int i = 0; i < 4; i++)
            {
                float a = k * 0.4f + i * MathHelper.PiOver2;
                Vector2 de = f.Alvo + a.ToRotationVector2() * 300f;
                Tiro(f, de, (f.Alvo - de).SafeNormalize(Vector2.UnitY) * 3.2f, 40 + (k + i) % 8, 1.2f, 14f, 96);
            }
        }
    }

    // ---------------------------------------------------------------- Cavaleiro do Limiar
    // finca a espada: uma parede de fogo sobe perto do alvo; depois ele atravessa a linha num corte
    static void CavaleiroLinha(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 92; f.Duracao = 108; f.A = MathHelper.Lerp(f.Pe.X, f.Alvo.X, 0.75f); f.B = Chao(new Vector2(f.A, f.Alvo.Y)); f.N = f.Lado; }
        if (t == 14) { Ataca(f); Som(f, 1); }
        if (t == 22)
        {
            Tremor(f, 3f);
            Vfx.Estouro(new Vector2(f.A, f.B), Vfx.Fogo, 40f, 10);
            Som(f, 2);
        }
        if (t >= 22 && t < 70)
        {
            float h = 300f * Math.Min(1f, (t - 22) / 6f) * Math.Min(1f, (70 - t) / 6f);
            Linha(f, new Vector2(f.A, f.B), new Vector2(f.A, f.B - h), 22f);
            for (int i = 0; i < 2; i++) Vfx.Labareda(new Vector2(f.A + Main.rand.NextFloat(-10f, 10f), f.B - Main.rand.NextFloat(h)), new Vector2(0f, -2f), Vfx.Fogo, 26f);
            if (t % 2 == 0) Luz(new Vector2(f.A, f.B - h * 0.5f), Vfx.Fogo, 40f, 0.3f);
        }
        if (t == 66) { Ataca(f); Som(f, 3); }
        if (t >= 66 && t < 80)
        {
            Vector2 antes = f.Pos;
            Passo(f, f.N * 24f);
            Linha(f, antes, f.Pos, f.Hc * 0.5f);
            Vfx.Labareda(f.Pos, new Vector2(-f.N * 3f, 0f), Vfx.Fogo, 30f);
            if (t == 72) { Golpe(f, f.Pos + new Vector2(f.N * f.Hc * 0.5f, 0f), f.Hc * 0.8f, 3); Vfx.Choque(f.Pos, Vfx.Fogo, 140f, 14); }
        }
    }

    // seis chaves acesas giram em volta dele e saem uma por vez, perseguindo de leve
    static void CavaleiroChaves(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 86; f.Duracao = 130; }
        if (t == 12) { Ataca(f); Som(f, 1); }
        if (t == 14)
            for (int k = 0; k < 6; k++)
            {
                Bala b = Tiro(f, f.Pos, Vector2.Zero, 136 + k % 8, 1.3f, 14f, 160, 1);
                b.Parada = true; b.N2 = k;
            }
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo != 1) continue;
            int k = b.N2;
            int sai = 34 + k * 6;
            if (t < sai)
            {
                float a = t * 0.12f + k * MathHelper.TwoPi / 6f;
                b.Pos = f.Pos + a.ToRotationVector2() * (f.Hc * 0.55f + 10f);
                b.Rot = (f.Alvo - b.Pos).ToRotation();
                if (Main.rand.NextBool(3)) Vfx.Labareda(b.Pos, Vector2.Zero, Vfx.Fogo, 14f);
            }
            else if (t == sai)
            {
                b.Parada = false;
                b.Vel = (f.Alvo - b.Pos).SafeNormalize(Vector2.UnitX) * 15f;
                b.K = 0.06f; b.Vida = 60;
                Som(f, 2, 0.35f, 0.1f * k);
            }
            else if (Main.rand.NextBool(2)) Vfx.Labareda(b.Pos, -b.Vel * 0.1f, Vfx.Fogo, 16f);
        }
    }

    // dois ganchos: lâminas sobem por baixo do alvo; as do segundo param no ar e voltam
    static void CavaleiroDesarme(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 84; f.Duracao = 120; f.P1 = NoChao(f.Alvo); }
        if (t == 14 || t == 36) { Ataca(f); Som(f, t == 14 ? 1 : 2); }
        if (t == 20 || t == 42)
        {
            bool segundo = t == 42;
            int lado = segundo ? -f.Lado : f.Lado;
            Vfx.Choque(f.P1, Color.White, 120f, 14);
            for (int i = 0; i < 6; i++)
            {
                Vector2 de = f.P1 + new Vector2(-lado * (120f - i * 30f), 30f);
                Vector2 v = new Vector2(lado * (5f + i * 0.6f), -13f - i * 0.8f);
                Bala b = Tiro(f, de, v, 128 + (i + (segundo ? 4 : 0)) % 8, 1.4f, 15f, segundo ? 90 : 40, segundo ? 2 : 1);
                b.Grav = segundo ? 0f : 0.4f;
            }
        }
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo != 2) continue;
            if (b.Q == 16) { b.Parada = true; b.Vel = Vector2.Zero; }
            if (b.Q == 34) { b.Parada = false; b.Vel = (f.P1 + new Vector2(0f, -30f) - b.Pos).SafeNormalize(Vector2.UnitY) * 16f; b.Vida = 30; Som(f, 3, 0.25f); }
        }
    }

    // ---------------------------------------------------------------- Sineiro Afogado
    // o jato sai da boca do sino em arco e varre de perto para longe; cada gota que cai levanta um repuxo
    static void SineiroJorro(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 86; f.Duracao = 120; }
        if (t == 14) { Ataca(f, true); Som(f, 2); }
        Vector2 sino = f.Pos + new Vector2(f.Lado * f.Hc * 0.1f, -f.Hc * 0.42f);
        if (t >= 18 && t < 66)
        {
            float p = (t - 18) / 48f;
            float dist = MathHelper.Lerp(-140f, 220f, p);
            Vector2 para = NoChao(f.Alvo + new Vector2(f.Lado * dist, 0f));
            if (t % 2 == 0)
            {
                Bala b = Tiro(f, sino, Arco(sino, para, 26f, 0.4f) + Main.rand.NextVector2Circular(0.6f, 0.6f), 357, 1.2f, 12f, 60, 1);
                b.Grav = 0.4f;
            }
            Vfx.Soltar(Vfx.PFumaca, sino, new Vector2(f.Lado * 3f, -3f), Vfx.Agua * 0.35f, 26f, 20, 1f);
        }
        foreach (Bala b in f.Balas.ToArray())
            if (b.Tipo == 1 && b.Viva && b.Q > 8 && Solido(b.Pos))
            {
                b.Viva = false;
                Coluna(f, b.Pos.X, b.Pos.Y, 110f, 18f, Vfx.Agua, 14, 0.8f);
                Vfx.Soltar(Vfx.PFumaca, b.Pos, new Vector2(0f, -3f), Vfx.Agua * 0.5f, 30f, 20, 1f);
            }
    }

    // gira o sino por cima da cabeça e bate no chão à frente: gêiseres correm para os dois lados, cristas rente ao chão, e o
    // sino que ficou soando solta dois anéis de som
    static void SineiroSinoNoChao(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 120; f.P1 = NoChao(f.Pe + new Vector2(f.Lado * Math.Min(220f, Math.Abs(f.Alvo.X - f.Pe.X)), -10f)); }
        if (t == 10) { Ataca(f, true); Som(f, 1); }
        if (t >= 10 && t < 32)
        {
            float a = t * 0.5f;
            Vector2 sino = f.Pos + new Vector2(MathF.Cos(a) * f.Hc * 0.5f, -f.Hc * 0.6f + MathF.Sin(a) * 10f);
            Luz(sino, Vfx.Agua, 30f, 0.5f);
            Area(f, sino, 26f);
            if (t % 2 == 0) Vfx.Soltar(Vfx.PFumaca, sino, Vector2.Zero, Vfx.Agua * 0.3f, 24f, 14, 0.5f);
        }
        if (t == 32)
        {
            Tremor(f, 6f);
            Som(f, 3);
            Golpe(f, f.P1, 120f, 4);
            Vfx.Estouro(f.P1, Vfx.Agua, 60f, 14);
            Onda(f, f.P1, 200f, Vfx.Agua, 14);
            for (int s = -1; s <= 1; s += 2)
            {
                Bala c = Tiro(f, f.P1 + new Vector2(0f, -16f), new Vector2(s * 9f, 0f), 356, 1.6f, 22f, 44, 1);
                c.N2 = s;
            }
        }
        if (t > 32 && t <= 62 && (t - 32) % 6 == 0)
        {
            int k = (t - 32) / 6;
            for (int s = -1; s <= 1; s += 2) Coluna(f, f.P1.X + s * k * 70f, f.P1.Y, 150f + k * 12f, 22f, Vfx.Agua, 16);
        }
        foreach (Bala b in f.Balas)
            if (b.Tipo == 1) { b.Pos.Y = Chao(b.Pos) - 16f; if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PFumaca, b.Pos, new Vector2(-b.N2 * 2f, -1.5f), Vfx.Agua * 0.4f, 28f, 20, 1f); }
        if (t == 56 || t == 74)
        {
            Som(f, 2, 0.5f, t == 56 ? 0f : 0.3f);
            AnelTiros(f, f.P1 + new Vector2(0f, -20f), 12, 7f, 113 + t % 7, 1.3f, 14f, 50, t * 0.1f);
        }
    }

    // três anéis de som saem dele, cada um com uma brecha num lugar diferente; em volta do alvo a chuva cai para cima
    static void SineiroBadaloFinal(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 90; f.Duracao = 130; f.A = Main.rand.NextFloat(MathHelper.TwoPi); }
        if (t == 14) { Ataca(f); Som(f, 1); }
        int k = t == 18 ? 0 : t == 32 ? 1 : t == 46 ? 2 : -1;
        if (k >= 0)
        {
            Som(f, 2, 0.55f, 0.15f * k);
            Vfx.Choque(f.Pos, Vfx.Agua, 160f, 18);
            float brecha = f.A + k * 2.1f;
            for (int i = 0; i < 18; i++)
            {
                float a = i * MathHelper.TwoPi / 18f;
                if (Math.Abs(MathHelper.WrapAngle(a - brecha)) < 0.5f) continue;
                Tiro(f, f.Pos, a.ToRotationVector2() * 7.5f, 113 + i % 7, 1.25f, 14f, 60);
            }
        }
        if (t >= 22 && t < 70 && t % 3 == 0)
            for (int i = 0; i < 2; i++)
            {
                Vector2 de = f.Alvo + new Vector2(Main.rand.NextFloat(-180f, 180f), 260f);
                Bala b = Tiro(f, de, new Vector2(0f, -Main.rand.NextFloat(9f, 12f)), 152 + Main.rand.Next(8), 1.1f, 11f, 50);
                b.Rot = -MathHelper.PiOver2;
            }
    }
}
