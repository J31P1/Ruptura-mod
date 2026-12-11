using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Ruptura.Content.NPCs.Chefes;

namespace Ruptura.Content.Gerados;

public enum ModoEfeito { Explosao, Fenda, Zona, Barreira, Orbita, Onda, Luz, Rastro }

// Texturas usadas pelos projéteis gerados: o ícone do item que os lançou ou a folha de projéteis da versão.
public static class Arte
{
    public const string Vazio = "Ruptura/Backgrounds/BlankPixel";

    public static Texture2D Icone(int itemType)
    {
        ModItem mi = ItemLoader.GetItem(itemType);
        if (mi != null)
            return ModContent.Request<Texture2D>(mi.Texture, AssetRequestMode.ImmediateLoad).Value;
        Main.instance.LoadItem(itemType);
        return TextureAssets.Item[itemType].Value;
    }

    // (antes isto parava no P95: todo item de origem mais nova mostrava o mesmo sprite errado)
    public static Texture2D Projetil(int i) => ArteChefe.P(i);

    // número fixo a partir do nome do item: o GetHashCode do .NET muda a cada vez que o jogo abre
    public static int Hash(string s)
    {
        uint h = 2166136261;
        foreach (char c in s) h = (h ^ c) * 16777619;
        return (int)(h & 0x7fffffff);
    }

    public static DefItem Def(int itemType) => ItemLoader.GetItem(itemType) is ItemGerado g ? g.D : null;

    public static void Desenhar(Texture2D t, Vector2 mundo, Color luz, float rot, float escala, SpriteEffects fx = SpriteEffects.None) =>
        Main.EntitySpriteDraw(t, mundo - Main.screenPosition, null, luz, rot, t.Size() / 2f, escala, fx, 0);
}

// ------------------------------------------------------------------ arremesso (Ladino): o próprio ícone voa
// ai[0] = modo (0 reto com gravidade, 1 volta, 2 frasco que explode, 3 lança perfurante); ai[1] = 1 golpe de Ímpeto; ai[2] = item
public class ProjArremesso : ModProjectile
{
    public override string Texture => Arte.Vazio;

    int Modo => (int)Projectile.ai[0];
    bool Golpe => Projectile.ai[1] == 1f;
    int ItemTipo => (int)Projectile.ai[2];
    int saltos;
    bool bateuChao;
    Familia Fam => Arte.Def(ItemTipo)?.Familia ?? Familia.Nenhuma;
    // 0.7.2: trajeto próprio de cada arma de arremesso (pelo nome) e rastro do visual dela
    int trajeto = -1, semente;
    float desvioAnt;
    Visual visual;
    Color cor = Color.White;
    public static int TrajetoDe(string id) => (Arte.Hash(id) >> 13) % 4;
    public static readonly string[] TrajetosPt = { "", "em onda", "reto como um dardo", "em espiral" };
    public static readonly string[] TrajetosEn = { "", "waving", "straight like a dart", "spiraling" };
    public static readonly string[] VoltasPt = { "", "em laço largo", "girando parada no ar antes de voltar", "em zigue-zague" };
    public static readonly string[] VoltasEn = { "", "in a wide loop", "hovering and spinning before it returns", "zigzagging" };

    void Iniciar()
    {
        DefItem d = Arte.Def(ItemTipo);
        semente = d != null ? Arte.Hash(d.Id) : ItemTipo * 7919;
        trajeto = d != null ? TrajetoDe(d.Id) : 0;
        visual = d != null ? FxTema.De(d) : Visual.Metalico;
        cor = d != null ? FxTema.CorDe(d) : Color.White;
    }

