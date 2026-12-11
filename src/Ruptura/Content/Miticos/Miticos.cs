using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Miticos;

// Itens míticos: três por chefe, cada um com uma mecânica própria tirada da luta e da história do chefe.
// São instâncias de uma classe só (como os itens do catálogo); o que cada um faz está em Poderes.cs e os
// ataques deles em MiticoProj.cs, que reaproveita o ProjEfeito (nenhum tipo novo de projétil).
public enum Forma { Espada, Martelo, Arremesso, Cajado, Tomo, Arco, Canhao, Invocacao, Chicote, Ioio, Acessorio, Canal, Estocada }

public sealed class DefMitico
{
    public readonly string Id;          // M01A ... M28C
    public readonly int Num;            // chefe * 3 + letra
    public readonly Origem Origem;      // tema (cor, poeira, lacaio)
    public readonly string Chefe;       // nome da classe do chefe que solta
    public readonly Grupo Grupo;
    public readonly Forma Forma;
    public readonly int Estagio, Uso, Custo;
    public readonly float Fator, Recuo, Vel;

    public DefMitico(int chefe, int letra, Origem origem, string nomeChefe, int estagio, Grupo grupo, Forma forma, int uso, float fator,
        float recuo = 4f, float vel = 10f, int custo = 0)
    {
        Num = chefe * 3 + letra;
        Id = $"M{chefe + 1:00}{(char)('A' + letra)}";
        Origem = origem; Chefe = nomeChefe; Estagio = estagio; Grupo = grupo; Forma = forma; Uso = uso; Fator = fator;
        Recuo = recuo; Vel = vel; Custo = custo;
    }

    public int IndiceChefe => Num / 3;
    public Tema Tema => Tema.De(Origem);
    public Color Cor => Tema.Cor;
    public DamageClass Classe => ItemGerado.Classe(Grupo, Forma == Forma.Chicote ? Familia.Chicote : Familia.Nenhuma);

    // dano por segundo de referência de cada fase do jogo (o mesmo do catálogo), 35% acima por ser mítico
    static readonly int[] Dps = { 30, 34, 44, 54, 64, 74, 108, 138, 172, 208, 260, 330, 420, 820, 1000, 1250 };
    public int Dano => Math.Max(1, (int)(Dps[Math.Clamp(Estagio, 0, 15)] * 1.35f * Fator * Uso / 60f * ItemGerado.MultPosLua(Estagio)));
    // dano de um efeito do item (acessórios e golpes extras), em fração do dano por segundo da fase
    public int DanoBase(float fracao) => Math.Max(1, (int)(Dps[Math.Clamp(Estagio, 0, 15)] * 1.35f * fracao * ItemGerado.MultPosLua(Estagio)));

    public int Raridade => Estagio switch { <= 2 => ItemRarityID.Orange, <= 5 => ItemRarityID.LightRed, <= 7 => ItemRarityID.Pink, <= 9 => ItemRarityID.Yellow, <= 11 => ItemRarityID.Cyan, _ => ItemRarityID.Purple };
    public int Valor => Item.sellPrice(gold: Math.Max(1, Estagio * Estagio / 2));
}

public static class Miticos
{
    public const int Total = 84;
    public static readonly DefMitico[] Todos = Montar();
    static readonly Dictionary<string, List<int>> porChefe = new();
    static readonly List<ItemMitico> itens = new();

