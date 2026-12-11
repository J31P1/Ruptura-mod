using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Content.Biomas;
using Ruptura.Content.Items.Tools;
using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace Ruptura.Content.Fendas;

// 0.8.0: as Fendas são a porta das dimensões. O jogador constrói uma Fenda (2x3), põe perto do ponto de ancoragem da
// dimensão e usa a chave nela uma vez para abrir. Aberta, ela flutua, puxa o ar em espiral e mostra a dimensão lá
// dentro; clicar nela leva até lá. Cada dimensão tem uma Fenda de volta no ponto de chegada.
//   Sonho Afogado: Chave do Poço, perto do Poço Afogado (Pântano de Ferrugem)
//   Forja Sem Sol: Brasa Eterna, perto da Bigorna Rachada, depois de um chefe mecânico
//   Tear Vazio:    Novelo do Véu, perto do Pedestal do Rasgo (ilha do meio do Tear), depois do Senhor da Lua
public enum Destino { Sonho, Forja, Tear }

public abstract class FendaBase : ModTile
{
    public const int Largura = 6, Altura = 6, Raio = 16;   // 0.8.0h: fissura flutuante, bem maior que a moldura antiga
    public abstract Destino Destino { get; }
    protected abstract Color Cor { get; }
    protected abstract string Fundo { get; }
    protected abstract int Poeira { get; }
    protected abstract int ItemDaFenda { get; }
    public abstract int Chave { get; }
    public override string Texture => "Ruptura/Content/Fendas/Fenda" + Destino;

