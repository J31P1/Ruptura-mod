using System.Collections.Generic;
using System.Linq;
using Ruptura.Content.Biomas;
using Ruptura.Content.NPCs.Chefes.FerreiroCego;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Common.Globals;

// Na Forja Sem Sol só aparecem os inimigos da própria Forja (o jogo base a trataria como caverna de lava comum).
public class ForjaSpawns : GlobalNPC
{
    public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
    {
        if (!BiomasV3.NaForja())
            return;
        spawnRate = spawnRate * 2 / 3;
        maxSpawns = maxSpawns * 4 / 3;
        if (NPC.AnyNPCs(ModContent.NPCType<FerreiroCego>()))
        {
            spawnRate *= 5;
            maxSpawns = 1;
        }
    }

    public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
    {
        if (!BiomasV3.NaForja())
            return;
        foreach (int k in pool.Keys.ToList())
            if (k < NPCID.Count)
                pool.Remove(k);
    }
}
