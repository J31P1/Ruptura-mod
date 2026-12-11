using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Ruptura.Content.NPCs.Chefes;

// ------------------------------------------------------------------ debuffs dos chefes da V3
public abstract class DebuffChefe : ModBuff
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/Buffs/" + GetType().Name;

    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
        BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
    }
}

// Fuligem Negra (Hidra): fogo preto que não apaga na água e corta a regeneração
public class FuligemNegra : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV3Player>().Fuligem = true;
}

// Metal Derretido (Ferreiro e Forja): dano alto e -10 de defesa enquanto durar
public class MetalDerretido : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex)
    {
        player.GetModPlayer<EfeitosV3Player>().Metal = true;
        player.statDefense -= 10;
    }
}

// Praga de Esporos (Micélia): veneno que não deixa a vida voltar
public class PragaDeEsporos : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV3Player>().Praga = true;
}

// Acorrentado (Carcereiro): preso por uma corrente de luz, só mostra o tempo
public class Acorrentado : DebuffChefe { }

// Acessório trancado (Carcereiro): aparece enquanto houver espaço trancado
public class AcessorioTrancado : DebuffChefe
{
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        Main.buffNoTimeDisplay[Type] = true;
    }
}

// ------------------------------------------------------------------ efeitos no jogador
public class EfeitosV3Player : ModPlayer
{
    public bool Fuligem, Metal, Praga;
    public int PresoTempo;
    public int PresoNPC = -1;
    public float PresoRaio = 240f;

    // espaços de acessório trancados: o item vai para a Forja do Defensor (bank4) e volta quando a fechadura quebra
    readonly List<int> trancaSlot = new();
    readonly List<int> trancaBanco = new();
    public int Trancados => trancaSlot.Count;

    public override void ResetEffects()
    {
        Fuligem = Metal = Praga = false;
    }

    public override void UpdateBadLifeRegen()
    {
        if (Fuligem || Metal || Praga)
        {
            if (Player.lifeRegen > 0) Player.lifeRegen = 0;
            Player.lifeRegenTime = 0;
        }
        if (Fuligem) Player.lifeRegen -= 24;
        if (Metal) Player.lifeRegen -= 30;
        if (Praga) Player.lifeRegen -= 16;
    }