    static Asset<Texture2D> brilho;

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileLavaDeath[Type] = false;
        Main.tileLighted[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2xX);
        // 0.8.0f: tudo explícito. No teste do celular a prévia ficava 3 blocos abaixo, enterrada no chão, e o toque não
        // colocava: a origem copiada do Style2xX não servia. Agora o ponto tocado é o bloco de baixo à esquerda,
        // apoiado no chão.
        TileObjectData.newTile.Width = Largura;
        TileObjectData.newTile.Height = Altura;
        TileObjectData.newTile.Origin = new Point16(0, Altura - 1);
        TileObjectData.newTile.CoordinateWidth = 16;
        TileObjectData.newTile.CoordinatePadding = 2;
        TileObjectData.newTile.CoordinateHeights = Alturas(Altura);
        // 0.8.0i: também pousa em cima do altar da mesma dimensão (o altar não é bloco sólido)
        TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide | AnchorType.AlternateTile, Largura, 0);
        TileObjectData.newTile.AnchorAlternateTiles = new[] { Altar };
        TileObjectData.newTile.UsesCustomCanPlace = true;
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.addTile(Type);
        AddMapEntry(Cor, CreateMapEntryName());
        DustType = Poeira;
        MineResist = 2f;
    }

    public static int[] Alturas(int n)
    {
        var a = new int[n];
        for (int k = 0; k < n; k++) a[k] = 16;
        return a;
    }

    // o drop é feito à mão em KillMultiTile: quebrar uma Fenda aberta devolve o item já ativado
    public override bool CanDrop(int i, int j) => false;

    public override void KillMultiTile(int i, int j, int frameX, int frameY)
    {
        var o = new Point16(i, j);
        bool aberta = FendasSystem.Abertas.Remove(o);
        int idx = Item.NewItem(new EntitySource_TileBreak(i, j), new Rectangle(i * 16, j * 16, Largura * 16, Altura * 16), ItemDaFenda);
        if (aberta && idx >= 0 && idx < Main.maxItems && Main.item[idx].inner.ModItem is FendaItemBase f)
            f.Ativada = true;
        if (Main.netMode == NetmodeID.Server && idx >= 0) NetMessage.SendData(MessageID.SyncItem, number: idx, number2: 1f);
    }

    // posta a partir de um item já ativado, a Fenda nasce aberta
    public override void PlaceInWorld(int i, int j, Item item)
    {
        if (item.ModItem is FendaItemBase f && f.Ativada)
            FendasSystem.Abrir(Origem(i, j));
    }

    public override bool CanExplode(int i, int j) => false;

    // canto de cima à esquerda da Fenda que contém (i, j)
    public static Point16 Origem(int i, int j)
    {
        Tile t = Main.tile[i, j];
        return new Point16(i - t.TileFrameX % (Largura * 18) / 18, j - t.TileFrameY / 18);
    }

    public bool NaDimensao()
    {
        try
        {
            return Destino switch
            {
                Destino.Sonho => SubworldLoader.IsActive<SonhoAfogado>(),
                Destino.Forja => SubworldLoader.IsActive<ForjaSemSol>(),
                _ => SubworldLoader.IsActive<TearDimensao>(),
            };
        }
        catch (Exception) { return false; }
    }

    static bool EmSubdimensao()
    {
        try { return SubworldLoader.InSubworld; }
        catch (Exception) { return false; }
    }

    // aberta: no mundo principal, se a chave já foi usada nela; numa dimensão, a Fenda de volta está sempre aberta
    public bool Aberta(Point16 o) => NaDimensao() || (!EmSubdimensao() && FendasSystem.Abertas.Contains(o));

    protected abstract int Ancora { get; }
    // 0.8.0i: o altar dourado da dimensão (templos do céu, ou fabricado) é o ponto de ancoragem novo
    protected abstract int Altar { get; }
    protected virtual bool Liberada => true;

    public bool PertoDaAncora(Point16 o)
    {
        int ancora = Ancora, altar = Altar;
        int cx = o.X + Largura / 2, cy = o.Y + Altura / 2;
        for (int x = cx - Raio; x <= cx + Raio; x++)
            for (int y = cy - Raio; y <= cy + Raio; y++)
                if (WorldGen.InWorld(x, y) && Main.tile[x, y].HasTile && (Main.tile[x, y].TileType == ancora || Main.tile[x, y].TileType == altar))
                    return true;
        return false;
    }

    protected abstract void Entrar();

    static void Falar(string chave, Color cor, params object[] args) =>
        Main.NewText(Language.GetTextValue("Mods.Ruptura.Efeitos." + chave, args), cor.R, cor.G, cor.B);

    public override void MouseOver(int i, int j)
    {
        Player p = Main.LocalPlayer;
        p.noThrow = 2;
        p.cursorItemIconEnabled = true;
        p.cursorItemIconID = Aberta(Origem(i, j)) ? ItemDaFenda : Chave;
    }

    // 0.8.0g: no celular o toque só interage com blocos que se dizem interativos
    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;

    // 0.8.0g: usar a chave (ou a Brasa, ou o Novelo) perto de uma Fenda faz o mesmo que tocar nela: no celular o toque
    // com a chave na mão usa o item em vez de interagir com o bloco. Procura primeiro a Fenda debaixo do dedo/cursor,
    // depois a mais perto do jogador.
    public static bool UsarPerto(Player p, int raio = 8)
    {
        Point m = Main.MouseWorld.ToTileCoordinates();
        if (WorldGen.InWorld(m.X, m.Y) && Main.tile[m.X, m.Y].HasTile && TileLoader.GetTile(Main.tile[m.X, m.Y].TileType) is FendaBase fm
            && Vector2.Distance(p.Center, new Vector2(m.X * 16 + 8, m.Y * 16 + 8)) < raio * 16f)
            return fm.RightClick(m.X, m.Y);
        int cx = (int)(p.Center.X / 16f), cy = (int)(p.Center.Y / 16f);
        int bx = -1, by = -1;
        float melhor = float.MaxValue;
        for (int x = cx - raio; x <= cx + raio; x++)
            for (int y = cy - raio; y <= cy + raio; y++)
            {
                if (!WorldGen.InWorld(x, y)) continue;
                Tile t = Main.tile[x, y];
                if (!t.HasTile || TileLoader.GetTile(t.TileType) is not FendaBase) continue;
                float d = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                if (d < melhor) { melhor = d; bx = x; by = y; }
            }
        if (bx < 0) return false;
        return TileLoader.GetTile(Main.tile[bx, by].TileType) is FendaBase f && f.RightClick(bx, by);
    }

    public override bool RightClick(int i, int j)
    {
        if (SubworldLoader.Traveling)
            return true;
        Point16 o = Origem(i, j);
        Vector2 centro = new(o.X * 16 + Largura * 8, o.Y * 16 + Altura * 8 + 6);
        if (NaDimensao())
        {
            SoundEngine.PlaySound(SoundID.Item8, centro);
            SubworldLoader.Exit();
            return true;
        }
        if (EmSubdimensao())
        {
            Falar("FendaLonge", Cor);
            return true;
        }
        if (!PertoDaAncora(o))
        {
            Falar("FendaAncora" + Destino, Cor);
            return true;
        }
        if (!Liberada)
        {
            Falar("FendaCedo" + Destino, Cor);
            return true;
        }
        if (!FendasSystem.Abertas.Contains(o))
        {
            Player p = Main.LocalPlayer;
            if (!p.ConsumeItem(Chave))
            {
                Falar("FendaChave", Cor, Lang.GetItemNameValue(Chave));
                return true;
            }
            FendasSystem.Abrir(o);
            SoundEngine.PlaySound(SoundID.Item117, centro);
            for (int k = 0; k < 40; k++)
            {
                Dust d = Dust.NewDustPerfect(centro, Poeira, Main.rand.NextVector2Circular(6f, 6f), 0, default, 1.6f);
                d.noGravity = true;
            }
            Falar("FendaAberta", Cor);
            return true;
        }
        SoundEngine.PlaySound(SoundID.Item8, centro);
        FendasSystem.Retorno = o;
        FendasSystem.RetornoPendente = true;
        Entrar();
        return true;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        bool aberta = Aberta(Origem(i, j));
        float p = (aberta ? 0.55f : 0.12f) * (0.85f + 0.15f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 2.1f));
        r = Cor.R / 255f * p; g = Cor.G / 255f * p; b = Cor.B / 255f * p;
    }

    // ar entrando em espiral, de até 12 blocos de distância
    public override void NearbyEffects(int i, int j, bool closer)
    {
        if (Main.dedServ || Main.gamePaused) return;
        Tile t = Main.tile[i, j];
        if (t.TileFrameX % (Largura * 18) != 0 || t.TileFrameY != 0 || !Aberta(new Point16(i, j)) || !Main.rand.NextBool(3)) return;
        Vector2 c = new(i * 16 + Largura * 8, j * 16 + Altura * 8 + 6);
        float ang = Main.rand.NextFloat(MathHelper.TwoPi), r = Main.rand.NextFloat(40f, Raio * 16f);
        Vector2 pos = c + new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang)) * r;
        Vector2 para = Vector2.Normalize(c - pos), lado = new(-para.Y, para.X);
        Dust d = Dust.NewDustPerfect(pos, Poeira, (para * 2.4f + lado * 1.8f) * (0.5f + r / (Raio * 16f)), 120, default, 1.1f);
        d.noGravity = true;
        d.fadeIn = 1.2f;
    }

    // 0.8.0i: a Fenda é só a fissura, flutuando no ar, animada com as folhas de 12 quadros do João (128x112 cada,
    // em coluna). Fechada ela respira pequena (quadros 1 a 5, devagar) e mais apagada; aberta passa pelos 12 quadros,
    // brilha e puxa o ar em espiral.
    public const int QuadroL = 128, QuadroA = 112, Quadros = 12;
    Asset<Texture2D> fissura;

    static int QuadroAtual(float tempo, bool aberta)
    {
        if (aberta)
            return (int)(tempo * 9f) % Quadros;
        int k = (int)(tempo * 5f) % 8;   // vai e volta: 0 1 2 3 4 3 2 1
        return k <= 4 ? k : 8 - k;
    }

    public override bool PreDraw(int i, int j, SpriteBatch sb)
    {
        Tile t = Main.tile[i, j];
        if (t.TileFrameX % (Largura * 18) != 0 || t.TileFrameY != 0)
            return false;   // a Fenda inteira é desenhada a partir do canto de cima à esquerda
        Point16 o = new(i, j);
        bool aberta = Aberta(o);
        float tempo = Main.GlobalTimeWrappedHourly + i * 0.37f;
        Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
        // flutua: sobe e desce num ciclo de 3 s (aberta, mais alto e mais rápido) e balança um pouco
        float boia = aberta ? (float)Math.Sin(tempo * MathHelper.TwoPi / 2.4f) * 5f : (float)Math.Sin(tempo * MathHelper.TwoPi / 3.5f) * 3f;
        float giro = (float)Math.Sin(tempo * 1.3f) * (aberta ? 0.05f : 0.03f);
        Vector2 canto = new Vector2(i * 16, j * 16) - Main.screenPosition + zero;
        // em cima do altar ela desce um pouco, para flutuar logo acima da coroa
        Tile embaixo = Main.tile[i, j + Altura];
        float altar = embaixo.HasTile && embaixo.TileType == Altar ? 24f : 0f;
        Vector2 centro = canto + new Vector2(Largura * 8f, Altura * 8f - 14f + boia + altar);
        Color cor = Cor;
        Color aditiva = new(cor.R, cor.G, cor.B, 0);

        brilho ??= ModContent.Request<Texture2D>("Ruptura/Content/NPCs/Chefes/Vfx/Brilho");
        fissura ??= ModContent.Request<Texture2D>("Ruptura/Content/Fendas/Fissura" + Destino);

        // aura que pulsa na cor da dimensão
        float pulso = 0.85f + 0.15f * (float)Math.Sin(tempo * 2.6f);
        if (brilho.IsLoaded)
        {
            Texture2D b = brilho.Value;
            float forca = aberta ? 0.6f : 0.2f;
            sb.Draw(b, centro, null, aditiva * forca, 0f, b.Size() / 2f, 1.8f * pulso, SpriteEffects.None, 0f);
            if (aberta)
                sb.Draw(b, centro, null, aditiva * 0.4f, -0.6f, b.Size() / 2f, new Vector2(1.6f, 0.45f) * pulso, SpriteEffects.None, 0f);
        }

        // a fissura: sempre bem visível (a luz do lugar só escurece um pouco), com um brilho somado por cima quando aberta
        if (fissura.IsLoaded)
        {
            Texture2D f = fissura.Value;
            int k = QuadroAtual(tempo, aberta);
            Rectangle quadro = new(0, k * QuadroA, QuadroL, QuadroA);
            Vector2 meio = new(QuadroL / 2f, QuadroA / 2f);
            Color luz = Lighting.GetColor(i + Largura / 2, j + Altura / 2);
            Color base_ = Color.Lerp(luz, Color.White, aberta ? 0.85f : 0.55f);
            float esc = aberta ? 1f : 0.9f;
            sb.Draw(f, centro, quadro, base_, giro, meio, esc, SpriteEffects.None, 0f);
            if (aberta)
            {
                Color soma = Color.White * (0.18f + 0.1f * (float)Math.Sin(tempo * 5f));
                soma.A = 0;
                sb.Draw(f, centro, quadro, soma, giro, meio, esc * 1.03f, SpriteEffects.None, 0f);
            }
        }

        // fiapos de luz entrando em espiral (até o centro)
        if (aberta && brilho.IsLoaded)
        {
            Texture2D b = brilho.Value;
            for (int n = 0; n < 14; n++)
            {
                float fase = (tempo * 0.35f + n / 14f) % 1f;
                float r = Raio * 16f * (1f - fase);
                float ang = n * 2.399f + fase * 7f;
                Vector2 p = centro + new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang) * 0.8f) * r;
                float a = (float)Math.Sin(fase * Math.PI) * 0.8f;
                sb.Draw(b, p, null, aditiva * a, 0f, b.Size() / 2f, 0.05f + 0.04f * fase, SpriteEffects.None, 0f);
            }
        }
        return false;
    }

    // põe a Fenda direto nos blocos, sem mexer no que está embaixo (em cima de um altar)
    public static void ColocarSobre(int tipo, int x0, int y0)
    {
        for (int x = 0; x < Largura; x++)
            for (int y = 0; y < Altura; y++)
            {
                Tile t = Main.tile[x0 + x, y0 + y];
                t.ClearTile();
                t.HasTile = true;
                t.TileType = (ushort)tipo;
                t.TileFrameX = (short)(x * 18);
                t.TileFrameY = (short)(y * 18);
                t.LiquidAmount = 0;
            }
    }

    // põe a Fenda direto nos blocos, com chão embaixo (usado nas chegadas das dimensões)
    public static void Colocar(int tipo, int x0, int y0, int chao)
    {
        for (int x = 0; x < Largura; x++)
        {
            for (int y = 0; y < Altura; y++)
            {
                Tile t = Main.tile[x0 + x, y0 + y];
                t.ClearTile();
                t.HasTile = true;
                t.TileType = (ushort)tipo;
                t.TileFrameX = (short)(x * 18);
                t.TileFrameY = (short)(y * 18);
                t.LiquidAmount = 0;
            }
            Tile baixo = Main.tile[x0 + x, y0 + Altura];
            if (!baixo.HasTile || !Main.tileSolid[baixo.TileType])
                baixo.ResetToType((ushort)chao);
        }
    }
}

