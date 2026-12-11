using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.ID;

namespace Ruptura.Content.Cajados;

// 0.8.0k: golpes novos da Hidra de Fuligem e do Ferreiro Cego (os grimórios dele e os da Forja Sem Sol)
public static partial class FantasmaChefe
{
    static void NovosG3(List<DefG> l)
    {
        Novo(l, "hidra.varredura", 12, "Varredura", "Sweep", "dois sopros de laser enormes: um sobe rente ao chão e o outro desce do alto",
            "two huge laser breaths: one rises from the ground and the other comes down from above", 8, 5f, HidraVarredura).B(BuffID.OnFire3, 240);
        Novo(l, "hidra.nova", 12, "Nova das Goelas", "Throat Nova", "três anéis, de fogo, gelo e fuligem, cada um com uma brecha que gira",
            "three rings of fire, ice and soot, each with a turning gap", 8, 5f, HidraNova).B(BuffID.Frostburn, 180).B2(BuffID.OnFire, 180);
        Novo(l, "hidra.fornalha", 12, "Fornalha", "Furnace", "puxa a fumaça e os inimigos para a boca e sopra uma nuvem enorme e quente",
            "draws smoke and enemies into its mouth, then blows out a huge hot cloud", 10, 4f, HidraFornalha).B(BuffID.OnFire3, 300);
        Novo(l, "hidra.magma", 12, "Bolas de Magma", "Magma Balls", "bolas de magma caem em arco alto e cada pouso estoura numa erupção",
            "magma balls fall in a high arc and each landing bursts into an eruption", 10, 3.5f, HidraMagma).B(BuffID.OnFire3, 240);
        Novo(l, "hidra.tempestade", 12, "Tempestade de Fuligem", "Soot Storm", "meteoros de fuligem marcados, raios e anéis de fogo saindo da boca",
            "marked soot meteors, lightning and rings of fire from its mouth", 8, 6f, HidraTempestade).B(BuffID.Electrified, 120).B2(BuffID.OnFire, 180);

        Novo(l, "ferreiro.martelada", 13, "Martelada", "Hammer Leap", "salta no alvo e esmaga: colunas de metal derretido correm pelo chão dos dois lados",
            "leaps onto the target and smashes: columns of molten metal run along the ground both ways", 10, 4f, FerreiroMartelada).B(BuffID.OnFire3, 180);
        Novo(l, "ferreiro.bigorna", 13, "Bigorna na Corrente", "Chained Anvil", "gira a bigorna presa na corrente e a arremessa no alvo",
            "swings the anvil on its chain and hurls it at the target", 10, 3f, FerreiroBigorna).Emp(10f, 4f);
        Novo(l, "ferreiro.rio", 13, "Rio de Metal", "River of Metal", "dois rios de metal derretido brotam do chão e correm até o alvo",
            "two rivers of molten metal spring from the ground and run to the target", 8, 5f, FerreiroRio).B(BuffID.OnFire3, 240);
        Novo(l, "ferreiro.golpe", 13, "Espada em Brasa", "Ember Blade", "três cortes avançando; o último é enorme e acende o chão",
            "three advancing slashes; the last is huge and sets the ground alight", 8, 4f, FerreiroGolpe).B(BuffID.OnFire, 240);
        Novo(l, "ferreiro.investida", 13, "Investida do Touro", "Bull Charge", "corre como um touro até o alvo deixando fogo no chão",
            "charges like a bull at the target, leaving fire on the ground", 8, 3f, FerreiroInvestida).Emp(11f, 4f);
        Novo(l, "ferreiro.chuvametal", 13, "Chuva de Metal", "Metal Rain", "bate o martelo no alto e chove metal derretido em volta do alvo",
            "strikes high with its hammer and molten metal rains around the target", 8, 6f, FerreiroChuvaMetal).B(BuffID.OnFire3, 180);
        Novo(l, "ferreiro.forjar", 13, "Forja Viva", "Living Forge", "quatro batidas na bigorna forjam lâminas em brasa que voam em arco",
            "four strikes on the anvil forge glowing blades that fly in an arc", 8, 5f, FerreiroForjar).B(BuffID.OnFire, 240);
        Novo(l, "ferreiro.faiscas", 13, "Faíscas", "Sparks", "o martelo bate no chão: gotas de metal quicam e fagulhas saem em leque",
            "the hammer hits the ground: metal drops bounce and sparks fly in a fan", 8, 6f, FerreiroFaiscas).B(BuffID.OnFire, 180);
        Novo(l, "ferreiro.lanca", 13, "Lança do Arsenal", "Arsenal Spear", "investe com a lança e a escuridão dela se abre em dardos de sombra",
            "lunges with the spear and its darkness opens into shadow darts", 8, 4f, FerreiroLanca).B(BuffID.ShadowFlame, 180);
        Novo(l, "ferreiro.mangual", 13, "Mangual do Arsenal", "Arsenal Flail", "gira o mangual em volta do corpo e o lança até o alvo e de volta",
            "spins the flail around its body and throws it to the target and back", 8, 4f, FerreiroMangual).Emp(8f, 2f);
    }

