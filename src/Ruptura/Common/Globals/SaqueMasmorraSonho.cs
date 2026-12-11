using Ruptura.Content.Gerados;
using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Common.Globals;

// Itens da V2 de "Masmorra e Sonho": depois do Esqueletron, os monstros da Masmorra e do Sonho Afogado
// soltam a Prata Salobra e os materiais com que se fazem as armas e armaduras dessa origem.
public class SaqueMasmorraSonho : GlobalNPC
{
    public override void OnKill(NPC npc)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !NPC.downedBoss3) return;
        if (npc.friendly || npc.townNPC || npc.boss || npc.lifeMax <= 5 || npc.SpawnedFromStatue || npc.CountsAsACritter) return;
        bool sonho = false;
        try { sonho = SubworldLoader.IsActive<SonhoAfogado>(); } catch (System.Exception) { }
        Player p = Main.player[Player.FindClosest(npc.position, npc.width, npc.height)];
        if (!sonho && !p.ZoneDungeon) return;
        int minerio = Registro.ItemDaOrigem(Origem.MasmorraESonhoPreHardmodeTardio, Tipo.Minerio);
        int material = global::Ruptura.Content.NPCs.Chefes.SaqueCatalogo.MaterialSorteado(Origem.MasmorraESonhoPreHardmodeTardio);
        if (minerio > 0 && Main.rand.NextBool(5))
            Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, minerio, Main.rand.Next(2, 5));
        if (material > 0 && Main.rand.NextBool(6))
            Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, material, Main.rand.Next(1, 3));
        // 0.8.0k: os grimórios da Masmorra (e, no Sonho, também os do Sonho Afogado), cada um com a sua chance
        global::Ruptura.Content.NPCs.Chefes.SaqueCatalogo.SortearGrimorios(npc, Origem.MasmorraESonhoPreHardmodeTardio);
        if (sonho) global::Ruptura.Content.NPCs.Chefes.SaqueCatalogo.SortearGrimorios(npc, Origem.SonhoAfogado);
    }
}
