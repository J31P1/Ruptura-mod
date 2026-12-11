using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Common.Musica;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Biomas;

// Contagem dos blocos de cada bioma perto do jogador (o jogo entrega a contagem pronta).
public class ContagemBiomas : ModSystem
{
    public static int Pantano, Geodo;

    public override void TileCountsAvailable(ReadOnlySpan<int> c)
    {
        Pantano = c[ModContent.TileType<LamaEnferrujada>()] + c[ModContent.TileType<PedraAcida>()]
                + c[ModContent.TileType<ChapaEnferrujada>()] + c[ModContent.TileType<MinerioFerrugita>()];
        Geodo = c[ModContent.TileType<PedraDoGeodo>()] + c[ModContent.TileType<VidroDoGeodo>()]
              + c[ModContent.TileType<NoduloDeGeodo>()] + c[ModContent.TileType<MinerioQuartzoVivo>()];
    }
}

public class PantanoDeFerrugem : ModBiome
{
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeMedium;
    public override int Music => Trilha.Slot("bioma_pantano", MusicID.JungleDay);
    public override string BestiaryIcon => "Ruptura/Content/Biomas/Buffs/Ferrugem";
    public override string BackgroundPath => "Ruptura/Content/Biomas/Fundos/PantanoMeio";
    public override Color? BackgroundColor => new Color(150, 110, 70);

    public override bool IsBiomeActive(Player player) =>
        ContagemBiomas.Pantano >= 140 && player.Center.Y < Main.rockLayer * 16f;
}

public class GeodoUivante : ModBiome
{
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
    public override int Music => Trilha.Slot("bioma_geodo", MusicID.UndergroundHallow);
    public override string BestiaryIcon => "Ruptura/Content/Biomas/Buffs/Estilhaco";
    public override string BackgroundPath => "Ruptura/Content/Biomas/Fundos/Geodo";
    public override Color? BackgroundColor => new Color(150, 110, 230);

    public override bool IsBiomeActive(Player player) =>
        ContagemBiomas.Geodo >= 120 && player.Center.Y > Main.worldSurface * 16f;
}

// ---------------------------------------------------------------- debuffs
public class Ferrugem : ModBuff
{
    public override string Texture => "Ruptura/Content/Biomas/Buffs/Ferrugem";
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
        BuffID.Sets.NurseCannotRemoveDebuff[Type] = false;
    }

    public override void Update(Player player, ref int buffIndex)
    {
        var bp = player.GetModPlayer<BiomaPlayer>();
        bp.Enferrujado = true;
        player.statDefense -= bp.PilhaFerrugem;
    }

    public override void Update(NPC npc, ref int buffIndex)
    {
        npc.GetGlobalNPC<BiomaGlobalNPC>().Ferrugem = true;
    }
}

public class AcidoDoBrejo : ModBuff
{
    public override string Texture => "Ruptura/Content/Biomas/Buffs/AcidoDoBrejo";
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
    }

    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<BiomaPlayer>().Acido = true;
    public override void Update(NPC npc, ref int buffIndex) => npc.GetGlobalNPC<BiomaGlobalNPC>().Acido = true;
}

public class Estilhaco : ModBuff
{
    public override string Texture => "Ruptura/Content/Biomas/Buffs/Estilhaco";
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
    }

    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<BiomaPlayer>().Estilhacado = true;
    public override void Update(NPC npc, ref int buffIndex) => npc.GetGlobalNPC<BiomaGlobalNPC>().Estilhaco = true;
}

// Ferrugem tira 1 de defesa por segundo até -15 (golpes repetidos somam 2); Ácido dobra na água; Estilhaço sangra ao se mover.
// A água do Pântano é ácida: corrói a armadura de quem nada nela.
public class BiomaPlayer : ModPlayer
{
    public bool Enferrujado, Acido, Estilhacado;
    public int PilhaFerrugem;
    int relogio;

    public override void ResetEffects()
    {
        if (!Enferrujado)
            PilhaFerrugem = 0;
        Enferrujado = Acido = Estilhacado = false;
    }

    public override void PostUpdateBuffs()
    {
        if (Enferrujado && ++relogio >= 60)
        {
            relogio = 0;
            PilhaFerrugem = Math.Min(15, PilhaFerrugem + 1);
        }
    }

    public void SomarFerrugem(int n)
    {
        Player.AddBuff(ModContent.BuffType<Ferrugem>(), 300);
        PilhaFerrugem = Math.Min(15, PilhaFerrugem + n);
    }

