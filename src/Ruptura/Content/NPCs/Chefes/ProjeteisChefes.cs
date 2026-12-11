using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes;

public static class ArteChefe
{
    public const string Vazio = "Ruptura/Backgrounds/BlankPixel";
    public static readonly Color[] Paleta =
    {
        Color.White, new(230, 200, 130), new(140, 240, 255), new(255, 150, 220), new(255, 170, 80), new(255, 215, 90), new(190, 130, 255), new(120, 255, 200),
        new(240, 60, 76), new(215, 84, 200),   // 8 rubro e 9 o misto de rubro com roxo (Chaga Bifronte)
    };
    public static Texture2D P(int i) =>
        ModContent.Request<Texture2D>($"Ruptura/Content/Gerados/Projeteis/P{Math.Clamp(i, 0, SpritesExtras.Ultimo):00}", AssetRequestMode.ImmediateLoad).Value;
    public static Texture2D Pixel => TextureAssets.MagicPixel.Value;

    // Os sprites apontam para a direita. Notas, velas, chamas e sinos ficam em pé; meteoros vêm na diagonal.
    // V2 (96-159): lanterna e fantasmas e velas em pé (96-105), sino (112); espadas, chaves e agulhas na diagonal (128-151).
    // V3 (160-223): raios verticais (178, 180, 182) e gotas de metal (185-191) em pé; meteoros de fuligem (160-167) meio na diagonal.
    // V4/V5: cogumelos (228-231, 236-239), runas (261-263, 269-271) e o cristal 281 em pé; penas e agulhas na diagonal.
    // molho de chaves do Carcereiro (e do Cavaleiro): sempre com o dente da chave apontado para o jogador
    public static bool EhChave(int s) => s >= 136 && s <= 143;
    // na arte o dente fica embaixo à esquerda (a P142 está ao contrário)
    public static float GiroDaChave(int s) => s == 142 ? MathHelper.PiOver4 : -3f * MathHelper.PiOver4;
    public static bool EmPe(int s) => SpritesExtras.EmPe(s) || (s >= 24 && s <= 31) || (s >= 64 && s <= 67) || (s >= 72 && s <= 79)
        || (s >= 96 && s <= 105) || s == 112 || s == 178 || s == 180 || s == 182 || (s >= 185 && s <= 191)
        || (s >= 228 && s <= 231) || (s >= 236 && s <= 239) || (s >= 261 && s <= 263) || (s >= 269 && s <= 271) || s == 281;
    public static float Giro(int s) => s > 351 ? SpritesExtras.Giro(s) : s >= 88 && s <= 95 ? -MathHelper.PiOver4 : s >= 128 && s <= 151 ? MathHelper.PiOver4
        : s >= 160 && s <= 167 ? -0.4f
        // agulhas: a ponta fica embaixo à esquerda no desenho (ou à esquerda nas deitadas), então giram meia volta a mais para voar de ponta
        : s == 310 || s == 311 || s == 318 ? MathHelper.Pi
        : (s >= 304 && s <= 319) || s == 344 || s == 345 ? MathHelper.PiOver4 + MathHelper.Pi
        : s == 241 || s == 244 || s == 245 || s == 249 || s == 250 ? MathHelper.PiOver4 : 0f;

    public static Color Mult(Color a, Color b) =>
        new Color(a.R * b.R / 255, a.G * b.G / 255, a.B * b.B / 255, a.A * b.A / 255);

    public static void Linha(Vector2 a, Vector2 b, Color cor, float largura)
    {
        Vector2 d = b - a;
        Main.spriteBatch.Draw(Pixel, a - Main.screenPosition, new Rectangle(0, 0, 1, 1), cor, d.ToRotation(), new Vector2(0f, 0.5f),
            new Vector2(d.Length(), largura), SpriteEffects.None, 0f);
    }
}

// Projétil hostil genérico dos chefes. ai[0] = sprite (P00-P95), ai[1] = comportamento (bits abaixo), ai[2] = escala.
public class ProjChefe : ModProjectile
{
    public const int Gravidade = 1, Teleguiado = 2, Acelera = 4, Onda = 8, Atravessa = 16, Brilho = 32, Gira = 64,
        Para = 128, Congela = 256, Quica = 512, Fumaca = 1024, Curto = 2048, Confunde = 1 << 16, Queima = 1 << 17, Gela = 1 << 18,
        Fuligem = 1 << 19, Metal = 1 << 20, Praga = 1 << 21, Ancora = 1 << 22, Bolha = 1 << 23,
        // o ai[1] é float: acima de 2^24 só números pares são exatos, então o Desarma não pode ir junto com a Gravidade (1)
        Desarma = 1 << 24;
    // sprites de som (arcos e anéis): deixam ondinhas no rastro e pulsam
    public static bool EhSom(int s) => (s >= 73 && s <= 79) || (s >= 113 && s <= 119) || s == 355;
    public static int Cor(int i) => i << 12;