    public override void PostUpdateBuffs()
    {
        if (Main.dedServ) return;
        if (Fuligem && Main.rand.NextBool(3))
        {
            Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.Smoke, 0, -2f, 120, Color.Black, 1.4f);
            d.noGravity = true;
        }
        if (Metal && Main.rand.NextBool(4))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.Torch, 0, 1f, 0, default, 1.2f);
        if (Praga && Main.rand.NextBool(4))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.GlowingMushroom, 0, -1f, 0, default, 1.1f).noGravity = true;
    }

    public static void Prender(Player p, int npc, float raio, int ticks)
    {
        if (p.IsNull || !p.active || p.dead) return;
        var e = p.GetModPlayer<EfeitosV3Player>();
        e.PresoNPC = npc;
        e.PresoRaio = raio;
        e.PresoTempo = Math.Max(e.PresoTempo, ticks);
        p.AddBuff(ModContent.BuffType<Acorrentado>(), ticks);
    }

    public override void PreUpdateMovement()
    {
        if (PresoTempo <= 0) return;
        PresoTempo--;
        if (PresoNPC < 0 || PresoNPC >= Main.maxNPCs || !Main.npc[PresoNPC].active)
        {
            PresoTempo = 0;
            return;
        }
        Vector2 ancora = Main.npc[PresoNPC].Center;
        Vector2 d = Player.Center - ancora;
        float l = d.Length();
        if (l > PresoRaio && l > 1f)
        {
            Vector2 n = d / l;
            float sai = Vector2.Dot(Player.velocity, n);
            if (sai > 0f) Player.velocity -= n * sai;
            Player.velocity -= n * Math.Min(7f, (l - PresoRaio) * 0.08f);
        }
        Player.fallStart = (int)(Player.position.Y / 16f);
        if (!Main.dedServ && Main.rand.NextBool(2))
        {
            Vector2 p = Vector2.Lerp(Player.Center, ancora, Main.rand.NextFloat());
            Dust.NewDustPerfect(p, DustID.BlueTorch, Vector2.Zero, 0, default, 1.1f).noGravity = true;
        }
    }

    // ---- trancas
    static int Cadeado => ModContent.ItemType<Itens.CadeadoDoVeu>();

    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer) return;
        int querem = 0;
        int tipo = ModContent.NPCType<CarcereiroDoVeu.FechaduraVeu>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == tipo && (int)n.ai[1] == Player.whoAmI && n.ai[2] >= 1f) querem++;
        }
        if (querem > Trancados) Trancar();
        else if (querem < Trancados) Destrancar();
        if (Trancados > 0) Player.AddBuff(ModContent.BuffType<AcessorioTrancado>(), 2);
    }

    void Trancar()
    {
        var cand = new List<int>();
        for (int i = 3; i < 10; i++)
        {
            if (!Player.IsItemSlotUnlockedAndUsable(i)) continue;
            Item it = Player.armor[i];
            if (it.IsAir || it.type == Cadeado || trancaSlot.Contains(i)) continue;
            cand.Add(i);
        }
        int banco = -1;
        for (int k = 0; k < 40 && banco < 0; k++)
            if (Player.bank4.item[k].IsAir && !trancaBanco.Contains(k)) banco = k;
        if (cand.Count == 0 || banco < 0)
        {
            // nada para trancar: a fechadura conta mesmo assim, para a contagem bater
            trancaSlot.Add(-1);
            trancaBanco.Add(-1);
            return;
        }
        int s = cand[Main.rand.Next(cand.Count)];
        Item tirado = Player.armor[s];
        Player.bank4.item[banco] = tirado;
        Player.armor[s] = new Item(Cadeado);
        trancaSlot.Add(s);
        trancaBanco.Add(banco);
        SoundEngine.PlaySound(SoundID.Unlock, Player.Center);
        CombatText.NewText(Player.getRect(), new Color(140, 220, 255), Language("Trancado"), true);
    }

    void Destrancar()
    {
        int k = trancaSlot.Count - 1;
        if (k < 0) return;
        Devolver(trancaSlot[k], trancaBanco[k]);
        trancaSlot.RemoveAt(k);
        trancaBanco.RemoveAt(k);
        CombatText.NewText(Player.getRect(), new Color(255, 230, 140), Language("Livre"), true);
    }

    void Devolver(int s, int banco)
    {
        if (s < 0 || banco < 0) return;
        Item guardado = Player.bank4.item[banco];
        if (guardado.IsAir) { if (Player.armor[s].type == Cadeado) Player.armor[s].TurnToAir(); return; }
        Item atual = Player.armor[s];
        Player.armor[s] = guardado;
        Player.bank4.item[banco] = atual;
        if (Player.bank4.item[banco].type == Cadeado) Player.bank4.item[banco].TurnToAir();
        SoundEngine.PlaySound(SoundID.Unlock, Player.Center);
    }

    public void DestrancarTudo()
    {
        while (trancaSlot.Count > 0) Destrancar();
    }

    static string Language(string chave) => Terraria.Localization.Language.GetTextValue("Mods.Ruptura.Efeitos." + chave);

    public override void UpdateDead()
    {
        PresoTempo = 0;
        if (Player.whoAmI == Main.myPlayer) DestrancarTudo();
    }

    public override void OnEnterWorld()
    {
        PresoTempo = 0;
        DestrancarTudo();
    }

    public override void SaveData(TagCompound tag)
    {
        if (trancaSlot.Count == 0) return;
        tag["trSlot"] = new List<int>(trancaSlot);
        tag["trBanco"] = new List<int>(trancaBanco);
    }

    public override void LoadData(TagCompound tag)
    {
        trancaSlot.Clear();
        trancaBanco.Clear();
        if (tag.ContainsKey("trSlot")) trancaSlot.AddRange(tag.GetList<int>("trSlot"));
        if (tag.ContainsKey("trBanco")) trancaBanco.AddRange(tag.GetList<int>("trBanco"));
        while (trancaBanco.Count < trancaSlot.Count) trancaBanco.Add(-1);
    }
}