    public override void PostUpdate()
    {
        if (Player.wet && !Player.lavaWet && !Player.honeyWet && Player.InModBiome<PantanoDeFerrugem>())
        {
            Player.AddBuff(ModContent.BuffType<AcidoDoBrejo>(), 120);
            Player.AddBuff(ModContent.BuffType<Ferrugem>(), 120);
        }
        if (Main.dedServ)
            return;
        if (Acido && Main.rand.NextBool(4))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.CursedTorch, 0f, -1f, 100, default, 1.1f).noGravity = true;
        if (Estilhacado && Player.velocity.Length() > 1f && Main.rand.NextBool(3))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.PurpleCrystalShard, 0f, 0f, 0, default, 1f);
    }

    public override void UpdateBadLifeRegen()
    {
        if (Acido)
        {
            if (Player.lifeRegen > 0) Player.lifeRegen = 0;
            Player.lifeRegenTime = 0;
            Player.lifeRegen -= Player.wet ? 16 : 8;
        }
        if (Estilhacado && Player.velocity.Length() > 1f)
        {
            if (Player.lifeRegen > 0) Player.lifeRegen = 0;
            Player.lifeRegenTime = 0;
            Player.lifeRegen -= 12;
        }
    }
}

public class BiomaGlobalNPC : GlobalNPC
{
    public override bool InstancePerEntity => true;
    public bool Ferrugem, Acido, Estilhaco;

    public override void ResetEffects(NPC npc) => Ferrugem = Acido = Estilhaco = false;

    public override void UpdateLifeRegen(NPC npc, ref int damage)
    {
        if (Acido)
        {
            if (npc.lifeRegen > 0) npc.lifeRegen = 0;
            npc.lifeRegen -= npc.wet ? 24 : 12;
            damage = Math.Max(damage, npc.wet ? 4 : 2);
        }
        if (Estilhaco && npc.velocity.Length() > 1f)
        {
            if (npc.lifeRegen > 0) npc.lifeRegen = 0;
            npc.lifeRegen -= 16;
            damage = Math.Max(damage, 3);
        }
    }

    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        if (Ferrugem)
            modifiers.Defense.Flat -= 12;
    }
}

// ---------------------------------------------------------------- fundos
// Desenhados por cima do fundo do jogo, como os dos chefes. O Pântano tem três camadas com paralaxe na superfície
// e uma subterrânea; o Geodo tem uma camada com brilhos e rajadas de vento feitas em código.
[Autoload(Side = ModSide.Client)]
public class FundoBiomaSystem : ModSystem
{
    static float pantano, geodo;
    static bool desenhou;

    public override void Load()
    {
        On_Main.DrawSurfaceBG += (orig, self) => { orig(self); Desenhar(); };
        On_Main.DrawBackground += (orig, self) => { orig(self); Desenhar(); };
    }

    public override void PostUpdateEverything()
    {
        if (Main.gameMenu)
            return;
        Player p = Main.LocalPlayer;
        pantano = MathHelper.Clamp(pantano + (p.InModBiome<PantanoDeFerrugem>() ? 0.02f : -0.02f), 0f, 1f);
        geodo = MathHelper.Clamp(geodo + (p.InModBiome<GeodoUivante>() ? 0.02f : -0.02f), 0f, 1f);
    }

    public override void PostDrawTiles() => desenhou = false;

    static Texture2D T(string n) => ModContent.Request<Texture2D>("Ruptura/Content/Biomas/Fundos/" + n, AssetRequestMode.ImmediateLoad).Value;

    static void Desenhar()
    {
        if (Main.gameMenu || desenhou || (pantano <= 0.01f && geodo <= 0.01f))
            return;
        desenhou = true;
        float chefe = FundoChefeSystem.Opacidade;
        if (chefe > 0.6f)
            return;
        float k = 1f - chefe;
        try
        {
            bool superficie = Main.screenPosition.Y + Main.screenHeight / 2f < Main.worldSurface * 16f;
            if (geodo > 0.01f && !superficie)
                Geodo(geodo * k);
            else if (pantano > 0.01f)
            {
                if (superficie) PantanoSuperficie(pantano * k);
                else Cobrir(T("PantanoSub"), pantano * k * 0.9f, 0.04f);
            }
        }
        catch (Exception)
        {
            pantano = geodo = 0f;
        }
    }