    float Mult => Regua.DoItem(Arte.Def(ItemTipo));

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 26;
        Projectile.friendly = true;
        Projectile.penetrate = 2;
        Projectile.timeLeft = 300;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 12;
    }

    public override void OnSpawn(IEntitySource source)
    {
        DefItem d = Arte.Def(ItemTipo);
        if (d != null) Projectile.DamageType = ItemGerado.Classe(d.Grupo);
        if (Modo == 1) { Projectile.penetrate = -1; Projectile.tileCollide = true; }
        if (Modo == 3) Projectile.penetrate = 4;
        if (Fam == Familia.Shuriken) Projectile.penetrate = 3;
        if (Golpe) Projectile.penetrate = Projectile.penetrate < 0 ? -1 : Projectile.penetrate + 2;
    }

    public override void AI()
    {
        if (trajeto < 0) Iniciar();
        Projectile.localAI[1]++;
        float tt = Projectile.localAI[1];
        Vector2 frente = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 lado = new(-frente.Y, frente.X);
        if (Modo == 1 && Projectile.localAI[0] == 0f)
        {
            // bumerangues: laço largo, parada girando ou zigue-zague na ida
            if (trajeto == 1) Projectile.velocity = Projectile.velocity.RotatedBy(((semente & 1) == 0 ? 1 : -1) * 0.06f);
            else if (trajeto == 3 && (int)tt % 8 == 4) Projectile.velocity = Projectile.velocity.RotatedBy(((int)tt / 8 % 2 == 0 ? 1 : -1) * 0.8f);
        }
        else if (Modo != 1 && Modo != 2)
        {
            if (trajeto == 1 || trajeto == 3)
            {
                float desvio = MathF.Sin(tt * (trajeto == 1 ? 0.25f : 0.45f)) * (trajeto == 1 ? 22f : 14f);
                Projectile.position += lado * (desvio - desvioAnt);
                desvioAnt = desvio;
            }
        }
        if (!Main.dedServ && (int)tt % 3 == 0)
        {
            float antes = Regua.Abrir(Mult * 0.6f);
            try { FxTema.Rastro(Projectile.Center, -Projectile.velocity * 0.2f, visual, cor, 3f); }
            finally { Regua.Fechar(antes); }
        }
        switch (Modo)
        {
            case 1: // bumerangue
                // foice de arremesso: para no ar girando antes de voltar
                bool foice = Fam == Familia.FoiceArremesso || trajeto == 2;
                if (foice && Projectile.localAI[0] == 0f && Projectile.localAI[1] > 14f && Projectile.localAI[1] < 60f)
                {
                    Projectile.velocity *= 0.86f;
                    Projectile.rotation += 0.5f * Math.Sign(Projectile.velocity.X == 0 ? 1 : Projectile.velocity.X);
                    if (Main.rand.NextBool(2) && Arte.Def(ItemTipo) is DefItem df) Vfx.Soltar(Vfx.PFaisca, Projectile.Center + Main.rand.NextVector2CircularEdge(20f, 20f), Main.rand.NextVector2Circular(2f, 2f), df.Tema.Cor, 8f, 10);
                }
                if (Projectile.localAI[1] > (foice ? 60f : 24f) || Projectile.localAI[0] == 1f)
                {
                    Projectile.localAI[0] = 1f;
                    Projectile.tileCollide = false;
                    Player dono = Main.player[Projectile.owner];
                    Vector2 ate = dono.Center - Projectile.Center;
                    if (ate.Length() < 24f) { Projectile.Kill(); return; }
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, ate.SafeNormalize(Vector2.Zero) * 15f, 0.12f);
                }
                Projectile.rotation += 0.5f * Math.Sign(Projectile.velocity.X == 0 ? 1 : Projectile.velocity.X);
                break;
            case 3: // lança: aponta para onde vai
                if (trajeto != 2 && Projectile.localAI[1] > 30f) Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + 0.15f, 14f);
                Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
                break;
            default: // faca e frasco giram e caem (o dardo vai reto)
                if (trajeto != 2 && Projectile.localAI[1] > (Modo == 2 ? 10f : 20f)) Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + 0.25f, 14f);
                Projectile.rotation += (Modo == 2 ? 0.2f : 0.45f) * Math.Sign(Projectile.velocity.X == 0 ? 1 : Projectile.velocity.X);
                break;
        }
        DefItem d = Arte.Def(ItemTipo);
        if (Golpe && d != null && Main.rand.NextBool(2))
        {
            Dust p = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, d.Tema.Poeira, 0f, 0f, 100, default, 1.1f);
            p.noGravity = true;
            p.velocity *= 0.3f;
        }
    }

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        if (Modo == 1)
        {
            // mangual: bater no chão faz um estouro
            if (Fam == Familia.Mangual && !bateuChao && Projectile.owner == Main.myPlayer)
            {
                bateuChao = true;
                Estilo.Novo(Main.player[Projectile.owner], EstiloProj.Rombo, Projectile.Center, Vector2.Zero, Projectile.damage, ItemTipo, 56f, Projectile.DamageType);
            }
            Projectile.localAI[0] = 1f;
            return false;
        }
        if (Golpe && Projectile.localAI[0] < 3f)
        {
            Projectile.localAI[0]++;
            if (Projectile.velocity.X != oldVelocity.X) Projectile.velocity.X = -oldVelocity.X * 0.85f;
            if (Projectile.velocity.Y != oldVelocity.Y) Projectile.velocity.Y = -oldVelocity.Y * 0.85f;
            return false;
        }
        return true;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Modo == 2) { Projectile.Kill(); return; }
        DefItem d = Arte.Def(ItemTipo);
        if (d == null || Projectile.owner != Main.myPlayer) return;
        Player p = Main.player[Projectile.owner];
        GeradosNPC gn = target.GetGlobalNPC<GeradosNPC>();
        switch (d.Familia)
        {
            case Familia.Faca:
            {
                // a faca fica presa; com 3 presas no mesmo inimigo, todas explodem
                int i = Estilo.Novo(p, EstiloProj.Presa, Projectile.Center, Vector2.Zero, (int)(Projectile.damage * (Golpe ? 1.6f : 0.9f)), ItemTipo, target.whoAmI, Projectile.DamageType);
                gn.Facas = gn.FacasT > 0 ? gn.Facas + 1 : 1;
                gn.FacasT = 300;
                if (gn.Facas >= 3 || Golpe)
                {
                    gn.Facas = 0;
                    foreach (Projectile q in Main.ActiveProjectiles)
                        if (q.owner == p.whoAmI && q.ModProjectile is ProjEfeito pe && (int)q.ai[0] == EstiloProj.Presa && ((int)q.ai[2] & 255) == target.whoAmI)
                            pe.MEstado = 1;
                    SonsItens.Tocar(d, target.Center, 0.8f, 0.2f);
                }
                Projectile.Kill();
                break;
            }
            case Familia.Shuriken:
            case Familia.Chakram:
            {
                // ricocheteia para o próximo inimigo (até 2 vezes)
                if (saltos >= 2) break;
                NPC outro = Motor.MaisPerto(target.Center, 320f, target.whoAmI);
                if (outro.IsNull) break;
                saltos++;
                float v = Math.Max(12f, Projectile.velocity.Length());
                Projectile.velocity = (outro.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * v;
                if (Modo == 1) Projectile.localAI[1] = 4f;   // o chakram adia a volta
                Vfx.Soltar(Vfx.PFaisca, Projectile.Center, Projectile.velocity * 0.3f, d.Tema.Cor, 12f, 10);
                break;
            }
            case Familia.LancaArremesso:
            {
                // cada lança perfura a defesa; na terceira, empala
                gn.Perfurado = Math.Min(3, gn.Perfurado + 1);
                gn.PerfuradoT = 360;
                if (gn.Perfurado >= 3)
                {
                    gn.Perfurado = 0;
                    float m = Mult;
                    Motor.Area(p, target.Center, 36f * m * 0.8f, (int)(Projectile.damage * 1.5f), Projectile.DamageType, d.Tema.Poeira);
                    float antes = Regua.Abrir(m);
                    try { FxTema.Explosao(target.Center, visual, cor, 30f, semente); }
                    finally { Regua.Fechar(antes); }
                    SonsItens.Tocar(d, target.Center, 0.8f, -0.2f);
                }
                break;
            }
        }
    }

    public override void OnKill(int timeLeft)
    {
        DefItem d = Arte.Def(ItemTipo);
        int poeira = d?.Tema.Poeira ?? DustID.Iron;
        if (Modo == 2 && Projectile.owner == Main.myPlayer)
        {
            // frasco: estoura em área
            float m = Mult;
            Motor.Area(Main.player[Projectile.owner], Projectile.Center, 34f * m * 0.8f, Projectile.damage, Projectile.DamageType, poeira);
            SoundEngine.PlaySound(SoundID.Shatter, Projectile.Center);
            if (!Main.dedServ)
            {
                float antes = Regua.Abrir(m);
                try { FxTema.Explosao(Projectile.Center, visual, cor, 28f, semente); }
                finally { Regua.Fechar(antes); }
            }
            // o frasco deixa uma nuvem da origem
            if (d != null)
                Estilo.Novo(Main.player[Projectile.owner], EstiloProj.Nuvem, Projectile.Center, Vector2.Zero, Math.Max(1, Projectile.damage / 4), ItemTipo, Golpe ? 90f : 60f, Projectile.DamageType);
        }
        for (int i = 0; i < 6; i++)
            Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, poeira, Projectile.velocity.X * 0.2f, Projectile.velocity.Y * 0.2f);
        if (d == null) global::Ruptura.Content.Miticos.Poderes.ArremessoMorreu(Projectile, ItemTipo);
    }

    public override bool PreDraw(Player jogadorLocal, ref Color lightColor)
    {
        if (ItemTipo <= 0) return false;
        Texture2D t = Arte.Icone(ItemTipo);
        float esc = 16f / Math.Max(16f, Math.Max(t.Width, t.Height)) * 2.6f;
        if (trajeto >= 0)
        {
            float antes = Regua.Abrir(Mult);
            try { FxTema.Aura(Projectile.Center, visual, cor, 5f, 0.55f, semente); }
            finally { Regua.Fechar(antes); }
        }
        DefItem d = Arte.Def(ItemTipo);
        if (d != null && d.Familia == Familia.Mangual)
        {
            // corrente até a mão
            Vector2 mao = Main.player[Projectile.owner].Center;
            Vector2 ate = Projectile.Center - mao;
            int elos = (int)(ate.Length() / 10f);
            for (int i = 1; i < elos; i++)
            {
                Vector2 q = mao + ate * (i / (float)elos);
                ArteChefe.Linha(q - ate.SafeNormalize(Vector2.Zero) * 3f, q + ate.SafeNormalize(Vector2.Zero) * 3f, Color.Lerp(lightColor, Color.Gray, 0.4f), 3f);
            }
        }
        if (d != null && (d.Familia is Familia.Shuriken or Familia.Chakram))
        {
            // giro em perspectiva: a lâmina parece uma moeda girando
            float k = 0.55f + 0.45f * MathF.Abs(MathF.Cos(Projectile.localAI[1] * 0.25f));
            Main.EntitySpriteDraw(t, Projectile.Center - Main.screenPosition, null, lightColor, Projectile.rotation, t.Size() / 2f, new Vector2(esc, esc * k), SpriteEffects.None, 0);
            return false;
        }
        Arte.Desenhar(t, Projectile.Center, lightColor, Projectile.rotation, esc);
        return false;
    }
}

// ------------------------------------------------------------------ disparo (magia, Necromante, Bruxo, efeitos)
// ai[0] = sprite da folha; ai[1] = bandeiras; ai[2] = item que disparou (0 nos efeitos)
// 0.7.2: o sprite dobra de tamanho, o brilho em volta é o do visual do item (5x) e cada arma tem o seu trajeto
public class ProjDisparo : ModProjectile
{
    public const int Teleguiado = 1, Atravessa = 2, Grande = 4, Efeito = 8, Gravidade = 16, Volta = 32;
    // a origem (tema) viaja nos bits 8 a 13 das bandeiras, somada de 1; 0 = olhar o item
    public static int DaOrigem(Origem o) => ((int)o + 1) << 8;

    public static readonly string[] TrajetosPt = { "reto", "em onda", "em espiral", "acelerando", "em zigue-zague", "em curva", "para e avança no inimigo", "em arco" };
    public static readonly string[] TrajetosEn = { "straight", "waving", "spiraling", "accelerating", "zigzagging", "curving", "pauses then dashes at an enemy", "arcing" };
    public static int TrajetoDe(string id) => (Arte.Hash(id) >> 11) % 8;

    public override string Texture => Arte.Vazio;

    int Bandeiras => (int)Projectile.ai[1];
    int Sprite => (int)Projectile.ai[0];
    int trajeto = -1, semente;
    float desvioAnt;
    Visual visual;
    bool temVisual;

    Tema TemaDoTiro
    {
        get
        {
            int o = (Bandeiras >> 8) & 63;
            if (o > 0) return Tema.De((Origem)(o - 1));
            return Arte.Def((int)Projectile.ai[2])?.Tema;
        }
    }

    Origem OrigemDoTiro
    {
        get
        {
            int o = (Bandeiras >> 8) & 63;
            if (o > 0) return (Origem)(o - 1);
            return Arte.Def((int)Projectile.ai[2])?.Origem ?? Origem.SonhoAfogado;
        }
    }

