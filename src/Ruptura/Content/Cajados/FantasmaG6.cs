using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.ID;

namespace Ruptura.Content.Cajados;

// 0.8.0k: golpes novos da Engrenagem Primeva e dos Fiandeiros. Os raios elétricos são desenhados no Fundo (o AI só
// guarda o ângulo e põe as linhas de acerto).
public static partial class FantasmaChefe
{
    static readonly Color CorFio = new(255, 235, 180);

    static void NovosG6(List<DefG> l)
    {
        Novo(l, "engrenagem.sobrecarga", 21, "Sobrecarga", "Overload", "tudo de uma vez: seis raios girando para um lado e para o outro, vapor, engrenagens em anel, e no fim a caldeira estoura",
            "everything at once: six beams spinning one way then the other, steam, a ring of gears, and finally the boiler bursts", 8, 6f, EngrenagemSobrecarga).B(BuffID.Electrified, 180)
            .Fu(f => RaiosEngrenagem(f, 6, 380f, 20, 92));
        Novo(l, "engrenagem.prensa", 21, "Prensa", "Press", "solta os freios e despenca em cima do alvo: onda de choque, engrenagens e fileiras de pistões correndo pelo chão",
            "releases its brakes and crashes down on the target: a shockwave, gears and rows of pistons racing along the ground", 10, 5f, EngrenagemPrensa).Sobe(10f);
        Novo(l, "engrenagem.arcos", 21, "Arcos Elétricos", "Electric Arcs", "quatro raios elétricos saem do corpo e giram devagar varrendo tudo em volta",
            "four electric beams leave its body and slowly turn, sweeping everything around", 8, 6f, EngrenagemArcos).B(BuffID.Electrified, 180)
            .Fu(f => RaiosEngrenagem(f, 4, 420f, 24, 100));
        Novo(l, "engrenagem.pistoes", 21, "Pistões", "Pistons", "pistões sobem um a um embaixo dos inimigos, cada um mirando onde o inimigo está naquela hora",
            "pistons rise one by one beneath enemies, each aimed where the enemy is at that moment", 10, 4f, EngrenagemPistoes).Sobe(14f);
        Novo(l, "engrenagem.piso", 21, "Piso Elétrico", "Electric Floor", "as placas do chão em volta do alvo acendem em padrões: pares, ímpares, uma onda que corre e todas de uma vez",
            "floor plates around the target light up in patterns: even, odd, a running wave, then all at once", 8, 5f, EngrenagemPiso).B(BuffID.Electrified, 120).Sobe(6f);
        Novo(l, "engrenagem.rajada", 21, "Rajada de Engrenagens", "Gear Volley", "cada dente dispara um leque de engrenagens e o corpo solta engrenagens que rolam pelo chão até o alvo",
            "each tooth fires a fan of gears, and the body drops gears that roll along the ground to the target", 8, 5f, EngrenagemRajada).B(BuffID.Bleeding, 180);

        Novo(l, "fiandeiros.furia", 24, "Fúria dos Irmãos", "Siblings' Fury", "os dois irmãos juntos: ele atravessa o alvo num corte rasteiro, ela salta e crava agulhas no pouso, e o fio entre os dois corta",
            "both siblings together: he cuts low through the target, she leaps and drives needles in on landing, and the thread between them cuts", 8, 4f, FiandeirosFuria)
            .B(BuffID.Slow, 180).Emp(8f, 3f);
        Novo(l, "fiandeiros.roda", 24, "Roda de Lâminas", "Blade Wheel", "gira no lugar: dois cortes fecham o círculo e as lâminas saem em espiral",
            "spins in place: two cuts close the circle and blades fly out in a spiral", 8, 5f, FiandeirosRoda).B(BuffID.Bleeding, 240);
        Novo(l, "fiandeiros.casulo", 24, "Casulo", "Cocoon", "agulhas param em volta do alvo e depois fecham todas de uma vez",
            "needles stop all around the target, then close in all at once", 8, 4f, FiandeirosCasulo).B(BuffID.Slow, 180);
        Novo(l, "fiandeiros.teia", 24, "Teia", "Web", "pula para trás e estica fios cruzando o alvo; cada fio avisa antes de cortar",
            "leaps back and stretches threads across the target; each thread flashes before it cuts", 10, 5f, FiandeirosTeia).B(BuffID.Slow, 240);
        Novo(l, "fiandeiros.investida", 24, "Investida Rasteira", "Low Charge", "atravessa o alvo duas vezes num corte largo e cada passada deixa um fio esticado no caminho",
            "charges through the target twice with a wide cut, each pass leaving a taut thread in its path", 8, 4f, FiandeirosInvestida).Emp(10f, 3f);
        Novo(l, "fiandeiros.agulhas", 24, "Agulhas com Fio", "Threaded Needles", "sobe alto e arremessa agulhas que seguem o alvo, mais duas pelos lados, e pousa com força",
            "leaps high, throws needles that follow the target plus two from the sides, then lands hard", 8, 5f, FiandeirosAgulhas).B(BuffID.Bleeding, 180);
        Novo(l, "fiandeiros.laminas", 24, "Leque de Lâminas", "Blade Fans", "leques de lâminas no alvo, alternando abertos e fechados",
            "fans of blades at the target, alternating wide and tight", 8, 5f, FiandeirosLaminas).B(BuffID.Bleeding, 180);
    }