public class FendaDoSonho : FendaBase
{
    public override Destino Destino => Destino.Sonho;
    protected override Color Cor => new(120, 170, 255);
    protected override string Fundo => "Ruptura/Content/Biomas/Fundos/PantanoSub";
    protected override int Poeira => DustID.BlueTorch;
    protected override int ItemDaFenda => ModContent.ItemType<FendaDoSonhoItem>();
    public override int Chave => ModContent.ItemType<ChaveDoPoco>();
    protected override int Ancora => ModContent.TileType<PocoAfogado>();
    protected override int Altar => ModContent.TileType<AltarDoSonho>();
    protected override void Entrar() => Dimensoes.Entrar<SonhoAfogado>();
}

public class FendaDaForja : FendaBase
{
    public override Destino Destino => Destino.Forja;
    protected override Color Cor => new(255, 140, 60);
    protected override string Fundo => "Ruptura/Content/Biomas/Fundos/Forja";
    protected override int Poeira => DustID.Torch;
    protected override int ItemDaFenda => ModContent.ItemType<FendaDaForjaItem>();
    public override int Chave => ModContent.ItemType<BrasaEterna>();
    protected override int Ancora => ModContent.TileType<BigornaRachada>();
    protected override int Altar => ModContent.TileType<AltarDaForja>();
    protected override bool Liberada => NPC.downedMechBossAny;
    protected override void Entrar() => Dimensoes.Entrar<ForjaSemSol>();
}

