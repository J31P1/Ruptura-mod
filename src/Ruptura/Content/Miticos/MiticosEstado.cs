using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Players;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Miticos;

// O que os míticos deixam nos inimigos: ferrugem, lentidão, marcas, elos. Também o saque dos míticos.
public class MiticosNPC : GlobalNPC
{
    public override bool InstancePerEntity => true;

    public int Ferrugem, FerrugemT;         // Broca: -1 de defesa por acúmulo
    public int Lento; public float LentoFrac;
    public int Amplia; public float AmpliaFrac;   // sofre mais dano
    public int SemDefesa;
    public int Chaves, ChavesT;             // Chave da Passagem
    public int Goelas, GoelasT;             // Tríplice Goela: bit por elemento
    public int Calor, CalorT;               // Martelo da Última Agulha
    public int ChagaA, ChagaB, SuturaCd;    // Lâmina das Duas Chagas
    public int BifA, BifB;                  // Cetro Bifronte
    public int Eclipse, EclipseT, Eclipsado, EclipseCd;
    public int Runas, RunasT, RunaDano;     // Lasca Rúnica
    public int FogoNegro, FogoNegroDps;
    public int Gaiola, Acumulado;
    public int Elo = -1, EloT;              // Corrente do Carcereiro
    public int Teia;                        // Fuso do Irmão
    public int MarcaServo;                  // Pó de Mariposa
    public bool Uivado;                     // Uivo Mudo: já levou o primeiro golpe

    public void Lentidao(int tempo, float frac)
    {
        if (frac >= LentoFrac || Lento <= 0) LentoFrac = frac;
        Lento = Math.Max(Lento, tempo);
    }

    public void Ampliar(int tempo, float frac)
    {
        if (frac >= AmpliaFrac || Amplia <= 0) AmpliaFrac = frac;
        Amplia = Math.Max(Amplia, tempo);
    }

    // multiplicador dos golpes diretos (os que não passam pelos ganchos de acerto)
    public float Mult(NPC npc)
    {
        float m = 1f;
        if (Amplia > 0) m *= 1f + AmpliaFrac;
        if (Eclipsado > 0) m *= npc.boss ? 1.5f : 2f;
        return m;
    }

    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        if (Ferrugem > 0) modifiers.Defense.Flat -= Ferrugem;
        if (SemDefesa > 0) modifiers.Defense *= 0f;
        if (Amplia > 0) modifiers.FinalDamage *= 1f + AmpliaFrac;
        if (Eclipsado > 0) modifiers.FinalDamage *= npc.boss ? 1.5f : 2f;
        Poderes.Entrando(npc, this, ref modifiers);
    }

    public override void ModifyHitByProjectile(NPC npc, Projectile projectile, ref NPC.HitModifiers modifiers)
    {
        if (MarcaServo > 0 && (projectile.minion || projectile.DamageType == DamageClass.Summon)) modifiers.SourceDamage *= 1.1f;
    }

    public override void UpdateLifeRegen(NPC npc, ref int damage)
    {
        if (FogoNegro <= 0) return;
        if (npc.lifeRegen > 0) npc.lifeRegen = 0;
        npc.lifeRegen -= FogoNegroDps * 2;
        damage = Math.Max(damage, Math.Max(1, FogoNegroDps / 4));
    }

    public override void PostAI(NPC npc)
    {
        if (Lento > 0)
        {
            Lento--;
            // anda menos: desfaz parte do passo deste tick (nos chefes, metade do efeito)
            npc.position -= npc.velocity * (npc.boss ? LentoFrac * 0.5f : LentoFrac);
            if (Main.rand.NextBool(12)) Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Cloud, 0, 0, 150, default, 0.8f).noGravity = true;
        }
        if (FerrugemT > 0 && --FerrugemT == 0) Ferrugem = 0;
        if (Ferrugem > 0 && Main.rand.NextBool(14)) Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Iron, 0, 1f, 120, default, 0.9f);
        if (Amplia > 0) Amplia--;
        if (SemDefesa > 0) SemDefesa--;
        if (ChavesT > 0 && --ChavesT == 0) Chaves = 0;
        if (GoelasT > 0 && --GoelasT == 0) Goelas = 0;
        if (CalorT > 0 && --CalorT == 0) Calor = 0;
        if (ChagaA > 0) ChagaA--;
        if (ChagaB > 0) ChagaB--;
        if (SuturaCd > 0) SuturaCd--;
        if (BifA > 0) BifA--;
        if (BifB > 0) BifB--;
        if (EclipseT > 0 && --EclipseT == 0) Eclipse = 0;
        if (EclipseCd > 0) EclipseCd--;
        if (Eclipsado > 0)
        {
            Eclipsado--;
            if (Main.rand.NextBool(3)) Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Shadowflame, 0, -1f, 100, default, 1.1f).noGravity = true;
        }
        if (RunasT > 0 && --RunasT == 0) { Runas = 0; RunaDano = 0; }
        if (FogoNegro > 0)
        {
            FogoNegro--;
            if (Main.rand.NextBool(3))
                Vfx.Soltar(Vfx.PChama, npc.Center + Main.rand.NextVector2Circular(npc.width * 0.4f, npc.height * 0.4f), new Vector2(0f, -1.4f), Vfx.Fuligem, 16f, 16, -0.3f, 0.94f);
        }
        if (Gaiola > 0 && --Gaiola == 0) Acumulado = 0;
        if (EloT > 0 && --EloT == 0) Elo = -1;
        if (Teia > 0) Teia--;
        if (MarcaServo > 0)
        {
            MarcaServo--;
            if (Main.rand.NextBool(10)) Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Torch, 0, -0.6f, 140, default, 0.7f).noGravity = true;
        }
    }

    // Saque: cada chefe do mod pode soltar um dos seus três míticos, direto no chão (fora da bolsa), em qualquer dificuldade.
    public override void OnKill(NPC npc)
    {
        Poderes.Morreu(npc, this);
        if (Main.netMode == NetmodeID.MultiplayerClient || !npc.boss || npc.ModNPC == null) return;
        global::Ruptura.Content.Cajados.Cajados.Soltar(npc);
        var lista = Miticos.DoChefe(npc.ModNPC.Name);
        if (lista == null || lista.Count == 0) return;
        if (Main.rand.NextFloat() >= Miticos.Chance) return;
        int tipo = lista[Main.rand.Next(lista.Count)];
        int i = Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, tipo);
        if (Main.netMode == NetmodeID.Server && i >= 0) NetMessage.SendData(MessageID.SyncItem, number: i);
    }
}

