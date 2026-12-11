using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Players;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Ruptura.Content.Miticos;

// O que cada item mítico faz. Os números são DefMitico.Num (chefe * 3 + letra); a lista está em Miticos.cs.
public static class Poderes
{
    static int TipoEfeito => ModContent.ProjectileType<ProjEfeito>();
    static int TipoServo => ModContent.ProjectileType<ProjServo>();
    static int TipoArremesso => ModContent.ProjectileType<ProjArremesso>();
    internal static bool Pt => Language.ActiveCulture.Name.StartsWith("pt");

    static NPC Npc(int i) => i >= 0 && i < Main.maxNPCs ? Main.npc[i] : default;
    static bool Vivo(NPC n) => !n.IsNull && n.active && n.life > 0;

    // ================================================================== utilidades
    static int Marca(int i, DefMitico d, bool efeito, DamageClass classe = null)
    {
        if (i < 0 || i >= Main.maxProjectiles) return i;
        Projectile pr = Main.projectile[i];
        pr.DamageType = classe ?? d.Classe;
        GeradosProjetil g = pr.GetGlobalProjectile<GeradosProjetil>();
        g.Mitico = d.Num;
        g.DeEfeito = efeito;
        return i;
    }

    // um ataque mítico (modo do ProjEfeito). principal: tiro da própria arma, que também dispara os acessórios do catálogo
    public static int Proj(Player p, DefMitico d, int modo, Vector2 pos, Vector2 vel, int dano, float recuo = 2f, float extra = 0f, bool principal = false)
    {
        if (p.whoAmI != Main.myPlayer) return -1;
        int i = Projectile.NewProjectile(p.GetSource_FromThis(), pos, vel, TipoEfeito, dano, recuo, p.whoAmI, modo, d.Num, extra);
        return Marca(i, d, !principal);
    }

    public static int Servo(Player p, DefMitico d, Vector2 pos, int dano, bool temporario, int vida = 300)
    {
        if (p.whoAmI != Main.myPlayer) return -1;
        int i = Projectile.NewProjectile(p.GetSource_FromThis(), pos, Vector2.Zero, TipoServo, dano, 2f, p.whoAmI, 0, Miticos.Tipo(d.Num), temporario ? 1 : 0);
        if (i >= 0 && i < Main.maxProjectiles)
        {
            Projectile pr = Main.projectile[i];
            if (temporario) pr.timeLeft = vida;
            pr.DamageType = d.Grupo == Grupo.Necromante ? d.Classe : DamageClass.Summon;
            pr.GetGlobalProjectile<GeradosProjetil>().Mitico = d.Num;
        }
        return i;
    }