public class FendaDoTear : FendaBase
{
    public override Destino Destino => Destino.Tear;
    protected override Color Cor => new(255, 220, 140);
    protected override string Fundo => "Ruptura/Content/Biomas/Fundos/TearLonge";
    protected override int Poeira => DustID.GoldFlame;
    protected override int ItemDaFenda => ModContent.ItemType<FendaDoTearItem>();
    public override int Chave => ModContent.ItemType<NoveloDoVeu>();
    protected override int Ancora => ModContent.TileType<PedestalDoRasgo>();
    protected override int Altar => ModContent.TileType<AltarDoTear>();
    protected override bool Liberada => NPC.downedMoonlord;
    protected override void Entrar() => Dimensoes.Entrar<TearDimensao>();
}

// ---------------------------------------------------------------- pontos de ancoragem (inquebráveis, como a Bigorna)
public abstract class AncoraFenda : ModTile
{
    public const int Largura = 6, Altura = 4;
    protected abstract Color Cor { get; }
    protected abstract int Poeira { get; }
    protected abstract int Icone { get; }
    protected abstract Destino Destino { get; }
    public override string Texture => "Ruptura/Content/Fendas/" + Name;

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileLavaDeath[Type] = false;
        Main.tileLighted[Type] = true;
        Main.tileSpelunker[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x2);
        // 0.8.0h: o dobro do tamanho (6x4), arte nova em 3D
        TileObjectData.newTile.Width = Largura;
        TileObjectData.newTile.Height = Altura;
        TileObjectData.newTile.Origin = new Point16(Largura / 2, Altura - 1);
        TileObjectData.newTile.CoordinateWidth = 16;
        TileObjectData.newTile.CoordinatePadding = 2;
        TileObjectData.newTile.CoordinateHeights = FendaBase.Alturas(Altura);
        TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide, Largura, 0);
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.addTile(Type);
        AddMapEntry(Cor, CreateMapEntryName());
        DustType = Poeira;
        MinPick = 9999;
    }

    public override bool CanKillTile(int i, int j, ref bool blockDamaged) => false;
    public override bool CanExplode(int i, int j) => false;

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        float p = 0.35f + 0.1f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 2f + i);
        r = Cor.R / 255f * p; g = Cor.G / 255f * p; b = Cor.B / 255f * p;
    }

    public override void MouseOver(int i, int j)
    {
        Player p = Main.LocalPlayer;
        p.noThrow = 2;
        p.cursorItemIconEnabled = true;
        p.cursorItemIconID = Icone;
    }

    public override bool RightClick(int i, int j)
    {
        Main.NewText(Language.GetTextValue("Mods.Ruptura.Efeitos.Ancora" + Destino), Cor.R, Cor.G, Cor.B);
        return true;
    }

    public override void NearbyEffects(int i, int j, bool closer)
    {
        if (Main.dedServ || !closer || !Main.rand.NextBool(14) || Main.tile[i, j].TileFrameY != 0) return;
        Dust d = Dust.NewDustDirect(new Vector2(i * 16, j * 16 - 6), 16, 8, Poeira, 0f, -1f, 100, default, 1f);
        d.noGravity = true;
    }

    public static void Colocar(int tipo, int x0, int y0, int chao)
    {
        for (int x = 0; x < Largura; x++)
        {
            for (int y = 0; y < Altura; y++)
            {
                Tile t = Main.tile[x0 + x, y0 + y];
                t.ClearTile();
                t.HasTile = true;
                t.TileType = (ushort)tipo;
                t.TileFrameX = (short)(x * 18);
                t.TileFrameY = (short)(y * 18);
                t.LiquidAmount = 0;
            }
            Tile baixo = Main.tile[x0 + x, y0 + Altura];
            if (!baixo.HasTile || !Main.tileSolid[baixo.TileType])
                baixo.ResetToType((ushort)chao);
        }
    }
}

