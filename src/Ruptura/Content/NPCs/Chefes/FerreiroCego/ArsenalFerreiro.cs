using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes.FerreiroCego;

// O arsenal do Ferreiro Cego: 20 armas do jogo base que ele forja em brasa e solta para caçar o jogador, duas a cada fase,
// sorteadas sem repetir. Voam como o Martelo Amaldiçoado (atravessam blocos, rondam e investem), envoltas no fogo da forja,
// e cada uma ataca do seu jeito e deixa o seu debuff: espadas chegam perto e cortam, lanças voam retas como flechas, arcos
// ficam longe atirando flechas de fogo (e trocam de lado por cima do jogador, como o Eclipse), tomos lançam magia, o
// martelo gira e investe, o bumerangue faz a volta e o mangual roda na corrente antes de bater.
// Os tiros são ProjChefe com a arma no ai[0] (sprite + 1000 x (arma + 1)): o ProjChefe aplica o debuff da arma e, com o
// sprite SpriteArma, desenha o tiro do jogo base dela (raio da Lâmina de Terra, flecha de fogo, morcego infernal...).
public static class ArsenalFerreiro
{
    public const int Espada = 0, Lanca = 1, Arco = 2, Magia = 3, Martelo = 4, Bumerangue = 5, Mangual = 6;
    // como o sprite do tiro do jogo base aponta: para cima (flechas), na diagonal (raios das espadas), para a direita, ou parado
    public const int VCima = 0, VDiag = 1, VDireita = 2, VParado = 3;
    // sprite reservado do ProjChefe: "desenhe o tiro do jogo base desta arma"
    public const int SpriteArma = 995;

    public readonly struct Arma
    {
        public readonly int Item, Tipo, Buff, Tempo, Visual, Jeito;
        public readonly Color Cor;
        public Arma(int item, int tipo, int buff, int tempo, int visual, int jeito, Color cor)
        {
            Item = item; Tipo = tipo; Buff = buff; Tempo = tempo; Visual = visual; Jeito = jeito; Cor = cor;
        }
    }

    public static readonly Arma[] Armas =
    {
        new(ItemID.TerraBlade, Espada, BuffID.BrokenArmor, 300, ProjectileID.TerraBeam, VDiag, new Color(120, 255, 120)),
        new(ItemID.FieryGreatsword, Espada, BuffID.OnFire, 300, 0, VParado, new Color(255, 120, 40)),
        new(ItemID.Excalibur, Espada, BuffID.Ichor, 300, ProjectileID.LightBeam, VDiag, new Color(255, 230, 110)),
        new(ItemID.NightsEdge, Espada, BuffID.ShadowFlame, 240, ProjectileID.NightBeam, VDiag, new Color(190, 90, 255)),
        new(ItemID.Frostbrand, Espada, BuffID.Frostburn2, 240, ProjectileID.FrostBoltSword, VCima, new Color(140, 220, 255)),
        new(ItemID.Muramasa, Espada, BuffID.Bleeding, 420, 0, VParado, new Color(90, 150, 255)),
        new(ItemID.Gungnir, Lanca, BuffID.Slow, 180, 0, VParado, new Color(255, 220, 120)),
        new(ItemID.DarkLance, Lanca, BuffID.Darkness, 300, 0, VParado, new Color(160, 90, 230)),
        new(ItemID.MushroomSpear, Lanca, BuffID.Poisoned, 360, ProjectileID.Mushroom, VParado, new Color(90, 150, 255)),
        new(ItemID.ChlorophytePartisan, Lanca, BuffID.Venom, 180, ProjectileID.SporeCloud, VParado, new Color(140, 255, 120)),
        new(ItemID.MoltenFury, Arco, BuffID.OnFire3, 240, ProjectileID.FireArrow, VCima, new Color(255, 120, 40)),
        new(ItemID.HellwingBow, Arco, BuffID.Weak, 480, ProjectileID.Hellwing, VDireita, new Color(255, 90, 50)),
        new(ItemID.DaedalusStormbow, Arco, BuffID.Confused, 90, ProjectileID.HolyArrow, VCima, new Color(255, 160, 220)),
        new(ItemID.Tsunami, Arco, BuffID.Chilled, 300, ProjectileID.FrostburnArrow, VCima, new Color(90, 200, 255)),
        new(ItemID.CursedFlames, Magia, BuffID.CursedInferno, 240, ProjectileID.CursedFlameFriendly, VParado, new Color(170, 255, 60)),
        new(ItemID.MagnetSphere, Magia, BuffID.Electrified, 180, ProjectileID.MagnetSphereBall, VParado, new Color(120, 230, 255)),
        new(ItemID.CrystalStorm, Magia, BuffID.WitheredWeapon, 300, ProjectileID.CrystalStorm, VCima, new Color(255, 140, 255)),
        new(ItemID.Pwnhammer, Martelo, BuffID.Dazed, 90, 0, VParado, new Color(255, 200, 90)),
        new(ItemID.Flamarang, Bumerangue, BuffID.Oiled, 420, 0, VParado, new Color(255, 130, 40)),
        new(ItemID.Sunfury, Mangual, BuffID.Burning, 180, ProjectileID.BallofFire, VParado, new Color(255, 150, 40)),
    };

