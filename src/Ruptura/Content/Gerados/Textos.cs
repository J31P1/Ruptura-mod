using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Ruptura.Content.Gerados;

// Linhas de descrição escritas na hora a partir do que o item faz de verdade (família, segundo efeito, bônus com os
// números certos). O texto gerado só citava o primeiro efeito; aqui a descrição acompanha o código.
public static class Textos
{
    public static bool Pt => Language.ActiveCulture.Name.StartsWith("pt");
    static string T(string pt, string en) => Pt ? pt : en;

    static readonly (string pt, string en)[] gatilho =
    {
        ("Ao acertar", "On hit"), ("Ao matar", "On kill"), ("No acerto crítico", "On critical hit"), ("A cada 5 golpes", "Every 5 hits"),
        ("Ao tomar dano", "When hurt"), ("Ao aparar (ou em metade das vezes que tomar dano)", "On parry (or half the times you are hurt)"),
        ("Com o uso contínuo", "While held in use"), ("Parado", "Standing still"), ("Correndo", "While running"), ("No ar", "In midair"),
        ("Na água", "In water"), ("À noite", "At night"), ("Com pouca vida", "At low life"), ("Com a barra da classe cheia", "With the class bar full"),
        ("Perto do alvo", "Near the target"), ("Longe do alvo", "Far from the target"), ("No primeiro golpe em cada inimigo", "On the first hit on each enemy"),
        ("Logo depois de trocar de arma", "Right after switching weapons"), ("Depois de beber uma poção", "After drinking a potion"),
        ("Depois de um pulo duplo", "After a double jump"), ("Contra chefes", "Against bosses"),
        ("Com 3 ou mais inimigos por perto", "With 3 or more enemies nearby"), ("Uma vez a cada 10 s", "Once every 10 s"),
        ("Depois de pegar um item", "After picking up an item"), ("Na chuva ou num evento", "In rain or during an event"),
    };

    static readonly (string pt, string en)[] efeito =
    {
        ("o golpe ricocheteia num inimigo próximo", "the hit ricochets to a nearby enemy"),
        ("o golpe ignora parte da defesa", "the hit ignores some defense"),
        ("o golpe se divide em 3 estilhaços", "the hit splits into 3 shards"),
        ("causa uma pequena explosão", "causes a small explosion"),
        ("uma corrente salta para até 3 inimigos", "a current jumps to up to 3 enemies"),
        ("marca o alvo, que leva 15% mais dano por 5 s", "marks the target to take 15% more damage for 5 s"),
        ("abre uma fenda que puxa os inimigos", "opens a rift that pulls enemies in"),
        ("para o tempo dos inimigos em volta", "stops time for nearby enemies"),
        ("um projétil sobe do chão até o alvo", "a projectile rises from the ground to the target"),
        ("o alvo fica cego e confuso", "the target is blinded and confused"),
        ("acende a área e revela os inimigos", "lights up the area and reveals enemies"),
        ("o golpe ecoa meio segundo depois", "the hit echoes half a second later"),
        ("o chão em volta fere os inimigos por 3 s", "the ground around hurts enemies for 3 s"),
        ("pode transformar um inimigo fraco em coelho", "may turn a weak enemy into a bunny"),
        ("pode fazer brotar ervas", "may sprout herbs"),
        ("ergue uma coluna de luz que fere", "raises a pillar of light that hurts"),
        ("cria um estilhaço que orbita e fere quem encosta", "creates an orbiting shard that hurts on touch"),
        ("chama um lacaio por 5 s", "calls a minion for 5 s"),
        ("rouba um pouco de vida", "steals a little life"),
        ("dá +6 de defesa por 3 s", "grants +6 defense for 3 s"),
        ("troca de lugar com o alvo", "swaps places with the target"),
        ("deixa o alvo lento", "slows the target"),
        ("envenena o alvo", "poisons the target"),
        ("queima o alvo", "burns the target"),
        ("congela o alvo", "freezes the target"),
        ("empurra o alvo com força", "knocks the target back hard"),
        ("puxa o alvo para perto", "pulls the target closer"),
        ("faz chover 3 estilhaços", "makes 3 shards rain down"),
        ("um clone repete o golpe", "a clone repeats the hit"),
        ("você corre 20% mais rápido por 3 s", "you move 20% faster for 3 s"),
        ("você ataca 15% mais rápido por 3 s", "you attack 15% faster for 3 s"),
        ("solta uma onda de choque no chão", "releases a shockwave on the ground"),
        ("solta uma lâmina que volta", "releases a returning blade"),
        ("você deixa um rastro que fere por 2 s", "you leave a harmful trail for 2 s"),
        ("deixa uma marca que explode 1 s depois", "leaves a mark that explodes 1 s later"),
        ("cura você e os aliados próximos", "heals you and nearby allies"),
        ("tira as melhorias do alvo e dá +8% de dano por 3 s", "strips the target's buffs and grants +8% damage for 3 s"),
        ("um projétil teleguiado atravessa paredes até o alvo", "a homing projectile passes through walls to the target"),
        ("solta um bumerangue", "throws a boomerang"),
        ("solta um tiro carregado extra", "fires an extra charged shot"),
    };