    static Vector2 BocaHidra(Fan f) => f.Pos + new Vector2(f.Lado * f.Hc * 0.4f, -f.Hc * 0.28f);

    // ---------------------------------------------------------------- Hidra de Fuligem
    static void HidraVarredura(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 110; f.Duracao = 126; }
        Vector2 boca = BocaHidra(f);
        if (t == 12 || t == 52) { Ataca(f, true); Som(f, 2); }
        if ((t >= 12 && t < 22) || (t >= 52 && t < 62)) Vfx.Carga(boca, Vfx.Fogo, 60f, 2);
        bool primeiro = t >= 22 && t < 50, segundo = t >= 62 && t < 92;
        if (!primeiro && !segundo) return;
        float a0 = (f.Alvo - boca).ToRotation();
        float p = primeiro ? (t - 22) / 28f : (t - 62) / 30f;
        float baixo = (f.Lado > 0 ? 0.55f : -0.55f), cima = (f.Lado > 0 ? -0.6f : 0.6f);
        float ang = primeiro ? a0 + MathHelper.Lerp(baixo, cima, Suave(p)) : a0 + MathHelper.Lerp(cima * 1.4f, baixo * 0.6f, Suave(p));
        Vector2 fim = boca + ang.ToRotationVector2() * 760f;
        Manter(ref f.Ref, f, boca, fim, 30f, Vfx.Fogo, 2f);
        Luz(boca, Vfx.Fogo, 60f, 0.6f);
        if (t % 2 == 0) Vfx.Labareda(Vector2.Lerp(boca, fim, Main.rand.NextFloat()), Vector2.Zero, Vfx.Fogo, 30f);
        if (t % 4 == 0) Tremor(f, 1.5f);
    }

    static void HidraNova(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 86; f.Duracao = 120; f.A = Main.rand.NextFloat(MathHelper.TwoPi); }
        Vector2 boca = BocaHidra(f);
        if (t == 12) { Ataca(f); Som(f, 1); }
        if (t >= 12 && t < 32)
        {
            Vfx.Carga(boca, Vfx.Fogo, 50f, 1); Vfx.Carga(boca, Vfx.Gelo, 50f, 1); Vfx.Carga(boca, Vfx.Fuligem, 50f, 1);
        }
        int k = t == 32 ? 0 : t == 44 ? 1 : t == 56 ? 2 : -1;
        if (k < 0) return;
        Som(f, 2 + k % 2, 0.5f, 0.1f * k);
        Color c = k == 0 ? Vfx.Fogo : k == 1 ? Vfx.Gelo : Vfx.Fuligem;
        int spr0 = k == 0 ? 184 : k == 1 ? 168 : 208;
        Vfx.Choque(boca, c, 160f, 16);
        float brecha = f.A + k * 1.4f;
        for (int i = 0; i < 22; i++)
        {
            float a = i * MathHelper.TwoPi / 22f;
            if (Math.Abs(MathHelper.WrapAngle(a - brecha)) < 0.42f) continue;
            Tiro(f, boca, a.ToRotationVector2() * 8f, spr0 + i % 8, 1.25f, 13f, 70);
        }
    }

    static void HidraFornalha(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 140; }
        Vector2 boca = BocaHidra(f);
        if (t == 12) { Ataca(f, true); Som(f, 1, 0.5f, -0.2f); }
        if (t >= 14 && t < 46)
        {
            Puxar(f, boca, 420f, 6f);
            for (int i = 0; i < 2; i++)
            {
                Vector2 de = boca + Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(200f, 380f);
                Vfx.Soltar(Vfx.PFumacaEscura, de, (boca - de) / 18f, new Color(50, 40, 60) * 0.6f, 50f, 18, -1f, 1f);
            }
            Luz(boca, Vfx.Brasa, 30f + (t - 14) * 1.5f, 0.6f);
        }
        if (t == 46) { Som(f, 3); Tremor(f, 4f); Vfx.Estouro(boca, Vfx.Brasa, 70f, 16); }
        if (t >= 46 && t < 70 && t % 2 == 0)
        {
            float a = (f.Alvo - boca).ToRotation() + Main.rand.NextFloat(-0.7f, 0.7f);
            Bala b = Tiro(f, boca, a.ToRotationVector2() * Main.rand.NextFloat(5f, 9f), 208 + t % 8, 2.2f, 30f, 60);
            b.Cresce = 0.4f; b.Arrasto = 0.97f; b.Cor = new Color(255, 170, 120);
            if (t % 4 == 0) Vfx.Labareda(boca, a.ToRotationVector2() * 6f, Vfx.Brasa, 34f, 2);
        }
    }

    static void HidraMagma(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 86; f.Duracao = 140; }
        Vector2 boca = BocaHidra(f);
        int k = t == 16 ? 0 : t == 28 ? 1 : t == 40 ? 2 : -1;
        if (k >= 0)
        {
            Ataca(f); Som(f, 1 + k % 2, 0.55f, -0.1f * k);
            Vector2 para = NoChao(f.Alvo + new Vector2((k - 1) * 130f, 0f));
            Bala b = Tiro(f, boca, Arco(boca, para, 40f, 0.35f), 185 + k, 2.6f, 26f, 80, 1);
            b.Grav = 0.35f; b.Ini = para;
            Aviso(f, para + new Vector2(0f, -10f), 80f, Vfx.Brasa, 40);
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 1) continue;
            if (Main.rand.NextBool(2)) Vfx.Labareda(b.Pos, -b.Vel * 0.1f, Vfx.Brasa, 26f);
            if (b.Q < 10 || (!Solido(b.Pos) && b.Pos.Y < b.Ini.Y - 10f)) continue;
            b.Viva = false;
            Vector2 c = new Vector2(b.Pos.X, Chao(b.Pos));
            Tremor(f, 3f);
            Golpe(f, c - new Vector2(0f, 30f), 100f, 4);
            Coluna(f, c.X, c.Y, 200f, 34f, Vfx.Brasa, 18, 1.3f);
            Vfx.Estouro(c, Vfx.Brasa, 56f, 14);
            Som(f, 3, 0.4f, 0f, c);
            for (int i = 0; i < 3; i++) Fogo(f, c + new Vector2((i - 1) * 30f, -6f), Vfx.Fogo, 70, 1.1f);
        }
    }

    static void HidraTempestade(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 140; }
        Vector2 boca = BocaHidra(f);
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 16 && t < 72 && (t - 16) % 8 == 0)
        {
            Vector2 cai = NoChao(f.Alvo + new Vector2(Main.rand.NextFloat(-160f, 160f), 0f));
            Aviso(f, cai + new Vector2(0f, -8f), 60f, Vfx.Fuligem, 22);
            Vector2 de = cai + new Vector2(-260f, -560f);
            Bala m = Tiro(f, de, (cai - de) / 22f, 160 + t % 8, 1.7f, 20f, 23, 1);
            m.Ini = cai;
        }
        if (t >= 20 && t < 76 && (t - 20) % 12 == 0)
        {
            Vector2 em = f.Alvo + new Vector2(Main.rand.NextFloat(-120f, 120f), Main.rand.NextFloat(-40f, 40f));
            Relampago(f, em + new Vector2(Main.rand.NextFloat(-60f, 60f), -520f), em, 16f, Vfx.Raio, 8);
            Vfx.Estouro(em, Vfx.Raio, 30f, 6, false);
            Som(f, 2, 0.35f, 0.4f, em);
        }
        if (t == 34 || t == 58)
        {
            Som(f, 3, 0.45f);
            AnelTiros(f, boca, 12, 7f, 184 + t % 8, 1.2f, 13f, 60, t * 0.05f);
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 1 || b.Vida > 1) continue;
            Golpe(f, b.Ini - new Vector2(0f, 20f), 80f, 3);
            Vfx.Estouro(b.Ini, Vfx.Fuligem, 44f, 10);
            Fogo(f, b.Ini + new Vector2(0f, -6f), Vfx.Fuligem, 50, 1f);
        }
    }

    // ---------------------------------------------------------------- Ferreiro Cego
    static void FerreiroMartelada(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 112; f.P1 = f.Pe; f.P2 = NoChao(f.Alvo); }
        if (t == 12) { Ataca(f); Som(f, 1); }
        if (t >= 18 && t < 38)
        {
            float p = (t - 17) / 20f;
            Vector2 antes = f.Pos;
            f.PorPe(Vector2.Lerp(f.P1, f.P2, p) + new Vector2(0f, -MathF.Sin(p * MathHelper.Pi) * (180f + Math.Abs(f.P2.X - f.P1.X) * 0.2f)));
            if (Math.Abs(f.P2.X - f.P1.X) > 4f) f.Lado = f.P2.X > f.P1.X ? 1 : -1;
            Linha(f, antes, f.Pos, f.Hc * 0.35f);
        }
        if (t == 38)
        {
            Tremor(f, 7f);
            Som(f, 2);
            Golpe(f, f.Pos, f.Hc * 0.9f, 4);
            Onda(f, f.P2 - new Vector2(0f, 10f), 200f, Vfx.Brasa, 14);
            Vfx.Estouro(f.P2, Vfx.Brasa, 60f, 16);
            Poeira(f.P2, new Color(90, 60, 40), 12, 80f);
        }
        if (t > 38 && t <= 68 && (t - 38) % 5 == 0)
        {
            int k = (t - 38) / 5;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = f.P2.X + s * (40f + k * 56f);
                Coluna(f, x, f.P2.Y, 120f + k * 10f, 22f, Vfx.Brasa, 14);
                Vfx.Labareda(new Vector2(x, Chao(new Vector2(x, f.P2.Y)) - 10f), new Vector2(0f, -4f), Vfx.Brasa, 30f, 2);
            }
        }
    }

    static void FerreiroBigorna(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 124; }
        Vector2 mao = f.Pos + new Vector2(f.Lado * f.Hc * 0.2f, -f.Hc * 0.2f);
        if (t == 12) { Ataca(f, true); Som(f, 1); f.Ref2 = Tiro(f, mao, Vector2.Zero, 280, 2.3f, 30f, 200, 1); f.Ref2.Parada = true; }
        Bala b = f.Ref2;
        if (b == null || !b.Viva) return;
        if (t < 44)
        {
            float a = (t - 12) * 0.32f * f.Lado;
            float r = Math.Min(130f, (t - 12) * 8f);
            b.Pos = mao + a.ToRotationVector2() * r;
            b.Rot = a;
            if (t % 8 == 0) Som(f, 2, 0.25f, 0.4f);
        }
        if (t == 44)
        {
            b.Parada = false;
            b.Vel = Arco(b.Pos, NoChao(f.Alvo), 22f, 0.4f);
            b.Grav = 0.4f; b.Giro = 0.25f * f.Lado; b.Vida = 60;
            Som(f, 3);
        }
        if (t <= 44 || b.Q % 1 == 0) Fio(f, mao, b.Pos, 0f, new Color(110, 110, 120), 2, 1.4f);
        if (t > 46 && (Solido(b.Pos) || b.Pos.Y > f.Alvo.Y + 300f))
        {
            b.Viva = false;
            Vector2 c = new Vector2(b.Pos.X, Chao(b.Pos));
            Tremor(f, 8f);
            Golpe(f, c - new Vector2(0f, 24f), 120f, 4);
            Onda(f, c - new Vector2(0f, 10f), 220f, Vfx.Brasa, 14);
            Vfx.Estouro(c, Vfx.Brasa, 60f, 18);
            Faiscas(c, Vfx.Brasa, 16, 9f);
        }
    }

    static void FerreiroRio(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 70; f.Duracao = 120;
            f.P3 = NoChao(f.Alvo);
            f.P1 = NoChao(f.P3 + new Vector2(-320f, -40f));
            f.P2 = NoChao(f.P3 + new Vector2(320f, -40f));
        }
        if (t == 12) { Ataca(f); Som(f, 1); Tremor(f, 3f); }
        if (t >= 20 && t < 56)
        {
            float p = (t - 20) / 36f;
            for (int s = 0; s < 2; s++)
            {
                Vector2 de = s == 0 ? f.P1 : f.P2;
                float x = MathHelper.Lerp(de.X, f.P3.X, p);
                float y = ChaoY(x, Math.Min(de.Y, f.P3.Y) - 60f, f.P3.Y);
                Linha(f, new Vector2(x, y - 4f), new Vector2(x, y - 50f), 26f);
                Vfx.Labareda(new Vector2(x, y - 10f), new Vector2(0f, -3f), Vfx.Brasa, 32f, 2);
                if (t % 3 == 0) Fogo(f, new Vector2(x, y - 8f), Vfx.Brasa, 40, 1f);
            }
        }
        if (t == 56)
        {
            Tremor(f, 6f);
            Som(f, 3);
            Coluna(f, f.P3.X, f.P3.Y, 280f, 44f, Vfx.Brasa, 20, 1.6f);
            Golpe(f, f.P3 - new Vector2(0f, 40f), 130f, 4);
            Vfx.Estouro(f.P3, Vfx.Brasa, 70f, 18);
            for (int i = 0; i < 10; i++)
            {
                Bala b = Tiro(f, f.P3 - new Vector2(0f, 20f), new Vector2(Main.rand.NextFloat(-7f, 7f), -Main.rand.NextFloat(9f, 14f)), 185 + i % 7, 1.3f, 12f, 70);
                b.Grav = 0.35f;
            }
        }
    }

    static void FerreiroGolpe(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 90; f.Duracao = 110; f.N = f.Alvo.X >= f.Pe.X ? 1 : -1; f.Lado = f.N; }
        int i = t - 14;
        if (i < 0 || i >= 60) { f.Andando = false; return; }
        int k = i / 20, dt = i % 20;
        if (dt < 7) { f.Andando = true; Passo(f, f.N * 8f); } else f.Andando = false;
        if (dt != 8) return;
        Ataca(f); Som(f, 1 + k, 0.55f, 0.1f * k);
        float r = k == 2 ? 1.9f : 1f;
        float baixo = k == 1 ? 1f : -1f;
        for (int j = 0; j <= 8; j++)
        {
            float a = (f.N > 0 ? 0f : MathHelper.Pi) + f.N * baixo * (-1.3f + j * 0.33f);
            Vector2 p = f.Pos + a.ToRotationVector2() * f.Hc * 0.7f * r;
            Area(f, p, 26f * r);
            Vfx.Labareda(p, a.ToRotationVector2() * 3f, Vfx.Fogo, 26f * r);
        }
        if (k == 2)
        {
            Tremor(f, 5f);
            Vfx.Estouro(f.Pos + new Vector2(f.N * f.Hc * 0.7f, 0f), Vfx.Fogo, 60f, 14);
            for (int j = 0; j < 6; j++) Fogo(f, NoChao(f.Pe + new Vector2(f.N * (30f + j * 34f), -20f)) + new Vector2(0f, -6f), Vfx.Fogo, 80, 1.2f);
        }
    }

    static void FerreiroInvestida(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 86; f.Duracao = 104; f.N = f.Alvo.X >= f.Pe.X ? 1 : -1; f.Lado = f.N; f.A = f.Alvo.X + f.N * 220f; f.B = 0f; }
        if (t == 10) { Ataca(f); Som(f, 1); }
        if (t < 20) { if (t % 2 == 0) Poeira(f.Pe, new Color(90, 60, 40), 1, 20f); return; }
        if (t >= 70 || f.B > 0f) { f.Andando = false; return; }
        Vector2 antes = f.Pos;
        f.Andando = true;
        bool bateu = !Passo(f, f.N * 17f);
        Linha(f, antes, f.Pos, f.Hc * 0.45f);
        if (t % 2 == 0) Fogo(f, f.Pe + new Vector2(-f.N * f.Hc * 0.2f, -6f), Vfx.Fogo, 60, 1f);
        if (bateu || (f.N > 0 ? f.Pe.X >= f.A : f.Pe.X <= f.A))
        {
            f.B = 1f; f.Andando = false;
            Tremor(f, 5f);
            Som(f, 3);
            Vector2 c = f.Pos + new Vector2(f.N * f.Hc * 0.45f, 0f);
            Golpe(f, c, f.Hc * 0.6f, 3);
            Vfx.Estouro(c, Vfx.Fogo, 46f, 12);
            for (int j = 0; j < 4; j++) Vfx.Soltar(Vfx.PEstrela, f.Pos + new Vector2(0f, -f.Hc * 0.5f), Main.rand.NextVector2Circular(3f, 3f), Color.Yellow, 14f, 30);
        }
    }

    static void FerreiroChuvaMetal(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 90; f.Duracao = 140; }
        if (t == 12) { Ataca(f); Som(f, 1); }
        if (t == 20) { Tremor(f, 4f); Som(f, 2); Vfx.Estouro(f.Pos + new Vector2(0f, -f.Hc * 0.6f), Vfx.Brasa, 40f, 10); }
        if (t >= 22 && t < 82 && t % 3 == 0)
        {
            Vector2 de = f.Alvo + new Vector2(Main.rand.NextFloat(-220f, 220f), -Main.rand.NextFloat(420f, 520f));
            Bala b = Tiro(f, de, new Vector2(Main.rand.NextFloat(-1f, 1f), 9f), 185 + Main.rand.Next(7), 1.25f, 12f, 90, 1);
            b.Grav = 0.25f;
        }
        foreach (Bala b in f.Balas.ToArray())
            if (b.Tipo == 1 && b.Q > 20 && Solido(b.Pos))
            {
                b.Viva = false;
                if (Main.rand.NextBool(2)) Fogo(f, new Vector2(b.Pos.X, Chao(b.Pos) - 6f), Vfx.Brasa, 40, 0.8f);
                Faiscas(b.Pos, Vfx.Brasa, 3, 4f);
            }
    }

    static void FerreiroForjar(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 90; f.Duracao = 130; }
        Vector2 bigorna = NoChao(f.Pos + new Vector2(f.Lado * f.Hc * 0.4f, 0f)) + new Vector2(0f, -12f);
        int k = t == 16 ? 0 : t == 28 ? 1 : t == 40 ? 2 : t == 52 ? 3 : -1;
        if (k < 0) return;
        Ataca(f); Som(f, 1 + k % 2, 0.5f, 0.15f * k);
        Vfx.Estouro(bigorna, Vfx.Brasa, 30f, 8);
        Faiscas(bigorna, Vfx.Brasa, 8, 6f);
        for (int i = 0; i < 3; i++)
        {
            Vector2 para = NoChao(f.Alvo + new Vector2((i - 1) * 70f + k * 12f, 0f)) + new Vector2(0f, -20f);
            Bala b = Tiro(f, bigorna, Arco(bigorna, para, 26f + i * 4f, 0.3f), 128 + (k + i) % 8, 1.4f, 14f, 60);
            b.Grav = 0.3f; b.Cor = new Color(255, 170, 110);
        }
    }

    static void FerreiroFaiscas(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 86; f.Duracao = 130; }
        if (t != 20 && t != 44) { if (t == 12 || t == 36) { Ataca(f); Som(f, 1); } return; }
        Vector2 c = NoChao(f.Pos + new Vector2(f.Lado * f.Hc * 0.45f, 0f));
        Tremor(f, 4f);
        Som(f, 2);
        Golpe(f, c, 70f, 3);
        Vfx.Estouro(c, Vfx.Brasa, 40f, 10);
        Vector2 dir = (f.Alvo - c).SafeNormalize(new Vector2(f.Lado, -0.3f));
        for (int i = 0; i < 7; i++)
        {
            Bala b = Tiro(f, c + new Vector2(0f, -14f), new Vector2(f.Lado * Main.rand.NextFloat(4f, 9f), -Main.rand.NextFloat(4f, 8f)), 185 + i % 7, 1.2f, 12f, 90);
            b.Grav = 0.35f; b.Quica = true;
        }
        Leque(f, c + new Vector2(0f, -14f), dir, 9, 0.9f, 12f, 184 + t % 8, 1f, 9f, 34);
    }

    static void FerreiroLanca(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 80; f.Duracao = 110; f.N = f.Alvo.X >= f.Pe.X ? 1 : -1; f.Lado = f.N; }
        if (t == 12) { Ataca(f); Som(f, 1); }
        Vector2 mao = f.Pos + new Vector2(f.N * f.Hc * 0.3f, -f.Hc * 0.1f);
        if (t >= 12 && t < 24) { Passo(f, -f.N * 2f); Luz(mao + new Vector2(f.N * 60f, 0f), new Color(150, 90, 220), 26f, 0.6f); }
        if (t >= 24 && t < 36)
        {
            Vector2 antes = f.Pos;
            Passo(f, f.N * 16f);
            Vector2 ponta = mao + new Vector2(f.N * 190f, 0f);
            Linha(f, antes, f.Pos, f.Hc * 0.35f);
            Linha(f, mao, ponta, 22f);
            if (f.Ref == null || !f.Ref.Viva) { f.Ref = Tiro(f, ponta, Vector2.Zero, 146, 2.6f, 0f, 14, 2); f.Ref.Parada = true; }
            f.Ref.Pos = mao + new Vector2(f.N * 110f, 0f); f.Ref.Rot = f.N > 0 ? 0f : MathHelper.Pi; f.Ref.Vida = 3;
            Vfx.Soltar(Vfx.PFumacaEscura, ponta, new Vector2(-f.N * 3f, 0f), new Color(60, 30, 90) * 0.6f, 30f, 20, 1f);
        }
        if (t == 36)
        {
            Som(f, 3);
            Vector2 c = mao + new Vector2(f.N * 190f, 0f);
            Vfx.Estouro(c, new Color(150, 90, 220), 46f, 12);
            AnelTiros(f, c, 10, 9f, 259 + t % 2, 1.2f, 12f, 50, 0f, 0, 0.04f);
        }
    }

    static void FerreiroMangual(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 120; }
        Vector2 mao = f.Pos + new Vector2(f.Lado * f.Hc * 0.15f, -f.Hc * 0.25f);
        if (t == 12) { Ataca(f, true); Som(f, 1); f.Ref2 = Tiro(f, mao, Vector2.Zero, 353, 2f, 24f, 200, 1); f.Ref2.Parada = true; }
        Bala b = f.Ref2;
        if (b == null || !b.Viva) return;
        if (t < 46)
        {
            float a = (t - 12) * 0.38f * f.Lado;
            b.Pos = mao + a.ToRotationVector2() * Math.Min(120f, (t - 12) * 9f);
            if (t % 6 == 0) Som(f, 2, 0.25f, 0.5f);
        }
        else if (t < 90)
        {
            float p = (t - 46) / 44f;
            float ida = MathF.Sin(p * MathHelper.Pi);
            Vector2 dir = (f.Alvo - mao).SafeNormalize(new Vector2(f.Lado, 0f));
            float alcance = Math.Min(380f, Vector2.Distance(mao, f.Alvo) + 60f);
            b.Pos = mao + dir * alcance * ida + dir.RotatedBy(MathHelper.PiOver2) * MathF.Sin(p * MathHelper.TwoPi) * 40f;
            if (t == 46) Som(f, 3);
            if (t == 68) { Vfx.Estouro(b.Pos, Vfx.Brasa, 36f, 8); Golpe(f, b.Pos, 70f, 3); }
        }
        else b.Viva = false;
        b.Rot += 0.3f;
        Fio(f, mao, b.Pos, 0f, new Color(120, 120, 130), 2, 1.2f);
    }
}
