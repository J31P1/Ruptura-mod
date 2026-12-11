using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;
using Terraria.Utilities;

namespace Ruptura.Common.Medidores;

public enum TipoMed { Cristal, Fruta, Pocao, PocaoMaior }

// Itens dos medidores: cristal (achado nas cavernas), fruta (pós-hardmode, feita com a Fruta da Vida) e duas poções.
// Uma classe só, instanciada 12 vezes (3 medidores x 4 tipos), como os itens do catálogo.
public static class MedidoresConteudo
{
    static readonly Dictionary<(Medidor, TipoMed), ItemMedidor> itens = new();
    static readonly CristalMedidor[] tiles = new CristalMedidor[Med.Total];

    public static string Sufixo(Medidor m) => m switch { Medidor.Almas => "Almas", Medidor.Feiticaria => "Feiticaria", _ => "Fe" };

    public static void Carregar(Mod mod)
    {
        itens.Clear();
        for (int i = 0; i < Med.Total; i++)
        {
            Medidor m = (Medidor)i;
            foreach (TipoMed t in new[] { TipoMed.Cristal, TipoMed.Fruta, TipoMed.Pocao, TipoMed.PocaoMaior })
            {
                var it = new ItemMedidor(m, t);
                mod.AddContent(it);
                itens[(m, t)] = it;
            }
            tiles[i] = new CristalMedidor(m);
            mod.AddContent(tiles[i]);
        }
    }

    public static void Limpar()
    {
        itens.Clear();
        for (int i = 0; i < Med.Total; i++) tiles[i] = null;
    }

    public static int Item(Medidor m, TipoMed t) => itens.TryGetValue((m, t), out var it) ? it.Type : 0;
    public static int Tile(Medidor m) => tiles[(int)m]?.Type ?? 0;
}

[Autoload(false)]
public class ItemMedidor : ModItem
{
    readonly Medidor m;
    readonly TipoMed t;
    public ItemMedidor(Medidor medidor, TipoMed tipo) { m = medidor; t = tipo; }

    public override string Name => t switch
    {
        TipoMed.Cristal => "Cristal",
        TipoMed.Fruta => "Fruta",
        TipoMed.Pocao => "Pocao",
        _ => "PocaoMaior",
    } + "De" + MedidoresConteudo.Sufixo(m);

    public override string Texture => "Ruptura/Common/Medidores/Arte/" + Name;
    protected override bool CloneNewInstances => true;

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = t is TipoMed.Pocao or TipoMed.PocaoMaior ? 30 : 10;

    public override void SetDefaults()
    {
        Item.consumable = true;
        Item.maxStack = Item.CommonMaxStack;
        Item.useTurn = true;
        switch (t)
        {
            case TipoMed.Cristal:
                Item.width = 22; Item.height = 24;
                Item.useStyle = ItemUseStyleID.HoldUp;
                Item.useTime = Item.useAnimation = 30;
                Item.UseSound = SoundID.Item29;
                Item.rare = ItemRarityID.Green;
                Item.value = Item.sellPrice(silver: 75);
                break;
            case TipoMed.Fruta:
                Item.width = 22; Item.height = 24;
                Item.useStyle = ItemUseStyleID.EatFood;
                Item.useTime = Item.useAnimation = 30;
                Item.UseSound = SoundID.Item4;
                Item.rare = ItemRarityID.Lime;
                Item.value = Item.sellPrice(gold: 2);
                break;
            default:
                Item.width = 20; Item.height = 28;
                Item.useStyle = ItemUseStyleID.DrinkLiquid;
                Item.useTime = Item.useAnimation = 17;
                Item.UseSound = SoundID.Item3;
                Item.rare = t == TipoMed.Pocao ? ItemRarityID.Blue : ItemRarityID.Orange;
                Item.value = Item.sellPrice(silver: t == TipoMed.Pocao ? 2 : 10);
                break;
        }
    }

    public override bool CanUseItem(Player player)
    {
        MedidoresPlayer mp = Med.De(player);
        return t switch
        {
            TipoMed.Cristal => mp.PodeCristal(m),
            TipoMed.Fruta => mp.PodeFruta(m),
            _ => mp.CdPocao <= 0 && !mp.Cheio(m),
        };
    }