// O que os míticos guardam no jogador: contadores, recargas e os acessórios equipados.
public class MiticosPlayer : ModPlayer
{
    public readonly bool[] Equip = new bool[Miticos.Total];

    public int Pecas, PlacasT;                       // Mandíbula de Sucata
    public int SoltaT, SoltaCd;                      // Carapaça Solta
    public int GolpesCoral, GolpesSino, Toque;       // Coral de Cristal, Sino do Fundo
    public int Estalos; public bool OvoPronto;       // Novelo de Areia
    public int ParadoT; public bool Enraizado;       // Élitro Dourado
    public int NotaAlvo = -1, NotaPilha, NotaT;      // Nota Única
    public int PresaCd, Deslize, DeslizeDir;         // Presa do Silêncio
    public int LobosCd;                              // Uivo Mudo
    public int SemAtacar; public bool MantoPronto;   // Manto da Geada Muda
    public int Cordas, CordasCont;                   // Arpão do Titereiro
    public int JuraT; public bool JuraGolpe;         // Juramento do Limiar
    public int Bloqueios, BashCarga;                 // Escudo do Último Guarda
    public int TirosEspelho;                         // Reflexo Verdadeiro
    public int MolhoHits, ChavesMolho, MolhoT;       // Molho de Chaves
    public int Goela;                                // Tríplice Goela
    public int Forja, ForjaHits, ForjaSem;           // Bigorna Viva
    public int OlhosConta;                           // Olhos Dados ao Fogo
    public bool ChagaAlterna;                        // Lâmina das Duas Chagas
    public int UltimoAlvo = -1, UltimoAlvoT;         // Costura Malfeita
    public readonly HashSet<int> Memorias = new();   // Coroa de Memórias
    public int Flechas; public bool NotaAlterna;     // Pena da Cicatriz, Canto para o Outro Lado
    public int PenaCd, BrasaCd, CobraCd, TripCd;
    public int PunhoHits;                            // Punho do Colosso
    public int Investida, SocosNoAr; public Vector2 InvestidaDir;
    public int RunaCd, RunaDevolver;                 // Runa do Peso
    public int Bordadas;                             // Bordada Fantasma
    public float Mola;                               // Mola Mestra
    public int LuaHits;                              // Queda da Lua
    public int NoGemeoT;                             // Nó Gêmeo
    public int Veredito, VereditoGolpe = -1; public bool VereditoCurou;   // Martelo do Veredito
    public int MascaraCd;                            // Máscara de Porcelana
    public bool EscamaDardo;
    public bool Atacou;                              // começou um uso de item neste tick
    public int Batida;                               // tique do último uso (Diapasão)

