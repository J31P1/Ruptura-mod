using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Ruptura.Common.Systems;

// Guarda quais chefes do Ruptura já foram derrotados e o modo de dificuldade do mundo,
// salva no mundo e sincroniza no multiplayer.
public class RupturaWorldSystem : ModSystem
{
    public static bool DownedFerromandibula, DownedCoro, DownedMae, DownedMariposa, DownedEscaravelho, DownedLuaRestaurada;
    public static int ModoDificuldade;   // 0 jogo base, 1 Modo Ruptura, 2 Modo Impossível

    // chefes da V2 em diante: guardados pelo nome da classe
    public static readonly HashSet<string> Derrotados = new();
    public static bool Derrotado(string chefe) => Derrotados.Contains(chefe);
    public static void Marcar(string chefe)
    {
        if (Derrotados.Add(chefe) && Main.netMode == Terraria.ID.NetmodeID.Server)
            NetMessage.SendData(Terraria.ID.MessageID.WorldData);
    }

    public override void ClearWorld()
    {
        DownedFerromandibula = DownedCoro = DownedMae = DownedMariposa = DownedEscaravelho = DownedLuaRestaurada = false;
        ModoDificuldade = 0;
        Derrotados.Clear();
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (DownedFerromandibula) tag["downedFerromandibula"] = true;
        if (DownedCoro) tag["downedCoro"] = true;
        if (DownedMae) tag["downedMae"] = true;
        if (DownedMariposa) tag["downedMariposa"] = true;
        if (DownedEscaravelho) tag["downedEscaravelho"] = true;
        if (DownedLuaRestaurada) tag["downedLuaRestaurada"] = true;
        if (ModoDificuldade != 0) tag["modo"] = ModoDificuldade;
        if (Derrotados.Count > 0) tag["derrotados"] = new List<string>(Derrotados);
    }

    public override void LoadWorldData(TagCompound tag)
    {
        DownedFerromandibula = tag.ContainsKey("downedFerromandibula");
        DownedCoro = tag.ContainsKey("downedCoro");
        DownedMae = tag.ContainsKey("downedMae");
        DownedMariposa = tag.ContainsKey("downedMariposa");
        DownedEscaravelho = tag.ContainsKey("downedEscaravelho");
        DownedLuaRestaurada = tag.ContainsKey("downedLuaRestaurada");
        ModoDificuldade = tag.ContainsKey("modo") ? tag.GetInt("modo") : 0;
        Derrotados.Clear();
        if (tag.ContainsKey("derrotados"))
            foreach (string c in tag.GetList<string>("derrotados")) Derrotados.Add(c);
    }

    public override void NetSend(BinaryWriter writer)
    {
        byte b = 0;
        if (DownedFerromandibula) b |= 1;
        if (DownedCoro) b |= 2;
        if (DownedMae) b |= 4;
        if (DownedMariposa) b |= 8;
        if (DownedEscaravelho) b |= 16;
        if (DownedLuaRestaurada) b |= 32;
        writer.Write(b);
        writer.Write((byte)ModoDificuldade);
        writer.Write((short)Derrotados.Count);
        foreach (string c in Derrotados) writer.Write(c);
    }

    public override void NetReceive(BinaryReader reader)
    {
        byte b = reader.ReadByte();
        DownedFerromandibula = (b & 1) != 0;
        DownedCoro = (b & 2) != 0;
        DownedMae = (b & 4) != 0;
        DownedMariposa = (b & 8) != 0;
        DownedEscaravelho = (b & 16) != 0;
        DownedLuaRestaurada = (b & 32) != 0;
        ModoDificuldade = reader.ReadByte();
        Derrotados.Clear();
        int n = reader.ReadInt16();
        for (int i = 0; i < n; i++) Derrotados.Add(reader.ReadString());
    }
}
