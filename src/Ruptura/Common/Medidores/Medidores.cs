using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Classes;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Ruptura.Common.Medidores;

// 0.7.2: medidores das três classes que usam magia, no lugar dos abates acumulados, da vida paga e da Fé só de aparar.
// Funcionam como a mana: começam com 20, cristais achados nas cavernas sobem de 20 em 20 até 160 e, depois do
// hardmode, frutas (feitas com a Fruta da Vida) sobem de 5 em 5 até 200, o teto da mana. Enchem sozinhos com o tempo,
// mais rápido quando não se gasta. As armas da classe gastam o medidor para atirar ou soltar o poder.
public enum Medidor { Almas, Feiticaria, Fe }

public static class Med
{
    public const int Total = 3;
    public const int Base = 20, PorCristal = 20, TetoCristais = 160, PorFruta = 5, Teto = 200, PorEstrela = 20;

    public static bool Pt => Terraria.Localization.Language.ActiveCulture.Name.StartsWith("pt");

    public static string Nome(Medidor m) => m switch
    {
        Medidor.Almas => Pt ? "Almas" : "Souls",
        Medidor.Feiticaria => Pt ? "Feitiçaria" : "Sorcery",
        _ => Pt ? "Fé" : "Faith",
    };

    // verde musgo, rosa e dourado claro
    public static Color Cor(Medidor m) => m switch
    {
        Medidor.Almas => new Color(128, 168, 74),
        Medidor.Feiticaria => new Color(246, 120, 204),
        _ => new Color(255, 226, 120),
    };

    public static Medidor? DaClasse(DamageClass c)
    {
        if (c == null) return null;
        if (c.CountsAsClass<NecromanteDamageClass>()) return Medidor.Almas;
        if (c.CountsAsClass<BruxoDamageClass>()) return Medidor.Feiticaria;
        if (c.CountsAsClass<PaladinoDamageClass>()) return Medidor.Fe;
        return null;
    }

    public static Medidor? DoGrupo(Grupo g) => g switch
    {
        Grupo.Necromante => Medidor.Almas,
        Grupo.Bruxo => Medidor.Feiticaria,
        Grupo.Paladino => Medidor.Fe,
        _ => null,
    };

    public static MedidoresPlayer De(Player p) => p.GetModPlayer<MedidoresPlayer>();
}

public class MedidoresPlayer : ModPlayer
{
    public readonly int[] MaxBase = { Med.Base, Med.Base, Med.Base };   // salvo no personagem: base + cristais + frutas
    public readonly int[] Extra = new int[Med.Total];                   // equipamento; zera a cada tick
    public readonly float[] Atual = new float[Med.Total];
    readonly int[] espera = new int[Med.Total];                         // ticks sem encher depois de gastar
    readonly int[] desdeGasto = new int[Med.Total];                     // quanto tempo sem gastar (acelera o encher)
    public readonly int[] UltimoUso = new int[Med.Total];               // para o desenho saber o que mostrar
    public readonly float[] RegenExtra = new float[Med.Total];          // equipamento: fração a mais de regeneração
    public int CdPocao;
    readonly bool[] avisar = new bool[Med.Total];                       // som de medidor cheio, como o da mana

    public int Max(Medidor m) => Math.Min(Med.Teto + 100, MaxBase[(int)m] + Extra[(int)m]);
    public int Valor(Medidor m) => (int)Atual[(int)m];
    public bool Cheio(Medidor m) => Atual[(int)m] >= Max(m) - 0.01f;
    public bool Tem(Medidor m, int custo) => Atual[(int)m] >= CustoReal(m, custo);

    // 0.8.0k: Flor Votiva (acessório), como a Flor de Mana: Almas e Fé custam 8% menos e, quando falta, ela toma
    // sozinha uma poção do medidor que está no inventário (respeita a espera de 5 s entre poções).
    public bool Flor;
    static bool DaFlor(Medidor m) => m != Medidor.Feiticaria;
    public int CustoReal(Medidor m, int custo) => Flor && DaFlor(m) && custo > 1 ? Math.Max(1, (int)(custo * 0.92f)) : custo;

    // bonus = gasto de oportunidade (Julgamento, poderes extras dos míticos): aí a flor só toma poção perto de inimigos
    public bool Gastar(Medidor m, int custo, bool bonus = false)
    {
        int i = (int)m;
        if (custo <= 0) return true;
        custo = CustoReal(m, custo);
        if (Atual[i] < custo && Flor && DaFlor(m) && (!bonus || EmCombate())) TomarPocao(m, custo);
        if (Atual[i] < custo) return false;
        Atual[i] -= custo;
        avisar[i] = true;
        espera[i] = 50;
        desdeGasto[i] = 0;
        UltimoUso[i] = (int)Main.GameUpdateCount;
        return true;
    }