    int animAnterior;
    uint ultimoAtaque;

    public int TamanhoPunho => PunhoHits >= 12 ? 3 : PunhoHits >= 5 ? 2 : 1;

    public override void ResetEffects()
    {
        Array.Clear(Equip, 0, Equip.Length);
        Cordas = CordasCont;
        CordasCont = 0;
    }

    public override void UpdateDead()
    {
        Pecas = PlacasT = SoltaT = Toque = ParadoT = NotaPilha = Deslize = JuraT = Bloqueios = MolhoT = MolhoHits = ChavesMolho = 0;
        Forja = ForjaHits = PunhoHits = LuaHits = NoGemeoT = RunaDevolver = Investida = SocosNoAr = 0;
        Mola = 0f;
        Enraizado = MantoPronto = JuraGolpe = OvoPronto = false;
        UltimoAlvo = -1;
        Memorias.Clear();   // a Coroa de Memórias esquece tudo quando você morre
    }

    public override void PostUpdateEquips()
    {
        Player p = Player;
        int n = Miticos.DoItem(p.HeldItem)?.Num ?? -1;
        if (PlacasT > 0) p.statDefense += 8;
        if (SoltaT > 0) { p.moveSpeed += 0.25f; p.GetDamage(DamageClass.Generic) += 0.10f; p.statDefense -= 6; }
        if (Toque > 0) p.statDefense += 5;
        if (MolhoT > 0) { p.GetDamage(DamageClass.Generic) += 0.15f; p.statDefense += 10; }
        if (NoGemeoT > 0) { p.GetDamage(DamageClass.Generic) += 0.20f; p.GetAttackSpeed(DamageClass.Generic) += 0.20f; }
        switch (n)
        {
            case 24: if (Cordas > 0) p.GetDamage(DamageClass.Generic) += 0.10f * Math.Min(3, Cordas); break;
            case 27: if (p.velocity.LengthSquared() < 0.05f) p.statDefense += 10; break;
            case 29: p.endurance += 0.15f; break;
            case 39: p.GetDamage(DamageClass.Melee) += 0.08f * Forja; break;
            case 53: if (!Main.dayTime || Main.eclipse) p.GetDamage(DamageClass.Generic) += 0.25f; break;
            case 57: p.GetDamage(DamageClass.Generic) += TamanhoPunho == 3 ? 0.30f : TamanhoPunho == 2 ? 0.15f : 0f; break;
        }
        if (Equip[76] || Equip[83]) Poderes.IgualarClasses(p, Equip[83]);
    }

    // Punho do Colosso: cada soco puxa o corpo na direção da mira
    public void Investir(Vector2 dir)
    {
        Investida = 9;
        InvestidaDir = dir;
        if (Player.velocity.Y != 0f) SocosNoAr++;
    }