    // ------------------------------------------------------------------ 0.7.2: linha de poder reescrita
    // A linha "gatilho, efeito" do hjson foi escrita quando tudo saía no acerto. Na 0.7.2 armas e acessórios soltam o
    // poder ao atacar (só matar, crítico e primeiro golpe pedem acerto), então a linha é trocada na hora por esta,
    // que diz o que acontece, com os tamanhos medidos em players (régua em Regua.cs).
    static readonly (string pt, string en)[] gatilhoUso =
    {
        ("{0}", "{0}"), ("Ao matar", "On kill"), ("No acerto crítico", "On critical hit"), ("", ""),
        ("Ao tomar dano", "When hurt"), ("Ao aparar (ou em metade das vezes que tomar dano)", "On parry (or half the times you are hurt)"),
        ("{0} depois de 1 s usando sem parar", "{0} after 1 s of continuous use"), ("{0} parado", "{0} while standing still"),
        ("{0} correndo", "{0} while running"), ("{0} no ar", "{0} in midair"), ("{0} na água", "{0} in water"), ("{0} à noite", "{0} at night"),
        ("{0} com menos de um terço da vida", "{0} below a third of your life"), ("{0} com a barra da classe cheia", "{0} with the class bar full"),
        ("{0} a até 4 players do alvo", "{0} within 4 players of the target"), ("{0} a mais de 11 players do alvo", "{0} more than 11 players from the target"),
        ("No primeiro golpe em cada inimigo", "On the first hit on each enemy"), ("{0} até 3 s depois de trocar de arma", "{0} within 3 s of switching weapons"),
        ("{0} até 10 s depois de beber uma poção", "{0} within 10 s of drinking a potion"), ("{0} até 2 s depois de um pulo duplo", "{0} within 2 s of a double jump"),
        ("{0} um chefe", "{0}, if the target is a boss"), ("{0} com 3 ou mais inimigos a até 10 players", "{0} with 3 or more enemies within 10 players"),
        ("{0}, uma vez a cada 10 s", "{0}, once every 10 s"), ("{0} até 5 s depois de pegar um item", "{0} within 5 s of picking up an item"),
        ("{0} na chuva ou num evento", "{0} in rain or during an event"),
    };

    static readonly (string pt, string en)[] efeitoUso =
    {
        ("um tiro teleguiado salta do alvo para outro inimigo a até 14 players", "a homing shot leaps from the target to another enemy up to 14 players away"),
        ("uma lança de luz vai de você até o alvo e fere ignorando metade da defesa dele", "a spear of light flies from you to the target and hurts it ignoring half its defense"),
        ("3 estilhaços se espalham a partir do alvo", "3 shards burst out from the target"),
        ("uma explosão de 8 players de largura estoura no alvo", "an 8-player-wide explosion bursts on the target"),
        ("uma corrente elétrica salta por até 4 inimigos a até 14 players do alvo", "an electric current jumps through up to 4 enemies within 14 players of the target"),
        ("marca o alvo, que leva 15% mais dano por 5 s", "marks the target to take 15% more damage for 5 s"),
        ("abre uma fenda no alvo que puxa os inimigos a até 14 players", "opens a rift on the target that pulls in enemies within 14 players"),
        ("para o tempo dos inimigos a até 10 players do alvo por 1 s (chefes, por um terço de segundo)", "stops time for enemies within 10 players of the target for 1 s (bosses, a third of a second)"),
        ("um projétil grande sobe do chão até o alvo, atravessando os inimigos", "a large projectile rises from the ground to the target, piercing enemies"),
        ("o alvo fica cego e confuso por 2,5 s", "the target is blinded and confused for 2.5 s"),
        ("acende uma luz de 14 players no alvo; os inimigos dentro dela levam 15% mais dano por 2 s", "lights a 14-player glow on the target; enemies inside take 15% more damage for 2 s"),
        ("meio segundo depois, o alvo leva metade do dano de novo", "half a second later, the target takes half the damage again"),
        ("o chão embaixo do alvo fere os inimigos numa faixa de 10 players por 3 s", "the ground under the target hurts enemies in a 10-player strip for 3 s"),
        ("1 chance em 6 de transformar o alvo em coelho, se ele tiver até 150 de vida", "1 in 6 chance to turn the target into a bunny if it has up to 150 life"),
        ("1 chance em 4 de brotar uma erva no alvo", "1 in 4 chance to sprout an herb at the target"),
        ("ergue entre você e o alvo uma barreira de 6 players de altura que fere quem encosta por 3 s", "raises a 6-player-tall barrier between you and the target that hurts on touch for 3 s"),
        ("cria um estilhaço que orbita você por 6 s e fere quem encosta (até 10 ao mesmo tempo)", "creates a shard that orbits you for 6 s and hurts on touch (up to 10 at once)"),
        ("chama um lacaio que luta por você por 5 s", "calls a minion that fights for you for 5 s"),
        ("rouba até 6 de vida do alvo", "steals up to 6 life from the target"),
        ("dá +6 de defesa por 3 s", "grants +6 defense for 3 s"),
        ("troca de lugar com o alvo, se ele for pequeno e não for chefe", "swaps places with the target if it is small and not a boss"),
        ("deixa o alvo lento por 3 s", "slows the target for 3 s"),
        ("envenena o alvo por 4 s", "poisons the target for 4 s"),
        ("queima o alvo por 4 s", "burns the target for 4 s"),
        ("congela o alvo por meio segundo e deixa queimadura de gelo por 3 s", "freezes the target for half a second and leaves frostburn for 3 s"),
        ("empurra o alvo para longe de você com força", "knocks the target away from you hard"),
        ("puxa o alvo para perto de você", "pulls the target toward you"),
        ("faz chover 5 estilhaços sobre o alvo", "makes 5 shards rain onto the target"),
        ("um clone sombrio repete o golpe no alvo com 60% do dano", "a shadow clone repeats the hit on the target for 60% damage"),
        ("você corre 20% mais rápido por 3 s", "you move 20% faster for 3 s"),
        ("você ataca 15% mais rápido por 3 s", "you attack 15% faster for 3 s"),
        ("duas ondas de choque correm pelo chão a partir do alvo, uma para cada lado", "two shockwaves run along the ground from the target, one each way"),
        ("lança no alvo uma lâmina que atravessa os inimigos e volta", "throws a blade at the target that pierces enemies and returns"),
        ("você deixa um rastro que fere por 2 s", "you leave a harmful trail for 2 s"),
        ("deixa no alvo uma marca que explode 1 s depois com 80% do dano", "leaves a mark on the target that explodes 1 s later for 80% damage"),
        ("cura você e os aliados a até 14 players", "heals you and allies within 14 players"),
        ("tira as melhorias do alvo e dá +8% de dano por 3 s", "strips the target's buffs and grants +8% damage for 3 s"),
        ("lança um tiro teleguiado que atravessa paredes até o alvo", "fires a homing shot that passes through walls to the target"),
        ("lança um bumerangue no alvo", "throws a boomerang at the target"),
        ("lança um tiro carregado grande no alvo", "fires a large charged shot at the target"),
    };