public class PocoAfogado : AncoraFenda
{
    protected override Color Cor => new(120, 170, 255);
    protected override int Poeira => DustID.BlueTorch;
    protected override int Icone => ModContent.ItemType<FendaDoSonhoItem>();
    protected override Destino Destino => Destino.Sonho;
}

public class PedestalDoRasgo : AncoraFenda
{
    protected override Color Cor => new(255, 220, 140);
    protected override int Poeira => DustID.GoldFlame;
    protected override int Icone => ModContent.ItemType<FendaDoTearItem>();
    protected override Destino Destino => Destino.Tear;
}

// ---------------------------------------------------------------- itens
public abstract class FendaItemBase : ModItem
{
    protected abstract int Bloco { get; }
    protected abstract int Raridade { get; }
    public override string Texture => "Ruptura/Content/Fendas/Fenda" + Nome + "Item";
    protected abstract string Nome { get; }

    public bool Ativada;

    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(Bloco);
        Item.width = 32;
        Item.height = 24;
        Item.maxStack = 1;   // uma por espaço: assim a ativada não se mistura com a nova
        Item.rare = Raridade;
        Item.value = Item.sellPrice(silver: 50);
    }

    public override void SaveData(TagCompound tag)
    {
        if (Ativada) tag["ativada"] = true;
    }

    public override void LoadData(TagCompound tag) => Ativada = tag.ContainsKey("ativada");

    public override void NetSend(BinaryWriter w) => w.Write(Ativada);
    public override void NetReceive(BinaryReader r) => Ativada = r.ReadBoolean();

    public override void ModifyTooltips(List<TooltipLine> linhas)
    {
        if (Ativada)
            linhas.Add(new TooltipLine(Mod, "Ativada", Language.GetTextValue("Mods.Ruptura.Efeitos.FendaAtivada")) { OverrideColor = new Color(255, 220, 140) });
    }
}

public class FendaDoSonhoItem : FendaItemBase
{
    protected override int Bloco => ModContent.TileType<FendaDoSonho>();
    protected override int Raridade => ItemRarityID.Blue;
    protected override string Nome => "Sonho";
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ModContent.ItemType<LamaEnferrujadaItem>(), 20)
        .AddIngredient(ModContent.ItemType<PedraAcidaItem>(), 10)
        .AddIngredient(ItemID.Glass, 5)
        .AddTile(TileID.WorkBenches)
        .Register();
}

public class FendaDaForjaItem : FendaItemBase
{
    protected override int Bloco => ModContent.TileType<FendaDaForja>();
    protected override int Raridade => ItemRarityID.LightRed;
    protected override string Nome => "Forja";
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.Obsidian, 20)
        .AddIngredient(ItemID.HellstoneBar, 5)
        .AddIngredient(ItemID.Glass, 5)
        .AddTile(TileID.Anvils)
        .Register();
}