    // cor do efeito (halo, rastro, estouro) conforme o que o projétil causa
    public static Color CorEfeito(int flags)
    {
        if ((flags & Fuligem) != 0) return Vfx.Fuligem;
        if ((flags & Queima) != 0) return Vfx.Fogo;
        if ((flags & Gela) != 0) return Vfx.Gelo;
        if ((flags & Metal) != 0) return Vfx.Brasa;
        if ((flags & Praga) != 0) return new Color(150, 255, 120);
        Color c = ArteChefe.Paleta[Math.Clamp((flags >> 12) & 15, 0, ArteChefe.Paleta.Length - 1)];
        return c == Color.White ? new Color(255, 235, 200) : c;
    }
    bool Luminoso => Tem(Brilho) || Tem(Queima) || Tem(Gela) || Tem(Fuligem) || Tem(Metal);

    public override string Texture => ArteChefe.Vazio;

    // ai[0] = SpriteJato: sopro de lança-chamas. Não tem sprite: é uma nuvem de fogo que sai rápida, abre, perde força e some.
    // Para em parede e chão como qualquer projétil; a área que queima cresce junto com a nuvem.
    public const int SpriteJato = 999;
    bool Jato => Sprite == SpriteJato;
    float RaioJato => (9f + Projectile.localAI[1] * 0.75f) * Escala;

    // ai[0] = SpriteEspinho: espinheiro que cresce segmento a segmento, como o Vilethorn. Cada pedaço fica onde brotou
    // (a velocidade só guarda a direção e o passo), faz nascer o seguinte na própria ponta e some depois de um tempo.
    // ai[2] = segmentos que faltam + 100 x atraso (em passos de 5 ticks; no atraso o chão só borbulha, de aviso).
    public const int SpriteEspinho = 998;
    public const float PassoEspinho = 38f;
    bool Espinho => Sprite == SpriteEspinho;
    int EspSegs => (int)Projectile.ai[2] % 100;
    int EspEspera => (int)Projectile.ai[2] / 100 * 5;

    // ai[0] = SpriteFeixe: dardo curto de luz, como o do Rifle Laser: um traço fino e brilhante na cor da paleta, sem sprite
    public const int SpriteFeixe = 997;
    bool Feixe => Sprite == SpriteFeixe;

    // ai[0] = SpriteDestroco: destroço de naufrágio desenhado no código. Com Quica é um osso (quica no chão); sem, uma tábua;
    // com escala 2 ou mais é um pedaço de casco que se parte em três tábuas quando bate. Gira enquanto voa; use com Gravidade.
    public const int SpriteDestroco = 996;
    bool Destroco => Sprite == SpriteDestroco;
    bool Casco => Destroco && Escala >= 2f;