    public override bool? UseItem(Player player)
    {
        if (player.itemAnimation < player.itemAnimationMax - 1) return null;
        MedidoresPlayer mp = Med.De(player);
        switch (t)
        {
            case TipoMed.Cristal: mp.Aumentar(m, Med.PorCristal); break;
            case TipoMed.Fruta: mp.Aumentar(m, Med.PorFruta); break;
            default:
            {
                int q = t == TipoMed.Pocao ? 100 : 200;
                mp.Encher(m, q);
                mp.CdPocao = 300;
                if (player.whoAmI == Main.myPlayer) CombatText.NewText(player.getRect(), Med.Cor(m), q, true);
                break;
            }
        }
        for (int i = 0; i < 14; i++)
        {
            Dust d = Dust.NewDustPerfect(player.Center, DustID.RainbowMk2, Main.rand.NextVector2Circular(3f, 3f), 0, Med.Cor(m), 1.1f);
            d.noGravity = true;
        }
        return true;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        bool pt = Med.Pt;
        string nome = Med.Nome(m);
        string linha = t switch
        {
            TipoMed.Cristal => pt ? $"Aumenta o medidor de {nome} em {Med.PorCristal}, até {Med.TetoCristais}" : $"Raises your {nome} meter by {Med.PorCristal}, up to {Med.TetoCristais}",
            TipoMed.Fruta => pt ? $"Depois do hardmode, com o medidor em {Med.TetoCristais}: aumenta {nome} em {Med.PorFruta}, até {Med.Teto}"
                : $"After hardmode, with the meter at {Med.TetoCristais}: raises {nome} by {Med.PorFruta}, up to {Med.Teto}",
            TipoMed.Pocao => pt ? $"Recupera 100 de {nome} (uma poção a cada 5 s)" : $"Restores 100 {nome} (one potion every 5 s)",
            _ => pt ? $"Recupera 200 de {nome} (uma poção a cada 5 s)" : $"Restores 200 {nome} (one potion every 5 s)",
        };
        tooltips.Add(new TooltipLine(Mod, "RupturaMedidor", linha));
        if (t == TipoMed.Cristal)
            tooltips.Add(new TooltipLine(Mod, "RupturaMedidor2", pt ? "Achado brilhando nas cavernas" : "Found glowing in the caverns"));
    }

    public override void AddRecipes()
    {
        int erva = m switch { Medidor.Almas => ItemID.Deathweed, Medidor.Feiticaria => ItemID.Moonglow, _ => ItemID.Daybloom };
        switch (t)
        {
            case TipoMed.Fruta:
                CreateRecipe().AddIngredient(ItemID.LifeFruit).AddIngredient(m == Medidor.Fe ? ItemID.SoulofLight : ItemID.SoulofNight, 2)
                    .AddTile(TileID.MythrilAnvil).Register();
                break;
            case TipoMed.Pocao:
                CreateRecipe(2).AddIngredient(ItemID.BottledWater, 2).AddIngredient(ItemID.FallenStar).AddIngredient(erva).AddTile(TileID.Bottles).Register();
                break;
            case TipoMed.PocaoMaior:
                CreateRecipe(3).AddIngredient(ItemID.BottledWater, 3).AddIngredient(ItemID.CrystalShard).AddIngredient(ItemID.PixieDust, 3).AddIngredient(erva)
                    .AddTile(TileID.Bottles).Register();
                break;
        }
    }
}

// 0.8.0k: Flor Votiva, a Flor de Mana das Almas e da Fé. Gasto 8% menor e poção tomada sozinha quando falta
// (a lógica fica em MedidoresPlayer.Gastar). Feita com o Presente da Natureza e uma poção de cada medidor.
public class FlorVotiva : ModItem
{
    public override string Texture => "Ruptura/Common/Medidores/Arte/FlorVotiva";

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

    public override void SetDefaults()
    {
        Item.width = 22; Item.height = 29;
        Item.accessory = true;
        Item.rare = ItemRarityID.Orange;
        Item.value = Item.sellPrice(gold: 1, silver: 50);
    }

    public override void UpdateAccessory(Player player, bool hideVisual) => Med.De(player).Flor = true;

    public override void AddRecipes()
    {
        int almas = MedidoresConteudo.Item(Medidor.Almas, TipoMed.Pocao), fe = MedidoresConteudo.Item(Medidor.Fe, TipoMed.Pocao);
        if (almas <= 0 || fe <= 0) return;
        CreateRecipe().AddIngredient(ItemID.NaturesGift).AddIngredient(almas).AddIngredient(fe).AddTile(TileID.TinkerersWorkbench).Register();
    }
}

// cristal 2x2 nas cavernas: brilha, aparece no detector de tesouros e solta o item quando quebrado
[Autoload(false)]
public class CristalMedidor : ModTile
{
    readonly Medidor m;
    public CristalMedidor(Medidor medidor) => m = medidor;

