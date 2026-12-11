using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Classes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes;

// ------------------------------------------------------------------ debuffs dos chefes da V4
// Puxão da Fenda (Arauto): uma fenda está puxando você; anda mais devagar
public class PuxaoDaFenda : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Puxao = true;
}

// Sem Luz (Eclipse Vivo): escuridão total em volta
public class SemLuz : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex)
    {
        player.GetModPlayer<EfeitosV4Player>().SemLuz = true;
        player.blackout = true;
    }
}

// Petrificando (Colosso): pesado e lento, mas com a pele dura
public class Petrificando : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Pedra = true;
}

// Emperrado (Engrenagem Primeva): as armas ficam lentas
public class Emperrado : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Emperrado = true;
}

// Chaga Aberta (Chaga Bifronte): a vida escorre e a defesa cai
public class ChagaAberta : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Chaga = true;
}

// Refratado (Serpente de Vidro): todo dano recebido aumenta
public class Refratado : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Refratado = true;
}

// Âncora Fantasma (Almirante): afunda; menos voo e queda mais rápida
public class AncoraFantasma : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Ancora = true;
}

// Areia Movediça (Escaravelho): o funil de formiga-leão segura os pés; anda devagar e pula baixo
public class AreiaMovedica : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Areia = true;
}

// Mudez (Matriarca da Geada): o uivo mudo cala a magia; sem magia e sem invocação enquanto durar (15 s)
public class Mudez : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Mudo = true;
}

// Desarmado (Cavaleiro do Limiar): o gancho tirou a arma da mão; nenhuma arma funciona enquanto durar (2 s)
public class Desarmado : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Desarmado = true;
}

// Sangue Grudento (Chaga Bifronte): pisou na poça de sangue; anda devagar e o pulo sai baixo
public class SangueGrudento : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Grudento = true;
}

// Afogando (Almirante Afogado): o grito do afogado tira o fôlego mesmo fora da água; sem fôlego, a vida escorre
public class Afogando : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Afogando = true;
}

// Petrificado (Colosso Petrificado): parou em cima da pegada de pedra; fica preso no lugar, sem andar nem pular
public class Petrificado : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Petrificado = true;
}

// Esquecido (Primeiro Fio): o preço da luta; partes da tela do jogo somem até um núcleo quebrar
public class Esquecido : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV4Player>().Esquecido = true;
}

// itens calados pela Mudez e armas tiradas pelo Desarme: não começam a ser usados
public class MudezItemGlobal : GlobalItem
{
    public override bool CanUseItem(Item item, Player player)
    {
        var ef = player.GetModPlayer<EfeitosV4Player>();
        if (ef.Desarmado && item != null && !item.IsAir && item.damage > 0) return false;
        return !(ef.Mudo && EfeitosV4Player.Calada(item));
    }
}

public class EfeitosV4Player : ModPlayer
{
    public bool Puxao, SemLuz, Pedra, Emperrado, Chaga, Refratado, Ancora, Areia, Mudo, Desarmado, Grudento, Afogando, Petrificado, Esquecido;
    // Geada da Matriarca: tiques que ainda faltam de chão liso (a placa de gelo renova enquanto o jogador pisa nela)
    public int GeloT;
    // o Preço do Primeiro Fio: 1 some o minimapa, 2 também a vida e a mana, 3 também os acessórios de informação
    public int NivelEsquecido;

    public override void ResetEffects()
    {
        Puxao = SemLuz = Pedra = Emperrado = Chaga = Refratado = Ancora = Areia = Mudo = Desarmado = false;
        Grudento = Afogando = Petrificado = Esquecido = false;
    }

    // magia (inclui o Bruxo) e invocação (inclui o Necromante); chicotes ficam livres
    public static bool Calada(Item it)
    {
        if (it == null || it.IsAir || it.damage <= 0) return false;
        DamageClass c = it.DamageType;
        if (c == null) return false;
        if (c is BruxoDamageClass || c == DamageClass.Magic || c.CountsAsClass(DamageClass.Magic)) return true;
        bool invoca = c is NecromanteDamageClass || c == DamageClass.Summon || c.CountsAsClass(DamageClass.Summon);
        return invoca && !(it.shoot > 0 && it.shoot < ProjectileID.Sets.IsAWhip.Length && ProjectileID.Sets.IsAWhip[it.shoot]);
    }

    public override void UpdateBadLifeRegen()
    {
        // sem fôlego pelo grito do afogado: a vida escorre como se estivesse afogando
        if (Afogando && Player.breath <= 0)
        {
            if (Player.lifeRegen > 0) Player.lifeRegen = 0;
            Player.lifeRegenTime = 0;
            Player.lifeRegen -= 40;
        }
        if (!Chaga) return;
        if (Player.lifeRegen > 0) Player.lifeRegen = 0;
        Player.lifeRegenTime = 0;
        Player.lifeRegen -= 22;
    }

    public override void PostUpdateEquips()
    {
        if (Pedra) Player.statDefense += 8;
        if (Chaga) Player.statDefense -= 8;
        if (Ancora)
        {
            Player.wingTimeMax /= 2;
            if (Player.wingTime > Player.wingTimeMax) Player.wingTime = Player.wingTimeMax;
        }
    }

    public override void PostUpdateRunSpeeds()
    {
        float k = 1f;
        if (Pedra) k *= 0.6f;
        if (Puxao) k *= 0.85f;
        if (Ancora) k *= 0.85f;
        if (Areia) k *= 0.5f;
        if (Grudento) k *= 0.45f;
        if (Petrificado) k = 0f;
        if (k < 1f)
        {
            Player.maxRunSpeed *= k;
            Player.runAcceleration *= k;
        }
        // gelo liso: quase sem atrito e custa virar; patins de gelo seguram
        if (GeloT > 0)
        {
            GeloT--;
            if (!Player.iceSkate)
            {
                Player.runSlowdown *= 0.07f;
                Player.runAcceleration *= 0.55f;
            }
        }
    }