    // ai[0] acima de 1000: tiro de uma arma do arsenal do Ferreiro Cego (sprite + 1000 x (arma + 1)): aplica o debuff dela e,
    // com o sprite ArsenalFerreiro.SpriteArma, é desenhado como o tiro do jogo base daquela arma
    int Sprite => (int)Projectile.ai[0] % 1000;
    int ArmaSlot => (int)Projectile.ai[0] / 1000;
    int Flags => (int)Projectile.ai[1];
    bool Tem(int f) => (Flags & f) != 0;
    float Escala => Projectile.ai[2] <= 0f ? 1f : Projectile.ai[2];
    Color CorBase => ArteChefe.Paleta[Math.Clamp((Flags >> 12) & 15, 0, ArteChefe.Paleta.Length - 1)];

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 6;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 18;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 420;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = true;
    }

    public override void AI()
    {
        if (Projectile.localAI[0] == 0f)
        {
            Projectile.localAI[0] = 1f;
            Projectile.tileCollide = !Tem(Atravessa) && !Espinho;
            int lado = Jato ? 14 : Espinho ? 28 : Feixe ? (int)(12 * Escala) : Destroco ? (int)(16 * Escala) : (int)(18 * Escala);
            Vector2 centro = Projectile.Center;
            Projectile.width = Projectile.height = lado;
            Projectile.Center = centro;
            if (Tem(Fumaca))
                Projectile.timeLeft = 260;
            if (Tem(Curto))
                Projectile.timeLeft = 150;   // brasa largada no chão: dura pouco
            if (Jato)
                Projectile.timeLeft = 44;
            if (Destroco)
                Projectile.timeLeft = 260;
        }
        Projectile.localAI[1]++;

        if (Espinho)
        {
            Projectile.position -= Projectile.velocity;      // não sai do lugar
            Projectile.rotation = Projectile.velocity.ToRotation();
            float idade = Projectile.localAI[1] - EspEspera;
            if (idade < 0f)
            {
                // aviso: o chão borbulha onde o espinheiro vai brotar
                Projectile.alpha = 255;
                Projectile.timeLeft = 60;
                if (!Main.dedServ && (int)Projectile.localAI[1] % 3 == 0 && Vfx.Perto(Projectile.Center, 1200f))
                {
                    Dust d = Dust.NewDustPerfect(Projectile.Center + new Vector2(Main.rand.NextFloat(-12f, 12f), -4f), DustID.Water,
                        new Vector2(Main.rand.NextFloat(-0.8f, 0.8f), Main.rand.NextFloat(-2.6f, -1f)), 80, default, 1.2f);
                    d.noGravity = false;
                    if (Main.rand.NextBool(3)) Vfx.Soltar(Vfx.PAnelFino, Projectile.Center, Vector2.Zero, new Color(90, 200, 170) * 0.6f, 8f, 12, 1.4f);
                }
                return;
            }
            if (Projectile.timeLeft > 48) Projectile.timeLeft = 48;
            Projectile.alpha = idade < 5f ? (int)(255f * (1f - idade / 5f)) : Projectile.timeLeft < 14 ? (int)(255f * (1f - Projectile.timeLeft / 14f)) : 0;
            if (idade == 3f && EspSegs > 1 && Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.MultiplayerClient)
            {
                // o próximo pedaço nasce na ponta deste, com um desvio pequeno
                Vector2 v = Projectile.velocity.RotatedBy(Main.rand.NextFloat(-0.13f, 0.13f));
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center + v, v, Type, Projectile.damage, 0f, Projectile.owner,
                    SpriteEspinho, Flags, EspSegs - 1);
            }
            return;
        }

        if (Jato)
        {
            float idade = Projectile.localAI[1];
            Projectile.velocity *= 0.98f;
            Lighting.AddLight(Projectile.Center, 0.9f, 0.45f, 0.1f);
            if (!Main.dedServ && Vfx.Perto(Projectile.Center, 1300f))
            {
                float r = RaioJato;
                Color cor = idade < 9 ? new Color(255, 235, 170) : idade < 26 ? Vfx.Fogo : Vfx.Brasa;
                Vfx.Labareda(Projectile.Center, Projectile.velocity * 0.55f, cor, r * 2.6f, 1);
                if (idade < 6) Vfx.Soltar(Vfx.PGlow, Projectile.Center, Projectile.velocity * 0.5f, new Color(255, 240, 200), r * 2.2f, 6);
                if (idade > 26 && (int)idade % 3 == 0)
                    Vfx.Soltar(Vfx.PFumacaEscura, Projectile.Center, Projectile.velocity * 0.3f + new Vector2(0f, -0.8f), new Color(45, 32, 30) * 0.5f, r * 2.2f, 26, 0.8f);
            }
            return;
        }

        if (Feixe)
        {
            Color cf = CorBase;
            Lighting.AddLight(Projectile.Center, cf.R / 420f, cf.G / 420f, cf.B / 420f);
        }

        if (Tem(Congela) && global::Ruptura.Content.NPCs.Chefes.MaeDasMares.MaeDasMares.TempoParado)
        {
            Projectile.position -= Projectile.velocity;   // parado no tempo: não anda nem perde vida
            Projectile.timeLeft++;
            return;
        }
        // Aceleração da Mãe: os tiros dela andam no ritmo do tempo
        if (Tem(Congela) && global::Ruptura.Content.NPCs.Chefes.MaeDasMares.MaeDasMares.TempoRitmo != 1f)
            Projectile.position += Projectile.velocity * (global::Ruptura.Content.NPCs.Chefes.MaeDasMares.MaeDasMares.TempoRitmo - 1f);

        if (Tem(Gravidade))
            Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + 0.22f, 12f);
        if (Tem(Acelera) && Projectile.velocity.Length() < 18f)
            Projectile.velocity *= 1.03f;
        if (Tem(Onda))
            Projectile.velocity = Projectile.velocity.RotatedBy(Math.Sin(Projectile.localAI[1] * 0.15f) * 0.06f);
        if (Tem(Para))
        {
            if (Projectile.localAI[1] < 40)
                Projectile.velocity *= 0.93f;
            else if (Projectile.localAI[1] == 60)
            {
                Player p = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
                Projectile.velocity = (p.Center - Projectile.Center).SafeNormalize(Vector2.UnitY) * 9f;
                Projectile.netUpdate = true;
            }
        }
        if (Tem(Teleguiado) && Projectile.localAI[1] > 20 && Projectile.localAI[1] < 150)
        {
            Player p = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
            if (p.active && !p.dead)
            {
                float v = Math.Max(4f, Projectile.velocity.Length());
                Vector2 quer = (p.Center - Projectile.Center).SafeNormalize(Vector2.Zero) * v;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, quer, 0.035f);
            }
        }
        if (Tem(Fumaca))
        {
            Projectile.velocity *= 0.985f;
            Projectile.scale = 1f + Projectile.localAI[1] / 160f;
            Projectile.alpha = (int)MathHelper.Clamp(255 - Projectile.timeLeft * 3, 0, 255);
            // a nuvem solta fiapos e, se for de esporos, pontinhos brilhando dentro dela
            if (!Main.dedServ && Projectile.alpha < 200 && ((int)Projectile.localAI[1] + Projectile.whoAmI) % 6 == 0 && Vfx.Perto(Projectile.Center, 1200f))
            {
                float raio = 9f * Escala * Projectile.scale;
                Color cf = Tem(Praga) ? Color.Lerp(CorBase, new Color(90, 150, 60), 0.4f) : CorBase;
                Vfx.Soltar(Vfx.PFumaca, Projectile.Center + Main.rand.NextVector2Circular(raio, raio * 0.6f), new Vector2(Projectile.velocity.X * 0.3f, -0.4f),
                    cf * 0.45f, raio * 1.6f, 40, 0.4f, 0.97f, -0.01f);
                if (Tem(Praga) && Main.rand.NextBool(2))
                    Vfx.Soltar(Vfx.PEstrela, Projectile.Center + Main.rand.NextVector2Circular(raio, raio * 0.7f), new Vector2(0f, -0.6f), new Color(190, 255, 140), 12f, 22, 0f, 0.95f, 0f, 0.08f);
            }
        }

        if (Tem(Bolha))
        {
            // bolha: boia devagar, balança e estoura sozinha em gotas
            Projectile.velocity *= 0.985f;
            Projectile.velocity.Y -= 0.015f;
            Projectile.position.X += (float)Math.Sin(Projectile.localAI[1] * 0.11f + Projectile.whoAmI) * 0.7f;
            if (Projectile.localAI[1] >= 150f) Projectile.Kill();
        }
        if (!Main.dedServ && EhSom(Sprite) && ((int)Projectile.localAI[1] + Projectile.whoAmI) % 4 == 0 && Vfx.Perto(Projectile.Center, 1100f))
            Vfx.Soltar(Vfx.PAnelFino, Projectile.Center, Projectile.velocity * 0.25f, CorEfeito(Flags), 12f * Escala, 16, 1.7f * Escala);

        if (ArteChefe.EhChave(Sprite))
        {
            // todas as chaves viram juntas para o jogador, como se procurassem a fechadura dele
            Player alvo = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
            Projectile.rotation = (alvo.Center - Projectile.Center).ToRotation() + ArteChefe.GiroDaChave(Sprite);
        }
        else if (Destroco)
            Projectile.rotation += (0.06f + Math.Abs(Projectile.velocity.X) * 0.012f) * (Projectile.velocity.X >= 0f ? 1f : -1f);
        else if (Tem(Gira))
            Projectile.rotation += 0.2f;
        else if (SpritesExtras.Lado(Sprite))
        {
            Projectile.rotation = 0f;
            if (Projectile.velocity.X != 0f) Projectile.spriteDirection = Projectile.velocity.X < 0f ? -1 : 1;
        }
        else if (ArteChefe.EmPe(Sprite))
            Projectile.rotation = Projectile.velocity.X * 0.03f;
        else
            Projectile.rotation = Projectile.velocity.ToRotation() + ArteChefe.Giro(Sprite);
        Color c = CorBase;
        if (Tem(Brilho))
            Lighting.AddLight(Projectile.Center, c.R / 400f, c.G / 400f, c.B / 400f);

        // rastro de partículas conforme o elemento
        if (!Main.dedServ && Luminoso && !Tem(Fumaca) && ((int)Projectile.localAI[1] + Projectile.whoAmI) % 3 == 0 && Vfx.Perto(Projectile.Center, 1100f))
        {
            float e = Escala;
            Vector2 tras = -Projectile.velocity * 0.15f;
            if (Tem(Fuligem))
                Vfx.Soltar(Vfx.PFumacaEscura, Projectile.Center, tras, new Color(30, 18, 40) * 0.75f, 34f * e, 24, 1.2f);
            else if (Tem(Queima) || Tem(Metal))
                Vfx.Labareda(Projectile.Center, tras, Tem(Metal) ? Vfx.Brasa : Vfx.Fogo, 24f * e);
            else if (Tem(Gela))
                Vfx.Soltar(Vfx.PEstrela, Projectile.Center + Main.rand.NextVector2Circular(8f, 8f) * e, tras, Vfx.Gelo, 20f * e, 14, 0f, 0.92f, 0f, 0.1f);
            else
                Vfx.Soltar(Vfx.PGlow, Projectile.Center, tras, CorEfeito(Flags), 24f * e, 10);
        }
    }

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        if (Tem(Quica))
        {
            if (Projectile.velocity.X != oldVelocity.X) Projectile.velocity.X = -oldVelocity.X * 0.8f;
            if (Projectile.velocity.Y != oldVelocity.Y) Projectile.velocity.Y = -oldVelocity.Y * 0.7f;
            return false;
        }
        return true;
    }

    public override bool? CanDamage() => (Tem(Fumaca) && Projectile.alpha > 180) || (Espinho && Projectile.alpha > 120) ? false : null;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Jato) return null;
        // a nuvem queima num círculo que cresce; no fim da vida (só fumaça) já não machuca
        if (Projectile.timeLeft < 6) return false;
        float r = RaioJato;
        Vector2 c = Projectile.Center;
        float dx = Math.Max(targetHitbox.Left - c.X, Math.Max(0f, c.X - targetHitbox.Right));
        float dy = Math.Max(targetHitbox.Top - c.Y, Math.Max(0f, c.Y - targetHitbox.Bottom));
        return dx * dx + dy * dy <= r * r;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info)
    {
        if (ArmaSlot > 0) global::Ruptura.Content.NPCs.Chefes.FerreiroCego.ArsenalFerreiro.Aplicar(target, ArmaSlot - 1);
        if (Tem(Confunde)) target.AddBuff(BuffID.Confused, 90);
        if (Tem(Queima)) target.AddBuff(BuffID.OnFire, 180);
        if (Tem(Gela)) { target.AddBuff(BuffID.Frostburn, 150); target.AddBuff(BuffID.Chilled, 120); }
        if (Tem(Fuligem)) target.AddBuff(ModContent.BuffType<FuligemNegra>(), 240);
        if (Tem(Metal)) target.AddBuff(ModContent.BuffType<MetalDerretido>(), 200);
        if (Tem(Praga)) target.AddBuff(ModContent.BuffType<PragaDeEsporos>(), 240);
        if (Tem(Praga) && Tem(Fumaca)) target.AddBuff(Main.hardMode ? BuffID.Venom : BuffID.Poisoned, 240);   // fumaça de esporos é venenosa
        if (Tem(Ancora)) target.AddBuff(ModContent.BuffType<AncoraFantasma>(), 300);
        if (Tem(Desarma))
        {
            if (!target.HasBuff(ModContent.BuffType<Desarmado>()))
                CombatText.NewText(target.getRect(), new Color(255, 210, 120), Gerados.Textos.Pt ? "Desarmado!" : "Disarmed!", true);
            target.AddBuff(ModContent.BuffType<Desarmado>(), 120);
        }
    }

    public override void OnKill(int timeLeft)
    {
        if (Destroco)
        {
            // o pedaço de casco bate e se parte em tábuas; ossos e tábuas só se desfazem em lascas
            if (Casco && Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.MultiplayerClient)
                for (int i = 0; i < 3; i++)
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center - Projectile.velocity,
                        new Vector2(Main.rand.NextFloat(-4.5f, 4.5f), -Main.rand.NextFloat(4f, 8f)), Type, Math.Max(1, Projectile.damage * 2 / 3), 0f,
                        Projectile.owner, SpriteDestroco, Gravidade, 1.3f);
            if (!Main.dedServ && Vfx.Perto(Projectile.Center, 1200f))
            {
                int poeira = Tem(Quica) ? DustID.Bone : DustID.WoodFurniture;
                for (int i = 0; i < (Casco ? 14 : 7); i++)
                    Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, poeira, Main.rand.NextFloat(-2.5f, 2.5f), -Main.rand.NextFloat(1f, 3f));
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Dig, Projectile.Center);
            }
            return;
        }
        if (Tem(Bolha))
        {
            // a bolha estoura num anel de gotas
            if (Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.MultiplayerClient)
                for (int i = 0; i < 6; i++)
                {
                    Vector2 v = (MathHelper.TwoPi * i / 6f + Projectile.whoAmI).ToRotationVector2() * 5.5f + new Vector2(0f, -1.5f);
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, v, Type, Projectile.damage, 0f, Projectile.owner,
                        357, Gravidade | Brilho | Cor((Flags >> 12) & 15), Math.Max(0.8f, Escala * 0.55f));
                }
            if (!Main.dedServ && Vfx.Perto(Projectile.Center, 1100f))
            {
                Vfx.Soltar(Vfx.PAnelFino, Projectile.Center, Vector2.Zero, Vfx.Agua, 20f * Escala, 16, 2.2f * Escala);
                Vfx.Soltar(Vfx.PGlow, Projectile.Center, Vector2.Zero, Color.White, 30f * Escala, 8);
            }
        }
        if (Main.dedServ)
            return;
        if (Espinho)
            return;
        if (Jato)
        {
            // bateu em parede ou no chão: a chama lambe e sobe
            if (timeLeft > 4 && Vfx.Perto(Projectile.Center, 1200f)) Vfx.Labareda(Projectile.Center, new Vector2(0f, -1.4f), Vfx.Fogo, RaioJato * 2f, 2);
            return;
        }
        for (int i = 0; i < 6; i++)
        {
            Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.TintableDustLighted, 0, 0, 100, CorBase, 1.1f);
            d.noGravity = true;
            d.velocity *= 2f;
        }
        if (Luminoso && !Tem(Fumaca) && Vfx.Perto(Projectile.Center, 1000f))
        {
            Color ce = CorEfeito(Flags);
            float r = 16f * Escala;
            Vfx.Soltar(Vfx.PGlow, Projectile.Center, Vector2.Zero, ce, r * 3f, 10);
            Vfx.Soltar(Vfx.PAnelFino, Projectile.Center, Vector2.Zero, ce, r, 14, r * 0.25f);
            for (int i = 0; i < 4; i++)
                Vfx.Soltar(Vfx.PFaisca, Projectile.Center, Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(2f, 6f), ce, r * 1.2f, 14, 0f, 0.9f);
        }
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        if (ArmaSlot > 0 && Sprite == global::Ruptura.Content.NPCs.Chefes.FerreiroCego.ArsenalFerreiro.SpriteArma
            && global::Ruptura.Content.NPCs.Chefes.FerreiroCego.ArsenalFerreiro.DesenharTiro(Projectile, ArmaSlot - 1, Escala))
            return false;
        if (Espinho)
        {
            if (Projectile.alpha >= 250) return false;
            Texture2D te = ArteChefe.P(EspSegs <= 1 ? 121 : 120);
            Color le = Color.Lerp(lightColor, Color.White, 0.35f);
            Color ce = new Color(CorBase.R * le.R / 255, CorBase.G * le.G / 255, CorBase.B * le.B / 255) * (1f - Projectile.alpha / 255f);
            float nasce = MathHelper.Clamp((Projectile.localAI[1] - EspEspera + 1f) / 5f, 0.3f, 1f);     // brota esticando
            Main.spriteBatch.Draw(te, Projectile.Center - Main.screenPosition, null, ce, Projectile.rotation, te.Size() / 2f,
                new Vector2(1.45f * nasce, 1.45f), SpriteEffects.None, 0f);
            return false;
        }
        if (Jato)
        {
            // o fogo em si são as partículas; aqui só o clarão quente por baixo delas
            float vida = Math.Min(1f, Projectile.timeLeft / 14f);
            Vfx.Glow(Projectile.Center, Vfx.Fogo, RaioJato * 2.4f, 0.45f * vida);
            return false;
        }
        if (Feixe)
        {
            // traço de luz: halo largo, corpo na cor e miolo branco, apontando para onde vai
            float a = 1f - Projectile.alpha / 255f;
            Color cf = CorBase;
            Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            float comp = 34f * Escala, larg = 3.2f * Escala;
            Vector2 p0 = Projectile.Center - dir * comp * 0.5f, p1 = Projectile.Center + dir * comp * 0.5f;
            ArteChefe.Linha(p0 - dir * comp * 0.7f, p1, Vfx.Soma(cf, 0.3f * a), larg * 2.8f);
            ArteChefe.Linha(p0, p1, Vfx.Soma(cf, 0.95f * a), larg * 1.5f);
            ArteChefe.Linha(p0 + dir * comp * 0.2f, p1, Color.White * a, larg * 0.6f);
            return false;
        }
        if (Destroco)
        {
            DesenharDestroco(lightColor);
            return false;
        }
        Texture2D t = ArteChefe.P(Sprite);
        Color luz = Color.Lerp(lightColor, Color.White, 0.5f);
        Color c = Tem(Brilho) ? CorBase : new Color(CorBase.R * luz.R / 255, CorBase.G * luz.G / 255, CorBase.B * luz.B / 255);
        c *= 1f - Projectile.alpha / 255f;
        float s = Escala * Projectile.scale * 1.4f;
        if (EhSom(Sprite)) s *= 1f + 0.14f * (float)Math.Sin(Projectile.localAI[1] * 0.45f + Projectile.whoAmI);
        SpriteEffects fx = SpritesExtras.Lado(Sprite) && Projectile.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (Luminoso && !Tem(Fumaca))
        {
            Color ce = CorEfeito(Flags);
            float pulso = 1f + 0.12f * (float)Math.Sin(Projectile.localAI[1] * 0.4f + Projectile.whoAmI);
            Vfx.Glow(Projectile.Center, ce, 26f * Escala * pulso, 0.55f * (1f - Projectile.alpha / 255f));
        }
        for (int k = Projectile.oldPos.Length - 1; k > 0; k--)
        {
            if (Projectile.oldPos[k] == Vector2.Zero)
                continue;
            float a = (1f - k / (float)Projectile.oldPos.Length) * 0.35f;
            Main.spriteBatch.Draw(t, Projectile.oldPos[k] + Projectile.Size / 2f - Main.screenPosition, null, c * a, Projectile.rotation, t.Size() / 2f, s, fx, 0f);
        }
        Main.spriteBatch.Draw(t, Projectile.Center - Main.screenPosition, null, c, Projectile.rotation, t.Size() / 2f, s, fx, 0f);
        return false;
    }

    // osso, tábua ou pedaço de casco, feitos de traços: contorno escuro, corpo e um veio claro, girando com o projétil
    void DesenharDestroco(Color luzMundo)
    {
        float a = 1f - Projectile.alpha / 255f;
        Color luz = Color.Lerp(luzMundo, Color.White, 0.3f);
        float e = Escala;
        Vector2 c = Projectile.Center;
        Vector2 eixo = Projectile.rotation.ToRotationVector2();
        Vector2 lado = new(-eixo.Y, eixo.X);
        if (Tem(Quica))
        {
            // osso: haste clara com uma cabeça em cada ponta
            Color osso = ArteChefe.Mult(new Color(236, 226, 196), luz) * a, sombra = ArteChefe.Mult(new Color(110, 92, 74), luz) * a;
            float comp = 11f * e;
            Vector2 p0 = c - eixo * comp, p1 = c + eixo * comp;
            ArteChefe.Linha(p0, p1, sombra, 5.5f * e);
            foreach (Vector2 p in new[] { p0, p1 })
                ArteChefe.Linha(p - lado * 4.2f * e, p + lado * 4.2f * e, sombra, 5f * e);
            ArteChefe.Linha(p0, p1, osso, 3.4f * e);
            foreach (Vector2 p in new[] { p0, p1 })
                ArteChefe.Linha(p - lado * 3.2f * e, p + lado * 3.2f * e, osso, 3.2f * e);
            ArteChefe.Linha(p0 + eixo * 2f * e - lado * 0.8f * e, p1 - eixo * 2f * e - lado * 0.8f * e, Color.White * (0.5f * a), Math.Max(1f, 0.9f * e));
            return;
        }
        Color escuro = ArteChefe.Mult(new Color(58, 36, 24), luz) * a;
        Color claro = ArteChefe.Mult(new Color(200, 150, 92), luz) * a;
        Color prego = ArteChefe.Mult(new Color(150, 150, 140), luz) * a;
        int n = Casco ? 3 : 1;
        float meio = (Casco ? 9f : 12f) * e, esp = (Casco ? 3.6f : 4.6f) * e;
        for (int i = 0; i < n; i++)
        {
            float off = (i - (n - 1) / 2f) * esp * 1.15f;
            float desl = Casco ? (i == 1 ? 2.2f : i == 0 ? -1.4f : 0.6f) * e : 0f;   // tábuas desencontradas
            Vector2 m = c + lado * off + eixo * desl;
            Vector2 p0 = m - eixo * meio, p1 = m + eixo * meio;
            Color madeira = ArteChefe.Mult(i % 2 == 0 ? new Color(150, 100, 58) : new Color(124, 82, 46), luz) * a;
            ArteChefe.Linha(p0 - eixo, p1 + eixo, escuro, esp + 2f);
            ArteChefe.Linha(p0, p1, madeira, esp);
            ArteChefe.Linha(p0 + eixo * e - lado * esp * 0.22f, p1 - eixo * 2f * e - lado * esp * 0.22f, claro, Math.Max(1f, esp * 0.22f));
            // pregos nas pontas e uma lasca quebrada na ponta da frente
            ArteChefe.Linha(p0 + eixo * 2f * e, p0 + eixo * 3.4f * e, prego, Math.Max(1.5f, 1.3f * e));
            ArteChefe.Linha(p1 + (eixo + lado * 0.7f) * -0.5f * e, p1 + (eixo + lado * 0.7f) * 3f * e, madeira, esp * 0.45f);
        }
        if (Casco)
        {
            // costela do casco atravessando as tábuas, cracas e uma tira de alga pendurada
            ArteChefe.Linha(c - lado * 7f * e + eixo * 3f * e, c + lado * 7f * e + eixo * 4.5f * e, escuro, 2.2f * e);
            Color craca = ArteChefe.Mult(new Color(205, 205, 192), luz) * a;
            ArteChefe.Linha(c - eixo * 6f * e + lado * 2f * e, c - eixo * 4.8f * e + lado * 2f * e, craca, 1.6f * e);
            ArteChefe.Linha(c + eixo * 1f * e - lado * 3f * e, c + eixo * 2.2f * e - lado * 3f * e, craca, 1.4f * e);
            Vector2 ponta = c - eixo * meio - lado * 3f * e;
            float balanca = (float)Math.Sin(Projectile.localAI[1] * 0.2f) * 3f * e;
            ArteChefe.Linha(ponta, ponta + new Vector2(balanca, 8f * e), ArteChefe.Mult(new Color(64, 140, 84), luz) * a, 1.8f * e);
        }
    }
}