// ------------------------------------------------------------------ projéteis da V3
public static class AjudaV3
{
    // ai[2] dos lasers e cortes: cor (4 bits) + duração/2 (8 bits) + NPC seguido + 1
    public static float Pacote(int cor, int npc = -1, int duracao = 0) => cor + 16 * Math.Clamp(duracao / 2, 0, 255) + 4096 * (npc + 1);
    public static void Abrir(float v, out int cor, out int npc, out int duracao)
    {
        int i = (int)v;
        cor = i & 15;
        duracao = ((i >> 4) & 255) * 2;
        npc = (i >> 12) - 1;
    }

    public static Color Cor(int i) => ArteChefe.Paleta[Math.Clamp(i, 0, ArteChefe.Paleta.Length - 1)];

    // linha em zigue-zague determinística (raios)
    public static void Raio(Vector2 a, Vector2 b, Color cor, float largura, int semente, int passos = 12)
    {
        var rng = new Random(semente);
        Vector2 ant = a;
        Vector2 perp = (b - a).SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
        for (int i = 1; i <= passos; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, i / (float)passos);
            if (i < passos) p += perp * (float)(rng.NextDouble() * 2 - 1) * 26f;
            ArteChefe.Linha(ant, p, cor, largura);
            ant = p;
        }
    }
}

// Raio que cai do céu: aviso fino e depois o raio em zigue-zague até o chão.
// ai[0] = ticks de aviso, ai[1] = cor, ai[2] = bits extras (1 brasas de fogo, 2 estilhaços de gelo)
public class ProjRaioCeu : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    int T => (int)Projectile.localAI[0];
    int Aviso => Math.Max(8, (int)Projectile.ai[0]);
    const int Ativo = 16;
    float Larg => Projectile.localAI[1] <= 0f ? 1f : Projectile.localAI[1];
    const float Alto = 2600f;   // vem de bem acima da tela: o topo do raio nunca aparece

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 400;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        Projectile.velocity = Vector2.Zero;
        if (Projectile.localAI[1] == 0f) Projectile.localAI[1] = ChefeBase.FeixeEm(Projectile.Center);
        Projectile.localAI[0]++;
        Color cor = AjudaV3.Cor((int)Projectile.ai[1]);
        if (T < Aviso && !Main.dedServ && T % 2 == 0)
            Vfx.Carga(Projectile.Center, cor, 60f * Larg, 1);
        if (T == Aviso)
        {
            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item122, Projectile.Center);
                for (int i = 0; i < 20; i++)
                {
                    Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Electric, Main.rand.NextVector2Circular(7f, 7f), 0, default, 1.4f);
                    d.noGravity = true;
                }
                Vfx.Estouro(Projectile.Center, cor, 90f * Larg, 18);
                Vfx.Choque(Projectile.Center, cor, 220f * Larg, 22, 2);
                float dist = Vector2.Distance(Main.LocalPlayer.Center, Projectile.Center);
                if (dist < 1200f) TremorTela.Somar(4f * Larg * (1f - dist / 1200f));
                if (dist < 500f) Vfx.Clarao(cor, 0.12f);
            }
            int bits = (int)Projectile.ai[2];
            if (Main.netMode != NetmodeID.MultiplayerClient && bits != 0)
            {
                var src = Projectile.GetSource_FromThis();
                int proj = ModContent.ProjectileType<ProjChefe>();
                float esc = 1.1f * (1f + (Larg - 1f) * 0.8f);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 v = new(Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-9f, -4f));
                    if ((bits & 1) != 0)
                        Projectile.NewProjectile(src, Projectile.Center - new Vector2(0, 10), v, proj, Projectile.damage * 2 / 3, 0f, Main.myPlayer,
                            192 + i, ProjChefe.Gravidade | ProjChefe.Queima | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(4), esc);
                    if ((bits & 2) != 0)
                        Projectile.NewProjectile(src, Projectile.Center - new Vector2(0, 10), v * 0.8f, proj, Projectile.damage * 2 / 3, 0f, Main.myPlayer,
                            168 + i, ProjChefe.Gravidade | ProjChefe.Gela | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2), esc);
                }
            }
        }
        if (T >= Aviso)
            Lighting.AddLight(Projectile.Center - new Vector2(0, 200), cor.R / 200f, cor.G / 200f, cor.B / 200f);
        if (T > Aviso + Ativo) Projectile.Kill();
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (T < Aviso || T > Aviso + 9) return false;
        int meia = (int)(18 * Larg);
        var r = new Rectangle((int)Projectile.Center.X - meia, (int)(Projectile.Center.Y - Alto), meia * 2, (int)Alto);
        return r.Intersects(targetHitbox);
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info) => target.AddBuff(BuffID.Electrified, 90);

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        Color c = AjudaV3.Cor((int)Projectile.ai[1]);
        Vector2 chao = Projectile.Center;
        // o topo fica sempre acima da borda de cima da tela, mesmo com zoom afastado
        float yTopo = Math.Min(chao.Y - Alto, Main.screenPosition.Y - 600f / Math.Max(0.5f, Main.GameViewMatrix.Zoom.Y));
        Vector2 topo = new(chao.X, yTopo);
        float l = Larg;
        if (T < Aviso)
        {
            float q = T / (float)Aviso;
            float pisca = 0.3f + 0.25f * (float)Math.Sin(T * 0.9f);
            Vfx.Feixe(topo, chao, c, (70f - 40f * q) * l, pisca * 0.45f);
            ArteChefe.Linha(topo, chao, c * pisca, 3f);
            Vfx.Tex(Vfx.LosangoT, chao, c, 90f * l * (1.4f - 0.4f * q), 22f * l, 0f, pisca + 0.35f);
            Vfx.Anel(chao, c, 46f * l * (1.6f - 0.6f * q), pisca);
            return false;
        }
        float f = 1f - (T - Aviso) / (float)Ativo;
        int semente = Projectile.whoAmI * 31 + (T / 3);
        Vfx.Feixe(topo, chao, c, 150f * l * f, 0.35f * f);
        Vfx.Relampago(topo, chao, c, 46f * l, semente, 16, 0.8f * f);
        Vfx.Relampago(topo, chao, Color.White, 16f * l, semente, 16, f);
        Vfx.Relampago(topo + new Vector2(30f * l, 0), chao, c, 10f * l, semente + 5, 12, 0.6f * f);
        Vfx.Glow(chao, c, 130f * l * f, f);
        Vfx.Estrela(chao, Color.White, 90f * l * f, T * 0.2f, f);
        return false;
    }
}