    public static Arma De(int slot) => Armas[Math.Clamp(slot, 0, Armas.Length - 1)];

    // o debuff que cada arma deixa (por contato e pelos tiros dela)
    public static void Aplicar(Player alvo, int slot)
    {
        Arma a = De(slot);
        alvo.AddBuff(a.Buff, a.Tempo);
        if (a.Item == ItemID.Tsunami) alvo.AddBuff(BuffID.Wet, a.Tempo);
    }

    public static Texture2D? TexItem(int id)
    {
        try
        {
            Main.instance.LoadItem(id);
            Texture2D t = TextureAssets.Item[id].Value;
            return t.IsNull ? null : t;
        }
        catch (Exception) { return null; }
    }

    public static Texture2D? TexTiro(int id)
    {
        try
        {
            Main.instance.LoadProjectile(id);
            Texture2D t = TextureAssets.Projectile[id].Value;
            return t.IsNull ? null : t;
        }
        catch (Exception) { return null; }
    }

    // chamado pelo PreDraw do ProjChefe quando o tiro é de uma arma do arsenal com o sprite SpriteArma
    public static bool DesenharTiro(Projectile p, int slot, float esc)
    {
        Arma a = De(slot);
        Texture2D? tn = a.Visual > 0 ? TexTiro(a.Visual) : null;
        if (!tn.HasValue)
        {
            // sem a textura do jogo base: uma bola de fogo na cor da arma
            float al = 1f - p.alpha / 255f;
            Vfx.Glow(p.Center, Vfx.Fogo, 30f * esc, 0.6f * al);
            Vfx.Glow(p.Center, a.Cor, 16f * esc, 0.9f * al);
            Vfx.Glow(p.Center, Color.White, 7f * esc, 0.9f * al);
            return true;
        }
        Texture2D t = tn.Value;
        int quadros = Math.Max(1, Main.projFrames[a.Visual]);
        int q = (int)(p.localAI[1] / 5f + p.whoAmI) % quadros;
        int h = t.Height / quadros;
        Rectangle src = new(0, q * h, t.Width, h);
        float va = p.velocity.ToRotation();
        float rot = a.Jeito switch
        {
            VCima => va + MathHelper.PiOver2,
            VDiag => va + MathHelper.PiOver4,
            VDireita => va,
            _ => 0f,
        };
        SpriteEffects fx = a.Jeito == VDireita && p.velocity.X < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
        float alfa = 1f - p.alpha / 255f;
        float s = esc * p.scale;
        // halo de brasa da forja por baixo de tudo: os tiros do arsenal saem em fogo
        float pulso = 1f + 0.12f * (float)Math.Sin(p.localAI[1] * 0.4f + p.whoAmI);
        Vfx.Glow(p.Center, Vfx.Fogo, 30f * s * pulso, 0.5f * alfa);
        Vfx.Glow(p.Center, a.Cor, 18f * s, 0.55f * alfa);
        for (int k = p.oldPos.Length - 1; k > 0; k--)
        {
            if (p.oldPos[k] == Vector2.Zero) continue;
            float f = (1f - k / (float)p.oldPos.Length) * 0.4f * alfa;
            Main.spriteBatch.Draw(t, p.oldPos[k] + p.Size / 2f - Main.screenPosition, src, Vfx.Soma(a.Cor, f), rot, src.Size() / 2f, s, fx, 0f);
        }
        Main.spriteBatch.Draw(t, p.Center - Main.screenPosition, src, Color.White * alfa, rot, src.Size() / 2f, s, fx, 0f);
        return true;
    }
}

// Uma arma do arsenal. ai[0] = Ferreiro, ai[1] = arma (0-19), ai[2] = tempo no estado, ai[3] = estado (-1 nascendo).
public class ArmaForjada : ModNPC
{
    public override string Texture => ArteChefe.Vazio;

    const int Nascendo = -1, Rondar = 0, Preparar = 1, Atacar = 2, Voltar = 3;
    public int Slot => Math.Clamp((int)NPC.ai[1], 0, ArsenalFerreiro.Armas.Length - 1);
    ArsenalFerreiro.Arma A => ArsenalFerreiro.Armas[Slot];
    int Tipo => A.Tipo;
    ref float T => ref NPC.ai[2];
    int Est => (int)NPC.ai[3];

    // sincronizados no SendExtraAI
    Vector2 ponto, ponto2;
    float lado = 1f;
    int ciclo, combo;
    // só visual
    float ang, giro;
    readonly Vector2[] rastroP = new Vector2[8];
    readonly float[] rastroR = new float[8];

