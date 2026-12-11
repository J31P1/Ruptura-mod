using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.ID;

namespace Ruptura.Content.Cajados;

// 0.8.0k: golpes novos do Juiz Sem Fio (grimórios do Tear Vazio), da Tecelã Sem Rosto e do Primeiro Fio. O martelo de
// ouro e os raios de fio são desenhados no Fundo; o AI só guarda onde estão e põe as linhas de acerto.
public static partial class FantasmaChefe
{
    static readonly Color Ouro = new(255, 215, 120), Porcelana = new(235, 230, 220), CorVeu = new(200, 160, 255);

    static void NovosG7(List<DefG> l)
    {
        Novo(l, "juiz.veredito", 25, "Veredito", "Verdict", "o martelo de ouro cai três vezes onde o réu está e fecha com um anel de cacos",
            "the golden gavel falls three times where the accused stands, ending with a ring of shards", 8, 4f, JuizVeredito).Emp(8f, 5f)
            .Fu(f => DesenharMartelo(f.P2, f.A, f.B, Ouro, Color.White));
        Novo(l, "juiz.balanca", 25, "Balança", "Scales", "feixes de ouro descem de um lado do alvo, depois do outro, e por fim dos dois com o fiel no meio",
            "golden beams come down on one side of the target, then the other, and finally on both with the needle in the middle", 8, 5f, JuizBalanca).B(BuffID.Slow, 120);
        Novo(l, "juiz.juri", 25, "Júri", "Jury", "quatro jurados de porcelana tomam as cadeiras acima do alvo e cada um vota com um feixe",
            "four porcelain jurors take their seats above the target and each casts a beam as its vote", 8, 5f, JuizJuri);
        Novo(l, "juiz.aco", 25, "Prova do Aço", "Trial of Steel", "três cortes largos de espada, cada um com um leque de lâminas",
            "three wide sword cuts, each with a fan of blades", 8, 4f, JuizAco).B(BuffID.Bleeding, 180);
        Novo(l, "juiz.tiro", 25, "Prova do Tiro", "Trial of Arrows", "leques de flechas de vidro que aceleram no ar",
            "fans of glass arrows that speed up in flight", 8, 6f, JuizTiro);
        Novo(l, "juiz.magia", 25, "Prova da Magia", "Trial of Magic", "os pratos da balança atiram orbes roxos que fazem curva atrás dos inimigos",
            "the scale's plates fire purple orbs that curve after enemies", 8, 6f, JuizMagia).B(BuffID.ShadowFlame, 180);
        Novo(l, "juiz.servos", 25, "Prova dos Servos", "Trial of Servants", "anéis de almas param no ar e depois partem atrás dos inimigos",
            "rings of souls stop in midair, then set off after enemies", 8, 6f, JuizServos);

        Novo(l, "teceloa.apagar", 26, "Apagar", "Erase", "marca um quadro de ouro no alvo e o apaga em preto; depois reaparece do outro lado, três vezes",
            "marks a golden frame on the target and erases it to black, then reappears on the far side, three times", 10, 3f, TeceloaApagar).B(BuffID.Slow, 120);
        Novo(l, "teceloa.desenho", 26, "Desenho do Véu", "Veil Drawing", "uma grade aparece em volta do alvo e as casas vão sendo bordadas uma a uma; o que foi bordado queima até o fim",
            "a grid appears around the target and its squares are embroidered one by one; what's embroidered burns until the end", 10, 6f, TeceloaDesenho).B(BuffID.ShadowFlame, 180);
        Novo(l, "teceloa.bastidor", 26, "Bastidor", "Embroidery Hoop", "um aro de bordado cai no alvo e as agulhas costuram dentro dele de borda a borda",
            "an embroidery hoop drops onto the target and needles stitch across it from edge to edge", 8, 6f, TeceloaBastidor);
        Novo(l, "teceloa.pontoatras", 26, "Ponto Atrás", "Backstitch", "três linhas cruzam o alvo e em cada uma a agulha anda dois passos e volta um, deixando o fio",
            "three lines cross the target and on each the needle goes two steps forward and one back, leaving thread", 8, 6f, TeceloaPontoAtras);
        Novo(l, "teceloa.desfazer", 26, "Desfazer o Manto", "Unravel the Mantle", "espirais de agulhas giram e a cada compasso um anel para no ar e parte atrás dos inimigos",
            "spirals of needles turn, and on each beat a ring stops in midair and sets off after enemies", 8, 6f, TeceloaDesfazer);
        Novo(l, "teceloa.puxar", 26, "Puxão do Fio", "Thread Pull", "a fenda na mão puxa os inimigos pelo fio enquanto agulhas caem em fileiras sobre o alvo",
            "the rift in her hand drags enemies by the thread while needles fall in rows over the target", 8, 6f, TeceloaPuxar).B(BuffID.Slow, 180);
        Novo(l, "teceloa.agulhasvivas", 26, "Agulhas Vivas", "Living Needles", "seis agulhas rondam o alvo de ponta para ele e dão o bote em linha reta, uma de cada vez",
            "six needles circle the target point-first and strike in a straight line, one at a time", 8, 4f, TeceloaAgulhasVivas).B(BuffID.Bleeding, 180);

        Novo(l, "primeiro.lancadeira", 27, "Lançadeira", "Shuttle", "o feixe do olho varre de um lado ao outro três vezes, trocando de sentido",
            "its eye beam sweeps side to side three times, switching direction", 8, 5f, PrimeiroLancadeira).B(BuffID.Daybreak, 120);
        Novo(l, "primeiro.corte", 27, "Corte de Agulha", "Needle Cut", "atravessa o alvo em cortes retos e o rastro de cada corte estoura em agulhas logo depois",
            "slashes straight through the target, and the trail of each cut bursts into needles a moment later", 8, 4f, PrimeiroCorte).B(BuffID.Bleeding, 180);
        Novo(l, "primeiro.trama", 27, "Trama", "Weave", "a cada batida mais um fio da grade se fecha em volta do alvo",
            "on each beat another thread of the grid closes in around the target", 10, 6f, PrimeiroTrama).B(BuffID.Slow, 180);
        Novo(l, "primeiro.teia", 27, "Teia de Raios", "Ray Web", "raios de fio saem do meio dele e rodam, trocando de sentido a cada batida",
            "rays of thread spread from its center and spin, switching direction on each beat", 8, 6f, PrimeiroTeia).Fu(RaiosFio);
        Novo(l, "primeiro.cadeia", 27, "Nós em Cadeia", "Chain Knots", "marca o lugar do inimigo a cada compasso e cada nó estoura logo depois, em cruz",
            "marks the enemy's spot on each beat, and each knot bursts a moment later in a cross", 8, 5f, PrimeiroCadeia);
        Novo(l, "primeiro.novelo", 27, "Novelo", "Ball of Yarn", "um novelo de ouro quica pela área e deixa um rastro de fio que fica no ar",
            "a golden ball of yarn bounces around, leaving a trail of thread hanging in the air", 10, 6f, PrimeiroNovelo);
        Novo(l, "primeiro.pesponto", 27, "Pesponto", "Running Stitch", "passa por cima do alvo de um lado ao outro largando agulhas em pontos de três",
            "passes over the target from side to side, dropping needles in stitches of three", 8, 6f, PrimeiroPesponto);
    }