// Laser reto com aviso. ai[0] = comprimento, ai[1] = ângulo, ai[2] = AjudaV3.Pacote(cor, npc seguido, duração).
// velocity.X = giro por tick depois do aviso, velocity.Y = ticks de aviso (os dois são lidos no primeiro tick).
public class ProjLaser : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    int T => (int)Projectile.localAI[0];
    float Giro => Projectile.localAI[1];
    int Aviso => (int)Projectile.localAI[2];
    int Duracao { get { AjudaV3.Abrir(Projectile.ai[2], out _, out _, out int d); return d <= 0 ? 50 : d; } }
    public float Angulo => Projectile.ai[1] + Giro * Math.Max(0, T - Aviso);
    Vector2 Fim => Projectile.Center + Angulo.ToRotationVector2() * Projectile.ai[0];
    float Larg => Projectile.scale;
    // cores 8 a 15 são as mesmas 0 a 7 em modo "fio": uma linha fina de costura em vez do feixe de energia
    bool Fino { get { AjudaV3.Abrir(Projectile.ai[2], out int cor, out _, out _); return cor >= 8; } }

    // de onde o laser sai quando segue um NPC: os chefes dizem a boca, o olho ou o canhão por aqui
    public static Vector2 OrigemDe(NPC n) => n.ModNPC is IOrigemLaser o ? o.OrigemDoLaser : n.Center;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 900;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        // localAI só tem 3 casas nos projéteis: o aviso (sempre >= 6 depois de lido) marca o primeiro tick
        if (Projectile.localAI[2] == 0f)
        {
            Projectile.localAI[1] = Projectile.velocity.X;
            Projectile.localAI[2] = Math.Max(6f, Projectile.velocity.Y);
            Projectile.velocity = Vector2.Zero;
            Projectile.scale = Fino ? 0.42f : ChefeBase.FeixeEm(Projectile.Center);
        }
        Projectile.velocity = Vector2.Zero;
        Projectile.localAI[0]++;
        AjudaV3.Abrir(Projectile.ai[2], out int cor, out int npc, out _);
        cor &= 7;
        if (npc >= 0 && npc < Main.maxNPCs && Main.npc[npc].active) Projectile.Center = OrigemDe(Main.npc[npc]);
        Color c = AjudaV3.Cor(cor);
        if (Fino)
        {
            // fio esticado: sem estrondo nem tremor, só umas fagulhas correndo pela linha
            if (!Main.dedServ)
            {
                if (T == Aviso) SoundEngine.PlaySound(SoundID.Item17, Projectile.Center);
                if (T > Aviso && T < Aviso + Duracao - 4 && T % 5 == 0)
                {
                    Vector2 pf = Vector2.Lerp(Projectile.Center, Fim, Main.rand.NextFloat());
                    if (Vfx.Perto(pf, 900f)) Vfx.Soltar(Vfx.PEstrela, pf, Main.rand.NextVector2Circular(1.5f, 1.5f), c, 16f, 16, 0f, 0.92f, 0f, 0.1f);
                }
            }
            if (T >= Aviso)
                for (int i = 0; i < 4; i++)
                    Lighting.AddLight(Vector2.Lerp(Projectile.Center, Fim, i / 3f), c.R / 600f, c.G / 600f, c.B / 600f);
            if (T > Aviso + Duracao) Projectile.Kill();
            return;
        }
        if (!Main.dedServ)
        {
            if (T < Aviso) Vfx.Carga(Projectile.Center, c, 70f * Larg, 1);
            if (T == Aviso)
            {
                SoundEngine.PlaySound(SoundID.Item158, Projectile.Center);
                Vfx.Estouro(Projectile.Center, c, 70f * Larg, 12, false);
                Vfx.Choque(Projectile.Center, c, 200f * Larg, 20);
                float dist = Vector2.Distance(Main.LocalPlayer.Center, Projectile.Center);
                if (dist < 1500f) TremorTela.Somar(5f * Larg * (1f - dist / 1500f));
            }
            if (T > Aviso && T < Aviso + Duracao - 4)
            {
                // faíscas ao longo do feixe e na ponta
                Vector2 dir = Angulo.ToRotationVector2();
                for (int k = 0; k < 2; k++)
                {
                    Vector2 p = Vector2.Lerp(Projectile.Center, Fim, Main.rand.NextFloat());
                    if (Vfx.Perto(p, 1000f))
                        Vfx.Soltar(Vfx.PFaisca, p, dir.RotatedBy(Main.rand.NextBool() ? 1.3f : -1.3f) * Main.rand.NextFloat(2f, 7f) + dir * 3f, c, 30f * Larg, 14, 0f, 0.92f);
                }
                Vfx.Soltar(Vfx.PGlow, Projectile.Center + dir * 20f, dir * 6f, c, 90f * Larg, 8);
            }
        }
        if (T >= Aviso)
        {
            for (int i = 0; i < 6; i++)
                Lighting.AddLight(Vector2.Lerp(Projectile.Center, Fim, i / 5f), c.R / 300f, c.G / 300f, c.B / 300f);
        }
        if (T > Aviso + Duracao) Projectile.Kill();
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (T < Aviso + 3 || T > Aviso + Duracao - 4) return false;
        float _ = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, Fim, 26f * Larg, ref _);
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        AjudaV3.Abrir(Projectile.ai[2], out int cor, out _, out _);
        bool fino = cor >= 8;
        cor &= 7;
        Color c = AjudaV3.Cor(cor);
        float l = Larg;
        if (fino)
        {
            Vector2 fa = Projectile.Center, fb = Fim;
            if (T < Aviso)
            {
                float pf = 0.25f + 0.25f * (float)Math.Sin(T * 0.7f);
                ArteChefe.Linha(fa, fb, c * pf, 2f);
                return false;
            }
            int ft = T - Aviso;
            float fe = Math.Min(1f, ft / 4f) * Math.Min(1f, (Duracao - ft) / 10f);
            Vfx.Feixe(fa, fb, c, 34f, 0.45f * fe);
            ArteChefe.Linha(fa, fb, Color.Lerp(c, Color.White, 0.5f) * fe, 5f);
            ArteChefe.Linha(fa, fb, Color.White * fe, 2f);
            // pontos de costura atravessando o fio
            Vector2 fd = Angulo.ToRotationVector2(), fn = new(-fd.Y, fd.X);
            for (float d = 30f; d < Projectile.ai[0]; d += 84f)
            {
                Vector2 p = fa + fd * d;
                if (!Vfx.Perto(p, 1200f)) continue;
                ArteChefe.Linha(p - fn * 8f - fd * 5f, p + fn * 8f + fd * 5f, c * (0.8f * fe), 2f);
            }
            return false;
        }
        if (T < Aviso)
        {
            float q = T / (float)Aviso;
            float pisca = 0.3f + 0.3f * (float)Math.Sin(T * 0.7f);
            Vfx.Feixe(Projectile.Center, Fim, c, (90f - 60f * q) * l, pisca * 0.4f);
            ArteChefe.Linha(Projectile.Center, Fim, c * pisca, (2f + 3f * q) * l);
            Vfx.Glow(Projectile.Center, c, 50f * l * (0.5f + q), 0.6f + 0.4f * q);
            return false;
        }
        int t = T - Aviso;
        float entra = Math.Min(1f, t / 5f) * Math.Min(1f, (Duracao - t) / 8f);
        float pulso = 1f + 0.15f * (float)Math.Sin(T * 0.8f);
        Vector2 a = Projectile.Center, b = Fim;
        Vfx.Feixe(a, b, c, 190f * l * pulso * entra, 0.35f * entra);
        Vfx.Feixe(a, b, c, 96f * l * pulso * entra, 0.8f * entra);
        Vfx.Feixe(a, b, Color.Lerp(c, Color.White, 0.6f), 46f * l * entra, entra);
        Vfx.Feixe(a, b, Color.White, 18f * l * entra, entra);
        // listras que correm pelo feixe
        Vector2 dir = Angulo.ToRotationVector2();
        float passo = 180f * l;
        float corre = (T * 26f) % passo;
        for (float d = corre; d < Projectile.ai[0]; d += passo)
            Vfx.Tex(Vfx.FaiscaT, a + dir * d, Color.White, 150f * l, 30f * l * entra, Angulo, 0.5f * entra);
        Vfx.Glow(a, c, 130f * l * entra * pulso, entra);
        Vfx.Estrela(a, Color.White, 110f * l * entra * pulso, T * 0.11f, entra);
        Vfx.Estrela(a, c, 170f * l * entra, -T * 0.07f, 0.7f * entra);
        return false;
    }
}