    static DefMitico[] Montar()
    {
        var l = new List<DefMitico>();
        int c = 0;
        void Chefe(Origem o, string nome, int est, params (Grupo g, Forma f, int uso, float fator, float recuo, float vel, int custo)[] tres)
        {
            for (int i = 0; i < tres.Length; i++)
                l.Add(new DefMitico(c, i, o, nome, est, tres[i].g, tres[i].f, tres[i].uso, tres[i].fator, tres[i].recuo, tres[i].vel, tres[i].custo));
            c++;
        }
        const Grupo La = Grupo.Ladino, Ne = Grupo.Necromante, Pa = Grupo.Paladino, Br = Grupo.Bruxo, Gu = Grupo.Guerreiro, Io = Grupo.Ioios,
            Ar = Grupo.Arqueiro, Ma = Grupo.Mago, In = Grupo.Invocador, Ge = Grupo.Gerais;
        //  1 Ferromandíbula: Mandíbula de Sucata, Broca do Fundo do Brejo, Carapaça Solta
        Chefe(Origem.Ferromandibula, "Ferromandibula", 1, (Pa, Forma.Martelo, 34, 1f, 7f, 0f, 0), (Gu, Forma.Canal, 10, 1.1f, 1f, 0f, 0), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0));
        //  2 Mariposa da Vela Morta: Vela que Não Apaga, Asa de Cera, Pó de Mariposa
        Chefe(Origem.MariposaDaVelaMorta, "MariposaDaVelaMorta", 1, (Ma, Forma.Cajado, 30, 0.7f, 2f, 9f, 6), (La, Forma.Arremesso, 24, 0.9f, 3f, 12f, 0), (In, Forma.Invocacao, 30, 0.55f, 2f, 0f, 10));
        //  3 Coro de Quartzo: Diapasão Partido, Nota Única, Coral de Cristal
        Chefe(Origem.CoroDeQuartzo, "CoroDeQuartzo", 2, (Ma, Forma.Cajado, 20, 0.75f, 2f, 11f, 5), (Ar, Forma.Arco, 22, 0.7f, 2f, 11f, 0), (Pa, Forma.Martelo, 30, 0.95f, 6f, 0f, 0));
        //  4 Escaravelho das Areias Tecidas: Novelo de Areia, Ovo-Bomba Tecido, Élitro Dourado
        Chefe(Origem.EscaravelhoDasAreias, "EscaravelhoDasAreias", 2, (In, Forma.Chicote, 30, 0.7f, 2f, 4f, 0), (La, Forma.Arremesso, 30, 0.7f, 4f, 10f, 0), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0));
        //  5 Mãe das Marés Paradas: Ampulheta de Maré, Pérola da Maré Parada, Onda Imóvel
        Chefe(Origem.MaeDasMaresParadas, "MaeDasMares", 3, (La, Forma.Arremesso, 16, 0.5f, 2f, 13f, 0), (Ma, Forma.Cajado, 40, 0.6f, 2f, 9f, 14), (Gu, Forma.Espada, 24, 0.7f, 5f, 0f, 0));
        //  6 A Lanterneira: Pavio Eterno, Lanterna dos Mortos, Capuz do Breu
        Chefe(Origem.Lanterneira, "Lanterneira", 4, (Br, Forma.Tomo, 28, 0.8f, 2f, 10f, 8), (Ne, Forma.Cajado, 26, 0.85f, 3f, 10f, 0), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0));
        //  7 O Sineiro Afogado: Badalo Invertido, Sino do Fundo, Eco Submerso
        Chefe(Origem.SineiroAfogado, "SineiroAfogado", 4, (In, Forma.Invocacao, 30, 0.6f, 3f, 0f, 10), (Pa, Forma.Martelo, 32, 0.75f, 8f, 0f, 0), (Ma, Forma.Cajado, 22, 0.6f, 3f, 9f, 6));
        //  8 A Matriarca da Geada Muda: Presa do Silêncio, Uivo Mudo, Manto da Geada Muda
        Chefe(Origem.MatriarcaDaGeada, "MatriarcaDaGeada", 4, (Gu, Forma.Espada, 26, 0.9f, 5f, 0f, 0), (Ar, Forma.Arco, 26, 0.75f, 2f, 12f, 0), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0));
        //  9 O Leviatã de Cordas: Arpão do Titereiro, Cruzeta de Marionete, Ioiô da Enguia
        Chefe(Origem.LeviataDeCordas, "LeviataDeCordas", 4, (Ar, Forma.Canhao, 30, 0.7f, 4f, 14f, 0), (In, Forma.Invocacao, 30, 0.6f, 2f, 0f, 10), (Io, Forma.Ioio, 25, 0.75f, 3f, 16f, 0));
        // 10 O Cavaleiro do Limiar: Juramento do Limiar, Chave da Passagem, Escudo do Último Guarda
        Chefe(Origem.CavaleiroDoLimiar, "CavaleiroDoLimiar", 5, (Pa, Forma.Espada, 28, 1f, 6f, 12f, 0), (La, Forma.Arremesso, 18, 0.6f, 2f, 13f, 0), (Gu, Forma.Martelo, 26, 0.85f, 8f, 0f, 0));
        // 11 A Rainha Espelho: Reflexo Verdadeiro, Rapieira de Dois Lados, Caco que Te Imita
        Chefe(Origem.RainhaEspelho, "RainhaEspelho", 6, (Ma, Forma.Cajado, 20, 0.6f, 2f, 12f, 7), (Gu, Forma.Espada, 16, 0.75f, 3f, 0f, 0), (In, Forma.Invocacao, 30, 0.5f, 2f, 0f, 10));
        // 12 O Carcereiro do Véu: Gaiola de Luz, Corrente do Carcereiro, Molho de Chaves
        Chefe(Origem.CarcereiroDoVeu, "CarcereiroDoVeu", 6, (Ma, Forma.Cajado, 34, 0.75f, 2f, 12f, 12), (Gu, Forma.Arremesso, 30, 0.95f, 7f, 14f, 0), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0));
        // 13 Hidra de Fuligem: Tríplice Goela, Pescoço Cortado, Coração de Fuligem
        Chefe(Origem.HidraDeFuligem, "HidraDeFuligem", 6, (Ma, Forma.Cajado, 24, 0.85f, 3f, 11f, 9), (Ne, Forma.Arremesso, 26, 0.85f, 4f, 13f, 0), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0));
        // 14 O Ferreiro Cego: Bigorna Viva, Olhos Dados ao Fogo, Martelo da Última Agulha
        Chefe(Origem.FerreiroCego, "FerreiroCego", 7, (Gu, Forma.Espada, 26, 0.7f, 6f, 13f, 0), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0), (Pa, Forma.Martelo, 34, 0.95f, 9f, 0f, 0));
        // 15 A Chaga Bifronte: Lâmina das Duas Chagas, Cetro Bifronte, Costura Malfeita
        Chefe(Origem.ChagaBifronte, "ChagaBifronte", 7, (Gu, Forma.Espada, 22, 0.75f, 5f, 0f, 0), (Br, Forma.Cajado, 24, 0.9f, 3f, 12f, 10), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0));
        // 16 Rainha Micélia: Esporo Mãe, Sopro de Micélio, Coroa de Memórias
        Chefe(Origem.RainhaMicelia, "RainhaMicelia", 8, (Ne, Forma.Cajado, 26, 0.8f, 2f, 11f, 0), (Ma, Forma.Tomo, 12, 0.55f, 1f, 7f, 5), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0));
        // 17 Arauto da Cicatriz: Pena da Cicatriz, Canto para o Outro Lado, Garra do Arauto
        Chefe(Origem.ArautoDaCicatriz, "ArautoDaCicatriz", 8, (Ar, Forma.Arco, 20, 0.7f, 2f, 13f, 0), (Ma, Forma.Cajado, 18, 0.8f, 2f, 12f, 7), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0));
        // 18 O Eclipse Vivo: Coroa do Sol Negro, Devora-Luz, Lâmina da Penumbra
        Chefe(Origem.EclipseVivo, "EclipseVivo", 8, (Ma, Forma.Canal, 20, 0.9f, 2f, 0f, 8), (Br, Forma.Cajado, 20, 0.85f, 2f, 12f, 8), (La, Forma.Arremesso, 24, 0.95f, 4f, 14f, 0));
        // 19 A Serpente de Vidro: Prisma Vivo, Presa Refratária, Escama de Cristal
        Chefe(Origem.SerpenteDeVidro, "SerpenteDeVidro", 8, (Ma, Forma.Cajado, 30, 0.85f, 2f, 12f, 12), (Gu, Forma.Espada, 24, 0.8f, 5f, 12f, 0), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0));
        // 20 Colosso Petrificado: Punho do Colosso, Runa do Peso, Lasca Rúnica
        Chefe(Origem.ColossoPetrificado, "ColossoPetrificado", 9, (Pa, Forma.Estocada, 24, 0.8f, 8f, 0f, 0), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0), (Ar, Forma.Canhao, 16, 0.6f, 2f, 15f, 0));
        // 21 O Almirante Afogado: Bordada Fantasma, Sabre da Abordagem, Diário de Bordo
        Chefe(Origem.AlmiranteAfogado, "AlmiranteAfogado", 9, (Ar, Forma.Canhao, 44, 0.95f, 6f, 13f, 0), (Gu, Forma.Espada, 20, 0.7f, 4f, 0f, 0), (In, Forma.Invocacao, 30, 0.9f, 4f, 0f, 20));
        // 22 A Engrenagem Primeva: Dente da Primeira Máquina, Mola Mestra, Coração que Gira Sozinho
        Chefe(Origem.EngrenagemPrimeva, "EngrenagemPrimeva", 10, (La, Forma.Arremesso, 30, 0.7f, 5f, 12f, 0), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0), (Ma, Forma.Cajado, 36, 0.7f, 2f, 0f, 20));
        // 23 A Estrela Devoradora: Estômago de Estrela, Fragmento Orbital, Cauda de Cometa
        Chefe(Origem.CicatrizCeleste, "EstrelaDevoradora", 11, (Ma, Forma.Cajado, 40, 0.8f, 2f, 10f, 18), (In, Forma.Invocacao, 30, 0.6f, 3f, 0f, 10), (La, Forma.Arremesso, 22, 1.1f, 4f, 16f, 0));
        // 24 Senhor da Lua Restaurado: Olho Verdadeiro, Mão que Agarra, Queda da Lua
        Chefe(Origem.SenhorDaLuaRestaurado, "SenhorDaLuaRestaurado", 12, (Ma, Forma.Canal, 6, 1f, 2f, 0f, 6), (In, Forma.Invocacao, 30, 0.65f, 4f, 0f, 10), (Gu, Forma.Espada, 20, 0.8f, 6f, 0f, 0));
        // 25 Os Fiandeiros: Tesoura da Irmã, Fuso do Irmão, Nó Gêmeo
        Chefe(Origem.Fiandeiros, "Fiandeiros", 13, (Gu, Forma.Espada, 14, 0.65f, 4f, 14f, 0), (Ma, Forma.Cajado, 18, 0.8f, 2f, 14f, 8), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0));
        // 26 O Juiz Sem Fio: Martelo do Veredito, Balança Sem Fio, Júri de Porcelana
        Chefe(Origem.TearVazio, "JuizSemFio", 13, (Pa, Forma.Martelo, 30, 0.75f, 9f, 0f, 0), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0), (In, Forma.Invocacao, 30, 0.7f, 3f, 0f, 10));
        // 27 A Tecelã Sem Rosto: Agulha da Tecelã, Máscara de Porcelana, Eco dos Derrotados
        Chefe(Origem.TeceloaSemRosto, "TeceloaSemRosto", 14, (Ge, Forma.Espada, 16, 0.6f, 4f, 0f, 0), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0), (In, Forma.Invocacao, 30, 0.7f, 3f, 0f, 10));
        // 28 O Primeiro Fio: Fio da Origem, O Nó, A Trama
        Chefe(Origem.PrimeiroFio, "PrimeiroFio", 15, (Gu, Forma.Espada, 18, 0.65f, 5f, 0f, 0), (Ma, Forma.Cajado, 26, 0.9f, 3f, 14f, 14), (Ge, Forma.Acessorio, 0, 0f, 0f, 0f, 0));
        return l.ToArray();
    }

    public static DefMitico Def(int num) => num >= 0 && num < Todos.Length ? Todos[num] : null;
    public static DefMitico DoItem(int itemType) => ItemLoader.GetItem(itemType) is ItemMitico m ? m.D : null;
    public static DefMitico DoItem(Item item) => !item.IsNull && item.ModItem is ItemMitico m ? m.D : null;
    public static int Tipo(int num) => num >= 0 && num < itens.Count ? itens[num].Type : 0;
    public static bool Segura(Player p, int num) => DoItem(p.HeldItem)?.Num == num;

    public static void Carregar(Mod mod)
    {
        itens.Clear();
        porChefe.Clear();
        foreach (DefMitico d in Todos)
        {
            var it = new ItemMitico(d);
            mod.AddContent(it);
            itens.Add(it);
        }
        mod.Logger.Info($"Itens míticos: {itens.Count}");
    }

    public static void Limpar()
    {
        itens.Clear();
        porChefe.Clear();
        Poderes.Limpar();
    }

    public static List<int> DoChefe(string classe)
    {
        if (porChefe.Count == 0)
            foreach (ItemMitico it in itens)
            {
                if (!porChefe.TryGetValue(it.D.Chefe, out var l)) porChefe[it.D.Chefe] = l = new List<int>();
                l.Add(it.Type);
            }
        return porChefe.TryGetValue(classe, out var r) ? r : null;
    }

    // chance de um mítico cair quando o chefe morre: sobe com a dificuldade do mundo
    public static float Chance => Escala.Modo == 2 ? 1f : Escala.Modo == 1 ? 0.6f : Main.expertMode || Main.masterMode ? 0.4f : 0.3f;
}

