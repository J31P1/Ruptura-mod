using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Miticos;

// Os lacaios dos itens míticos. Rodam dentro do ProjServo (o mesmo tipo de projétil dos servos do catálogo):
// quando o item que chamou é mítico, a IA e o desenho vêm daqui.
public static class MiticoServo
{
    static NPC Npc(int i) => i >= 0 && i < Main.maxNPCs ? Main.npc[i] : default;
    static bool Vivo(NPC n) => !n.IsNull && n.active && n.life > 0;

    static void Voar(Projectile pr, Vector2 destino, float vel, float curva)
    {
        Vector2 ate = destino - pr.Center;
        pr.velocity = ate.Length() > 10f ? Vector2.Lerp(pr.velocity, ate.SafeNormalize(Vector2.Zero) * vel, curva) : pr.velocity * 0.88f;
    }

    static Vector2 Casa(Player dono, int indice) =>
        dono.Center + new Vector2(-dono.direction * (30 + indice * 22), -40f + MathF.Sin(Main.GameUpdateCount / 20f + indice) * 6f);

    public static bool AI(ProjServo s)
    {
        Projectile pr = s.Projectile;
        DefMitico d = Miticos.DoItem((int)pr.ai[1]);
        if (d == null) return false;
        Player dono = Main.player[pr.owner];
        bool temp = pr.ai[2] == 1f, meu = pr.owner == Main.myPlayer;
        int buff = ModContent.BuffType<BuffServos>();
        if (!s.SInit)
        {
            s.SInit = true;
            if (d.Num == 62 && !temp) pr.minionSlots = 2f;
            if (d.Num == 80) s.SVar = (int)EcoSorteado();
        }
        if (!temp)
        {
            if (dono.dead || !dono.active) { dono.ClearBuff(buff); return true; }
            if (dono.HasBuff(buff)) pr.timeLeft = 2;
        }
        else if (!dono.active || dono.dead) { pr.Kill(); return true; }
        s.ST++;
        if (s.SCd > 0) s.SCd--;
        pr.localAI[1]++;
        if (pr.localAI[0] > 0f) pr.localAI[0]--;

        int indice = 0, total = 0;
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == pr.owner && q.type == pr.type && q.ai[1] == pr.ai[1] && q.ai[2] == pr.ai[2])
            {
                if (q.whoAmI < pr.whoAmI) indice++;
                total++;
            }
        NPC alvo = default;
        if (dono.HasMinionAttackTargetNPC && Main.npc[dono.MinionAttackTargetNPC].CanBeChasedBy()) alvo = Main.npc[dono.MinionAttackTargetNPC];
        if (alvo.IsNull) alvo = Motor.MaisPerto(dono.Center, 700f, -1);
        if (Vector2.Distance(pr.Center, dono.Center) > 1600f) { pr.Center = Casa(dono, indice); pr.velocity = Vector2.Zero; s.SEstado = 0; }
        pr.rotation = pr.velocity.X * 0.04f;
        Lighting.AddLight(pr.Center, d.Cor.ToVector3() * 0.35f);