    public static int ServosTemporarios(Player p)
    {
        int n = 0, tipo = TipoServo;
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == p.whoAmI && q.type == tipo && q.ai[2] == 1f) n++;
        return n;
    }

    public static int Contar(Player p, int modo, int num)
    {
        int n = 0, tipo = TipoEfeito;
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == p.whoAmI && q.type == tipo && (int)q.ai[0] == modo && (int)q.ai[1] == num) n++;
        return n;
    }

    // mantém no máximo `max` projéteis desse modo: some o mais antigo
    public static void Limitar(Player p, int modo, int num, int max)
    {
        int tipo = TipoEfeito;
        while (true)
        {
            int n = 0, velho = -1, menor = int.MaxValue;
            foreach (Projectile q in Main.ActiveProjectiles)
                if (q.owner == p.whoAmI && q.type == tipo && (int)q.ai[0] == modo && (int)q.ai[1] == num)
                {
                    n++;
                    if (q.timeLeft < menor) { menor = q.timeLeft; velho = q.whoAmI; }
                }
            if (n < max || velho < 0) return;
            Main.projectile[velho].Kill();
        }
    }

    static int ContarArremessos(Player p, int itemTipo)
    {
        int n = 0, tipo = TipoArremesso;
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == p.whoAmI && q.type == tipo && (int)q.ai[2] == itemTipo) n++;
        return n;
    }

    static bool ferindo;   // um golpe partilhado não é partilhado de novo

    // golpe direto de um efeito mítico (marcas, lacaios, explosões)
    public static int Ferir(Player p, NPC n, int dano, bool servo = false, float recuo = 0f)
    {
        if (n.IsNull || !n.active || n.dontTakeDamage || n.friendly || n.life <= 0 || dano <= 0) return 0;
        MiticosNPC mn = n.GetGlobalNPC<MiticosNPC>();
        float m = mn.Mult(n);
        if (servo && mn.MarcaServo > 0) m *= 1.1f;
        int dir = n.Center.X >= p.Center.X ? 1 : -1;
        int feito = n.SimpleStrikeNPC(Math.Max(1, (int)(dano * m)), dir, false, recuo);
        MiticosPlayer mp = p.GetModPlayer<MiticosPlayer>();
        mp.UltimoAlvo = n.whoAmI;
        mp.UltimoAlvoT = 600;
        if (mn.Gaiola > 0 && feito > 0) mn.Acumulado += feito;
        return feito;
    }

    public static void Explodir(Player p, DefMitico d, Vector2 c, float raio, int dano, Color cor, int ignorar = -1)
    {
        foreach (NPC n in Main.ActiveNPCs)
            if (n.whoAmI != ignorar && !n.friendly && !n.dontTakeDamage && n.lifeMax > 5
                && Vector2.Distance(n.Center, c) < raio + Math.Max(n.width, n.height) * 0.5f)
                Ferir(p, n, dano, false, 3f);
        Vfx.Estouro(c, cor, raio * 0.6f, 12);
        SoundEngine.PlaySound(SoundID.Item14, c);
    }

    // projéteis inimigos que os míticos podem parar, engolir ou devolver: só os comuns (nunca raios, avisos ou corpos de chefe)
    public static bool Elegivel(Projectile q)
    {
        if (!q.hostile || q.damage <= 0) return false;
        if (q.type >= ProjectileID.Count && q.type != ModContent.ProjectileType<ProjChefe>()) return false;
        if (q.width > 48 || q.height > 48) return false;
        return q.velocity.LengthSquared() > 2f;
    }

    // o medidor mais cheio agora (Coroa de Memórias)
    public static int MaiorMedidor(Player p)
    {
        var m = global::Ruptura.Common.Medidores.Med.De(p);
        int v = 0;
        for (int i = 0; i < global::Ruptura.Common.Medidores.Med.Total; i++) v = Math.Max(v, m.Valor((global::Ruptura.Common.Medidores.Medidor)i));
        return v;
    }

    public static Vector2 Chao(Vector2 de)
    {
        int x = (int)(de.X / 16f), y = (int)(de.Y / 16f);
        for (int i = 0; i < 30 && y < Main.maxTilesY - 10; i++, y++)
            if (WorldGen.SolidTile(x, y)) return new Vector2(de.X, y * 16f);
        return de;
    }

    public static bool TemMarca(Player p, int num, int npc)
    {
        int tipo = TipoEfeito;
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == p.whoAmI && q.type == tipo && (int)q.ai[0] == MP.Marca && (int)q.ai[1] == num && (int)q.ai[2] == npc) return true;
        return false;
    }

    // prende uma marca no inimigo (vela, pavio, corda, gaiola, elo); se já houver, renova
    public static void Marcar(Player p, DefMitico d, NPC alvo, int dano)
    {
        int tipo = TipoEfeito;
        int vida = d.Num switch { 3 => 300, 15 => 360, 24 => 300, 33 => 240, _ => 180 };
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == p.whoAmI && q.type == tipo && (int)q.ai[0] == MP.Marca && (int)q.ai[1] == d.Num && (int)q.ai[2] == alvo.whoAmI)
            {
                q.timeLeft = vida;
                q.damage = Math.Max(q.damage, dano);
                return;
            }
        Proj(p, d, MP.Marca, alvo.Center, Vector2.Zero, dano, 0f, alvo.whoAmI);
    }

    // Fuso do Irmão: liga o inimigo à teia (até 5)
    public static void Tecer(Player p, DefMitico d, NPC alvo)
    {
        MiticosNPC mn = alvo.GetGlobalNPC<MiticosNPC>();
        if (mn.Teia <= 0)
        {
            int ligados = 0;
            foreach (NPC n in Main.ActiveNPCs)
                if (n.GetGlobalNPC<MiticosNPC>().Teia > 0) ligados++;
            if (ligados >= 5) return;
        }
        mn.Teia = 300;
        if (Contar(p, MP.Fio, d.Num) == 0) Proj(p, d, MP.Fio, p.Center, Vector2.Zero, 0, 0f);
    }

    static DamageClass[] classes;

    static DamageClass[] Classes => classes ??= new[]
    {
        DamageClass.Melee, DamageClass.Ranged, DamageClass.Magic, DamageClass.Summon,
        ItemGerado.Classe(Grupo.Ladino), ItemGerado.Classe(Grupo.Necromante), ItemGerado.Classe(Grupo.Paladino), ItemGerado.Classe(Grupo.Bruxo),
    };

    public static void Limpar() => classes = null;

    static DamageClass MelhorClasse(Player p)
    {
        DamageClass melhor = DamageClass.Melee;
        float max = p.GetDamage(melhor).Additive;
        foreach (DamageClass c in Classes)
        {
            float a = p.GetDamage(c).Additive;
            if (a > max + 0.0001f) { max = a; melhor = c; }
        }
        return melhor;
    }

    // Balança Sem Fio (metade do maior bônus para todas) e A Trama (o maior bônus inteiro para todas)
    public static void IgualarClasses(Player p, bool todas)
    {
        float max = 1f;
        foreach (DamageClass c in Classes) max = Math.Max(max, p.GetDamage(c).Additive);
        float piso = todas ? max : 1f + (max - 1f) * 0.5f;
        foreach (DamageClass c in Classes)
        {
            float a = p.GetDamage(c).Additive;
            if (piso > a) p.GetDamage(c) += piso - a;
        }
    }

    static bool Queimando(NPC n) =>
        n.FindBuffIndex(BuffID.OnFire) >= 0 || n.FindBuffIndex(BuffID.OnFire3) >= 0 || n.FindBuffIndex(BuffID.CursedInferno) >= 0
        || n.FindBuffIndex(BuffID.Frostburn) >= 0 || n.FindBuffIndex(BuffID.Frostburn2) >= 0 || n.FindBuffIndex(BuffID.ShadowFlame) >= 0;

    static bool Noite(Player p) => !Main.dayTime || p.position.Y > Main.worldSurface * 16.0;

    // ================================================================== o item
    public static void DefesaDoAcessorio(DefMitico d, Item item)
    {
        item.defense = d.Num switch { 2 => 3, 11 => 4, 35 => 3, 56 => 5, 79 => 6, 83 => 8, _ => 0 };
    }

    public static bool CanalAberto(Player p, DefMitico d) => d.Forma == Forma.Ioio || Contar(p, MP.Seguro, d.Num) > 0;

    public static bool PodeUsar(Player p, DefMitico d)
    {
        int tipo = Miticos.Tipo(d.Num);
        switch (d.Num)
        {
            case 4: case 34: case 37: return ContarArremessos(p, tipo) < 1;
            case 53: return ContarArremessos(p, tipo) < 2;
            case 63: return Contar(p, MP.Rolo, 63) < 2;
        }
        return true;
    }

    public static void Segurar(Player p, DefMitico d, Item item)
    {
        MiticosPlayer mp = p.GetModPlayer<MiticosPlayer>();
        switch (d.Num)
        {
            case 15: p.nightVision = true; break;
            case 78: item.DamageType = MelhorClasse(p); break;   // a Agulha usa a classe em que você é mais forte
        }
    }

    static void Arremessar(Player p, DefMitico d, Item item, IEntitySource fonte, Vector2 pos, Vector2 vel, int dano, float recuo, int modo) =>
        Marca(Projectile.NewProjectile(fonte, pos, vel, TipoArremesso, dano, recuo, p.whoAmI, modo, 0, item.type), d, false);

    static void Nota(Player p, DefMitico d, Item item, IEntitySource fonte, Vector2 pos, Vector2 vel, int dano, bool grande, bool efeito)
    {
        int flags = ProjDisparo.DaOrigem(d.Origem) | (grande ? ProjDisparo.Grande : 0) | (efeito ? ProjDisparo.Efeito : 0);
        Marca(Projectile.NewProjectile(fonte, pos, vel, ModContent.ProjectileType<ProjDisparo>(), dano, 2f, p.whoAmI,
            d.Tema.Projetil(grande ? 1 : 0), flags, item.type), d, efeito);
    }

    public static void Atirar(Player p, DefMitico d, Item item, EntitySource_ItemUse_WithAmmo fonte, Vector2 pos, Vector2 vel, int tipo, int dano, float recuo)
    {
        if (p.whoAmI != Main.myPlayer) return;
        MiticosPlayer mp = p.GetModPlayer<MiticosPlayer>();
        Vector2 dir = vel.SafeNormalize(Vector2.UnitX * p.direction);
        Vector2 rato = Main.MouseWorld;
        float v = Math.Max(1f, d.Vel);
        if (d.Forma == Forma.Invocacao)
        {
            p.AddBuff(item.buffType, 2);
            Servo(p, d, rato, dano, false);
            return;
        }
        switch (d.Num)
        {
            case 1: case 51: case 69:
                Proj(p, d, MP.Seguro, p.MountedCenter + dir * 20f, dir, dano, recuo, 0f, true);
                break;
            case 57:  // Punho do Colosso: estocada na direção da mira que puxa o corpo junto; no tamanho 3, pilares rúnicos
            {
                Proj(p, d, MP.Soco, p.MountedCenter, dir, dano, recuo, mp.TamanhoPunho, true);
                mp.Investir(dir);
                if (mp.TamanhoPunho == 3)
                {
                    int ld = dir.X >= 0f ? 1 : -1;
                    for (int i = 0; i < 3; i++)
                        Proj(p, d, MP.Parede, Chao(new Vector2(p.Center.X + ld * (70f + 52f * i), p.Center.Y - 60f)), Vector2.Zero, Math.Max(1, (int)(dano * 0.35f)), 8f);
                }
                SoundEngine.PlaySound(SoundID.Item18, p.Center);
                break;
            }
            case 3: case 15: case 24: case 33: case 52: case 59: case 73: case 82:
                Proj(p, d, MP.Bala, pos, dir * v, dano, recuo, 0f, true);
                break;
            case 16:  // Lanterna dos Mortos: cada feitiço (pago com Almas) também acende uma lanterna no cursor
                Proj(p, d, MP.Bala, pos, dir * v, dano, recuo, 0f, true);
                Limitar(p, MP.Sentinela, 16, 5);
                Proj(p, d, MP.Sentinela, rato, Vector2.Zero, Math.Max(1, dano / 2), 1f);
                break;
            case 45:  // Esporo Mãe: cada feitiço (pago com Almas) também planta um cogumelo no chão debaixo do cursor
                Proj(p, d, MP.Bala, pos, dir * v, dano, recuo, 0f, true);
                Limitar(p, MP.Sentinela, 45, 4);
                Proj(p, d, MP.Sentinela, Chao(rato) - new Vector2(0f, 12f), Vector2.Zero, Math.Max(1, dano / 2), 1f);
                break;
            case 4:   // Asa de Cera: duas à noite ou debaixo da terra
                if (Noite(p))
                    for (int s = -1; s <= 1; s += 2) Arremessar(p, d, item, fonte, pos, (dir * v).RotatedBy(0.16f * s), Math.Max(1, (int)(dano * 0.65f)), recuo, 1);
                else Arremessar(p, d, item, fonte, pos, dir * v, dano, recuo, 1);
                break;
            case 6:   // Diapasão Partido: no compasso, a nota sai dobrada
            {
                uint t = Main.GameUpdateCount % 40;
                bool compasso = t <= 5 || t >= 35;
                Nota(p, d, item, fonte, pos, dir * v, compasso ? dano * 2 : dano, compasso, false);
                if (compasso)
                {
                    Vfx.Choque(p.Center, d.Cor, 50f, 12);
                    SoundEngine.PlaySound(SoundID.Item26, p.Center);
                }
                break;
            }
            case 7: case 22:
                Marca(Projectile.NewProjectile(fonte, pos, vel, tipo, dano, recuo, p.whoAmI), d, false);
                break;
            case 9:   // Novelo de Areia: a cada 3 estalos, um ovo-bomba
                Marca(Projectile.NewProjectile(fonte, pos, vel, tipo, dano, recuo, p.whoAmI, 0, 0, item.type), d, false, DamageClass.SummonMeleeSpeed);
                if (++mp.Estalos % 3 == 0) mp.OvoPronto = true;
                break;
            case 10: Arremessar(p, d, item, fonte, pos, dir * v, dano, recuo, 2); break;
            case 12: Proj(p, d, MP.Parada, pos, dir * v, dano, recuo, 0f, true); break;
            case 13:  // Pérola da Maré Parada: uma bolha por vez
                Limitar(p, MP.Bolha, 13, 1);
                Proj(p, d, MP.Bolha, rato, Vector2.Zero, Math.Max(1, dano / 2), 0f);
                SoundEngine.PlaySound(SoundID.Item28, rato);
                break;
            case 20:  // Eco Submerso: maior e mais rápido molhado
            {
                int i = Proj(p, d, MP.Bala, pos, dir * v * (p.wet ? 1.4f : 1f), dano, recuo, 0f, true);
                if (p.wet && i >= 0 && Main.projectile[i].ModProjectile is ProjEfeito e) { e.MEscala = 1.5f; Main.projectile[i].Resize(32, 32); }
                break;
            }
            case 26: Marca(Projectile.NewProjectile(fonte, pos, vel, tipo, dano, recuo, p.whoAmI, 0, 0, item.type), d, false); break;
            case 28: Arremessar(p, d, item, fonte, pos, dir * v, dano, recuo, 0); break;
            case 30:  // Reflexo Verdadeiro: os espelhos repetem o tiro; a cada 6 tiros nasce um espelho
            {
                Proj(p, d, MP.Bala, pos, dir * v, dano, recuo, 0f, true);
                int te = TipoEfeito;
                foreach (Projectile q in Main.ActiveProjectiles)
                    if (q.owner == p.whoAmI && q.type == te && (int)q.ai[0] == MP.Sentinela && (int)q.ai[1] == 30)
                        Proj(p, d, MP.Bala, q.Center, (rato - q.Center).SafeNormalize(dir) * v, Math.Max(1, (int)(dano * 0.6f)), recuo);
                if (++mp.TirosEspelho % 6 == 0)
                {
                    Limitar(p, MP.Sentinela, 30, 2);
                    Proj(p, d, MP.Sentinela, rato, Vector2.Zero, Math.Max(1, (int)(dano * 0.6f)), 0f);
                    SoundEngine.PlaySound(SoundID.Item30, rato);
                }
                break;
            }
            case 34: case 53: Arremessar(p, d, item, fonte, pos, dir * v, dano, recuo, 1); break;
            case 37:  // Pescoço Cortado: com 7 de Almas, o arremesso também ergue uma cabeça de hidra debaixo do cursor
                Arremessar(p, d, item, fonte, pos, dir * v, dano, recuo, 1);
                if (global::Ruptura.Common.Medidores.Med.De(p).Gastar(global::Ruptura.Common.Medidores.Medidor.Almas, 7, true))
                {
                    Limitar(p, MP.Sentinela, 37, 3);
                    Proj(p, d, MP.Sentinela, Chao(rato) - new Vector2(0f, 12f), Vector2.Zero, Math.Max(1, dano / 2), 2f);
                }
                break;
            case 36:  // Tríplice Goela: fogo, gelo, raio
                Proj(p, d, MP.Bala, pos, dir * v, dano, recuo, mp.Goela, true);
                mp.Goela = (mp.Goela + 1) % 3;
                break;
            case 43:  // Cetro Bifronte: a bola amaldiçoada e o jato de icor
                Proj(p, d, MP.Bala, pos, (dir * v).RotatedBy(-0.05f), dano / 2, recuo, 0f, true);
                Proj(p, d, MP.Bala, pos, (dir * (v - 1f)).RotatedBy(0.05f) + new Vector2(0f, -1f), dano / 2, recuo, 1f, true);
                break;
            case 46:  // Sopro de Micélio
                if (Contar(p, MP.Nuvem, 46) >= 12) Limitar(p, MP.Nuvem, 46, 12);
                Proj(p, d, MP.Nuvem, pos + dir * 20f, dir * v + Main.rand.NextVector2Circular(1f, 1f), Math.Max(1, (int)(dano * 0.25f)), 0f, 0f, true);
                break;
            case 48:  // Pena da Cicatriz: a quarta flecha leva uma pena que abre uma fenda
                Marca(Projectile.NewProjectile(fonte, pos, vel, tipo, dano, recuo, p.whoAmI), d, false);
                if (++mp.Flechas % 4 == 0)
                {
                    Proj(p, d, MP.Bala, pos, dir * (v + 2f), dano, recuo);
                    SoundEngine.PlaySound(SoundID.Item103, pos);
                }
                break;
            case 49:  // Canto para o Outro Lado
                mp.NotaAlterna = !mp.NotaAlterna;
                Proj(p, d, MP.Bala, pos, dir * v, dano, recuo, mp.NotaAlterna ? 1f : 0f, true);
                break;
            case 54:  // Prisma Vivo
                Proj(p, d, MP.Linha, p.MountedCenter + dir * 24f, dir * 620f, dano, recuo, 0f, true);
                break;
            case 60:  // Bordada Fantasma: cinco balas lado a lado; a quinta bordada é uma bala encadeada
                if (++mp.Bordadas % 5 == 0)
                    Proj(p, d, MP.Bala, pos, dir * (v + 2f), dano * 2, recuo * 1.5f, 1f, true);
                else
                {
                    Vector2 lado = new Vector2(-dir.Y, dir.X);
                    for (int i = -2; i <= 2; i++)
                        Proj(p, d, MP.Bala, pos + lado * i * 12f, dir * v + lado * i * 0.3f, Math.Max(1, (int)(dano * 0.2f)), recuo, 0f, true);
                }
                break;
            case 63: Proj(p, d, MP.Rolo, pos, dir * v + new Vector2(0f, -2f), dano, recuo, 0f, true); break;
            case 65:  // Coração que Gira Sozinho: até 3 engrenagens
                Limitar(p, MP.Sentinela, 65, 3);
                Proj(p, d, MP.Sentinela, rato, Vector2.Zero, Math.Max(1, (int)(dano * 0.35f)), 0f);
                SoundEngine.PlaySound(SoundID.Item37, rato);
                break;
            case 66:  // Estômago de Estrela: um poço por vez
                Limitar(p, MP.Poco, 66, 1);
                Proj(p, d, MP.Poco, rato, Vector2.Zero, Math.Max(1, dano / 3), 0f);
                SoundEngine.PlaySound(SoundID.Item117, rato);
                break;
            case 68: Proj(p, d, MP.Bala, pos, dir * v, dano, recuo, 0f, true); break;
            default:
                Proj(p, d, MP.Bala, pos, dir * v, dano, recuo, 0f, true);
                break;
        }
    }

    // começo de cada golpe das espadas e martelos míticos
    public static void Golpeou(Player p, DefMitico d, MiticosPlayer mp)
    {
        int dano = p.GetWeaponDamage(p.HeldItem);
        Vector2 rato = Main.MouseWorld;
        Vector2 mira = (rato - p.MountedCenter).SafeNormalize(Vector2.UnitX * p.direction);
        int lado = p.direction;
        switch (d.Num)
        {
            case 0:   // Mandíbula de Sucata: sem placas girando, o golpe gasta 20 de Fé e solta três placas de carapaça
                if (mp.PlacasT <= 0 && global::Ruptura.Common.Medidores.Med.De(p).Gastar(global::Ruptura.Common.Medidores.Medidor.Fe, 20, true))
                {
                    mp.Pecas = 0;
                    mp.PlacasT = 600;
                    Limitar(p, MP.Placa, 0, 1);
                    for (int i = 0; i < 3; i++) Proj(p, d, MP.Placa, p.Center, Vector2.Zero, Math.Max(1, dano / 2), 3f, i * MathHelper.TwoPi / 3f);
                    SoundEngine.PlaySound(SoundID.Item37, p.Center);
                }
                break;
            case 8:   // Coral de Cristal: o quarto golpe canta
                if (++mp.GolpesCoral % 4 == 0) AnelDeSom(p, d, dano);
                break;
            case 14:  // Onda Imóvel
                Limitar(p, MP.Parede, 14, 2);
                Proj(p, d, MP.Parede, Chao(new Vector2(p.Center.X + lado * 86f, p.Center.Y - 40f)), Vector2.Zero, Math.Max(1, (int)(dano * 0.3f)), 4f);
                SoundEngine.PlaySound(SoundID.Item21, p.Center);
                break;
            case 19:  // Sino do Fundo: ondas rentes ao chão; o terceiro golpe é o toque
            {
                Vector2 pe = Chao(p.Center) - new Vector2(0f, 28f);
                for (int s = -1; s <= 1; s += 2)
                    Marca(Projectile.NewProjectile(p.GetSource_FromThis(), pe, new Vector2(s * 8f, 0f), TipoEfeito, Math.Max(1, dano / 3), 4f, p.whoAmI,
                        (int)ModoEfeito.Onda, (int)d.Origem), d, true);
                if (++mp.GolpesSino % 3 == 0)
                {
                    Proj(p, d, MP.Anel, p.Center, Vector2.Zero, Math.Max(1, (int)(dano * 0.7f)), 8f, 200f);
                    SoundEngine.PlaySound(SoundID.Item35, p.Center);
                    foreach (Player a in Main.ActivePlayers)
                        if (!a.dead && (a.whoAmI == p.whoAmI || a.team == p.team && a.team != 0) && Vector2.Distance(a.Center, p.Center) < 400f)
                            a.GetModPlayer<MiticosPlayer>().Toque = 300;
                }
                break;
            }
            case 21:  // Presa do Silêncio: investida reta que desliza no fim
                if (mp.PresaCd <= 0)
                {
                    mp.PresaCd = 60;
                    mp.Deslize = 26;
                    mp.DeslizeDir = lado;
                    p.SetImmuneTimeForAllTypes(14);
                    SoundEngine.PlaySound(SoundID.Item24, p.Center);
                    Vfx.Choque(p.Center, d.Cor, 60f, 14);
                }
                break;
            case 27:  // Juramento do Limiar: o golpe depois de aparar
                if (mp.JuraT > 0)
                {
                    mp.JuraT = 0;
                    mp.JuraGolpe = true;
                    Proj(p, d, MP.Linha, p.MountedCenter + mira * 20f, mira * 600f, dano * 2, 6f);
                    Vfx.Clarao(d.Cor, 0.25f);
                }
                break;
            case 29:  // Escudo do Último Guarda: o empurrão gasta os bloqueios guardados
                mp.BashCarga = mp.Bloqueios;
                mp.Bloqueios = 0;
                p.velocity.X += lado * 5f;
                if (mp.BashCarga > 0) Vfx.Choque(p.Center + new Vector2(lado * 20f, 0f), d.Cor, 40f + 20f * mp.BashCarga, 14);
                break;
            case 39:  // Bigorna Viva: no nível 5, agulhas de metal derretido
                if (mp.Forja >= 5)
                    for (int i = -1; i <= 1; i++)
                        Proj(p, d, MP.Bala, p.MountedCenter + mira * 20f, mira.RotatedBy(0.1f * i) * 14f, Math.Max(1, (int)(dano * 0.25f)), 2f);
                break;
            case 42:  // Lâmina das Duas Chagas
                mp.ChagaAlterna = !mp.ChagaAlterna;
                Vfx.Labareda(p.MountedCenter + new Vector2(lado * 30f, 0f), new Vector2(lado * 2f, -1f), mp.ChagaAlterna ? new Color(150, 255, 90) : new Color(255, 215, 90), 16f, 3);
                break;
            case 72:  // Tesoura da Irmã: dois cortes que se cruzam
                for (int s = -1; s <= 1; s += 2)
                    Proj(p, d, MP.Bala, p.MountedCenter + mira * 16f, mira.RotatedBy(0.35f * s) * Math.Max(12f, d.Vel), Math.Max(1, (int)(dano * 0.35f)), 2f, s, true);
                break;
            case 75:  // Martelo do Veredito
                mp.VereditoGolpe = mp.Veredito;
                mp.Veredito = (mp.Veredito + 1) % 3;
                mp.VereditoCurou = false;
                if (mp.VereditoGolpe == 2)
                {
                    Proj(p, d, MP.Anel, p.Center + new Vector2(lado * 40f, 0f), Vector2.Zero, dano, 9f, 240f);
                    SoundEngine.PlaySound(SoundID.Item89, p.Center);
                }
                break;
            case 78:  // Agulha da Tecelã: a estocada deixa uma costura
                Limitar(p, MP.Linha, 78, 6);
                Proj(p, d, MP.Linha, p.MountedCenter + mira * 14f, mira * 230f, Math.Max(1, (int)(dano * 0.4f)), 2f, 0f, true);
                break;
            case 81:  // Fio da Origem: cada golpe risca um corte comprido que fica no ar
                Limitar(p, MP.Linha, 81, 5);
                Proj(p, d, MP.Linha, p.MountedCenter + mira * 14f, mira * 520f, Math.Max(1, dano / 2), 3f, 0f, true);
                SoundEngine.PlaySound(SoundID.Item71, p.Center);
                break;
        }
    }

    static void AnelDeSom(Player p, DefMitico d, int dano)
    {
        Proj(p, d, MP.Anel, p.Center, Vector2.Zero, dano, 2f, 220f);
        SoundEngine.PlaySound(SoundID.Item26, p.Center);
    }

    // aparar de verdade (Paladino): chamado pelo FePlayer
    public static void Aparou(Player p)
    {
        DefMitico d = Miticos.DoItem(p.HeldItem);
        if (d == null) return;
        MiticosPlayer mp = p.GetModPlayer<MiticosPlayer>();
        if (d.Num == 27)
        {
            mp.JuraT = 120;
            Vfx.Choque(p.Center, d.Cor, 70f, 16, 2);
        }
        else if (d.Num == 8 && p.whoAmI == Main.myPlayer) AnelDeSom(p, d, p.GetWeaponDamage(p.HeldItem));
    }

    // acessórios: efeitos de quem está com o item equipado (roda todo tick, antes do PostUpdateEquips)
    public static void Equipado(Player p, DefMitico d, MiticosPlayer mp)
    {
        switch (d.Num)
        {
            case 11:
                if (mp.Enraizado) { p.statDefense += 12; p.noKnockback = true; }
                break;
            case 17:  // Capuz do Breu
                if (Lighting.Brightness((int)(p.Center.X / 16f), (int)(p.Center.Y / 16f)) < 0.3f)
                {
                    p.GetDamage(DamageClass.Generic) += 0.15f;
                    p.aggro -= 400;
                }
                else p.statDefense += 4;
                break;
            case 23:
                p.buffImmune[BuffID.Chilled] = true;
                p.buffImmune[BuffID.Frozen] = true;
                break;
            case 38:
                p.buffImmune[BuffID.OnFire] = true;
                p.buffImmune[BuffID.OnFire3] = true;
                break;
            case 47: p.GetDamage(DamageClass.Generic) += 0.0005f * Math.Min(200, MaiorMedidor(p)); break;
            case 50: if (p.velocity.Y != 0f) p.GetDamage(DamageClass.Generic) += 0.15f; break;
            case 58: p.statDefense += 20; p.moveSpeed -= 0.10f; break;
            case 64: p.GetAttackSpeed(DamageClass.Generic) += 0.30f * mp.Mola / 100f; break;
            case 79: p.GetDamage(DamageClass.Generic) += 0.12f; break;
            case 83: p.GetDamage(DamageClass.Generic) += 0.08f; break;
        }
    }

    // linha que muda ao vivo na descrição (contadores)
    public static string LinhaViva(Player p, DefMitico d)
    {
        if (p.IsNull || !p.active) return null;
        MiticosPlayer mp = p.GetModPlayer<MiticosPlayer>();
        bool pt = Pt;
        string cor(string s) => "[c/ffd66e:" + s + "]";
        switch (d.Num)
        {
            case 0: return mp.PlacasT > 0 ? cor((pt ? "Placas: " : "Plates: ") + (mp.PlacasT + 59) / 60 + " s") : null;
            case 7: return mp.NotaPilha > 0 ? cor((pt ? "Mesma nota: +" : "Same note: +") + mp.NotaPilha * 12 + "%") : null;
            case 29: return cor((pt ? "Bloqueios: " : "Blocks: ") + mp.Bloqueios + "/3");
            case 35: return cor((pt ? "Chaves: " : "Keys: ") + mp.ChavesMolho + "/5");
            case 39: return cor((pt ? "Forja: nível " : "Forge: level ") + mp.Forja + "/5");
            case 47: return cor((pt ? "Memórias: +" : "Memories: +") + (MaiorMedidor(p) / 20f).ToString("0.#") + "%");
            case 57: return cor((pt ? "Tamanho: " : "Size: ") + mp.TamanhoPunho + "/3");
            case 64: return cor((pt ? "Mola: " : "Spring: ") + (int)mp.Mola + "%");
            case 71: return cor((pt ? "Golpes: " : "Hits: ") + mp.LuaHits + "/12");
            case 75:
                return cor((pt ? "Próximo veredito: " : "Next verdict: ") + (mp.Veredito == 0 ? (pt ? "Culpado" : "Guilty") : mp.Veredito == 1 ? (pt ? "Absolvido" : "Acquitted") : (pt ? "Sentença" : "Sentence")));
            case 79:
                return mp.MascaraCd > 0 ? cor((pt ? "A máscara se refaz em " : "The mask mends in ") + (mp.MascaraCd + 59) / 60 + " s") : cor(pt ? "A máscara está inteira" : "The mask is whole");
        }
        return null;
    }

    // ================================================================== todo tick
    public static void Tique(Player p, MiticosPlayer mp, DefMitico seg)
    {
        bool meu = p.whoAmI == Main.myPlayer;
        int n = seg?.Num ?? -1;
        if (mp.BashCarga > 0 && p.itemAnimation <= 1) mp.BashCarga = 0;

        // Élitro Dourado: parado, finca os pés; ao sair, a areia estoura
        if (mp.Equip[11])
        {
            if (p.velocity.LengthSquared() < 0.05f) mp.ParadoT++;
            else
            {
                if (mp.Enraizado && meu)
                {
                    DefMitico d = Miticos.Def(11);
                    Proj(p, d, MP.Anel, p.Center, Vector2.Zero, d.DanoBase(1.2f), 5f, 110f);
                    for (int i = 0; i < 14; i++) Dust.NewDustPerfect(p.Bottom, DustID.Sand, Main.rand.NextVector2Circular(5f, 3f) + new Vector2(0f, -2f));
                }
                mp.ParadoT = 0;
            }
            bool antes = mp.Enraizado;
            mp.Enraizado = mp.ParadoT >= 60;
            if (mp.Enraizado && !antes) Vfx.Choque(p.Bottom, Miticos.Def(11).Cor, 40f, 14);
        }
        else { mp.ParadoT = 0; mp.Enraizado = false; }

        // Manto da Geada Muda
        if (mp.Equip[23])
        {
            if (mp.SemAtacar >= 120 && !mp.MantoPronto)
            {
                mp.MantoPronto = true;
                Vfx.Choque(p.Center, Miticos.Def(23).Cor, 46f, 16);
                if (meu) SoundEngine.PlaySound(SoundID.Item30, p.Center);
            }
            if (mp.MantoPronto && Main.rand.NextBool(5))
                Dust.NewDustDirect(p.position, p.width, p.height, DustID.IceTorch, 0, -1f, 120, default, 0.9f).noGravity = true;
        }
        else mp.MantoPronto = false;

        // Mola Mestra: andar dá corda, atacar gasta
        if (mp.Equip[64])
        {
            if (p.itemAnimation > 0) mp.Mola = Math.Max(0f, mp.Mola - 0.5f);
            else mp.Mola = Math.Min(100f, mp.Mola + Math.Abs(p.velocity.X) * 0.06f);
        }
        else mp.Mola = 0f;

        // A Trama: o fio dourado que acompanha quem a veste
        if (mp.Equip[83] && Main.GameUpdateCount % 3 == 0)
            Vfx.Soltar(Vfx.PFaisca, p.Center + new Vector2(-p.direction * 8f, Main.rand.NextFloat(-14f, 14f)), new Vector2(-p.direction * 1.5f, 0f) - p.velocity * 0.2f,
                new Color(255, 235, 170), 12f, 26, 0f, 0.96f);

        switch (n)
        {
            case 6:   // Diapasão Partido: o compasso bate nos pés de quem o segura
                if (Main.GameUpdateCount % 40 == 0)
                {
                    Vfx.Soltar(Vfx.PAnelFino, p.Bottom, Vector2.Zero, seg.Cor, 10f, 12, 3f);
                    if (meu) SoundEngine.PlaySound(SoundID.MenuTick, p.Center);
                }
                break;
            case 26:  // Ioiô da Enguia: o fio também fere
                if (meu && Main.GameUpdateCount % 15 == 0)
                {
                    int ti = ModContent.ProjectileType<ProjIoio>(), item = Miticos.Tipo(26);
                    foreach (Projectile q in Main.ActiveProjectiles)
                    {
                        if (q.owner != p.whoAmI || q.type != ti || (int)q.ai[2] != item) continue;
                        Vector2 a = p.MountedCenter, b = q.Center;
                        float _ = 0f;
                        foreach (NPC alvo in Main.ActiveNPCs)
                            if (alvo.CanBeChasedBy() && Collision.CheckAABBvLineCollision(alvo.position, alvo.Size, a, b, 8f, ref _))
                                Ferir(p, alvo, Math.Max(1, q.damage / 2));
                        for (float k = 0.1f; k < 1f; k += 0.15f)
                            Dust.NewDustPerfect(Vector2.Lerp(a, b, k), DustID.Electric, Main.rand.NextVector2Circular(1f, 1f), 100, default, 0.6f).noGravity = true;
                        break;
                    }
                }
                break;
            case 27:
                if (mp.JuraT > 0 && Main.rand.NextBool(2))
                    Dust.NewDustDirect(p.position, p.width, p.height, DustID.GoldFlame, 0, -2f, 80, default, 1.2f).noGravity = true;
                break;
        }
    }

    // ================================================================== acertos
    public static void Acertou(Player p, MiticosPlayer mp, int num, Projectile proj, NPC alvo, NPC.HitInfo hit, int dano)
    {
        if (alvo.IsNull || alvo.friendly) return;
        MiticosNPC mn = alvo.GetGlobalNPC<MiticosNPC>();
        GeradosNPC gn = alvo.GetGlobalNPC<GeradosNPC>();
        bool matou = alvo.life <= 0, comum = !alvo.boss && alvo.knockBackResist > 0f, meu = p.whoAmI == Main.myPlayer;
        bool golpe = proj.IsNull;   // acerto com o próprio item (corpo a corpo)
        mp.UltimoAlvo = alvo.whoAmI;
        mp.UltimoAlvoT = 600;
        if (mn.Gaiola > 0) mn.Acumulado += dano;

        // dano partilhado: elo da Corrente do Carcereiro (40%) e teia do Fuso do Irmão (30%)
        if (meu && !ferindo && (mn.EloT > 0 || mn.Teia > 0))
        {
            ferindo = true;
            try
            {
                if (mn.EloT > 0) Ferir(p, Npc(mn.Elo), (int)(dano * 0.4f));
                if (mn.Teia > 0)
                    foreach (NPC o in Main.ActiveNPCs)
                        if (o.whoAmI != alvo.whoAmI && o.GetGlobalNPC<MiticosNPC>().Teia > 0) Ferir(p, o, (int)(dano * 0.3f));
            }
            finally { ferindo = false; }
        }

        // ---- acessórios
        if (mp.Equip[40]) mp.OlhosConta++;
        if (mp.Equip[23] && mp.MantoPronto)
        {
            mp.MantoPronto = false;
            mp.SemAtacar = 0;
            if (comum) gn.Parado = Math.Max(gn.Parado, 60);
            alvo.AddBuff(BuffID.Frostburn, 180);
            Vfx.Estouro(alvo.Center, Miticos.Def(23).Cor, 30f, 10, false);
        }
        if (mp.Equip[35] && ++mp.MolhoHits % 5 == 0)
        {
            // Molho de Chaves: tranca o inimigo e guarda uma chave
            if (comum) gn.Parado = Math.Max(gn.Parado, 45);
            else mn.Lentidao(60, 0.3f);
            Vfx.Estouro(alvo.Center, Miticos.Def(35).Cor, 20f, 6, false);
            if (++mp.ChavesMolho >= 5)
            {
                mp.ChavesMolho = 0;
                mp.MolhoT = 300;
                if (meu) SoundEngine.PlaySound(SoundID.Unlock, p.Center);
                Vfx.Choque(p.Center, Miticos.Def(35).Cor, 80f, 18, 2);
            }
        }
        if (mp.Equip[38] && Queimando(alvo))
        {
            mn.FogoNegro = 180;
            mn.FogoNegroDps = Math.Max(mn.FogoNegroDps, Miticos.Def(38).DanoBase(0.25f));
        }
        if (mp.Equip[50] && p.velocity.Y != 0f && mp.PenaCd <= 0 && meu)
        {
            // Garra do Arauto: uma pena de estrela cai sobre quem você acerta no ar
            mp.PenaCd = 30;
            DefMitico g = Miticos.Def(50);
            Proj(p, g, MP.Bala, alvo.Center + new Vector2(Main.rand.NextFloat(-60f, 60f), -420f), new Vector2(0f, 16f), g.DanoBase(0.15f), 2f, alvo.Center.Y - 30f);
        }
        // Lasca Rúnica: qualquer outra arma detona as runas plantadas
        if (num != 59 && mn.Runas > 0 && meu && !ferindo)
        {
            int estouro = (int)(mn.RunaDano * 1.2f);
            mn.Runas = 0; mn.RunaDano = 0; mn.RunasT = 0;
            Ferir(p, alvo, estouro);
            Vfx.Estouro(alvo.Center, Miticos.Def(59).Cor, 40f, 12);
            SoundEngine.PlaySound(SoundID.Item70, alvo.Center);
        }

        DefMitico d = Miticos.Def(num);
        if (d == null) return;
        switch (num)
        {
            case 4: mn.Lentidao(180, 0.3f); break;
            case 6:
                // a nota do compasso salta para outro inimigo
                if (!golpe && meu && proj.type == ModContent.ProjectileType<ProjDisparo>() && ((int)proj.ai[1] & ProjDisparo.Grande) != 0)
                {
                    NPC outro = Motor.MaisPerto(alvo.Center, 360f, alvo.whoAmI);
                    if (!outro.IsNull)
                        Nota(p, d, p.HeldItem, p.GetSource_FromThis(), alvo.Center, (outro.Center - alvo.Center).SafeNormalize(Vector2.UnitX) * 11f, Math.Max(1, dano / 2), false, true);
                }
                break;
            case 7:
                if (golpe) break;
                if (alvo.whoAmI == mp.NotaAlvo) mp.NotaPilha = Math.Min(8, mp.NotaPilha + 1);
                else { mp.NotaAlvo = alvo.whoAmI; mp.NotaPilha = 1; }
                mp.NotaT = 180;
                break;
            case 9:
                mn.Lentidao(120, 0.4f);
                if (mp.OvoPronto && meu)
                {
                    mp.OvoPronto = false;
                    Proj(p, d, MP.Ovo, alvo.Center, Vector2.Zero, dano * 2, 4f, alvo.whoAmI);
                }
                break;
            case 21:
                if (comum) gn.Parado = Math.Max(gn.Parado, 30);
                alvo.AddBuff(BuffID.Frostburn, 180);
                break;
            case 22:
                if (!mn.Uivado)
                {
                    mn.Uivado = true;
                    if (mp.LobosCd <= 0 && meu)
                    {
                        mp.LobosCd = 300;
                        for (int i = 0; i < 2; i++) Servo(p, d, alvo.Center + new Vector2((i * 2 - 1) * 60f, -40f), Math.Max(1, (int)(dano / 3f * 0.5f)), true, 300);
                        SoundEngine.PlaySound(SoundID.Item103, alvo.Center);
                    }
                }
                break;
            case 28:
                mn.ChavesT = 600;
                if (++mn.Chaves >= 5)
                {
                    // a quinta chave abre a passagem
                    mn.Chaves = 0;
                    mn.SemDefesa = 240;
                    Vfx.Choque(alvo.Center, d.Cor, 80f, 18, 2);
                    SoundEngine.PlaySound(SoundID.Unlock, alvo.Center);
                    if (meu) Ferir(p, alvo, Math.Min((int)(alvo.lifeMax * 0.08f), d.DanoBase(1f)));
                }
                break;
            case 31:
                gn.Agendar(p.whoAmI, 15, Math.Max(1, (int)(dano * 0.7f)), DamageClass.Melee, DustID.HallowedTorch, true);
                break;
            case 34:
            {
                NPC outro = Motor.MaisPerto(alvo.Center, 300f, alvo.whoAmI);
                if (outro.IsNull) break;
                mn.Elo = outro.whoAmI; mn.EloT = 180;
                MiticosNPC mo = outro.GetGlobalNPC<MiticosNPC>();
                mo.Elo = alvo.whoAmI; mo.EloT = 180;
                if (meu) Marcar(p, d, alvo, 0);
                break;
            }
            case 39:
                mp.ForjaSem = 0;
                if (++mp.ForjaHits >= 20 && mp.Forja < 5)
                {
                    mp.ForjaHits = 0;
                    mp.Forja++;
                    Vfx.Estouro(p.Center, d.Cor, 26f, 10, false);
                    if (meu) SoundEngine.PlaySound(SoundID.Item37, p.Center);
                }
                break;
            case 41:
                mn.CalorT = 240;
                if (++mn.Calor >= 3)
                {
                    // incandescente: estoura em metal derretido
                    mn.Calor = 0;
                    if (meu)
                    {
                        Explodir(p, d, alvo.Center, 90f, dano * 2, d.Cor);
                        for (int i = 0; i < 5; i++)
                            Proj(p, d, MP.Bala, alvo.Center, new Vector2(Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-9f, -4f)), Math.Max(1, dano / 2), 1f);
                    }
                }
                break;
            case 42:
                if (mp.ChagaAlterna) { mn.ChagaA = 180; alvo.AddBuff(BuffID.CursedInferno, 180); }
                else { mn.ChagaB = 180; alvo.AddBuff(BuffID.Ichor, 180); }
                if (mn.ChagaA > 0 && mn.ChagaB > 0 && mn.SuturaCd <= 0)
                {
                    // Sutura: as duas chagas se fecham de uma vez
                    mn.ChagaA = mn.ChagaB = 0;
                    mn.SuturaCd = 60;
                    if (meu) Ferir(p, alvo, (int)(dano * 1.5f));
                    p.Heal(Math.Max(1, p.statLifeMax2 / 50));
                    Vfx.Estouro(alvo.Center, d.Cor, 34f, 12);
                }
                break;
            case 53:
                if (mp.BrasaCd <= 0 && meu)
                {
                    mp.BrasaCd = 20;
                    Proj(p, d, MP.Anel, alvo.Center, Vector2.Zero, Math.Max(1, dano / 2), 1f, 70f);
                }
                if (matou) p.GetModPlayer<ImpetoPlayer>().Impeto = ImpetoPlayer.Max;
                break;
            case 55:
                if (golpe && mp.CobraCd <= 0 && meu)
                {
                    mp.CobraCd = 30;
                    Proj(p, d, MP.Serpente, alvo.Center, new Vector2(p.direction * 10f, -4f), Math.Max(1, (int)(dano * 0.7f)), 1f);
                }
                break;
            case 57: if (golpe || (!proj.IsNull && proj.type == TipoEfeito && (int)proj.ai[0] == MP.Soco)) mp.PunhoHits++; break;
            case 61:
                if (golpe && mp.TripCd <= 0 && meu && ServosTemporarios(p) < 4)
                {
                    mp.TripCd = 45;
                    Servo(p, d, p.Center + new Vector2(-p.direction * 30f, -30f), Math.Max(1, (int)(dano * 0.25f)), true, 300);
                }
                break;
            case 71:
                if (golpe && ++mp.LuaHits >= 12)
                {
                    mp.LuaHits = 0;
                    if (meu)
                    {
                        Vector2 chao = Chao(alvo.Center);
                        Proj(p, d, MP.Queda, new Vector2(alvo.Center.X, alvo.Center.Y - 520f), new Vector2(0f, 18f), dano * 8, 10f, Math.Min(chao.Y - 20f, alvo.Center.Y + 40f));
                    }
                }
                break;
            case 75:
                if (golpe && mp.VereditoGolpe == 1 && !mp.VereditoCurou)
                {
                    mp.VereditoCurou = true;
                    p.Heal(Math.Max(1, p.statLifeMax2 * 3 / 100));
                }
                break;
        }
    }

    // ================================================================== ao sofrer dano
    public static void Ferido(Player p, MiticosPlayer mp, Player.HurtInfo info)
    {
        bool meu = p.whoAmI == Main.myPlayer;
        int n = Miticos.DoItem(p.HeldItem)?.Num ?? -1;
        mp.PunhoHits = 0;
        if (mp.Equip[2] && mp.SoltaCd <= 0)
        {
            // Carapaça Solta: a placa cai e você fica leve
            mp.SoltaT = 300;
            mp.SoltaCd = 1200;
            for (int i = 0; i < 12; i++) Dust.NewDustPerfect(p.Center, DustID.Iron, Main.rand.NextVector2Circular(5f, 5f), 60, default, 1.2f);
            SoundEngine.PlaySound(SoundID.Item37, p.Center);
        }
        if (n == 29) mp.Bloqueios = Math.Min(3, mp.Bloqueios + 1);
        PlayerDeathReason fonte = info.DamageSource;
        if (mp.Equip[38] && !fonte.IsNull)
        {
            NPC agressor = Npc(fonte._sourceNPCIndex);
            if (Vivo(agressor)) agressor.AddBuff(BuffID.OnFire3, 300);
        }
        if (mp.Equip[44] && meu)
        {
            // Costura Malfeita: a dor passa pelo fio até o último inimigo que você feriu
            NPC alvo = Npc(mp.UltimoAlvo);
            if (Vivo(alvo))
            {
                Vector2 a = p.Center, b = alvo.Center;
                for (float k = 0f; k <= 1f; k += 0.08f)
                    Vfx.Soltar(Vfx.PFaisca, Vector2.Lerp(a, b, k), Main.rand.NextVector2Circular(0.6f, 0.6f), Miticos.Def(44).Cor, 12f, 20);
                Ferir(p, alvo, info.Damage * 3);
            }
        }
        if (mp.Equip[56] && mp.EscamaDardo && meu)
        {
            mp.EscamaDardo = false;
            DefMitico d = Miticos.Def(56);
            NPC a = Motor.MaisPerto(p.Center, 600f, -1);
            Vector2 v = !a.IsNull ? (a.Center - p.Center).SafeNormalize(Vector2.UnitX) : new Vector2(p.direction, 0f);
            Proj(p, d, MP.Bala, p.Center, v * 14f, d.DanoBase(1.5f), 2f);
            Vfx.Estouro(p.Center, d.Cor, 22f, 8, false);
        }
        if (mp.Equip[58] && mp.RunaCd <= 0 && info.Damage > p.statLifeMax2 * 0.25f)
        {
            // Runa do Peso: o golpe pesado demais é cortado pela metade
            mp.RunaCd = 1800;
            mp.RunaDevolver = info.Damage / 2;
            Vfx.Choque(p.Center, Miticos.Def(58).Cor, 70f, 18, 2);
        }
    }

    // ================================================================== quando um inimigo morre
    public static void Morreu(NPC npc, MiticosNPC mn)
    {
        if (Main.dedServ || Main.gameMenu) return;
        Player p = Main.LocalPlayer;
        if (p.IsNull || !p.active || p.dead || npc.friendly || npc.lifeMax <= 5 || npc.CountsAsACritter) return;
        if (Vector2.Distance(npc.Center, p.Center) > 1600f) return;
        MiticosPlayer mp = p.GetModPlayer<MiticosPlayer>();
        DefMitico d = Miticos.DoItem(p.HeldItem);
        int dano = d != null ? p.GetWeaponDamage(p.HeldItem) : 0;
        if (mp.Equip[74]) mp.NoGemeoT = 300;
        if (d != null)
            switch (d.Num)
            {
                case 25:  // Cruzeta de Marionete: quem morre dança mais um pouco
                    if (!npc.boss && ServosTemporarios(p) < 4) Servo(p, d, npc.Center, Math.Max(1, dano / 2), true, 360);
                    break;
            }
        // Sopro de Micélio: quem morre dentro de uma nuvem espalha outra
        int te = TipoEfeito, nuvens = 0;
        bool dentro = false;
        int danoNuvem = 0;
        foreach (Projectile q in Main.ActiveProjectiles)
        {
            if (q.owner != p.whoAmI || q.type != te || (int)q.ai[0] != MP.Nuvem) continue;
            nuvens++;
            if (Vector2.Distance(q.Center, npc.Center) < 60f) { dentro = true; danoNuvem = q.damage; }
        }
        if (dentro && nuvens < 12) Proj(p, Miticos.Def(46), MP.Nuvem, npc.Center, Vector2.Zero, danoNuvem, 0f);
    }

    // ================================================================== golpes chegando num inimigo
    public static void Entrando(NPC npc, MiticosNPC mn, ref NPC.HitModifiers mod)
    {
        if (Main.dedServ || Main.gameMenu) return;
        Player p = Main.LocalPlayer;
        if (p.IsNull || !p.active) return;
        MiticosPlayer mp = p.GetModPlayer<MiticosPlayer>();
        // Olhos Dados ao Fogo: nada de sorte, o quarto golpe é sempre crítico
        if (mp.Equip[40])
        {
            if (mp.OlhosConta % 4 == 3) { mod.SetCrit(); mod.SourceDamage *= 1.3f; }
            else mod.DisableCrit();
        }
        if (mp.Equip[23] && mp.MantoPronto) { mod.SetCrit(); mod.SourceDamage *= 1.5f; }
        int n = Miticos.DoItem(p.HeldItem)?.Num ?? -1;
        if (n < 0) return;
        bool golpeando = p.itemAnimation > 0;
        DamageClass c = mod.DamageType;
        bool distancia = c != null && c.CountsAsClass(DamageClass.Ranged);
        switch (n)
        {
            case 7: if (distancia && npc.whoAmI == mp.NotaAlvo) mod.SourceDamage *= 1f + 0.12f * mp.NotaPilha; break;
            case 22: if (distancia && !mn.Uivado) mod.SourceDamage *= 3f; break;
            case 27: if (golpeando && mp.JuraGolpe) mod.SourceDamage *= 3f; break;
            case 29: if (golpeando && mp.BashCarga > 0) mod.SourceDamage *= 1f + 0.4f * mp.BashCarga; break;
            case 75: if (golpeando && mp.VereditoGolpe == 0) mod.SetCrit(); break;
        }
    }

    // frascos e bumerangues míticos avisam aqui quando somem
    public static void ArremessoMorreu(Projectile pr, int itemTipo)
    {
        DefMitico d = Miticos.DoItem(itemTipo);
        if (d == null || pr.owner != Main.myPlayer) return;
        Player p = Main.player[pr.owner];
        if (d.Num == 10)
            // Ovo-Bomba Tecido: do ovo saem três escaravelhos que perseguem e estouram
            for (int i = 0; i < 3; i++)
                Proj(p, d, MP.Bala, pr.Center, new Vector2(Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-7f, -3f)), Math.Max(1, pr.damage / 4), 2f);
    }
}