    // uma camada em faixa repetida, presa à base da tela, deslizando com a câmera
    static void Camada(Texture2D t, float paralaxe, float opac, Color luz, float altura)
    {
        float s = Main.screenHeight * altura / t.Height;
        float w = t.Width * s;
        float x = -((Main.screenPosition.X * paralaxe) % w);
        if (x > 0) x -= w;
        float y = Main.screenHeight - t.Height * s + Math.Min(120f, (float)(Main.worldSurface * 16f - Main.screenPosition.Y - Main.screenHeight) * paralaxe * 0.3f);
        for (; x < Main.screenWidth; x += w - 1)
            Main.spriteBatch.Draw(t, new Vector2(x, y), null, luz * opac, 0f, Vector2.Zero, s, SpriteEffects.None, 0f);
    }

    static void PantanoSuperficie(float a)
    {
        Color ceu = Main.ColorOfTheSkies;
        float b = Math.Max(0.3f, (ceu.R + ceu.G + ceu.B) / 765f * 1.2f);
        Color luz = new Color(b, b * 0.97f, b * 0.92f);
        Camada(T("PantanoLonge"), 0.04f, a, luz, 1.05f);
        global::Ruptura.Common.Systems.RupturaNoCeu.NoCeu(Main.spriteBatch, a);
        Camada(T("PantanoMeio"), 0.1f, a, luz, 0.95f);
        Camada(T("PantanoPerto"), 0.2f, a, luz, 0.85f);
        // névoa ácida subindo
        Texture2D px = Terraria.GameContent.TextureAssets.MagicPixel.Value;
        Main.spriteBatch.Draw(px, new Rectangle(0, (int)(Main.screenHeight * 0.72f), Main.screenWidth, (int)(Main.screenHeight * 0.28f)), new Rectangle(0, 0, 1, 1),
            new Color(90, 140, 40, 0) * (0.18f * a * b));
    }

    static void Cobrir(Texture2D t, float a, float paralaxe)
    {
        float s = Math.Max(Main.screenWidth / (float)t.Width, Main.screenHeight / (float)t.Height) * 1.15f;
        Vector2 c = new Vector2(Main.screenWidth, Main.screenHeight) / 2f
                  - new Vector2((Main.screenPosition.X * paralaxe) % 80f - 40f, (Main.screenPosition.Y * paralaxe) % 50f - 25f);
        Main.spriteBatch.Draw(t, c, null, Color.White * a, 0f, t.Size() / 2f, s, SpriteEffects.None, 0f);
    }

    static void Geodo(float a)
    {
        Cobrir(T("Geodo"), a * 0.92f, 0.03f);
        Texture2D brilho = ModContent.Request<Texture2D>("Ruptura/Content/NPCs/Chefes/LuaRestaurada/Brilho", AssetRequestMode.ImmediateLoad).Value;
        Texture2D feixe = ModContent.Request<Texture2D>("Ruptura/Content/NPCs/Chefes/LuaRestaurada/Feixe", AssetRequestMode.ImmediateLoad).Value;
        uint g = Main.GameUpdateCount;
        // cristais piscando
        for (int i = 0; i < 18; i++)
        {
            float px = (i * 263.7f - Main.screenPosition.X * 0.06f) % (Main.screenWidth + 200f);
            if (px < -100f) px += Main.screenWidth + 200f;
            float py = (i * 151.3f) % Main.screenHeight;
            float pis = 0.5f + 0.5f * (float)Math.Sin(g * 0.05f + i * 1.7f);
            Color c = (i % 3 == 0 ? new Color(255, 150, 230) : new Color(170, 120, 255)) * (0.45f * pis * a);
            c.A = 0;
            Main.spriteBatch.Draw(brilho, new Vector2(px, py), null, c, 0f, brilho.Size() / 2f, (0.3f + 0.25f * pis), SpriteEffects.None, 0f);
        }
        // rajadas de vento: faixas claras que atravessam a tela
        for (int i = 0; i < 5; i++)
        {
            float ciclo = (g * (6f + i) + i * 400f) % (Main.screenWidth + 900f) - 450f;
            float y = (i * 197f + (float)Math.Sin(g * 0.01f + i) * 40f) % Main.screenHeight;
            Color c = new Color(200, 190, 255, 0) * (0.16f * a);
            Main.spriteBatch.Draw(feixe, new Vector2(ciclo, y), null, c, 0f, new Vector2(0f, feixe.Height / 2f),
                new Vector2(420f / feixe.Width, 10f / feixe.Height), SpriteEffects.None, 0f);
        }
    }
}