        switch (d.Num)
        {
            case 5: Mergulho(s, pr, dono, d, alvo, indice, 12f, 24, meu); break;
            case 22: Mergulho(s, pr, dono, d, alvo, indice, 13f, 26, meu); break;
            case 45: Mergulho(s, pr, dono, d, alvo, indice, 9f, 30, meu); break;
            case 61: Mergulho(s, pr, dono, d, alvo, indice, 12f, 28, meu); break;
            case 25:
                if (temp) Mergulho(s, pr, dono, d, alvo, indice, 10f, 30, meu);
                else Atirador(s, pr, dono, d, alvo, indice, d.Origem, 40, meu);
                break;
            case 80: Atirador(s, pr, dono, d, alvo, indice, (Origem)Math.Max(0, s.SVar), 34, meu); break;
            case 18: Sino(s, pr, dono, d, alvo, indice, meu); break;
            case 32: Imitador(s, pr, dono, d, alvo, indice, meu); break;
            case 62: Navio(s, pr, dono, d, alvo, indice, meu); break;
            case 67: Fragmento(s, pr, dono, d, alvo, indice, total, meu); break;
            case 70: Mao(s, pr, dono, d, alvo, indice, meu); break;
            case 77: Jurado(s, pr, dono, d, alvo, indice, total, meu); break;
            default: Mergulho(s, pr, dono, d, alvo, indice, 11f, 28, meu); break;
        }
        return true;
    }

    // Eco dos Derrotados: um chefe que já caiu neste mundo
    static Origem EcoSorteado()
    {
        int n = 0;
        Origem escolhido = Origem.Ferromandibula;
        for (int i = 0; i < Miticos.Todos.Length; i += 3)
        {
            DefMitico m = Miticos.Todos[i];
            if (m.Num / 3 >= 24 || !RupturaWorldSystem.Derrotado(m.Chefe)) continue;   // só chefes com lacaio desenhado
            n++;
            if (Main.rand.NextBool(n)) escolhido = m.Origem;
        }
        return escolhido;
    }

    // ---- voa até o inimigo, bate e recua
    static void Mergulho(ProjServo s, Projectile pr, Player dono, DefMitico d, NPC alvo, int indice, float vel, int recarga, bool meu)
    {
        if (alvo.IsNull)
        {
            Voar(pr, Casa(dono, indice), 9f, 0.1f);
            pr.spriteDirection = dono.direction;
            s.SEstado = 0;
            return;
        }
        Vector2 ate = alvo.Center - pr.Center;
        pr.spriteDirection = ate.X >= 0f ? 1 : -1;
        if (s.SEstado == 0)
        {
            Voar(pr, alvo.Center, vel, 0.14f);
            if (ate.Length() < 30f + alvo.width * 0.4f && s.SCd <= 0)
            {
                if (meu)
                {
                    Poderes.Ferir(dono, alvo, pr.damage, true, 2f);
                    MiticosNPC mn = alvo.GetGlobalNPC<MiticosNPC>();
                    if (d.Num == 5) mn.MarcaServo = 300;
                    else if (d.Num == 22) alvo.AddBuff(BuffID.Frostburn, 180);
                    else if (d.Num == 45) alvo.AddBuff(BuffID.Poisoned, 240);
                }
                Vfx.Estouro(alvo.Center, d.Cor, 14f, 5, false);
                s.SCd = recarga;
                pr.localAI[0] = 20f;
                pr.velocity = -ate.SafeNormalize(Vector2.UnitX) * 6f + Main.rand.NextVector2Circular(3f, 3f);
                s.SEstado = 1;
                s.SA = 12f;
            }
        }
        else
        {
            pr.velocity *= 0.96f;
            if (--s.SA <= 0f) s.SEstado = 0;
        }
    }

    // ---- paira perto do inimigo e atira os projéteis do tema
    static void Atirador(ProjServo s, Projectile pr, Player dono, DefMitico d, NPC alvo, int indice, Origem origem, int cadencia, bool meu)
    {
        Vector2 destino = !alvo.IsNull ? alvo.Center + new Vector2(0f, -90f).RotatedBy(indice * 0.7f) : Casa(dono, indice);
        Voar(pr, destino, !alvo.IsNull ? 10f : 8f, 0.08f);
        pr.spriteDirection = !alvo.IsNull ? (alvo.Center.X >= pr.Center.X ? 1 : -1) : dono.direction;
        if (alvo.IsNull || ++s.SA < cadencia || !meu) return;
        s.SA = 0f;
        Tema t = Tema.De(origem);
        Vector2 v = (alvo.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 10f;
        int i = Projectile.NewProjectile(pr.GetSource_FromThis(), pr.Center, v, ModContent.ProjectileType<ProjDisparo>(), pr.damage, 2f, pr.owner,
            t.Projetil(indice + s.ST / cadencia), ProjDisparo.Efeito | ProjDisparo.DaOrigem(origem), 0);
        if (i >= 0 && i < Main.maxProjectiles)
        {
            Main.projectile[i].DamageType = DamageClass.Summon;
            Main.projectile[i].GetGlobalProjectile<GeradosProjetil>().Mitico = d.Num;
        }
        pr.localAI[0] = 27f;
    }

    // ---- Badalo Invertido: o sino toca sobre o inimigo; os fracos sobem e despencam
    static void Sino(ProjServo s, Projectile pr, Player dono, DefMitico d, NPC alvo, int indice, bool meu)
    {
        Vector2 destino = !alvo.IsNull ? alvo.Top + new Vector2(0f, -70f) : Casa(dono, indice);
        Voar(pr, destino, 10f, 0.1f);
        pr.spriteDirection = dono.direction;
        if (alvo.IsNull || s.SCd > 0 || Vector2.Distance(pr.Center, alvo.Center) > 150f + alvo.height * 0.5f) return;
        s.SCd = 90;
        pr.localAI[0] = 24f;
        SoundEngine.PlaySound(SoundID.Item35, pr.Center);
        Vfx.Choque(pr.Center, d.Cor, 150f, 22, 2);
        if (!meu) return;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (n.friendly || n.dontTakeDamage || n.lifeMax <= 5 || Vector2.Distance(n.Center, pr.Center) > 150f + Math.Max(n.width, n.height) * 0.5f) continue;
            Poderes.Ferir(dono, n, pr.damage, true);
            if (n.boss || n.knockBackResist <= 0f) continue;
            // de ponta-cabeça: sobe com o toque e bate no chão logo depois
            n.velocity.Y = -9f * Math.Max(0.4f, n.knockBackResist);
            n.GetGlobalNPC<GeradosNPC>().Agendar(dono.whoAmI, 30, Math.Max(1, pr.damage / 2), DamageClass.Summon, DustID.Water, false);
        }
    }

    // ---- Caco que Te Imita: atira toda vez que o jogador ataca
    static void Imitador(ProjServo s, Projectile pr, Player dono, DefMitico d, NPC alvo, int indice, bool meu)
    {
        Vector2 casa = dono.Center + new Vector2(-dono.direction * (26 + indice * 18), -34f - indice % 2 * 14f + MathF.Sin(Main.GameUpdateCount / 16f + indice) * 4f);
        Voar(pr, casa, 12f, 0.2f);
        pr.spriteDirection = dono.direction;
        if (!meu || s.SCd > 0 || !dono.GetModPlayer<MiticosPlayer>().Atacou) return;
        s.SCd = 24;
        pr.localAI[0] = 10f;
        Vector2 para = !alvo.IsNull ? alvo.Center : Main.MouseWorld;
        Poderes.Proj(dono, d, MP.Bala, pr.Center, (para - pr.Center).SafeNormalize(Vector2.UnitX) * 13f, pr.damage, 2f);
        Vfx.Estrela(pr.Center, Color.White, 12f);
    }

    // ---- Diário de Bordo: o navio fantasma dá bordadas de três balas
    static void Navio(ProjServo s, Projectile pr, Player dono, DefMitico d, NPC alvo, int indice, bool meu)
    {
        float lado = indice % 2 == 0 ? 1f : -1f;
        Vector2 destino = !alvo.IsNull ? new Vector2(alvo.Center.X - 150f * lado, alvo.Center.Y - 140f - indice * 20f)
            : dono.Center + new Vector2(-dono.direction * 54f, -110f - indice * 46f);
        destino.Y += MathF.Sin(Main.GameUpdateCount / 26f + indice) * 6f;
        Voar(pr, destino, 8f, 0.06f);
        pr.spriteDirection = !alvo.IsNull ? (alvo.Center.X >= pr.Center.X ? 1 : -1) : dono.direction;
        pr.rotation = pr.velocity.X * 0.015f;
        if (alvo.IsNull || ++s.SA < 70f || !meu) return;
        s.SA = 0f;
        pr.localAI[0] = 20f;
        Vector2 mira = (alvo.Center - pr.Center).SafeNormalize(Vector2.UnitX);
        for (int i = -1; i <= 1; i++)
            Poderes.Proj(dono, d, MP.Bala, pr.Center + new Vector2(i * 8f, 6f), mira.RotatedBy(0.12f * i) * 11f, pr.damage, 3f);
        SoundEngine.PlaySound(SoundID.Item38, pr.Center);
        Vfx.Soltar(Vfx.PFumaca, pr.Center, mira * 2f, d.Cor * 0.4f, 30f, 30, 0.8f);
    }

    // ---- Fragmento Orbital: gira em volta do jogador, parte quando ele ataca e se recompõe depois
    static void Fragmento(ProjServo s, Projectile pr, Player dono, DefMitico d, NPC alvo, int indice, int total, bool meu)
    {
        if (s.SEstado == 2)
        {
            pr.Center = dono.Center;
            pr.velocity = Vector2.Zero;
            if (--s.SA <= 0f) { s.SEstado = 0; Vfx.Estouro(dono.Center, d.Cor, 16f, 6, false); }
            return;
        }
        if (s.SEstado == 1)
        {
            NPC n = Npc(s.SAlvo);
            if (!Vivo(n)) { s.SEstado = 0; return; }
            Vector2 ate = n.Center - pr.Center;
            pr.velocity = ate.SafeNormalize(Vector2.UnitX) * 18f;
            pr.rotation += 0.4f;
            Vfx.Soltar(Vfx.PGlow, pr.Center, Vector2.Zero, d.Cor, 16f, 10);
            if (ate.Length() < 26f + n.width * 0.4f)
            {
                if (meu) Poderes.Explodir(dono, d, pr.Center, 64f, pr.damage * 3, d.Cor);
                s.SEstado = 2;
                s.SA = 180f;
            }
            return;
        }
        float ang = Main.GameUpdateCount * 0.05f + indice * MathHelper.TwoPi / Math.Max(1, total);
        Vector2 destino = dono.Center + ang.ToRotationVector2() * 62f;
        pr.velocity = (destino - pr.Center) * 0.35f;
        pr.rotation = ang * 2f;
        if (!meu) return;
        if (s.SCd <= 0)
            foreach (NPC n in Main.ActiveNPCs)
                if (n.CanBeChasedBy() && n.Hitbox.Intersects(pr.Hitbox))
                {
                    Poderes.Ferir(dono, n, Math.Max(1, (int)(pr.damage * 0.6f)), true);
                    s.SCd = 20;
                    break;
                }
        if (dono.GetModPlayer<MiticosPlayer>().Atacou && !alvo.IsNull && Vector2.Distance(alvo.Center, dono.Center) < 600f)
        {
            s.SEstado = 1;
            s.SAlvo = alvo.whoAmI;
            SoundEngine.PlaySound(SoundID.Item9, pr.Center);
        }
    }

    // ---- Mão que Agarra: segura e esmaga os fracos; nos chefes, bate
    static void Mao(ProjServo s, Projectile pr, Player dono, DefMitico d, NPC alvo, int indice, bool meu)
    {
        if (s.SEstado == 1)
        {
            NPC n = Npc(s.SAlvo);
            if (!Vivo(n)) { s.SEstado = 0; s.SCd = 20; return; }
            GeradosNPC g = n.GetGlobalNPC<GeradosNPC>();
            g.Parado = Math.Max(g.Parado, 2);
            n.velocity = Vector2.Zero;
            pr.Center = n.Center;
            pr.velocity = Vector2.Zero;
            pr.localAI[0] = 5f;
            s.SA--;
            if (meu && (int)s.SA % 20 == 0) Poderes.Ferir(dono, n, Math.Max(1, (int)(pr.damage * 0.8f)), true);
            if (s.SA <= 0f)
            {
                if (meu) Poderes.Ferir(dono, n, (int)(pr.damage * 1.5f), true);
                Vfx.Estouro(n.Center, d.Cor, 30f, 10);
                if (n.active) n.velocity = new Vector2(0f, 12f);
                s.SEstado = 0;
                s.SCd = 45;
            }
            return;
        }
        if (alvo.IsNull)
        {
            Voar(pr, Casa(dono, indice), 9f, 0.1f);
            pr.spriteDirection = dono.direction;
            return;
        }
        Vector2 ate = alvo.Center - pr.Center;
        pr.spriteDirection = ate.X >= 0f ? 1 : -1;
        Voar(pr, alvo.Center, 11f, 0.12f);
        if (ate.Length() > 34f + alvo.width * 0.4f || s.SCd > 0) return;
        if (!alvo.boss && alvo.knockBackResist > 0f && alvo.width <= 90)
        {
            s.SEstado = 1;
            s.SA = 60f;
            s.SAlvo = alvo.whoAmI;
            SoundEngine.PlaySound(SoundID.Item103, pr.Center);
        }
        else
        {
            if (meu) Poderes.Ferir(dono, alvo, pr.damage, true, 4f);
            Vfx.Estouro(alvo.Center, d.Cor, 18f, 6, false);
            s.SCd = 30;
            pr.localAI[0] = 12f;
            pr.velocity = -ate.SafeNormalize(Vector2.UnitX) * 7f;
        }
    }

    // ---- Júri de Porcelana: cada jurado atira sozinho; a cada 5 s o júri vota um elemento e todos disparam uma salva
    static void Jurado(ProjServo s, Projectile pr, Player dono, DefMitico d, NPC alvo, int indice, int total, bool meu)
    {
        Vector2 casa = dono.Center + new Vector2(-dono.direction * (34 + indice * 24), -46f + MathF.Sin(Main.GameUpdateCount / 22f + indice) * 4f);
        Voar(pr, casa, 12f, 0.15f);
        pr.spriteDirection = !alvo.IsNull ? (alvo.Center.X >= pr.Center.X ? 1 : -1) : dono.direction;
        uint t = Main.GameUpdateCount;
        if (s.SA > 0f) s.SA--;
        if (t % 300 == 0)
        {
            s.SVar = (int)((t / 300 * 7 + (uint)pr.owner) % 3);
            s.SA = 60f;
            if (alvo.IsNull || !meu) return;
            int dano = total >= 3 ? pr.damage * 2 : pr.damage;
            Vector2 mira = (alvo.Center - pr.Center).SafeNormalize(Vector2.UnitX);
            for (int i = -1; i <= 1; i++)
                Poderes.Proj(dono, d, MP.Bala, pr.Center, mira.RotatedBy(0.15f * i) * 11f, dano, 2f, s.SVar);
            pr.localAI[0] = 20f;
            SoundEngine.PlaySound(SoundID.Item37, pr.Center);
        }
        else if (!alvo.IsNull && meu && t % 50 == (uint)(indice * 13 % 50))
        {
            int el = s.SVar >= 0 ? s.SVar : indice % 3;
            Poderes.Proj(dono, d, MP.Bala, pr.Center, (alvo.Center - pr.Center).SafeNormalize(Vector2.UnitX) * 11f, pr.damage, 2f, el);
            pr.localAI[0] = 12f;
        }
    }

    // ================================================================== desenho
    public static void Desenhar(ProjServo s, Color luz)
    {
        Projectile pr = s.Projectile;
        DefMitico d = Miticos.DoItem((int)pr.ai[1]);
        if (d == null) return;
        bool temp = pr.ai[2] == 1f, atacando = pr.localAI[0] > 0f;
        int dir = pr.spriteDirection == 0 ? 1 : pr.spriteDirection;
        int tique = (int)pr.localAI[1] + pr.whoAmI * 7;
        Color c = Color.Lerp(luz, Color.White, 0.35f);
        Color fantasma = new Color(170, 255, 255, 150);
        Vector2 centro = pr.Center;
        float g = Main.GameUpdateCount;
        SpriteEffects fx = dir > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
        switch (d.Num)
        {
            case 5:
                Vfx.Glow(centro, d.Cor, 16f, 0.3f);
                Lacaios.Desenhar(Origem.MariposaDaVelaMorta, centro, tique, atacando, dir, c, 30f, pr.rotation);
                break;
            case 22:
                Vfx.Glow(centro, d.Cor, 22f, 0.35f);
                Lacaios.Desenhar(Origem.MatriarcaDaGeada, centro, tique, atacando, dir, fantasma, 34f, pr.rotation);
                break;
            case 25:
            {
                // os fios da marionete sobem até a cruzeta
                Vector2 topo = centro + new Vector2(0f, -70f);
                for (int i = -1; i <= 1; i++)
                    Vfx.Feixe(centro + new Vector2(i * 10f, -6f), topo + new Vector2(i * 5f, 0f), d.Cor, 2f, 0.6f);
                MiticoProj.Sprite(MiticoProj.E("cruzeta"), topo, c, MathF.Sin(g * 0.08f + pr.whoAmI) * 0.2f, 1f);
                Lacaios.Desenhar(Origem.LeviataDeCordas, centro, tique, atacando, dir, temp ? new Color(200, 160, 255, 170) : c, temp ? 30f : 38f,
                    pr.rotation + (temp ? MathF.Sin(g * 0.3f + pr.whoAmI) * 0.4f : 0f));
                break;
            }
            case 45:
                Vfx.Glow(centro, d.Cor, 16f, 0.3f);
                Lacaios.Desenhar(Origem.RainhaMicelia, centro, tique, atacando, dir, c, 28f, pr.rotation);
                break;
            case 61:
                Vfx.Glow(centro, d.Cor, 24f, 0.35f);
                Lacaios.Desenhar(Origem.AlmiranteAfogado, centro, tique, atacando, dir, fantasma, 40f, pr.rotation);
                break;
            case 80:
            {
                Origem o = (Origem)Math.Max(0, s.SVar);
                Vfx.Glow(centro, Tema.De(o).Cor, 26f, 0.35f);
                Lacaios.Desenhar(o, centro - pr.velocity * 1.5f, tique, atacando, dir, new Color(200, 200, 255, 60), 42f, pr.rotation);
                Lacaios.Desenhar(o, centro, tique, atacando, dir, new Color(230, 230, 255, 190), 42f, pr.rotation);
                break;
            }
            case 18:
                Vfx.Glow(centro, d.Cor, 20f, 0.3f);
                MiticoProj.Sprite(MiticoProj.E("sino"), centro, c, atacando ? MathF.Sin(pr.localAI[0] * 0.8f) * 0.5f : pr.rotation, 1f, SpriteEffects.FlipVertically, 2, atacando ? 1 : 0);
                break;
            case 32:
                Vfx.Glow(centro, d.Cor, 18f, 0.35f);
                MiticoProj.Sprite(MiticoProj.E("caco_servo"), centro, Color.White * 0.95f, MathF.Sin(g * 0.05f + pr.whoAmI) * 0.2f, atacando ? 1.15f : 1f, fx);
                break;
            case 62:
                Vfx.Glow(centro, d.Cor, 34f, 0.3f);
                MiticoProj.Sprite(MiticoProj.E("navio"), centro, fantasma, pr.rotation, 1f, fx, 2, tique / 10);
                break;
            case 67:
                if (s.SEstado == 2) break;
                Vfx.Glow(centro, d.Cor, 16f, s.SEstado == 1 ? 0.7f : 0.35f);
                MiticoProj.Sprite(MiticoProj.E("fragmento"), centro, c, pr.rotation, 1f);
                break;
            case 70:
                Vfx.Glow(centro, d.Cor, 26f, 0.35f);
                MiticoProj.Sprite(MiticoProj.E("mao_lua"), centro, Color.White, s.SEstado == 1 ? 0f : pr.rotation, 1f, fx, 2, s.SEstado == 1 || atacando ? 1 : 0);
                break;
            case 77:
            {
                MiticoProj.Sprite(MiticoProj.E("jurado"), centro, c, pr.rotation, 1f, fx, 2, atacando ? 1 : 0);
                if (s.SA > 0f && s.SVar >= 0)
                {
                    // a plaquinha do voto, da cor do elemento
                    Color el = s.SVar == 0 ? Vfx.Fogo : s.SVar == 1 ? Vfx.Gelo : Vfx.Raio;
                    Vector2 placa = centro + new Vector2(0f, -24f);
                    Vfx.Glow(placa, el, 12f, 0.8f * Math.Min(1f, s.SA / 15f));
                    Vfx.Estrela(placa, el, 9f, g * 0.1f, Math.Min(1f, s.SA / 15f));
                }
                break;
            }
            default:
                Lacaios.Desenhar(d.Origem, centro, tique, atacando, dir, c, 36f, pr.rotation);
                break;
        }
    }
}