// Corte em arco (espadas, lanterna, foice): varre 170 graus em poucos ticks.
// ai[0] = raio, ai[1] = ângulo central, ai[2] = AjudaV3.Pacote(cor, npc seguido). velocity.X = lado do giro (+1/-1)
public class ProjCorte : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    const int Vida = 16;
    const float Abertura = 2.95f;
    int T => (int)Projectile.localAI[0];
    float Lado => Projectile.localAI[1] == 0f ? 1f : Projectile.localAI[1];

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = Vida + 2;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    float Varrido => Math.Min(1f, T / 9f);
    float AngIni => Projectile.ai[1] - Lado * Abertura / 2f;
    float AngAtual => AngIni + Lado * Abertura * Varrido;

    public override void AI()
    {
        if (Projectile.localAI[2] == 0f)
        {
            Projectile.localAI[2] = 1f;
            Projectile.localAI[1] = Projectile.velocity.X >= 0f ? 1f : -1f;
            if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item71, Projectile.Center);
        }
        Projectile.velocity = Vector2.Zero;
        Projectile.localAI[0]++;
        AjudaV3.Abrir(Projectile.ai[2], out _, out int npc, out _);
        if (npc >= 0 && npc < Main.maxNPCs && Main.npc[npc].active) Projectile.Center = Main.npc[npc].Center;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (T > Vida - 3) return false;
        Vector2 c = new(targetHitbox.Center.X, targetHitbox.Center.Y);
        Vector2 d = c - Projectile.Center;
        float l = d.Length();
        float meia = Math.Max(targetHitbox.Width, targetHitbox.Height) / 2f;
        if (l > Projectile.ai[0] + meia || l < Projectile.ai[0] * 0.25f) return false;
        float a = d.ToRotation();
        float ini = Math.Min(AngIni, AngAtual), fim = Math.Max(AngIni, AngAtual);
        for (int k = -1; k <= 1; k++)
        {
            float aa = a + k * MathHelper.TwoPi;
            if (aa >= ini - 0.15f && aa <= fim + 0.15f) return true;
        }
        return false;
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        AjudaV3.Abrir(Projectile.ai[2], out int cor, out _, out _);
        Color c = AjudaV3.Cor(cor);
        float some = T > Vida - 6 ? (Vida - T) / 6f : 1f;
        int n = 18;
        float r = Projectile.ai[0];
        for (int i = 0; i < n; i++)
        {
            float f0 = i / (float)n, f1 = (i + 1) / (float)n;
            if (f1 > Varrido) break;
            float a0 = AngIni + Lado * Abertura * f0, a1 = AngIni + Lado * Abertura * f1;
            float rastro = 0.25f + 0.75f * (f1 / Math.Max(0.01f, Varrido));
            Vector2 p0 = Projectile.Center + a0.ToRotationVector2() * r, p1 = Projectile.Center + a1.ToRotationVector2() * r;
            Vfx.Feixe(p0, p1, c, 90f * rastro, 0.5f * rastro * some);
            ArteChefe.Linha(p0, p1, c * (0.35f * rastro * some), 34f * rastro);
            ArteChefe.Linha(p0, p1, Color.Lerp(c, Color.White, 0.5f) * (0.8f * rastro * some), 14f * rastro);
            Vector2 q0 = Projectile.Center + a0.ToRotationVector2() * r * 0.8f, q1 = Projectile.Center + a1.ToRotationVector2() * r * 0.8f;
            ArteChefe.Linha(q0, q1, c * (0.3f * rastro * some), 10f * rastro);
        }
        return false;
    }
}