public class FendaDoTearItem : FendaItemBase
{
    protected override int Bloco => ModContent.TileType<FendaDoTear>();
    protected override int Raridade => ItemRarityID.Red;
    protected override string Nome => "Tear";
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ModContent.ItemType<TecidoDoTearItem>(), 20)
        .AddIngredient(ModContent.ItemType<PedraDoTearItem>(), 10)
        .AddIngredient(ItemID.Glass, 5)
        .AddTile(TileID.LunarCraftingStation)
        .Register();
}

// chave da Forja: uma brasa que não apaga
public class BrasaEterna : ModItem
{
    public override bool CanUseItem(Player player) => !SubworldLoader.Traveling;
    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer && !FendaBase.UsarPerto(player))
            Main.NewText(Language.GetTextValue("Mods.Ruptura.Efeitos.FendaAncoraForja"), 255, 210, 140);
        return true;
    }
    public override string Texture => "Ruptura/Content/Fendas/BrasaEterna";
    public override void SetDefaults()
    {
        Item.width = Item.height = 22;
        Item.useTime = Item.useAnimation = 30;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.maxStack = 9999;
        Item.rare = ItemRarityID.Pink;
        Item.value = Item.sellPrice(gold: 1);
    }
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.HellstoneBar, 5)
        .AddIngredient(ItemID.SoulofNight, 3)
        .AddIngredient(ItemID.SoulofLight, 3)
        .AddTile(TileID.MythrilAnvil)
        .Register();
}

// chave do Tear: um novelo do fio que sobrou fora do Véu
public class NoveloDoVeu : ModItem
{
    public override bool CanUseItem(Player player) => !SubworldLoader.Traveling;
    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer && !FendaBase.UsarPerto(player))
            Main.NewText(Language.GetTextValue("Mods.Ruptura.Efeitos.FendaAncoraTear"), 255, 210, 140);
        return true;
    }
    public override string Texture => "Ruptura/Content/Fendas/NoveloDoVeu";
    public override void SetDefaults()
    {
        Item.width = Item.height = 22;
        Item.useTime = Item.useAnimation = 30;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.maxStack = 9999;
        Item.rare = ItemRarityID.Red;
        Item.value = Item.sellPrice(gold: 3);
    }
    public override void AddRecipes()
    {
        int fio = global::Ruptura.Content.Gerados.Registro.ItemDaOrigem(global::Ruptura.Content.Gerados.Origem.TearVazio, global::Ruptura.Content.Gerados.Tipo.Minerio);
        Recipe r = CreateRecipe();
        if (fio > 0) r.AddIngredient(fio, 8);
        else r.AddIngredient(ModContent.ItemType<TecidoDoTearItem>(), 15);
        r.AddIngredient(ItemID.LunarBar, 3).AddTile(TileID.LunarCraftingStation).Register();
    }
}

// ---------------------------------------------------------------- estado: Fendas abertas, âncoras postas
public class FendasSystem : ModSystem
{
    public static readonly HashSet<Point16> Abertas = new();
    public static bool PocoPosto, PedestalPosto;
    // a Fenda por onde o jogador entrou na dimensão: na volta ele aparece ao lado dela (jogo de um jogador)
    public static Point16 Retorno;
    public static bool RetornoPendente;
    static bool saidaConferida;

    public override void ClearWorld()
    {
        Abertas.Clear();
        PocoPosto = PedestalPosto = false;
        saidaConferida = false;
    }

    // (no multiplayer, o estado vai junto com os dados do mundo)
    public static void Abrir(Point16 o) => Abertas.Add(o);

    static bool EFenda(Point16 o) =>
        WorldGen.InWorld(o.X, o.Y) && Main.tile[o.X, o.Y].HasTile && TileLoader.GetTile(Main.tile[o.X, o.Y].TileType) is FendaBase;

    public override void SaveWorldData(TagCompound tag)
    {
        var xs = new List<int>();
        var ys = new List<int>();
        foreach (Point16 o in Abertas)
            if (EFenda(o)) { xs.Add(o.X); ys.Add(o.Y); }
        if (xs.Count > 0) { tag["fendasX"] = xs; tag["fendasY"] = ys; }
        if (PocoPosto) tag["pocoPosto"] = true;
        if (PedestalPosto) tag["pedestalPosto"] = true;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        Abertas.Clear();
        if (tag.ContainsKey("fendasX"))
        {
            IList<int> xs = tag.GetList<int>("fendasX"), ys = tag.GetList<int>("fendasY");
            for (int k = 0; k < Math.Min(xs.Count, ys.Count); k++)
                Abertas.Add(new Point16(xs[k], ys[k]));
        }
        PocoPosto = tag.ContainsKey("pocoPosto");
        PedestalPosto = tag.ContainsKey("pedestalPosto");
    }

    public override void NetSend(BinaryWriter w)
    {
        w.Write((ushort)Abertas.Count);
        foreach (Point16 o in Abertas) { w.Write(o.X); w.Write(o.Y); }
    }

