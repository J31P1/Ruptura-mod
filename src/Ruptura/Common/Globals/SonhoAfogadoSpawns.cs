using System.Collections.Generic;
using Ruptura.Content.NPCs.Ferromandibula;
using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Common.Globals;

// Tabela de spawn própria do Sonho Afogado. Sem ela o jogo trata a dimensão como bioma de cogumelo comum
// e solta qualquer monstro do bioma, até de hardmode.
public class SonhoAfogadoSpawns : GlobalNPC
{
    public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
    {
        if (!SubworldLoader.IsActive<SonhoAfogado>())
            return;
        spawnRate = spawnRate * 3 / 2;
        maxSpawns = System.Math.Max(2, maxSpawns * 2 / 3);
        // Durante a luta contra a Ferromandíbula, quase nada além dela.
        if (NPC.AnyNPCs(ModContent.NPCType<Ferromandibula>()))
        {
            spawnRate *= 4;
            maxSpawns = 1;
        }
    }

    public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
    {
        if (!SubworldLoader.IsActive<SonhoAfogado>())
            return;
        // tira só os do jogo base (os do Sonho entram pelo SpawnChance de cada um) e deixa alguns de cogumelo, raros
        foreach (int k in System.Linq.Enumerable.ToList(pool.Keys))
            if (k < NPCID.Count)
                pool.Remove(k);
        if (spawnInfo.Water)
        {
            pool[NPCID.BlueJellyfish] = 0.25f;
            return;
        }
        pool[NPCID.ZombieMushroom] = 0.3f;
        pool[NPCID.SporeBat] = 0.2f;
        pool[NPCID.GlowingSnail] = 0.1f;
    }
}