    float Mult => Regua.DoItem(Arte.Def((int)Projectile.ai[2]));

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 6;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 28;
        Projectile.friendly = true;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 180;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 10;
        Projectile.scale = Regua.Tiro;
    }

    public override void OnSpawn(IEntitySource source)
    {
        DefItem d = Arte.Def((int)Projectile.ai[2]);
        if (d != null) Projectile.DamageType = ItemGerado.Classe(d.Grupo);
        if ((Bandeiras & Atravessa) != 0) Projectile.tileCollide = false;
        if ((Bandeiras & Grande) != 0) { Projectile.scale = Regua.Tiro * 1.4f; Projectile.penetrate = 3; Projectile.Resize(44, 44); }
        if ((Bandeiras & Volta) != 0) { Projectile.penetrate = -1; Projectile.timeLeft = 90; }
    }

    void Iniciar()
    {
        DefItem d = Arte.Def((int)Projectile.ai[2]);
        semente = d != null ? Arte.Hash(d.Id) : Projectile.whoAmI * 31 + Sprite;
        // só as armas têm trajeto próprio; os tiros dos efeitos vão retos
        trajeto = d != null && (Bandeiras & (Volta | Teleguiado)) == 0 ? TrajetoDe(d.Id) : 0;
        visual = d != null ? FxTema.De(d) : FxTema.De(OrigemDoTiro, semente);
        temVisual = true;
    }

    public override void AI()
    {
        if (trajeto < 0) Iniciar();
        int b = Bandeiras;
        Projectile.localAI[0]++;
        float t = Projectile.localAI[0];
        Vector2 frente = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 lado = new(-frente.Y, frente.X);
        switch (trajeto)
        {
            case 1: // onda: anda de lado e volta
            case 2: // espiral: a onda gira como um saca-rolhas
            {
                float amp = trajeto == 1 ? 26f : 18f;
                float desvio = MathF.Sin(t * (trajeto == 1 ? 0.22f : 0.4f)) * amp;
                Projectile.position += lado * (desvio - desvioAnt);
                desvioAnt = desvio;
                break;
            }
            case 3: // acelera
                if (t < 40f) Projectile.velocity *= 1.04f;
                break;
            case 4: // zigue-zague
                if ((int)t % 12 == 6) Projectile.velocity = Projectile.velocity.RotatedBy(((int)t / 12 % 2 == 0 ? 1 : -1) * 0.9f);
                break;
            case 5: // curva para um lado
                Projectile.velocity = Projectile.velocity.RotatedBy(((semente & 1) == 0 ? 1 : -1) * 0.018f);
                break;
            case 6: // para e avança no inimigo mais perto
                if (t > 14f && t < 26f) Projectile.velocity *= 0.8f;
                else if (t == 26f)
                {
                    NPC alvo = Motor.MaisPerto(Projectile.Center, 520f, -1);
                    float v = 17f;
                    Projectile.velocity = (!alvo.IsNull ? (alvo.Center - Projectile.Center).SafeNormalize(frente) : frente) * v;
                    if (!Main.dedServ) AbrirEscopo(() => FxTema.Explosao(Projectile.Center, visual, CorTiro, 6f, semente));
                }
                break;
            case 7: // arco
                Projectile.velocity.Y += 0.09f;
                break;
        }
        if ((b & Teleguiado) != 0 && t > 8f)
        {
            NPC alvo = Motor.MaisPerto(Projectile.Center, 420f, -1);
            if (!alvo.IsNull)
            {
                Vector2 v = (alvo.Center - Projectile.Center).SafeNormalize(Vector2.Zero) * Math.Max(8f, Projectile.velocity.Length());
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, v, 0.08f);
            }
        }
        if ((b & Gravidade) != 0) Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + 0.2f, 12f);
        if ((b & Volta) != 0 && t > 30f)
        {
            Player dono = Main.player[Projectile.owner];
            Vector2 ate = dono.Center - Projectile.Center;
            Projectile.tileCollide = false;
            if (ate.Length() < 24f) { Projectile.Kill(); return; }
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, ate.SafeNormalize(Vector2.Zero) * 14f, 0.15f);
        }
        // a arte aponta para a direita; notas, velas, sinos e cogumelos ficam em pé; espadas, chaves e agulhas vêm na diagonal
        if ((b & Volta) != 0) Projectile.rotation += 0.4f;
        else if (ArteChefe.EmPe(Sprite)) Projectile.rotation = 0f;
        else Projectile.rotation = Projectile.velocity.ToRotation() + ArteChefe.Giro(Sprite);
        if (Main.rand.NextBool(4))
        {
            Dust p = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, PoeiraDaFolha(), 0, 0, 120, default, 1.2f);
            p.noGravity = true;
            p.velocity *= 0.2f;
        }
        if (!Main.dedServ && (int)t % 3 == 0)
            AbrirEscopo(() => FxTema.Rastro(Projectile.Center, -Projectile.velocity * 0.2f, visual, CorTiro, 2.4f));
        Lighting.AddLight(Projectile.Center, CorTiro.ToVector3() * 0.5f);
    }

    Color CorTiro
    {
        get
        {
            DefItem d = Arte.Def((int)Projectile.ai[2]);
            return d != null ? FxTema.CorDe(d) : TemaDoTiro?.Cor ?? Color.White;
        }
    }

    void AbrirEscopo(Action a)
    {
        float antes = Regua.Abrir(Mult);
        try { a(); }
        finally { Regua.Fechar(antes); }
    }

    int PoeiraDaFolha() => TemaDoTiro?.Poeira ?? DustID.BlueTorch;

    public override void OnKill(int timeLeft)
    {
        for (int i = 0; i < 8; i++)
        {
            Dust p = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, PoeiraDaFolha(), 0, 0, 100, default, 1.3f);
            p.noGravity = true;
        }
        if (!Main.dedServ && temVisual)
        {
            float k = (Bandeiras & Grande) != 0 ? 9f : 5f;
            AbrirEscopo(() => FxTema.Explosao(Projectile.Center, visual, CorTiro, k, semente + Projectile.whoAmI));
        }
    }

    public override bool PreDraw(Player jogadorLocal, ref Color lightColor)
    {
        DefItem dm = Arte.Def((int)Projectile.ai[2]);
        if (Magia.Usa(dm)) { DesenharMagia(dm, lightColor); return false; }
        Texture2D t = Arte.Projetil(Sprite);
        Color luz = Color.Lerp(lightColor, Color.White, 0.6f);
        float esc = Projectile.scale * 0.9f;
        Color tema = CorTiro;
        // brilho do visual do item e um rastro curto
        float antes = Regua.Abrir(Mult);
        try { FxTema.Aura(Projectile.Center, temVisual ? visual : Visual.Puro, tema, 6f * Projectile.scale / Regua.Tiro, 0.75f, semente); }
        finally { Regua.Fechar(antes); }
        for (int k = Projectile.oldPos.Length - 1; k > 0; k--)
        {
            if (Projectile.oldPos[k] == Vector2.Zero) continue;
            Main.EntitySpriteDraw(t, Projectile.oldPos[k] + Projectile.Size / 2f - Main.screenPosition, null, luz * (0.3f * (1f - k / (float)Projectile.oldPos.Length)),
                Projectile.rotation, t.Size() / 2f, esc, SpriteEffects.None, 0);
        }
        Arte.Desenhar(t, Projectile.Center, luz, Projectile.rotation, esc);
        return false;
    }

    // magia com volume: o desenho do elemento do item, apontado para onde o tiro vai, com um rastro curto do mesmo desenho
    void DesenharMagia(DefItem d, Color lightColor)
    {
        int conj = Magia.Conjunto(temVisual ? visual : FxTema.De(d), d.Origem);
        Texture2D t = Magia.Textura(conj, Arte.Hash(d.Id), (int)Projectile.localAI[0] + Projectile.whoAmI * 3, out Rectangle q, out float frente);
        Color luz = Color.Lerp(lightColor, Color.White, 0.85f);
        float alvo = 56f * Projectile.scale / Regua.Tiro * Regua.DoItem(d);
        float esc = alvo / Math.Max(q.Width, q.Height);
        float rot = (Projectile.velocity.LengthSquared() > 0.01f ? Projectile.velocity.ToRotation() : Projectile.rotation) - frente;
        Vector2 meio = q.Size() / 2f;
        float antes = Regua.Abrir(Mult);
        try { FxTema.Aura(Projectile.Center, temVisual ? visual : Visual.Puro, CorTiro, 5f * Projectile.scale / Regua.Tiro, 0.6f, semente); }
        finally { Regua.Fechar(antes); }
        for (int k = Projectile.oldPos.Length - 1; k > 0; k--)
        {
            if (Projectile.oldPos[k] == Vector2.Zero) continue;
            Main.EntitySpriteDraw(t, Projectile.oldPos[k] + Projectile.Size / 2f - Main.screenPosition, q, luz * (0.22f * (1f - k / (float)Projectile.oldPos.Length)),
                rot, meio, esc, SpriteEffects.None, 0);
        }
        Main.EntitySpriteDraw(t, Projectile.Center - Main.screenPosition, q, luz, rot, meio, esc, SpriteEffects.None, 0);
    }
}

// ------------------------------------------------------------------ efeitos de área desenhados em código
// ai[0] = ModoEfeito; ai[1] = origem (cor/poeira)
public class ProjEfeito : ModProjectile
{
    public override string Texture => Arte.Vazio;

    ModoEfeito Modo => (ModoEfeito)(int)Projectile.ai[0];
    Tema T => Tema.De((Origem)(int)Projectile.ai[1]);

