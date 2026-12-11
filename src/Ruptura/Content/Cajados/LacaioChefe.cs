using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Content.Gerados;
using Ruptura.Content.Miticos;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Cajados;

// Os lacaios dos cajados dos chefes. Rodam dentro do ProjServo: quando o item que chamou é um cajado de chefe,
// a IA e o desenho vêm daqui. Cada lacaio é o chefe em miniatura, desenhado da folha de animação dele, e luta
// com uma mecânica tirada da própria luta. Estado no ProjServo: SEstado, SA e SB (relógios), SP (posição ou
// ângulo), SAlvo, SVar, SCd, SGiro (meia-volta desenhada), SSeg (gomos) e SLig (inimigos presos).
public static class LacaioChefe
{
    static ProjServo S;
    static Projectile P;
    static Player Dono;
    static DefCajado D;
    static NPC Alvo;
    static int Indice, Total;
    static bool Meu;

    static NPC Npc(int i) => i >= 0 && i < Main.maxNPCs ? Main.npc[i] : default;
    static bool Vivo(NPC n) => !n.IsNull && n.active && n.life > 0;
    static bool Ok(NPC n) => !n.IsNull && n.CanBeChasedBy();

    // ================================================================== IA
    public static bool AI(ProjServo s)
    {
        Projectile pr = s.Projectile;
        DefCajado d = Cajados.DoItem((int)pr.ai[1]);
        if (d == null) return false;
        S = s; P = pr; D = d;
        Dono = Main.player[pr.owner];
        Meu = pr.owner == Main.myPlayer;
        int buff = ModContent.BuffType<BuffServos>();
        if (Dono.dead || !Dono.active) { Dono.ClearBuff(buff); return true; }
        if (Dono.HasBuff(buff)) pr.timeLeft = 2;
        if (!s.SInit)
        {
            s.SInit = true;
            s.SVar = 0; s.SA = 0f; s.SB = 0f; s.SP = pr.Center; s.SLado = Dono.direction < 0 ? -1 : 1; s.SGiro = s.SLado;
            Chegada();
        }
        s.ST++;
        if (s.SCd > 0) s.SCd--;
        pr.localAI[1]++;
        if (pr.localAI[0] > 0f) pr.localAI[0]--;

        Indice = 0; Total = 0;
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == pr.owner && q.type == pr.type && q.ai[1] == pr.ai[1])
            {
                if (q.whoAmI < pr.whoAmI) Indice++;
                Total++;
            }
        Alvo = default;
        if (Dono.HasMinionAttackTargetNPC && Main.npc[Dono.MinionAttackTargetNPC].CanBeChasedBy()) Alvo = Main.npc[Dono.MinionAttackTargetNPC];
        if (Alvo.IsNull) Alvo = Motor.MaisPerto(Dono.Center, 760f, -1);
        pr.tileCollide = d.Terrestre;
        // terrestre longe demais ou preso dentro do terreno: reaparece ao lado do dono
        bool preso = d.Terrestre && Collision.SolidCollision(pr.position, pr.width, pr.height);
        if (Vector2.Distance(pr.Center, Dono.Center) > (d.Terrestre ? 1000f : 1800f) || preso)
        {
            pr.Center = Casa();
            pr.velocity = Vector2.Zero;
            s.SEstado = 0; s.SA = 0f;
            if (s.SSeg != null) for (int i = 0; i < s.SSeg.Length; i++) s.SSeg[i] = pr.Center;
        }
        Lighting.AddLight(pr.Center, d.Cor.ToVector3() * 0.45f);
        pr.rotation = 0f;
        float vyAntes = pr.velocity.Y;

        switch (d.Num)
        {
            case 0: Ferro(); break;
            case 1: Mariposa(); break;
            case 2: Coro(); break;
            case 3: Escaravelho(); break;
            case 4: Mae(); break;
            case 5: Lanterneira(); break;
            case 6: Sineiro(); break;
            case 7: Matriarca(); break;
            case 8: Leviata(); break;
            case 9: Cavaleiro(); break;
            case 10: Espelho(); break;
            case 11: Carcereiro(); break;
            case 12: Hidra(); break;
            case 13: Ferreiro(); break;
            case 14: Chaga(); break;
            case 15: Micelia(); break;
            case 16: Arauto(); break;
            case 17: Eclipse(); break;
            case 18: Serpente(); break;
            case 19: Colosso(); break;
            case 20: Almirante(); break;
            case 21: Engrenagem(); break;
            case 22: Estrela(); break;
            case 23: Lua(); break;
            case 24: Fiandeiros(); break;
            case 25: Juiz(); break;
            case 26: Teceloa(); break;
            default: PrimeiroFio(); break;
        }

        // 0.7.2: terrestre cai com gravidade (o chão segura pelo OnTileCollide do ProjServo).
        // 0.7.3: nenhum golpe segura o terrestre no ar. A queda não é amortecida (os "velocity *= 0.9" dos golpes
        // freavam o Y e ele descia planando) e o impulso para cima tem teto, então ele pula mas não voa.
        if (d.Terrestre)
        {
            if (vyAntes > 0f && pr.velocity.Y >= 0f && pr.velocity.Y < vyAntes) pr.velocity.Y = vyAntes;
            if (pr.velocity.Y < -13f) pr.velocity.Y = -13f;
            pr.velocity.Y = Math.Min(pr.velocity.Y + 0.42f, 14f);
        }

