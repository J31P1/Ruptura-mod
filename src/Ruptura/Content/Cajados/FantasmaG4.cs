using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.ID;

namespace Ruptura.Content.Cajados;

// 0.8.0k: golpes novos da Estrela Devoradora (grimórios da Cicatriz Celeste), da Rainha Micélia e do Arauto da Cicatriz.
// Nada aqui desenha direto: o AI só cria balas e partículas (o brilho do AI é Luz, que vira partícula).
public static partial class FantasmaChefe
{
    static readonly Color CorEstrela = new(190, 130, 255), CorEsporo = new(150, 255, 120), CorCeu = new(150, 200, 255), CorFenda = new(120, 90, 220);

    static void NovosG4(List<DefG> l)
    {
        Novo(l, "estrela.engolir", 22, "Engolir e Devolver", "Swallow and Return", "abre a boca e puxa tudo; o que engoliu volta numa bola enorme que estoura em estrelas",
            "opens its mouth and pulls everything in; what it swallowed comes back as a huge ball that bursts into stars", 8, 4f, EstrelaEngolir).B(BuffID.Daybreak, 120);
        Novo(l, "estrela.cometa", 22, "Investida do Cometa", "Comet Charge", "atravessa o alvo como um cometa e larga estrelas no rastro, que depois partem atrás dos inimigos",
            "charges through the target like a comet, leaving stars in its wake that then chase enemies", 8, 4f, EstrelaCometa).Emp(9f, 3f);
        Novo(l, "estrela.erupcao", 22, "Erupção", "Eruption", "fica vermelha e cospe plasma em arco; onde ele cai o chão fica queimando",
            "turns red and spits plasma in arcs; where it lands the ground keeps burning", 10, 5f, EstrelaErupcao).B(BuffID.OnFire3, 240);
        Novo(l, "estrela.poco", 22, "Poços de Gravidade", "Gravity Wells", "três poços de gravidade em volta do alvo puxam os inimigos e curvam os estilhaços que ela solta",
            "three gravity wells around the target pull enemies in and bend the shards it fires", 8, 5f, EstrelaPoco).B(BuffID.Slow, 120);
        Novo(l, "estrela.chuva", 22, "Chuva de Estrelas", "Star Rain", "cortinas de estrelas caem em diagonal sobre o alvo, uma atrás da outra",
            "curtains of stars fall diagonally over the target, one after another", 8, 6f, EstrelaChuva).B(BuffID.Daybreak, 90);
        Novo(l, "estrela.fragmentos", 22, "Fragmentos Estelares", "Star Fragments", "fragmentos orbitam a estrela numa roda que abre e depois mergulham no alvo e estouram",
            "fragments orbit the star in a widening ring, then dive at the target and burst", 8, 4f, EstrelaFragmentos).B(BuffID.OnFire3, 180);

        Novo(l, "micelia.chapeus", 15, "Chuva de Chapéus", "Cap Fall", "cogumelos gigantes despencam do céu no alvo e onde caem nasce micélio que fere",
            "giant mushrooms plummet onto the target, and mycelium that hurts grows where they land", 10, 5f, MiceliaChapeus).B(BuffID.Poisoned, 300);
        Novo(l, "micelia.bomba", 15, "Saco de Esporos", "Spore Sac", "incha o saco de esporos até brilhar e explode: anel duplo, esporos que perseguem e nuvens",
            "swells its spore sac until it glows, then explodes: a double ring, chasing spores and clouds", 8, 5f, MiceliaBomba).B(BuffID.Poisoned, 300).B2(BuffID.Confused, 90);
        Novo(l, "micelia.bufa", 15, "Bufa-de-lobo", "Puffball", "incha e quica até o alvo; cada pulo solta uma baforada de esporos e deixa micélio",
            "swells up and bounces to the target; each hop puffs out spores and leaves mycelium", 10, 5f, MiceliaBufa).Emp(7f, 5f);
        Novo(l, "micelia.miasma", 15, "Miasma", "Miasma", "o chapéu despeja uma fumaça venenosa que rola pelo chão para os dois lados, fica parada e solta esporos",
            "its cap pours poison smoke that rolls along the ground both ways, lingers and releases spores", 12, 6f, MiceliaMiasma).B(BuffID.Poisoned, 420).B2(BuffID.Venom, 120);
        Novo(l, "micelia.raizes", 15, "Raízes em Fila", "Root Line", "raízes de micélio correm pelo chão dos dois lados até o alvo, furando a terra uma atrás da outra",
            "mycelium roots race along the ground from both sides to the target, bursting from the earth one after another", 8, 4f, MiceliaRaizes).Sobe(9f);

        Novo(l, "arauto.muda", 16, "Muda", "Molt", "passa rente por cima do alvo soltando penas que se cravam no chão e depois disparam para cima, uma atrás da outra",
            "sweeps low over the target dropping feathers that stick in the ground, then shoot upward one after another", 8, 5f, ArautoMuda).B(BuffID.Bleeding, 300);
        Novo(l, "arauto.rasante", 16, "Rasante de Abutre", "Vulture Swoop", "desce em U passando pelo alvo duas vezes; no fundo da curva solta penas em roda e abre uma fenda que puxa",
            "dives in a U through the target twice; at the bottom it sheds a ring of feathers and opens a pulling rift", 8, 4f, ArautoRasante).Emp(8f, 3f);
        Novo(l, "arauto.costura", 16, "Costura Rompida", "Torn Seam", "duas fendas ligadas por um fio: as penas que entram na da frente saem pela de trás do alvo",
            "two rifts joined by a thread: feathers that enter the front one come out behind the target", 8, 5f, ArautoCostura).B(BuffID.Bleeding, 240);
        Novo(l, "arauto.travessia", 16, "Travessia", "Crossing", "some numa fenda e sai por outra do outro lado do alvo, cortando em arco, duas vezes",
            "vanishes into a rift and comes out of another on the far side of the target, slashing in an arc, twice", 8, 3f, ArautoTravessia).Emp(10f, 4f);
        Novo(l, "arauto.fendas", 16, "Fendas no Céu", "Sky Rifts", "três fendas em volta do alvo puxam os inimigos e cospem lascas de céu",
            "three rifts around the target pull enemies in and spit shards of sky", 8, 5f, ArautoFendas).B(BuffID.Slow, 120);
    }