    // ---- itens míticos (modos 100 em diante, ver Content/Miticos/MiticoProj.cs): ai[1] = número do item, ai[2] = parâmetro
    public bool Mitico => Projectile.ai[0] >= 100f && Projectile.ai[0] < 300f;
    // ---- estilos de uso do catálogo (modos 300 em diante, ver Content/Gerados/Estilos.cs): ai[1] = item, ai[2] = parâmetro
    public bool Estilo => Projectile.ai[0] >= 300f && Projectile.ai[0] < 600f;
    // ---- poderes das espadas mágicas (modos 600 em diante, ver Content/Espadas/EspadaProj.cs): ai[1] = item, ai[2] = parâmetro
    public bool Espada => Projectile.ai[0] >= 600f;
    public DefItem ED;
    public float[] EAng;
    public bool MInit;
    public int MT, MEstado, MAlvo = -1, MGiro, MQuadros = 1;
    public float MA, MB, MC, MGrav, MHoming, MEscala = 1f;
    public Vector2 MP1, MP2;
    public string MTex;
    public List<int> MVisto;
    public List<Vector2> MPts;
    public object MExtra;               // 0.7.3: estado próprio de um modo (o fantasma dos grimórios)

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        Espada ? global::Ruptura.Content.Espadas.EspadaProj.Colide(this, projHitbox, targetHitbox)
        : Estilo ? EstiloProj.Colide(this, projHitbox, targetHitbox)
        : Mitico ? global::Ruptura.Content.Miticos.MiticoProj.Colide(this, projHitbox, targetHitbox) : null;

    public override bool? CanDamage() => Espada ? global::Ruptura.Content.Espadas.EspadaProj.PodeFerir(this)
        : Estilo ? EstiloProj.PodeFerir(this)
        : Mitico ? global::Ruptura.Content.Miticos.MiticoProj.PodeFerir(this) : null;

    // 0.7.2: escala dos efeitos (ver Regua). Partículas e brilhos ficam 5x maiores; as armas de assinatura, 8x
    public float MultAI() => Estilo ? EstiloProj.Mult(this) : Mitico ? Regua.Efeito * 1.2f : Regua.Efeito;
    public float MultDesenho() => Estilo ? EstiloProj.MultDesenho(this) : Mitico || Espada ? 4f : Regua.Efeito;

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        float antes = Regua.Abrir(MultAI());
        try
        {
            if (Espada) global::Ruptura.Content.Espadas.EspadaProj.Acertou(this, target, damageDone);
            else if (Estilo) EstiloProj.Acertou(this, target, hit, damageDone);
            else if (Mitico) global::Ruptura.Content.Miticos.MiticoProj.Acertou(this, target, hit, damageDone);
        }
        finally { Regua.Fechar(antes); }
    }

    public override bool OnTileCollide(Vector2 oldVelocity) => Espada ? false : Estilo ? EstiloProj.Bateu(this, oldVelocity)
        : !Mitico || global::Ruptura.Content.Miticos.MiticoProj.Bateu(this, oldVelocity);

    public override void OnKill(int timeLeft)
    {
        float antes = Regua.Abrir(MultAI());
        try
        {
            if (Espada) global::Ruptura.Content.Espadas.EspadaProj.Morreu(this);
            else if (Estilo) EstiloProj.Morreu(this, timeLeft);
            else if (Mitico) global::Ruptura.Content.Miticos.MiticoProj.Morreu(this, timeLeft);
        }
        finally { Regua.Fechar(antes); }
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 20;
        Projectile.friendly = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 20;
        Projectile.timeLeft = 60;
    }

    public override void OnSpawn(IEntitySource source)
    {
        float antes = Regua.Abrir(MultAI());
        try { Nascer(); }
        finally { Regua.Fechar(antes); }
    }

    void Nascer()
    {
        if (Espada) { global::Ruptura.Content.Espadas.EspadaProj.Nascer(this); return; }
        if (Estilo) { EstiloProj.Nascer(this); return; }
        if (Mitico)
        {
            bool era = MInit;
            global::Ruptura.Content.Miticos.MiticoProj.Nascer(this);
            // 0.7.2: tiros míticos 2x maiores; a caixa cresce para 80% disso (o soco do Punho fica do tamanho da mão)
            if (!era && MInit && Projectile.active && (int)Projectile.ai[0] != global::Ruptura.Content.Miticos.MP.Soco)
            {
                float k = Regua.Tiro * 0.8f;
                Projectile.Resize((int)(Projectile.width * k), (int)(Projectile.height * k));
            }
            return;
        }
        // 0.7.2: as caixas acompanham os desenhos 5x maiores (80% do tamanho visto)
        switch (Modo)
        {
            case ModoEfeito.Explosao: Projectile.timeLeft = 18; Projectile.Resize(340, 340); break;
            case ModoEfeito.Fenda: Projectile.timeLeft = 70; Projectile.Resize(80, 80); Projectile.friendly = false; break;
            case ModoEfeito.Zona: Projectile.timeLeft = 180; Projectile.Resize(420, 70); break;
            case ModoEfeito.Barreira: Projectile.timeLeft = 180; Projectile.Resize(60, 260); break;
            case ModoEfeito.Orbita: Projectile.timeLeft = 360; Projectile.Resize(44, 44); break;
            case ModoEfeito.Onda: Projectile.timeLeft = 44; Projectile.Resize(70, 110); Projectile.tileCollide = false; break;
            case ModoEfeito.Luz: Projectile.timeLeft = 120; Projectile.friendly = false; break;
            case ModoEfeito.Rastro: Projectile.timeLeft = 50; Projectile.Resize(44, 44); break;
        }
    }

    public override void AI()
    {
        float antes = Regua.Abrir(MultAI());
        try { Agir(); }
        finally { Regua.Fechar(antes); }
    }

    void Agir()
    {
        if (Espada) { global::Ruptura.Content.Espadas.EspadaProj.AI(this); return; }
        if (Estilo) { EstiloProj.AI(this); return; }
        if (Mitico) { global::Ruptura.Content.Miticos.MiticoProj.AI(this); return; }
        Tema t = T;
        Player dono = Main.player[Projectile.owner];
        switch (Modo)
        {
            case ModoEfeito.Fenda:
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (n.friendly || n.boss || n.dontTakeDamage || n.knockBackResist <= 0f) continue;
                    float dist = Vector2.Distance(n.Center, Projectile.Center);
                    if (dist < 600f && dist > 8f)
                        n.velocity = Vector2.Lerp(n.velocity, (Projectile.Center - n.Center).SafeNormalize(Vector2.Zero) * 6f, 0.15f);
                }
                // redemoinho: anéis que fecham para o centro e faíscas puxadas
                if (Projectile.timeLeft % 10 == 0) Vfx.Soltar(Vfx.PAnelFino, Projectile.Center, Vector2.Zero, t.Cor, 150f, 16, -8f);
                Vfx.Carga(Projectile.Center, t.Cor, 90f, 1);
                break;
            case ModoEfeito.Orbita:
                Projectile.localAI[0] += 0.08f;
                float ang = Projectile.localAI[0] + Projectile.ai[2];
                Projectile.Center = dono.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 110f;
                Projectile.rotation = ang;
                if (!dono.active || dono.dead) Projectile.Kill();
                break;
            case ModoEfeito.Onda:
                Projectile.velocity.Y = 0f;
                Projectile.spriteDirection = Projectile.velocity.X < 0 ? -1 : 1;
                if (Main.rand.NextBool()) Dust.NewDust(Projectile.BottomLeft - new Vector2(0, 6), Projectile.width, 6, t.Poeira, 0, -3f);
                if (Projectile.timeLeft % 4 == 0) Vfx.Soltar(Vfx.PFumaca, Projectile.Bottom, new Vector2(-Projectile.velocity.X * 0.2f, -1f), t.Cor * 0.3f, 22f, 18, 1.2f);
                break;
            case ModoEfeito.Zona:
            case ModoEfeito.Barreira:
            case ModoEfeito.Rastro:
                if (Main.rand.NextBool(Modo == ModoEfeito.Rastro ? 3 : 2))
                {
                    Dust p = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, t.Poeira, 0, -1f, 120, default, 1f);
                    p.noGravity = true;
                }
                // labaredas da cor do tema: o chão arde, a barreira sobe, o rastro fica aceso
                if (Modo == ModoEfeito.Zona && Projectile.timeLeft % 3 == 0)
                    Vfx.Labareda(Projectile.Bottom + new Vector2(Main.rand.NextFloat(-200f, 200f), -4f), new Vector2(0f, -1.6f), t.Cor, 18f);
                else if (Modo == ModoEfeito.Barreira && Projectile.timeLeft % 4 == 0)
                    Vfx.Soltar(Vfx.PFaisca, Projectile.Bottom + new Vector2(Main.rand.NextFloat(-26f, 26f), 0f), new Vector2(0f, -3.5f), t.Cor, 14f, 18, 0f, 0.97f);
                else if (Modo == ModoEfeito.Rastro && Projectile.timeLeft % 5 == 0)
                    Vfx.Labareda(Projectile.Center, new Vector2(0f, -1f), t.Cor, 11f);
                break;
            case ModoEfeito.Luz:
                Lighting.AddLight(Projectile.Center, t.Cor.ToVector3() * 1.4f);
                Anel(t, 600f * (1f - Projectile.timeLeft / 120f) + 10f, 2);
                break;
            case ModoEfeito.Explosao:
                if (Projectile.localAI[1]++ == 0)
                {
                    Anel(t, 170f, 14);
                    FxTema.Explosao(Projectile.Center, FxTema.De((Origem)(int)Projectile.ai[1], Projectile.whoAmI), t.Cor, 40f, Projectile.whoAmI);
                    SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
                }
                // o estouro só fere no começo; o resto do tempo é o clarão sumindo
                Projectile.friendly = Projectile.localAI[1] <= 3f;
                break;
        }
    }

    void Anel(Tema t, float raio, int n)
    {
        for (int i = 0; i < n; i++)
        {
            Vector2 dir = Main.rand.NextVector2Unit();
            Dust p = Dust.NewDustPerfect(Projectile.Center + dir * raio, t.Poeira, dir * 1.5f, 100, default, 1.1f);
            p.noGravity = true;
        }
    }

    public override bool PreDraw(Player jogadorLocal, ref Color lightColor)
    {
        float antes = Regua.Abrir(MultDesenho());
        float spr = global::Ruptura.Content.Miticos.MiticoProj.EscalaSprite;
        if (Mitico && (int)Projectile.ai[0] != global::Ruptura.Content.Miticos.MP.Soco) global::Ruptura.Content.Miticos.MiticoProj.EscalaSprite = Regua.Tiro;
        try { Desenhar(lightColor); }
        finally { Regua.Fechar(antes); global::Ruptura.Content.Miticos.MiticoProj.EscalaSprite = spr; }
        return false;
    }

    void Desenhar(Color lightColor)
    {
        if (Espada) { global::Ruptura.Content.Espadas.EspadaProj.Desenhar(this, lightColor); return; }
        if (Estilo) { EstiloProj.Desenhar(this, lightColor); return; }
        if (Mitico) { global::Ruptura.Content.Miticos.MiticoProj.Desenhar(this, lightColor); return; }
        Tema tema = T;
        Vector2 c = Projectile.Center;
        float g = Main.GameUpdateCount;
        switch (Modo)
        {
            case ModoEfeito.Orbita:
            {
                int s = tema.Projetil((int)(Projectile.ai[2] * 10f) + 2);
                Texture2D t = Arte.Projetil(s);
                Vfx.Glow(c, tema.Cor, 16f, 0.45f);
                Arte.Desenhar(t, c, Color.White, ArteChefe.EmPe(s) ? 0f : Projectile.rotation + MathHelper.PiOver2 + ArteChefe.Giro(s), 1.8f);
                break;
            }
            case ModoEfeito.Barreira:
            {
                // coluna de luz do tema, com miolo claro, piscando de leve
                float k = Math.Min(1f, Projectile.timeLeft / 20f) * (0.85f + 0.15f * MathF.Sin(g * 0.4f));
                Vector2 pe = Projectile.Bottom, topo = Projectile.Top - new Vector2(0f, 6f);
                Vfx.Feixe(pe, topo, tema.Cor, 26f, 0.8f * k);
                Vfx.Feixe(pe, topo, Color.White, 9f, 0.7f * k);
                Vfx.Glow(pe, tema.Cor, 22f, 0.6f * k);
                break;
            }
            case ModoEfeito.Onda:
            {
                // crista de choque correndo rente ao chão
                Texture2D t = Arte.Projetil(356);
                float k = Math.Min(1f, Projectile.timeLeft / 12f);
                SpriteEffects fx = Projectile.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                Color cor = Color.Lerp(tema.Cor, Color.White, 0.35f) * k;
                Main.EntitySpriteDraw(t, Projectile.Bottom - new Vector2(0f, 40f) - Main.screenPosition, null, cor, 0f, t.Size() / 2f, 3.2f, fx, 0);
                Vfx.Glow(Projectile.Bottom - new Vector2(0f, 8f), tema.Cor, 26f, 0.45f * k);
                break;
            }
            case ModoEfeito.Zona:
            {
                float k = Math.Min(1f, Projectile.timeLeft / 30f);
                Vfx.Tex(Vfx.BrilhoT, Projectile.Bottom, tema.Cor, 120f, 26f, 0f, 0.5f * k);
                break;
            }
            case ModoEfeito.Fenda:
            {
                float k = Math.Min(1f, Projectile.timeLeft / 15f);
                Vfx.Glow(c, tema.Cor, 34f, 0.5f * k);
                Vfx.Anel(c, tema.Cor, 22f + 5f * MathF.Sin(g * 0.3f), 0.8f * k);
                Vfx.Estrela(c, Color.White, 20f, g * 0.12f, 0.6f * k);
                break;
            }
            case ModoEfeito.Luz:
            {
                float p = 1f - Projectile.timeLeft / 120f;
                Vfx.Glow(c, tema.Cor, 40f + 60f * p, 0.45f * (1f - p));
                Vfx.Anel(c, tema.Cor, 20f + 120f * p, 0.7f * (1f - p));
                break;
            }
            case ModoEfeito.Rastro:
                Vfx.Glow(c, tema.Cor, 12f, 0.4f * Math.Min(1f, Projectile.timeLeft / 20f));
                break;
        }
    }
}