    // ---------------------------------------------------------------- Engrenagem Primeva
    // desenho (Fundo): `n` raios elétricos do corpo, no ângulo f.A, entre os ticks ini e fim
    static void RaiosEngrenagem(Fan f, int n, float comp, int ini, int fim)
    {
        int t = f.T;
        if (t < ini || t >= fim) return;
        float k = Math.Clamp(Math.Min((t - ini) / 6f, (fim - t) / 6f), 0f, 1f);
        Vfx.Glow(f.Pos, Vfx.Raio, 70f, 0.4f * k);
        for (int i = 0; i < n; i++)
        {
            Vector2 b = f.Pos + (f.A + i * MathHelper.TwoPi / n).ToRotationVector2() * comp;
            Vfx.Relampago(f.Pos, b, Vfx.Raio, 6f, t / 2 + i * 13, 12, k);
            Vfx.Relampago(f.Pos, b, Color.White, 2f, t / 2 + i * 13, 12, k);
        }
    }

    static Vector2 Dente(Fan f, int i) => f.Pos + (f.A + i * MathHelper.PiOver2).ToRotationVector2() * f.Hc * 0.45f;

    // pistão que sobe do chão: a haste vai de Ini (no chão) até Pos (a cabeça), que sobe até a altura guardada em Batidas
    static void Pistao(Fan f, float x, float yRef, float alto)
    {
        float y = ChaoY(x, yRef - 60f, yRef);
        Bala p = Tiro(f, new Vector2(x, y), Vector2.Zero, -9, 7f, 24f, 18, 73);
        p.Ini = new Vector2(x, y + 6f); p.Cor = Vfx.Latao; p.Batidas = (int)alto;
        Bala h = Tiro(f, p.Pos, Vector2.Zero, 296, 1.7f, 0f, 18);
        h.Parada = true;
        p.Ligada = h;
        Poeira(new Vector2(x, y), new Color(120, 100, 80), 3, 20f);
    }