// Onda de som em anel que cresce: só machuca na batida (brilhante); fora da batida fica fraca e dá para atravessar.
// ai[0] = velocidade de crescimento, ai[1] = ticks por batida, ai[2] = cor (paleta)
public class ProjOnda : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    float Raio => Projectile.localAI[0];
    int Batida => Math.Max(10, (int)Projectile.ai[1]);
    public bool Forte => (Projectile.localAI[1] % Batida) < Batida * 0.55f;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 240;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void AI()
    {
        Projectile.velocity = Vector2.Zero;
        Projectile.localAI[1]++;
        Projectile.localAI[0] += Math.Max(1.5f, Projectile.ai[0]);
        if (Projectile.timeLeft < 30)
            Projectile.alpha = (int)(255 * (1f - Projectile.timeLeft / 30f));
        // no começo de cada batida forte a borda solta brilhos perto do jogador
        if (!Main.dedServ && (int)Projectile.localAI[1] % Batida == 1 && Projectile.alpha < 100)
        {
            Color cor = ArteChefe.Paleta[Math.Clamp((int)Projectile.ai[2], 0, ArteChefe.Paleta.Length - 1)];
            float para = (Main.LocalPlayer.Center - Projectile.Center).ToRotation();
            for (int i = -4; i <= 4; i++)
            {
                Vector2 d = (para + i * 0.12f).ToRotationVector2();
                Vfx.Soltar(Vfx.PEstrela, Projectile.Center + d * Raio, d * 1.5f, Color.Lerp(cor, Color.White, 0.4f), 22f, 14, 0f, 0.94f, 0f, 0.08f);
            }
        }
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Forte || Projectile.alpha > 100)
            return false;
        Vector2 c = new(targetHitbox.Center.X, targetHitbox.Center.Y);
        float d = Vector2.Distance(c, Projectile.Center);
        float meia = Math.Max(targetHitbox.Width, targetHitbox.Height) / 2f;
        return Math.Abs(d - Raio) < 10f + meia;
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        // onda de som: frente larga e macia, fio claro na batida forte, três ecos atrás e a borda vibrando
        Color cor = ArteChefe.Paleta[Math.Clamp((int)Projectile.ai[2], 0, ArteChefe.Paleta.Length - 1)];
        float vis = 1f - Projectile.alpha / 255f;
        float bat = (Projectile.localAI[1] % Batida) / Batida;
        float a = (Forte ? 0.95f : 0.25f) * vis;
        Vector2 c = Projectile.Center;
        Vfx.Anel(c, cor, Raio, a * 0.9f, false);
        if (Forte)
        {
            Vfx.Anel(c, Color.White, Raio, a * 0.6f);
            Vfx.Anel(c, cor, Raio + 7f, a * 0.4f);
        }
        for (int k = 1; k <= 3; k++)
        {
            float r = Raio - k * (10f + Raio * 0.035f);
            if (r > 12f) Vfx.Anel(c, cor, r, a * (0.36f - k * 0.09f));
        }
        int n = Math.Clamp((int)(Raio / 5f), 16, 160);
        float amp = Forte ? 2.5f + 3.5f * (1f - bat) : 1f;
        float fase = Projectile.localAI[1] * 0.5f;
        Color fio = (Forte ? Color.Lerp(cor, Color.White, 0.45f) : cor) * a;
        Vector2 ant = c + new Vector2(Raio + (float)Math.Sin(fase) * amp, 0f);
        for (int i = 1; i <= n; i++)
        {
            float ang = MathHelper.TwoPi * i / n;
            Vector2 p = c + ang.ToRotationVector2() * (Raio + (float)Math.Sin(ang * 14f + fase) * amp);
            ArteChefe.Linha(ant, p, fio, Forte ? 4f : 2f);
            ant = p;
        }
        return false;
    }
}