// ------------------------------------------------------------------ ioiô
public class ProjIoio : ModProjectile
{
    public override string Texture => Arte.Vazio;

    int itemTipo => (int)Projectile.ai[2];
    // 0.7.2: cada ioiô tem um poder que sai sozinho a cada 1,5 s enquanto ele gira (pulso, estilhaços, corrente ou fenda)
    int semente = -1, variante, contador;
    Visual visual;
    Color cor = Color.White;
    public static int VarianteDe(string id) => (Arte.Hash(id) >> 6) % 4;
    public static readonly string[] PoderesPt =
    {
        "a cada 1,5 s, solta um pulso que fere tudo em volta dele",
        "a cada 1,5 s, solta 6 estilhaços em todas as direções",
        "a cada 1,5 s, uma corrente salta dele para até 4 inimigos",
        "a cada 1,5 s, abre uma fenda pequena que puxa os inimigos para ele",
    };
    public static readonly string[] PoderesEn =
    {
        "every 1.5 s, releases a pulse that hurts everything around it",
        "every 1.5 s, fires 6 shards in every direction",
        "every 1.5 s, a chain jumps from it to up to 4 enemies",
        "every 1.5 s, opens a small rift that pulls enemies toward it",
    };

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.YoyosLifeTimeMultiplier[Type] = 9f;
        ProjectileID.Sets.YoyosMaximumRange[Type] = 260f;
        ProjectileID.Sets.YoyosTopSpeed[Type] = 14f;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 26;
        Projectile.aiStyle = ProjAIStyleID.Yoyo;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.MeleeNoSpeed;
        Projectile.penetrate = -1;
        Projectile.scale = 1f;
    }

    public override void PostAI()
    {
        DefItem d = Arte.Def(itemTipo);
        if (semente < 0)
        {
            var mit = global::Ruptura.Content.Miticos.Miticos.DoItem(itemTipo);
            string id = d?.Id ?? mit?.Id ?? "ioio";
            semente = Arte.Hash(id);
            variante = VarianteDe(id);
            visual = d != null ? FxTema.De(d) : mit != null ? FxTema.De(mit.Origem, semente) : Visual.Puro;
            cor = d != null ? FxTema.CorDe(d) : mit != null ? FxTema.Tom(mit.Cor, semente) : Color.White;
        }
        contador++;
        float m = Regua.DoItem(d);
        float antes = Regua.Abrir(m);
        try
        {
            if (!Main.dedServ && contador % 3 == 0) FxTema.Rastro(Projectile.Center, -Projectile.velocity * 0.2f, visual, cor, 3f);
            if (contador % 90 == 45 && d != null) Poder(d, m);
        }
        finally { Regua.Fechar(antes); }
        Lighting.AddLight(Projectile.Center, cor.ToVector3() * 0.6f);
    }

    void Poder(DefItem d, float m)
    {
        Player p = Main.player[Projectile.owner];
        bool meu = Projectile.owner == Main.myPlayer;
        Vector2 c = Projectile.Center;
        switch (variante)
        {
            case 0:
                if (meu) Motor.Area(p, c, 22f * m * 0.8f, (int)(Projectile.damage * 0.8f), Projectile.DamageType, d.Tema.Poeira);
                if (!Main.dedServ) FxTema.Explosao(c, visual, cor, 22f, semente + contador);
                break;
            case 1:
                for (int i = 0; i < 6; i++)
                    Estilo.Tiro(p, d, c, (MathHelper.TwoPi * i / 6f + contador * 0.1f).ToRotationVector2() * 10f, (int)(Projectile.damage * 0.45f), ProjDisparo.Atravessa);
                if (!Main.dedServ) FxTema.Explosao(c, visual, cor, 8f, semente);
                break;
            case 2:
            {
                Vector2 de = c;
                int saltos = 0;
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (saltos >= 4) break;
                    if (!n.CanBeChasedBy() || Vector2.Distance(n.Center, c) > 360f) continue;
                    if (meu) Motor.Golpe(p, n, (int)(Projectile.damage * 0.6f), Projectile.DamageType);
                    if (!Main.dedServ)
                        for (float k = 0f; k <= 1f; k += 0.12f)
                            FxTema.Rastro(Vector2.Lerp(de, n.Center, k), Vector2.Zero, Visual.Eletrico, cor, 2.2f);
                    de = n.Center;
                    saltos++;
                }
                break;
            }
            default:
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (n.friendly || n.boss || n.dontTakeDamage || n.knockBackResist <= 0f) continue;
                    float dist = Vector2.Distance(n.Center, c);
                    if (dist < 300f && dist > 10f) n.velocity = Vector2.Lerp(n.velocity, (c - n.Center).SafeNormalize(Vector2.Zero) * 8f, 0.5f);
                }
                if (!Main.dedServ) { FxTema.Explosao(c, Visual.Abissal, cor, 14f, semente); Vfx.Choque(c, cor, 60f, 18); }
                break;
        }
    }

    public override bool PreDraw(Player jogadorLocal, ref Color lightColor)
    {
        Player dono = Main.player[Projectile.owner];
        // fio
        Texture2D px = TextureAssets.MagicPixel.Value;
        Vector2 a = dono.MountedCenter, b = Projectile.Center;
        Vector2 d = b - a;
        Main.EntitySpriteDraw(px, a - Main.screenPosition, new Rectangle(0, 0, 1, 1), Color.Lerp(new Color(230, 230, 230), cor, 0.4f) * 0.85f, d.ToRotation(), Vector2.Zero,
            new Vector2(d.Length(), 2f), SpriteEffects.None, 0);
        if (semente >= 0)
        {
            float antes = Regua.Abrir(Regua.DoItem(Arte.Def(itemTipo)));
            try { FxTema.Aura(Projectile.Center, visual, cor, 6f, 0.6f, semente); }
            finally { Regua.Fechar(antes); }
        }
        if (itemTipo > 0)
        {
            Texture2D t = Arte.Icone(itemTipo);
            float esc = 18f / Math.Max(18f, Math.Max(t.Width, t.Height)) * 2.4f;
            Arte.Desenhar(t, Projectile.Center, Color.Lerp(lightColor, Color.White, 0.3f), Projectile.rotation, esc);
        }
        return false;
    }
}