    bool EmCombate()
    {
        foreach (NPC n in Main.ActiveNPCs)
            if (!n.friendly && n.lifeMax > 5 && !n.CountsAsACritter && n.Distance(Player.Center) < 1000f) return true;
        return false;
    }

    // a poção menor se ela cobre o que falta, senão a maior; se só houver uma delas, usa a que tiver
    void TomarPocao(Medidor m, int custo)
    {
        if (CdPocao > 0 || Player.whoAmI != Main.myPlayer) return;
        int menor = MedidoresConteudo.Item(m, TipoMed.Pocao), maior = MedidoresConteudo.Item(m, TipoMed.PocaoMaior);
        float falta = custo - Atual[(int)m];
        int a = falta > 100f ? maior : menor, b = falta > 100f ? menor : maior;
        int tomada = 0;
        if (a > 0 && Player.ConsumeItem(a)) tomada = a;
        else if (b > 0 && Player.ConsumeItem(b)) tomada = b;
        if (tomada == 0) return;
        int q = tomada == maior ? 200 : 100;
        Encher(m, q);
        CdPocao = 300;
        SoundEngine.PlaySound(SoundID.Item3, Player.Center);
        CombatText.NewText(Player.getRect(), Med.Cor(m), q, true);
        for (int k = 0; k < 10; k++)
        {
            Dust d = Dust.NewDustPerfect(Player.Center, DustID.RainbowMk2, Main.rand.NextVector2Circular(3f, 3f), 0, Med.Cor(m), 1f);
            d.noGravity = true;
        }
    }

    public void Encher(Medidor m, float q)
    {
        int i = (int)m;
        Atual[i] = Math.Min(Max(m), Atual[i] + q);
        UltimoUso[i] = (int)Main.GameUpdateCount;
    }

    public override void ResetEffects()
    {
        for (int i = 0; i < Med.Total; i++) { Extra[i] = 0; RegenExtra[i] = 0f; }
        Flor = false;
    }

    public override void OnEnterWorld()
    {
        for (int i = 0; i < Med.Total; i++) Atual[i] = Max((Medidor)i);
    }

    public override void OnRespawn()
    {
        for (int i = 0; i < Med.Total; i++) Atual[i] = Max((Medidor)i);
    }

    public override void PostUpdate()
    {
        if (CdPocao > 0) CdPocao--;
        for (int i = 0; i < Med.Total; i++)
        {
            int max = Max((Medidor)i);
            if (Atual[i] > max) Atual[i] = max;
            if (espera[i] > 0) { espera[i]--; continue; }
            desdeGasto[i]++;
            if (Atual[i] >= max) continue;
            // como a mana: devagar logo depois de gastar, mais rápido parado; cheio em uns 7 s sem gastar
            float k = 0.0011f + 0.00022f * Math.Min(desdeGasto[i] / 60f, 6f);
            if (Player.velocity.LengthSquared() < 0.1f) k *= 1.3f;
            Atual[i] = Math.Min(max, Atual[i] + max * k * (1f + RegenExtra[i]) + 0.02f);
            if (avisar[i] && Atual[i] >= max)
            {
                avisar[i] = false;
                if (Player.whoAmI == Main.myPlayer) Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MaxMana);
            }
        }
    }

    public override void SaveData(TagCompound tag)
    {
        tag["medMax"] = new List<int>(MaxBase);
    }

    public override void LoadData(TagCompound tag)
    {
        if (!tag.ContainsKey("medMax")) return;
        IList<int> l = tag.GetList<int>("medMax");
        for (int i = 0; i < Med.Total && i < l.Count; i++) MaxBase[i] = Math.Clamp(l[i], Med.Base, Med.Teto);
    }

    // cristal (até 160) e fruta (depois do hardmode, até 200)
    public bool PodeCristal(Medidor m) => MaxBase[(int)m] < Med.TetoCristais;
    public bool PodeFruta(Medidor m) => Main.hardMode && MaxBase[(int)m] >= Med.TetoCristais && MaxBase[(int)m] < Med.Teto;

    public void Aumentar(Medidor m, int q)
    {
        int i = (int)m;
        MaxBase[i] = Math.Min(Med.Teto, MaxBase[i] + q);
        Atual[i] = Math.Min(Max(m), Atual[i] + q);
        UltimoUso[i] = (int)Main.GameUpdateCount;
        if (Player.whoAmI == Main.myPlayer) CombatText.NewText(Player.getRect(), Med.Cor(m), q, true);
    }
}