    static bool EhFerramenta(DefItem d) => d.Tipo is Tipo.Picareta or Tipo.Machado or Tipo.Martelo or Tipo.Broca;

    public static string LinhaPoder(DefItem d)
    {
        int g = (int)d.Gatilho, e = (int)d.Efeito;
        if (g < 0 || e < 0 || g >= gatilhoUso.Length || e >= efeitoUso.Length) return null;
        bool ferramenta = EhFerramenta(d);
        string verbo = ferramenta ? T("Ao acertar", "On hit") : T("Ao atacar", "When you attack");
        string gt = g == 3 ? (ferramenta ? T("A cada 3 golpes", "Every 3 hits") : T("A cada 3 ataques", "Every 3 attacks"))
            : string.Format(T(gatilhoUso[g].pt, gatilhoUso[g].en), verbo);
        string s = gt + ", " + T(efeitoUso[e].pt, efeitoUso[e].en);
        int e2 = (int)d.Efeito2;
        if (e2 >= 0 && e2 < efeitoUso.Length) s += T("; além disso, ", "; also, ") + T(efeitoUso[e2].pt, efeitoUso[e2].en);
        return s;
    }

    // troca, na lista do jogo, a linha antiga de poder e a linha "Assinatura" pelas novas
    public static void TrocarLinhas(Mod mod, DefItem d, List<TooltipLine> tooltips)
    {
        int g = (int)d.Gatilho;
        if (g >= 0 && g < gatilho.Length && (d.Tipo is Tipo.Arma or Tipo.Acessorio || EhFerramenta(d)))
        {
            string nova = LinhaPoder(d);
            if (nova != null)
            {
                string a = gatilho[g].pt + ", ", b = gatilho[g].en + ", ";
                int i = tooltips.FindIndex(t => t.Text != null && (t.Text.StartsWith(a) || t.Text.StartsWith(b)));
                if (i >= 0) tooltips[i].Text = nova;
                else
                {
                    int onde = tooltips.FindIndex(t => t.Text != null && t.Text.Contains("[c/9a9aa8:"));
                    tooltips.Insert(onde < 0 ? tooltips.Count : onde, new TooltipLine(mod, "RupturaPoder", nova));
                }
                if (!EhFerramenta(d) && Motor.PorUso(d.Gatilho))
                {
                    int j = tooltips.FindIndex(t => t.Text == nova);
                    if (j >= 0) tooltips.Insert(j + 1, new TooltipLine(mod, "RupturaAlvo",
                        T("Alvo do poder: o inimigo mais perto do cursor (sem inimigo, o poder sai no cursor)", "Power target: the enemy nearest the cursor (with no enemy, it happens at the cursor)")));
                }
            }
        }
        if (d.Nivel >= 2 && d.Tipo == Tipo.Arma)
        {
            int k = tooltips.FindIndex(t => t.Text == "Assinatura" || t.Text == "Signature");
            int el = (int)Gerados.Estilo.ElementoDe(d.Origem);
            string ass = T("Assinatura: a cada 4 usos (no máximo um a cada 2,5 s), ", "Signature: every 4 uses (at most once every 2.5 s), ")
                + (Pt ? Motor.AssinaturaPt[el] : Motor.AssinaturaEn[el]) + T(", no tamanho dos ataques do chefe", ", at the size of the boss's attacks");
            if (k >= 0) tooltips[k].Text = ass;
        }
    }