    // ---------------------------------------------------------------- desenho (Fundo)
    static void DesenharMartelo(Vector2 pivo, float rot, float a, Color corpo, Color brilho)
    {
        if (a <= 0.01f) return;
        Vector2 cabeca = pivo + rot.ToRotationVector2() * 300f;
        ArteChefe.Linha(pivo, cabeca, corpo * (0.85f * a), 16f);
        Vfx.Feixe(pivo, cabeca, brilho, 4f, 0.6f * a);
        Main.spriteBatch.Draw(ArteChefe.Pixel, cabeca - Main.screenPosition, new Rectangle(0, 0, 1, 1), corpo * (0.9f * a), rot + MathHelper.PiOver2,
            new Vector2(0.5f, 0.5f), new Vector2(130f, 70f), SpriteEffects.None, 0f);
        Vfx.Glow(cabeca, brilho, 90f, 0.35f * a);
    }

    static void RaiosFio(Fan f)
    {
        int t = f.T;
        if (t < 20 || t >= 100) return;
        float k = Math.Clamp(Math.Min((t - 20) / 6f, (100 - t) / 6f), 0f, 1f);
        for (int i = 0; i < 6; i++)
        {
            Vector2 b = f.Pos + (f.A + i * MathHelper.TwoPi / 6f).ToRotationVector2() * 360f;
            ArteChefe.Linha(f.Pos, b, Ouro * (0.9f * k), 3f);
            Vfx.Feixe(f.Pos, b, Ouro, 8f, 0.35f * k);
        }
    }

    // ---------------------------------------------------------------- Juiz Sem Fio
    static Vector2 AlvoVivo(Fan f, float raio = 600f)
    {
        NPC n = Perto(f.Alvo, raio);
        return n.IsNull ? f.Alvo : n.Center;
    }

