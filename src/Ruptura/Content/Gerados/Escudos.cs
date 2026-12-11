using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Gerados;

// 0.7.2: os escudos. Cada escudo tem uma habilidade na pancada (16 tipos) e uma passiva (12 tipos), e não existem
// dois escudos com o mesmo par. A passiva vale com o escudo na mão ou equipado como acessório.
// (Até a 0.7.1 todos faziam a mesma coisa e soltavam faíscas em linha que pareciam mini lasers.)
public static class Escudos
{
    public const int NHabilidades = 16, NPassivas = 12;

    static Dictionary<string, int> indices;

    // posição do escudo entre os escudos da mesma família (de mão ou acessório), na ordem dos nomes
    public static int Indice(DefItem d)
    {
        if (indices == null)
        {
            indices = new Dictionary<string, int>();
            foreach (Familia f in new[] { Familia.Escudo, Familia.EscudoAcc })
            {
                var l = new List<string>();
                foreach (DefItem x in Dados.Todos())
                    if (x.Familia == f) l.Add(x.Id);
                l.Sort(StringComparer.Ordinal);
                // os acessórios começam depois, para não repetir os pares dos escudos de mão
                int base0 = f == Familia.EscudoAcc ? 131 : 0;
                for (int i = 0; i < l.Count; i++) indices[l[i]] = (base0 + i) % 192;
            }
        }
        return indices.TryGetValue(d.Id, out int k) ? k : Arte.Hash(d.Id) % 192;
    }

    // com até 192 escudos, (i % 16, (i / 16 + i) % 12) nunca se repete
    public static int Habilidade(DefItem d) => Indice(d) % NHabilidades;
    public static int Passiva(DefItem d) { int i = Indice(d); return (i / NHabilidades + i) % NPassivas; }

    public static void Limpar() => indices = null;

    // ---------------------------------------------------------------- textos
    public static readonly string[] HabPt =
    {
        "Pancada: devolve os tiros inimigos que estiverem na frente contra quem atirou",
        "Pancada: solta 8 espinhos em leque para a frente",
        "Pancada: ergue uma cúpula de luz que cura um pouco e dá defesa extra por 3 s",
        "Pancada: uma onda de choque corre para a frente estourando no caminho",
        "Pancada: levanta uma muralha de gelo na frente que fere e deixa lento",
        "Pancada: um raio cai no inimigo mais perto da frente",
        "Pancada: abre um poço de gravidade na frente que puxa os inimigos",
        "Pancada: avança em chamas e deixa o chão queimando atrás",
        "Pancada: uma bolha desfaz todos os tiros inimigos em volta",
        "Pancada: solta uma nuvem venenosa na frente",
        "Pancada: congela no tempo os inimigos da frente por 1 s",
        "Pancada: 5 estrelas sobem e caem sobre os inimigos",
        "Pancada: o chão treme em 3 estouros que avançam para a frente",
        "Pancada: um reflexo do escudo corta para a frente em meia-lua",
        "Pancada: o escudo é arremessado, ricocheteia e volta para a mão",
        "Pancada: estouro corrompido que deixa os inimigos vulneráveis",
    };
    public static readonly string[] HabEn =
    {
        "Bash: sends enemy shots in front back at whoever fired them",
        "Bash: fires 8 thorns in a forward fan",
        "Bash: raises a dome of light that heals a little and gives extra defense for 3 s",
        "Bash: a shockwave runs forward, bursting along the way",
        "Bash: raises an ice wall in front that hurts and slows",
        "Bash: lightning strikes the nearest enemy in front",
        "Bash: opens a gravity well in front that pulls enemies in",
        "Bash: charges forward in flames, leaving the ground burning behind",
        "Bash: a bubble destroys every enemy shot around you",
        "Bash: releases a poison cloud in front",
        "Bash: freezes enemies in front in time for 1 s",
        "Bash: 5 stars rise and fall onto enemies",
        "Bash: the ground shakes in 3 bursts that move forward",
        "Bash: a reflection of the shield slashes forward in a crescent",
        "Bash: the shield is thrown, bounces and returns to your hand",
        "Bash: a corrupted burst that leaves enemies vulnerable",
    };
    public static readonly string[] PasPt =
    {
        "+4 de defesa",
        "Regenera vida mais rápido",
        "Devolve metade do dano de contato a quem bate em você",
        "Imune a empurrões",
        "Recebe 8% menos dano",
        "+10% de velocidade de movimento",
        "A cada 4 s, desfaz o próximo tiro inimigo que encostar em você",
        "Inimigos perto de você recebem o mal da origem do escudo",
        "Ao levar dano, solta estilhaços de volta",
        "Imune a queimaduras e congelamento",
        "+5% de dano",
        "Brilha no escuro e dá +5% de chance de crítico",
    };
    public static readonly string[] PasEn =
    {
        "+4 defense",
        "Regenerates life faster",
        "Returns half the contact damage to whoever hits you",
        "Immune to knockback",
        "Take 8% less damage",
        "+10% movement speed",
        "Every 4 s, destroys the next enemy shot that touches you",
        "Enemies near you get the shield origin's affliction",
        "When hurt, fires shards back",
        "Immune to burning and freezing",
        "+5% damage",
        "Glows in the dark and gives +5% critical strike chance",
    };