// ------------------------------------------------------------------ chicote (0.7.2): movimento próprio, sem o chicote do jogo
// Até a 0.7.1 o chicote usava o estilo de chicote do jogo (aiStyle 165) e o desenho pedia os pontos ao jogo;
// no Bunny Loader isso não saía como devia. Agora a corda é calculada aqui, ponto a ponto, e o acerto também.
// Cada chicote tem um dos 8 movimentos (pelo nome do item) e, no estalo da ponta, solta o poder dele:
// uma explosão do visual do item, sem precisar acertar ninguém antes.
public class ProjChicote : ModProjectile
{
    public override string Texture => Arte.Vazio;

    int itemTipo => (int)Projectile.ai[2];
    const int Nos = 22;
    readonly Vector2[] pontos = new Vector2[Nos];
    bool temPontos;
    int padrao = -1, semente;
    float total, angBase;
    int sinal = 1;
    bool estalou;
    Visual visual;
    Color cor = Color.SandyBrown;
    DefItem def;

    public static readonly string[] NomesPt = { "estalo clássico", "estalo duplo", "laço giratório", "serpente", "chicotada do alto", "rasteira", "mola", "tesoura" };
    public static readonly string[] NomesEn = { "classic crack", "double crack", "spinning lasso", "serpent", "overhead lash", "low sweep", "coil spring", "scissors" };