// Fio de areia esticado no chão: prende e deixa lento quem passa. ai[0] = comprimento, ai[1] = ângulo
public class ProjFio : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;
    Vector2 Fim => Projectile.Center + Projectile.ai[1].ToRotationVector2() * Projectile.ai[0];

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 600;
        Projectile.tileCollide = false;
    }

    public override void AI()
    {
        Projectile.velocity = Vector2.Zero;
        if (Projectile.timeLeft < 40)
            Projectile.alpha = (int)(255 * (1f - Projectile.timeLeft / 40f));
        if (!Main.dedServ && Main.rand.NextBool(6))
        {
            Vector2 p = Vector2.Lerp(Projectile.Center, Fim, Main.rand.NextFloat());
            Dust.NewDustPerfect(p, DustID.Sand, Vector2.Zero, 120, default, 0.8f).noGravity = true;
        }
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float _ = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, Fim, 8f, ref _);
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info)
    {
        target.AddBuff(BuffID.Slow, 180);
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        float a = 1f - Projectile.alpha / 255f;
        ArteChefe.Linha(Projectile.Center, Fim, new Color(255, 225, 140) * (0.9f * a), 3f);
        ArteChefe.Linha(Projectile.Center, Fim, new Color(255, 255, 220) * (0.5f * a), 1f);
        return false;
    }
}