    public override void NetReceive(BinaryReader r)
    {
        Abertas.Clear();
        int n = r.ReadUInt16();
        for (int k = 0; k < n; k++)
            Abertas.Add(new Point16(r.ReadInt16(), r.ReadInt16()));
    }

    static bool Subdimensao()
    {
        try { return SubworldLoader.InSubworld; }
        catch (Exception) { return false; }
    }

    public override void PostUpdateWorld()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        if (Subdimensao())
        {
            if (!saidaConferida)
            {
                saidaConferida = true;
                try { GarantirSaida(); } catch (Exception e) { Ruptura.Instance.Logger.Error("Fenda de volta: " + e); }
            }
            return;
        }
        if (!PocoPosto)
        {
            PocoPosto = true;
            try { ColocarPoco(); } catch (Exception e) { Ruptura.Instance.Logger.Error("Poço Afogado: " + e); }
        }
        if (!PedestalPosto && global::Ruptura.Common.Systems.TearVazioGenSystem.TearGerado)
        {
            PedestalPosto = true;
            try { ColocarPedestal(); } catch (Exception e) { Ruptura.Instance.Logger.Error("Pedestal do Rasgo: " + e); }
        }
    }

    static void Avisar(int x, int y, int w, int h)
    {
        if (!WorldGen.generatingWorldOnThisThread) WorldGen.RangeFrame(x - 1, y - 1, x + w + 1, y + h + 1);
        if (Main.netMode == NetmodeID.Server) NetMessage.SendTileSquare(-1, x - 1, y - 1, w + 2, h + 2);
    }

    // primeiro bloco sólido de cima para baixo na coluna, entre y0 e y1
    static int Chao(int x, int y0, int y1)
    {
        for (int y = Math.Max(10, y0); y < Math.Min(Main.maxTilesY - 10, y1); y++)
        {
            Tile t = Main.tile[x, y];
            if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType]) return y;
        }
        return -1;
    }

    // um trecho de 3 blocos de chão firme com 4 de ar livre em cima (sem nada de móveis ou árvores no caminho)
    static bool Livre(int x0, int chao, int largura, int altura = 4)
    {
        for (int x = x0; x < x0 + largura; x++)
        {
            if (!WorldGen.InWorld(x, chao, 20)) return false;
            Tile b = Main.tile[x, chao];
            if (!b.HasTile || !Main.tileSolid[b.TileType] || Main.tileSolidTop[b.TileType]) return false;
            for (int y = chao - altura; y < chao; y++)
            {
                Tile t = Main.tile[x, y];
                if (t.HasTile || t.LiquidAmount > 0) return false;
            }
        }
        return true;
    }

    // Poço Afogado: na superfície do Pântano de Ferrugem, perto do meio
    static void ColocarPoco()
    {
        int lama = ModContent.TileType<LamaEnferrujada>(), acida = ModContent.TileType<PedraAcida>(), chapa = ModContent.TileType<ChapaEnferrujada>();
        int topo = 40, fundo = (int)Main.worldSurface + 40;
        // acha a faixa de colunas com chão de pântano mais longa
        int melhorIni = -1, melhorLen = 0, ini = -1;
        for (int x = 60; x < Main.maxTilesX - 60; x++)
        {
            int y = Chao(x, topo, fundo);
            ushort tipo = y > 0 ? Main.tile[x, y].TileType : (ushort)0;
            bool pantano = y > 0 && (tipo == lama || tipo == acida || tipo == chapa);
            if (pantano) { if (ini < 0) ini = x; }
            else if (ini >= 0)
            {
                if (x - ini > melhorLen) { melhorLen = x - ini; melhorIni = ini; }
                ini = -1;
            }
        }
        int cx = melhorLen >= 6 ? melhorIni + melhorLen / 2 : Main.spawnTileX + 70;
        for (int d = 0; d < 200; d++)
        {
            int x = cx + (d % 2 == 0 ? d / 2 : -(d / 2 + 1));
            int chao = Chao(x, topo, fundo);
            if (chao < 0 || !Livre(x, chao, AncoraFenda.Largura, AncoraFenda.Altura + 1)) continue;
            AncoraFenda.Colocar(ModContent.TileType<PocoAfogado>(), x, chao - AncoraFenda.Altura, chapa);
            Avisar(x, chao - AncoraFenda.Altura, AncoraFenda.Largura, AncoraFenda.Altura + 1);
            Ruptura.Instance.Logger.Info($"Poço Afogado em {x},{chao - AncoraFenda.Altura}");
            return;
        }
        // nenhum lugar livre: abre um espaço no meio do pântano
        int c2 = Chao(cx, topo, fundo);
        if (c2 < 0) return;
        for (int x = cx - 1; x <= cx + AncoraFenda.Largura; x++)
            for (int y = c2 - AncoraFenda.Altura - 1; y < c2; y++)
            {
                Tile t = Main.tile[x, y];
                if (!t.HasTile || !Main.tileFrameImportant[t.TileType]) { t.HasTile = false; t.LiquidAmount = 0; }
            }
        AncoraFenda.Colocar(ModContent.TileType<PocoAfogado>(), cx, c2 - AncoraFenda.Altura, chapa);
        Avisar(cx - 1, c2 - AncoraFenda.Altura - 1, AncoraFenda.Largura + 2, AncoraFenda.Altura + 2);
    }

    // Pedestal do Rasgo: na ilha do meio do Tear, ao lado do Tribunal (o meio da porcelana)
    static void ColocarPedestal()
    {
        int porcelana = ModContent.TileType<PorcelanaDoTear>(), pedra = ModContent.TileType<PedraDoTear>();
        int y1 = (int)(Main.worldSurface * 0.6);
        long sx = 0, sy = 0, n = 0;
        for (int x = 40; x < Main.maxTilesX - 40; x++)
            for (int y = 40; y < y1; y++)
            {
                Tile t = Main.tile[x, y];
                if (t.HasTile && t.TileType == porcelana) { sx += x; sy += y; n++; }
            }
        if (n == 0) return;
        int px = (int)(sx / n), py = (int)(sy / n);
        // o mais perto do meio que fique fora do salão (pelo menos 20 blocos de distância)
        for (int d = 20; d < 120; d++)
            for (int lado = 1; lado >= -1; lado -= 2)
            {
                int x = px + lado * d;
                int chao = Chao(x, py - 40, py + 40);
                if (chao < 0 || !Livre(x, chao, AncoraFenda.Largura, AncoraFenda.Altura + 1)) continue;
                AncoraFenda.Colocar(ModContent.TileType<PedestalDoRasgo>(), x, chao - AncoraFenda.Altura, pedra);
                Avisar(x, chao - AncoraFenda.Altura, AncoraFenda.Largura, AncoraFenda.Altura + 1);
                Ruptura.Instance.Logger.Info($"Pedestal do Rasgo em {x},{chao - AncoraFenda.Altura}");
                return;
            }
    }

    // em cada dimensão, uma Fenda de volta ao lado do ponto de chegada (se ainda não houver uma por perto)
    static void GarantirSaida()
    {
        int tipo, chao;
        if (SubworldLoader.IsActive<SonhoAfogado>()) { tipo = ModContent.TileType<FendaDoSonho>(); chao = TileID.MushroomGrass; }
        else if (SubworldLoader.IsActive<ForjaSemSol>()) { tipo = ModContent.TileType<FendaDaForja>(); chao = ModContent.TileType<ChapaDeAco>(); }
        else if (SubworldLoader.IsActive<TearDimensao>()) { tipo = ModContent.TileType<FendaDoTear>(); chao = ModContent.TileType<PedraDoTear>(); }
        else return;
        int sx = Main.spawnTileX, sy = Main.spawnTileY;
        for (int x = sx - 30; x <= sx + 30; x++)
            for (int y = sy - 25; y <= sy + 25; y++)
                if (WorldGen.InWorld(x, y) && Main.tile[x, y].HasTile && Main.tile[x, y].TileType == tipo)
                    return;
        for (int d = FendaBase.Largura + 3; d < 50; d++)
            for (int lado = -1; lado <= 1; lado += 2)
            {
                int x = sx + lado * d;
                int c = Chao(x, sy - 15, sy + 30);
                if (c < 0 || !Livre(x, c, FendaBase.Largura, FendaBase.Altura + 1)) continue;
                FendaBase.Colocar(tipo, x, c - FendaBase.Altura, chao);
                Avisar(x, c - FendaBase.Altura, FendaBase.Largura, FendaBase.Altura + 1);
                return;
            }
    }
}