    public override string Name => "CristalTile" + MedidoresConteudo.Sufixo(m);
    public override string Texture => "Ruptura/Common/Medidores/Arte/" + Name;

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileLavaDeath[Type] = false;
        Main.tileLighted[Type] = true;
        Main.tileSpelunker[Type] = true;
        Main.tileShine[Type] = 900;
        Main.tileShine2[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
        TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.addTile(Type);
        AddMapEntry(Med.Cor(m));
        DustType = DustID.RainbowMk2;
        HitSound = SoundID.Shatter;
        MineResist = 1.5f;
        try { RegisterItemDrop(MedidoresConteudo.Item(m, TipoMed.Cristal)); } catch (Exception) { }
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        Color c = Med.Cor(m);
        float k = 0.55f + 0.15f * (float)Math.Sin(Main.GameUpdateCount * 0.05f + i * 0.9f);
        r = c.R / 255f * k; g = c.G / 255f * k; b = c.B / 255f * k;
    }

    public override void NumDust(int i, int j, bool fail, ref int num) => num = fail ? 1 : 4;

    // põe o cristal direto nos blocos (canto de cima à esquerda em x0, y0)
    public static bool Colocar(int tipo, int x0, int y0)
    {
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
            {
                Tile t = Main.tile[x0 + i, y0 + j];
                if (t.HasTile || t.LiquidAmount > 0) return false;
            }
        for (int i = 0; i < 2; i++)
        {
            Tile chao = Main.tile[x0 + i, y0 + 2];
            if (!chao.HasTile || !Main.tileSolid[chao.TileType] || Main.tileSolidTop[chao.TileType] || chao.IsHalfBlock || chao.Slope != SlopeType.Solid) return false;
        }
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
            {
                Tile t = Main.tile[x0 + i, y0 + j];
                t.ClearTile();
                t.HasTile = true;
                t.TileType = (ushort)tipo;
                t.TileFrameX = (short)(i * 18);
                t.TileFrameY = (short)(j * 18);
            }
        return true;
    }
}

// Espalha os cristais uma vez por mundo (nos mundos novos e nos que já existiam), só em espaço vazio de caverna com chão.
public class MedidoresMundo : ModSystem
{
    bool feito;
    int espera;

    public override void ClearWorld() { feito = false; espera = 0; }
    public override void SaveWorldData(TagCompound tag) { if (feito) tag["cristaisMedidores"] = true; }
    public override void LoadWorldData(TagCompound tag) => feito = tag.ContainsKey("cristaisMedidores");

    public override void PostUpdateWorld()
    {
        if (feito || Main.netMode == NetmodeID.MultiplayerClient) return;
        if (++espera < 180) return;
        try { if (SubworldLoader.InSubworld || SubworldLoader.Traveling) return; }
        catch (Exception) { }
        feito = true;
        try { Espalhar(); }
        catch (Exception e) { Ruptura.Instance?.Logger.Error("Cristais dos medidores: " + e); }
    }

    static void Espalhar()
    {
        UnifiedRandom rng = Main.rand;
        float escala = Math.Clamp(Main.maxTilesX * (float)Main.maxTilesY / (4200f * 1200f), 0.6f, 8f);
        double topo = Main.worldSurface + 20, fundo = Main.UnderworldLayer - 30;
        if (fundo - topo < 80) return;
        // Fé mais perto da superfície, Feitiçaria no meio e Almas no fundo, com faixas que se cruzam
        (double de, double ate)[] faixa = { (0.45, 1.0), (0.2, 0.8), (0.0, 0.55) };
        for (int i = 0; i < Med.Total; i++)
        {
            int tipo = MedidoresConteudo.Tile((Medidor)i);
            if (tipo <= 0) continue;
            int alvo = (int)(28 * escala), feitos = 0;
            int y0 = (int)(topo + (fundo - topo) * faixa[i].de), y1 = (int)(topo + (fundo - topo) * faixa[i].ate);
            for (int tent = 0; tent < alvo * 400 && feitos < alvo; tent++)
            {
                int x = rng.Next(80, Main.maxTilesX - 80), y = rng.Next(y0, y1);
                if (Math.Abs(x - Main.spawnTileX) < 60 && y < Main.rockLayer) continue;
                // desce até achar o chão (no máximo 30 blocos)
                int k = 0;
                while (k < 30 && WorldGen.InWorld(x, y + 2, 20) && !Main.tile[x, y + 2].HasTile) { y++; k++; }
                if (!WorldGen.InWorld(x, y, 30)) continue;
                if (Main.wallHouse[Main.tile[x, y].WallType]) continue;
                if (CristalMedidor.Colocar(tipo, x, y)) feitos++;
            }
            Ruptura.Instance?.Logger.Info($"Cristais de {MedidoresConteudo.Sufixo((Medidor)i)}: {feitos}");
        }
    }
}