// Aviso visual (sem dano): uma linha que pisca antes de um golpe. ai[0] = comprimento, ai[1] = ângulo, ai[2] = cor
public class ProjAviso : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 4;
        Projectile.hostile = false;
        Projectile.friendly = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 50;
        Projectile.tileCollide = false;
    }

    public override bool? CanDamage() => false;

    // modo camada: o mesmo projétil serve de camada de desenho das partículas (VfxSistema), preso ao jogador
    public static bool EhCamada(Projectile p) => p.ai[0] == -1f && p.ai[1] == -1f;

    public override void AI()
    {
        Projectile.velocity = Vector2.Zero;
        if (EhCamada(Projectile) && Projectile.owner == Main.myPlayer) Projectile.Center = Main.LocalPlayer.Center;
    }

    public override bool PreDraw(Player player, ref Color lightColor)
    {
        if (EhCamada(Projectile))
        {
            if (Projectile.owner == Main.myPlayer)
            {
                try { VfxSistema.Desenhar(); }
                catch (Exception) { }
            }
            return false;
        }
        Color cor = ArteChefe.Paleta[Math.Clamp((int)Projectile.ai[2], 0, ArteChefe.Paleta.Length - 1)];
        float pisca = 0.35f + 0.35f * (float)Math.Sin(Projectile.timeLeft * 0.6f);
        Vector2 fim = Projectile.Center + Projectile.ai[1].ToRotationVector2() * Projectile.ai[0];
        if (Projectile.localAI[0] == 0f) Projectile.localAI[0] = ChefeBase.FeixeEm(Projectile.Center);
        float larg = Projectile.localAI[0];
        float fecha = 1f + Projectile.timeLeft / 50f;   // a faixa aperta até o golpe sair
        Vfx.Feixe(Projectile.Center, fim, cor, 46f * larg * fecha, pisca * 0.5f);
        ArteChefe.Linha(Projectile.Center, fim, cor * pisca, 4f * larg);
        Vfx.Tex(Vfx.LosangoT, Projectile.Center, cor, 34f * larg, 34f * larg, Projectile.timeLeft * 0.1f, pisca + 0.3f);
        return false;
    }
}