        // 0.7.2: virada sem a meia-volta estreita. O lado só muda depois de 12 ticks querendo o outro (nada de ficar
        // virando a cada passada por cima do alvo) e a troca é um cruzamento de 4 ticks entre um desenho e o outro.
        int quer = pr.spriteDirection < 0 ? -1 : 1;
        if (quer != s.SLado) { if (++s.SVira >= 12) { s.SLado = quer; s.SVira = 0; } }
        else s.SVira = 0;
        s.SGiro = Math.Abs(s.SLado - s.SGiro) <= 0.5f ? s.SLado : s.SGiro + Math.Sign(s.SLado - s.SGiro) * 0.5f;
        return true;
    }

    // ---- utilidades
    static Vector2 Casa(float alto = 0f) =>
        Dono.Center + new Vector2(-Dono.direction * (D.Tam * 0.45f + Indice * D.Tam * 0.55f), -56f - alto + MathF.Sin(Main.GameUpdateCount / 20f + Indice) * 6f);

    static bool NoChao => P.velocity.Y == 0f || Collision.SolidCollision(P.BottomLeft, P.width, 6);

    static void Voar(Vector2 destino, float vel, float curva)
    {
        if (D.Terrestre) { Andar(destino, vel, curva); return; }
        Vector2 ate = destino - P.Center;
        float dist = ate.Length();
        P.velocity = dist > 10f ? Vector2.Lerp(P.velocity, ate / dist * Math.Min(vel, dist * 0.25f + 2f), curva) : P.velocity * 0.86f;
    }

    // 0.7.2: o terrestre só anda no eixo x até o ponto; pula parede e degrau, e pula alto se o ponto estiver bem acima
    static void Andar(Vector2 destino, float vel, float curva)
    {
        float dx = destino.X - P.Center.X;
        float quer = Math.Abs(dx) > 14f ? Math.Sign(dx) * Math.Min(vel * 0.75f, Math.Abs(dx) * 0.18f + 1.5f) : 0f;
        P.velocity.X = MathHelper.Lerp(P.velocity.X, quer, Math.Max(curva, 0.14f));
        if (!NoChao) return;
        bool parede = Math.Abs(quer) > 0.5f && Collision.SolidCollision(P.position + new Vector2(Math.Sign(quer) * 10f, -4f), P.width, P.height - 8);
        float acima = P.Bottom.Y - destino.Y;
        if (parede || (acima > 150f && Math.Abs(dx) < 260f)) P.velocity.Y = -Math.Clamp(6.5f + acima * 0.025f, 6.5f, 12.5f);
    }

    static float Lado => Dono.Center.X <= Alvo.Center.X ? -1f : 1f;
    static void Olhar(Vector2 p) => P.spriteDirection = p.X >= P.Center.X ? 1 : -1;

    static void Repouso(float alto = 0f)
    {
        Voar(Casa(alto), 10f, 0.1f);
        P.spriteDirection = Dono.direction;
        P.rotation = P.velocity.X * 0.02f;
        S.SEstado = 0;
    }

    static int Dano(float k) => Math.Max(1, (int)(P.damage * k));
    static void Atacar() => P.localAI[0] = D.Ataque.N * 3;
    static bool Atacando => P.localAI[0] > 0f;
    static float AngLerp(float a, float b, float t) => a + MathHelper.WrapAngle(b - a) * t;

    static void Ferir(NPC n, float k, float recuo = 2f)
    {
        if (!Meu || !Ok(n)) return;
        Poderes.Ferir(Dono, n, Dano(k), true, recuo);
        int db = D.Tema.Debuff;
        if (db > 0) n.AddBuff(db, 180);
    }

    static int Area(Vector2 c, float raio, float k, float recuo = 3f)
    {
        int n = 0;
        foreach (NPC v in Main.ActiveNPCs)
            if (v.CanBeChasedBy() && Vector2.Distance(v.Center, c) < raio + Math.Max(v.width, v.height) * 0.5f) { Ferir(v, k, recuo); n++; }
        return n;
    }

    static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float l = ab.LengthSquared();
        float t = l <= 0.001f ? 0f : Math.Clamp(Vector2.Dot(p - a, ab) / l, 0f, 1f);
        return Vector2.Distance(p, a + ab * t);
    }

    static int Linha(Vector2 a, Vector2 b, float largura, float k, float recuo = 1f)
    {
        int n = 0;
        foreach (NPC v in Main.ActiveNPCs)
            if (v.CanBeChasedBy() && DistSeg(v.Center, a, b) < largura + Math.Min(v.width, v.height) * 0.5f) { Ferir(v, k, recuo); n++; }
        return n;
    }

    static bool Contato(float k, int recarga, float margem = 10f, float recuo = 4f)
    {
        if (S.SCd > 0) return false;
        float r = D.Tam * 0.32f + margem;
        bool bateu = false;
        foreach (NPC n in Main.ActiveNPCs)
            if (n.CanBeChasedBy() && Vector2.Distance(n.Center, P.Center) < r + Math.Max(n.width, n.height) * 0.45f)
            {
                Ferir(n, k, recuo);
                Vfx.Estouro(n.Center, D.Cor, 12f, 4, false);
                bateu = true;
            }
        if (bateu) S.SCd = recarga;
        return bateu;
    }

    static void Tiro(Vector2 pos, Vector2 vel, float k, int bandeiras = 0, int sprite = -1)
    {
        if (!Meu) return;
        int spr = D.Tema.Projetil(sprite >= 0 ? sprite : S.ST / 5 + Indice);
        int i = Projectile.NewProjectile(P.GetSource_FromThis(), pos, vel, ModContent.ProjectileType<ProjDisparo>(), Dano(k), 2f, P.owner,
            spr, bandeiras | ProjDisparo.Efeito | ProjDisparo.DaOrigem(D.Origem), 0);
        if (i >= 0 && i < Main.maxProjectiles) Main.projectile[i].DamageType = DamageClass.Summon;
    }

    // velocidade para cair no ponto em `t` ticks com a gravidade do ProjDisparo (0,2 por tick)
    static Vector2 Arco(Vector2 de, Vector2 para, float t)
    {
        Vector2 d = para - de;
        return new Vector2(d.X / t, d.Y / t - 0.1f * t);
    }

    static int[] Lig(int n)
    {
        if (S.SLig == null || S.SLig.Length != n)
        {
            S.SLig = new int[n];
            for (int i = 0; i < n; i++) S.SLig[i] = -1;
        }
        return S.SLig;
    }

    // o inimigo mais perto de `de` que ainda não está na lista
    static int MaisPertoFora(Vector2 de, float raio, int[] lista)
    {
        float melhor = raio;
        int qual = -1;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy() || Array.IndexOf(lista, n.whoAmI) >= 0) continue;
            float dist = Vector2.Distance(n.Center, de);
            if (dist < melhor) { melhor = dist; qual = n.whoAmI; }
        }
        return qual;
    }

    // ---- sons: os do próprio chefe, mais agudos (é um chefe pequeno); a Ferromandíbula usa os sons de arma dela
    static string Golpe(int n) => D.Num switch
    {
        2 => n == 1 ? "nota" : n == 2 ? "canto_onda" : "explosao_nucleo",
        23 => n == 1 ? "acoite" : n == 2 ? "raio_peito" : "lua_cai",
        _ => "golpe" + Math.Clamp(n, 1, MaxGolpes),
    };

    static int MaxGolpes => D.Num switch { 26 or 27 => 8, 5 or 6 or 9 or 12 or 13 or 15 or 16 or 17 or 19 or 21 or 24 => 4, 4 => 4, _ => 3 };

    static void Som(string nome, Vector2 onde, float vol = 0.45f, float tom = 0.25f)
    {
        if (Main.dedServ || !Vfx.Perto(onde)) return;
        string caminho = D.Sons != null ? $"Ruptura/Assets/Sons/Chefes/{D.Sons}/{nome}"
            : "Ruptura/Assets/Sons/Armas/" + SonsItens.Pasta(D.Origem) + "/" + (nome == "golpe2" ? "melee" : "paladino");
        SoundEngine.PlaySound(new SoundStyle(caminho) { Volume = vol, Pitch = Math.Clamp(tom, -1f, 1f), PitchVariance = 0.12f, MaxInstances = 3 }, onde);
    }

    static void Chegada()
    {
        Vfx.Estouro(P.Center, D.Cor, 34f, 12);
        Vfx.Choque(P.Center, D.Cor, 90f, 24, 2);
        for (int i = 0; i < 12; i++)
            Vfx.Soltar(Vfx.PEstrela, P.Center, (i * MathHelper.TwoPi / 12f).ToRotationVector2() * 4f, Color.Lerp(D.Cor, Color.White, 0.4f), 10f, 26, -0.2f, 0.93f);
        Som(Golpe(1), P.Center, 0.5f, 0.35f);
        SonsItens.Classe("servo_erguido", P.Center, 0.6f, 0.1f);
    }

    // ================================================================== os 28 lacaios

    // 1 Ferromandíbula: toma distância e investe com a broca, atravessando tudo no caminho
    static void Ferro()
    {
        if (S.SEstado == 1)
        {
            S.SA++;
            P.velocity.X *= 0.975f;
            Olhar(P.Center + P.velocity);
            P.rotation = Math.Clamp(P.velocity.Y * 0.03f, -0.4f, 0.4f) * P.spriteDirection;
            Contato(1.1f, 10);
            if (Main.rand.NextBool(2))
                Vfx.Soltar(Vfx.PFaisca, P.Center + P.velocity.SafeNormalize(Vector2.Zero) * D.Tam * 0.4f, -P.velocity * 0.25f + Main.rand.NextVector2Circular(2f, 2f),
                    Vfx.Fogo, 9f, 14, 0f, 0.9f);
            if (S.SA > 28f) { S.SEstado = 0; S.SA = 0f; }
            return;
        }
        if (!Ok(Alvo)) { Repouso(); return; }
        Vector2 ponto = Alvo.Center + new Vector2(Lado * (150f + Indice * 20f), -30f);
        Voar(ponto, 13f, 0.12f);
        Olhar(Alvo.Center);
        P.rotation = P.velocity.X * 0.02f;
        // 0.7.3: é terrestre, então a investida é rasteira (só no eixo x, com um saltinho). Alvo voando bem acima
        // não leva investida: ele abre a mandíbula e cospe uma bola de fogo nele.
        bool alto = P.Bottom.Y - Alvo.Center.Y > 140f;
        if (++S.SA > 34f && (alto || Math.Abs(P.Center.X - ponto.X) < 70f))
        {
            S.SA = 0f;
            Atacar();
            if (alto)
            {
                Tiro(P.Center + new Vector2(P.spriteDirection * D.Tam * 0.35f, -D.Tam * 0.1f), (Alvo.Center - P.Center).SafeNormalize(Vector2.UnitX) * 12f, 0.9f, ProjDisparo.Grande);
                Som(Golpe(2), P.Center);
            }
            else
            {
                S.SEstado = 1;
                float dir = Alvo.Center.X >= P.Center.X ? 1f : -1f;
                P.velocity = new Vector2(dir * 21f, NoChao ? -2.5f : P.velocity.Y);
                Som(Golpe(1), P.Center);
                Vfx.Choque(P.Center, D.Cor, 40f, 14);
            }
        }
    }

    // 2 Mariposa: voa em volta do alvo, deixa nuvens de pó em brasa e solta fagulhas que perseguem
    static void Mariposa()
    {
        Nuvem(70f, 0.4f, Vfx.Fogo, true);
        if (!Ok(Alvo)) { Repouso(); return; }
        float ang = S.ST * 0.045f + Indice * 2f;
        Voar(Alvo.Center + new Vector2(MathF.Cos(ang) * 95f, MathF.Sin(ang * 2f) * 40f - 50f), 12f, 0.14f);
        Olhar(Alvo.Center);
        P.rotation = P.velocity.X * 0.03f;
        if (++S.SA >= 50f)
        {
            S.SA = 0f;
            Atacar();
            S.SP = Alvo.Center; S.SB = 120f;
            for (int i = 0; i < 2; i++)
                Tiro(P.Center, new Vector2(P.spriteDirection * 3f, -4f).RotatedBy(i * 0.6f - 0.3f), 0.35f, ProjDisparo.Teleguiado);
            Som(Golpe(2), P.Center);
        }
    }

    // nuvem parada em SP enquanto SB > 0: fere a cada 20 ticks (mariposa e micélia)
    static void Nuvem(float raio, float k, Color cor, bool brasas)
    {
        if (S.SB <= 0f) return;
        S.SB--;
        if ((int)S.SB % 20 == 0) Area(S.SP, raio, k, 0f);
        if (Main.rand.NextBool(2))
            Vfx.Soltar(Vfx.PFumaca, S.SP + Main.rand.NextVector2Circular(raio, raio * 0.7f), new Vector2(0f, -0.4f), cor * 0.35f, raio * 0.8f, 40, 0.6f, 0.97f);
        if (Main.rand.NextBool(3))
        {
            if (brasas)
                Vfx.Soltar(Vfx.PChama, S.SP + Main.rand.NextVector2Circular(raio, raio * 0.6f), new Vector2(0f, -1.2f), cor, 10f, 24, -0.2f, 0.95f, -0.03f);
            else
                Vfx.Soltar(Vfx.PGlow, S.SP + Main.rand.NextVector2Circular(raio, raio * 0.6f), Main.rand.NextVector2Circular(0.5f, 0.5f), cor, 12f, 30);
        }
    }

    // 3 Coro de Quartzo: paira sobre o alvo; cada acorde abre um anel de som e solta notas que perseguem
    static void Coro()
    {
        if (!Ok(Alvo)) { Repouso(10f); return; }
        Voar(Alvo.Center + new Vector2((Indice - (Total - 1) * 0.5f) * 60f, -120f - Alvo.height * 0.5f), 11f, 0.1f);
        Olhar(Alvo.Center);
        if (Atacando && Main.rand.NextBool(3))
            Vfx.Soltar(Vfx.PEstrela, P.Center + Main.rand.NextVector2Circular(30f, 30f), new Vector2(0f, -1f), D.Cor, 8f, 20);
        if (++S.SA < 55f) return;
        S.SA = 0f;
        Atacar();
        Vfx.Choque(P.Center, D.Cor, 150f, 24, 2);
        Area(P.Center, 150f, 0.7f, 1f);
        for (int i = 0; i < 3; i++)
            Tiro(P.Center, new Vector2(0f, -6f).RotatedBy(-0.7f + i * 0.7f), 0.35f, ProjDisparo.Teleguiado | ProjDisparo.Atravessa);
        Som(Golpe(1), P.Center, 0.4f, 0.2f + Main.rand.NextFloat(0.3f));
    }

    // 4 Escaravelho: joga bolas de areia em arco; a cada quatro, cava e irrompe debaixo do alvo
    static void Escaravelho()
    {
        if (S.SEstado == 1)
        {
            P.velocity = new Vector2(0f, 3f);
            if (Main.rand.NextBool())
                Vfx.Soltar(Vfx.PFumaca, P.Center + Main.rand.NextVector2Circular(24f, 10f), new Vector2(Main.rand.NextFloat(-2f, 2f), -1f), D.Cor * 0.5f, 26f, 30, 0.8f);
            if (++S.SA < 18f) return;
            NPC n = Npc(S.SAlvo);
            Vector2 ponto = Vivo(n) ? n.Bottom + new Vector2(0f, 10f) : Dono.Bottom;
            if (D.Terrestre) P.Bottom = ponto - new Vector2(0f, 12f);
            else P.Center = ponto;
            P.velocity = new Vector2(0f, -9f);
            S.SEstado = 2; S.SA = 0f;
            Atacar();
            Area(ponto, 90f, 1.7f, 6f);
            if (Meu)
                foreach (NPC v in Main.ActiveNPCs)
                    if (v.CanBeChasedBy() && !v.boss && v.knockBackResist > 0f && Vector2.Distance(v.Center, ponto) < 110f) v.velocity.Y = -9f * v.knockBackResist;
            Vfx.Estouro(ponto, D.Cor, 40f, 16);
            for (int i = 0; i < 14; i++)
                Vfx.Soltar(Vfx.PFumaca, ponto, new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-8f, -2f)), D.Cor * 0.6f, 30f, 40, 0.8f, 0.94f, 0.15f);
            TremorTela.Somar(3f);
            Som(Golpe(3), ponto);
            return;
        }
        if (S.SEstado == 2)
        {
            P.velocity *= 0.9f;
            if (++S.SA >= 20f) { S.SEstado = 0; S.SA = 0f; }
            return;
        }
        if (!Ok(Alvo)) { Repouso(); return; }
        Voar(Alvo.Center + new Vector2(Lado * 170f, -70f - Indice * 24f), 10f, 0.1f);
        Olhar(Alvo.Center);
        if (++S.SA < 45f) return;
        S.SA = 0f;
        Atacar();
        if (++S.SVar >= 4)
        {
            S.SVar = 0; S.SEstado = 1; S.SAlvo = Alvo.whoAmI;
            Som(Golpe(2), P.Center);
            return;
        }
        for (int i = 0; i < 2; i++)
            Tiro(P.Center, Arco(P.Center, Alvo.Center + new Vector2(i * 30f - 15f, 0f), 34f + i * 6f), 0.6f, ProjDisparo.Gravidade | ProjDisparo.Grande);
        Som(Golpe(1), P.Center, 0.35f);
    }

    // 5 Mãe das Marés: chuva de gotas sobre o alvo; de tempos em tempos prende o alvo numa bolha que estoura
    static void Mae()
    {
        if (S.SB > 0f)
        {
            NPC b = Npc(S.SAlvo);
            if (!Ok(b)) S.SB = 0f;
            else
            {
                S.SB--;
                if (!b.boss) { GeradosNPC g = b.GetGlobalNPC<GeradosNPC>(); g.Parado = Math.Max(g.Parado, 2); }
                if (S.SB <= 0f)
                {
                    Ferir(b, 2.2f, 4f);
                    Vfx.Estouro(b.Center, Vfx.Agua, 44f, 16);
                    for (int i = 0; i < 10; i++)
                        Vfx.Soltar(Vfx.PGlow, b.Center, Main.rand.NextVector2CircularEdge(5f, 5f), Vfx.Agua, 10f, 24, 0f, 0.92f, 0.15f);
                    Som(Golpe(3), b.Center);
                }
            }
        }
        if (!Ok(Alvo)) { Repouso(); return; }
        Voar(Alvo.Center + new Vector2(Lado * 130f, -110f), 10f, 0.08f);
        Olhar(Alvo.Center);
        P.rotation = MathF.Sin(S.ST * 0.05f) * 0.08f;
        if (++S.SA < 40f) return;
        S.SA = 0f;
        Atacar();
        for (int i = 0; i < 3; i++)
            Tiro(Alvo.Center + new Vector2(Main.rand.NextFloat(-60f, 60f), -260f - i * 30f), new Vector2(0f, 7f), 0.4f, ProjDisparo.Gravidade | ProjDisparo.Atravessa);
        Som(Golpe(1), P.Center, 0.35f);
        if (++S.SVar >= 5 && S.SB <= 0f)
        {
            S.SVar = 0; S.SAlvo = Alvo.whoAmI; S.SB = 90f;
            Som(Golpe(2), Alvo.Center);
        }
    }

    // 6 Lanterneira: fica perto de você iluminando tudo; solta chamas de alma que perseguem e atravessam
    static void Lanterneira()
    {
        Lighting.AddLight(P.Center, 1.1f, 0.75f, 0.4f);
        if (!Ok(Alvo)) { Repouso(); return; }
        Voar(Dono.Center + new Vector2(Math.Sign(Alvo.Center.X - Dono.Center.X) * (60f + Indice * 26f), -70f + MathF.Sin(S.ST * 0.04f) * 10f), 11f, 0.12f);
        Olhar(Alvo.Center);
        if (++S.SA < 36f) return;
        S.SA = 0f;
        Atacar();
        Vector2 mira = (Alvo.Center - P.Center).SafeNormalize(Vector2.UnitX);
        for (int i = -1; i <= 1; i += 2)
            Tiro(P.Center, mira.RotatedBy(i * 0.5f) * 7f, 0.5f, ProjDisparo.Teleguiado | ProjDisparo.Atravessa);
        Som(Golpe(1 + S.ST / 36 % 2), P.Center, 0.35f);
    }

    // 7 Sineiro: martela o sino sobre o alvo; a onda derruba os fracos e ecoa uma segunda vez
    static void Sineiro()
    {
        if (S.SB > 0f && --S.SB <= 0f)
        {
            Vfx.Choque(S.SP, D.Cor, 130f, 22, 1);
            Area(S.SP, 130f, 0.5f, 1f);
            Som(Golpe(4), S.SP, 0.3f, 0.5f);
        }
        if (!Ok(Alvo)) { Repouso(); return; }
        Voar(Alvo.Center + new Vector2((Indice % 2 == 0 ? -1f : 1f) * 40f, -100f - Alvo.height * 0.5f), 11f, 0.1f);
        Olhar(Alvo.Center);
        if (++S.SA < 75f) return;
        S.SA = 0f;
        Atacar();
        Vfx.Choque(P.Center, D.Cor, 160f, 26, 2);
        Vfx.Estouro(P.Center, D.Cor, 24f, 8, false);
        Area(P.Center, 160f, 1.1f, 2f);
        if (Meu)
            foreach (NPC n in Main.ActiveNPCs)
                if (n.CanBeChasedBy() && !n.boss && n.knockBackResist > 0f && Vector2.Distance(n.Center, P.Center) < 170f) n.velocity.Y = Math.Max(n.velocity.Y, 8f);
        S.SP = P.Center; S.SB = 18f;
        TremorTela.Somar(2f);
        Som(Golpe(2), P.Center, 0.45f, 0.2f);
    }

    // 8 Matriarca: salta em arco sobre o alvo; na queda, abre espinhos de gelo
    static void Matriarca()
    {
        if (S.SEstado == 1)
        {
            P.velocity.Y += 0.55f;
            Olhar(P.Center + P.velocity);
            P.rotation = P.velocity.Y * 0.03f * P.spriteDirection;
            if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PGlow, P.Center, -P.velocity * 0.1f, Vfx.Gelo, 14f, 18);
            Contato(0.6f, 15);
            if ((P.velocity.Y > 0f && P.Center.Y >= S.SP.Y) || ++S.SA > 60f)
            {
                S.SEstado = 2; S.SA = 0f;
                P.velocity = new Vector2(P.velocity.X * 0.2f, -3f);
                Area(P.Center, 80f, 1.4f, 5f);
                Vfx.Estouro(P.Center, Vfx.Gelo, 36f, 14);
                for (int i = 0; i < 5; i++)
                    Tiro(P.Center, new Vector2(0f, -9f).RotatedBy(-1f + i * 0.5f), 0.4f, ProjDisparo.Gravidade);
                TremorTela.Somar(2f);
                Som(Golpe(2), P.Center);
            }
            return;
        }
        if (S.SEstado == 2)
        {
            P.velocity *= 0.9f;
            if (++S.SA > 22f) { S.SEstado = 0; S.SA = 0f; }
            return;
        }
        if (!Ok(Alvo)) { Repouso(); return; }
        Vector2 ponto = Alvo.Center + new Vector2(Lado * 180f, -20f);
        Voar(ponto, 12f, 0.12f);
        Olhar(Alvo.Center);
        if (++S.SA < 50f || Vector2.Distance(P.Center, ponto) > 90f) return;
        S.SA = 0f; S.SEstado = 1;
        S.SP = Alvo.Center;
        const float t = 32f;
        Vector2 d = Alvo.Center - P.Center;
        P.velocity = new Vector2(d.X / t, d.Y / t - 0.5f * 0.55f * t);
        Atacar();
        Som(Golpe(1), P.Center);
    }

    // 9 Leviatã: nada em ondas em volta do alvo e prende até três inimigos em cordas que machucam e puxam
    static void Leviata()
    {
        int[] lig = Lig(3);
        if (!Ok(Alvo)) { Repouso(); for (int i = 0; i < lig.Length; i++) lig[i] = -1; return; }
        float ang = S.ST * 0.03f + Indice * 2.1f;
        float r = 120f + MathF.Sin(S.ST * 0.09f) * 30f;
        Voar(Alvo.Center + ang.ToRotationVector2() * r, 13f, 0.12f);
        Olhar(P.Center + P.velocity);
        P.rotation = MathF.Sin(S.ST * 0.15f) * 0.12f;
        if (S.ST % 90 == 0)
        {
            for (int i = 0; i < lig.Length; i++) lig[i] = -1;
            for (int k = 0; k < lig.Length; k++) lig[k] = MaisPertoFora(P.Center, 360f, lig);
            if (lig[0] >= 0) Som(Golpe(1), P.Center, 0.35f, 0.4f);
        }
        if (S.ST % 20 != 0) return;
        bool algum = false;
        for (int i = 0; i < lig.Length; i++)
        {
            NPC n = Npc(lig[i]);
            if (!Ok(n) || Vector2.Distance(n.Center, P.Center) > 420f) { lig[i] = -1; continue; }
            Ferir(n, 0.35f, 0f);
            if (Meu && !n.boss && n.knockBackResist > 0f) n.velocity += (P.Center - n.Center).SafeNormalize(Vector2.Zero) * 2f * n.knockBackResist;
            algum = true;
        }
        if (algum && !Atacando) Atacar();
    }

    // 10 Cavaleiro: guarda você e apara tiros inimigos; avança e corta num combo de três (dobrado depois de aparar)
    static void Cavaleiro()
    {
        if (S.SB > 0f) S.SB--;
        if (S.SB <= 0f && S.SEstado == 0)
            foreach (Projectile q in Main.ActiveProjectiles)
                if (Poderes.Elegivel(q) && Vector2.Distance(q.Center, Dono.Center) < 90f)
                {
                    Vfx.Soltar(Vfx.PEstrela, q.Center, Vector2.Zero, Color.White, 40f, 14, 0f, 1f, 0f, 0.1f);
                    Vfx.Soltar(Vfx.PAnelFino, q.Center, Vector2.Zero, D.Cor, 10f, 16, 3f);
                    P.Center = Vector2.Lerp(P.Center, q.Center, 0.5f);
                    q.Kill();
                    S.SB = 80f; S.SVar = 1;
                    SonsItens.Classe("aparar_perfeito", P.Center, 0.6f, 0.2f);
                    break;
                }
        switch (S.SEstado)
        {
            case 0:
                Voar(Dono.Center + new Vector2(Dono.direction * (40f + Indice * 26f), -10f), 12f, 0.15f);
                P.spriteDirection = Dono.direction;
                if (Ok(Alvo) && Vector2.Distance(Alvo.Center, Dono.Center) < 520f && S.SCd <= 0) { S.SEstado = 1; S.SA = 0f; S.SAlvo = Alvo.whoAmI; }
                break;
            case 1:
            {
                NPC n = Npc(S.SAlvo);
                if (!Ok(n)) { S.SEstado = 0; break; }
                Vector2 ponto = n.Center + new Vector2((P.Center.X < n.Center.X ? -1f : 1f) * (n.width * 0.5f + 20f), 0f);
                Voar(ponto, 18f, 0.25f);
                Olhar(n.Center);
                if (Vector2.Distance(P.Center, ponto) < 30f || ++S.SA > 50f) { S.SEstado = 2; S.SA = 0f; Atacar(); }
                break;
            }
            default:
            {
                NPC n = Npc(S.SAlvo);
                P.velocity *= 0.8f;
                if (Ok(n)) Olhar(n.Center);
                S.SA++;
                if (S.SA == 8f || S.SA == 20f || S.SA == 32f)
                {
                    float k = S.SVar == 1 ? 1.3f : 0.65f;
                    if (Ok(n)) { Ferir(n, k, 3f); Vfx.Estouro(n.Center, D.Cor, 18f, 6, false); }
                    Som(Golpe(1 + (int)(S.SA / 12f) % 3), P.Center, 0.35f);
                }
                if (S.SA >= 44f) { S.SEstado = 0; S.SCd = 30; S.SVar = 0; }
                break;
            }
        }
    }

    // 11 Rainha Espelho: abre dois reflexos em volta do alvo e os três atiram cacos juntos
    static Vector2 Reflexo(Vector2 centro, int r) => centro + (S.SP.X + r * MathHelper.TwoPi / 3f).ToRotationVector2() * 150f;

    static void Espelho()
    {
        if (S.SB > 0f) S.SB--;
        if (!Ok(Alvo)) { Repouso(); return; }
        Voar(Alvo.Center + new Vector2(Lado * 150f, -60f - Indice * 30f), 10f, 0.1f);
        Olhar(Alvo.Center);
        if (++S.SA < 60f) return;
        S.SA = 0f;
        Atacar();
        S.SAlvo = Alvo.whoAmI; S.SB = 45f;
        S.SP = new Vector2(Main.rand.NextFloat(MathHelper.TwoPi), 0f);
        for (int r = 0; r < 3; r++)
        {
            Vector2 de = r == 0 ? P.Center : Reflexo(Alvo.Center, r);
            Vector2 mira = (Alvo.Center - de).SafeNormalize(Vector2.UnitX);
            for (int i = -1; i <= 1; i += 2) Tiro(de, mira.RotatedBy(i * 0.08f) * 11f, 0.3f, ProjDisparo.Atravessa);
            if (r > 0) Vfx.Estouro(de, Color.White, 16f, 6, false);
        }
        Som(Golpe(1), P.Center, 0.4f, 0.3f);
    }

    // 12 Carcereiro: três chaves giram em volta dele e ferem quem encostar; a corrente prende o alvo
    static Vector2 ChaveP(int i)
    {
        float a = Main.GameUpdateCount * 0.06f + i * MathHelper.TwoPi / 3f;
        return P.Center + new Vector2(MathF.Cos(a) * 46f, MathF.Sin(a) * 18f + 10f);
    }

    static void Carcereiro()
    {
        if (S.ST % 15 == 0)
            for (int i = 0; i < 3; i++)
            {
                Vector2 c = ChaveP(i);
                foreach (NPC n in Main.ActiveNPCs)
                    if (n.CanBeChasedBy() && Vector2.Distance(n.Center, c) < 14f + Math.Max(n.width, n.height) * 0.5f) { Ferir(n, 0.25f, 1f); break; }
            }
        if (S.SB > 0f)
        {
            NPC n = Npc(S.SAlvo);
            if (!Ok(n)) S.SB = 0f;
            else
            {
                S.SB--;
                if (!n.boss) { GeradosNPC g = n.GetGlobalNPC<GeradosNPC>(); g.Parado = Math.Max(g.Parado, 2); }
                else if (Meu) n.velocity *= 0.92f;
                if ((int)S.SB % 30 == 0) Ferir(n, 0.35f, 0f);
            }
        }
        if (!Ok(Alvo)) { Repouso(); return; }
        Voar(Alvo.Center + new Vector2(Lado * 160f, -40f), 9f, 0.1f);
        Olhar(Alvo.Center);
        if (++S.SA < 80f || S.SB > 0f) return;
        S.SA = 0f;
        Atacar();
        S.SAlvo = Alvo.whoAmI; S.SB = 100f;
        Ferir(Alvo, 0.9f, 0f);
        Vfx.Estouro(Alvo.Center, D.Cor, 20f, 8, false);
        Som(Golpe(1), P.Center, 0.4f);
    }

    // 13 Hidra: três bolas de fogo em leque; a cada terceira, as cabeças sopram um cone de fuligem
    static Vector2 BocaHidra => P.Center + new Vector2(P.spriteDirection * D.Tam * 0.3f, -8f);

    static void Hidra()
    {
        if (S.SB > 0f)
        {
            S.SB--;
            float ang = S.SP.X;
            Vector2 boca = BocaHidra;
            if ((int)S.SB % 6 == 0)
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (!n.CanBeChasedBy()) continue;
                    Vector2 d = n.Center - boca;
                    if (d.Length() < 190f + n.width * 0.5f && Math.Abs(MathHelper.WrapAngle(d.ToRotation() - ang)) < 0.42f) Ferir(n, 0.25f, 0f);
                }
            for (int i = 0; i < 2; i++) Vfx.Labareda(boca, ang.ToRotationVector2() * Main.rand.NextFloat(5f, 9f), i == 0 ? Vfx.Fogo : Vfx.Fuligem, 18f);
            P.velocity *= 0.9f;
            return;
        }
        if (!Ok(Alvo)) { Repouso(); return; }
        Voar(Alvo.Center + new Vector2(Lado * 150f, -50f), 10f, 0.1f);
        Olhar(Alvo.Center);
        if (++S.SA < 45f) return;
        S.SA = 0f;
        Atacar();
        Vector2 mira = (Alvo.Center - P.Center).SafeNormalize(Vector2.UnitX);
        if (++S.SVar >= 3)
        {
            S.SVar = 0; S.SB = 36f; S.SP = new Vector2(mira.ToRotation(), 0f);
            Som(Golpe(4), P.Center, 0.45f);
            return;
        }
        for (int i = -1; i <= 1; i++) Tiro(P.Center, mira.RotatedBy(i * 0.25f) * 10f, 0.55f, 0, i + 1);
        Som(Golpe(1), P.Center, 0.4f);
    }

    // 14 Ferreiro: martela e faz uma bigorna em brasa cair do céu sobre o alvo
    static void Ferreiro()
    {
        if (S.SB > 0f)   // SP = posição da bigorna, SB = velocidade da queda, SVar = altura do alvo
        {
            S.SB += 0.9f;
            S.SP.Y += S.SB;
            if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PChama, S.SP + new Vector2(Main.rand.NextFloat(-14f, 14f), -10f), new Vector2(0f, -2f), Vfx.Fogo, 12f, 16);
            if (S.SP.Y >= S.SVar)
            {
                S.SB = 0f;
                Area(S.SP, 85f, 2.3f, 6f);
                Vfx.Estouro(S.SP, Vfx.Fogo, 46f, 18);
                Vfx.Choque(S.SP, Vfx.Fogo, 110f, 20);
                TremorTela.Somar(4f);
                Som(Golpe(3), S.SP, 0.55f, 0f);
            }
        }
        if (!Ok(Alvo)) { Repouso(); return; }
        Voar(Casa(), 10f, 0.1f);
        Olhar(Alvo.Center);
        if (Atacando && S.ST % 6 == 0)
            Vfx.Soltar(Vfx.PFaisca, P.Center + new Vector2(P.spriteDirection * 24f, 0f), Main.rand.NextVector2Circular(4f, 4f), Vfx.Fogo, 8f, 14);
        if (++S.SA < 80f || S.SB > 0f) return;
        S.SA = 0f;
        Atacar();
        S.SP = Alvo.Center + new Vector2(Alvo.velocity.X * 20f, -320f);
        S.SVar = (int)Alvo.Center.Y;
        S.SB = 1f;
        Vfx.Estouro(S.SP, Vfx.Fogo, 24f, 8, false);
        Som(Golpe(1), P.Center, 0.4f);
    }

    // 15 Chaga Bifronte: as duas metades se separam, cercam o alvo e se fecham sobre ele
    static void Chaga()
    {
        NPC n = Npc(S.SAlvo);
        switch (S.SEstado)
        {
            case 0:
                S.SB = Math.Max(0f, S.SB - 4f);
                if (!Ok(Alvo)) { Voar(Casa(), 10f, 0.1f); P.spriteDirection = Dono.direction; return; }
                Voar(Alvo.Center + new Vector2(Lado * 120f, -30f), 11f, 0.12f);
                Olhar(Alvo.Center);
                if (++S.SA >= 55f) { S.SA = 0f; S.SEstado = 1; S.SAlvo = Alvo.whoAmI; Atacar(); Som(Golpe(1), P.Center, 0.4f); }
                break;
            case 1:
                if (!Ok(n)) { S.SEstado = 3; break; }
                Voar(n.Center, 16f, 0.3f);
                P.spriteDirection = 1;
                S.SB = MathHelper.Lerp(S.SB, 70f + n.width * 0.5f, 0.2f);
                if (++S.SA >= 18f) { S.SA = 0f; S.SEstado = 2; }
                break;
            case 2:
                if (Ok(n)) P.Center = Vector2.Lerp(P.Center, n.Center, 0.4f);
                P.velocity *= 0.5f;
                S.SB = Math.Max(0f, S.SB - 14f);
                if (S.SB > 0f) break;
                if (Ok(n)) { Ferir(n, 2.2f, 2f); if (Meu) n.AddBuff(BuffID.Ichor, 240); }
                Vfx.Estouro(P.Center, D.Cor, 36f, 14);
                Vfx.Estouro(P.Center, Vfx.Sangue, 22f, 8, false);
                TremorTela.Somar(2f);
                Som(Golpe(2), P.Center, 0.5f);
                S.SEstado = 3; S.SA = 0f;
                break;
            default:
                P.velocity *= 0.9f;
                if (++S.SA >= 16f) { S.SEstado = 0; S.SA = 0f; }
                break;
        }
    }

    // 16 Rainha Micélia: esporos lentos que perseguem e uma nuvem que envenena em volta do alvo
    static void Micelia()
    {
        Nuvem(90f, 0.3f, new Color(110, 200, 255), false);
        if (!Ok(Alvo)) { Repouso(); return; }
        Voar(Alvo.Center + new Vector2(Lado * 140f, -90f), 9f, 0.08f);
        Olhar(Alvo.Center);
        if (++S.SA < 50f) return;
        S.SA = 0f;
        Atacar();
        for (int i = 0; i < 4; i++) Tiro(P.Center, Main.rand.NextVector2CircularEdge(3f, 3f), 0.3f, ProjDisparo.Teleguiado | ProjDisparo.Atravessa);
        if (S.SB <= 0f) { S.SP = Alvo.Center; S.SB = 150f; }
        Som(Golpe(1 + S.ST / 50 % 3), P.Center, 0.35f);
    }

    // 17 Arauto: sobe acima do alvo fazendo chover penas e mergulha atravessando tudo
    static void Arauto()
    {
        if (S.SEstado == 1)
        {
            S.SA++;
            P.velocity *= 0.99f;
            Olhar(P.Center + P.velocity);
            P.rotation = P.velocity.ToRotation() + (P.spriteDirection < 0 ? MathHelper.Pi : 0f);
            Contato(1.5f, 12);
            Vfx.Soltar(Vfx.PGlow, P.Center, -P.velocity * 0.1f, D.Cor, 22f, 14);
            if (S.SA > 26f) { S.SEstado = 0; S.SA = 0f; }
            return;
        }
        if (!Ok(Alvo)) { Repouso(20f); return; }
        Vector2 ponto = Alvo.Center + new Vector2(MathF.Sin(S.ST * 0.03f) * 80f, -230f);
        Voar(ponto, 13f, 0.1f);
        Olhar(Alvo.Center);
        P.rotation = P.velocity.X * 0.02f;
        if (S.ST % 9 == 0 && Vector2.Distance(P.Center, ponto) < 120f)
            Tiro(P.Center + new Vector2(Main.rand.NextFloat(-50f, 50f), 10f), new Vector2(Main.rand.NextFloat(-1f, 1f), 9f), 0.22f, ProjDisparo.Atravessa);
        if (++S.SA < 70f) return;
        S.SA = 0f; S.SEstado = 1;
        Atacar();
        P.velocity = (Alvo.Center - P.Center).SafeNormalize(Vector2.UnitY) * 22f;
        Som(Golpe(2), P.Center, 0.45f);
    }

    // 18 Eclipse: 0.7.3, a onda de calor. Fica longe, no céu, do lado do dono (como o chefe, não investe) e solta três
    // ondas de calor em leque na direção do alvo. Cada onda queima (Fogo do Inferno) e empurra para longe os inimigos que
    // não são chefes. SSeg[0] = de onde saíram, SSeg[1] = direção; SB = relógio das ondas; SLig = quem cada onda já pegou.
    public const int OndasCalor = 3, OndaIntervalo = 10, OndaPalmo = 3;
    public const float OndaVel = 11f, OndaAlcance = 560f, OndaAbertura = 0.9f, OndaEspessura = 30f;
    public static float RaioOnda(float sb, int k) => (sb - k * OndaIntervalo) * OndaVel + 30f;

    static void Eclipse()
    {
        if (S.SSeg == null || S.SSeg.Length != 2) S.SSeg = new Vector2[2];
        int[] pegos = Lig(OndasCalor * 7);
        if (S.SB > 0f)
        {
            S.SB++;
            Vector2 de = S.SSeg[0], dir = S.SSeg[1];
            float ang = dir.ToRotation();
            bool alguma = false;
            for (int k = 0; k < OndasCalor; k++)
            {
                float r = RaioOnda(S.SB, k);
                if (r < 30f || r > OndaAlcance) continue;
                alguma = true;
                if (r < 30f + OndaVel) Som(Golpe(2), de, 0.35f, 0.1f - k * 0.1f);
                // brasas soltas na frente da onda
                if (Main.rand.NextBool(2))
                {
                    float a = ang + Main.rand.NextFloat(-OndaAbertura, OndaAbertura);
                    Vfx.Soltar(Vfx.PChama, de + a.ToRotationVector2() * r, a.ToRotationVector2() * 2f + new Vector2(0f, -1.5f), Main.rand.NextBool() ? Vfx.Fogo : Vfx.Brasa, 16f, 20);
                }
                if (!Meu) continue;
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (!n.CanBeChasedBy()) continue;
                    int bit = k * 7 + n.whoAmI / 32, mascara = 1 << (n.whoAmI % 32);
                    if ((pegos[bit] & mascara) != 0) continue;
                    Vector2 rel = n.Center - de;
                    float dist = rel.Length(), meio = Math.Max(n.width, n.height) * 0.5f;
                    if (Math.Abs(dist - r) > OndaEspessura + meio) continue;
                    if (Math.Abs(MathHelper.WrapAngle(rel.ToRotation() - ang)) > OndaAbertura + meio / Math.Max(60f, dist)) continue;
                    pegos[bit] |= mascara;
                    Ferir(n, 0.6f, 0f);
                    n.AddBuff(BuffID.OnFire3, 300);
                    // repulsão: os que não são chefes voam para longe do Eclipse, com um pouco de impulso para cima
                    if (!n.boss && n.knockBackResist > 0f)
                    {
                        Vector2 fora = rel.SafeNormalize(dir);
                        n.velocity = fora * (13f * Math.Max(0.4f, n.knockBackResist)) + new Vector2(0f, -2.5f);
                        n.netUpdate = true;
                    }
                    Vfx.Estouro(n.Center, Vfx.Fogo, 16f, 5, false);
                }
            }
            if (!alguma) { S.SB = 0f; S.SCd = 30; }
        }
        if (!Ok(Alvo)) { Repouso(); P.rotation = S.ST * 0.01f; return; }
        // longe e alto, do lado do dono; nunca por dentro do alvo
        Voar(Alvo.Center + new Vector2(Lado * (300f + Indice * 50f), -210f - Indice * 40f), 12f, 0.08f);
        Olhar(Alvo.Center);
        P.rotation = S.ST * 0.02f;
        if (++S.SA < 85f || S.SB > 0f || S.SCd > 0) return;
        S.SA = 0f;
        Atacar();
        S.SSeg[0] = P.Center;
        S.SSeg[1] = (Alvo.Center - P.Center).SafeNormalize(Vector2.UnitX);
        Array.Clear(pegos, 0, pegos.Length);
        S.SB = 1f;
        Som(Golpe(1), P.Center, 0.45f);
        Vfx.Choque(P.Center, Vfx.Fogo, 70f, 18);
    }

    // 19 Serpente de Vidro: verme de seis gomos; o corpo inteiro corta, e a cabeça solta cacos de prisma
    const int Gomos = 6;

    static void Serpente()
    {
        if (S.SSeg == null || S.SSeg.Length != Gomos + 1)
        {
            S.SSeg = new Vector2[Gomos + 1];
            for (int i = 0; i < S.SSeg.Length; i++) S.SSeg[i] = P.Center;
        }
        bool caca = Ok(Alvo);
        Vector2 destino = caca ? Alvo.Center + (S.ST * 0.05f).ToRotationVector2() * 40f : Casa(20f);
        float vel = caca ? 13f : Math.Min(10f, Vector2.Distance(P.Center, destino) * 0.08f + 3f);
        float ang = P.velocity.LengthSquared() > 0.01f ? P.velocity.ToRotation() : 0f;
        ang += Math.Clamp(MathHelper.WrapAngle((destino - P.Center).ToRotation() - ang), -0.11f, 0.11f);
        P.velocity = ang.ToRotationVector2() * vel;
        P.rotation = ang;
        P.spriteDirection = MathF.Cos(ang) >= 0f ? 1 : -1;
        float passo = D.Tam * 0.55f;
        Vector2 ant = P.Center;
        for (int i = 0; i < S.SSeg.Length; i++)
        {
            Vector2 d = S.SSeg[i] - ant;
            if (d.Length() > passo) S.SSeg[i] = ant + d.SafeNormalize(Vector2.UnitX) * passo;
            ant = S.SSeg[i];
        }
        if (Main.rand.NextBool(3))
            Vfx.Soltar(Vfx.PEstrela, S.SSeg[Main.rand.Next(Gomos)], Vector2.Zero, Arcoiris(Main.rand.Next(6)), 6f, 16);
        if (!caca) return;
        if (S.ST % 10 == 0)
            foreach (NPC n in Main.ActiveNPCs)
            {
                if (!n.CanBeChasedBy()) continue;
                float r = Math.Max(n.width, n.height) * 0.5f + 12f;
                bool bate = Vector2.Distance(n.Center, P.Center) < r + 6f;
                for (int i = 0; i < Gomos && !bate; i++) bate = Vector2.Distance(n.Center, S.SSeg[i]) < r;
                if (bate) Ferir(n, 0.15f, 1f);
            }
        if (++S.SA < 70f) return;
        S.SA = 0f;
        Atacar();
        for (int i = -2; i <= 2; i++) Tiro(P.Center, (ang + i * 0.22f).ToRotationVector2() * 11f, 0.3f, 0, i + 2);
        Som(Golpe(1), P.Center, 0.4f, 0.4f);
    }

    static Color Arcoiris(int i) => (i % 6) switch
    {
        0 => new Color(255, 120, 150),
        1 => new Color(255, 200, 110),
        2 => new Color(255, 250, 140),
        3 => new Color(140, 255, 170),
        4 => new Color(130, 200, 255),
        _ => new Color(200, 150, 255),
    };

    // 20 Colosso: soca de longe com punhos de pedra; a cada três socos, faz o chão tremer debaixo do alvo
    static void Colosso()
    {
        if (!Ok(Alvo)) { Repouso(); return; }
        Voar(Alvo.Center + new Vector2(Lado * 160f, -20f), 7f, 0.07f);
        Olhar(Alvo.Center);
        if (++S.SA < 60f) return;
        S.SA = 0f;
        Atacar();
        if (++S.SVar >= 3)
        {
            S.SVar = 0;
            Vector2 c = Alvo.Bottom;
            Area(c, 120f, 1.6f, 5f);
            for (int i = -3; i <= 3; i++)
                Vfx.Soltar(Vfx.PFumaca, c + new Vector2(i * 30f, 0f), new Vector2(0f, -Main.rand.NextFloat(4f, 8f)), new Color(150, 130, 100) * 0.7f, 30f, 36, 0.6f, 0.93f, 0.15f);
            Vfx.Choque(c, Vfx.Ambar, 130f, 22);
            TremorTela.Somar(5f);
            Som(Golpe(4), c, 0.55f, -0.1f);
            return;
        }
        Tiro(P.Center, (Alvo.Center - P.Center).SafeNormalize(Vector2.UnitX) * 12f, 1.1f, ProjDisparo.Grande);
        Som(Golpe(1), P.Center, 0.45f);
    }

    // 21 Almirante: o navio fantasma dá bordadas de quatro balas em arco e deixa fogo fantasma onde caem
    static void Almirante()
    {
        if (S.SB > 0f)
        {
            S.SB--;
            if ((int)S.SB % 15 == 0) Area(S.SP, 70f, 0.25f, 0f);
            if (Main.rand.NextBool(2)) Vfx.Labareda(S.SP + new Vector2(Main.rand.NextFloat(-60f, 60f), 0f), new Vector2(0f, -2f), D.Cor, 16f);
        }
        if (!Ok(Alvo)) { Repouso(30f); return; }
        float lado = Indice % 2 == 0 ? -1f : 1f;
        Voar(new Vector2(Alvo.Center.X + lado * 170f, Alvo.Center.Y - 150f - Indice * 20f + MathF.Sin(S.ST * 0.04f) * 8f), 8f, 0.06f);
        Olhar(Alvo.Center);
        P.rotation = P.velocity.X * 0.015f + MathF.Sin(S.ST * 0.05f) * 0.05f;
        if (++S.SA < 75f) return;
        S.SA = 0f;
        Atacar();
        for (int i = 0; i < 4; i++)
            Tiro(P.Center + new Vector2(P.spriteDirection * 10f * i, 10f), Arco(P.Center, Alvo.Center + new Vector2(i * 24f - 36f, 0f), 30f + i * 4f),
                0.4f, ProjDisparo.Gravidade | ProjDisparo.Grande, 3 + i % 3);
        Vfx.Soltar(Vfx.PFumaca, P.Center, new Vector2(P.spriteDirection * 2f, 0f), D.Cor * 0.4f, 34f, 30, 0.8f);
        S.SP = Alvo.Bottom; S.SB = 120f;
        Som(Golpe(1 + S.ST / 75 % 3), P.Center, 0.45f);
    }

    // 22 Engrenagem: gira como serra e mói o alvo encostado; recua jogando engrenagens que voltam
    static void Engrenagem()
    {
        S.SP.X += S.SB;
        P.rotation = S.SP.X;
        if (!Ok(Alvo))
        {
            Voar(Casa(), 10f, 0.1f);
            P.spriteDirection = Dono.direction;
            S.SB = MathHelper.Lerp(S.SB, 0.03f, 0.05f);
            S.SEstado = 0;
            return;
        }
        Olhar(Alvo.Center);
        if (S.SEstado == 0)
        {
            Voar(Alvo.Center, 12f, 0.15f);
            S.SB = MathHelper.Lerp(S.SB, 0.35f, 0.08f);
            if (Contato(0.28f, 7, 4f, 0f))
            {
                for (int i = 0; i < 3; i++)
                    Vfx.Soltar(Vfx.PFaisca, P.Center + Main.rand.NextVector2Circular(20f, 20f), Main.rand.NextVector2Circular(6f, 6f), Vfx.Latao, 10f, 14);
                if (!Atacando) Atacar();
            }
            if (++S.SA >= 70f) { S.SA = 0f; S.SEstado = 1; P.velocity = (P.Center - Alvo.Center).SafeNormalize(Vector2.UnitY) * 9f; }
            return;
        }
        P.velocity *= 0.93f;
        S.SB = MathHelper.Lerp(S.SB, 0.1f, 0.1f);
        if (S.SA == 6f)
        {
            for (int i = -1; i <= 1; i += 2)
                Tiro(P.Center, (Alvo.Center - P.Center).SafeNormalize(Vector2.UnitX).RotatedBy(i * 0.5f) * 11f, 0.45f, ProjDisparo.Volta, 0);
            Som(Golpe(2), P.Center, 0.4f);
        }
        if (++S.SA >= 32f) { S.SA = 0f; S.SEstado = 0; }
    }

    // 23 Estrela Devoradora: vira um poço que puxa os inimigos e fecha a boca numa mordida enorme
    static void Estrela()
    {
        if (S.SEstado == 0)
        {
            if (!Ok(Alvo)) { Repouso(); return; }
            Voar(Alvo.Center + new Vector2(Lado * 90f, -40f), 11f, 0.12f);
            Olhar(Alvo.Center);
            if (++S.SA >= 70f) { S.SA = 0f; S.SEstado = 1; Atacar(); Som(Golpe(1), P.Center, 0.45f, -0.1f); }
            return;
        }
        S.SA++;
        P.velocity *= 0.9f;
        Vfx.Carga(P.Center, D.Cor, 220f, 2);
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy() || Vector2.Distance(n.Center, P.Center) > 280f) continue;
            if (Meu && !n.boss && n.knockBackResist > 0f)
                n.velocity = Vector2.Lerp(n.velocity, (P.Center - n.Center).SafeNormalize(Vector2.Zero) * 7f, 0.12f * n.knockBackResist);
            if ((int)S.SA % 12 == 0) Ferir(n, 0.15f, 0f);
        }
        if (S.SA < 60f) return;
        S.SA = 0f; S.SEstado = 0;
        Area(P.Center, 80f, 2.4f, 4f);
        Vfx.Estouro(P.Center, Color.White, 40f, 16);
        Vfx.Estouro(P.Center, D.Cor, 60f, 10, false);
        TremorTela.Somar(3f);
        Som(Golpe(3), P.Center, 0.5f);
    }

    // 24 Senhor da Lua: paira acima de você; o olho do peito mira, carrega e varre um laser; entre os lasers, olhos fantasmas
    static Vector2 OlhoLua => P.Center + new Vector2(0f, -D.Tam * 0.135f);

    static void Lua()
    {
        Vector2 olho = OlhoLua;
        if (S.SB > 0f)
        {
            S.SB--;
            NPC n = Npc(S.SAlvo);
            if (Ok(n)) S.SP.X = AngLerp(S.SP.X, (n.Center - olho).ToRotation(), S.SB > 50f ? 0.2f : 0.035f);
            Vector2 fim = olho + S.SP.X.ToRotationVector2() * 1000f;
            if (S.SB > 50f) Vfx.Carga(olho, D.Cor, 40f, 1);
            else
            {
                if ((int)S.SB % 6 == 0) Linha(olho, fim, 16f, 0.4f, 0f);
                if (S.SB == 50f) Som(Golpe(2), olho, 0.5f);
                if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PGlow, Vector2.Lerp(olho, fim, Main.rand.NextFloat()), Main.rand.NextVector2Circular(1f, 1f), D.Cor, 16f, 14);
            }
        }
        Voar(Dono.Center + new Vector2(-Dono.direction * (70f + Indice * 50f), -150f + MathF.Sin(S.ST * 0.03f) * 10f), 10f, 0.08f);
        if (!Ok(Alvo)) { P.spriteDirection = Dono.direction; return; }
        Olhar(Alvo.Center);
        if (S.SB > 0f) return;
        if (++S.SA >= 110f)
        {
            S.SA = 0f;
            Atacar();
            S.SAlvo = Alvo.whoAmI; S.SB = 100f;
            S.SP.X = (Alvo.Center - olho).ToRotation();
            Som(Golpe(1), olho, 0.4f);
        }
        else if ((int)S.SA % 40 == 20)
            for (int i = 0; i < 2; i++) Tiro(olho, Main.rand.NextVector2CircularEdge(5f, 5f), 0.3f, ProjDisparo.Teleguiado | ProjDisparo.Atravessa);
    }

    // 25 Fiandeiros: os irmãos giram em lados opostos do alvo com um fio esticado entre eles que corta quem cruzar
    static Vector2 IrmaP => S.SP - (P.Center - S.SP);

    static void Fiandeiros()
    {
        bool caca = Ok(Alvo);
        Vector2 centro = caca ? Alvo.Center : Dono.Center + new Vector2(0f, -76f - Indice * 20f);
        float raio = caca ? 110f + Alvo.width * 0.3f : 46f;
        S.SB += caca ? 0.06f : 0.025f;
        S.SP = Vector2.Lerp(S.SP, centro, 0.2f);
        Voar(S.SP + S.SB.ToRotationVector2() * raio, 18f, 0.3f);
        Olhar(S.SP);
        if (!caca) return;
        if (S.ST % 8 == 0 && Linha(P.Center, IrmaP, 8f, 0.14f, 0f) > 0 && !Atacando) Atacar();
        if (S.ST % 60 == 0) Som(Golpe(1 + S.ST / 60 % 4), P.Center, 0.3f, 0.3f);
    }

    // 26 Juiz: marca o alvo com a sentença; depois de 1 s, o martelo bate e um raio cai sobre ele (dobrado abaixo de 30% de vida)
    static void Juiz()
    {
        if (S.SVar > 0) S.SVar--;
        if (S.SB > 0f)
        {
            NPC n = Npc(S.SAlvo);
            if (!Ok(n)) S.SB = 0f;
            else if (--S.SB <= 0f)
            {
                Atacar();
                bool exec = n.life < n.lifeMax * 0.3f;
                Area(n.Center, 70f, exec ? 4f : 2.2f, 4f);
                S.SP = n.Center; S.SVar = 12;
                Vfx.Estouro(n.Center, Vfx.Raio, exec ? 50f : 34f, 14);
                TremorTela.Somar(exec ? 5f : 3f);
                Som(Golpe(2), n.Center, 0.55f);
                if (exec) SonsItens.Classe("julgamento", n.Center, 0.6f);
            }
        }
        if (!Ok(Alvo)) { Repouso(); return; }
        Voar(Alvo.Center + new Vector2(Lado * 140f, -50f), 9f, 0.08f);
        Olhar(Alvo.Center);
        if (++S.SA < 100f || S.SB > 0f) return;
        S.SA = 0f;
        S.SAlvo = Alvo.whoAmI; S.SB = 60f;
        Som(Golpe(1), Alvo.Center, 0.4f, 0.2f);
    }

    // 27 Tecelã: tece uma teia entre até cinco inimigos; enquanto dura, todos levam dano juntos e os fracos ficam lentos
    static void Teceloa()
    {
        int[] lig = Lig(5);
        if (S.SB > 0f)
        {
            S.SB--;
            int vivos = 0;
            for (int i = 0; i < lig.Length; i++)
                if (Ok(Npc(lig[i]))) vivos++;
                else lig[i] = -1;
            if (vivos == 0) S.SB = 0f;
            if ((int)S.SB % 20 == 0)
                for (int i = 0; i < lig.Length; i++)
                {
                    NPC n = Npc(lig[i]);
                    if (!Ok(n)) continue;
                    Ferir(n, Math.Min(0.5f, 0.1f * (1 + vivos)), 0f);
                    if (Meu && !n.boss) n.velocity *= 0.85f;
                }
        }
        if (!Ok(Alvo)) { Repouso(); return; }
        Voar(Alvo.Center + new Vector2(Lado * 130f, -80f), 9f, 0.08f);
        Olhar(Alvo.Center);
        if (++S.SA < 80f || S.SB > 0f) return;
        S.SA = 0f;
        Atacar();
        for (int i = 0; i < lig.Length; i++) lig[i] = -1;
        lig[0] = Alvo.whoAmI;
        for (int k = 1; k < lig.Length; k++)
        {
            int q = MaisPertoFora(Alvo.Center, 380f, lig);
            if (q < 0) break;
            lig[k] = q;
        }
        S.SB = 160f;
        Som(Golpe(1 + S.ST / 80 % 8), Alvo.Center, 0.4f);
    }

    // 28 Primeiro Fio: chicoteia em cadeia, de inimigo em inimigo, até seis por vez
    static void PrimeiroFio()
    {
        int[] lig = Lig(6);
        if (S.SEstado == 1 && ++S.SB >= 5f)
        {
            S.SB = 0f;
            NPC n = S.SVar < lig.Length ? Npc(lig[S.SVar]) : default;
            if (!Ok(n)) { S.SEstado = 0; S.SCd = 20; }
            else
            {
                Ferir(n, 0.85f, 2f);
                Vfx.Estouro(n.Center, D.Cor, 18f, 6, false);
                Vfx.Soltar(Vfx.PEstrela, n.Center, Vector2.Zero, Color.White, 34f, 12, 0f, 1f, 0f, 0.08f);
                Som(Golpe(1 + S.SVar % 8), n.Center, 0.35f, 0.1f * S.SVar);
                S.SVar++;
            }
        }
        if (!Ok(Alvo)) { Voar(Casa(), 10f, 0.1f); P.spriteDirection = Dono.direction; return; }
        Voar(Alvo.Center + new Vector2(Lado * 120f, -70f), 11f, 0.1f);
        Olhar(Alvo.Center);
        if (S.SEstado != 0 || ++S.SA < 55f) return;
        S.SA = 0f;
        Atacar();
        S.SEstado = 1; S.SVar = 0; S.SB = 4f;
        for (int i = 0; i < lig.Length; i++) lig[i] = -1;
        lig[0] = Alvo.whoAmI;
        Vector2 de = Alvo.Center;
        for (int k = 1; k < lig.Length; k++)
        {
            int q = MaisPertoFora(de, 320f, lig);
            if (q < 0) break;
            lig[k] = q;
            de = Main.npc[q].Center;
        }
    }

    // ================================================================== desenho
    static Texture2D Tex(string caminho) => ModContent.Request<Texture2D>(caminho, AssetRequestMode.ImmediateLoad).Value;
    static Texture2D Folha => Tex(D.Folha);
    static Texture2D Efeito(string nome) => MiticoProj.E(nome);

    static int Quadro(int tique)
    {
        if (P.localAI[0] > 0f)
        {
            int prog = (int)((D.Ataque.N * 3 - P.localAI[0]) / 3f);
            return D.Ataque.Ini + Math.Clamp(prog, 0, D.Ataque.N - 1);
        }
        if (D.Terrestre && Math.Abs(P.velocity.X) > 0.8f)
        {
            Anim a = D.Andar.N > 0 ? D.Andar : D.Parado;
            return a.Ini + tique / 4 % a.N;
        }
        return D.Parado.Ini + tique / (D.Terrestre ? 7 : 5) % D.Parado.N;
    }

    // um quadro da folha do chefe. giro (-1..1): -1 olha para a esquerda, 1 para a direita; no meio da virada os dois
    // desenhos se cruzam em transparência (0.7.2: sem estreitar). O terrestre é desenhado com o pé no chão da caixa.
    static void Corpo(Vector2 pos, int q, Color cor, float rot, float giro, float extra = 1f)
    {
        Texture2D t = Folha;
        Rectangle r = new Rectangle(q % D.Colunas * D.L, q / D.Colunas * D.A, D.L, D.A);
        float esc = D.Tam / Math.Max(D.L, D.A) * extra;
        if (D.Terrestre) pos.Y -= D.A * esc * 0.46f - P.height * 0.5f;
        Vector2 tela = pos - Main.screenPosition, origem = new Vector2(D.L / 2f, D.A / 2f);
        float w = Math.Clamp((giro + 1f) * 0.5f, 0f, 1f);   // peso do desenho virado para a direita
        SpriteEffects direita = D.ArteEsq ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        SpriteEffects esquerda = D.ArteEsq ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
        if (w < 0.99f) Main.spriteBatch.Draw(t, tela, r, w > 0.01f ? cor * (1f - w) : cor, rot, origem, esc, esquerda, 0f);
        if (w > 0.01f) Main.spriteBatch.Draw(t, tela, r, w < 0.99f ? cor * w : cor, rot, origem, esc, direita, 0f);
    }

    public static bool Desenhar(ProjServo s, Color luz)
    {
        Projectile pr = s.Projectile;
        DefCajado d = Cajados.DoItem((int)pr.ai[1]);
        if (d == null) return false;
        S = s; P = pr; D = d;
        int tique = (int)pr.localAI[1] + pr.whoAmI * 7;
        Color cor = Color.Lerp(luz, Color.White, 0.5f);
        float g = Main.GameUpdateCount;

        Atras(g, tique);
        Vfx.Glow(pr.Center, d.Cor, d.Tam * 0.5f, Atacando ? 0.42f : 0.26f);
        Orbita(g, false);
        float alfa = d.Num == 3 && s.SEstado == 1 ? Math.Max(0f, 1f - s.SA / 18f) : 1f;
        // rastro quando corre
        if (pr.velocity.Length() > 7f && d.Num != 14 && d.Num != 18 && d.Num != 24)
            for (int k = 3; k >= 1; k--)
                Corpo(pr.Center - pr.velocity * k * 1.4f, Quadro(tique), Vfx.Soma(d.Cor, 0.45f / k), pr.rotation, s.SGiro);
        switch (d.Num)
        {
            case 14: CorpoChaga(tique, cor); break;
            case 18: CorpoSerpente(tique, cor); break;
            case 24: CorpoFiandeiros(tique, cor); break;
            default: Corpo(pr.Center, Quadro(tique), cor * alfa, pr.rotation, s.SGiro); break;
        }
        Orbita(g, true);
        Frente(g, tique);
        return true;
    }

    // três brilhos girando numa elipse aos pés do lacaio: metade passa por trás, metade pela frente
    static void Orbita(float g, bool frente)
    {
        for (int i = 0; i < 3; i++)
        {
            float a = g * 0.045f + i * MathHelper.TwoPi / 3f + P.whoAmI;
            float sn = MathF.Sin(a);
            if ((sn >= 0f) != frente) continue;
            Vector2 o = P.Center + new Vector2(MathF.Cos(a) * D.Tam * 0.55f, sn * D.Tam * 0.14f + D.Tam * 0.24f);
            float k = frente ? 0.9f : 0.45f;
            Vfx.Glow(o, D.Cor, 7f, 0.5f * k);
            Vfx.Estrela(o, Color.Lerp(D.Cor, Color.White, 0.5f), 5f, a * 2f, k);
        }
    }

    static void Atras(float g, int tique)
    {
        switch (D.Num)
        {
            case 1:
            case 15:
                if (S.SB > 0f) Vfx.Glow(S.SP, D.Num == 1 ? Vfx.Fogo : new Color(110, 200, 255), 90f, 0.18f * Math.Min(1f, S.SB / 30f));
                break;
            case 8:
                if (S.SLig == null) break;
                foreach (int id in S.SLig)
                {
                    NPC n = Npc(id);
                    if (!Vivo(n)) continue;
                    Vfx.Feixe(P.Center, n.Center, D.Cor, 3f, 0.75f);
                    Vfx.Feixe(P.Center, n.Center, Color.White, 1f, 0.5f);
                    Vfx.Glow(n.Center, D.Cor, 16f, 0.4f);
                }
                break;
            case 11:
                if (S.SB > 0f) { NPC n = Npc(S.SAlvo); if (Vivo(n)) Corrente(P.Center, n.Center); }
                Chaves(g, false);
                break;
            case 17:
                if (S.SB <= 0f || S.SSeg == null || S.SSeg.Length != 2) break;
                OndaDeCalor(S.SSeg[0], S.SSeg[1].ToRotation(), S.SB);
                break;
            case 20:
                if (S.SB > 0f) Vfx.Glow(S.SP, D.Cor, 70f, 0.2f * Math.Min(1f, S.SB / 30f));
                break;
            case 26:
                if (S.SB <= 0f || S.SLig == null) break;
                {
                    float k = Math.Min(1f, S.SB / 20f);
                    Vector2 ant = P.Center;
                    foreach (int id in S.SLig)
                    {
                        NPC n = Npc(id);
                        if (!Vivo(n)) continue;
                        Vfx.Feixe(ant, n.Center, new Color(235, 235, 255), 2f, 0.7f * k);
                        Vfx.Glow(n.Center, D.Cor, 14f, 0.5f * k);
                        ant = n.Center;
                    }
                }
                break;
            case 27:
                if ((S.SEstado != 1 && S.SCd <= 0) || S.SLig == null) break;
                {
                    float k = S.SEstado == 1 ? 1f : S.SCd / 20f;
                    Vector2 ant = P.Center;
                    for (int i = 0; i < Math.Min(S.SVar, S.SLig.Length); i++)
                    {
                        NPC n = Npc(S.SLig[i]);
                        if (!Vivo(n)) continue;
                        Vfx.Feixe(ant, n.Center, Vfx.Raio, 4f, 0.8f * k);
                        Vfx.Feixe(ant, n.Center, Color.White, 1.5f, k);
                        ant = n.Center;
                    }
                }
                break;
        }
    }

    // a onda de calor do Eclipse: um leque de arcos quentes que abre e some no fim do alcance, com o ar tremendo atrás
    public static void OndaDeCalor(Vector2 de, float ang, float sb, int ondas = OndasCalor, float alcance = OndaAlcance, float abertura = OndaAbertura, float grossura = 1f)
    {
        float tremor = Main.GameUpdateCount * 0.35f;
        for (int k = 0; k < ondas; k++)
        {
            float r = RaioOnda(sb, k);
            if (r < 30f || r > alcance) continue;
            float vida = 1f - r / alcance;
            float a = Math.Min(1f, (r - 30f) / 40f) * (0.35f + 0.65f * vida);
            const int passos = 18;
            for (int camada = 0; camada < 3; camada++)
            {
                float rr = r - camada * 14f * grossura;
                if (rr < 20f) continue;
                Color cor = camada == 0 ? new Color(255, 236, 190) : camada == 1 ? Vfx.Fogo : Vfx.Brasa;
                float larg = (camada == 0 ? 7f : camada == 1 ? 16f : 26f) * grossura;
                float alfa = a * (camada == 0 ? 0.9f : camada == 1 ? 0.6f : 0.35f);
                Vector2 ant = Vector2.Zero;
                for (int i = 0; i <= passos; i++)
                {
                    float t = i / (float)passos;
                    float aa = ang - abertura + 2f * abertura * t;
                    float onda = MathF.Sin(t * 9f + tremor + k) * 5f * grossura;
                    Vector2 q = de + aa.ToRotationVector2() * (rr + onda);
                    if (i > 0) Vfx.Feixe(ant, q, cor, larg * (0.55f + 0.45f * MathF.Sin(t * MathHelper.Pi)), alfa);
                    ant = q;
                }
            }
            Vfx.Glow(de + ang.ToRotationVector2() * r, Vfx.Fogo, 60f * grossura, 0.25f * a);
        }
    }

    static void Frente(float g, int tique)
    {
        switch (D.Num)
        {
            case 0:
                if (S.SEstado != 1) break;
                {
                    Vector2 dir = P.velocity.SafeNormalize(Vector2.UnitX);
                    MiticoProj.Sprite(Efeito("broca"), P.Center + dir * D.Tam * 0.42f, Color.White, dir.ToRotation(), 1.3f, SpriteEffects.None, 2, (int)(g / 3) % 2);
                }
                break;
            case 4:
                if (S.SB > 0f)
                {
                    NPC n = Npc(S.SAlvo);
                    if (!Vivo(n)) break;
                    float r = Math.Max(n.width, n.height) * 0.7f + 14f + MathF.Sin(g * 0.2f) * 3f;
                    Vfx.Glow(n.Center, Vfx.Agua, r * 1.2f, 0.25f);
                    Vfx.Anel(n.Center, Vfx.Agua, r, 0.8f);
                    Vfx.Estrela(n.Center + new Vector2(-r * 0.45f, -r * 0.45f), Color.White, 6f, 0f, 0.8f);
                }
                break;
            case 5:
                for (int i = 0; i < 3; i++)
                {
                    float a = g * 0.035f + i * MathHelper.TwoPi / 3f;
                    Vector2 p = P.Center + new Vector2(MathF.Cos(a) * 42f, MathF.Sin(a) * 12f - 6f);
                    float k = MathF.Sin(a) >= 0f ? 1f : 0.55f;
                    Vfx.Glow(p, Vfx.Fogo, 16f, 0.5f * k);
                    MiticoProj.Sprite(Efeito("lanterna"), p, Color.White * k, MathF.Sin(g * 0.1f + i) * 0.2f, 0.9f, SpriteEffects.None, 2, ((int)(g / 8) + i) % 2);
                }
                break;
            case 9:
                if (S.SEstado != 2 || S.SA < 4f) break;
                {
                    float t = S.SA % 12f / 12f;
                    float dir = P.spriteDirection;
                    Vector2 p = P.Center + new Vector2(dir * 34f, -4f);
                    MiticoProj.Sprite(Efeito("crescente"), p, Vfx.Soma(Color.Lerp(D.Cor, Color.White, 0.4f), 1f - t), (t - 0.5f) * 1.6f * dir, 2.4f,
                        dir < 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
                }
                break;
            case 10:
                if (S.SB > 0f)
                {
                    NPC n = Npc(S.SAlvo);
                    if (!Vivo(n)) break;
                    float k = Math.Min(1f, S.SB / 15f);
                    for (int r = 1; r <= 2; r++)
                    {
                        Vector2 p = Reflexo(n.Center, r);
                        Vfx.Glow(p, Color.White, 30f, 0.3f * k);
                        Corpo(p, Quadro(tique), new Color(200, 220, 255, 120) * k, 0f, p.X < n.Center.X ? 1f : -1f);
                    }
                }
                break;
            case 11:
                Chaves(g, true);
                break;
            case 12:
                if (S.SB > 0f)
                {
                    Vfx.Cone(BocaHidra, S.SP.X, Vfx.Fogo, 190f, 100f, 0.5f);
                    Vfx.Cone(BocaHidra, S.SP.X, Vfx.Fuligem, 150f, 60f, 0.4f);
                }
                break;
            case 13:
                if (S.SB > 0f)
                {
                    Vfx.Glow(new Vector2(S.SP.X, S.SVar), Vfx.Fogo, 26f, 0.35f);
                    Vfx.Feixe(S.SP - new Vector2(0f, 90f), S.SP, Vfx.Fogo, 18f, 0.3f);
                    Vfx.Glow(S.SP, Vfx.Fogo, 30f, 0.5f);
                    Texture2D b = Tex("Ruptura/Content/Cajados/Efeitos/bigorna");
                    Main.spriteBatch.Draw(b, S.SP - Main.screenPosition, null, Color.White, 0f, b.Size() / 2f, 1.4f, SpriteEffects.None, 0f);
                }
                break;
            case 22:
                if (S.SEstado == 1)
                {
                    float k = S.SA / 60f;
                    Vfx.Anel(P.Center, D.Cor, 200f * (1f - k) + 30f, 0.5f);
                    MiticoProj.Sprite(Efeito("poco"), P.Center, Color.White * 0.9f, g * 0.2f, 1.2f + k);
                }
                break;
            case 23:
                if (S.SB > 0f)
                {
                    Vector2 olho = OlhoLua;
                    Vector2 fim = olho + S.SP.X.ToRotationVector2() * 1000f;
                    if (S.SB > 50f)
                    {
                        float k = (100f - S.SB) / 50f;
                        Vfx.Feixe(olho, fim, D.Cor, 2f + 2f * k, 0.5f * k);
                        Vfx.Glow(olho, D.Cor, 14f + 20f * k, 0.6f);
                    }
                    else
                    {
                        float k = Math.Min(1f, S.SB / 10f);
                        Vfx.Feixe(olho, fim, D.Cor, 26f, 0.8f * k);
                        Vfx.Feixe(olho, fim, Color.White, 9f, 0.9f * k);
                        Vfx.Glow(olho, D.Cor, 40f, k);
                    }
                }
                break;
            case 25:
                if (S.SB > 0f)
                {
                    NPC n = Npc(S.SAlvo);
                    if (Vivo(n))
                    {
                        float k = 1f - S.SB / 60f;
                        Vector2 sobre = n.Top + new Vector2(0f, -30f);
                        Vfx.Anel(n.Center, Vfx.Raio, 40f + 30f * (1f - k), 0.4f + 0.5f * k);
                        Vfx.Estrela(sobre, Vfx.Raio, 12f + 8f * k, g * 0.1f, 0.8f);
                        Vfx.Glow(sobre, Vfx.Raio, 20f, 0.5f * k);
                    }
                }
                if (S.SVar > 0)
                {
                    float k = S.SVar / 12f;
                    int semente = (int)(g / 3);
                    Vfx.Relampago(S.SP + new Vector2(0f, -600f), S.SP, Vfx.Raio, 10f * k, semente, 14, 0.9f);
                    Vfx.Relampago(S.SP + new Vector2(0f, -600f), S.SP, Color.White, 4f * k, semente, 14, 1f);
                    Vfx.Glow(S.SP, Vfx.Raio, 60f * k, 0.8f * k);
                }
                break;
        }
    }

    static void Corrente(Vector2 a, Vector2 b)
    {
        Texture2D elo = Efeito("elo");
        Vector2 d = b - a;
        float rot = d.ToRotation();
        int n = Math.Max(1, (int)(d.Length() / 10f));
        for (int i = 0; i <= n; i++)
            MiticoProj.Sprite(elo, a + d * (i / (float)n), Color.White * 0.9f, rot + (i % 2 == 0 ? 0f : MathHelper.PiOver2), 1f);
        Vfx.Glow(b, D.Cor, 18f, 0.5f);
    }

    static void Chaves(float g, bool frente)
    {
        Texture2D t = Efeito("chave_luz");
        for (int i = 0; i < 3; i++)
        {
            float a = g * 0.06f + i * MathHelper.TwoPi / 3f;
            if ((MathF.Sin(a) >= 0f) != frente) continue;
            Vector2 p = ChaveP(i);
            float k = frente ? 1f : 0.6f;
            Vfx.Glow(p, D.Cor, 10f, 0.45f * k);
            MiticoProj.Sprite(t, p, Color.White * k, a * 1.5f, 1f);
        }
    }

    // a Chaga se parte ao meio no ataque: a metade roxa (esquerda) e a vermelha (direita) andam cada uma para um lado
    static void CorpoChaga(int tique, Color cor)
    {
        if (S.SB < 1f) { Corpo(P.Center, Quadro(tique), cor, P.rotation, S.SGiro); return; }
        Texture2D t = Folha;
        int q = Quadro(tique);
        int x = q % D.Colunas * D.L, y = q / D.Colunas * D.A, meio = D.L / 2;
        float esc = D.Tam / Math.Max(D.L, D.A);
        Vector2 c = P.Center - Main.screenPosition;
        Main.spriteBatch.Draw(t, c + new Vector2(-S.SB, 0f), new Rectangle(x, y, meio, D.A), cor, -S.SB * 0.004f, new Vector2(meio, D.A / 2f), esc, SpriteEffects.None, 0f);
        Main.spriteBatch.Draw(t, c + new Vector2(S.SB, 0f), new Rectangle(x + meio, y, D.L - meio, D.A), cor, S.SB * 0.004f, new Vector2(0f, D.A / 2f), esc, SpriteEffects.None, 0f);
        Vfx.Feixe(P.Center + new Vector2(-S.SB, 0f), P.Center + new Vector2(S.SB, 0f), D.Cor, 6f, 0.5f);
    }

    // a serpente: cauda e gomos (texturas do próprio chefe) e a cabeça da folha, virada para onde anda
    static void CorpoSerpente(int tique, Color cor)
    {
        if (S.SSeg == null) { Corpo(P.Center, Quadro(tique), cor, 0f, S.SGiro); return; }
        const string pasta = "Ruptura/Content/NPCs/Chefes/SerpenteDeVidro/";
        Texture2D corpo = Tex(pasta + "SerpenteDeVidroCorpo"), cauda = Tex(pasta + "SerpenteDeVidroCauda");
        float esc = D.Tam / 64f;
        for (int i = S.SSeg.Length - 1; i >= 0; i--)
        {
            Vector2 p = S.SSeg[i];
            Vector2 frente = i == 0 ? P.Center : S.SSeg[i - 1];
            float rot = (frente - p).LengthSquared() > 0.01f ? (frente - p).ToRotation() : P.rotation;
            if (i == S.SSeg.Length - 1)
                Main.spriteBatch.Draw(cauda, p - Main.screenPosition, null, cor, rot + MathHelper.Pi + MathHelper.PiOver4, cauda.Size() / 2f, esc, SpriteEffects.None, 0f);
            else
                Main.spriteBatch.Draw(corpo, p - Main.screenPosition, new Rectangle((i * 3 + P.whoAmI) % 16 * 64, 0, 64, 64), cor, rot, new Vector2(32f, 32f), esc,
                    MathF.Cos(rot) < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None, 0f);
        }
        int q = Quadro(tique);
        SpriteEffects fx = MathF.Cos(P.rotation) < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
        if (P.localAI[0] > 0f) fx |= SpriteEffects.FlipHorizontally;   // os quadros do laser olham para a esquerda
        Main.spriteBatch.Draw(Folha, P.Center - Main.screenPosition, new Rectangle(q % D.Colunas * D.L, q / D.Colunas * D.A, D.L, D.A), cor, P.rotation,
            new Vector2(D.L / 2f, D.A / 2f), esc, fx, 0f);
    }

    // os Fiandeiros: o irmão é o lacaio; a irmã fica do outro lado do centro, e o fio vai de um ao outro
    static void CorpoFiandeiros(int tique, Color cor)
    {
        Vector2 irma = IrmaP;
        Vfx.Feixe(P.Center, irma, D.Cor, 5f, 0.45f);
        Vfx.Feixe(P.Center, irma, Color.White, 1.6f, 0.8f);
        bool atk = P.localAI[0] > 0f;
        int prog = atk ? Math.Clamp((int)((51f - P.localAI[0]) / 3f), 0, 16) : tique / 5 % 9;
        Corpo(P.Center, atk ? 9 + prog : prog, cor, 0f, P.Center.X <= S.SP.X ? 1f : -1f);
        Corpo(irma, atk ? 95 + prog : 86 + prog, cor, 0f, irma.X <= S.SP.X ? 1f : -1f);
    }
}