    public static int PadraoDe(string id) => (Arte.Hash(id) >> 4) % 8;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 18;
        Projectile.aiStyle = -1;
        Projectile.friendly = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ownerHitCheck = true;
        Projectile.extraUpdates = 1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.DamageType = DamageClass.SummonMeleeSpeed;
        Projectile.timeLeft = 600;
    }

    float Alcance => Regua.P(5.6f) * (1f + 0.12f * (def?.Nivel ?? 1));

    void Iniciar(Player p)
    {
        def = Arte.Def(itemTipo);
        var mit = global::Ruptura.Content.Miticos.Miticos.DoItem(itemTipo);
        string id = def?.Id ?? mit?.Id ?? "chicote";
        semente = Arte.Hash(id);
        padrao = PadraoDe(id);
        visual = def != null ? FxTema.De(def) : mit != null ? FxTema.De(mit.Origem, semente) : Visual.Telurico;
        cor = def != null ? FxTema.CorDe(def) : mit != null ? FxTema.Tom(mit.Cor, semente) : Color.SandyBrown;
        total = Math.Max(12, p.itemAnimationMax) * Projectile.MaxUpdates;
        Vector2 mira = Projectile.velocity.SafeNormalize(new Vector2(p.direction, 0f));
        angBase = mira.ToRotation();
        sinal = mira.X >= 0f ? 1 : -1;
        p.ChangeDir(sinal);
    }

    // ângulo de cada ponto da corda e o quanto ela está esticada, para cada movimento
    void Montar(Vector2 mao, float t)
    {
        float L = Alcance;
        float esticar = MathF.Pow(MathF.Sin(MathHelper.Pi * Math.Clamp(t, 0f, 1f)), 0.55f);
        float seg = L * esticar / (Nos - 1);
        Vector2 q = mao;
        pontos[0] = mao;
        for (int i = 1; i < Nos; i++)
        {
            float s = i / (float)(Nos - 1);
            float a = angBase + sinal * Angulo(t, s);
            q += a.ToRotationVector2() * seg;
            pontos[i] = q;
        }
        temPontos = true;
    }

    static float Suave(float x) => x <= 0f ? 0f : x >= 1f ? 1f : x * x * (3f - 2f * x);

    // a ponta segue a base com atraso: é o atraso que faz a corda ondular e estalar
    float Angulo(float t, float s)
    {
        float atraso = 0.28f * s;
        float u = Math.Clamp(t - atraso, 0f, 1f);
        switch (padrao)
        {
            case 0: // estalo clássico: de trás, por cima, até a frente
                return MathHelper.Lerp(-2.4f, 0.25f, Suave(u * 1.25f));
            case 1: // estalo duplo: vai, volta e vai de novo
                return -1.7f * MathF.Cos(u * MathHelper.TwoPi * 1.5f) * (1f - u * 0.6f) + 0.2f;
            case 2: // laço: dá uma volta inteira em torno do jogador
                return -MathHelper.Pi + MathHelper.TwoPi * Suave(u) + 0.6f * s * MathF.Sin(u * 9f);
            case 3: // serpente: sai reta e uma onda corre por ela
                return 0.55f * MathF.Sin(s * 11f - t * 26f) * s * (1f - t * 0.5f);
            case 4: // do alto: sobe por trás da cabeça e desce na frente
                return MathHelper.Lerp(-MathHelper.PiOver2 - 0.9f, 0.85f, Suave(u * 1.35f));
            case 5: // rasteira: por baixo, de dentro para fora
                return MathHelper.Lerp(1.4f, -0.35f, Suave(u * 1.3f)) + 0.3f * s;
            case 6: // mola: enrolada, solta e estica longe
                return (1f - Suave(t * 1.4f)) * s * 9f;
            default: // tesoura: zigue-zague que fecha na frente
                return 0.9f * MathF.Sin(u * MathHelper.TwoPi * 3f) * (1f - u) + 0.15f * s;
        }
    }

    // em que fração do uso a ponta estala
    float Estalo => padrao switch { 1 => 0.72f, 2 => 0.78f, 3 => 0.55f, 4 => 0.62f, 5 => 0.6f, 6 => 0.6f, 7 => 0.7f, _ => 0.6f };

    public override void AI()
    {
        Player p = Main.player[Projectile.owner];
        if (padrao < 0) Iniciar(p);
        float t = Projectile.localAI[0] / total;
        Projectile.localAI[0]++;
        if (t >= 1f || !p.active || p.dead || (p.itemAnimation <= 0 && Projectile.localAI[0] > 2f)) { Projectile.Kill(); return; }
        Projectile.timeLeft = 2;
        p.heldProj = Projectile.whoAmI;
        p.direction = sinal;
        Vector2 mao = p.RotatedRelativePoint(p.MountedCenter, false, true, 0);
        Projectile.Center = mao;
        Montar(mao, t);
        Vector2 ponta = pontos[Nos - 1];
        p.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, (pontos[3] - mao).ToRotation() - MathHelper.PiOver2);
        if (!Main.dedServ && Projectile.localAI[0] % 2 == 0)
        {
            float antes = Regua.Abrir(Regua.Efeito * 0.6f);
            try { FxTema.Rastro(ponta, (ponta - pontos[Nos - 2]) * 0.5f, visual, cor, 7f); }
            finally { Regua.Fechar(antes); }
            Lighting.AddLight(ponta, cor.ToVector3() * 0.8f);
        }
        if (!estalou && t >= Estalo)
        {
            estalou = true;
            Estalar(p, ponta);
        }
    }

    void Estalar(Player p, Vector2 ponta)
    {
        float mult = def != null ? Regua.DoItem(def) : Regua.Efeito;
        float raioBase = 26f + 6f * (def?.Nivel ?? 1);
        if (!Main.dedServ)
        {
            SoundEngine.PlaySound(SoundID.Item153, ponta);
            float antes = Regua.Abrir(mult);
            try { FxTema.Explosao(ponta, visual, cor, raioBase, semente); }
            finally { Regua.Fechar(antes); }
            TremorTela.Somar(1.5f + (def?.Nivel ?? 1));
        }
        if (Projectile.owner == Main.myPlayer)
        {
            float raio = raioBase * mult * 0.75f;
            DamageClass c = Projectile.DamageType;
            foreach (NPC n in Main.ActiveNPCs)
                if (!n.friendly && !n.dontTakeDamage && n.lifeMax > 5 && Vector2.Distance(n.Center, ponta) < raio + n.width / 2f)
                {
                    Motor.Golpe(p, n, Math.Max(1, (int)(Projectile.damage * 0.8f)), c, 2f);
                    n.GetGlobalNPC<GeradosNPC>().MarcaChicote = 240;
                    if (def != null) n.AddBuff(def.Tema.Debuff, 180);
                }
        }
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!temPontos) return false;
        float t = Projectile.localAI[0] / Math.Max(1f, total);
        if (t < 0.12f || t > 0.92f) return false;
        Rectangle r = targetHitbox;
        r.Inflate(8, 8);
        for (int i = 1; i < Nos; i++)
            for (int k = 0; k < 3; k++)
            {
                Vector2 q = Vector2.Lerp(pontos[i - 1], pontos[i], k / 3f);
                if (r.Contains((int)q.X, (int)q.Y)) return true;
            }
        return false;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        Main.player[Projectile.owner].MinionAttackTargetNPC = target.whoAmI;
        target.GetGlobalNPC<GeradosNPC>().MarcaChicote = 240;
    }

    public override bool PreDraw(Player jogadorLocal, ref Color lightColor)
    {
        if (!temPontos) return false;
        float t = Projectile.localAI[0] / Math.Max(1f, total);
        Color claro = Color.Lerp(cor, Color.White, 0.5f);
        // corda: grossa na mão, fina na ponta, com um brilho da cor do item por cima
        for (int i = 0; i < Nos - 1; i++)
        {
            Vector2 a = pontos[i], b = pontos[i + 1];
            float s = i / (float)(Nos - 1);
            Color luz = Lighting.GetColor((int)(a.X / 16), (int)(a.Y / 16), Color.Lerp(cor, new Color(90, 70, 50), 0.35f));
            ArteChefe.Linha(a, b, Color.Lerp(luz, claro, 0.25f), MathHelper.Lerp(4.5f, 1.8f, s));
        }
        float antes = Regua.Abrir(1f);
        try
        {
            for (int i = 2; i < Nos - 1; i += 2)
                Vfx.Feixe(pontos[i], pontos[i + 1], cor, 10f, 0.25f);
            Vector2 ponta = pontos[Nos - 1];
            float brilho = estalou ? Math.Max(0.25f, 1f - (t - Estalo) * 5f) : 0.25f + t;
            FxTema.Aura(ponta, visual, cor, 14f + 26f * brilho, Math.Min(1f, brilho), semente);
        }
        finally { Regua.Fechar(antes); }
        if (itemTipo > 0)
        {
            Texture2D tex = Arte.Icone(itemTipo);
            Vector2 ponta = pontos[Nos - 1], ant = pontos[Nos - 2];
            float esc = 18f / Math.Max(18f, Math.Max(tex.Width, tex.Height)) * 1.5f;
            Arte.Desenhar(tex, ponta, Color.Lerp(lightColor, Color.White, 0.4f), (ponta - ant).ToRotation() + MathHelper.PiOver4, esc);
        }
        return false;
    }
}

// ------------------------------------------------------------------ servos do Invocador (e servo temporário dos efeitos)
// ai[1] = item que chamou; ai[2] = 1 servo temporário (não ocupa espaço)
public class ProjServo : ModProjectile
{
    public override string Texture => Arte.Vazio;

    bool Temporario => Projectile.ai[2] == 1f;

    // ---- servos dos itens míticos (ver Content/Miticos/MiticoServo.cs)
    public bool SInit;
    public int ST, SEstado, SAlvo = -1, SVar = -1, SCd;
    public float SA, SB;
    public Vector2 SP;
    // ---- lacaios dos cajados dos chefes (ver Content/Cajados/LacaioChefe.cs)
    public float SGiro = 1f;
    public int SLado = 1, SVira;      // 0.7.2: lado em que o lacaio olha e quantos ticks ele quer o outro lado
    public Vector2[] SSeg;
    public int[] SLig;

    public override void SetStaticDefaults()
    {
        Main.projPet[Type] = true;
        ProjectileID.Sets.MinionSacrificable[Type] = true;
        ProjectileID.Sets.CultistIsResistantTo[Type] = true;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 40;     // 0.7.2: lacaios 1,7x maiores (régua em Regua.cs)
        Projectile.tileCollide = false;
        Projectile.friendly = true;
        Projectile.minion = true;
        Projectile.DamageType = DamageClass.Summon;
        Projectile.minionSlots = 1f;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 18000;
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (Temporario) { Projectile.minionSlots = 0f; Projectile.timeLeft = 300; Projectile.minion = false; }
        else Projectile.minionSlots = 0.5f;   // 0.7.2: meio espaço (o item pede o mesmo em StaffMinionSlotsRequired)
        DefItem d = Arte.Def((int)Projectile.ai[1]);
        if (d != null && d.Grupo == Grupo.Necromante) Projectile.DamageType = ItemGerado.Classe(Grupo.Necromante);
    }

    public override bool? CanCutTiles() => false;