// na volta de uma dimensão, leva o jogador até a Fenda por onde ele entrou
public class FendasPlayer : ModPlayer
{
    public override void PostUpdate()
    {
        if (!FendasSystem.RetornoPendente || Player.whoAmI != Main.myPlayer || SubworldLoader.Traveling) return;
        bool dentro;
        try { dentro = SubworldLoader.InSubworld; } catch (Exception) { dentro = false; }
        if (dentro) return;
        FendasSystem.RetornoPendente = false;
        Point16 o = FendasSystem.Retorno;
        if (!WorldGen.InWorld(o.X, o.Y, 5) || !Main.tile[o.X, o.Y].HasTile || TileLoader.GetTile(Main.tile[o.X, o.Y].TileType) is not FendaBase) return;
        Vector2 pe = new((o.X + FendaBase.Largura + 1) * 16 + 8, (o.Y + FendaBase.Altura) * 16);
        Player.Teleport(new Vector2(pe.X - Player.width / 2f, pe.Y - Player.height), 1);
        Player.velocity = Vector2.Zero;
    }
}

// o Senhor da Lua deixa cair um Novelo do Véu (a chave da Fenda do Tear); ele também pode ser feito
public class FendasLootNPC : GlobalNPC
{
    public override void ModifyNPCLoot(NPC npc, NPCLoot loot)
    {
        if (npc.type == NPCID.MoonLordCore)
            loot.Add(Terraria.GameContent.ItemDropRules.ItemDropRule.Common(ModContent.ItemType<NoveloDoVeu>()));
    }
}