    // número em players com uma casa (vírgula em português)
    static string Pl(float x)
    {
        string s = (MathF.Round(x * 10f) / 10f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        return Pt ? s.Replace('.', ',') : s;
    }

    static string Min(string s) => string.IsNullOrEmpty(s) || s[0] == '+' ? s : char.ToLowerInvariant(s[0]) + s.Substring(1);
    static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
    static string SemPancada(string s) { int i = s.IndexOf(": "); return i >= 0 ? s.Substring(i + 2) : s; }

    // 0.7.2: combo de movimentos e finalizador de cada arma de golpe
    static readonly string[][] finalPt =
    {
        new[] { "lança uma onda de corte gigante", "lança 3 ondas de corte em leque", "faz chover 5 ondas de corte 7 players à frente", "abre uma fissura que corre na direção da mira, estourando pelo caminho" },
        new[] { "lança uma onda de corte enorme que atravessa tudo", "abre uma fissura que corre na direção da mira", "estoura 3 explosões em linha na direção da mira", "chama um raio à frente e solta duas ondas de corte em V" },
        new[] { "lança uma lâmina giratória", "lança 2 lâminas giratórias em V", "arremessa um machado de energia que volta", "estoura na ponta e faz sangrar os inimigos a até 5 players" },
        new[] { "abre uma fissura na direção da mira", "estoura na ponta e lança 5 pedras em leque na direção da mira", "abre uma trilha de estouros em V na direção da mira", "derruba um meteoro 7 players à frente" },
        new[] { "solta 2 foices espectrais que perseguem os inimigos e voltam", "abre uma nuvem e uma fenda que puxa 7 players à frente", "solta 6 lâminas em anel", "solta duas ondas de corte, uma para a frente e outra para trás" },
    };
    static readonly string[][] finalEn =
    {
        new[] { "launches a giant slash wave", "launches 3 slash waves in a fan", "rains 5 slash waves 7 players ahead", "opens a fissure that runs toward your aim, bursting along the way" },
        new[] { "launches a huge slash wave that pierces everything", "opens a fissure that runs toward your aim", "sets off 3 explosions in a line toward your aim", "calls lightning ahead and releases two slash waves in a V" },
        new[] { "launches a spinning blade", "launches 2 spinning blades in a V", "throws an energy axe that returns", "bursts at the tip and makes enemies within 5 players bleed" },
        new[] { "opens a fissure toward your aim", "bursts at the tip and flings 5 rocks in a fan toward your aim", "opens a trail of bursts in a V toward your aim", "drops a meteor 7 players ahead" },
        new[] { "releases 2 spectral scythes that chase enemies and return", "opens a cloud and a pulling rift 7 players ahead", "releases 6 blades in a ring", "releases two slash waves, one forward and one backward" },
    };

    static void Combo(DefItem d, List<string> l)
    {
        int f = d.Familia switch { Familia.Espada => 0, Familia.EspadaPesada => 1, Familia.Machado => 2, Familia.Martelo => 3, Familia.Foice => 4, _ => -1 };
        if (f < 0) return;
        int sem = Arte.Hash(d.Id);
        string[] nomes = Pt ? Movimento.NomesPt : Movimento.NomesEn;
        string m0 = nomes[(int)Movimento.DoPasso(d.Familia, sem, 0)], m1 = nomes[(int)Movimento.DoPasso(d.Familia, sem, 1)], m2 = nomes[(int)Movimento.DoPasso(d.Familia, sem, 2)];
        int v = Movimento.Finalizador(sem);
        l.Add(T($"Combo: {m0}, {m1} e {m2}", $"Combo: {m0}, {m1} and {m2}"));
        l.Add(T("O terceiro golpe ", "The third swing ") + (Pt ? finalPt[f][v] : finalEn[f][v]));
    }

    public static string Gatilho(Gatilho g) => (int)g >= 0 && (int)g < gatilho.Length ? T(gatilho[(int)g].pt, gatilho[(int)g].en) : "";
    public static string Efeito(Efeito e) => (int)e >= 0 && (int)e < efeito.Length ? T(efeito[(int)e].pt, efeito[(int)e].en) : "";

    static string Classe(Grupo g) => g switch
    {
        Grupo.Ladino => T("de Ladino", "Rogue"), Grupo.Necromante => T("de Necromante", "Necromancer"), Grupo.Paladino => T("de Paladino", "Paladin"),
        Grupo.Bruxo => T("de Bruxo", "Warlock"), Grupo.Guerreiro or Grupo.Ioios => T("corpo a corpo", "melee"), Grupo.Arqueiro => T("à distância", "ranged"),
        Grupo.Mago => T("mágico", "magic"), Grupo.Invocador => T("de invocação", "summon"), _ => "",
    };

    static string Buff(string nome)
    {
        var f = typeof(BuffID).GetField(nome);
        if (f == null) return nome;
        try { return Lang.GetBuffName(Convert.ToInt32(f.GetValue(null))); } catch (Exception) { return nome; }
    }

    // ------------------------------------------------------------------ armas
    public static void Arma(DefItem d, List<string> l)
    {
        Familia f = d.Familia;
        switch (f)
        {
            case Familia.Faca: case Familia.Shuriken: l.Add(T("Arremessada: voa girando e cai", "Thrown: spins through the air and drops")); break;
            case Familia.Chakram: case Familia.FoiceArremesso: case Familia.Mangual:
                l.Add(T("Arremessado: atravessa os inimigos e volta para a mão", "Thrown: pierces enemies and returns to your hand")); break;
            case Familia.Frasco: l.Add(T("Arremessado: estoura em área quando bate", "Thrown: bursts in an area on impact")); break;
            case Familia.LancaArremesso: l.Add(T("Dardo que atravessa até 4 inimigos", "Dart that pierces up to 4 enemies")); break;
            case Familia.Escudo: l.Add(T($"+{2 + d.Estagio} de defesa com o escudo na mão", $"+{2 + d.Estagio} defense with the shield in hand")); break;
            case Familia.TomoMagico: l.Add(T("Dispara 2 projéteis em leque", "Fires 2 projectiles in a fan")); break;
            case Familia.GrimorioOsso:
            {
                // 0.8.0k: o fantasma é um lacaio de 30 s com um golpe só deste grimório
                int g = global::Ruptura.Content.Cajados.FantasmaChefe.GolpeDe(d);
                int c = global::Ruptura.Content.Cajados.FantasmaChefe.ChefeDoGolpe(g);
                string nome = global::Ruptura.Content.Cajados.FantasmaChefe.Nome(c);
                l.Add(T($"Chama um fantasma de {nome} como lacaio por 30 segundos (ocupa 1 espaço)", $"Summons a ghost of {nome} as a minion for 30 seconds (takes 1 slot)"));
                string gPt = global::Ruptura.Content.Cajados.FantasmaChefe.NomeGolpe(g, true), dPt = global::Ruptura.Content.Cajados.FantasmaChefe.DescGolpe(g, true);
                string gEn = global::Ruptura.Content.Cajados.FantasmaChefe.NomeGolpe(g, false), dEn = global::Ruptura.Content.Cajados.FantasmaChefe.DescGolpe(g, false);
                l.Add(T($"{gPt}: {dPt}", $"{gEn}: {dEn}"));
                l.Add(T("Repete o golpe no inimigo mais perto ou no que você marcar", "Repeats the attack on the nearest enemy or the one you target"));
                l.Add(T("Só um fantasma de cada chefe por vez", "Only one ghost of each boss at a time"));
                foreach (var (cPt, cEn) in global::Ruptura.Content.NPCs.Chefes.SaqueCatalogo.TextoChanceGrimorio(d)) l.Add(T(cPt, cEn));
                break;
            }
            case Familia.Orbe: case Familia.Totem: l.Add(T("Projétil grande que atravessa até 3 inimigos", "Large projectile that pierces up to 3 enemies")); break;
            case Familia.CajadoInvocacao:
                l.Add(T("Invoca um lacaio desta origem, que segue você e atira nos inimigos", "Summons a minion of this origin that follows you and shoots enemies")); break;
            case Familia.Chicote:
                l.Add(T("Os servos atacam o inimigo atingido e causam +4 de dano nele", "Your minions focus the struck enemy and deal +4 damage to it")); break;
        }
        bool dispara = f is Familia.CajadoMagico or Familia.TomoMagico or Familia.Orbe or Familia.Instrumento or Familia.CajadoOsso or Familia.GrimorioOsso
            or Familia.TomoMaldito or Familia.Totem or Familia.Talisma;
        bool arremesso = f is Familia.Faca or Familia.Shuriken or Familia.Chakram or Familia.Frasco or Familia.LancaArremesso or Familia.FoiceArremesso or Familia.Mangual;
        if (d.Grupo == Grupo.Necromante && dispara && f != Familia.GrimorioOsso) l.Add(T("Os projéteis perseguem o inimigo", "Projectiles home in on enemies"));
        int custoMed = ItemGerado.CustoMedidor(d);
        if (custoMed > 0 && d.Grupo == Grupo.Bruxo) l.Add(T($"Gasta {custoMed} de Feitiçaria por uso", $"Uses {custoMed} Sorcery per use"));
        if (custoMed > 0 && d.Grupo == Grupo.Necromante) l.Add(T($"Gasta {custoMed} de Almas por uso", $"Uses {custoMed} Souls per use"));
        if (d.Grupo == Grupo.Ladino && arremesso)
            l.Add(T("Ímpeto cheio: lança 3 de uma vez com 60% mais dano", "Full Momentum: throws 3 at once for 60% more damage"));
        if (d.Grupo == Grupo.Paladino && !dispara && !arremesso)
        {
            l.Add(T("Ser atingido bem no começo do golpe apara o dano e enche um terço da Fé",
                "Being hit right as you swing parries the damage and fills a third of your Faith"));
            l.Add(T("Julgamento: gasta metade da Fé (no mínimo 20) e o golpe solta uma onda e uma aura de 6 s que dá defesa e regeneração ao grupo",
                "Judgment: spends half your Faith (at least 20) and the swing releases a shockwave and a 6 s aura that grants defense and regeneration to your team"));
        }
        Estilo070(d, l);
        Trajeto(d, l);
        // 0.7.2: o segundo efeito agora vai na própria linha de poder (ver TrocarLinhas)
    }

    // 0.7.0: o estilo de uso de cada família
    static void Estilo070(DefItem d, List<string> l)
    {
        string elem = Elemento(Gerados.Estilo.ElementoDe(d.Origem));
        string poder = PoderMagico.Texto(d, Pt, elem);   // 0.7.4
        if (poder != null) l.Add(poder);
        switch (d.Familia)
        {
            case Familia.Espada: case Familia.Machado: case Familia.Foice: case Familia.Martelo: case Familia.EspadaPesada: Combo(d, l); break;
            case Familia.Escudo:
            {
                int h = Escudos.Habilidade(d), ps = Escudos.Passiva(d);
                l.Add(Pt ? Escudos.HabPt[h] : Escudos.HabEn[h]);
                l.Add(T("A terceira pancada é uma investida, com o poder 1,5x mais forte", "Every third bash is a charge, with the power 1.5x stronger"));
                l.Add(T("Na mão ou equipado como acessório: ", "In hand or equipped as an accessory: ") + Min(Pt ? Escudos.PasPt[ps] : Escudos.PasEn[ps]));
                break;
            }
            case Familia.Lanca: l.Add(T("Estocadas; a terceira é uma investida que atravessa os inimigos", "Thrusts; every third one is a lunge that passes through enemies")); break;
            case Familia.Faca: l.Add(T("As facas ficam presas; com 3 no mesmo inimigo, explodem", "Knives stick; with 3 in the same enemy, they explode")); break;
            case Familia.Shuriken: case Familia.Chakram: l.Add(T("Ricocheteia em até 2 inimigos", "Ricochets between up to 2 enemies")); break;
            case Familia.Frasco: l.Add(T("Deixa uma nuvem da origem que fere e aplica o mal dela", "Leaves an origin cloud that hurts and afflicts enemies")); break;
            case Familia.LancaArremesso: l.Add(T("Cada lança tira defesa; a terceira empala e explode", "Each spear lowers defense; the third impales and explodes")); break;
            case Familia.FoiceArremesso: l.Add(T("Para no ar girando antes de voltar", "Hovers in the air spinning before returning")); break;
            case Familia.Mangual: l.Add(T("Bater no chão causa um estouro", "Hitting the ground causes a blast")); break;
            case Familia.Arco: l.Add(T("A cada 5 flechas, uma chuva da origem cai sobre o alvo", "Every 5 arrows, an origin volley rains on the target")); break;
            case Familia.ArmaFogo: l.Add(T("A cada 6 tiros, uma bala da origem que explode; atirar sem parar superaquece a arma (+25% de velocidade)", "Every 6 shots, an exploding origin round; sustained fire overheats the gun (+25% speed)")); break;
            case Familia.CajadoMagico: l.Add(T($"Segure o ataque para carregar um sigilo no cursor; ao soltar, lança um feitiço de {elem}", $"Hold attack to charge a sigil at the cursor; release to cast a {elem} spell")); break;
            case Familia.TomoMagico: case Familia.Instrumento: l.Add(T("Cada uso escreve uma runa que orbita você; com 4, o próximo uso lança todas", "Each use writes a rune that orbits you; with 4, the next use launches them all")); break;
            case Familia.Orbe: l.Add(T("Um orbe flutua no cursor e lança raios no inimigo mais perto a cada uso", "An orb floats at the cursor and zaps the nearest enemy on every use")); break;
            case Familia.CajadoOsso: l.Add(T("Inimigos mortos podem se erguer como espectros que lutam por você", "Slain enemies may rise as specters that fight for you")); break;
            case Familia.GrimorioOsso: l.Add(T("Mortos pelo fantasma podem se erguer como espectros", "Enemies slain by the ghost may rise as specters")); break;
            case Familia.TomoMaldito: case Familia.Totem: case Familia.Talisma:
                l.Add(T("Cada acerto marca o alvo; na quinta marca, a maldição estoura e cura você", "Each hit marks the target; at the fifth mark the curse bursts and heals you")); break;
            case Familia.Ioio:
            {
                l.Add(T("Dois estilhaços da origem giram em volta do ioiô", "Two origin shards orbit the yoyo"));
                int v = ProjIoio.VarianteDe(d.Id);
                l.Add(Cap(Pt ? ProjIoio.PoderesPt[v] : ProjIoio.PoderesEn[v]));
                break;
            }
            case Familia.Chicote:
            {
                int pd = ProjChicote.PadraoDe(d.Id);
                float alc = 5.6f * (1f + 0.12f * d.Nivel);
                float diam = 2f * (26f + 6f * d.Nivel) * Regua.DoItem(d) * 0.75f / Regua.Player;
                string mal = Buff2(d.Tema.Debuff);
                l.Add(T($"Chicotada: {(Pt ? ProjChicote.NomesPt[pd] : ProjChicote.NomesEn[pd])}, com {Pl(alc)} players de alcance",
                    $"Lash: {ProjChicote.NomesEn[pd]}, with {Pl(alc)} players of reach"));
                l.Add(T($"Toda chicotada estala na ponta numa explosão de {Pl(diam)} players que fere com 80% do dano e aplica {mal} por 3 s",
                    $"Every lash cracks at the tip in a {Pl(diam)}-player explosion that deals 80% damage and inflicts {mal} for 3 s"));
                break;
            }
        }
    }

    static readonly string[] tirosPt = { "Os tiros voam retos", "Os tiros voam em onda", "Os tiros voam em espiral", "Os tiros saem devagar e vão acelerando",
        "Os tiros voam em zigue-zague", "Os tiros fazem uma curva", "Os tiros param no ar e avançam no inimigo mais perto", "Os tiros voam em arco, caindo aos poucos" };
    static readonly string[] tirosEn = { "Shots fly straight", "Shots fly in a wave", "Shots fly in a spiral", "Shots start slow and speed up",
        "Shots fly in a zigzag", "Shots curve to one side", "Shots stop in midair, then dash at the nearest enemy", "Shots fly in an arc, slowly dropping" };
    static readonly string[] voltaPt = { "", "Na ida, faz um laço largo antes de voltar", "Para no ar girando antes de voltar", "Na ida, voa em zigue-zague" };
    static readonly string[] voltaEn = { "", "Makes a wide loop on the way out before returning", "Hovers in the air spinning before returning", "Zigzags on the way out" };

    // 0.7.2: o trajeto próprio dos tiros e arremessos de cada arma
    static void Trajeto(DefItem d, List<string> l)
    {
        Familia f = d.Familia;
        bool dispara = f is Familia.CajadoMagico or Familia.TomoMagico or Familia.Orbe or Familia.Instrumento or Familia.CajadoOsso or Familia.GrimorioOsso
            or Familia.TomoMaldito or Familia.Totem or Familia.Talisma;
        if (dispara && d.Grupo != Grupo.Necromante)
        {
            int t = ProjDisparo.TrajetoDe(d.Id);
            l.Add(Pt ? tirosPt[t] : tirosEn[t]);
        }
        else if (f is Familia.Faca or Familia.Shuriken or Familia.LancaArremesso)
        {
            int t = ProjArremesso.TrajetoDe(d.Id);
            if (t > 0) l.Add(T("Voa ", "Flies ") + (Pt ? ProjArremesso.TrajetosPt[t] : ProjArremesso.TrajetosEn[t]));
        }
        else if (f is Familia.Chakram or Familia.Mangual)
        {
            int t = ProjArremesso.TrajetoDe(d.Id);
            if (t > 0) l.Add(Pt ? voltaPt[t] : voltaEn[t]);
        }
    }

    static string Buff2(int tipo)
    {
        try { return Lang.GetBuffName(tipo); } catch (Exception) { return T("o mal da origem", "the origin's affliction"); }
    }

    static string Elemento(Elemento e) => e switch
    {
        Gerados.Elemento.Fogo => T("fogo (meteoro)", "fire (meteor)"),
        Gerados.Elemento.Gelo => T("gelo (estacas do chão)", "ice (spikes from the ground)"),
        Gerados.Elemento.Raio => T("raio (relâmpago do céu)", "lightning (bolt from the sky)"),
        Gerados.Elemento.Vazio => T("vazio (fenda que puxa)", "void (pulling rift)"),
        Gerados.Elemento.Cristal => T("cristal (anel de estilhaços)", "crystal (ring of shards)"),
        Gerados.Elemento.Veneno => T("veneno (nuvem)", "poison (cloud)"),
        Gerados.Elemento.Agua => T("água (gêiser)", "water (geyser)"),
        Gerados.Elemento.Terra => T("terra (chuva de rochas)", "earth (rock rain)"),
        Gerados.Elemento.Metal => T("metal (lâminas em anel)", "metal (ring of blades)"),
        _ => T("luz (três pilares)", "light (three pillars)"),
    };

    // ------------------------------------------------------------------ acessórios
    public static void Acessorio(DefItem d, List<string> l)
    {
        Poder070(d, l);
        int s = d.Estagio;
        string c = Classe(d.Grupo);
        string dano = c == "" ? T("de dano", "damage") : T($"de dano {c}", $"{c} damage");
        switch (d.Familia)
        {
            case Familia.Amuleto: l.Add($"+{2 + 2 * s}% {dano}"); break;
            case Familia.Anel: l.Add(T($"+{2 + s}% de chance de acerto crítico", $"+{2 + s}% critical strike chance")); break;
            case Familia.Emblema: l.Add($"+{4 + 2 * s}% {dano}"); break;
            case Familia.Botas: l.Add(T($"+{5 + 3 * s}% de velocidade de movimento e corrida mais rápida", $"+{5 + 3 * s}% movement speed and faster running")); break;
            case Familia.Asas: l.Add(T("Dá um pulo duplo e anula o dano de queda", "Grants a double jump and negates fall damage")); break;
            case Familia.EscudoAcc: if (s >= 3) l.Add(T("Imune a empurrões", "Immune to knockback")); break;
            default:
                switch (Arte.Hash(d.Id) % 7)
                {
                    case 0: l.Add(T("Ilumina em volta de você", "Lights the area around you")); break;
                    case 1: l.Add(T($"+{1 + s / 2} de regeneração de vida", $"+{1 + s / 2} life regeneration")); break;
                    case 2: l.Add(T($"+{10 + 3 * s}% de velocidade de mineração", $"+{10 + 3 * s}% mining speed")); break;
                    case 3: l.Add(T($"{2 + s}% menos dano recebido", $"{2 + s}% reduced damage taken")); break;
                    case 4: l.Add(T(s >= 3 ? "Mais fôlego e movimento livre debaixo d'água" : "Mais fôlego debaixo d'água", s >= 3 ? "More breath and free movement underwater" : "More breath underwater")); break;
                    case 5: l.Add(T($"+{10 * s} de vida máxima", $"+{10 * s} max life")); break;
                    default: l.Add(T($"+{2 + s}% de velocidade de ataque", $"+{2 + s}% attack speed")); break;
                }
                break;
        }
        switch (d.Grupo)
        {
            case Grupo.Ladino: l.Add(T("O Ímpeto enche 8% mais rápido", "Momentum fills 8% faster")); break;
            case Grupo.Necromante: l.Add(T("+10 de Almas máximas", "+10 max Souls")); break;
            case Grupo.Paladino: l.Add(T("Aparar dá mais Fé", "Parrying gives more Faith")); break;
            case Grupo.Invocador: if (d.Familia is Familia.Emblema or Familia.Berloque) l.Add(T("+1 servo", "+1 minion")); break;
            case Grupo.Mago: l.Add(T("+10 de mana máxima", "+10 max mana")); break;
        }
    }

    static void Poder070(DefItem d, List<string> l)
    {
        int n = d.Nivel;
        string mal = Buff2(d.Tema.Debuff);
        switch (d.Familia)
        {
            case Familia.Amuleto: l.Add(T($"Os inimigos a até {Pl((150 + 30 * n) / Regua.Player)} players de você recebem {mal}", $"Enemies within {Pl((150 + 30 * n) / Regua.Player)} players of you get {mal}")); break;
            case Familia.Anel: l.Add(T(n == 0 ? "1 estilhaço da origem orbita você e fere quem encosta" : $"{1 + n} estilhaços da origem orbitam você e ferem quem encostam",
                n == 0 ? "1 origin shard orbits you and hurts what it touches" : $"{1 + n} origin shards orbit you and hurt what they touch")); break;
            case Familia.Emblema: l.Add(T($"A cada {10 - 2 * n} acertos, um golpe da origem cai do céu no inimigo", $"Every {10 - 2 * n} hits, an origin strike falls from the sky onto the enemy")); break;
            case Familia.Botas: l.Add(T("Correndo rápido, você deixa um rastro que fere", "Running fast leaves a damaging trail")); break;
            case Familia.Asas: l.Add(T("Voando, você solta estilhaços teleguiados para baixo", "While flying you drop homing shards")); break;
            case Familia.EscudoAcc:
            {
                int h = Escudos.Habilidade(d), ps = Escudos.Passiva(d);
                l.Add(T($"Ao levar dano (recarga de {15 - 3 * n} s), o escudo bate sozinho na direção do inimigo mais perto: ", $"When hurt ({15 - 3 * n} s cooldown), the shield bashes on its own toward the nearest enemy: ")
                    + SemPancada(Pt ? Escudos.HabPt[h] : Escudos.HabEn[h]));
                l.Add(Pt ? Escudos.PasPt[ps] : Escudos.PasEn[ps]);
                break;
            }
            case Familia.Berloque: l.Add(T($"Escapa da morte uma vez, voltando com 20% da vida (recarga de {5 - n} min)", $"Cheats death once, coming back at 20% life ({5 - n} min cooldown)")); break;
        }
        l.Add(T("Com dois acessórios da mesma família equipados, só o poder do mais forte vale", "With two accessories of the same family equipped, only the stronger one's power applies"));
    }

    // ------------------------------------------------------------------ armaduras
    public static void Armadura(DefItem d, List<string> l)
    {
        if (d.Tipo == Tipo.Mascara) return;
        int s = d.Estagio;
        int pct = (int)MathF.Round((Math.Min(s, 9) * 0.01f + Math.Max(0, s - 9) * 0.004f + 0.02f) * 100f);
        string c = Classe(d.Grupo);
        l.Add(c == "" ? T($"+{pct}% de dano", $"+{pct}% damage") : T($"+{pct}% de dano {c}", $"+{pct}% {c} damage"));
        switch (d.Grupo)
        {
            case Grupo.Mago: l.Add(T($"+{10 * s} de mana máxima", $"+{10 * s} max mana")); break;
            case Grupo.Invocador: if (d.Tipo == Tipo.Capacete) l.Add(T("+1 servo", "+1 minion")); break;
            case Grupo.Arqueiro: l.Add(T("+2% de chance de acerto crítico à distância", "+2% ranged critical strike chance")); break;
            case Grupo.Guerreiro: l.Add(T("+3% de velocidade corpo a corpo", "+3% melee speed")); break;
            case Grupo.Ladino: l.Add(T("O Ímpeto enche 5% mais rápido", "Momentum fills 5% faster")); break;
            case Grupo.Necromante: l.Add(T("+10 de Almas máximas", "+10 max Souls")); break;
            case Grupo.Paladino: l.Add(T("Aparar dá mais Fé", "Parrying gives more Faith")); break;
            case Grupo.Bruxo: l.Add(T("+2% de chance de acerto crítico de Bruxo", "+2% Warlock critical strike chance")); break;
        }
    }

    // ------------------------------------------------------------------ o resto
    public static void Pocao(string a, string b, int seg, List<string> l) =>
        l.Add(T($"Dá {Buff(a)} e {Buff(b)} por {seg / 60} min", $"Grants {Buff(a)} and {Buff(b)} for {seg / 60} min"));

    public static void Gancho(DefItem d, List<string> l) =>
        l.Add(T($"Alcance de {(d.Poder > 0 ? d.Poder : 340) / 16} blocos", $"Reach of {(d.Poder > 0 ? d.Poder : 340) / 16} tiles"));

    public static void Espelho(List<string> l) =>
        l.Add(T("Olhe no espelho para voltar para casa", "Gaze in the mirror to return home"));

    public static void Ferramenta(DefItem d, List<string> l)
    {
        // 0.7.2: a linha de poder já diz "Ao acertar" (ver TrocarLinhas)
    }

    // minério: de onde vem o veio e que picareta quebra
    public static void Minerio(DefItem d, List<string> l)
    {
        int p = global::Ruptura.Content.Biomas.BlocosBiomas.PicaretaDoMinerio(d.Origem);
        if (p <= 0)
        {
            l.Add(T("Não forma veios: cai dos inimigos do lugar", "Forms no veins: dropped by the local enemies"));
            return;
        }
        var v = global::Ruptura.Content.Biomas.MineriosChefes.Def(d.Origem);
        if (v != null && v.Chefe != null)
            l.Add(T("Os veios surgem nas cavernas quando o chefe cai pela primeira vez", "Veins appear in the caverns once the boss falls for the first time"));
        l.Add(T($"O veio pede picareta com {p}% de poder ou mais", $"The vein needs a pickaxe with {p}% power or more"));
    }

    public static void Mascote(List<string> l) =>
        l.Add(T("Chama um filhote desta origem, que segue você e ilumina o caminho", "Summons a hatchling of this origin that follows you and lights the way"));

    // põe as linhas antes da linha cinza "De: origem" (ou no fim)
    public static void Inserir(Mod mod, List<TooltipLine> tooltips, List<string> linhas)
    {
        if (linhas.Count == 0) return;
        int onde = tooltips.FindIndex(t => t.Text != null && t.Text.Contains("[c/9a9aa8:"));
        if (onde < 0) onde = tooltips.Count;
        for (int i = 0; i < linhas.Count; i++)
            tooltips.Insert(onde + i, new TooltipLine(mod, "Ruptura" + i, linhas[i]));
    }
}