    // 0.7.2: antes de chamar um servo de meio espaço, solta o mais antigo enquanto a soma passar do limite de servos
    public static void AbrirEspaco(Player p, float precisa)
    {
        int tipo = ModContent.ProjectileType<ProjServo>();
        float usado = 0f;
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == p.whoAmI && q.minion) usado += q.minionSlots;
        for (int guarda = 0; guarda < 40 && usado + precisa > p.maxMinions + 0.01f; guarda++)
        {
            Projectile velho = default;
            float idade = -1f;
            foreach (Projectile q in Main.ActiveProjectiles)
                if (q.owner == p.whoAmI && q.minion && q.type == tipo && q.localAI[1] > idade) { velho = q; idade = q.localAI[1]; }
            if (velho.IsNull) break;
            usado -= velho.minionSlots;
            velho.Kill();
        }
    }

    // lacaios terrestres batem no chão e nas paredes sem sumir
    public override bool OnTileCollide(Vector2 oldVelocity) => false;

    public override bool MinionContactDamage() => false;

    public override void AI()
    {
        if (global::Ruptura.Content.Miticos.MiticoServo.AI(this)) return;
        if (global::Ruptura.Content.Cajados.LacaioChefe.AI(this)) return;
        Player dono = Main.player[Projectile.owner];
        if (!Temporario)
        {
            if (dono.dead || !dono.active) { dono.ClearBuff(ModContent.BuffType<BuffServos>()); return; }
            if (dono.HasBuff(ModContent.BuffType<BuffServos>())) Projectile.timeLeft = 2;
        }
        // posição de descanso: atrás do jogador, em fila
        int indice = 0, total = 0;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.owner == Projectile.owner && p.type == Type)
            {
                if (p.whoAmI < Projectile.whoAmI) indice++;
                total++;
            }
        Vector2 casa = dono.Center + new Vector2(-dono.direction * (50 + indice * 44), -64 + MathF.Sin(Main.GameUpdateCount / 20f + indice) * 6f);
        NPC alvo = default;
        if (dono.HasMinionAttackTargetNPC && Main.npc[dono.MinionAttackTargetNPC].CanBeChasedBy())
            alvo = Main.npc[dono.MinionAttackTargetNPC];
        if (alvo.IsNull) alvo = Motor.MaisPerto(dono.Center, 640f, -1);
        Vector2 destino = !alvo.IsNull ? alvo.Center + new Vector2(0, -120).RotatedBy(indice * 0.7f) : casa;
        Vector2 dir = destino - Projectile.Center;
        float vel = !alvo.IsNull ? 10f : 8f;
        if (dir.Length() > 1600f) Projectile.Center = casa;
        Projectile.velocity = dir.Length() > 12f ? Vector2.Lerp(Projectile.velocity, dir.SafeNormalize(Vector2.Zero) * vel, 0.08f) : Projectile.velocity * 0.9f;
        Projectile.rotation = Projectile.velocity.X * 0.05f;
        Projectile.spriteDirection = !alvo.IsNull ? Math.Sign(alvo.Center.X - Projectile.Center.X) : dono.direction;
        // dispara projéteis do tema da origem
        Projectile.ai[0]++;
        if (!alvo.IsNull && Projectile.ai[0] >= 40f && Projectile.owner == Main.myPlayer)
        {
            Projectile.ai[0] = 0;
            DefItem d = Arte.Def((int)Projectile.ai[1]);
            int sprite = d != null ? d.Tema.Projetil(Arte.Hash(d.Id) + 5) : 56;
            Vector2 v = (alvo.Center - Projectile.Center).SafeNormalize(Vector2.Zero) * 10f;
            int i = Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, v, ModContent.ProjectileType<ProjDisparo>(),
                Projectile.damage, 2f, Projectile.owner, sprite, ProjDisparo.Efeito | (d != null ? ProjDisparo.DaOrigem(d.Origem) : 0), 0);
            Projectile.localAI[0] = 27f;    // quadros de ataque do lacaio
            if (i >= 0 && i < Main.maxProjectiles) Main.projectile[i].DamageType = Projectile.DamageType;
        }
        if (Projectile.localAI[0] > 0f) Projectile.localAI[0]--;
        Projectile.localAI[1]++;
        Lighting.AddLight(Projectile.Center, 0.2f, 0.2f, 0.25f);
    }

    // o servo é o lacaio do chefe (ou o bicho do bioma) de onde o item veio, do tamanho do jogador
    public override bool PreDraw(Player jogadorLocal, ref Color lightColor)
    {
        if (global::Ruptura.Content.Cajados.LacaioChefe.Desenhar(this, lightColor)) return false;
        DefItem d = Arte.Def((int)Projectile.ai[1]);
        if (d == null) { global::Ruptura.Content.Miticos.MiticoServo.Desenhar(this, lightColor); return false; }
        Color c = Temporario ? new Color(170, 255, 255, 150) : Color.Lerp(lightColor, Color.White, 0.3f);
        if (Temporario) Vfx.Glow(Projectile.Center, d.Tema.Cor, 24f, 0.4f);
        Lacaios.Desenhar(d.Origem, Projectile.Center, (int)Projectile.localAI[1] + Projectile.whoAmI * 7, Projectile.localAI[0] > 0f,
            Projectile.spriteDirection == 0 ? 1 : Projectile.spriteDirection, c, 40f, Projectile.rotation);
        return false;
    }
}

public class BuffServos : ModBuff
{
    public override string Texture => "Ruptura/Content/Gerados/BuffServos";

    public override void SetStaticDefaults()
    {
        Main.buffNoSave[Type] = true;
        Main.buffNoTimeDisplay[Type] = true;
    }

    public override void Update(Player player, ref int buffIndex)
    {
        if (player.ownedProjectileCounts[ModContent.ProjectileType<ProjServo>()] > 0)
            player.buffTime[buffIndex] = 18000;
        else
        {
            player.DelBuff(buffIndex);
            buffIndex--;
        }
    }
}

// ------------------------------------------------------------------ mascote: o ícone flutua perto do jogador
public class ProjMascote : ModProjectile
{
    public override string Texture => Arte.Vazio;

    public override void SetStaticDefaults()
    {
        Main.projPet[Type] = true;
        ProjectileID.Sets.LightPet[Type] = true;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 20;
        Projectile.tileCollide = false;
        Projectile.friendly = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 18000;
        Projectile.netImportant = true;
    }

    public override void AI()
    {
        Player dono = Main.player[Projectile.owner];
        if (!dono.active || dono.dead || !dono.HasBuff(ModContent.BuffType<BuffMascote>())) { Projectile.Kill(); return; }
        Projectile.timeLeft = 2;
        Vector2 casa = dono.Center + new Vector2(-dono.direction * 34, -36 + MathF.Sin(Main.GameUpdateCount / 18f) * 5f);
        Vector2 d = casa - Projectile.Center;
        if (d.Length() > 1200f) Projectile.Center = casa;
        Projectile.velocity = d.Length() > 8f ? Vector2.Lerp(Projectile.velocity, d * 0.08f, 0.2f) : Projectile.velocity * 0.85f;
        Projectile.spriteDirection = dono.direction;
        int tipo = dono.GetModPlayer<GeradosPlayer>().Mascote;
        DefItem def = Arte.Def(tipo);
        if (def != null) Lighting.AddLight(Projectile.Center, def.Tema.Cor.ToVector3() * 0.6f);
    }

    public override bool PreDraw(Player jogadorLocal, ref Color lightColor)
    {
        int tipo = Main.player[Projectile.owner].GetModPlayer<GeradosPlayer>().Mascote;
        DefItem d = Arte.Def(tipo);
        if (d == null) return false;
        // um filhote do chefe (ou do bioma) de onde o mascote veio, menor que os servos e com um halo
        Vfx.Glow(Projectile.Center, d.Tema.Cor, 20f, 0.3f);
        Lacaios.Desenhar(d.Origem, Projectile.Center, (int)Main.GameUpdateCount, false, Projectile.spriteDirection == 0 ? 1 : Projectile.spriteDirection,
            Color.Lerp(lightColor, Color.White, 0.4f), 28f, Projectile.velocity.X * 0.04f);
        return false;
    }
}

public class BuffMascote : ModBuff
{
    public override string Texture => "Ruptura/Content/Gerados/BuffMascote";

    public override void SetStaticDefaults()
    {
        Main.buffNoTimeDisplay[Type] = true;
        Main.vanityPet[Type] = true;
    }

    public override void Update(Player player, ref int buffIndex)
    {
        player.buffTime[buffIndex] = 18000;
        int tipo = ModContent.ProjectileType<ProjMascote>();
        if (player.whoAmI == Main.myPlayer && player.ownedProjectileCounts[tipo] <= 0)
            Projectile.NewProjectile(player.GetSource_Buff(buffIndex), player.Center, Vector2.Zero, tipo, 0, 0f, player.whoAmI);
    }
}

// ------------------------------------------------------------------ gancho: corrente em código, o ícone na ponta
// ai[2] = item
public class ProjGancho : ModProjectile
{
    public override string Texture => Arte.Vazio;

    public override void SetDefaults()
    {
        Projectile.CloneDefaults(ProjectileID.GemHookAmethyst);
        Projectile.width = Projectile.height = 16;
    }

    DefItem Def => Arte.Def((int)Projectile.ai[2]);

    public override bool? CanUseGrapple(Player player)
    {
        int n = 0;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.owner == player.whoAmI && p.type == Type) n++;
        return n < 1;
    }

    public override float GrappleRange() => Def?.Poder ?? 340f;

    public override void NumGrappleHooks(Player player, ref int numHooks) => numHooks = 1;

    public override void GrappleRetreatSpeed(Player player, ref float speed) => speed = 14f;

    public override void GrapplePullSpeed(Player player, ref float speed) => speed = 10f + (Def?.Estagio ?? 1);

    public override bool PreDrawExtras(Player jogadorLocal)
    {
        Player dono = Main.player[Projectile.owner];
        Texture2D px = TextureAssets.MagicPixel.Value;
        Vector2 a = dono.MountedCenter, b = Projectile.Center, d = b - a;
        Color c = Def?.Tema.Cor ?? Color.Gray;
        Color luz = Lighting.GetColor((int)(a.X / 16), (int)(a.Y / 16), c);
        Main.EntitySpriteDraw(px, a - Main.screenPosition, new Rectangle(0, 0, 1, 1), luz, d.ToRotation(), new Vector2(0, 0.5f),
            new Vector2(d.Length(), 2f), SpriteEffects.None, 0);
        return false;
    }

    public override bool PreDraw(Player jogadorLocal, ref Color lightColor)
    {
        int tipo = (int)Projectile.ai[2];
        if (tipo <= 0) return false;
        Texture2D t = Arte.Icone(tipo);
        float esc = 16f / Math.Max(16f, Math.Max(t.Width, t.Height)) * 1.3f;
        Arte.Desenhar(t, Projectile.Center, lightColor, Projectile.velocity.ToRotation() + MathHelper.PiOver4, esc);
        return false;
    }
}