[Autoload(false)]
public class ItemMitico : ModItem
{
    public DefMitico D;

    public ItemMitico(DefMitico d) { D = d; }

    public override string Name => D.Id;
    public override string Texture => "Ruptura/Content/Miticos/Icones/" + D.Id;
    protected override bool CloneNewInstances => true;

    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        if (D.Forma == Forma.Ioio)
        {
            ItemID.Sets.Yoyo[Type] = true;
            ItemID.Sets.GamepadExtraRange[Type] = 15;
            ItemID.Sets.GamepadSmartQuickReach[Type] = true;
        }
        if (D.Forma is Forma.Cajado or Forma.Invocacao or Forma.Canal && D.Grupo != Grupo.Guerreiro)
            Item.staff[Type] = true;
        if (D.Forma == Forma.Invocacao) ItemID.Sets.StaffMinionSlotsRequired[Type] = D.Num == 62 ? 2 : 0;   // meio espaço: ver ProjServo.AbrirEspaco
        if (D.Forma == Forma.Invocacao)
        {
            ItemID.Sets.GamepadWholeScreenUseRange[Type] = true;
            ItemID.Sets.LockOnIgnoresCollision[Type] = true;
        }
    }

    public override void SetDefaults()
    {
        Item.width = Item.height = 32;
        Item.rare = D.Raridade;
        Item.value = D.Valor;
        Item.maxStack = 1;
        if (D.Forma == Forma.Acessorio)
        {
            Item.accessory = true;
            Poderes.DefesaDoAcessorio(D, Item);
            return;
        }
        int efeito = ModContent.ProjectileType<ProjEfeito>();
        if (D.Forma == Forma.Chicote)
        {
            Item.DefaultToWhip(ModContent.ProjectileType<ProjChicote>(), D.Dano, D.Recuo, D.Vel, D.Uso);
            Item.DamageType = DamageClass.SummonMeleeSpeed;
            Item.rare = D.Raridade;
            Item.value = D.Valor;
            return;
        }
        Item.damage = D.Dano;
        Item.DamageType = D.Classe;
        Item.useTime = Item.useAnimation = D.Uso;
        Item.knockBack = D.Recuo;
        Item.autoReuse = true;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.UseSound = SoundID.Item1;
        Item.shootSpeed = D.Vel;
        switch (D.Forma)
        {
            case Forma.Espada:
                Item.shootSpeed = 0f;
                break;
            case Forma.Martelo:
                Item.shootSpeed = 0f;
                Item.scale = 1.2f;
                Item.UseSound = SoundID.Item18;
                break;
            case Forma.Arremesso:
                Item.noMelee = true;
                Item.noUseGraphic = true;
                Item.shoot = ModContent.ProjectileType<ProjArremesso>();
                break;
            case Forma.Estocada:
                // usada como espada curta: o golpe sai na direção da mira e quem fere é o punho (modo do ProjEfeito)
                Item.useStyle = ItemUseStyleID.Rapier;
                Item.noMelee = true;
                Item.noUseGraphic = true;
                Item.shoot = efeito;
                Item.shootSpeed = 1f;
                break;
            case Forma.Cajado:
            case Forma.Tomo:
                Item.useStyle = ItemUseStyleID.Shoot;
                Item.noMelee = true;
                Item.shoot = efeito;
                if (D.Grupo is Grupo.Mago or Grupo.Invocador) Item.mana = Math.Max(1, D.Custo);
                Item.UseSound = D.Forma == Forma.Tomo ? SoundID.Item20 : SoundID.Item8;
                break;
            case Forma.Arco:
                Item.useStyle = ItemUseStyleID.Shoot;
                Item.noMelee = true;
                Item.useAmmo = AmmoID.Arrow;
                Item.shoot = ProjectileID.WoodenArrowFriendly;
                Item.UseSound = SoundID.Item5;
                break;
            case Forma.Canhao:
                Item.useStyle = ItemUseStyleID.Shoot;
                Item.noMelee = true;
                Item.shoot = efeito;
                Item.UseSound = SoundID.Item38;
                break;
            case Forma.Invocacao:
                Item.noMelee = true;
                Item.mana = Math.Max(1, D.Custo);
                Item.buffType = ModContent.BuffType<BuffServos>();
                Item.shoot = ModContent.ProjectileType<ProjServo>();
                Item.UseSound = SoundID.Item44;
                Item.autoReuse = false;
                break;
            case Forma.Ioio:
                Item.useStyle = ItemUseStyleID.Shoot;
                Item.channel = true;
                Item.noMelee = true;
                Item.noUseGraphic = true;
                Item.autoReuse = false;
                Item.shoot = ModContent.ProjectileType<ProjIoio>();
                Item.shootSpeed = 16f;
                break;
            case Forma.Canal:
                Item.useStyle = ItemUseStyleID.Shoot;
                Item.channel = true;
                Item.noMelee = true;
                Item.autoReuse = false;
                Item.shoot = efeito;
                Item.shootSpeed = 1f;
                if (D.Grupo == Grupo.Mago) Item.mana = Math.Max(1, D.Custo);
                Item.UseSound = SoundID.Item13;
                if (D.Grupo == Grupo.Guerreiro) Item.noUseGraphic = true;
                break;
        }
    }

    public override bool CanUseItem(Player player)
    {
        if (D.Forma == Forma.Acessorio) return false;
        if (D.Forma is Forma.Ioio or Forma.Canal && player.ownedProjectileCounts[Item.shoot] > 0 && Poderes.CanalAberto(player, D)) return false;
        if (!Poderes.PodeUsar(player, D)) return false;
        // 0.7.2: Bruxo paga com Feitiçaria e os cajados de Necromante com Almas
        if (D.Grupo == Grupo.Bruxo && D.Custo > 0)
            return player.GetModPlayer<global::Ruptura.Common.Players.PactoPlayer>().Pagar(D.Custo, D.Custo * 2.5f);
        int almas = CustoAlmas(D);
        if (almas > 0) return global::Ruptura.Common.Medidores.Med.De(player).Gastar(global::Ruptura.Common.Medidores.Medidor.Almas, almas);
        return true;
    }

    public static int CustoAlmas(DefMitico d) => d.Grupo == Grupo.Necromante && d.Forma is Forma.Cajado or Forma.Tomo or Forma.Canal ? 4 + d.Estagio / 2 : 0;

    public override void HoldItem(Player player) => Poderes.Segurar(player, D, Item);

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (D.Forma == Forma.Invocacao && D.Num != 62) ProjServo.AbrirEspaco(player, 0.5f);
        Poderes.Atirar(player, D, Item, source, position, velocity, type, damage, knockback);
        return false;
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        MiticosPlayer mp = player.GetModPlayer<MiticosPlayer>();
        mp.Equip[D.Num] = true;
        Poderes.Equipado(player, D, mp);
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        // o nome pulsa entre o dourado e a cor do chefe
        float k = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 3f);
        Color nome = Color.Lerp(new Color(255, 214, 110), Color.Lerp(D.Cor, Color.White, 0.35f), k);
        foreach (TooltipLine t in tooltips)
            if (t.Name == "ItemName" && t.Mod == "Terraria") t.OverrideColor = nome;
        // 0.7.2: custo nos medidores em estrela
        int almas = CustoAlmas(D);
        string custo = D.Grupo == Grupo.Bruxo && D.Custo > 0
            ? (Poderes.Pt ? $"Gasta {D.Custo} de Feitiçaria por uso" : $"Uses {D.Custo} Sorcery per use")
            : almas > 0 ? (Poderes.Pt ? $"Gasta {almas} de Almas por uso" : $"Uses {almas} Souls per use") : null;
        if (custo != null)
        {
            int onde = tooltips.FindIndex(t => t.Text != null && t.Text.Contains("[c/c8b48c:"));
            if (onde < 0) onde = tooltips.Count;
            tooltips.Insert(onde, new TooltipLine(Mod, "RupturaCusto", custo));
        }
        string extra = Poderes.LinhaViva(Main.LocalPlayer, D);
        if (extra != null)
        {
            int onde = tooltips.FindIndex(t => t.Text != null && t.Text.Contains("[c/9a9aa8:"));
            if (onde < 0) onde = tooltips.Count;
            tooltips.Insert(onde, new TooltipLine(Mod, "RupturaMitico", extra));
        }
    }

    // os três míticos de um chefe se transformam um no outro (A vira B, B vira C, C vira A) com o material do chefe
    public override void AddRecipes()
    {
        int origem = Miticos.Tipo(D.Num / 3 * 3 + (D.Num % 3 + 2) % 3);
        if (origem <= 0) return;
        Recipe r = CreateRecipe().AddIngredient(origem);
        int mat = Registro.MaterialDaOrigem(D.Origem);
        if (mat > 0)
        {
            if (Registro.GrupoDeMateriais(D.Origem, out RecipeGroup grupo)) r.AddRecipeGroup(grupo, 5);
            else r.AddIngredient(mat, 5);
        }
        r.AddTile(D.Estagio >= 6 ? TileID.MythrilAnvil : TileID.Anvils).Register();
    }
}