    static bool Serv => Main.netMode != NetmodeID.MultiplayerClient;
    static float R => Escala.Ritmo;
    const float Esc = 1.7f;

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 1;
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = NPC.height = 54;
        NPC.lifeMax = 2200; NPC.damage = 66; NPC.defense = 28;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.3f;
        NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.NPCDeath14;
        NPC.aiStyle = -1;
        NPC.lavaImmune = true;
        NPC.value = 0f;
        NPC.buffImmune[BuffID.OnFire] = true;
        NPC.buffImmune[BuffID.OnFire3] = true;
        NPC.buffImmune[BuffID.Confused] = true;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(NPC.lifeMax / Escala.MultJogo * Escala.Vida * 0.8f);
        NPC.damage = (int)(NPC.damage / Escala.MultJogo * Escala.Dano);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(ponto.X); writer.Write(ponto.Y);
        writer.Write(ponto2.X); writer.Write(ponto2.Y);
        writer.Write(lado);
        writer.Write((byte)(ciclo & 255));
        writer.Write((byte)combo);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        ponto = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        ponto2 = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        lado = reader.ReadSingle();
        ciclo = reader.ReadByte();
        combo = reader.ReadByte();
    }

    bool ChefeVivo
    {
        get
        {
            int i = (int)NPC.ai[0];
            return i >= 0 && i < Main.maxNPCs && Main.npc[i].active && Main.npc[i].type == ModContent.NPCType<FerreiroCego>();
        }
    }

    void Mudar(int e)
    {
        NPC.ai[3] = e;
        T = 0;
        NPC.netUpdate = true;
    }

    void Ir(Vector2 alvo, float vel, float inercia)
    {
        Vector2 d = alvo - NPC.Center;
        float dist = d.Length();
        Vector2 quer = dist < 1f ? Vector2.Zero : d / dist * Math.Min(vel, dist / 6f + 1f);
        NPC.velocity = (NPC.velocity * (inercia - 1f) + quer) / inercia;
    }

    // vai até o ponto exato deste tique (movimento desenhado, como o golpe da espada e a volta do bumerangue)
    void Por(Vector2 alvo) => NPC.velocity = alvo - NPC.Center;

    static float Girar(float a, float b, float k) => a + MathHelper.WrapAngle(b - a) * k;

    void Tiro(Vector2 de, Vector2 vel, int sprite, int flags, float esc = 1.2f, int dano = 24)
    {
        if (!Serv) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), de, vel, ModContent.ProjectileType<ProjChefe>(), Escala.Proj(dano), 0f, Main.myPlayer,
            sprite % 1000 + 1000 * (Slot + 1), flags, esc);
    }

    void Arma(Vector2 de, Vector2 vel, int flags, float esc = 1.2f, int dano = 24) => Tiro(de, vel, ArsenalFerreiro.SpriteArma, flags, esc, dano);

    void Aviso(Vector2 de, float comp, float angulo, int cor)
    {
        if (!Serv) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), de, Vector2.Zero, ModContent.ProjectileType<ProjAviso>(), 0, 0f, Main.myPlayer, comp, angulo, cor);
    }

    void Explodir(Vector2 c, float raio, int dano)
    {
        if (!Serv) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), c, Vector2.Zero, ModContent.ProjectileType<ProjExplosao>(), Escala.Proj(dano), 0f, Main.myPlayer, raio);
    }

    static void Som(SoundStyle s, Vector2 p)
    {
        if (!Main.dedServ) SoundEngine.PlaySound(s, p);
    }

    static readonly int Fogo = ProjChefe.Queima | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(4);

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => Est != Nascendo;

    public override void OnHitPlayer(Player target, Player.HurtInfo info) => ArsenalFerreiro.Aplicar(target, Slot);

    public override void AI()
    {
        if (!ChefeVivo)
        {
            NPC.life = 0;
            NPC.HitEffect();
            NPC.active = false;
            return;
        }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        T++;
        int t = (int)T;
        Vector2 paraP = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
        float dist = Vector2.Distance(p.Center, NPC.Center);
        float angQuer = paraP.ToRotation();
        NPC.dontTakeDamage = Est == Nascendo;

        if (!p.active || p.dead)
        {
            NPC.velocity.Y -= 0.4f;
            if (t > 120 && Serv) { NPC.active = false; NPC.netUpdate = true; }
            Aura();
            return;
        }

        if (Est == Nascendo)
        {
            // sai da bigorna em brasa, girando, e se apresenta pelo nome
            if (t == 1)
            {
                lado = p.Center.X > NPC.Center.X ? -1f : 1f;
                if (!Main.dedServ)
                {
                    Vfx.Estouro(NPC.Center, Vfx.Fogo, 70f, 18);
                    Som(SoundID.Item37, NPC.Center);
                    CombatText.NewText(NPC.getRect(), A.Cor, Lang.GetItemNameValue(A.Item), true);
                }
            }
            NPC.velocity = new Vector2(0f, -5f * (1f - t / 40f));
            giro += 0.5f * (1f - t / 50f);
            ang = giro;
            if (Serv && t >= 40) Mudar(Rondar);
            Rastro();
            Aura();
            return;
        }

        switch (Tipo)
        {
            case ArsenalFerreiro.Espada: Espada(p, t, paraP, dist, ref angQuer); break;
            case ArsenalFerreiro.Lanca: Lanca(p, t, paraP, ref angQuer); break;
            case ArsenalFerreiro.Arco: Arco(p, t, paraP); break;
            case ArsenalFerreiro.Magia: Magia(p, t, paraP); break;
            case ArsenalFerreiro.Martelo: Martelo(p, t, paraP); break;
            case ArsenalFerreiro.Bumerangue: Bumerangue(p, t, paraP); break;
            default: Mangual(p, t, paraP); break;
        }

        if (Tipo == ArsenalFerreiro.Espada || Tipo == ArsenalFerreiro.Lanca || Tipo == ArsenalFerreiro.Arco)
            ang = Est == Atacar && Tipo == ArsenalFerreiro.Espada ? angQuer : Girar(ang, angQuer, 0.22f);
        else if (Tipo == ArsenalFerreiro.Magia)
            ang = NPC.velocity.X * 0.04f;
        else
            ang = giro;
        Rastro();
        Aura();
    }

    // ---------------- espadas: rondam, erguem a lâmina para trás, investem e cortam ao chegar perto
    void Espada(Player p, int t, Vector2 paraP, float dist, ref float angQuer)
    {
        float ladoG = ciclo % 2 == 0 ? 1f : -1f;
        float costas = (NPC.Center - p.Center).ToRotation();
        switch (Est)
        {
            case Rondar:
            {
                float orb = t * 0.025f + NPC.whoAmI * 1.7f;
                Ir(p.Center + new Vector2((float)Math.Cos(orb) * 230f, -110f + (float)Math.Sin(orb * 1.4f) * 70f), 9f, 18f);
                if (Serv && t > 80 / R) Mudar(Preparar);
                break;
            }
            case Preparar:
            {
                // recua e ergue a lâmina para trás, brilhando na ponta
                NPC.velocity = NPC.velocity * 0.88f - paraP * 0.3f;
                angQuer = costas - ladoG * 0.6f;
                if (!Main.dedServ && t % 2 == 0) Vfx.Carga(NPC.Center - paraP * 40f, A.Cor, 46f);
                if (t == 2) Som(SoundID.Item71, NPC.Center);
                if (Serv && t >= 20)
                {
                    NPC.velocity = paraP * 17f * (float)Math.Sqrt(R);
                    Mudar(Voltar);   // Voltar aqui é a investida (o Atacar é o corte)
                }
                break;
            }
            case Voltar:
            {
                // investe com a lâmina erguida, corrigindo um pouco a mira
                float v = NPC.velocity.Length();
                NPC.velocity = Vector2.Lerp(NPC.velocity.SafeNormalize(paraP), paraP, 0.05f) * v;
                angQuer = costas - ladoG * 0.6f;
                if (Serv && (dist < 140f || t > 36))
                {
                    // o corte gira em volta de um ponto entre a espada e o jogador: a lâmina passa por onde ele está
                    ponto = NPC.Center + paraP * 70f;
                    ponto2 = new Vector2((NPC.Center - ponto).ToRotation() - ladoG * 0.6f, 0f);
                    Mudar(Atacar);
                }
                break;
            }
            case Atacar:
            {
                const int dura = 16;
                float k = Math.Min(1f, t / (float)dura);
                float e = k * k * (3f - 2f * k);
                float a = ponto2.X + ladoG * 4.4f * e;
                Por(ponto + a.ToRotationVector2() * 70f);
                angQuer = a;
                if (t == 2) Som(SoundID.Item1, NPC.Center);
                if (t == 8) GolpeEspecial(p, paraP);
                if (A.Item == ItemID.FieryGreatsword && (t == 6 || t == 9 || t == 12))
                {
                    Vector2 c = ponto + a.ToRotationVector2() * 130f;
                    Explodir(c, 64f, 26);
                    if (!Main.dedServ) Vfx.Estouro(c, Vfx.Fogo, 50f, 10);
                }
                if (t >= dura)
                {
                    NPC.velocity = (ponto2.X + ladoG * 4.4f + ladoG * MathHelper.PiOver2).ToRotationVector2() * 6f;
                    if (Serv)
                    {
                        ciclo++;
                        if (A.Item == ItemID.Muramasa && combo < 2)
                        {
                            // a Muramasa corta três vezes seguidas, quase sem preparar
                            combo++;
                            Mudar(Preparar);
                            T = 12;
                        }
                        else
                        {
                            combo = 0;
                            Mudar(Rondar);
                        }
                    }
                }
                break;
            }
        }
    }

    void GolpeEspecial(Player p, Vector2 paraP)
    {
        Vector2 de = NPC.Center;
        Vector2 mira = (p.Center - de).SafeNormalize(paraP);
        int item = A.Item;
        if (item == ItemID.TerraBlade)
        {
            // dois raios de terra em X
            for (int s = -1; s <= 1; s += 2)
                Arma(de, mira.RotatedBy(s * 0.12f) * 12f, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(7), 1.3f, 26);
            Som(SoundID.Item60, de);
        }
        else if (item == ItemID.FieryGreatsword)
        {
            // o vulcão: brasas espirram do corte (as explosões vão no arco do golpe)
            for (int i = 0; i < 6; i++)
                Tiro(de, new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-10f, -5f)), 192 + i, ProjChefe.Gravidade | Fogo, 1.2f);
            Som(SoundID.Item20, de);
        }
        else if (item == ItemID.Excalibur)
        {
            // raio de luz e um anel de faíscas sagradas
            Arma(de, mira * 13f, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5), 1.3f, 26);
            for (int i = 0; i < 8; i++)
                Tiro(ponto, (MathHelper.TwoPi * i / 8f).ToRotationVector2() * 4f, ProjChefe.SpriteFeixe,
                    ProjChefe.Acelera | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5), 1.1f, 20);
            Som(SoundID.Item60, de);
        }
        else if (item == ItemID.NightsEdge)
        {
            // raio da noite: sai devagar e acelera
            Arma(de, mira * 6f, ProjChefe.Acelera | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(6), 1.4f, 26);
            Som(SoundID.Item60, de);
        }
        else if (item == ItemID.Frostbrand)
        {
            for (int s = -1; s <= 1; s++)
                Arma(de, mira.RotatedBy(s * 0.2f) * 11f, ProjChefe.Gela | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2), 1.3f, 24);
            Som(SoundID.Item28, de);
        }
        else if (item == ItemID.Muramasa)
        {
            // fios de água cortante, curtos
            for (int s = -1; s <= 1; s += 2)
                Tiro(de, mira.RotatedBy(s * 0.25f) * 15f, ProjChefe.SpriteFeixe, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2), 1.2f, 20);
        }
    }

    // ---------------- lanças: miram com aviso e voam retas como flecha, atravessando tudo
    void Lanca(Player p, int t, Vector2 paraP, ref float angQuer)
    {
        switch (Est)
        {
            case Rondar:
            {
                float orb = t * 0.02f + NPC.whoAmI * 2.3f;
                Ir(p.Center + new Vector2((float)Math.Cos(orb) * 380f, -150f + (float)Math.Sin(orb * 1.3f) * 90f), 10f, 18f);
                if (Serv && t > 70 / R)
                {
                    ponto = p.Center + p.velocity * 10f;
                    Mudar(Preparar);
                }
                break;
            }
            case Preparar:
            {
                Vector2 d = (ponto - NPC.Center).SafeNormalize(paraP);
                NPC.velocity = NPC.velocity * 0.85f - d * 0.25f;
                angQuer = d.ToRotation();
                if (t == 2) { Aviso(NPC.Center, 1200f, d.ToRotation(), 4); Som(SoundID.Item71, NPC.Center); }
                if (!Main.dedServ && t % 2 == 0) Vfx.Carga(NPC.Center + d * 50f, A.Cor, 40f);
                if (Serv && t >= 26)
                {
                    NPC.velocity = d * 24f * (float)Math.Sqrt(R);
                    Mudar(Atacar);
                }
                break;
            }
            case Atacar:
            {
                angQuer = NPC.velocity.ToRotation();
                Vector2 dv = NPC.velocity.SafeNormalize(Vector2.UnitX);
                if (t == 1)
                {
                    Som(SoundID.Item1, NPC.Center);
                    if (A.Item == ItemID.Gungnir)
                        // lanças fantasmas de luz voam paralelas, uma de cada lado
                        for (int s = -1; s <= 1; s += 2)
                            Tiro(NPC.Center + dv.RotatedBy(MathHelper.PiOver2) * 80f * s, dv * 20f, ProjChefe.SpriteFeixe,
                                ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5), 2f, 24);
                }
                if (A.Item == ItemID.MushroomSpear && t % 5 == 0)
                    Arma(NPC.Center, Vector2.Zero, ProjChefe.Atravessa | ProjChefe.Curto, 1.3f, 22);
                if (A.Item == ItemID.ChlorophytePartisan && t % 7 == 0)
                    Arma(NPC.Center, Main.rand.NextVector2Circular(1f, 1f), ProjChefe.Atravessa | ProjChefe.Fumaca | ProjChefe.Cor(7), 1.4f, 20);
                if (A.Item == ItemID.DarkLance && t % 6 == 0 && !Main.dedServ)
                    Vfx.Soltar(Vfx.PFumacaEscura, NPC.Center, -NPC.velocity * 0.1f, new Color(40, 20, 60) * 0.8f, 60f, 40, 1f);
                if (Serv && t >= 36) Mudar(Voltar);
                break;
            }
            case Voltar:
            {
                NPC.velocity *= 0.9f;
                if (t == 1 && A.Item == ItemID.DarkLance)
                    // ao parar, a escuridão da lança se abre em dardos de sombra
                    for (int i = 0; i < 6; i++)
                        Tiro(NPC.Center, (MathHelper.TwoPi * i / 6f).ToRotationVector2() * 5f, ProjChefe.SpriteFeixe,
                            ProjChefe.Acelera | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(6), 1.2f, 22);
                if (Serv && t >= 24) { ciclo++; Mudar(Rondar); }
                break;
            }
        }
    }

    // ---------------- arcos: longe, no alto, de um lado do jogador, atiram flechas de fogo e trocam de lado por cima dele
    void Arco(Player p, int t, Vector2 paraP)
    {
        int periodo = (int)(56 / R);
        if (Est == Rondar)
        {
            Ir(p.Center + new Vector2(lado * 520f, -240f + (float)Math.Sin(t * 0.03f + NPC.whoAmI) * 50f), 12f, 16f);
            if (t > 20 && t % periodo == periodo - 1) Rajada(p, paraP);
            if (Serv && t > periodo * 3 + 12) Mudar(Atacar);
        }
        else
        {
            // travessia em arco por cima do jogador
            float s = Math.Min(1f, t / 70f);
            Vector2 alvo = p.Center + new Vector2(lado * 520f * (float)Math.Cos(MathHelper.Pi * s), -240f - (float)Math.Sin(MathHelper.Pi * s) * 260f);
            Ir(alvo, 24f, 5f);
            if (Serv && t >= 70) { lado = -lado; ciclo++; Mudar(Rondar); }
        }
    }

    void Rajada(Player p, Vector2 paraP)
    {
        Vector2 de = NPC.Center + paraP * 30f;
        int item = A.Item;
        Som(SoundID.Item5, de);
        if (!Main.dedServ) Vfx.Estouro(de, Vfx.Fogo, 30f, 6, false);
        if (item == ItemID.MoltenFury)
        {
            for (int s = -1; s <= 1; s++)
                Arma(de, paraP.RotatedBy(s * 0.1f) * 14f, Fogo, 1.3f, 24);
        }
        else if (item == ItemID.HellwingBow)
        {
            // morcegos do inferno que perseguem
            for (int s = -1; s <= 1; s++)
                Arma(de, paraP.RotatedBy(s * 0.45f) * 7f, ProjChefe.Teleguiado | Fogo, 1.3f, 22);
        }
        else if (item == ItemID.DaedalusStormbow)
        {
            // atira para o céu e as flechas chovem sobre o jogador
            for (int i = 0; i < 7; i++)
            {
                Vector2 o = p.Center + new Vector2(Main.rand.NextFloat(-320f, 320f), -660f);
                Vector2 para = p.Center + new Vector2(Main.rand.NextFloat(-90f, 90f), 0f);
                Arma(o, (para - o).SafeNormalize(Vector2.UnitY) * 15f, Fogo, 1.3f, 22);
            }
            Arma(de, new Vector2(0f, -16f), Fogo, 1.3f, 22);
        }
        else
        {
            // Tsunami: leque de cinco
            for (int s = -2; s <= 2; s++)
                Arma(de, paraP.RotatedBy(s * 0.12f) * 15f, Fogo, 1.3f, 22);
        }
    }

    // ---------------- tomos: rondam a meia distância e conjuram
    void Magia(Player p, int t, Vector2 paraP)
    {
        if (Est == Rondar)
        {
            float orb = t * 0.018f + NPC.whoAmI * 1.3f;
            Ir(p.Center + new Vector2((float)Math.Cos(orb) * 360f, -200f + (float)Math.Sin(orb * 2f) * 60f), 9f, 20f);
            if (Serv && t > 70 / R) Mudar(Atacar);
            return;
        }
        NPC.velocity *= 0.9f;
        if (!Main.dedServ && t < 20) Vfx.Carga(NPC.Center, A.Cor, 60f);
        Vector2 de = NPC.Center + paraP * 26f;
        int item = A.Item;
        if (item == ItemID.CursedFlames && t == 20)
        {
            // bolas de fogo amaldiçoado que quicam
            for (int s = -1; s <= 1; s++)
                Arma(de, paraP.RotatedBy(s * 0.25f) * 9f, ProjChefe.Gravidade | ProjChefe.Quica | ProjChefe.Brilho | ProjChefe.Cor(7), 1.4f, 24);
            Som(SoundID.Item20, de);
        }
        else if (item == ItemID.MagnetSphere)
        {
            if (t == 12)
            {
                Arma(de, paraP * 3f, ProjChefe.Teleguiado | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2), 1.6f, 24);
                Som(SoundID.Item8, de);
            }
            // descargas: um dardo de raio rápido e o traço elétrico até ele
            if (t >= 20 && t <= 38 && t % 6 == 2)
            {
                Tiro(de, paraP * 18f, ProjChefe.SpriteFeixe, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(2), 1.1f, 20);
                Som(SoundID.Item93, de);
                if (!Main.dedServ)
                    for (int i = 0; i < 12; i++)
                        Dust.NewDustPerfect(de + paraP * i * 18f + Main.rand.NextVector2Circular(6f, 6f), DustID.Electric, Vector2.Zero, 0, default, 0.9f).noGravity = true;
            }
        }
        else if (item == ItemID.CrystalStorm && t >= 14 && t <= 34 && t % 2 == 0)
        {
            Arma(de, paraP.RotatedBy(Main.rand.NextFloat(-0.2f, 0.2f)) * Main.rand.NextFloat(12f, 15f),
                ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(3), 1.3f, 20);
            if (t % 6 == 2) Som(SoundID.Item9, de);
        }
        if (Serv && t >= 44) { ciclo++; Mudar(Rondar); }
    }

    // ---------------- martelo: o Martelo Amaldiçoado de verdade: persegue girando e investe três vezes
    void Martelo(Player p, int t, Vector2 paraP)
    {
        if (Est == Rondar)
        {
            NPC.velocity += paraP * 0.35f;
            if (NPC.velocity.Length() > 9f) NPC.velocity = NPC.velocity.SafeNormalize(paraP) * 9f;
            giro += 0.3f;
            if (Serv && t > 100 / R) Mudar(Atacar);
            return;
        }
        giro += 0.5f;
        int k = t % 26;
        if (k == 1)
        {
            NPC.velocity = paraP * 16f * (float)Math.Sqrt(R);
            Som(SoundID.Item1, NPC.Center);
            // o golpe do martelo solta fagulhas para trás
            for (int i = 0; i < 4; i++)
                Tiro(NPC.Center, -paraP.RotatedBy(Main.rand.NextFloat(-0.7f, 0.7f)) * Main.rand.NextFloat(4f, 7f), 192 + i, ProjChefe.Gravidade | Fogo, 1.1f, 20);
        }
        else if (k > 18) NPC.velocity *= 0.85f;
        if (Serv && t >= 78) { ciclo++; Mudar(Rondar); }
    }

    // ---------------- bumerangue: ronda e se arremessa numa volta em gota em torno do jogador, deixando fogo no caminho
    void Bumerangue(Player p, int t, Vector2 paraP)
    {
        if (Est == Rondar)
        {
            float orb = t * 0.02f + NPC.whoAmI;
            Ir(p.Center + new Vector2((float)Math.Cos(orb) * 300f, -170f), 10f, 16f);
            giro += 0.15f;
            if (Serv && t > 80 / R)
            {
                ponto = NPC.Center;
                ponto2 = p.Center + paraP * 220f;
                lado = Main.rand.NextBool() ? 1f : -1f;
                Mudar(Atacar);
            }
            return;
        }
        const int dura = 60;
        float s = Math.Min(1f, t / (float)dura);
        Vector2 ida = ponto2 - ponto;
        Vector2 perp = ida.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
        Por(ponto + ida * (float)Math.Sin(MathHelper.Pi * s) + perp * ida.Length() * 0.35f * (float)Math.Sin(MathHelper.TwoPi * s) * lado);
        giro += 0.55f;
        if (t == 1) Som(SoundID.Item1, NPC.Center);
        if (t % 4 == 0) Tiro(NPC.Center, Main.rand.NextVector2Circular(0.6f, 0.6f), 192 + t % 8, Fogo | ProjChefe.Curto, 1.1f, 20);
        if (Serv && t >= dura) { ciclo++; Mudar(Rondar); }
    }

    // ---------------- mangual: roda na corrente em volta de uma âncora perto do jogador, bate e solta bolas de fogo
    void Mangual(Player p, int t, Vector2 paraP)
    {
        Vector2 ancoraQuer = p.Center + new Vector2(lado * 240f, -160f);
        if (ponto == Vector2.Zero) ponto = NPC.Center;
        switch (Est)
        {
            case Rondar:
            {
                ponto = Vector2.Lerp(ponto, ancoraQuer, 0.05f);
                giro += 0.22f * R;
                Vector2 alvo = ponto + giro.ToRotationVector2() * 120f;
                if (t < 12) Ir(alvo, 16f, 4f); else Por(alvo);
                if (Serv && t > 90 / R) Mudar(Atacar);
                break;
            }
            case Atacar:
            {
                if (t == 1) { NPC.velocity = paraP * 19f; Som(SoundID.Item1, NPC.Center); }
                giro += 0.4f;
                if (t == 18)
                {
                    for (int i = 0; i < 5; i++)
                        Arma(NPC.Center, new Vector2(Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-8f, -3f)), ProjChefe.Gravidade | Fogo, 1.4f, 22);
                    if (!Main.dedServ) Vfx.Estouro(NPC.Center, Vfx.Fogo, 60f, 12);
                    Som(SoundID.Item14, NPC.Center);
                    if (Serv) Mudar(Voltar);
                }
                break;
            }
            default:
            {
                ponto = Vector2.Lerp(ponto, ancoraQuer, 0.05f);
                giro += 0.3f;
                Ir(ponto + giro.ToRotationVector2() * 120f, 16f, 6f);
                if (Serv && t >= 24) { lado = -lado; ciclo++; Mudar(Rondar); }
                break;
            }
        }
    }

    // ---------------- visual
    void Rastro()
    {
        if (Main.dedServ) return;
        for (int i = rastroP.Length - 1; i > 0; i--) { rastroP[i] = rastroP[i - 1]; rastroR[i] = rastroR[i - 1]; }
        rastroP[0] = NPC.Center;
        rastroR[0] = ang;
    }

    // a aura de fogo da forja: chamas sobem da arma inteira, com faíscas e luz
    void Aura()
    {
        Lighting.AddLight(NPC.Center, 0.95f, 0.5f, 0.15f);
        if (Main.dedServ || !Vfx.Perto(NPC.Center)) return;
        // as chamas saem ao longo da arma: da lâmina, do arco (que fica em pé) ou em volta do tomo
        Vector2 eixo = Tipo == ArsenalFerreiro.Arco ? (ang + MathHelper.PiOver2).ToRotationVector2()
            : Tipo == ArsenalFerreiro.Magia ? Main.rand.NextVector2Unit() * 0.6f : ang.ToRotationVector2();
        float comp = 40f;
        Vector2 pos = NPC.Center + eixo * Main.rand.NextFloat(-comp, comp) + Main.rand.NextVector2Circular(10f, 10f);
        Vfx.Labareda(pos, new Vector2(0f, -1.8f) - NPC.velocity * 0.1f, Vfx.Fogo, 26f);
        if (Main.rand.NextBool(2))
            Vfx.Labareda(NPC.Center + Main.rand.NextVector2Circular(30f, 30f), new Vector2(0f, -1.4f), Color.Lerp(Vfx.Fogo, A.Cor, 0.35f), 18f);
        if (Main.rand.NextBool(4))
        {
            Dust d = Dust.NewDustPerfect(pos, DustID.Torch, new Vector2(Main.rand.NextFloat(-1f, 1f), -2.5f), 0, default, 1.6f);
            d.noGravity = true;
        }
    }

    // giro extra do desenho: espadas, lanças, martelo e mangual têm a ponta para cima e à direita no item; arcos apontam para a direita
    float DesvioDesenho() => Tipo switch
    {
        ArsenalFerreiro.Arco => 0f,
        ArsenalFerreiro.Magia => 0f,
        _ => MathHelper.PiOver4,
    };

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D? tn = ArsenalFerreiro.TexItem(A.Item);
        float pulso = 1f + 0.1f * (float)Math.Sin(Main.GameUpdateCount * 0.3f + NPC.whoAmI);
        float alfa = NPC.Opacity;
        // corrente do mangual
        if (Tipo == ArsenalFerreiro.Mangual && ponto != Vector2.Zero && Est != Nascendo)
        {
            Vector2 a = ponto, b = NPC.Center;
            float l = Vector2.Distance(a, b);
            Vector2 d = (b - a).SafeNormalize(Vector2.UnitX);
            for (float s = 0; s < l; s += 16f)
                ArteChefe.Linha(a + d * s, a + d * Math.Min(l, s + 10f), new Color(255, 170, 90) * alfa, 4f);
            Vfx.Glow(a, Vfx.Fogo, 26f, 0.5f);
        }
        Vfx.Glow(NPC.Center, Vfx.Fogo, 70f * pulso, 0.42f * alfa);
        Vfx.Glow(NPC.Center, A.Cor, 40f, 0.3f * alfa);
        if (!tn.HasValue) return false;
        Texture2D t = tn.Value;
        Vector2 o = t.Size() / 2f;
        float rot = ang + DesvioDesenho();
        float esc = Esc * NPC.scale;
        // rastro em brasa quando corre ou corta
        if (NPC.velocity.Length() > 5f || Est == Atacar)
            for (int i = rastroP.Length - 1; i > 0; i--)
            {
                if (rastroP[i] == Vector2.Zero) continue;
                float f = (1f - i / (float)rastroP.Length) * 0.45f * alfa;
                spriteBatch.Draw(t, rastroP[i] - screenPos, null, Vfx.Soma(Color.Lerp(Vfx.Fogo, A.Cor, 0.3f), f), rastroR[i] + DesvioDesenho(), o, esc, SpriteEffects.None, 0f);
            }
        // contorno de chamas tremulando em volta do desenho da arma
        for (int i = 0; i < 8; i++)
        {
            float a = MathHelper.TwoPi * i / 8f + Main.GameUpdateCount * 0.07f;
            float r = 3f + 1.5f * (float)Math.Sin(Main.GameUpdateCount * 0.5f + i * 1.7f);
            spriteBatch.Draw(t, NPC.Center + a.ToRotationVector2() * r - screenPos, null, Vfx.Soma(Vfx.Fogo, 0.5f * alfa), rot, o, esc, SpriteEffects.None, 0f);
        }
        Color cor = Color.Lerp(Color.Lerp(drawColor, Color.White, 0.7f), new Color(255, 205, 170), 0.3f) * alfa;
        spriteBatch.Draw(t, NPC.Center - screenPos, null, cor, rot, o, esc, SpriteEffects.None, 0f);
        return false;
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        int n = NPC.life <= 0 ? 24 : 4;
        for (int i = 0; i < n; i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Torch, hit.HitDirection * 2f, -2f, 0, default, 1.6f).noGravity = true;
        if (NPC.life <= 0)
        {
            Vfx.Estouro(NPC.Center, Vfx.Fogo, 80f, 20);
            for (int i = 0; i < 8; i++)
                Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Iron, Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-6f, -1f), 0, default, 1.4f);
        }
    }
}