    static void SobePistoes(Fan f)
    {
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo != 73) continue;
            b.Pos.Y = Math.Max(b.Ini.Y - b.Batidas, b.Pos.Y - 28f);
            if (b.Ligada != null) { b.Ligada.Pos = b.Pos; b.Ligada.Rot += 0.3f; }
        }
    }

    static void EngrenagemSobrecarga(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 112; f.Duracao = 134; f.A = Main.rand.NextFloat(MathHelper.TwoPi); }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 12 && t < 20) Vfx.Carga(f.Pos, Vfx.Raio, 80f, 2);
        if (t >= 20 && t < 92)
        {
            f.A += t < 56 ? 0.035f : -0.045f;
            for (int i = 0; i < 6; i++) Linha(f, f.Pos, f.Pos + (f.A + i * MathHelper.Pi / 3f).ToRotationVector2() * 380f, 16f);
            if (t == 20 || t == 56) Som(f, 2, 0.6f, t == 56 ? 0.2f : 0f);
            if (t % 3 == 0)
            {
                float a = -f.A * 1.5f + t * 0.3f;
                Bala v = Tiro(f, f.Pos, a.ToRotationVector2() * 6f, 208 + t % 8, 1.6f, 18f, 60);
                v.Arrasto = 0.97f; v.Cresce = 0.2f; v.Cor = new Color(230, 230, 240);
            }
            if (t == 60) AnelTiros(f, f.Pos, 12, 8f, 288, 1.4f, 15f, 60);
            if (t % 8 == 0) Faiscas(f.Pos, Vfx.Raio, 4, 5f);
        }
        if (t == 96)
        {
            // a caldeira estoura
            Som(f, 3, 0.9f);
            Tremor(f, 7f);
            Golpe(f, f.Pos, 200f, 4);
            Vfx.Estouro(f.Pos, Vfx.Latao, 100f, 22);
            Vfx.Choque(f.Pos, Vfx.Raio, 260f, 26, 2);
            AnelTiros(f, f.Pos, 16, 10f, 292, 1.3f, 14f, 50, 0.2f);
        }
    }

    static void EngrenagemPrensa(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 108; f.Duracao = 128;
            f.P1 = f.Pos; f.P2 = f.Alvo + new Vector2(0f, -280f);
            f.P3 = NoChao(f.Alvo) - new Vector2(0f, f.Hc * 0.42f);
        }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        SobePistoes(f);
        Vector2 chao = f.P3 + new Vector2(0f, f.Hc * 0.42f);
        if (t < 26) f.Pos = Vector2.Lerp(f.P1, f.P2, Suave(t / 26f));
        else if (t < 30) f.Pos = f.P2 + Main.rand.NextVector2Circular(3f, 3f);   // solta os freios
        else if (t < 40)
        {
            Vector2 antes = f.Pos;
            float p = (t - 29) / 10f;
            f.Pos = Vector2.Lerp(f.P2, f.P3, p * p);
            Linha(f, antes, f.Pos, f.Hc * 0.4f);
        }
        if (t == 40)
        {
            Tremor(f, 9f);
            Som(f, 2, 0.9f, -0.3f);
            Golpe(f, f.Pos, f.Hc * 0.4f + 70f, 4);
            Onda(f, chao - new Vector2(0f, 10f), 300f, Vfx.Latao, 16);
            Vfx.Estouro(chao, Vfx.Latao, 80f, 20);
            Poeira(chao, new Color(120, 100, 80), 14, 120f);
            for (int i = 0; i < 9; i++)
            {
                float a = -MathHelper.Pi + (i + 0.5f) * MathHelper.Pi / 9f;
                Bala g = Tiro(f, f.Pos, a.ToRotationVector2() * 9f, 288 + i % 8, 1.3f, 14f, 60);
                g.Grav = 0.25f; g.Giro = 0.3f;
            }
        }
        if (t > 40 && t <= 64 && (t - 40) % 4 == 0)
        {
            int k = (t - 40) / 4;
            for (int s = -1; s <= 1; s += 2) Pistao(f, chao.X + s * (70f + k * 60f), chao.Y, 100f + k * 6f);
            if (k % 2 == 0) Som(f, 3, 0.35f, 0.1f * k);
        }
        if (t >= 76 && t < 100)
        {
            // o guincho recolhe a máquina
            f.Pos = Vector2.Lerp(f.P3, f.P2, Suave((t - 76) / 24f));
            Fio(f, f.Pos, f.Pos - new Vector2(0f, 600f), 0f, new Color(120, 110, 100), 2, 1.4f);
        }
    }

    static void EngrenagemArcos(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 108; f.Duracao = 128; f.A = (f.Alvo - f.Pos).ToRotation() - 0.8f; f.N = Main.rand.NextBool() ? 1 : -1; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 14 && t < 24) Vfx.Carga(f.Pos, Vfx.Raio, 70f, 2);
        if (t < 24 || t >= 100) return;
        f.A += f.N * 0.03f;
        for (int i = 0; i < 4; i++) Linha(f, f.Pos, f.Pos + (f.A + i * MathHelper.PiOver2).ToRotationVector2() * 420f, 16f);
        if (t % 6 == 0)
            for (int i = 0; i < 4; i++) Faiscas(f.Pos + (f.A + i * MathHelper.PiOver2).ToRotationVector2() * Main.rand.NextFloat(60f, 420f), Vfx.Raio, 2, 4f);
        if (t % 20 == 4) Som(f, 2, 0.4f, 0.2f);
    }

    static void EngrenagemPistoes(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 124; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        SobePistoes(f);
        if (t >= 18 && t < 78 && (t - 18) % 10 == 0)
        {
            NPC n = Perto(f.Alvo, 600f);
            Vector2 chao = NoChao((n.IsNull ? f.Alvo : n.Bottom) - new Vector2(0f, 10f));
            Bala a = Aviso(f, chao - new Vector2(0f, 6f), 36f, Vfx.Latao, 12);
            a.Ini = chao;
            a.Tipo = 74;   // vira pistão quando o aviso acaba
            Som(f, 2, 0.3f, 0.2f);
        }
        foreach (Bala b in f.Balas.ToArray())
            if (b.Tipo == 74 && b.Vida <= 1)
            {
                b.Viva = false;
                Pistao(f, b.Ini.X, b.Ini.Y, 150f);
                Som(f, 3, 0.4f, 0.1f, b.Ini);
                Tremor(f, 1.5f);
            }
    }

    static void PlacaPiso(Fan f, int i, bool fere)
    {
        float x = f.P1.X + (i - 4) * 64f;
        float y = ChaoY(x, f.P1.Y - 60f, f.P1.Y);
        if (!fere) { Aviso(f, new Vector2(x, y - 4f), 30f, Vfx.Raio, 12); return; }
        Feixe(f, new Vector2(x - 30f, y - 6f), new Vector2(x + 30f, y - 6f), 18f, Vfx.Raio, 8, 0.8f);
        Relampago(f, new Vector2(x, y), new Vector2(x + Main.rand.NextFloat(-14f, 14f), y - 100f), 12f, Vfx.Raio, 8);
        Faiscas(new Vector2(x, y - 6f), Vfx.Raio, 3, 4f);
    }

    static void EngrenagemPiso(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 112; f.Duracao = 130; f.P1 = NoChao(f.Alvo); }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        // pares, ímpares, uma onda que corre e todas de uma vez (cada placa avisa antes)
        if (t == 20 || t == 32) { for (int i = 0; i < 9; i += 2) PlacaPiso(f, i, t == 32); Som(f, t == 32 ? 3 : 2, 0.45f, 0.1f); }
        if (t == 42 || t == 54) { for (int i = 1; i < 9; i += 2) PlacaPiso(f, i, t == 54); Som(f, t == 54 ? 3 : 2, 0.45f, 0.2f); }
        if (t >= 62 && t < 89 && (t - 62) % 3 == 0)
        {
            int i = (t - 62) / 3;
            PlacaPiso(f, f.Lado > 0 ? i : 8 - i, false);
        }
        if (t >= 74 && t < 101 && (t - 74) % 3 == 0)
        {
            int i = (t - 74) / 3;
            PlacaPiso(f, f.Lado > 0 ? i : 8 - i, true);
            if (i % 3 == 0) Som(f, 3, 0.35f, 0.1f * i);
        }
        if (t == 98 || t == 110)
        {
            for (int i = 0; i < 9; i++) PlacaPiso(f, i, t == 110);
            Som(f, t == 110 ? 3 : 2, 0.6f, -0.1f);
            if (t == 110) Tremor(f, 3f);
        }
        // o núcleo crepita
        if (t >= 20 && t < 112 && t % 9 == 0) Relampago(f, f.Pos, f.Pos + Main.rand.NextVector2CircularEdge(1f, 1f) * 60f, 0f, Vfx.Raio, 4);
    }

    static void EngrenagemRajada(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 140; }
        f.A += 0.04f;
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t == 20 || t == 34 || t == 48)
        {
            Som(f, 2, 0.5f, 0.1f * (t - 20) / 14f);
            for (int i = 0; i < 4; i++)
            {
                Vector2 d = Dente(f, i);
                Leque(f, d, f.Alvo - d, 3, 0.35f, 10f, 288 + (i * 2 + t) % 16, 1.2f, 13f, 60);
            }
        }
        if (t == 62)
        {
            Som(f, 3, 0.5f, -0.1f);
            for (int i = 0; i < 4; i++)
            {
                Bala g = Tiro(f, f.Pos, new Vector2((i - 1.5f) * 3f, -3f), 296 + i, 1.8f, 20f, 120, 75);
                g.Grav = 0.4f; g.Giro = 0.25f;
            }
        }
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo != 75) continue;
            // encostou no chão: gruda e rola até o alvo
            float gy = ChaoY(b.Pos.X, b.Pos.Y - 20f, -1f);
            if (gy > 0f && b.Pos.Y >= gy - 22f)
            {
                int dir = f.Alvo.X >= b.Pos.X ? 1 : -1;
                b.Vel = new Vector2(dir * 7f, 0f);
                b.Grav = 0f;
                b.Pos.Y = gy - 20f;
                b.Giro = dir * 0.35f;
                if (Main.rand.NextBool(3)) Faiscas(new Vector2(b.Pos.X, gy), Vfx.Latao, 1, 3f);
            }
            else b.Grav = 0.4f;
        }
    }

    // ---------------------------------------------------------------- Fiandeiros (terrestres; o irmão corta, a irmã costura)
    static void AndarAte(Fan f, float x) => f.PorPe(new Vector2(x, ChaoY(x, f.Pe.Y - 40f, f.Pe.Y)));

    static void FiandeirosFuria(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 104; f.Duracao = 128; f.N = f.Lado;
            f.P1 = f.Pe;
            f.P3 = NoChao(f.Alvo + new Vector2(f.N * 220f, 0f)) - new Vector2(0f, f.Hc * 0.46f);
            f.P2 = f.Alvo;
            f.A = f.P3.X; f.B = f.P3.Y;
        }
        f.Irma = t >= 8 && t < f.FimCorpo + 14;
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        // o fio esticado entre os dois
        if (t >= 14 && t < 96) Manter(ref f.Ref2, f, f.Pos, f.P3, 10f, CorFio, 1f, -9);
        // o irmão investe rasteiro atravessando o alvo
        if (t >= 20 && t < 40)
        {
            if (t == 20) Som(f, 2, 0.6f);
            Vector2 antes = f.Pos;
            AndarAte(f, MathHelper.Lerp(f.P1.X, f.Alvo.X + f.N * 260f, Suave((t - 20) / 20f)));
            f.Lado = f.N;
            Linha(f, antes, f.Pos, f.Hc * 0.35f);
            if (t == 30) { Golpe(f, f.Alvo, 90f, 3); Vfx.Estouro(f.Alvo, Color.White, 30f, 8, false); }
        }
        // a irmã salta em arco e pousa no alvo
        if (t >= 30 && t < 54)
        {
            float p = (t - 29) / 24f;
            Vector2 de = new Vector2(f.A, f.B), para = NoChao(f.Alvo) - new Vector2(0f, f.Hc * 0.46f);
            f.P3 = Vector2.Lerp(de, para, p) + new Vector2(0f, -MathF.Sin(p * MathHelper.Pi) * 200f);
            f.P2 = f.Pos;
            Area(f, f.P3, f.Hc * 0.3f);
        }
        if (t == 54)
        {
            Vector2 chao = f.P3 + new Vector2(0f, f.Hc * 0.46f);
            Tremor(f, 5f);
            Som(f, 3, 0.7f);
            Golpe(f, f.P3, 110f, 3);
            Vfx.Choque(chao, Color.White, 150f, 20);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 3; i++)
                    Tiro(f, chao + new Vector2(s * (20f + i * 26f), -12f), new Vector2(s * 9f, 0f), 304 + i * 2 + (s > 0 ? 1 : 0), 1.3f, 13f, 50, 76);
        }
        // as agulhas do pouso correm rente ao chão
        foreach (Bala b in f.Balas)
            if (b.Tipo == 76) b.Pos.Y = ChaoY(b.Pos.X, b.Pos.Y - 30f, b.Pos.Y + 30f) - 12f;
    }

    static void FiandeirosRoda(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 120; f.N = f.Alvo.X >= f.Pe.X ? 1 : -1; f.Lado = f.N; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t < 16 && Math.Abs(f.Alvo.X - f.Pe.X) > 70f) Correr(f, f.Alvo.X - f.N * 60f, 10f);
        // dois cortes fecham o círculo
        if (t >= 18 && t < 38)
        {
            int corte = t < 28 ? 0 : 1;
            float pp = (t - 18) / 10f - corte;
            float a = (corte == 0 ? -MathHelper.PiOver2 : MathHelper.PiOver2) + f.N * pp * MathHelper.Pi;
            Vector2 ponta = f.Pos + a.ToRotationVector2() * f.Hc * 0.7f;
            Area(f, ponta, 34f);
            Linha(f, f.Pos, ponta, 20f);
            Vfx.Soltar(Vfx.PFaisca, ponta, (a + f.N * MathHelper.PiOver2).ToRotationVector2() * 4f, Color.White, 14f, 12);
            if (t == 18 || t == 28) Som(f, 2, 0.6f, 0.1f * corte);
        }
        // as lâminas saem em espiral
        if (t >= 40 && t < 80 && t % 2 == 0)
        {
            f.A += 0.55f * f.N;
            Tiro(f, f.Pos, f.A.ToRotationVector2() * 9f, 128 + t / 2 % 8, 1.3f, 13f, 50);
            if (t % 10 == 0) Som(f, 3, 0.3f, 0.2f);
        }
    }

    static Vector2 LugarCasulo(Fan f, int i) => f.Alvo + (f.A + i * MathHelper.TwoPi / 12f).ToRotationVector2() * 200f;

    static void FiandeirosCasulo(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 124; f.A = Main.rand.NextFloat(MathHelper.TwoPi); }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 16 && t < 40 && (t - 16) % 2 == 0)
        {
            int i = (t - 16) / 2;
            Vector2 lugar = LugarCasulo(f, i);
            Vector2 mao = f.Pos + new Vector2(f.Lado * f.Hc * 0.2f, -f.Hc * 0.2f);
            Bala b = Tiro(f, mao, (lugar - mao) / 12f, 304 + i % 16, 1.3f, 13f, 120, 77);
            b.Ini = lugar;
            if (i % 3 == 0) Som(f, 2, 0.35f, 0.1f * i);
        }
        if (t == 40)
            for (int i = 0; i < 12; i++) Fio(f, LugarCasulo(f, i), LugarCasulo(f, i + 1), 0f, CorFio * 0.6f, 22, 0.6f);
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo == 77 && b.Q >= 12) { b.Tipo = 78; b.Pos = b.Ini; b.Parada = true; b.Rot = (f.Alvo - b.Pos).ToRotation(); }
            else if (b.Tipo == 78 && t >= 62) { b.Tipo = 79; b.Parada = false; b.Vel = (f.Alvo - b.Pos).SafeNormalize(Vector2.UnitY) * 13f; b.Vida = 30; }
            else if (b.Tipo == 79 && Vector2.Distance(b.Pos, f.Alvo) < 14f) b.Vida = Math.Min(b.Vida, 1);
        }
        if (t == 62) Som(f, 3, 0.6f);
        if (t == 77)
        {
            Golpe(f, f.Alvo, 90f, 3);
            Vfx.Estouro(f.Alvo, CorFio, 50f, 14);
            Tremor(f, 3f);
        }
    }

    static void FiandeirosTeia(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 128; f.P1 = f.Pe; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        // pula para trás e tece de longe
        if (t >= 12 && t < 26)
        {
            float p = (t - 11) / 14f;
            float x = f.P1.X - f.Lado * 120f * p;
            f.PorPe(new Vector2(x, ChaoY(x, f.P1.Y - 40f, f.P1.Y)) + new Vector2(0f, -MathF.Sin(p * MathHelper.Pi) * 70f));
        }
        if (t >= 24 && t < 64 && (t - 24) % 8 == 0)
        {
            int k = (t - 24) / 8;
            Vector2 c = f.Alvo + Main.rand.NextVector2Circular(50f, 50f);
            Vector2 d = Main.rand.NextFloat(MathHelper.Pi).ToRotationVector2() * 320f;
            Bala w = Fio(f, c - d, c + d, 0f, Color.White * 0.5f, 14, 0.5f);
            w.Tipo = 80;   // aviso: o fio fino pisca e depois vira o fio que corta
            Som(f, 2, 0.3f, 0.1f * k);
        }
        foreach (Bala b in f.Balas.ToArray())
            if (b.Tipo == 80 && b.Vida <= 1)
            {
                b.Viva = false;
                Fio(f, b.Ini, b.Pos, 12f, CorFio, 46, 1.2f);
                Faiscas(Vector2.Lerp(b.Ini, b.Pos, 0.5f), Color.White, 3, 3f);
            }
    }

    static void FiandeirosInvestida(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 124; f.N = f.Alvo.X >= f.Pe.X ? 1 : -1; f.P1 = f.Pe; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        int k = t < 46 ? 0 : 1;
        int dt = t - (k == 0 ? 18 : 54);
        if (dt < 0 || dt >= 18) return;
        int s = k == 0 ? f.N : -f.N;
        float x0 = k == 0 ? f.P1.X : f.Alvo.X + f.N * 260f, x1 = f.Alvo.X + s * 260f;
        if (dt == 0) { f.P2 = f.Pe; Som(f, 2, 0.6f, 0.1f * k); }
        Vector2 antes = f.Pos;
        AndarAte(f, MathHelper.Lerp(x0, x1, Suave(dt / 17f)));
        f.Lado = s;
        Linha(f, antes, f.Pos, f.Hc * 0.35f);
        if (dt == 9)
        {
            // o corte largo no meio da passada
            Golpe(f, f.Pos, f.Hc * 0.7f, 3);
            for (int i = 0; i < 8; i++)
            {
                float a = -MathHelper.PiOver2 + s * i * 0.4f;
                Vfx.Soltar(Vfx.PFaisca, f.Pos + a.ToRotationVector2() * f.Hc * 0.6f, (a + s * MathHelper.PiOver2).ToRotationVector2() * 5f, Color.White, 16f, 12);
            }
            Som(f, 3, 0.5f, 0.2f);
        }
        if (dt == 17) Fio(f, f.P2 - new Vector2(0f, f.Hc * 0.3f), f.Pe - new Vector2(0f, f.Hc * 0.3f), 10f, CorFio, 50, 1f);
    }

    static void FiandeirosAgulhas(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 124; f.P1 = f.Pe; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        Vector2 alto = f.P1 + new Vector2(0f, -200f);
        // sobe alto e costura lá de cima
        if (t >= 12 && t < 28) f.PorPe(Vector2.Lerp(f.P1, alto, Suave((t - 12) / 16f)));
        if (t == 32 || t == 46 || t == 60)
        {
            Som(f, 2, 0.45f, 0.1f * (t - 32) / 14f);
            Vector2 mao = f.Pos + new Vector2(f.Lado * f.Hc * 0.2f, -f.Hc * 0.1f);
            Leque(f, mao, f.Alvo - mao, 3, 0.5f, 10f, 304 + t % 16, 1.3f, 13f, 70, 0, 0f, 0.04f);
            for (int s = -1; s <= 1; s += 2) Tiro(f, f.Alvo + new Vector2(s * 420f, -30f), new Vector2(-s * 12f, 0f), 312 + t % 8, 1.3f, 13f, 60);
        }
        if (t >= 72 && t < 86)
        {
            float p = (t - 71) / 14f;
            Vector2 antes = f.Pos;
            Vector2 para = NoChao(f.Alvo);
            f.PorPe(Vector2.Lerp(alto, para, p * p));
            Linha(f, antes, f.Pos, f.Hc * 0.3f);
            if (t == 85)
            {
                Tremor(f, 5f);
                Som(f, 3, 0.7f);
                Golpe(f, f.Pos, 110f, 3);
                Vfx.Choque(para, Color.White, 140f, 20);
            }
        }
    }

    static void FiandeirosLaminas(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 90; f.Duracao = 120; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        int k = t == 18 ? 0 : t == 30 ? 1 : t == 42 ? 2 : t == 54 ? 3 : -1;
        if (k < 0) return;
        Vector2 mao = f.Pos + new Vector2(f.Lado * f.Hc * 0.25f, -f.Hc * 0.1f);
        bool aberto = k % 2 == 0;
        Leque(f, mao, f.Alvo - mao, aberto ? 7 : 5, aberto ? 1.2f : 0.35f, aberto ? 11f : 13f, 128 + k * 2, 1.3f, 13f, 60);
        Som(f, 2, 0.45f, 0.1f * k);
        Vfx.Estouro(mao, Color.White, 20f, 6, false);
    }
}