    public override void PreUpdateMovement()
    {
        if (Player.velocity.Y == 0f && Investida <= 0) SocosNoAr = 0;
        if (Investida > 0)
        {
            // é velocidade comum do jogador: parede, chão e teto seguram a investida como seguram qualquer passo
            Investida--;
            float forca = Investida >= 4 ? 1f : (Investida + 1) / 5f;
            Vector2 v = InvestidaDir * 11.5f * forca;
            Player.velocity.X = v.X;
            if (InvestidaDir.Y < -0.15f) Player.velocity.Y = v.Y * Math.Max(0.3f, 1f - 0.25f * Math.Max(0, SocosNoAr - 1));   // subir no ar perde força a cada soco
            else if (InvestidaDir.Y > 0.15f) Player.velocity.Y = Math.Max(Player.velocity.Y, v.Y);
            else Player.velocity.Y = Math.Min(Player.velocity.Y, 1f);
            if (Main.rand.NextBool(2))
                Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.Stone, -v.X * 0.2f, -v.Y * 0.2f, 120, default, 1.1f).noGravity = true;
        }
        if (Deslize <= 0) return;
        // Presa do Silêncio: investida reta e, no fim, o deslize de quem pisa no gelo
        Deslize--;
        float k = Deslize >= 14 ? 1f : MathF.Pow(Deslize / 14f, 0.7f);
        Player.velocity.X = DeslizeDir * 13f * k;
        if (Deslize >= 14) Player.velocity.Y = Math.Min(Player.velocity.Y, 1f);
        if (Main.rand.NextBool(2))
            Dust.NewDustDirect(Player.BottomLeft - new Vector2(0, 6), Player.width, 6, DustID.IceTorch, -DeslizeDir * 2f, -0.5f, 120, default, 1.1f).noGravity = true;
    }

    public override void PostUpdate()
    {
        Player p = Player;
        int anim = p.itemAnimation;
        uint agora = Main.GameUpdateCount;
        Atacou = anim > 0 && (animAnterior == 0 || anim > animAnterior) && agora - ultimoAtaque >= 8;
        animAnterior = anim;
        DefMitico seg = Miticos.DoItem(p.HeldItem);
        if (Atacou)
        {
            ultimoAtaque = agora;
            if (seg != null && p.whoAmI == Main.myPlayer && seg.Forma is Forma.Espada or Forma.Martelo) Poderes.Golpeou(p, seg, this);
        }
        SemAtacar = anim > 0 ? 0 : SemAtacar + 1;
        if (JuraGolpe && anim <= 1) JuraGolpe = false;
        if (VereditoGolpe >= 0 && anim <= 1) VereditoGolpe = -1;

        if (PlacasT > 0) PlacasT--;
        if (SoltaT > 0) SoltaT--;
        if (SoltaCd > 0) SoltaCd--;
        if (Toque > 0) Toque--;
        if (PresaCd > 0) PresaCd--;
        if (LobosCd > 0) LobosCd--;
        if (JuraT > 0) JuraT--;
        if (MolhoT > 0) MolhoT--;
        if (UltimoAlvoT > 0 && --UltimoAlvoT == 0) UltimoAlvo = -1;
        if (PenaCd > 0) PenaCd--;
        if (BrasaCd > 0) BrasaCd--;
        if (CobraCd > 0) CobraCd--;
        if (TripCd > 0) TripCd--;
        if (RunaCd > 0) RunaCd--;
        if (NoGemeoT > 0) NoGemeoT--;
        if (MascaraCd > 0) MascaraCd--;
        if (NotaT > 0 && --NotaT == 0) { NotaPilha = 0; NotaAlvo = -1; }
        if (Forja > 0 && ++ForjaSem > 600) { Forja--; ForjaHits = 0; ForjaSem = 0; }

        // Runa do Peso: a metade do golpe pesado volta logo depois de ele ser sofrido
        if (RunaDevolver > 0)
        {
            if (!p.dead) p.Heal(RunaDevolver);
            RunaDevolver = 0;
        }
        Poderes.Tique(p, this, seg);
    }

    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) =>
        Poderes.Acertou(Player, this, Miticos.DoItem(item)?.Num ?? -1, default, target, hit, damageDone);

    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) =>
        Poderes.Acertou(Player, this, proj.GetGlobalProjectile<GeradosProjetil>().Mitico, proj, target, hit, damageDone);

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        EscamaDardo = false;
        if (!Equip[56]) return;
        PlayerDeathReason fonte = modifiers.DamageSource;
        if (fonte.IsNull || fonte._sourceProjectileLocalIndex < 0 || Main.rand.NextFloat() >= 0.2f) return;
        // Escama de Cristal: o projétil se refrata na escama
        modifiers.FinalDamage *= 0.5f;
        EscamaDardo = true;
    }

    public override void OnHurt(Player.HurtInfo info) => Poderes.Ferido(Player, this, info);

    public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref PlayerDeathReason damageSource)
    {
        Player p = Player;
        if (RunaDevolver > 0)
        {
            // o golpe pesado que mataria foi cortado pela metade pela Runa do Peso
            p.statLife = Math.Min(p.statLifeMax2, RunaDevolver);
            RunaDevolver = 0;
            p.SetImmuneTimeForAllTypes(60);
            playSound = genDust = false;
            return false;
        }
        if (Equip[79] && MascaraCd <= 0)
        {
            // Máscara de Porcelana: a máscara racha no lugar de quem a usa
            MascaraCd = 10800;
            p.statLife = 1;
            p.SetImmuneTimeForAllTypes(180);
            SoundEngine.PlaySound(SoundID.Shatter, p.Center);
            Vfx.Estouro(p.Center, new Color(235, 235, 255), 70f, 18);
            Vfx.Choque(p.Center, new Color(235, 235, 255), 160f, 24, 2);
            playSound = genDust = false;
            return false;
        }
        return true;
    }
}