// Corrente de luz: voa reto e, se acertar, prende o jogador ao NPC dono por alguns segundos.
// ai[0] = NPC âncora, ai[1] = cor, ai[2] = ticks preso. Volta para o dono no fim.
public class ProjCorrente : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 22;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 70;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    bool Dono(out NPC n)
    {
        n = default;
        int i = (int)Projectile.ai[0];
        if (i < 0 || i >= Main.maxNPCs) return false;
        n = Main.npc[i];
        return n.active;
    }

    public override void AI()
    {
        if (!Dono(out NPC n)) { Projectile.Kill(); return; }
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (Projectile.timeLeft < 30)
        {
            Vector2 volta = (ProjLaser.OrigemDe(n) - Projectile.Center);
            if (volta.Length() < 40f) { Projectile.Kill(); return; }
            Projectile.velocity = volta.SafeNormalize(Vector2.Zero) * 28f;
        }
        Color c = AjudaV3.Cor((int)Projectile.ai[1]);
        Lighting.AddLight(Projectile.Center, c.R / 300f, c.G / 300f, c.B / 300f);
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info)
    {
        EfeitosV3Player.Prender(target, (int)Projectile.ai[0], 230f, Math.Max(30, (int)Projectile.ai[2]));
        if (Projectile.timeLeft > 30) Projectile.timeLeft = 30;
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        if (!Dono(out NPC n)) return false;
        Color c = AjudaV3.Cor((int)Projectile.ai[1]);
        Vector2 a = ProjLaser.OrigemDe(n), b = Projectile.Center;
        float l = Vector2.Distance(a, b);
        int elos = Math.Max(1, (int)(l / 14f));
        Vector2 dir = (b - a).SafeNormalize(Vector2.UnitX);
        ArteChefe.Linha(a, b, c * 0.35f, 10f);
        for (int i = 0; i < elos; i++)
        {
            Vector2 p = a + dir * (i * 14f + 3f);
            Vector2 q = p + dir * 9f;
            ArteChefe.Linha(p, q, i % 2 == 0 ? Color.White * 0.9f : c, i % 2 == 0 ? 5f : 3f);
        }
        Texture2D t = ArteChefe.P(152);
        Main.spriteBatch.Draw(t, b - Main.screenPosition, null, c, Projectile.rotation, t.Size() / 2f, 1.6f, SpriteEffects.None, 0f);
        return false;
    }
}