// Explosão curta em área (besouro-bomba, núcleos). ai[0] = raio
public class ProjExplosao : ModProjectile
{
    public override string Texture => ArteChefe.Vazio;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.hostile = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 8;
        Projectile.tileCollide = false;
    }

    public override void AI()
    {
        if (Projectile.localAI[0] == 0f)
        {
            Projectile.localAI[0] = 1f;
            int r = (int)Math.Max(24f, Projectile.ai[0]);
            Vector2 c = Projectile.Center;
            Projectile.width = Projectile.height = r * 2;
            Projectile.Center = c;
            if (!Main.dedServ)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14, c);
                Vfx.Estouro(c, Vfx.Fogo, r, Math.Clamp(r / 8, 10, 40));
                Vfx.Choque(c, Vfx.Fogo, r * 1.5f, 24, 2);
                if (r > 150 && Vfx.Perto(c, 900f)) Vfx.Clarao(Vfx.Fogo, 0.18f);
                for (int i = 0; i < 30; i++)
                {
                    Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, i % 3 == 0 ? DustID.Smoke : DustID.Torch, 0, 0, 80, default, 1.6f);
                    d.velocity = Main.rand.NextVector2Circular(6f, 6f);
                    d.noGravity = i % 3 != 0;
                }
            }
        }
        Projectile.velocity = Vector2.Zero;
    }

    public override bool PreDraw(Player player, ref Color lightColor) => false;
}