    // ---------------------------------------------------------------- Estrela Devoradora
    static Vector2 BocaEstrela(Fan f) => f.Pos + f.Mira * f.Hc * 0.36f;

    // o corpo inteiro gira para a boca apontar para `dir` (como o chefe: o desenho nunca espelha)
    static void VirarEstrela(Fan f, Vector2 dir)
    {
        f.Mira = dir.SafeNormalize(f.Mira);
        f.Ang = f.Mira.ToRotation();
        f.Perp = f.Mira.RotatedBy(MathHelper.PiOver2);
        f.Rot = MathHelper.WrapAngle(f.Ang - (f.Lado > 0 ? 0f : MathHelper.Pi));
    }

    static void EstrelaEngolir(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 132; VirarEstrela(f, f.Alvo - f.Pos); }
        Vector2 boca = BocaEstrela(f);
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 14 && t < 62)
        {
            Puxar(f, boca, 400f, 7f);
            Area(f, boca, 44f);
            if (t % 3 == 0)
            {
                Vector2 de = boca + Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(220f, 380f);
                Tiro(f, de, (boca - de) / 18f, 200 + t % 8, 1f, 0f, 18, 30);
                f.N++;
            }
            Luz(boca, CorEstrela, 26f + f.N * 2f, 0.5f);
            if (t % 10 == 0) Som(f, 2, 0.3f, 0.3f);
        }
        if (t == 66)
        {
            Som(f, 3, 0.8f, -0.3f);
            Tremor(f, 5f);
            Vector2 dir = (f.Alvo - boca).SafeNormalize(f.Mira);
            Bala b = Tiro(f, boca, dir * 10f, 192 + Main.rand.Next(8), 2.4f + f.N * 0.07f, 30f + f.N * 1.2f, 70, 31);
            b.Giro = 0.12f;
            b.Cor = new Color(255, 220, 255);
            Vfx.Estouro(boca, CorEstrela, 60f, 14);
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 31) continue;
            if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PEstrela, b.Pos, -b.Vel * 0.2f + Main.rand.NextVector2Circular(2f, 2f), CorEstrela, 12f, 24);
            if (Vector2.Distance(b.Pos, f.Alvo) > 34f && b.Vida > 2 && !Solido(b.Pos)) continue;
            b.Viva = false;
            Golpe(f, b.Pos, 150f + f.N * 3f, 4);
            Vfx.Estouro(b.Pos, Color.White, 90f, 20);
            Vfx.Choque(b.Pos, CorEstrela, 220f, 24, 2);
            Tremor(f, 6f);
            Som(f, 3, 0.7f, 0.1f, b.Pos);
            AnelTiros(f, b.Pos, 12, 9f, 200, 1.2f, 14f, 34);
        }
    }

    static void EstrelaCometa(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 96; f.Duracao = 126;
            f.P1 = f.Pos;
            Vector2 dir = (f.Alvo - f.Pos).SafeNormalize(f.Mira);
            f.P2 = f.Alvo + dir * 300f;
            VirarEstrela(f, dir);
        }
        if (t == 12) { Ataca(f); Som(f, 1); }
        if (t >= 12 && t < 22) Vfx.Carga(f.Pos, Vfx.Fogo, 70f, 2);
        if (t >= 22 && t < 44)
        {
            if (t == 22) { Som(f, 2, 0.7f); Tremor(f, 3f); }
            Vector2 antes = f.Pos;
            f.Pos = Vector2.Lerp(f.P1, f.P2, Suave((t - 22) / 22f));
            Linha(f, antes, f.Pos, f.Hc * 0.36f);
            Vfx.Labareda(f.Pos, (antes - f.Pos) * 0.3f, Vfx.Fogo, 40f, 2);
            if (t % 2 == 0)
            {
                Bala b = Tiro(f, f.Pos + Main.rand.NextVector2Circular(20f, 20f), Vector2.Zero, 200 + f.N % 8, 1.2f, 14f, 100, 32);
                b.Parada = true;
                b.N2 = f.N++;
            }
        }
        if (t >= 56 && t < 80 && (t - 56) % 2 == 0)
        {
            int k = (t - 56) / 2;
            foreach (Bala b in f.Balas)
                if (b.Tipo == 32 && b.N2 == k)
                {
                    b.Parada = false; b.Tipo = 33; b.Vida = 60; b.K = 0.06f;
                    b.Vel = (f.Alvo - b.Pos).SafeNormalize(Vector2.UnitY) * 12f;
                    Vfx.Estouro(b.Pos, CorEstrela, 16f, 4, false);
                }
            if (k % 3 == 0 && k < f.N) Som(f, 3, 0.35f, 0.3f);
        }
    }

    static void EstrelaErupcao(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 90; f.Duracao = 150; VirarEstrela(f, f.Alvo - f.Pos); }
        Vector2 boca = BocaEstrela(f);
        if (t == 12) { Ataca(f, true); Som(f, 1, 0.6f, -0.2f); }
        if (t >= 12 && t < 70 && t % 2 == 0) Luz(f.Pos, Vfx.Fogo, f.Hc * 0.5f, 0.25f);
        if (t >= 18 && t < 66 && (t - 18) % 8 == 0)
        {
            int k = (t - 18) / 8;
            float dx = ((k * 5) % 6 - 2.5f) * 70f;
            Vector2 para = NoChao(f.Alvo + new Vector2(dx, 0f));
            Bala b = Tiro(f, boca, Arco(boca, para, 32f, 0.3f), 192 + k, 1.9f, 22f, 60, 34);
            b.Grav = 0.3f; b.Ini = para; b.Cor = new Color(255, 160, 140);
            Aviso(f, para - new Vector2(0f, 8f), 60f, Vfx.Fogo, 34);
            Som(f, 2, 0.45f, 0.1f * k);
            Vfx.Labareda(boca, (para - boca).SafeNormalize(Vector2.Zero) * 5f, Vfx.Fogo, 30f, 3);
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 34) continue;
            if (Main.rand.NextBool(2)) Vfx.Labareda(b.Pos, -b.Vel * 0.1f, Vfx.Fogo, 22f);
            bool bateu = b.Q > 8 && Solido(b.Pos);
            if (b.Q < 32 && !bateu) continue;
            b.Viva = false;
            Vector2 c = bateu ? new Vector2(b.Pos.X, Chao(b.Pos)) : b.Ini;
            Golpe(f, c - new Vector2(0f, 20f), 70f, 3);
            Vfx.Estouro(c, Vfx.Fogo, 50f, 12);
            Tremor(f, 2f);
            for (int i = -1; i <= 1; i++) Fogo(f, c + new Vector2(i * 34f, -10f), Vfx.Fogo, 140, 1.3f);
        }
    }

    static void EstrelaPoco(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 104; f.Duracao = 132;
            VirarEstrela(f, f.Alvo - f.Pos);
            f.A = Main.rand.NextFloat(MathHelper.TwoPi);
            f.Pts = new Vector2[3];
            for (int i = 0; i < 3; i++) f.Pts[i] = f.Alvo + (f.A + i * MathHelper.TwoPi / 3f).ToRotationVector2() * 150f;
        }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t == 16)
            for (int i = 0; i < 3; i++)
            {
                Zona(f, f.Pts[i], 40f, CorFenda, 84);
                Vfx.Estouro(f.Pts[i], CorEstrela, 30f, 8);
            }
        if (t >= 16 && t < 100)
            for (int i = 0; i < 3; i++)
            {
                Puxar(f, f.Pts[i], 260f, 5f);
                if (Main.rand.NextBool(2))
                {
                    Vector2 de = f.Pts[i] + Main.rand.NextVector2CircularEdge(1f, 1f) * 110f;
                    Vfx.Soltar(Vfx.PEstrela, de, (f.Pts[i] - de).RotatedBy(0.8f) / 14f, CorEstrela, 9f, 16, 0f, 1f);
                }
            }
        if (t >= 24 && t < 92 && t % 6 == 0)
        {
            Vector2 boca = BocaEstrela(f);
            float a = (f.Alvo - boca).ToRotation() + Main.rand.NextFloat(-0.6f, 0.6f);
            Tiro(f, boca, a.ToRotationVector2() * 9f, 200 + t % 8, 1.2f, 13f, 80, 52);
            if (t % 18 == 0) Som(f, 2, 0.35f, 0.3f);
        }
        if (f.Pts != null)
            foreach (Bala b in f.Balas)
            {
                if (b.Tipo != 52) continue;
                // o estilhaço faz curva para o poço mais perto
                Vector2 c = f.Pts[0];
                float melhor = float.MaxValue;
                for (int i = 0; i < 3; i++)
                {
                    float d = Vector2.DistanceSquared(b.Pos, f.Pts[i]);
                    if (d < melhor) { melhor = d; c = f.Pts[i]; }
                }
                b.Vel += (c - b.Pos).SafeNormalize(Vector2.Zero) * 0.45f;
                if (b.Vel.Length() > 12f) b.Vel = b.Vel.SafeNormalize(Vector2.Zero) * 12f;
            }
        if (t == 100)
        {
            Som(f, 3, 0.8f);
            Tremor(f, 5f);
            for (int i = 0; i < 3; i++)
            {
                Golpe(f, f.Pts[i], 120f, 4);
                Vfx.Estouro(f.Pts[i], Color.White, 70f, 14);
                Onda(f, f.Pts[i], 160f, CorEstrela, 14);
            }
        }
    }

    static void EstrelaChuva(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 96; f.Duracao = 130; VirarEstrela(f, f.Alvo - f.Pos); f.N = f.Lado; }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 14 && t < 30) Vfx.Carga(BocaEstrela(f), CorEstrela, 60f, 2);
        if (t >= 24 && t < 96 && (t - 24) % 9 == 0)
        {
            int k = (t - 24) / 9;
            float desloca = (k % 2) * 35f;
            Vector2 vel = new Vector2(f.N * 5f, 13f);
            // a cortina nasce recuada: a diagonal a leva até em cima do alvo
            for (int i = -6; i <= 6; i++)
                Tiro(f, new Vector2(f.Alvo.X + i * 70f + desloca - f.N * 220f, f.Alvo.Y - 560f), vel, 200 + (i + 6) % 8, 1.2f, 13f, 80);
            Som(f, 2, 0.3f, 0.2f + 0.05f * k);
        }
    }

    static void EstrelaFragmentos(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 130; VirarEstrela(f, f.Alvo - f.Pos); }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t == 16)
            for (int i = 0; i < 8; i++)
            {
                Bala b = Tiro(f, f.Pos, Vector2.Zero, 200 + i, 1.7f, 16f, 140, 53);
                b.Parada = true; b.N2 = i; b.Cor = new Color(230, 200, 255);
            }
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo != 53) continue;
            float raio = 50f + Math.Min(120f, (t - 16) * 3f);
            float a = b.N2 * MathHelper.TwoPi / 8f + t * 0.1f;
            b.Pos = f.Pos + a.ToRotationVector2() * raio;
            b.Rot = a + MathHelper.PiOver2;
            if (t < 60 + b.N2 * 4) continue;
            b.Tipo = 54; b.Parada = false; b.Vida = 50; b.K = 0.08f;
            b.Vel = (f.Alvo - b.Pos).SafeNormalize(Vector2.UnitY) * 14f;
            Vfx.Estouro(b.Pos, CorEstrela, 14f, 4, false);
            if (b.N2 % 2 == 0) Som(f, 2, 0.4f, 0.1f * b.N2);
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 54) continue;
            NPC n = Perto(b.Pos, 40f);
            if (n.IsNull && b.Vida > 2 && Vector2.Distance(b.Pos, f.Alvo) > 26f) continue;
            b.Viva = false;
            Golpe(f, b.Pos, 70f, 3);
            Vfx.Estouro(b.Pos, CorEstrela, 50f, 10);
            Tremor(f, 1.5f);
        }
    }

    // ---------------------------------------------------------------- Rainha Micélia
    static int Cogumelo(int i) => (i % 2 == 0 ? 228 : 236) + i / 2 % 4;

    static void MiceliaChapeus(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 80; f.Duracao = 140; }
        if (t == 12) { Ataca(f); Som(f, 1); }
        if (t >= 18 && t < 58 && (t - 18) % 8 == 0)
        {
            int k = (t - 18) / 8;
            float dx = (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 95f;
            Vector2 chao = NoChao(f.Alvo + new Vector2(dx, 0f));
            Aviso(f, chao - new Vector2(0f, 10f), 70f, CorEsporo, 40);
            Bala b = Tiro(f, new Vector2(chao.X, chao.Y - 620f), new Vector2(0f, 8f), Cogumelo(k), 2.8f, 32f, 90, 50);
            b.Grav = 0.55f; b.Ini = chao;
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 50 || b.Pos.Y < b.Ini.Y - 24f) continue;
            b.Viva = false;
            Vector2 c = b.Ini;
            Golpe(f, c - new Vector2(0f, 30f), 80f, 3);
            Vfx.Estouro(c - new Vector2(0f, 16f), CorEsporo, 50f, 10);
            Poeira(c, new Color(110, 160, 90), 6, 60f);
            Tremor(f, 3f);
            Som(f, 2, 0.5f, 0f, c);
            Zona(f, c - new Vector2(0f, 8f), 46f, CorEsporo, 100);
            for (int i = 0; i < 4; i++)
            {
                Bala s = Tiro(f, c - new Vector2(0f, 20f), new Vector2(Main.rand.NextFloat(-3f, 3f), -Main.rand.NextFloat(3f, 6f)), 216 + i, 1.1f, 12f, 60);
                s.Grav = 0.12f;
            }
        }
    }

    static void MiceliaBomba(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 76; f.Duracao = 120; f.P1 = f.Pos; f.P2 = f.Alvo + new Vector2(0f, -110f); }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t >= 12 && t < 40) f.Pos = Vector2.Lerp(f.P1, f.P2, Suave((t - 12) / 28f));
        if (t >= 14 && t < 58)
        {
            float k = (t - 14) / 44f;
            Luz(f.Pos, CorEsporo, 30f + k * 90f, 0.3f + k * 0.5f);
            Vfx.Carga(f.Pos, CorEsporo, 60f + k * 60f, 1);
            if (t % 8 == 0) Som(f, 2, 0.25f + k * 0.3f, k);
        }
        if (t == 58)
        {
            Som(f, 3, 0.8f);
            Tremor(f, 5f);
            Golpe(f, f.Pos, 170f, 4);
            Onda(f, f.Pos, 280f, CorEsporo, 18);
            Vfx.Estouro(f.Pos, CorEsporo, 100f, 20);
            AnelTiros(f, f.Pos, 16, 8f, 216, 1.2f, 13f, 50);
            AnelTiros(f, f.Pos, 16, 5f, 220, 1.2f, 13f, 60, MathHelper.Pi / 16f);
            for (int i = 0; i < 6; i++)
            {
                Bala b = Tiro(f, f.Pos, (i * MathHelper.TwoPi / 6f).ToRotationVector2() * 6f, 219, 1.5f, 16f, 90);
                b.K = 0.06f;
            }
            for (int i = 0; i < 6; i++)
            {
                Bala n = Tiro(f, f.Pos, Main.rand.NextVector2Circular(4f, 4f), 208 + i, 2.6f, 34f, 90);
                n.Arrasto = 0.95f; n.Cresce = 0.2f; n.Cor = new Color(170, 255, 150);
            }
        }
    }

    static Vector2 PousoBufa(Fan f, int k) => NoChao(new Vector2(f.Alvo.X + f.N * (-70f + k * 85f), f.Alvo.Y));

    static void MiceliaBufa(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 108; f.Duracao = 130; f.N = f.Alvo.X >= f.Pos.X ? 1 : -1; f.P3 = f.Pe; }
        if (t == 10) { Ataca(f, true); Som(f, 1); }
        if (t < 20)
        {
            // incha antes de quicar
            Luz(f.Pos, CorEsporo, 20f + t * 3f, 0.4f);
            return;
        }
        int k = (t - 20) / 20;
        if (k > 3) return;
        float p = ((t - 20) % 20 + 1) / 20f;
        Vector2 de = k == 0 ? f.P3 : PousoBufa(f, k - 1);
        Vector2 para = PousoBufa(f, k);
        f.PorPe(Vector2.Lerp(de, para, p) + new Vector2(0f, -MathF.Sin(p * MathHelper.Pi) * 150f));
        f.Lado = f.N;
        Area(f, f.Pos, f.Hc * 0.34f);
        if (p < 1f) return;
        Tremor(f, 3f);
        Som(f, 2, 0.5f, 0.1f * k);
        Golpe(f, para - new Vector2(0f, 20f), 90f, 3);
        Onda(f, para - new Vector2(0f, 8f), 150f, CorEsporo, 14);
        Poeira(para, new Color(110, 160, 90), 6, 60f);
        Zona(f, para - new Vector2(0f, 6f), 44f, CorEsporo, 80);
        for (int i = 0; i < 5; i++)
        {
            Bala s = Tiro(f, para - new Vector2(0f, 20f), new Vector2((i - 2) * 1.6f, -Main.rand.NextFloat(4f, 6.5f)), 216 + i, 1.1f, 12f, 60);
            s.Grav = 0.12f;
        }
    }

    static void MiceliaMiasma(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 70; f.Duracao = 150; f.P1 = f.Pos; f.P2 = f.Alvo + new Vector2(0f, -160f); f.P3 = NoChao(f.Alvo); }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t < 30) f.Pos = Vector2.Lerp(f.P1, f.P2, Suave(t / 30f));
        if (t >= 14 && t < 40) Vfx.Carga(f.Pos + new Vector2(0f, -f.Hc * 0.2f), CorEsporo, 70f, 2);
        if (t >= 40 && t < 52)
        {
            // despeja: a fumaça cai do chapéu até o chão e rola para os dois lados
            for (int i = 0; i < 3; i++)
                Vfx.Soltar(Vfx.PFumaca, f.Pos + new Vector2(Main.rand.NextFloat(-20f, 20f), f.Hc * 0.3f), new Vector2(Main.rand.NextFloat(-1f, 1f), 7f),
                    new Color(120, 220, 100) * 0.5f, 40f, 24, 1.2f, 0.98f);
            if (t == 40) Som(f, 2, 0.6f, -0.2f);
            if (t % 3 == 1)
                for (int s = -1; s <= 1; s += 2)
                {
                    Bala b = Tiro(f, f.P3 - new Vector2(0f, 26f), new Vector2(s * Main.rand.NextFloat(2.5f, 5.5f), 0f), 208 + Main.rand.Next(8), 2.4f, 32f, 120, 51);
                    b.Arrasto = 0.965f; b.Cresce = 0.12f; b.Cor = new Color(150, 240, 120); b.Giro = 0.02f * s;
                }
        }
        foreach (Bala b in f.Balas.ToArray())
        {
            if (b.Tipo != 51) continue;
            float gy = ChaoY(b.Pos.X, b.Pos.Y - 30f, b.Pos.Y + 60f);
            b.Pos.Y = MathHelper.Lerp(b.Pos.Y, gy - 26f, 0.3f);
            if (Main.rand.NextBool(6))
                Vfx.Soltar(Vfx.PFumaca, b.Pos + Main.rand.NextVector2Circular(30f, 10f), new Vector2(0f, -0.6f), new Color(120, 220, 100) * 0.35f, 46f, 40, 1f, 0.97f);
            if (t >= 60 && t % 10 == 0 && Main.rand.NextBool(3))
            {
                Bala s = Tiro(f, b.Pos, new Vector2(Main.rand.NextFloat(-1f, 1f), -3.5f), 216 + Main.rand.Next(8), 1.1f, 12f, 70);
                s.K = 0.03f;
            }
        }
    }

    static void MiceliaRaizes(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 90; f.Duracao = 120; f.P1 = NoChao(f.Alvo); }
        if (t == 12) { Ataca(f); Som(f, 1); Vfx.Carga(f.Pos, CorEsporo, 60f, 3); }
        if (t >= 20 && t < 68 && (t - 20) % 4 == 0)
        {
            int k = (t - 20) / 4;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = f.P1.X + s * (520f - k * 44f);
                float y = ChaoY(x, f.P1.Y - 80f, f.P1.Y);
                Fio(f, new Vector2(x, y + 10f), new Vector2(x, y - 70f - k * 3f), 16f, new Color(130, 100, 70), 12, 5f);
                Poeira(new Vector2(x, y), new Color(110, 90, 70), 2, 14f);
                if (k % 3 == 0) Som(f, 2, 0.3f, 0.1f * k, new Vector2(x, y));
            }
        }
        if (t == 68)
        {
            Vector2 c = f.P1;
            Tremor(f, 6f);
            Som(f, 3, 0.8f);
            Fio(f, c + new Vector2(0f, 10f), c - new Vector2(0f, 240f), 34f, new Color(130, 200, 90), 20, 9f);
            Golpe(f, c - new Vector2(0f, 60f), 100f, 4);
            Vfx.Estouro(c - new Vector2(0f, 30f), CorEsporo, 70f, 16);
            for (int i = 0; i < 8; i++) Tiro(f, c - new Vector2(0f, 120f), (i * MathHelper.TwoPi / 8f).ToRotationVector2() * 6f, 216 + i, 1.2f, 12f, 50);
        }
    }

    // ---------------------------------------------------------------- Arauto da Cicatriz
    static int PenaArauto(int i) => (i % 3) switch { 0 => 242, 1 => 250, _ => 252 };

    static void ArautoMuda(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 70; f.Duracao = 132;
            f.P3 = f.Pos;
            f.P1 = f.Alvo + new Vector2(-f.Lado * 340f, -180f);
            f.P2 = f.Alvo + new Vector2(f.Lado * 340f, -180f);
        }
        if (t == 10) { Ataca(f, true); Som(f, 1); }
        if (t < 14) f.Pos = Vector2.Lerp(f.P3, f.P1, Suave(t / 14f));
        else if (t < 52)
        {
            float p = (t - 14) / 38f;
            f.Pos = Vector2.Lerp(f.P1, f.P2, p) + new Vector2(0f, MathF.Sin(p * MathHelper.Pi) * 50f);
            if (t % 3 == 0)
            {
                Vector2 de = f.Pos + new Vector2(Main.rand.NextFloat(-30f, 30f), 20f);
                Bala b = Tiro(f, de, new Vector2(0f, 13f), PenaArauto(f.N), 1.3f, 14f, 140, 40);
                b.Ini = NoChao(new Vector2(de.X, f.Alvo.Y));
                b.N2 = f.N++;
            }
            if (t % 12 == 0) Som(f, 2, 0.3f, 0.2f);
        }
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo == 40 && (b.Pos.Y >= b.Ini.Y - 8f || (b.Q > 4 && Solido(b.Pos))))
            {
                b.Tipo = 41; b.Parada = true; b.Vida = 200;
                Poeira(b.Pos, CorCeu, 1, 6f);
            }
            else if (b.Tipo == 41 && t >= 56 && t < 64) b.Pos.X += Main.rand.NextFloat(-1.5f, 1.5f);
        }
        if (t >= 64 && (t - 64) % 2 == 0)
        {
            int k = (t - 64) / 2;
            foreach (Bala b in f.Balas)
                if (b.Tipo == 41 && b.N2 == k)
                {
                    b.Tipo = 42; b.Parada = false; b.Vel = new Vector2(0f, -19f); b.Vida = 34;
                    Faiscas(b.Pos, CorCeu, 4, 3f);
                }
            if (k % 3 == 0 && k < f.N) Som(f, 3, 0.3f, 0.3f);
        }
    }

    static void ArautoRasante(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 100; f.Duracao = 124; f.P3 = f.Pos; f.N = f.Lado; f.B = -100f; }
        if (t == 10) { Ataca(f, true); Som(f, 1); }
        int passe = t < 54 ? 0 : 1;
        int t0 = passe == 0 ? 14 : 58;
        int lado = passe == 0 ? f.N : -f.N;
        if (t < 14) f.Pos = Vector2.Lerp(f.P3, f.Alvo + new Vector2(-lado * 320f, -250f), Suave(t / 14f));
        else if (t >= t0 && t < t0 + 34)
        {
            float p = (t - t0) / 34f;
            Vector2 antes = f.Pos;
            f.Pos = new Vector2(MathHelper.Lerp(f.Alvo.X - lado * 320f, f.Alvo.X + lado * 320f, p), f.Alvo.Y - 250f + MathF.Sin(p * MathHelper.Pi) * 270f);
            f.Lado = lado;
            Linha(f, antes, f.Pos, f.Hc * 0.32f);
            if (t == t0 + 17)
            {
                Som(f, 2, 0.6f);
                for (int i = 0; i < 10; i++) Tiro(f, f.Pos, (i * MathHelper.TwoPi / 10f).ToRotationVector2() * 11f, PenaArauto(i), 1.3f, 14f, 50);
                f.P1 = f.Pos + new Vector2(0f, 30f);
                f.B = t;
                Zona(f, f.P1, 34f, CorFenda, 44);
                Vfx.Estouro(f.P1, CorFenda, 40f, 10);
            }
        }
        if (t - f.B < 44f)
        {
            Puxar(f, f.P1, 300f, 6f);
            if (t % 2 == 0)
            {
                Vector2 de = f.P1 + Main.rand.NextVector2CircularEdge(1f, 1f) * 130f;
                Vfx.Soltar(Vfx.PFaisca, de, (f.P1 - de).RotatedBy(0.6f) / 12f, CorCeu, 10f, 14);
            }
        }
    }

    static void ArautoCostura(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 104; f.Duracao = 124;
            f.P1 = Vector2.Lerp(f.Pos, f.Alvo, 0.45f);
            f.P2 = f.Alvo + f.Mira * 190f;
        }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t == 16)
        {
            Zona(f, f.P1, 30f, CorFenda, 92);
            Zona(f, f.P2, 30f, CorFenda, 92);
            Fio(f, f.P1, f.P2, 0f, CorCeu, 92, 0.8f);
            Vfx.Estouro(f.P1, CorFenda, 30f, 8);
            Vfx.Estouro(f.P2, CorFenda, 30f, 8);
            Som(f, 2, 0.5f, -0.2f);
        }
        if (t >= 24 && t < 90 && t % 5 == 0)
        {
            Vector2 de = Boca(f, 0.3f, -0.1f);
            Tiro(f, de, (f.P1 - de).SafeNormalize(f.Mira) * 14f, PenaArauto(t / 5), 1.3f, 14f, 60, 43);
            if (t % 15 == 0) Som(f, 3, 0.3f, 0.3f);
        }
        foreach (Bala b in f.Balas)
        {
            if (b.Tipo != 43 || Vector2.Distance(b.Pos, f.P1) > 18f) continue;
            // entrou na fenda da frente: sai pela de trás do alvo, indo nele
            b.Tipo = 44;
            Vfx.Estouro(f.P1, CorFenda, 16f, 4, false);
            b.Pos = f.P2;
            b.Vel = (f.Alvo - f.P2).SafeNormalize(-f.Mira).RotatedBy(Main.rand.NextFloat(-0.15f, 0.15f)) * 15f;
            b.Vida = 50;
            Vfx.Estouro(f.P2, CorFenda, 16f, 4, false);
        }
    }

    static void ArautoTravessia(Fan f, int t)
    {
        if (t == 0) { f.FimCorpo = 110; f.Duracao = 128; f.N = f.Lado; }
        if (t == 10) { Ataca(f, true); Som(f, 1); }
        int k = t < 62 ? 0 : 1;
        int dt = t - (k == 0 ? 18 : 62);
        if (dt < 0) return;
        Vector2 dir = new Vector2(f.N, k == 0 ? -0.4f : 0.3f).SafeNormalize(Vector2.UnitX);
        Vector2 de = f.Alvo + dir * 250f, para = f.Alvo - dir * 250f;
        Vector2 perp = new Vector2(-dir.Y, dir.X) * (k == 0 ? 1f : -1f);
        if (dt == 0)
        {
            Zona(f, f.Pos, 36f, CorFenda, 16);
            Vfx.Estouro(f.Pos, CorFenda, 40f, 10);
            Som(f, 2, 0.5f, -0.3f);
        }
        if (dt == 4) { Zona(f, de, 36f, CorFenda, 22); Aviso(f, de, 50f, CorCeu, 12); }
        if (dt < 12) f.Alfa = Math.Min(f.Alfa, Math.Max(0f, 1f - dt / 8f));
        if (dt == 12) f.Pos = de;
        if (dt >= 12 && dt < 36)
        {
            float p = (dt - 11) / 24f;
            Vector2 antes = f.Pos;
            f.Pos = Vector2.Lerp(de, para, Suave(p)) + perp * MathF.Sin(p * MathHelper.Pi) * 70f;
            f.Lado = para.X >= de.X ? 1 : -1;
            Linha(f, antes, f.Pos, f.Hc * 0.36f);
            if (dt % 2 == 0)
            {
                Bala b = Tiro(f, f.Pos, Vector2.Zero, PenaArauto(dt / 2), 1.2f, 12f, 24);
                b.Parada = true; b.Rot = (para - de).ToRotation();
            }
            if (dt == 22) Som(f, 3, 0.6f);
        }
        if (dt == 36)
        {
            Leque(f, f.Pos, f.Alvo - f.Pos, 5, 0.8f, 12f, 244, 1.3f, 14f, 50);
            Vfx.Estouro(f.Pos, CorCeu, 30f, 8);
        }
    }

    static void ArautoFendas(Fan f, int t)
    {
        if (t == 0)
        {
            f.FimCorpo = 100; f.Duracao = 130;
            f.A = Main.rand.NextFloat(MathHelper.TwoPi);
            f.Pts = new Vector2[3];
            for (int i = 0; i < 3; i++) f.Pts[i] = f.Alvo + (f.A + i * MathHelper.TwoPi / 3f).ToRotationVector2() * 210f;
        }
        if (t == 12) { Ataca(f, true); Som(f, 1); }
        if (t == 18)
        {
            Som(f, 2, 0.5f, -0.2f);
            for (int i = 0; i < 3; i++) { Zona(f, f.Pts[i], 30f, CorFenda, 96); Vfx.Estouro(f.Pts[i], CorFenda, 36f, 8); }
        }
        if (t < 18 || t >= 114 || f.Pts == null) return;
        for (int i = 0; i < 3; i++)
        {
            Vector2 c = f.Pts[i];
            Puxar(f, c, 280f, 5f);
            if (Main.rand.NextBool(3))
            {
                Vector2 de = c + Main.rand.NextVector2CircularEdge(1f, 1f) * 120f;
                Vfx.Soltar(Vfx.PFaisca, de, (c - de).RotatedBy(0.7f) / 12f, CorCeu, 9f, 14);
            }
            if ((t - 18) % 12 == i * 4)
                Leque(f, c, (f.Alvo - c).SafeNormalize(Vector2.UnitY), 3, 0.4f, 11f, 244 + (t / 12) % 4, 1.2f, 13f, 50);
        }
        if (t % 24 == 0) Som(f, 3, 0.3f, 0.2f);
    }
}