    public override void PreUpdateMovement()
    {
        if (Ancora && Player.velocity.Y > 0f) Player.velocity.Y += 0.25f;
        if (Pedra && Player.velocity.Y < -6f) Player.velocity.Y = -6f;
        // a areia segura os pés: o pulo sai baixo
        if (Areia && Player.velocity.Y < -4.5f) Player.velocity.Y = -4.5f;
        // o sangue gruda: o pé custa a sair do chão
        if (Grudento && Player.velocity.Y < -5f) Player.velocity.Y = -5f;
        // pedra: não sai do lugar (só cai)
        if (Petrificado)
        {
            Player.velocity.X = 0f;
            if (Player.velocity.Y < 0f) Player.velocity.Y = 0f;
        }
    }

    public override void PostUpdate()
    {
        // o fôlego acaba mesmo fora da água (o jogo devolve 3 por tique fora dela; aqui tira mais que isso)
        if (Afogando)
        {
            Player.breath = Math.Max(0, Player.breath - 5);
            Player.breathCD = 0;
        }
        if (!Esquecido) NivelEsquecido = 0;
        if (Player.whoAmI != Main.myPlayer) return;
        // sem o Primeiro Fio por perto, o Preço não tem quem cobrar
        if (Esquecido && !NPC.AnyNPCs(ModContent.NPCType<PrimeiroFio.PrimeiroFio>()))
            Player.ClearBuff(ModContent.BuffType<Esquecido>());
        // os fios do Lago dourado seguram quem cai em cima deles
        PrimeiroFio.PrimeiroFio.Pisar(Player);
    }

    public override float UseSpeedMultiplier(Item item) => Emperrado ? 0.75f : 1f;

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (Refratado) modifiers.FinalDamage *= 1.15f;
    }

    public override void PostUpdateBuffs()
    {
        // calado: o botão de usar não pega com magia ou invocação na mão (reforço do CanUseItem)
        if (Mudo && Player.whoAmI == Main.myPlayer && Calada(Player.HeldItem))
        {
            Player.controlUseItem = false;
            Player.channel = false;
        }
        if (Petrificado && Player.whoAmI == Main.myPlayer)
        {
            Player.controlLeft = Player.controlRight = Player.controlJump = false;
            Player.controlHook = false;
        }
        if (Main.dedServ) return;
        if (Mudo && Main.rand.NextBool(4))
        {
            // a boca selada de geada: flocos parados na frente do rosto
            Vector2 boca = Player.Top + new Vector2(Player.direction * 6f, 14f);
            Dust d = Dust.NewDustPerfect(boca + Main.rand.NextVector2Circular(6f, 4f), DustID.IceTorch, new Vector2(0f, -0.3f), 0, default, 0.9f);
            d.noGravity = true;
        }
        if (Pedra && Main.rand.NextBool(4))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.Stone, 0, 1f, 0, default, 1.1f);
        if (Chaga && Main.rand.NextBool(3))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, Main.rand.NextBool() ? DustID.Blood : DustID.Demonite, 0, 1f, 0, default, 1.1f);
        if (Refratado && Main.rand.NextBool(4))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.RainbowMk2, 0, -1f, 0, Main.DiscoColor, 1f).noGravity = true;
        if (Ancora && Main.rand.NextBool(4))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.GreenTorch, 0, 2f, 0, default, 1.1f).noGravity = true;
        if (Areia && Main.rand.NextBool(3))
            Dust.NewDustDirect(Player.BottomLeft - new Vector2(0f, 10f), Player.width, 10, DustID.Sand, 0, 1.5f, 0, default, 1.1f);
        if (Grudento && Main.rand.NextBool(3))
            Dust.NewDustDirect(Player.BottomLeft - new Vector2(0f, 12f), Player.width, 12, DustID.Blood, 0, 1f, 0, default, 1.3f);
        if (Afogando && Main.rand.NextBool(4))
            Dust.NewDustPerfect(Player.Top + new Vector2(Player.direction * 6f, 12f), DustID.BreatheBubble, new Vector2(0f, -1.5f), 0, default, 1f);
        if (Petrificado && Main.rand.NextBool(2))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.Stone, 0, 0.5f, 0, default, 1.2f);
        if (Emperrado && Main.rand.NextBool(5))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.Smoke, 0, -1f, 120, default, 1.2f).noGravity = true;
    }
}

// Escuridão do Eclipse Vivo: quem quiser escurecer o mundo pede a força a cada tick; sem pedido, a luz volta sozinha.
public class EscuridaoSystem : ModSystem
{
    public static float Forca;
    static float pedido;

    public static void Pedir(float alvo)
    {
        if (alvo > pedido) pedido = alvo;
    }

    public override void PostUpdateEverything()
    {
        Forca = MathHelper.Lerp(Forca, pedido, 0.035f);
        if (Forca < 0.01f && pedido <= 0f) Forca = 0f;
        pedido = 0f;
    }

    public override void OnWorldUnload()
    {
        Forca = pedido = 0f;
    }

    public override void ModifyLightingBrightness(ref float scale)
    {
        if (Forca > 0f) scale *= 1f - 0.4f * Forca;
    }

    public override void ModifySunLightColor(ref Color tileColor, ref Color backgroundColor)
    {
        if (Forca <= 0f) return;
        float k = 1f - 0.85f * Forca;
        tileColor = new Color((int)(tileColor.R * k), (int)(tileColor.G * k), (int)(tileColor.B * k));
        backgroundColor = new Color((int)(backgroundColor.R * k), (int)(backgroundColor.G * k), (int)(backgroundColor.B * k));
    }
}