    static void JuizVeredito(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 124; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        f.B = 0f;
        for (int k = 0; k < 3; k++)
        {
            int dt = t - (18 + k * 22);
            if (dt < 0 || dt >= 20) continue;
            if (dt == 0)
            {
                f.P1 = AlvoVivo(f);
                f.P2 = f.P1 + new Vector2(-f.Lado * 280f, -60f);
                Aviso(f, f.P1, 90f, Ouro, 12);
            }
            float fim = (f.P1 - f.P2).ToRotation(), ini = fim - f.Lado * 1.9f;
            f.A = dt < 8 ? ini : dt < 12 ? MathHelper.Lerp(ini, fim, MathF.Pow((dt - 7) / 4f, 2f)) : fim;
            f.B = Math.Min(1f, dt / 5f) * Math.Min(1f, (20 - dt) / 5f);
            if (dt >= 8 && dt < 12) Area(f, f.P2 + f.A.ToRotationVector2() * 300f, 80f);
            if (dt == 12)
            {
                Tremor(f, 6f + k * 2f);
                Som(f, 2, 0.7f + 0.1f * k, 0.1f * k);
                Golpe(f, f.P1, 150f, 4);
                Vfx.Choque(f.P1, Ouro, 200f, 24, 2);
                for (int j = 0; j < 8; j++)
                {
                    float a = -MathHelper.Pi + j * MathHelper.Pi / 7f;
                    Bala b = Tiro(f, f.P1, a.ToRotationVector2() * 9f, 320 + j % 8, 1.2f, 13f, 40);
                    b.Grav = 0.3f; b.Cor = new Color(255, 230, 170);
                }
            }
        }
        if (t == 84)
        {
            // culpado: o anel final, com duas brechas
            Som(f, 3, 0.8f);
            Tremor(f, 4f);
            Onda(f, f.P1, 260f, Ouro, 16);
            float br = Main.rand.NextFloat(MathHelper.TwoPi);
            for (int i = 0; i < 28; i++)
            {
                float a = i * MathHelper.TwoPi / 28f;
                if (Math.Abs(MathHelper.WrapAngle(a - br)) < 0.3f || Math.Abs(MathHelper.WrapAngle(a - br - MathHelper.Pi)) < 0.3f) continue;
                Tiro(f, f.P1, a.ToRotationVector2() * 8f, 320 + i % 8, 1.2f, 13f, 50);
            }
        }
    }