    // ---------------------------------------------------------------- passiva (na mão ou equipado)
    public static void AplicarPassiva(Player p, DefItem d)
    {
        GeradosPlayer gp = p.GetModPlayer<GeradosPlayer>();
        if (!gp.EscudosFeitos.Add(d.Id)) return;   // o mesmo escudo na mão e equipado não conta duas vezes
        switch (Passiva(d))
        {
            case 0: p.statDefense += 4; break;
            case 1: p.lifeRegen += 4; break;
            case 2: p.thorns += 0.5f; break;
            case 3: p.noKnockback = true; break;
            case 4: p.endurance += 0.08f; break;
            case 5: p.moveSpeed += 0.1f; break;
            case 6: gp.EscudoTiroDef = d; break;
            case 7:
                if (Main.GameUpdateCount % 30 == 0)
                    foreach (NPC n in Main.ActiveNPCs)
                        if (!n.friendly && n.lifeMax > 5 && !n.dontTakeDamage && Vector2.Distance(n.Center, p.Center) < Regua.P(4.5f))
                            n.AddBuff(d.Tema.Debuff, 90);
                if (!Main.dedServ && Main.GameUpdateCount % 8 == 0)
                {
                    float a = Main.GameUpdateCount * 0.06f;
                    Vfx.Soltar(Vfx.PGlow, p.Center + new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.4f) * Regua.P(4.5f), Vector2.Zero, d.Tema.Cor * 0.4f, 30f, 16);
                }
                break;
            case 8: gp.EscudoContraDef = d; break;
            case 9:
                p.buffImmune[BuffID.OnFire] = p.buffImmune[BuffID.OnFire3] = p.buffImmune[BuffID.Burning] = true;
                p.buffImmune[BuffID.Frostburn] = p.buffImmune[BuffID.Frostburn2] = p.buffImmune[BuffID.Chilled] = p.buffImmune[BuffID.Frozen] = true;
                break;
            case 10: p.GetDamage(DamageClass.Generic) += 0.05f; break;
            default:
                p.GetCritChance(DamageClass.Generic) += 5f;
                Lighting.AddLight(p.Center, d.Tema.Cor.ToVector3() * 0.9f);
                break;
        }
    }

    // passiva 6: desfaz um tiro inimigo que encosta (chamado todo tick pelo GeradosPlayer)
    public static void DesfazerTiro(Player p, GeradosPlayer gp)
    {
        if (gp.EscudoTiroDef == null || gp.EscudoTiroCd > 0) return;
        Rectangle r = p.Hitbox;
        r.Inflate(10, 10);
        foreach (Projectile q in Main.ActiveProjectiles)
        {
            if (!q.hostile || q.friendly || q.damage <= 0 || q.width > 160 || !q.Hitbox.Intersects(r)) continue;
            q.Kill();
            gp.EscudoTiroCd = 240;
            if (!Main.dedServ)
            {
                float antes = Regua.Abrir(Regua.Efeito);
                try { FxTema.Explosao(q.Center, FxTema.De(gp.EscudoTiroDef), FxTema.CorDe(gp.EscudoTiroDef), 6f, q.whoAmI); }
                finally { Regua.Fechar(antes); }
                SonsItens.Classe("aparar_perfeito", p.Center, 0.6f, 0.2f);
            }
            break;
        }
    }

    // passiva 8: ao levar dano, estilhaços de volta
    public static void ContraAtacar(Player p, GeradosPlayer gp)
    {
        DefItem d = gp.EscudoContraDef;
        if (d == null || p.whoAmI != Main.myPlayer || !gp.Livre("escudo_contra", 45)) return;
        int dano = Math.Max(1, ItemGerado.DanoFinal(d));
        for (int i = 0; i < 6; i++)
            Estilo.Tiro(p, d, p.Center, (MathHelper.TwoPi * i / 6f).ToRotationVector2() * 11f, dano, ProjDisparo.Atravessa);
    }

    // ---------------------------------------------------------------- habilidade na pancada
    // frente = centro do escudo; mira = direção; forte = terceira pancada do combo
    public static void Bater(Player p, DefItem d, int item, Vector2 frente, Vector2 mira, int dano, DamageClass c, bool forte)
    {
        if (p.whoAmI != Main.myPlayer) return;
        Visual vis = FxTema.De(d);
        Color cor = FxTema.CorDe(d);
        float k = forte ? 1.5f : 1f;
        float m = Regua.DoItem(d);
        Vector2 longe = frente + mira * Regua.P(4f);
        switch (Habilidade(d))
        {
            case 0: // refletir
            {
                int n = 0;
                foreach (Projectile q in Main.ActiveProjectiles)
                {
                    if (!q.hostile || q.friendly || q.damage <= 0 || q.width > 160) continue;
                    Vector2 rel = q.Center - frente;
                    if (rel.Length() > Regua.P(5f) * k || Vector2.Dot(rel.SafeNormalize(mira), mira) < -0.2f) continue;
                    q.hostile = false; q.friendly = true; q.owner = p.whoAmI;
                    q.velocity = -q.velocity * 1.3f;
                    q.damage = Math.Max(q.damage, dano / 2);
                    q.netUpdate = true;
                    if (++n >= 12) break;
                }
                Fx(frente, Visual.Puro, cor, 14f * k, m);
                break;
            }
            case 1: // espinhos
                for (int i = 0; i < 8; i++)
                    Estilo.Tiro(p, d, frente, mira.RotatedBy((i - 3.5f) * 0.14f) * 13f, (int)(dano * 0.45f * k), ProjDisparo.Atravessa);
                Fx(frente, vis, cor, 8f, m);
                break;
            case 2: // cúpula sagrada
                p.Heal(Math.Max(2, (int)(p.statLifeMax2 * 0.03f * k)));
                p.GetModPlayer<GeradosPlayer>().Escudo = (int)(180 * k);
                Fx(p.Center, Visual.Sagrado, cor, 22f * k, m);
                SonsItens.Classe("aura_fe", p.Center, 0.7f, 0.1f);
                break;
            case 3: // onda de choque
                Estilo.Novo(p, EstiloProj.Fissura, frente, mira * 14f, (int)(dano * 0.5f * k), item, 0f, c);
                break;
            case 4: // muralha de gelo
            {
                int i = Projectile.NewProjectile(p.GetSource_FromThis(), frente + mira * Regua.P(2f), Vector2.Zero, Estilo.TipoEfeito,
                    (int)(dano * 0.35f * k), 2f, p.whoAmI, (int)ModoEfeito.Barreira, (int)d.Origem, 0);
                if (i >= 0 && i < Main.maxProjectiles) Main.projectile[i].DamageType = c;
                foreach (NPC n in Main.ActiveNPCs)
                    if (n.CanBeChasedBy() && Vector2.Distance(n.Center, longe) < Regua.P(4f)) n.AddBuff(BuffID.Frostburn, 180);
                Fx(frente + mira * Regua.P(2f), Visual.Glacial, cor, 14f, m);
                break;
            }
            case 5: // raio
            {
                NPC alvo = Motor.MaisPerto(longe, Regua.P(10f), -1);
                Estilo.Novo(p, EstiloProj.Raio, !alvo.IsNull ? alvo.Center : longe, Vector2.Zero, (int)(dano * 1.1f * k), item, 0f, c);
                break;
            }
            case 6: // gravidade
            {
                int i = Projectile.NewProjectile(p.GetSource_FromThis(), longe, Vector2.Zero, Estilo.TipoEfeito, 0, 0f, p.whoAmI, (int)ModoEfeito.Fenda, (int)d.Origem, 0);
                Fx(longe, Visual.Abissal, cor, 12f, m);
                break;
            }
            case 7: // investida em chamas
            {
                p.velocity = new Vector2(mira.X * 14f, Math.Min(p.velocity.Y, mira.Y * 6f));
                p.GiveImmuneTimeForCollisionAttack(24);
                int i = Projectile.NewProjectile(p.GetSource_FromThis(), p.Bottom - new Vector2(0f, 20f), Vector2.Zero, Estilo.TipoEfeito,
                    Math.Max(1, (int)(dano * 0.2f)), 0f, p.whoAmI, (int)ModoEfeito.Zona, (int)d.Origem, 0);
                if (i >= 0 && i < Main.maxProjectiles) Main.projectile[i].DamageType = c;
                Fx(frente, Visual.Igneo, cor, 12f, m);
                break;
            }
            case 8: // bolha
            {
                float r = Regua.P(6f) * k;
                foreach (Projectile q in Main.ActiveProjectiles)
                    if (q.hostile && !q.friendly && q.damage > 0 && q.width <= 160 && Vector2.Distance(q.Center, p.Center) < r) q.Kill();
                Fx(p.Center, Visual.Aquatico, cor, 24f * k, m);
                break;
            }
            case 9: // veneno
                Estilo.Novo(p, EstiloProj.Nuvem, longe, Vector2.Zero, Math.Max(1, (int)(dano * 0.25f * k)), item, 60f, c);
                Fx(longe, Visual.Venenoso, cor, 10f, m);
                break;
            case 10: // tempo
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (n.friendly || !n.active || n.dontTakeDamage) continue;
                    Vector2 rel = n.Center - frente;
                    if (rel.Length() < Regua.P(7f) * k && Vector2.Dot(rel.SafeNormalize(mira), mira) > -0.1f)
                        n.GetGlobalNPC<GeradosNPC>().Parado = n.boss ? 15 : (int)(60 * k);
                }
                Fx(longe, Visual.Puro, Color.White, 18f * k, m);
                break;
            case 11: // estrelas
                for (int i = 0; i < 5; i++)
                {
                    NPC alvo = Motor.MaisPerto(longe + Main.rand.NextVector2Circular(200f, 200f), Regua.P(12f), -1);
                    Vector2 ponto = !alvo.IsNull ? alvo.Center : longe + new Vector2((i - 2) * 60f, 0f);
                    Vector2 de = ponto + new Vector2(Main.rand.NextFloat(-160f, 160f), -Regua.P(11f));
                    Estilo.Tiro(p, d, de, (ponto - de).SafeNormalize(Vector2.UnitY) * 16f, (int)(dano * 0.5f * k), ProjDisparo.Atravessa | ProjDisparo.Grande);
                }
                Fx(frente, Visual.Cosmico, cor, 10f, m);
                break;
            case 12: // terremoto
                for (int i = 0; i < 3; i++)
                    Estilo.Novo(p, EstiloProj.Rombo, frente + mira * Regua.P(2.5f) * (i + 1), Vector2.Zero, (int)(dano * 0.6f * k), item, 20f + 5f * i, c);
                TremorTela.Somar(5f);
                break;
            case 13: // reflexo em meia-lua
            {
                int i = Estilo.Novo(p, EstiloProj.Lamina, frente, mira * 13f, (int)(dano * 0.9f * k), item, 0f, c);
                if (i >= 0) { Main.projectile[i].scale = 3.2f * k; Vector2 cc = Main.projectile[i].Center; Main.projectile[i].Resize((int)(140 * k), (int)(140 * k)); Main.projectile[i].Center = cc; }
                break;
            }
            case 14: // arremesso do escudo
            {
                int i = Projectile.NewProjectile(p.GetSource_FromThis(), frente, mira * 15f, ModContent.ProjectileType<ProjArremesso>(), (int)(dano * 1.1f * k), 6f, p.whoAmI, 1, 1, item);
                if (i >= 0 && i < Main.maxProjectiles) { Main.projectile[i].DamageType = c; Main.projectile[i].GetGlobalProjectile<GeradosProjetil>().DeEfeito = true; }
                break;
            }
            default: // estouro corrompido
                foreach (NPC n in Main.ActiveNPCs)
                    if (n.CanBeChasedBy() && Vector2.Distance(n.Center, longe) < Regua.P(5f) * k)
                    {
                        Motor.Golpe(p, n, (int)(dano * 0.7f * k), c, 4f);
                        n.AddBuff(BuffID.Ichor, 300);
                        n.AddBuff(d.Tema.Debuff, 240);
                    }
                Fx(longe, Visual.Corrompido, cor, 24f * k, m);
                break;
        }
        SonsItens.Tocar(d, frente, forte ? 0.9f : 0.7f, forte ? -0.2f : 0.1f);
    }

    static void Fx(Vector2 c, Visual v, Color cor, float raio, float m)
    {
        if (Main.dedServ) return;
        float antes = Regua.Abrir(m);
        try { FxTema.Explosao(c, v, cor, raio, (int)(c.X + c.Y)); }
        finally { Regua.Fechar(antes); }
    }
}
