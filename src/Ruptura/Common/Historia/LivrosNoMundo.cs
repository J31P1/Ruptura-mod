using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Ruptura.Content.Items.Cadernos;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Ruptura.Common.Historia;

// Onde os cadernos do Oren aparecem no mundo:
// 1) na geração do mapa, nos baús do jogo base, cada caderno no tipo de baú que combina com a época da história
//    (os do fim ficam nos baús mais difíceis: templo Lihzahrd, baús de bioma da Masmorra, baús do Submundo);
// 2) ao quebrar livros de estante (como o livro mágico Raio d'Água da Masmorra), com chance pequena.
//    Cada caderno sai da estante no máximo uma vez por mundo, para colocar e quebrar livros não virar fazenda.
public class LivrosNoMundo : ModSystem
{
    public static int DaEstante;   // bits dos cadernos que já saíram de estantes neste mundo

    // estilo do baú (Containers, quadro X / 36) -> cadernos que ele pode guardar
    static readonly Dictionary<int, int[]> PorBau = new()
    {
        [0] = new[] { 1, 2 },          // madeira: superfície e cavernas rasas
        [12] = new[] { 2 },            // madeira viva
        [15] = new[] { 3 },            // coberto de teia
        [1] = new[] { 3, 4, 5, 7 },    // ouro: cavernas
        [11] = new[] { 7 },            // gelo: a Matriarca
        [17] = new[] { 7, 4 },         // água: o Leviatã e a cidade afogada
        [13] = new[] { 8, 9, 12 },     // ilhas do céu: a Cicatriz e o Carcereiro
        [2] = new[] { 10, 11, 12 },    // ouro trancado da Masmorra: a Lanterneira e o nó
        [4] = new[] { 6, 10, 14 },     // sombra do Submundo: a Forja, a Parede, a agulha
        [8] = new[] { 17 },            // mogno: selva
        [10] = new[] { 17 },           // hera: selva
        [16] = new[] { 18, 17 },       // Lihzahrd: o templo e o guardião de pedra
        [23] = new[] { 13 }, [24] = new[] { 15 }, [25] = new[] { 16 },   // baús de bioma da Masmorra (depois da Plantera)
        [26] = new[] { 19 }, [27] = new[] { 20 },
    };

    // ordem de preferência para quem ficou sem baú do tipo certo
    static readonly int[] Reserva = { 1, 2, 0, 17, 13, 11 };

    public override void ClearWorld() => DaEstante = 0;

    public override void SaveWorldData(TagCompound tag)
    {
        if (DaEstante != 0) tag["livrosDaEstante"] = DaEstante;
    }

    public override void LoadWorldData(TagCompound tag) => DaEstante = tag.ContainsKey("livrosDaEstante") ? tag.GetInt("livrosDaEstante") : 0;

    static int Estilo(Chest c)
    {
        if (c.IsNull || !WorldGen.InWorld(c.x, c.y)) return -1;
        Tile t = Main.tile[c.x, c.y];
        if (!t.HasTile) return -1;
        if (t.TileType == TileID.Containers) return t.TileFrameX / 36;
        if (t.TileType == TileID.Containers2 && t.TileFrameX / 36 == 10) return 0;   // arenito do deserto conta como madeira
        return -1;
    }

    public static bool Guardar(Chest c, int tipo)
    {
        for (int s = 0; s < c.item.Length; s++)
        {
            if (c.item[s].IsAir)
            {
                c.item[s].SetDefaults(tipo);
                return true;
            }
            if (c.item[s].type == tipo) return true;
        }
        return false;
    }

    public override void PostWorldGen()
    {
        try { Distribuir(); }
        catch (Exception e) { Mod.Logger.Warn("Cadernos nos baús: " + e.Message); }
    }

    static void Distribuir()
    {
        var porEstilo = new Dictionary<int, List<Chest>>();
        for (int k = 0; k < Main.maxChests; k++)
        {
            Chest c = Main.chest[k];
            int e = Estilo(c);
            if (e < 0) continue;
            if (!porEstilo.TryGetValue(e, out var l)) porEstilo[e] = l = new List<Chest>();
            l.Add(c);
        }
        foreach (var l in porEstilo.Values)
            for (int i = l.Count - 1; i > 0; i--) { int j = WorldGen.genRand.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); }

        var usados = new HashSet<Chest>();
        var colocados = new int[Livros.Total + 1];
        // mundos maiores ganham mais cópias dos primeiros cadernos
        int copias = Main.maxTilesX > 6000 ? 3 : Main.maxTilesX > 5000 ? 2 : 1;

        foreach (var (estilo, livros) in PorBau)
        {
            if (!porEstilo.TryGetValue(estilo, out var baus)) continue;
            foreach (int n in livros)
            {
                int alvo = n <= 5 ? copias : 1;
                foreach (Chest c in baus)
                {
                    if (colocados[n] >= alvo) break;
                    if (usados.Contains(c)) continue;
                    if (Guardar(c, LivrosTipo.De(n))) { usados.Add(c); colocados[n]++; }
                }
            }
        }

        // quem não achou baú do tipo certo vai para qualquer baú que sobrou
        for (int n = 1; n <= Livros.Total; n++)
        {
            if (colocados[n] > 0) continue;
            foreach (int estilo in Reserva)
            {
                if (colocados[n] > 0 || !porEstilo.TryGetValue(estilo, out var baus)) continue;
                foreach (Chest c in baus)
                    if (!usados.Contains(c) && Guardar(c, LivrosTipo.De(n))) { usados.Add(c); colocados[n]++; break; }
            }
        }
    }

    // cadernos que a história já liberou: o mundo tem que ter chegado na época do caderno
    public static bool Liberado(int n)
    {
        if (n <= 5) return true;
        if (n <= 11) return NPC.downedBoss2 || NPC.downedBoss3;
        if (n <= 16) return Main.hardMode;
        return NPC.downedPlantBoss;
    }
}

// Livros de estante (o bloco Livros, o mesmo do Raio d'Água): chance de sair um caderno ainda não achado.
public class LivrosDaEstante : GlobalTile
{
    public const int Chance = 25;   // 1 em 25 (4%)

    public override void KillTile(int i, int j, int type, ref bool fail, ref bool effectOnly, ref bool noItem)
    {
        if (type != TileID.Books || fail || effectOnly || noItem) return;
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (!WorldGen.genRand.NextBool(Chance)) return;

        // prefere cadernos que o jogador mais perto ainda não leu
        Player p = Main.player[Player.FindClosest(new Vector2(i * 16, j * 16), 16, 16)];
        var leitor = p.active ? p.GetModPlayer<LeitorPlayer>() : null;
        var op = new List<int>();
        for (int n = 1; n <= Livros.Total; n++)
        {
            if ((LivrosNoMundo.DaEstante & (1 << (n - 1))) != 0 || !LivrosNoMundo.Liberado(n)) continue;
            if (leitor != null && leitor.JaLeu(n)) continue;
            op.Add(n);
        }
        if (op.Count == 0) return;
        int esc = op[WorldGen.genRand.Next(op.Count)];
        LivrosNoMundo.DaEstante |= 1 << (esc - 1);
        Item.NewItem(new EntitySource_TileBreak(i, j), new Rectangle(i * 16, j * 16, 16, 16), LivrosTipo.De(esc));
    }
}