    static void JuizBalanca(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 124; f.P1 = NoChao(f.Alvo); }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        // os feixes descem de um lado, depois do outro, e por fim dos dois com o fiel no meio (cada um avisa antes)
        int fase = t == 20 ? 0 : t == 46 ? 1 : t == 72 ? 2 : -1;
        if (fase >= 0)
        {
            Som(f, 2, 0.5f, 0.1f * fase);
            for (int i = -3; i <= 3; i++)
            {
                bool perto = f.Lado > 0 ? i < 0 : i > 0, longe = f.Lado > 0 ? i > 0 : i < 0;
                if (fase == 0 && !perto || fase == 1 && !longe) continue;
                float x = f.P1.X + i * 56f;
                Bala w = Fio(f, new Vector2(x, f.P1.Y - 520f), new Vector2(x, f.P1.Y), 0f, Ouro * 0.4f, 14, 0.5f);
                w.Tipo = 83;
            }
        }
        foreach (Bala b in f.Balas.ToArray())
            if (b.Tipo == 83 && b.Vida <= 1)
            {
                b.Viva = false;
                Feixe(f, b.Ini, b.Pos, 22f, Ouro, 14, 1.3f);
                Vfx.Estouro(b.Pos, Ouro, 24f, 6, false);
            }
        if (t == 34 || t == 60 || t == 86) { Som(f, 3, 0.45f, 0.2f); Tremor(f, 2f); }
    }

    static Vector2 Jurado(Fan f, int i) => f.Alvo + new Vector2(-210f + i * 140f, -240f + i % 2 * 30f);

    static void JuizJuri(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 128; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t == 18)
            for (int i = 0; i < 4; i++)
            {
                Bala j = Orbe(f, Jurado(f, i), Vector2.Zero, Porcelana, 1.6f, 0f, 92);
                j.Parada = true;
                Vfx.Estouro(Jurado(f, i), Porcelana, 30f, 8);
            }
        for (int i = 0; i < 4; i++)
        {
            if (t != 40 + i * 10 && t != 92) continue;
            Vector2 j = Jurado(f, i);
            Feixe(f, j, j + (AlvoVivo(f) - j).SafeNormalize(Vector2.UnitY) * 520f, 16f, Ouro, 10, 1f);
            Vfx.Estouro(j, Ouro, 20f, 5, false);
            if (t != 92) Som(f, 2, 0.4f, 0.1f * i);
        }
        if (t == 92) { Som(f, 3, 0.8f); Golpe(f, f.Alvo, 100f, 3); Tremor(f, 3f); }
    }

    static void JuizAco(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 120; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        for (int k = 0; k < 3; k++)
        {
            int dt = t - (20 + k * 22);
            if (dt < 0 || dt >= 8) continue;
            float a0 = (f.Alvo - f.Pos).ToRotation();
            float a = a0 + (k % 2 == 0 ? 1f : -1f) * MathHelper.Lerp(-0.7f, 0.7f, dt / 7f);
            Manter(ref f.Ref, f, f.Pos, f.Pos + a.ToRotationVector2() * 380f, 22f, Porcelana, 1.4f);
            if (dt == 0) Som(f, 2, 0.6f, 0.1f * k);
            if (dt == 4)
            {
                Vector2 mao = f.Pos + a0.ToRotationVector2() * f.Hc * 0.3f;
                Leque(f, mao, f.Alvo - mao, 3, 0.5f, 14f, 128 + k, 1.3f, 13f, 46);
            }
        }
    }

    static void JuizTiro(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 90; f.Duracao = 120; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        int k = t == 20 ? 0 : t == 32 ? 1 : t == 44 ? 2 : t == 56 ? 3 : -1;
        if (k >= 0)
        {
            Vector2 mao = f.Pos + new Vector2(f.Lado * f.Hc * 0.3f, -f.Hc * 0.05f);
            Leque(f, mao, f.Alvo - mao, 7, 0.7f, 8f, 284 + k % 2, 1.3f, 13f, 60, 84);
            Som(f, 2, 0.4f, 0.1f * k);
        }
        // as flechas aceleram
        foreach (Bala b in f.Balas)
            if (b.Tipo == 84 && b.Vel.Length() < 22f) b.Vel *= 1.06f;
    }

    static void JuizMagia(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 124; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        int k = t == 20 ? 0 : t == 34 ? 1 : t == 48 ? 2 : t == 62 ? 3 : -1;
        if (k < 0) return;
        // os pratos da balança atiram três orbes roxos cada, que fazem curva
        for (int p = -1; p <= 1; p += 2)
        {
            Vector2 prato = f.Pos + new Vector2(p * f.Hc * 0.4f, -f.Hc * 0.2f);
            for (int i = -1; i <= 1; i++)
                Orbe(f, prato, (f.Alvo - prato).SafeNormalize(Vector2.UnitY).RotatedBy(i * 0.6f) * 7.5f, new Color(190, 120, 255), 1.3f, 15f, 70, 0.05f);
            Vfx.Estouro(prato, new Color(190, 120, 255), 20f, 5, false);
        }
        Som(f, 2, 0.45f, 0.15f * k);
    }

    static void JuizServos(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 130; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        int k = t == 20 ? 0 : t == 40 ? 1 : t == 60 ? 2 : -1;
        if (k >= 0)
        {
            Som(f, 2, 0.45f, 0.1f * k);
            for (int i = 0; i < 8; i++)
            {
                Bala b = Tiro(f, f.Pos, (k * 0.2f + i * MathHelper.TwoPi / 8f).ToRotationVector2() * 7f, 97 + (i + k) % 7, 1.3f, 14f, 90, 85);
                b.Arrasto = 0.9f;
            }
        }
        foreach (Bala b in f.Balas)
            if (b.Tipo == 85 && b.Q >= 22)
            {
                // pararam no ar: agora partem atrás dos inimigos
                NPC n = Perto(b.Pos, 600f);
                b.Tipo = 86; b.Arrasto = 1f; b.K = 0.06f;
                b.Vel = ((n.IsNull ? f.Alvo : n.Center) - b.Pos).SafeNormalize(Vector2.UnitY) * 11f;
            }
    }

    // ---------------------------------------------------------------- Tecelã Sem Rosto
    static void TeceloaApagar(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 110; f.Duracao = 130; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        for (int k = 0; k < 3; k++)
        {
            int dt = t - (16 + k * 28);
            if (dt < 0 || dt > 22) continue;
            if (dt == 0)
            {
                // o quadro é marcado em ouro
                f.P1 = AlvoVivo(f) + new Vector2((k - 1) * 40f, 0f);
                Vector2 c = f.P1;
                const float h = 90f;
                Vector2 a = c + new Vector2(-h, -h), b = c + new Vector2(h, -h), d = c + new Vector2(h, h), e = c + new Vector2(-h, h);
                Fio(f, a, b, 0f, Ouro, 20, 0.8f);
                Fio(f, b, d, 0f, Ouro, 20, 0.8f);
                Fio(f, d, e, 0f, Ouro, 20, 0.8f);
                Fio(f, e, a, 0f, Ouro, 20, 0.8f);
                Som(f, 2, 0.4f, 0.1f * k);
            }
            if (dt != 20) continue;
            // some em preto, e quem estiver dentro some junto
            Golpe(f, f.P1, 105f, 4);
            for (int i = 0; i < 14; i++)
                Vfx.Soltar(Vfx.PFumacaEscura, f.P1 + Main.rand.NextVector2Circular(90f, 90f), Main.rand.NextVector2Circular(1f, 1f), new Color(10, 5, 15) * 0.8f, 60f, 36, 0.5f, 0.95f);
            Vfx.Estouro(f.P1, CorVeu, 50f, 12);
            Som(f, 3, 0.6f, -0.2f);
            Tremor(f, 3f);
            // ela reaparece do outro lado
            f.Pos = f.P1 + (f.P1 - f.Pos).SafeNormalize(Vector2.UnitX) * 200f + new Vector2(0f, -60f);
            f.Lado = f.P1.X >= f.Pos.X ? 1 : -1;
            Vfx.Estouro(f.Pos, CorVeu, 30f, 8);
        }
    }

    static readonly int[] OrdemDesenho = { 0, 8, 2, 6, 1, 7, 3, 5, 4 };

    static void TeceloaDesenho(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 110; f.Duracao = 132; f.P1 = f.Alvo; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        // grade 3x3 em volta do alvo: cada casa avisa, é bordada e queima até o fim (o meio por último)
        for (int j = 0; j < 9; j++)
        {
            int dt = t - (20 + j * 8);
            if (dt != 0 && dt != 12) continue;
            int casa = OrdemDesenho[j];
            Vector2 c = f.P1 + new Vector2((casa % 3 - 1) * 84f, (casa / 3 - 1) * 84f);
            if (dt == 0) { Aviso(f, c, 40f, Ouro, 12); Som(f, 2, 0.3f, 0.05f * j); }
            else { Zona(f, c, 42f, CorVeu, Math.Max(16, 112 - t)); Vfx.Estouro(c, CorVeu, 24f, 6, false); }
        }
    }

    static void TeceloaBastidor(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 128; f.P1 = f.Alvo; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        // o aro de bordado cai no alvo
        if (t == 16) f.Ref2 = Aviso(f, f.P1 - new Vector2(0f, 300f), 130f, Ouro, 90);
        if (f.Ref2 != null && t >= 16 && t < 28) f.Ref2.Pos = Vector2.Lerp(f.P1 - new Vector2(0f, 300f), f.P1, Suave((t - 16) / 12f));
        if (t == 28) { Som(f, 2, 0.6f); Tremor(f, 3f); Vfx.Estouro(f.P1, Ouro, 40f, 10); }
        if (t >= 32 && t < 76 && (t - 32) % 4 == 0)
        {
            // a agulha costura de borda a borda dentro do aro, puxando o fio
            float a = Main.rand.NextFloat(MathHelper.TwoPi);
            Vector2 de = f.P1 + a.ToRotationVector2() * 130f, para = f.P1 - a.ToRotationVector2().RotatedBy(Main.rand.NextFloat(-0.5f, 0.5f)) * 130f;
            Bala ag = Tiro(f, de, (para - de) / 12f, 304 + t / 4 % 16, 1.4f, 14f, 12);
            Bala fio = Tiro(f, de, Vector2.Zero, -9, 0.8f, 8f, 40, 19);
            fio.Parada = true; fio.Ligada = ag; fio.Ini = de; fio.Cor = CorFio;
            if (t % 12 == 8) Som(f, 3, 0.3f, 0.2f);
        }
        foreach (Bala b in f.Balas)
            if (b.Tipo == 19 && b.Ligada != null && b.Ligada.Viva) b.Pos = b.Ligada.Pos;
    }

    // dois passos para a frente, um para trás: 0, 2, 1, 3, 2, 4 ... até 8
    static float PosPontoAtras(int n) => Math.Min(8, n % 2 == 0 ? n / 2 : (n + 3) / 2);

    static void TeceloaPontoAtras(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 128; f.A = Main.rand.NextFloat(MathHelper.Pi); }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t == 18)
            for (int i = 0; i < 3; i++)
            {
                Vector2 d = (f.A + i * MathHelper.Pi / 3f).ToRotationVector2() * 260f;
                Vector2 a = f.Alvo - d;
                Fio(f, a, f.Alvo + d, 0f, Color.White * 0.35f, 84, 0.4f);   // a linha marcada
                Bala ag = Tiro(f, a, Vector2.Zero, 306 + i * 3, 1.5f, 14f, 84, 87);
                ag.Parada = true; ag.N2 = i; ag.Rot = d.ToRotation();
                Bala fio = Tiro(f, a, Vector2.Zero, -9, 0.9f, 8f, 84, 19);
                fio.Parada = true; fio.Ini = a; fio.Cor = CorFio;
                ag.Ligada = fio;
            }
        if (t < 20) return;
        float tt = (t - 20) / 4f;   // um passo a cada 4 ticks
        int n = Math.Min(16, (int)tt);
        float u = MathHelper.Lerp(PosPontoAtras(n), PosPontoAtras(Math.Min(16, n + 1)), Suave(tt - n)) / 8f;
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo != 87) continue;
            Vector2 d = (f.A + b.N2 * MathHelper.Pi / 3f).ToRotationVector2() * 260f;
            Vector2 a = f.Alvo - d;
            b.Pos = Vector2.Lerp(a, f.Alvo + d, u);
            // o fio fica até o ponto mais longe que a agulha já chegou
            if (b.Ligada != null && Vector2.DistanceSquared(a, b.Pos) > Vector2.DistanceSquared(a, b.Ligada.Pos)) b.Ligada.Pos = b.Pos;
        }
        if (t % 8 == 0 && n < 16) Som(f, 2, 0.25f, 0.2f);
    }

    static void TeceloaDesfazer(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 128; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 20 && t < 92 && t % 3 == 0)
        {
            f.A += 0.27f;
            for (int s = 0; s < 2; s++) Tiro(f, f.Pos, (f.A + s * MathHelper.Pi).ToRotationVector2() * 7f, 304 + (t / 3 + s * 8) % 16, 1.2f, 12f, 60);
        }
        if (t == 36 || t == 60 || t == 84)
        {
            Som(f, 2, 0.5f, 0.1f);
            for (int i = 0; i < 12; i++)
            {
                Bala b = Tiro(f, f.Pos, (i * MathHelper.TwoPi / 12f + t).ToRotationVector2() * 8f, 312 + i % 8, 1.3f, 13f, 90, 88);
                b.Arrasto = 0.88f;
            }
        }
        foreach (Bala b in f.Balas)
            if (b.Tipo == 88 && b.Q >= 20)
            {
                NPC n = Perto(b.Pos, 600f);
                b.Tipo = 89; b.Arrasto = 1f; b.K = 0.05f;
                b.Vel = ((n.IsNull ? f.Alvo : n.Center) - b.Pos).SafeNormalize(Vector2.UnitY) * 10f;
            }
    }

    static void TeceloaPuxar(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 128; }
        Vector2 mao = f.Pos + new Vector2(f.Lado * f.Hc * 0.3f, 0f);
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 16 && t < 96)
        {
            NPC n = Perto(f.Alvo, 700f);
            Puxar(f, mao + new Vector2(f.Lado * 120f, 0f), 520f, 6f);
            if (!n.IsNull) Manter(ref f.Ref, f, mao, n.Center, 8f, CorFio, 1f, -9);
            if (t % 3 == 0) Vfx.Soltar(Vfx.PFumacaEscura, mao, Main.rand.NextVector2Circular(2f, 2f), new Color(40, 20, 60) * 0.6f, 30f, 20);
        }
        if (t >= 24 && t < 96 && (t - 24) % 10 == 0)
        {
            // agulhas caem em fileiras, deslocadas a cada fileira
            int k = (t - 24) / 10;
            for (int i = -5; i <= 5; i++)
                Tiro(f, new Vector2(f.Alvo.X + i * 60f + k % 2 * 30f, f.Alvo.Y - 520f), new Vector2(0f, 13f), 304 + (i + 5) % 16, 1.2f, 12f, 70);
            Som(f, 2, 0.3f, 0.05f * k);
        }
    }

    static void TeceloaAgulhasVivas(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 130; f.A = Main.rand.NextFloat(MathHelper.TwoPi); f.P1 = f.Alvo; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t == 16)
            for (int i = 0; i < 6; i++)
            {
                Bala b = Tiro(f, f.Pos, Vector2.Zero, 304 + i * 2, 1.5f, 14f, 140, 90);
                b.Parada = true; b.N2 = i;
            }
        NPC n = Perto(f.P1, 600f);
        if (!n.IsNull) f.P1 = Vector2.Lerp(f.P1, n.Center, 0.1f);
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo != 90) continue;
            int bote = 40 + b.N2 * 9;
            if (t >= bote - 5 && t < bote) b.Pos -= b.Rot.ToRotationVector2() * 3f;   // trava a mira e recua um pouco
            else
            {
                // ronda em volta do alvo, de ponta para ele
                Vector2 lugar = f.P1 + (f.A + b.N2 * MathHelper.TwoPi / 6f + t * 0.05f).ToRotationVector2() * 170f;
                b.Pos = Vector2.Lerp(b.Pos, lugar, 0.2f);
                b.Rot = (f.P1 - b.Pos).ToRotation();
            }
            if (t != bote) continue;
            b.Tipo = 91; b.Parada = false; b.Vida = 30;
            b.Vel = b.Rot.ToRotationVector2() * 18f;
            Som(f, 2, 0.35f, 0.1f * b.N2);
        }
    }

    // ---------------------------------------------------------------- Primeiro Fio
    static void PrimeiroLancadeira(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 124; f.N = Main.rand.NextBool() ? 1 : -1; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 14 && t < 24) Vfx.Carga(f.Pos, Ouro, 60f, 2);
        for (int k = 0; k < 3; k++)
        {
            int dt = t - (24 + k * 24);
            if (dt < 0 || dt >= 20) continue;
            float a = (f.Alvo - f.Pos).ToRotation() + (k % 2 == 0 ? 1 : -1) * f.N * MathHelper.Lerp(-0.7f, 0.7f, dt / 19f);
            Manter(ref f.Ref, f, f.Pos, f.Pos + a.ToRotationVector2() * 720f, 22f, Ouro, 1.6f);
            if (dt == 0) Som(f, 2, 0.6f, 0.1f * k);
            if (dt % 3 == 0) Faiscas(f.Pos + a.ToRotationVector2() * Main.rand.NextFloat(100f, 700f), Ouro, 2, 4f);
        }
    }

    static void PrimeiroCorte(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 128; }
        if (t == 10) { Ataca(f, true); Som(f, 1); }
        for (int k = 0; k < 3; k++)
        {
            int dt = t - (14 + k * 26);
            if (dt < 0 || dt >= 26) continue;
            if (dt == 0)
            {
                f.P3 = f.Pos;
                Vector2 d = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2() * 300f;
                f.P1 = f.Alvo + d;
                f.P2 = f.Alvo - d;
            }
            if (dt < 8) f.Pos = Vector2.Lerp(f.P3, f.P1, Suave(dt / 8f));   // vai até o ponto
            if (dt == 8) { Fio(f, f.P1, f.P2, 0f, Ouro * 0.5f, 8, 0.5f); Som(f, 2, 0.4f, 0.1f * k); }   // mira
            if (dt < 14 || dt >= 22) continue;
            Vector2 antes = f.Pos;
            f.Pos = Vector2.Lerp(f.P1, f.P2, (dt - 13) / 8f);
            f.Lado = f.P2.X >= f.P1.X ? 1 : -1;
            Linha(f, antes, f.Pos, f.Hc * 0.3f);
            // o rastro fica no ar e estoura um instante depois
            Bala m = Orbe(f, f.Pos, Vector2.Zero, Ouro, 0.6f, 0f, 14);
            m.Parada = true; m.Tipo = 92; m.Rot = (f.P2 - f.P1).ToRotation();
        }
        foreach (Bala b in f.Balas.ToArray())
            if (b.Tipo == 92 && b.Vida <= 1)
            {
                b.Viva = false;
                Golpe(f, b.Pos, 40f, 3);
                Vector2 lado = (b.Rot + MathHelper.PiOver2).ToRotationVector2();
                for (int s = -1; s <= 1; s += 2) Tiro(f, b.Pos, lado * s * 9f, 304 + Main.rand.Next(16), 1.2f, 12f, 30);
                Vfx.Estouro(b.Pos, Ouro, 16f, 4, false);
            }
    }

    static readonly float[] OffTrama = { -110f, 110f, 110f, -110f, -40f, 40f, 40f, -40f };

    static void PrimeiroTrama(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 124; f.P1 = f.Alvo; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t < 20 || t >= 84 || (t - 20) % 8 != 0) return;
        // a cada batida mais um fio da grade em volta do alvo, alternando deitado e em pé
        int k = (t - 20) / 8;
        bool deitado = k % 2 == 0;
        Vector2 c = f.P1;
        Vector2 a = deitado ? new Vector2(c.X - 300f, c.Y + OffTrama[k]) : new Vector2(c.X + OffTrama[k], c.Y - 300f);
        Vector2 b = deitado ? new Vector2(c.X + 300f, c.Y + OffTrama[k]) : new Vector2(c.X + OffTrama[k], c.Y + 300f);
        Fio(f, a, b, 10f, Ouro, 104 - t, 1.2f);
        Faiscas(Vector2.Lerp(a, b, 0.5f), Ouro, 4, 4f);
        Som(f, 2, 0.35f, 0.05f * k);
    }

    static void PrimeiroTeia(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 108; f.Duracao = 128; f.A = (f.Alvo - f.Pos).ToRotation(); }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t < 20 || t >= 100) return;
        int batida = (t - 20) / 20;
        f.A += (batida % 2 == 0 ? 1f : -1f) * 0.04f;
        for (int i = 0; i < 6; i++) Linha(f, f.Pos, f.Pos + (f.A + i * MathHelper.TwoPi / 6f).ToRotationVector2() * 360f, 12f);
        if ((t - 20) % 20 == 0) Som(f, 2, 0.4f, 0.1f * batida);
    }

    static void PrimeiroCadeia(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 124; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 18 && t < 68 && (t - 18) % 10 == 0)
        {
            Vector2 p = AlvoVivo(f);
            Bala m = Tiro(f, p, Vector2.Zero, 328 + t / 10 % 8, 1.6f, 0f, 14, 93);
            m.Parada = true;
            Aviso(f, p, 50f, Ouro, 14);
            Som(f, 2, 0.35f, 0.1f * ((t - 18) / 10));
        }
        foreach (Bala b in f.Balas.ToArray())
            if (b.Tipo == 93 && b.Vida <= 1)
            {
                // o nó estoura em cruz
                b.Viva = false;
                Golpe(f, b.Pos, 60f, 3);
                for (int i = 0; i < 4; i++) Feixe(f, b.Pos, b.Pos + (i * MathHelper.PiOver2).ToRotationVector2() * 170f, 14f, Ouro, 10, 0.9f);
                Vfx.Estouro(b.Pos, Ouro, 30f, 8);
                Som(f, 3, 0.4f, 0.2f, b.Pos);
            }
    }

    static void PrimeiroNovelo(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 80; f.Duracao = 132; }
        if (t == 12) { Ataca(f); Som(f, 1); }
        if (t == 18)
        {
            Bala b = Tiro(f, f.Pos, (f.Alvo - f.Pos).SafeNormalize(Vector2.UnitY) * 9f, 328, 2.4f, 24f, 96, 94);
            b.Grav = 0.3f; b.Quica = true; b.Giro = 0.2f; b.K = 0.02f;
            f.P2 = b.Pos;
            Som(f, 2, 0.5f);
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 94) continue;
            if (b.Bateu) { Som(f, 3, 0.3f, 0.2f, b.Pos); Faiscas(b.Pos, Ouro, 4, 4f); }
            if (b.Q % 3 == 0)
            {
                Fio(f, f.P2, b.Pos, 8f, Ouro, 70, 0.9f);   // o rastro de fio fica no ar
                f.P2 = b.Pos;
            }
            if (b.Vida > 1) continue;
            Golpe(f, b.Pos, 90f, 3);
            Vfx.Estouro(b.Pos, Ouro, 50f, 12);
            AnelTiros(f, b.Pos, 8, 7f, 330, 1.2f, 12f, 40);
        }
    }

    static void PrimeiroPesponto(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 104; f.Duracao = 124; f.P3 = f.Pos; f.N = f.Lado; }
        if (t == 10) { Ataca(f, true); Som(f, 1); }
        int k = t < 56 ? 0 : 1;
        int s = k == 0 ? f.N : -f.N;
        Vector2 de = f.Alvo + new Vector2(-s * 360f, -210f), para = f.Alvo + new Vector2(s * 360f, -210f);
        int t0 = k == 0 ? 14 : 60;
        if (t < 14) { f.Pos = Vector2.Lerp(f.P3, de, Suave(t / 14f)); return; }
        if (t < t0 || t >= t0 + 40) return;
        f.Pos = Vector2.Lerp(de, para, (t - t0) / 40f);
        f.Lado = s;
        if ((t - t0) % 3 != 0) return;
        int n = (t - t0) / 3 + k * 2;   // a volta enche os vãos da ida
        if (n % 5 >= 3) return;   // pontos de três com um vão de dois
        Tiro(f, f.Pos + new Vector2(0f, 20f), new Vector2(0f, 13f), 304 + n % 16, 1.3f, 13f, 60);
        if (n % 5 == 0) Som(f, 2, 0.3f, 0.2f);
    }
}