// ------------------------------------------------------------------ fenda que puxa
// ai[0] = raio do puxão, ai[1] = duração, ai[2] = AjudaV3.Pacote(cor, npc seguido, tipo * 2): tipo 0 fenda rasgada,
// 1 buraco negro, 2 redemoinho. velocity.X = força do puxão (lida no primeiro tick).
public class ProjFenda : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    int T => (int)Projectile.localAI[0];
    float Raio => Math.Max(80f, Projectile.ai[0]);
    int Duracao => Math.Max(40, (int)Projectile.ai[1]);
    float Forca => Projectile.localAI[1];
    float Abre => Math.Min(1f, Math.Min(T / 22f, (Duracao - T) / 18f));
    // tipo 3: funil de areia movediça (Escaravelho), parado no chão
    // tipo 4: duna (Escaravelho): ai[0] = altura, velocity.X = passo por tique, velocity.Y = sentido (±1); corre pelo chão
    float AlturaDuna => Math.Max(16f, Projectile.ai[0]);
    float LarguraDuna => AlturaDuna * 1.9f + 30f;
    float Sentido => Projectile.rotation >= 0f ? 1f : -1f;
    // tipo 5: geada (Matriarca): placa de gelo liso no chão, ai[0] = meia largura; espalha do meio para as bordas
    float MeiaGeada => Raio * Math.Min(1f, T / 26f);
    float[] chaoGeada;
    int chaoGeadaT = -999;
    // tipo 6: Espada de Luz (Lanterneira): ai[0] = meia largura; aviso no chão, a espada desce do céu, crava e se desfaz
    const int EspadaCai = 44, EspadaCrava = 56;
    float MeiaEspada => Math.Max(40f, Projectile.ai[0]);
    float PontaEspada
    {
        get
        {
            float chao = Projectile.Center.Y;
            if (T >= EspadaCrava) return chao + 26f;
            if (T < EspadaCai) return chao - 1400f;
            float k = (T - EspadaCai) / (float)(EspadaCrava - EspadaCai);
            return MathHelper.Lerp(chao - 1400f, chao + 26f, k * k);
        }
    }

    // altura da duna (0 a 1) a uma distância u do meio, medida no sentido em que ela corre: a frente é mais íngreme
    static float Perfil(float u, float w)
    {
        float frente = w * 0.36f, tras = w * 0.64f;
        if (u > frente || u < -tras) return 0f;
        float s = u > 0f ? u / frente : -u / tras;
        float c = MathF.Cos(s * MathHelper.PiOver2);
        return c * c;
    }

    // a duna anda; se der de cara numa parede alta ou cair num buraco fundo, ela se desmancha
    bool MoverDuna()
    {
        float x = Projectile.Center.X + Sentido * Forca;
        int tx = (int)(x / 16f), ty = (int)((Projectile.Center.Y - 40f) / 16f);
        if (!WorldGen.InWorld(tx, ty, 10)) return false;
        Tile t = Main.tile[tx, ty];
        if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType]) { Desmanchar(); return false; }
        float y = UtilV2.Chao(new Vector2(x, Projectile.Center.Y - 40f), 16);
        if (y > Projectile.Center.Y + 200f) { Desmanchar(); return false; }
        Projectile.Center = new Vector2(x, MathHelper.Lerp(Projectile.Center.Y, y, 0.4f));
        return true;
    }

    void Desmanchar()
    {
        if (Main.dedServ) return;
        float h = AlturaDuna * Math.Max(0.3f, Abre);
        for (int i = 0; i < 40; i++)
            Dust.NewDustDirect(Projectile.Center - new Vector2(LarguraDuna * 0.4f, h), (int)(LarguraDuna * 0.8f), (int)h, DustID.Sand,
                Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-6f, -1f), 0, default, Main.rand.NextFloat(1.3f, 2.2f));
    }

    bool NaDuna(Rectangle alvo, float h)
    {
        float perto = MathHelper.Clamp(Projectile.Center.X, alvo.Left, alvo.Right);
        float hh = h * Perfil((perto - Projectile.Center.X) * Sentido, LarguraDuna);
        return hh > 4f && alvo.Bottom > Projectile.Center.Y - hh * 0.92f && alvo.Top < Projectile.Center.Y + 6f;
    }

    bool NoFunil(Player p) => Math.Abs(p.Center.X - Projectile.Center.X) < Raio
        && p.Bottom.Y > Projectile.Center.Y - 56f && p.Bottom.Y < Projectile.Center.Y + 40f;

    void Ler(out int cor, out int npc, out int tipo)
    {
        AjudaV3.Abrir(Projectile.ai[2], out cor, out npc, out int d);
        tipo = d / 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 40;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 1800;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        if (Projectile.localAI[2] == 0f)
        {
            Projectile.localAI[2] = 1f;
            Projectile.localAI[1] = Math.Max(0.05f, Projectile.velocity.X);
            Projectile.rotation = Projectile.velocity.Y;
            Ler(out _, out _, out int tipo0);
            if (!Main.dedServ && tipo0 < 3) SoundEngine.PlaySound(SoundID.Item8, Projectile.Center);
        }
        Projectile.velocity = Vector2.Zero;
        Projectile.localAI[0]++;
        Ler(out int cor, out int npc, out int tipo);
        if (npc >= 0 && npc < Main.maxNPCs && Main.npc[npc].active) Projectile.Center = Main.npc[npc].Center;
        if (T >= Duracao) { Projectile.Kill(); return; }
        if (tipo == 4 && !MoverDuna()) { Projectile.Kill(); return; }
        if (tipo == 5) { GeadaLocal(); return; }
        if (tipo == 6) { EspadaLocal(); return; }
        if (tipo >= 3) { AreiaLocal(tipo); return; }

        Color c = AjudaV3.Cor(cor);
        Lighting.AddLight(Projectile.Center, c.R / 500f, c.G / 500f, c.B / 500f);
        if (Main.dedServ) return;

        // o puxão vale só para o jogador desta máquina
        Player p = Main.LocalPlayer;
        if (p.active && !p.dead && T > 16)
        {
            Vector2 d = Projectile.Center - p.Center;
            float l = d.Length();
            if (l < Raio && l > 10f)
            {
                float f = Forca * (1f - l / Raio) * Abre;
                p.velocity += d / l * f;
                if (tipo != 2 && T % 20 == 0) p.AddBuff(ModContent.BuffType<PuxaoDaFenda>(), 40);
            }
        }
        if (T % 2 == 0)
        {
            Vector2 o = Main.rand.NextVector2CircularEdge(1f, 1f);
            float r = Raio * Main.rand.NextFloat(0.25f, 0.8f);
            Dust d = Dust.NewDustPerfect(Projectile.Center + o * r, tipo == 2 ? DustID.Water : DustID.TintableDustLighted,
                -o * r / 22f + o.RotatedBy(MathHelper.PiOver2) * 2.5f, 80, c, 1.2f);
            d.noGravity = true;
        }
    }

    // funil e duna: só areia (sem luz própria); o efeito vale para o jogador desta máquina
    void AreiaLocal(int tipo)
    {
        if (Main.dedServ) return;
        Player p = Main.LocalPlayer;
        if (tipo == 3)
        {
            if (p.active && !p.dead && T > 16 && NoFunil(p))
            {
                float dx = Projectile.Center.X - p.Center.X;
                p.velocity.X += Math.Sign(dx) * Forca * (1f - Math.Abs(dx) / Raio) * Abre;
                if (T % 10 == 0) p.AddBuff(ModContent.BuffType<AreiaMovedica>(), 40);
            }
            // grãos escorrendo da borda para o meio
            if (T % 2 == 0)
            {
                float lado = Main.rand.NextBool() ? 1f : -1f;
                Vector2 o = new(lado * Raio * Main.rand.NextFloat(0.6f, 1f) * Abre, -Main.rand.NextFloat(2f, 8f));
                Dust d = Dust.NewDustPerfect(Projectile.Center + o, DustID.Sand, new Vector2(-o.X / 26f, 0.6f), 0, default, 1.2f);
                d.noGravity = true;
            }
        }
        else
        {
            float h = AlturaDuna * Math.Max(0f, Abre);
            // quem está na duna é levado junto pela areia
            if (p.active && !p.dead && NaDuna(p.Hitbox, h))
                p.velocity.X = MathHelper.Lerp(p.velocity.X, Sentido * Forca * 0.9f, 0.25f);
            // a crista espirra areia para a frente e a onda deixa poeira para trás
            Vector2 crista = Projectile.Center + new Vector2(Sentido * LarguraDuna * 0.08f, -h);
            for (int i = 0; i < 2; i++)
                Dust.NewDustDirect(crista - new Vector2(10f, 4f), 20, 8, DustID.Sand, Sentido * Forca * Main.rand.NextFloat(0.3f, 0.8f),
                    Main.rand.NextFloat(-4f, -1f), 0, default, Main.rand.NextFloat(1.2f, 1.9f));
            if (T % 3 == 0)
                Dust.NewDustDirect(Projectile.Center - new Vector2(Sentido * LarguraDuna * 0.5f + 10f, 10f), 20, 10, DustID.Sand, -Sentido, -1.5f, 0, default, 1.4f);
        }
    }

    // geada: quem está de pé na placa escorrega (vale para o jogador desta máquina)
    void EspadaLocal()
    {
        Lighting.AddLight(Projectile.Center - new Vector2(0f, 120f), 1.1f, 0.95f, 0.55f);
        if (Main.dedServ) return;
        float meia = MeiaEspada;
        Vector2 chao = Projectile.Center;
        if (T == 2) SoundEngine.PlaySound(SoundID.Item29, chao);
        if (T == EspadaCai) SoundEngine.PlaySound(SoundID.Item9, chao - new Vector2(0f, 300f));
        if (T < EspadaCrava && T % 3 == 0)
        {
            // marca no chão: faíscas subindo das bordas de onde a lâmina vai cravar
            float x = chao.X + (Main.rand.NextBool() ? -1f : 1f) * meia * 0.62f;
            Dust d = Dust.NewDustPerfect(new Vector2(x, chao.Y - 4f), DustID.YellowTorch, new Vector2(0f, -Main.rand.NextFloat(1.5f, 4f)), 0, default, 1.3f);
            d.noGravity = true;
        }
        if (T == EspadaCrava)
        {
            SoundEngine.PlaySound(SoundID.Item14, chao);
            SoundEngine.PlaySound(SoundID.NPCHit4, chao);
            float dist = Vector2.Distance(Main.LocalPlayer.Center, chao);
            if (dist < 1600f) TremorTela.Somar(14f * (1f - dist / 1600f));
            Vfx.Estouro(chao, new Color(255, 230, 140), meia * 1.6f, 18);
            Vfx.Choque(chao, new Color(255, 230, 140), meia * 5f, 24);
            if (dist < 1200f) Vfx.Clarao(new Color(255, 240, 190), 0.25f);
            for (int i = 0; i < 30; i++)
                Dust.NewDustPerfect(chao + new Vector2(Main.rand.NextFloat(-meia, meia), -6f), i % 3 == 0 ? DustID.Smoke : DustID.GoldFlame,
                    new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-7f, -1f)), 60, default, 1.6f).noGravity = i % 3 != 0;
        }
    }

    void DesenharEspada(Color c)
    {
        float meia = MeiaEspada;
        Vector2 chao = Projectile.Center;
        float x = chao.X;
        if (T < EspadaCrava)
        {
            // aviso: duas linhas finas até o céu e a marca achatada no chão
            float k = Math.Min(1f, T / 16f);
            float pisca = 0.55f + 0.45f * MathF.Sin(T * 0.55f);
            for (int s = -1; s <= 1; s += 2)
                ArteChefe.Linha(new Vector2(x + s * meia * 0.62f, chao.Y - 900f), new Vector2(x + s * meia * 0.62f, chao.Y), Vfx.Soma(c, 0.4f * k * pisca), 2f);
            Vfx.Tex(Vfx.BrilhoT, chao, c, meia * 2.8f, 34f, 0f, 0.7f * k * pisca);
        }
        if (T < EspadaCai - 8) return;
        float a = Math.Min(1f, (T - (EspadaCai - 8)) / 8f);
        if (T > EspadaCrava + 10) a *= Math.Max(0f, 1f - (T - EspadaCrava - 10) / (float)Math.Max(1, Duracao - EspadaCrava - 10));
        if (a <= 0.01f) return;
        float ponta = PontaEspada, comp = 620f, larg = meia * 1.1f;
        Color claro = Color.Lerp(c, Color.White, 0.6f);
        Vector2 baseL = new(x, ponta - comp);
        Vfx.Glow(new Vector2(x, ponta - comp * 0.5f), c, comp * 0.5f, 0.22f * a);
        // ponta afinando em cinco degraus
        for (int i = 0; i < 5; i++)
        {
            float y0 = ponta - 90f * i / 5f, y1 = ponta - 90f * (i + 1) / 5f;
            float w = larg * (0.2f + 0.8f * (i + 1) / 5f);
            ArteChefe.Linha(new Vector2(x, y0), new Vector2(x, y1), Vfx.Soma(c, 0.5f * a), w);
            ArteChefe.Linha(new Vector2(x, y0), new Vector2(x, y1), Vfx.Soma(claro, 0.85f * a), w * 0.45f);
        }
        ArteChefe.Linha(new Vector2(x, ponta - 90f), baseL, Vfx.Soma(c, 0.5f * a), larg);
        ArteChefe.Linha(new Vector2(x, ponta - 90f), baseL, Vfx.Soma(claro, 0.85f * a), larg * 0.45f);
        ArteChefe.Linha(new Vector2(x, ponta - 30f), baseL, Vfx.Soma(Color.White, a), larg * 0.12f);
        // guarda, cabo e pomo
        ArteChefe.Linha(baseL + new Vector2(-larg * 1.6f, 0f), baseL + new Vector2(larg * 1.6f, 0f), Vfx.Soma(c, 0.95f * a), 22f);
        ArteChefe.Linha(baseL + new Vector2(-larg * 1.6f, 0f), baseL + new Vector2(larg * 1.6f, 0f), Vfx.Soma(Color.White, 0.6f * a), 7f);
        ArteChefe.Linha(baseL, baseL - new Vector2(0f, 130f), Vfx.Soma(new Color(255, 220, 160), 0.75f * a), larg * 0.32f);
        Vfx.Glow(baseL - new Vector2(0f, 142f), c, 30f, a);
        Vfx.Glow(baseL - new Vector2(0f, 142f), Color.White, 12f, a);
        if (T < EspadaCrava)
            for (int i = 1; i <= 4; i++)   // rastro da descida
                ArteChefe.Linha(new Vector2(x, ponta - comp - 140f - i * 60f), new Vector2(x, ponta - comp - 140f - (i - 1) * 60f),
                    Vfx.Soma(c, 0.3f * a / i), larg * 0.5f);
    }

    void GeadaLocal()
    {
        if (Main.dedServ) return;
        float meia = MeiaGeada;
        Player p = Main.LocalPlayer;
        if (p.active && !p.dead && p.velocity.Y == 0f && T < Duracao - 8 && Math.Abs(p.Center.X - Projectile.Center.X) < meia
            && Math.Abs(p.Bottom.Y - Projectile.Center.Y) < 340f)
        {
            EfeitosV4Player e = p.GetModPlayer<EfeitosV4Player>();
            e.GeloT = 3;
            // patinando: lascas finas saindo dos pés
            if (Math.Abs(p.velocity.X) > 2f && Main.rand.NextBool(2))
                Dust.NewDustPerfect(p.Bottom + new Vector2(Main.rand.NextFloat(-6f, 6f), -2f), DustID.IceTorch,
                    new Vector2(-p.velocity.X * 0.3f, Main.rand.NextFloat(-1.5f, -0.3f)), 0, default, 1f).noGravity = true;
        }
        // a borda que avança vai levantando cristais
        if (T < 30)
            for (int l = -1; l <= 1; l += 2)
            {
                float x = Projectile.Center.X + l * meia;
                float y = UtilV2.Chao(new Vector2(x, Projectile.Center.Y - 160f), 24);
                Dust.NewDustPerfect(new Vector2(x, y - 2f), DustID.IceTorch, new Vector2(l * Main.rand.NextFloat(0.5f, 2f), Main.rand.NextFloat(-3f, -1f)), 0, default, 1.4f).noGravity = true;
            }
        if (T % 4 == 0)
        {
            float x = Projectile.Center.X + Main.rand.NextFloat(-meia, meia);
            float y = UtilV2.Chao(new Vector2(x, Projectile.Center.Y - 160f), 24);
            if (y < Projectile.Center.Y + 300f)
                Dust.NewDustPerfect(new Vector2(x, y - 3f), DustID.Frost, new Vector2(0f, -0.4f), 0, default, 0.9f).noGravity = true;
        }
    }

    // o topo do chão em cada coluna de 16 px da placa (refeito de vez em quando: o terreno quase não muda)
    void LerChaoGeada()
    {
        int n = (int)(Raio * 2f / 16f) + 2;
        if (chaoGeada == null || chaoGeada.Length != n) { chaoGeada = new float[n]; chaoGeadaT = -999; }
        if (T - chaoGeadaT < 30) return;
        chaoGeadaT = T;
        float x0 = Projectile.Center.X - Raio;
        float de = Projectile.Center.Y - 160f;
        for (int i = 0; i < n; i++)
        {
            float y = UtilV2.Chao(new Vector2(x0 + i * 16f + 8f, de), 30);
            // começou dentro de um morro ou não achou chão perto: essa coluna fica sem gelo
            chaoGeada[i] = y <= de + 1f || y > Projectile.Center.Y + 300f ? -1f : y;
        }
    }

    void DesenharGeada(float a)
    {
        LerChaoGeada();
        float meia = MeiaGeada;
        float x0 = Projectile.Center.X - Raio;
        Texture2D px = ArteChefe.Pixel;
        Rectangle um = new(0, 0, 1, 1);
        float brilho = (Main.GlobalTimeWrappedHourly * 520f) % (Raio * 2f + 400f) - 200f;   // reflexo que corre pela placa
        for (int i = 0; i < chaoGeada.Length; i++)
        {
            float y = chaoGeada[i];
            if (y < 0f) continue;
            float x = x0 + i * 16f;
            float dc = Math.Abs(x + 8f - Projectile.Center.X);
            if (dc > meia) continue;
            float borda = MathHelper.Clamp((meia - dc) / 40f, 0f, 1f);
            float k = a * borda;
            Color luz = Lighting.GetColor((int)((x + 8f) / 16f), (int)((y - 8f) / 16f));
            Color corpo = Color.Lerp(new Color(120, 190, 240), new Color(luz.R * 170 / 255, luz.G * 225 / 255, luz.B * 255 / 255), 0.45f);
            Vector2 tela = new Vector2(x, y) - Main.screenPosition;
            // camada de gelo grudada no chão, um pouco acima do bloco, e a linha clara do topo
            Main.spriteBatch.Draw(px, tela + new Vector2(0f, -5f), um, corpo * (0.7f * k), 0f, Vector2.Zero, new Vector2(16f, 7f), SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(px, tela + new Vector2(0f, -6f), um, new Color(235, 250, 255) * (0.85f * k), 0f, Vector2.Zero, new Vector2(16f, 2f), SpriteEffects.None, 0f);
            // cristais de geada espetados, fixos por coluna
            int h = (i * 7919 + Projectile.whoAmI * 31) % 9;
            if (h < 4)
                Main.spriteBatch.Draw(px, tela + new Vector2(3f + h * 2.5f, -7f - (4 + h * 2)), um, new Color(220, 245, 255) * (0.8f * k), 0f, Vector2.Zero,
                    new Vector2(2f, 4 + h * 2), SpriteEffects.None, 0f);
            // reflexo correndo: aditivo, só onde passa
            float dbr = Math.Abs(x - x0 - brilho);
            if (dbr < 60f)
                Main.spriteBatch.Draw(px, tela + new Vector2(0f, -6f), um, Vfx.Soma(new Color(200, 240, 255), (1f - dbr / 60f) * 0.6f * k), 0f, Vector2.Zero,
                    new Vector2(16f, 4f), SpriteEffects.None, 0f);
        }
    }

    float Nucleo(int tipo) => tipo == 0 ? 26f : Raio * 0.09f;

    public override bool? CanDamage() => T > 20 && T < Duracao - 10 ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        Ler(out _, out _, out int tipo);
        // funil: as mandíbulas mordem no meio
        if (tipo == 3)
            return Math.Abs(targetHitbox.Center.X - Projectile.Center.X) < 30f && targetHitbox.Bottom > Projectile.Center.Y - 40f && targetHitbox.Top < Projectile.Center.Y + 10f;
        if (tipo == 4) return NaDuna(targetHitbox, AlturaDuna * Math.Max(0f, Abre));
        if (tipo == 5) return false;   // a geada não machuca: só faz escorregar
        if (tipo == 6)
        {
            // a lâmina fere enquanto desce no fim e quando crava; depois é só luz
            if (T < EspadaCrava - 6 || T > EspadaCrava + 10) return false;
            float meia = MeiaEspada * 0.62f, ponta = Math.Min(PontaEspada, Projectile.Center.Y);
            var lamina = new Rectangle((int)(Projectile.Center.X - meia), (int)(ponta - 640f), (int)(meia * 2f), 640);
            return lamina.Intersects(targetHitbox);
        }
        Vector2 c = new(targetHitbox.Center.X, targetHitbox.Center.Y);
        return Vector2.Distance(c, Projectile.Center) < Nucleo(tipo) + 10f;
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        Ler(out int cor, out _, out int tipo);
        Color c = AjudaV3.Cor(cor);
        float a = Math.Max(0f, Abre);
        Vector2 centro = Projectile.Center;
        if (tipo == 0)
        {
            // rasgo no céu: duas bordas brilhantes em zigue-zague e o miolo preto
            Vector2 eixo = (Projectile.rotation + MathHelper.PiOver2).ToRotationVector2();
            float meio = 70f * a;
            Vector2 p0 = centro - eixo * meio, p1 = centro + eixo * meio;
            int semente = Projectile.whoAmI * 31 + T / 4;
            AjudaV3.Raio(p0, p1, c * 0.5f, 16f * a, semente, 8);
            AjudaV3.Raio(p0, p1, Color.Black, 9f * a, semente, 8);
            AjudaV3.Raio(p0, p1, Color.White * 0.9f, 2.5f, semente + 7, 8);
            UtilV2.Brilho(centro, 60f * a, c);
        }
        else if (tipo == 3) DesenharFunil(centro, a);
        else if (tipo == 4) DesenharDuna(centro, a);
        else if (tipo == 5) DesenharGeada(a);
        else if (tipo == 6) DesenharEspada(c);
        else
        {
            Texture2D t = ArteChefe.P(tipo == 2 ? 338 : 342);
            float nucleo = Nucleo(tipo) * a;
            float s = nucleo * 2.6f / t.Width;
            UtilV2.Brilho(centro, nucleo * 2.4f, c);
            for (int k = 0; k < 3; k++)
            {
                float g = Main.GlobalTimeWrappedHourly * (2f + k) * (k % 2 == 0 ? 1f : -1f);
                for (int i = 0; i < 6; i++)
                {
                    float ang = g + MathHelper.TwoPi * i / 6f;
                    float r0 = nucleo * (1.3f + k * 0.9f);
                    Vector2 p0 = centro + ang.ToRotationVector2() * r0;
                    Vector2 p1 = centro + (ang + 0.5f).ToRotationVector2() * (r0 * 0.82f);
                    ArteChefe.Linha(p0, p1, c * (0.55f - k * 0.14f) * a, 3f);
                }
            }
            Main.spriteBatch.Draw(t, centro - Main.screenPosition, null, Color.White * a, -Main.GlobalTimeWrappedHourly * 3f, t.Size() / 2f, s, SpriteEffects.None, 0f);
        }
        return false;
    }

    static void Ponto(Vector2 p, Color c, float tam) =>
        Main.spriteBatch.Draw(ArteChefe.Pixel, p - Main.screenPosition, new Rectangle(0, 0, 1, 1), c, 0f, new Vector2(0.5f), tam, SpriteEffects.None, 0f);

    // funil de formiga-leão: anéis de areia achatados, cada um mais fundo e mais escuro, girando e escorrendo para o meio,
    // e as duas mandíbulas abrindo e fechando no fundo
    void DesenharFunil(Vector2 c, float a)
    {
        float r = Raio * a;
        float tempo = Main.GlobalTimeWrappedHourly;
        Texture2D br = Vfx.BrilhoT;
        // sombra do buraco (mistura normal: escurece o chão de verdade)
        Main.spriteBatch.Draw(br, c + new Vector2(0f, 6f) - Main.screenPosition, null, new Color(46, 30, 14) * (0.85f * a), 0f, br.Size() / 2f,
            new Vector2(r * 2.3f / br.Width, r * 0.75f / br.Height), SpriteEffects.None, 0f);
        for (int k = 0; k < 6; k++)
        {
            float f = 1f - k / 6f;
            float rx = r * f, ry = rx * 0.26f, fundo = k * 4f * a;
            Color cor = Color.Lerp(new Color(240, 212, 150), new Color(112, 76, 36), k / 5f) * a;
            int seg = 30;
            float gir = tempo * (0.9f + k * 0.4f);
            for (int i = 0; i < seg; i++)
            {
                float a0 = gir + MathHelper.TwoPi * i / seg, a1 = gir + MathHelper.TwoPi * (i + 0.65f) / seg;
                Vector2 p0 = c + new Vector2(MathF.Cos(a0) * rx, MathF.Sin(a0) * ry + fundo);
                Vector2 p1 = c + new Vector2(MathF.Cos(a1) * rx, MathF.Sin(a1) * ry + fundo);
                ArteChefe.Linha(p0, p1, cor, 3.2f - k * 0.35f);
            }
        }
        // grãos que descem em espiral até o meio
        for (int i = 0; i < 26; i++)
        {
            float fase = (tempo * 0.55f + i * 0.137f) % 1f;
            float ang = i * 2.39f + fase * 5f;
            float rr = r * (1f - fase);
            Vector2 p = c + new Vector2(MathF.Cos(ang) * rr, MathF.Sin(ang) * rr * 0.26f + fase * 22f * a);
            Ponto(p, new Color(252, 230, 172) * (a * (1f - fase * 0.5f)), 3f);
        }
        // mandíbulas
        float abre = 0.5f + 0.5f * MathF.Sin(tempo * 7f);
        Vector2 fundoC = c + new Vector2(0f, 22f * a);
        Color quitina = new Color(66, 40, 22) * a, brilho = new Color(150, 104, 60) * a;
        for (int s = -1; s <= 1; s += 2)
        {
            Vector2 b0 = fundoC + new Vector2(s * 12f, 0f);
            Vector2 m = fundoC + new Vector2(s * (16f + 4f * abre), -14f * a);
            Vector2 p = fundoC + new Vector2(s * (3f + 9f * abre), -27f * a);
            ArteChefe.Linha(b0, m, quitina, 6f);
            ArteChefe.Linha(m, p, quitina, 4.5f);
            ArteChefe.Linha(m + new Vector2(0f, -1f), p + new Vector2(0f, -1f), brilho, 1.5f);
        }
    }

    // duna: um monte de areia com a frente íngreme que corre pelo chão; crista clara, base escura e areia espirrando
    void DesenharDuna(Vector2 c, float a)
    {
        float h = AlturaDuna * a, w = LarguraDuna, dir = Sentido;
        float tempo = Main.GlobalTimeWrappedHourly;
        Texture2D px = ArteChefe.Pixel;
        Rectangle um = new(0, 0, 1, 1);
        Color baixo = new Color(146, 104, 56) * a, meio = new Color(204, 166, 102) * a, alto = new Color(244, 218, 158) * a, sombra = new Color(120, 82, 44) * a;
        for (float u = -w * 0.64f; u <= w * 0.36f; u += 2f)
        {
            float hh = h * Perfil(u, w);
            if (hh < 1f) continue;
            hh += MathF.Sin(u * 0.18f - tempo * 12f) * Math.Min(2.5f, hh * 0.08f);
            float x = c.X + u * dir;
            Vector2 topo = new(x, c.Y - hh);
            // a face da frente fica na sombra; a de trás pega a luz de cima
            Color corpo = u > w * 0.05f ? sombra : meio;
            Main.spriteBatch.Draw(px, topo - Main.screenPosition, um, corpo, 0f, Vector2.Zero, new Vector2(2f, hh + 4f), SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(px, new Vector2(x, c.Y - hh * 0.35f) - Main.screenPosition, um, baixo, 0f, Vector2.Zero, new Vector2(2f, hh * 0.35f + 4f), SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(px, topo - Main.screenPosition, um, alto, 0f, Vector2.Zero, new Vector2(2f, Math.Min(5f, hh)), SpriteEffects.None, 0f);
        }
        // nuvens de areia na crista e na frente
        for (int i = 0; i < 4; i++)
        {
            Texture2D nv = ArteChefe.P(80 + (i + Projectile.whoAmI) % 8);
            float u = w * (0.05f - i * 0.12f);
            Vector2 p = c + new Vector2(u * dir, -h * Perfil(u, w) - 6f);
            float esc = h * (0.9f - i * 0.12f) / Math.Max(1, nv.Width);
            Main.spriteBatch.Draw(nv, p - Main.screenPosition, null, Color.White * (0.55f * a), tempo * (i % 2 == 0 ? 1.5f : -1.2f), nv.Size() / 2f, esc, SpriteEffects.None, 0f);
        }
        // grãos voando por cima da crista
        for (int i = 0; i < 14; i++)
        {
            float fase = (tempo * 1.6f + i * 0.173f) % 1f;
            float u0 = w * 0.05f;
            Vector2 p = c + new Vector2((u0 + fase * w * 0.5f) * dir, -h - 4f - MathF.Sin(fase * MathHelper.Pi) * h * 0.45f);
            Ponto(p, new Color(250, 228, 170) * (a * (1f - fase)), 2.5f);
        }
    }
}

// ------------------------------------------------------------------ base dos chefes da V4: atalhos para os efeitos comuns
public abstract class ChefeV4 : ChefeBase
{
    protected float R => Escala.Ritmo;
    protected int Face => NPC.spriteDirection == -1 ? 1 : -1;

    protected void Laser(Vector2 de, float ang, float giro, int aviso, int cor, int duracao = 50, int seguir = -1, float comp = 1800f, int dano = 36)
    {
        if (!Servidor) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), de, new Vector2(giro, aviso), ModContent.ProjectileType<ProjLaser>(),
            Escala.Proj(dano), 0f, Main.myPlayer, comp, ang, AjudaV3.Pacote(cor, seguir, duracao));
    }

    protected void RaioCeu(float x, float yRef, int aviso, int cor, int bits = 0, int dano = 36)
    {
        if (!Servidor) return;
        float y = UtilV2.Chao(new Vector2(x, yRef - 40f), 80);
        Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(x, y), Vector2.Zero, ModContent.ProjectileType<ProjRaioCeu>(),
            Escala.Proj(dano), 0f, Main.myPlayer, aviso, cor, bits);
    }

    protected void Coluna(float x, float yRef, float altura, int aviso, int cor, int dano = 34)
    {
        if (!Servidor) return;
        float y = UtilV2.Chao(new Vector2(x, yRef - 60f), 60);
        Projectile.NewProjectile(NPC.GetSource_FromAI(), new Vector2(x, y), Vector2.Zero, ModContent.ProjectileType<ProjColuna>(),
            Escala.Proj(dano), 0f, Main.myPlayer, altura, aviso, cor);
    }

    protected void Corte(Vector2 c, float raio, float ang, int cor, int lado = 1, int seguir = -1, int dano = 38)
    {
        if (!Servidor) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), c, new Vector2(lado, 0f), ModContent.ProjectileType<ProjCorte>(),
            Escala.Proj(dano), 0f, Main.myPlayer, raio, ang, AjudaV3.Pacote(cor, seguir));
    }

    protected void Onda(Vector2 c, float vel, int batida, int cor, int dano = 30)
    {
        if (!Servidor) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), c, Vector2.Zero, ModContent.ProjectileType<ProjOnda>(),
            Escala.Proj(dano), 0f, Main.myPlayer, vel, batida, cor);
    }

    // tipo: 0 fenda rasgada, 1 buraco negro, 2 redemoinho
    protected void Fenda(Vector2 c, float raio, int duracao, float forca, int cor, int tipo = 0, int seguir = -1, int dano = 40)
    {
        if (!Servidor) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), c, new Vector2(forca, Main.rand.NextFloat(-0.5f, 0.5f)), ModContent.ProjectileType<ProjFenda>(),
            Escala.Proj(dano), 0f, Main.myPlayer, raio, duracao, AjudaV3.Pacote(cor, seguir, tipo * 2));
    }

    // arremesso em arco até um ponto (gravidade do ProjChefe: 0.22 por tick)
    protected static Vector2 Arco(Vector2 de, Vector2 para, float tempo)
    {
        Vector2 d = para - de;
        return new Vector2(d.X / tempo, d.Y / tempo - 0.5f * 0.22f * tempo);
    }

    protected void Poeira(int tipo, int n, float vel, float escala = 1.5f)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < n; i++)
        {
            Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, tipo, 0f, 0f, 0, default, escala);
            d.velocity = Main.rand.NextVector2Circular(vel, vel);
            d.noGravity = true;
        }
    }

    protected void Debuff(int tipo, int ticks, float raio)
    {
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player p = Main.player[i];
            if (p.active && !p.dead && p.Distance(NPC.Center) < raio) p.AddBuff(tipo, ticks);
        }
    }

    protected void Pairando(Player alvo, float altura, float vel, float largura = 300f, float ritmo = 0.022f)
    {
        Vector2 quer = alvo.Center + new Vector2((float)Math.Sin(Main.GameUpdateCount * ritmo) * largura, -altura);
        Voar(quer, vel * R, 0.07f);
        Olhar(alvo.Center);
    }

    protected void LimparTipo(params int[] tipos)
    {
        if (!Servidor) return;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (!n.active || Array.IndexOf(tipos, n.type) < 0) continue;
            n.active = false;
            if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: i);
        }
    }
}

// o Preço: as partes da tela que o jogador esqueceu somem da interface
public class EsquecidoSistema : ModSystem
{
    public override void ModifyInterfaceLayers(System.Collections.Generic.List<Terraria.UI.GameInterfaceLayer> layers)
    {
        if (Main.gameMenu) return;
        var ef = Main.LocalPlayer.GetModPlayer<EfeitosV4Player>();
        if (!ef.Esquecido) return;
        int n = Math.Max(1, ef.NivelEsquecido);
        foreach (var l in layers)
        {
            string nome = l.Name;
            if (nome.Contains("Map / Minimap") || (n >= 2 && nome.Contains("Resource Bars")) || (n >= 3 && nome.Contains("Info Accessories Bar")))
                l.Active = false;
        }
    }
}
