using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Ruptura.Common.Classes;
using Ruptura.Common.Players;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Gerados;

// Os itens do catálogo não são uma classe cada: cada linha de Dados vira uma instância de uma
// destas classes, registrada no Load do mod com AddContent. Poucas classes, muitos itens.
[Autoload(false)]
public abstract class ItemGerado : ModItem
{
    public DefItem D;

    protected ItemGerado(DefItem d) { D = d; }

    public override string Name => D.Id;

    public override string Texture => "Ruptura/Content/Gerados/Icones/" + D.Id;

    protected override bool CloneNewInstances => true;

    public override void SetDefaults()
    {
        Item.width = 28;
        Item.height = 28;
        Item.rare = D.Raridade;
        Item.value = D.Valor;
        Base();
    }

    protected abstract void Base();

    // descrição escrita a partir do que o item faz (ver Textos)
    protected virtual void Descrever(List<string> linhas) { }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        var linhas = new List<string>();
        Descrever(linhas);
        Textos.TrocarLinhas(Mod, D, tooltips);
        Textos.Inserir(Mod, tooltips, linhas);
    }

    // dano final: do Senhor da Lua Restaurado em diante as armas passam da Zênite e da Espada Gato
    public static float MultPosLua(int estagio) => estagio switch { 12 => 27f, 13 => 38f, 14 => 43f, 15 => 48f, _ => 1f };
    public static int DanoFinal(DefItem d) => (int)(d.Dano * MultPosLua(d.Estagio));

    public static ItemGerado Criar(DefItem d) => d.Tipo switch
    {
        Tipo.Arma => new ArmaGerada(d),
        Tipo.Capacete or Tipo.Peitoral or Tipo.Grevas or Tipo.Mascara => new ArmaduraGerada(d),
        Tipo.Acessorio => new AcessorioGerado(d),
        Tipo.Cosmetico => new CosmeticoGerado(d),
        Tipo.Pocao or Tipo.Comida => new ConsumivelGerado(d),
        Tipo.Picareta or Tipo.Machado or Tipo.Martelo or Tipo.Broca => new FerramentaGerada(d),
        Tipo.Gancho => new GanchoGerado(d),
        Tipo.Mascote => new MascoteGerado(d),
        Tipo.Lore => new LoreGerado(d),
        Tipo.Varinha => new EspelhoGerado(d),
        _ => new MaterialGerado(d),
    };

    // Classe de dano de cada grupo.
    // custo por uso no medidor da classe: Feitiçaria para o Bruxo, Almas para o Necromante; golpes e foices não custam
    public static int CustoMedidor(DefItem d)
    {
        if (d.Grupo is not (Grupo.Bruxo or Grupo.Necromante) || d.Tipo != Tipo.Arma) return 0;
        if (Estilo.EhGolpe(d.Familia) || Estilo.EhEstocada(d.Familia) || d.Familia is Familia.Foice or Familia.FoiceArremesso) return 0;
        // 0.7.3: o grimório lê mais devagar (FantasmaChefe.Uso) e custa na mesma proporção: as Almas por segundo não mudam
        if (d.Familia == Familia.GrimorioOsso)
        {
            int uso = global::Ruptura.Content.Cajados.FantasmaChefe.Uso(d);
            int baseC = d.Custo > 0 ? d.Custo : Math.Max(3, (int)MathF.Round((2 + Math.Max(0, d.Raridade)) * Math.Max(12, d.Uso) / 24f));
            // 0.8.0k: a leitura chama um lacaio de 30 s, então custa o dobro (entre 10 e 80 Almas)
            return Math.Clamp((int)MathF.Ceiling(baseC * uso / (float)Math.Max(1, d.Uso)) * 2, 10, 80);
        }
        if (d.Custo > 0) return d.Custo;
        return Math.Max(3, (int)MathF.Round((2 + Math.Max(0, d.Raridade)) * Math.Max(12, d.Uso) / 24f));
    }

    public static DamageClass Classe(Grupo g, Familia f = Familia.Nenhuma) => g switch
    {
        Grupo.Ladino => ModContent.GetInstance<LadinoDamageClass>(),
        Grupo.Necromante => ModContent.GetInstance<NecromanteDamageClass>(),
        Grupo.Paladino => ModContent.GetInstance<PaladinoDamageClass>(),
        Grupo.Bruxo => ModContent.GetInstance<BruxoDamageClass>(),
        Grupo.Guerreiro => DamageClass.Melee,
        Grupo.Ioios => DamageClass.MeleeNoSpeed,
        Grupo.Arqueiro => DamageClass.Ranged,
        Grupo.Mago => DamageClass.Magic,
        Grupo.Invocador => f == Familia.Chicote ? DamageClass.SummonMeleeSpeed : DamageClass.Summon,
        _ => DamageClass.Generic,
    };

    // Receita padrão: barra e material da mesma origem.
    protected void Receita(int barras, int material, int estacao, int extra = -1, int qtdExtra = 0)
    {
        // barra: as peças raras e de assinatura pedem as barras mais refinadas da origem (II, III...), quando existem
        var listaBarras = Registro.Lista(D.Origem, Tipo.Barra);
        int barra = listaBarras.Count > 0 ? listaBarras[Math.Min(D.Nivel * 2 + Arte.Hash(D.Id) % 2, listaBarras.Count - 1)] : 0;
        int mat = Registro.MaterialDaOrigem(D.Origem);
        if (barra <= 0 && mat <= 0)
            return;
        // origem sem barra (chefes com drops feitos à mão): a receita inteira sai do material do chefe
        if (barra <= 0 && barras > 0)
            material = 8 + D.Nivel * 6;
        Recipe r = CreateRecipe();
        if (barra > 0 && barras > 0) r.AddIngredient(barra, barras);
        // material: qualquer um da origem serve (grupo), para nenhum ficar sem uso
        if (mat > 0 && material > 0)
        {
            if (Registro.GrupoDeMateriais(D.Origem, out RecipeGroup grupo)) r.AddRecipeGroup(grupo, material);
            else r.AddIngredient(mat, material);
        }
        if (extra > 0 && qtdExtra > 0) r.AddIngredient(extra, qtdExtra);
        // do hardmode em diante as peças de metal pedem a bigorna de mithril
        if (estacao == TileID.Anvils && D.Estagio >= 12) estacao = TileID.LunarCraftingStation;
        else if (estacao == TileID.Anvils && D.Estagio >= 6) estacao = TileID.MythrilAnvil;
        if (estacao >= 0) r.AddTile(estacao);
        r.Register();
    }
}

// ------------------------------------------------------------------ armas
[Autoload(false)]
public class ArmaGerada : ItemGerado
{
    public ArmaGerada(DefItem d) : base(d) { }

    static bool Arremesso(Familia f) => f is Familia.Faca or Familia.Shuriken or Familia.Chakram or Familia.Frasco
        or Familia.LancaArremesso or Familia.FoiceArremesso or Familia.Mangual;

    static bool Volta(Familia f) => f is Familia.Chakram or Familia.FoiceArremesso or Familia.Mangual;

    static bool Disparo(Familia f) => f is Familia.CajadoMagico or Familia.TomoMagico or Familia.Orbe or Familia.Instrumento
        or Familia.CajadoOsso or Familia.GrimorioOsso or Familia.TomoMaldito or Familia.Totem or Familia.Talisma;

    public override void SetStaticDefaults()
    {
        if (D.Familia == Familia.Ioio)
        {
            ItemID.Sets.Yoyo[Type] = true;
            ItemID.Sets.GamepadExtraRange[Type] = 15;
            ItemID.Sets.GamepadSmartQuickReach[Type] = true;
        }
        if (D.Familia is Familia.CajadoMagico or Familia.CajadoOsso or Familia.CajadoInvocacao)
            Item.staff[Type] = true;
        if (D.Familia == Familia.CajadoInvocacao)
        {
            ItemID.Sets.StaffMinionSlotsRequired[Type] = 0;     // meio espaço: ver ProjServo.AbrirEspaco
            ItemID.Sets.GamepadWholeScreenUseRange[Type] = true;
            ItemID.Sets.LockOnIgnoresCollision[Type] = true;
        }
    }

    protected override void Base()
    {
        Familia f = D.Familia;
        if (f == Familia.Chicote)
        {
            Item.DefaultToWhip(ModContent.ProjectileType<ProjChicote>(), DanoFinal(D), D.Recuo, 4f, D.Uso);
            Item.DamageType = DamageClass.SummonMeleeSpeed;
            Item.autoReuse = true;
            Item.rare = D.Raridade;
            Item.value = D.Valor;
            return;
        }
        Item.damage = DanoFinal(D);
        Item.DamageType = Classe(D.Grupo, f);
        Item.useTime = Item.useAnimation = D.Uso;
        Item.knockBack = D.Recuo;
        Item.autoReuse = true;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.UseSound = SoundID.Item1;
        if (Arremesso(f))
        {
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.shoot = ModContent.ProjectileType<ProjArremesso>();
            Item.shootSpeed = D.Velocidade;
            if (Volta(f)) Item.autoReuse = false;
        }
        else if (f == Familia.Ioio)
        {
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.channel = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.autoReuse = false;
            Item.shoot = ModContent.ProjectileType<ProjIoio>();
            Item.shootSpeed = 16f;
        }
        else if (f == Familia.Arco)
        {
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.useAmmo = AmmoID.Arrow;
            Item.shoot = ProjectileID.WoodenArrowFriendly;
            Item.shootSpeed = D.Velocidade;
            Item.UseSound = SoundID.Item5;
        }
        else if (f == Familia.ArmaFogo)
        {
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.useAmmo = AmmoID.Bullet;
            Item.shoot = ProjectileID.Bullet;
            Item.shootSpeed = D.Velocidade;
            Item.UseSound = SoundID.Item11;
        }
        else if (Disparo(f))
        {
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.shoot = ModContent.ProjectileType<ProjDisparo>();
            Item.shootSpeed = D.Velocidade;
            if (D.Grupo is Grupo.Mago or Grupo.Invocador) Item.mana = Math.Max(1, D.Custo);
            Item.UseSound = f is Familia.TomoMagico or Familia.GrimorioOsso or Familia.TomoMaldito ? SoundID.Item20 : SoundID.Item8;
            // 0.7.3: o grimório de Necromante chama o fantasma do chefe: leitura mais lenta, dano na mesma proporção
            if (f == Familia.GrimorioOsso)
            {
                int uso = global::Ruptura.Content.Cajados.FantasmaChefe.Uso(D);
                Item.damage = Math.Max(1, (int)(Item.damage * uso / (float)Math.Max(1, D.Uso)));
                Item.useTime = Item.useAnimation = uso;
                Item.shootSpeed = 1f;
            }
        }
        else if (f == Familia.CajadoInvocacao)
        {
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            if (CustoMedidor(D) <= 0) Item.mana = Math.Max(1, D.Custo);
            Item.buffType = ModContent.BuffType<BuffServos>();
            Item.shoot = ModContent.ProjectileType<ProjServo>();
            Item.UseSound = SoundID.Item44;
            Item.autoReuse = false;
        }
        else
        {
            // golpes corpo a corpo: espadas, machados, martelos, foices, lanças e escudos
            Item.UseSound = f is Familia.Martelo or Familia.EspadaPesada ? SoundID.Item18 : SoundID.Item1;
            Item.scale = f is Familia.Martelo or Familia.EspadaPesada ? 1.15f : 1f;
            // 0.7.0: espadas, machados, martelos e foices viram golpes desenhados com combo; lanças viram estocadas
            if (Estilo.EhGolpe(f) || Estilo.EhEstocada(f))
            {
                Item.noMelee = true;
                Item.noUseGraphic = true;
                Item.shoot = ModContent.ProjectileType<ProjEfeito>();
                Item.shootSpeed = 1f;
                if (Estilo.EhEstocada(f)) Item.useStyle = ItemUseStyleID.Shoot;
                if (f == Familia.Escudo) Item.accessory = true;
            }
        }
        // o som da origem toca junto com o do jogo nas armas de uso mais lento (nas rápidas ele toca nos especiais).
        // Não zerar o UseSound: no Bunny Loader um item com som nulo derruba o jogo ao carregar.
    }

    bool SomProprio => D.Uso >= 16 && D.Familia is not (Familia.Arco or Familia.ArmaFogo or Familia.Ioio or Familia.Escudo);

    protected override void Descrever(List<string> linhas) => Textos.Arma(D, linhas);

    public override bool CanUseItem(Player player)
    {
        Familia f = D.Familia;
        if (Volta(f) && player.ownedProjectileCounts[Item.shoot] >= (D.Nivel > 0 ? 2 : 1))
            return false;
        if (f == Familia.Ioio)
            return player.ownedProjectileCounts[Item.shoot] <= 0;
        // 0.8.0k: um fantasma de cada chefe por vez (o grimório não lê, nem gasta Almas, se o chefe dele já estiver invocado)
        if (f == Familia.GrimorioOsso && !global::Ruptura.Content.Cajados.FantasmaChefe.PodeLer(player, D))
            return false;
        // 0.7.2: Bruxo paga com Feitiçaria e Necromante com Almas (medidores em estrela ao lado da mana)
        int custo = CustoMedidor(D);
        if (custo > 0 && D.Grupo == Grupo.Bruxo)
            return player.GetModPlayer<PactoPlayer>().Pagar(custo, custo * 2.5f);
        if (custo > 0 && D.Grupo == Grupo.Necromante)
            return global::Ruptura.Common.Medidores.Med.De(player).Gastar(global::Ruptura.Common.Medidores.Medidor.Almas, custo);
        return true;
    }

    public override void HoldItem(Player player)
    {
        if (D.Familia == Familia.Escudo)
        {
            player.statDefense += 2 + D.Estagio;
            Escudos.AplicarPassiva(player, D);
        }
    }

    // 0.7.2: o escudo também pode ser equipado como acessório (vale a passiva dele)
    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        if (D.Familia == Familia.Escudo) Escudos.AplicarPassiva(player, D);
    }

    public override bool? UseItem(Player player)
    {
        // Julgamento do Paladino: com a Fé cheia, o golpe solta uma onda de choque
        if (D.Grupo == Grupo.Paladino && (!Item.noMelee || Estilo.EhGolpe(D.Familia) || Estilo.EhEstocada(D.Familia)) && player.whoAmI == Main.myPlayer
            && player.GetModPlayer<FePlayer>().ConsumirJulgamento())
        {
            Vector2 dir = new Vector2(player.direction, 0f);
            Projectile.NewProjectile(player.GetSource_FromThis(), player.Bottom - new Vector2(0, 12), dir * 9f,
                ModContent.ProjectileType<ProjEfeito>(), (int)(player.GetWeaponDamage(Item) * 1.5f), 6f, player.whoAmI, (int)ModoEfeito.Onda, (int)D.Origem);
            SoundEngine.PlaySound(SoundID.Item14, player.Center);
        }
        return null;
    }

    public override void UseItemFrame(Player player) { }

    // marca o projétil com a arma, para os gatilhos saberem de onde veio o acerto
    int Marcar(int i)
    {
        if (i >= 0 && i < Main.maxProjectiles) Main.projectile[i].GetGlobalProjectile<GeradosProjetil>().Arma = D;
        return i;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        Familia f = D.Familia;
        GeradosPlayer gp = player.GetModPlayer<GeradosPlayer>();
        if (SomProprio && !Estilo.EhGolpe(f) && !Estilo.EhEstocada(f)) SonsItens.Tocar(D, player.Center, 0.55f);
        if (Estilo.EhGolpe(f) || Estilo.EhEstocada(f))
        {
            int passo = gp.ProximoPasso();
            Vector2 mira = (Main.MouseWorld - player.Center).SafeNormalize(new Vector2(player.direction, 0f));
            Estilo.Novo(player, Estilo.EhGolpe(f) ? EstiloProj.Golpe : EstiloProj.Estocada, player.Center, mira, damage, Item.type, passo, Item.DamageType, true, knockback);
            SonsItens.Tocar(D, player.Center, passo == 2 ? 0.85f : 0.6f, passo == 2 ? -0.25f : passo * 0.1f);
            return false;
        }
        if (Arremesso(f))
        {
            float modo = Volta(f) ? 1 : f == Familia.Frasco ? 2 : f is Familia.LancaArremesso ? 3 : 0;
            bool golpe = D.Grupo == Grupo.Ladino && player.GetModPlayer<ImpetoPlayer>().ConsumirGolpe();
            int n = golpe ? 3 : 1;
            for (int i = 0; i < n; i++)
            {
                Vector2 v = n == 1 ? velocity : velocity.RotatedBy(MathHelper.ToRadians(12 * (i - 1)));
                Marcar(Projectile.NewProjectile(source, position, v, type, golpe ? (int)(damage * 1.6f) : damage, knockback, player.whoAmI, modo, golpe ? 1 : 0, Item.type));
            }
            return false;
        }
        if (Disparo(f))
        {
            int flags = 0;
            if (D.Grupo == Grupo.Necromante) flags |= ProjDisparo.Teleguiado;
            if (f is Familia.Orbe or Familia.Totem) flags |= ProjDisparo.Grande;
            int sprite = D.Tema.Projetil(Arte.Hash(D.Id) + (f == Familia.Totem ? 3 : 0));
            // 0.7.3: o grimório de Necromante não atira: chama o fantasma do chefe da origem (FantasmaChefe)
            if (f == Familia.GrimorioOsso)
            {
                global::Ruptura.Content.Cajados.FantasmaChefe.Invocar(player, D, Item.type, damage, knockback);
                return false;
            }
            // 0.7.4: poderes que não são tiros (feixe, coluna, erupção, corrente...): ver PoderesMagicos.cs
            if (PoderMagico.Lancar(player, D, Item, position, velocity, damage, knockback))
            {
                EspecialDisparo(player, gp, f, damage);
                return false;
            }
            if (f == Familia.TomoMagico)
            {
                for (int i = -1; i <= 1; i += 2)
                    Marcar(Projectile.NewProjectile(source, position, velocity.RotatedBy(0.12f * i), type, (int)(damage * 0.6f), knockback, player.whoAmI, sprite, flags, Item.type));
                // 0.7.3: as runas do tomo agora são escritas (antes o retorno acima pulava o poder)
                EspecialDisparo(player, gp, f, damage);
                return false;
            }
            Marcar(Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, sprite, flags, Item.type));
            EspecialDisparo(player, gp, f, damage);
            return false;
        }
        if (f == Familia.CajadoInvocacao)
        {
            player.AddBuff(Item.buffType, 2);
            ProjServo.AbrirEspaco(player, 0.5f);
            Projectile.NewProjectile(source, Main.MouseWorld, Vector2.Zero, type, damage, knockback, player.whoAmI, 0, Item.type, 0);
            return false;
        }
        if (f == Familia.Ioio || f == Familia.Chicote)
        {
            int io = Marcar(Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, 0, 0, Item.type));
            // ioiô: dois estilhaços da origem giram em volta dele
            if (f == Familia.Ioio && io >= 0 && io < Main.maxProjectiles)
                for (int k = 0; k < 2; k++)
                {
                    int o = Estilo.Novo(player, EstiloProj.Orbita, position, Vector2.Zero, (int)(damage * 0.35f), Item.type, k + 16, Item.DamageType);
                    if (o >= 0 && Main.projectile[o].ModProjectile is ProjEfeito pe) pe.MAlvo = io;
                }
            return false;
        }
        // arcos e armas de fogo: a munição é disparada aqui para ficar marcada
        Marcar(Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI));
        if (f == Familia.Arco || f == Familia.ArmaFogo) EspecialDistancia(player, gp, f, position, velocity, damage);
        return false;
    }

    // magia, Necromante e Bruxo: o poder de cada família
    void EspecialDisparo(Player player, GeradosPlayer gp, Familia f, int damage)
    {
        int n = gp.ContarUso(Item.type);
        switch (f)
        {
            case Familia.CajadoMagico:
                // segurar o ataque carrega um sigilo no cursor; soltar lança o feitiço da origem
                if (Estilo.Contar(player, EstiloProj.Sigilo, Item.type) == 0)
                    Estilo.Novo(player, EstiloProj.Sigilo, Main.MouseWorld, Vector2.Zero, 0, Item.type, damage, Item.DamageType);
                break;
            case Familia.TomoMagico:
            case Familia.Instrumento:
            {
                // cada uso escreve uma runa que orbita; com 4 runas, o próximo uso lança todas
                var runas = new List<ProjEfeito>();
                foreach (Projectile q in Main.ActiveProjectiles)
                    if (q.owner == player.whoAmI && q.ModProjectile is ProjEfeito pe && (int)q.ai[0] == EstiloProj.Runa && (int)q.ai[1] == Item.type && pe.MEstado == 0)
                        runas.Add(pe);
                if (runas.Count >= 4)
                {
                    foreach (ProjEfeito pe in runas) { pe.MEstado = 1; pe.Projectile.velocity = (pe.Projectile.Center - player.Center).SafeNormalize(Vector2.UnitY) * 6f; }
                    SonsItens.Classe("trama_criada", player.Center, 0.7f, 0.2f);
                }
                else
                {
                    int vaga = 0;
                    for (; vaga < 4; vaga++) { bool usada = false; foreach (ProjEfeito pe in runas) if ((int)pe.Projectile.ai[2] == vaga) usada = true; if (!usada) break; }
                    Estilo.Novo(player, EstiloProj.Runa, player.Center, Vector2.Zero, (int)(damage * 1.1f), Item.type, vaga, Item.DamageType);
                }
                break;
            }
            case Familia.Orbe:
            {
                ProjEfeito orbe = null;
                foreach (Projectile q in Main.ActiveProjectiles)
                    if (q.owner == player.whoAmI && q.ModProjectile is ProjEfeito pe && (int)q.ai[0] == EstiloProj.Orbe && (int)q.ai[1] == Item.type) orbe = pe;
                if (orbe == null)
                {
                    int i = Estilo.Novo(player, EstiloProj.Orbe, player.Center, Vector2.Zero, damage, Item.type, 0, Item.DamageType);
                    if (i >= 0) orbe = Main.projectile[i].ModProjectile as ProjEfeito;
                }
                if (orbe != null) EstiloProj.OrbeDispara(orbe, (int)(damage * 0.45f));
                break;
            }
            case Familia.GrimorioOsso:
                // a cada 4 leituras, um coro de almas sai em anel
                if (n % 4 == 0)
                {
                    for (int k = 0; k < 6; k++)
                        Estilo.Tiro(player, D, player.Center, (MathHelper.TwoPi * k / 6f).ToRotationVector2() * 8f, (int)(damage * 0.5f), ProjDisparo.Teleguiado);
                    SonsItens.Classe("alma_coletada", player.Center, 0.7f);
                }
                break;
        }
    }

    // arcos: a cada 5 flechas, uma chuva da origem cai no alvo; armas de fogo: a cada 6 tiros, uma bala da origem que explode
    void EspecialDistancia(Player player, GeradosPlayer gp, Familia f, Vector2 position, Vector2 velocity, int damage)
    {
        int n = gp.ContarUso(Item.type);
        if (f == Familia.Arco && n % 5 == 0)
        {
            NPC alvo = Motor.MaisPerto(Main.MouseWorld, 300f, -1);
            Vector2 ponto = !alvo.IsNull ? alvo.Center : Main.MouseWorld;
            for (int k = 0; k < 3; k++)
            {
                Vector2 de = ponto + new Vector2((k - 1) * 70f + Main.rand.NextFloat(-20f, 20f), -460f - k * 30f);
                Estilo.Tiro(player, D, de, (ponto - de).SafeNormalize(Vector2.UnitY) * 16f, (int)(damage * 0.7f), ProjDisparo.Atravessa);
            }
            Vfx.Estouro(position, D.Tema.Cor, 16f, 6, false);
            SonsItens.Tocar(D, player.Center, 0.8f, 0.2f);
        }
        else if (f == Familia.ArmaFogo)
        {
            gp.Calor = Math.Min(100f, gp.Calor + 4f);
            if (gp.Calor >= 100f && gp.Superaquecida <= 0) { gp.Superaquecida = 240; SonsItens.Classe("calor_maximo", player.Center, 0.7f); }
            if (n % 6 == 0)
            {
                Estilo.Novo(player, EstiloProj.Granada, position, velocity.SafeNormalize(Vector2.UnitX) * 14f, (int)(damage * 1.6f), Item.type, 0, Item.DamageType);
                SonsItens.Tocar(D, player.Center, 0.8f, -0.1f);
            }
            Vfx.Soltar(Vfx.PGlow, position + velocity.SafeNormalize(Vector2.UnitX) * 20f, Vector2.Zero, D.Tema.Cor, 18f, 6);
        }
    }

    public override void AddRecipes()
    {
        int barras = D.Familia switch
        {
            Familia.Faca or Familia.Shuriken => 6,
            Familia.EspadaPesada or Familia.Martelo or Familia.Totem or Familia.Orbe => 14,
            _ => 10,
        };
        Receita(barras + D.Nivel * 4, 2 + D.Nivel * 3, TileID.Anvils);
    }
}

// ------------------------------------------------------------------ armaduras e máscaras
[Autoload(false)]
public class ArmaduraGerada : ItemGerado
{
    public ArmaduraGerada(DefItem d) : base(d) { }

    static readonly Dictionary<string, int> cacheCorpo = new();

    public override void Load()
    {
        if (D.Tipo is Tipo.Capacete or Tipo.Mascara)
            EquipLoader.AddEquipTexture(Mod, Texture + "_Head", EquipType.Head, this);
    }

    static int SlotBase(string nome, bool corpo)
    {
        string chave = nome + (corpo ? "|c" : "|p");
        if (cacheCorpo.TryGetValue(chave, out int s))
            return s;
        s = -1;
        try
        {
            var campo = typeof(ItemID).GetField(nome);
            if (campo != null)
            {
                int id = Convert.ToInt32(campo.GetValue(null));
                if (ContentSamples.ItemsByType.TryGetValue(id, out Item amostra))
                    s = corpo ? amostra.bodySlot : amostra.legSlot;
            }
        }
        catch { s = -1; }
        cacheCorpo[chave] = s;
        return s;
    }

    protected override void Base()
    {
        switch (D.Tipo)
        {
            case Tipo.Capacete:
            case Tipo.Mascara:
                Item.headSlot = EquipLoader.GetEquipSlot(Mod, Name, EquipType.Head);
                break;
            case Tipo.Peitoral:
                Item.bodySlot = SlotBase(D.PecaBase, true);
                break;
            case Tipo.Grevas:
                Item.legSlot = SlotBase(D.PecaBase, false);
                break;
        }
        Item.defense = D.Defesa;
        Item.vanity = D.Tipo == Tipo.Mascara;
    }

    protected override void Descrever(List<string> linhas) => Textos.Armadura(D, linhas);

    float BonusPeca => Math.Min(D.Estagio, 9) * 0.01f + Math.Max(0, D.Estagio - 9) * 0.004f + 0.02f;   // 3%, 4%, 5%... devagar depois do estágio 9

    public override void UpdateEquip(Player player)
    {
        if (D.Tipo == Tipo.Mascara)
            return;
        Grupo g = D.Grupo;
        player.GetDamage(Classe(g)) += BonusPeca;
        // o efeito escrito na peça vale enquanto ela está vestida, como nos acessórios
        if (D.Gatilho != Gatilho.Nenhum) player.GetModPlayer<GeradosPlayer>().Acessorios.Add(D);
        switch (g)
        {
            case Grupo.Mago: player.statManaMax2 += 10 * D.Estagio; break;
            case Grupo.Invocador: if (D.Tipo == Tipo.Capacete) player.maxMinions += 1; break;
            case Grupo.Arqueiro: player.GetCritChance(DamageClass.Ranged) += 2; break;
            case Grupo.Guerreiro: player.GetAttackSpeed(DamageClass.Melee) += 0.03f; break;
            case Grupo.Ladino: player.GetModPlayer<ImpetoPlayer>().GanhoPorAcerto *= 1.05f; break;
            case Grupo.Necromante: global::Ruptura.Common.Medidores.Med.De(player).Extra[(int)global::Ruptura.Common.Medidores.Medidor.Almas] += 10; break;
            case Grupo.Paladino: player.GetModPlayer<FePlayer>().GanhoPorAparar += 2f; break;
            case Grupo.Bruxo: player.GetCritChance(ModContent.GetInstance<BruxoDamageClass>()) += 2; break;
        }
    }

    public override bool IsArmorSet(Item head, Item body, Item legs)
    {
        if (D.Conjunto <= 0)
            return false;
        return head.ModItem is ArmaduraGerada h && body.ModItem is ArmaduraGerada b && legs.ModItem is ArmaduraGerada l
            && h.D.Conjunto == D.Conjunto && b.D.Conjunto == D.Conjunto && l.D.Conjunto == D.Conjunto
            && h.D.Origem == D.Origem && b.D.Origem == D.Origem && l.D.Origem == D.Origem;   // o número do conjunto recomeça a cada versão
    }

    public override void UpdateArmorSet(Player player)
    {
        bool pt = Terraria.Localization.Language.ActiveCulture.Name.StartsWith("pt");
        float bonus = 0.07f + Math.Min(D.Estagio, 9) * 0.03f + Math.Max(0, D.Estagio - 9) * 0.01f;   // 10%, 13%, 16%... devagar depois do estágio 9
        player.GetDamage(Classe(D.Grupo)) += bonus;
        string mec = "";
        switch (D.Grupo)
        {
            case Grupo.Ladino: player.GetModPlayer<ImpetoPlayer>().GanhoPorAcerto *= 1.25f; mec = pt ? "Ímpeto enche 25% mais rápido" : "Momentum fills 25% faster"; break;
            case Grupo.Necromante: global::Ruptura.Common.Medidores.Med.De(player).Extra[(int)global::Ruptura.Common.Medidores.Medidor.Almas] += 30; mec = pt ? "+30 de Almas máximas" : "+30 max Souls"; break;
            case Grupo.Paladino: player.GetModPlayer<FePlayer>().GanhoPorAparar += 10f; mec = pt ? "Aparar dá mais Fé" : "Parrying gives more Faith"; break;
            case Grupo.Bruxo: global::Ruptura.Common.Medidores.Med.De(player).RegenExtra[(int)global::Ruptura.Common.Medidores.Medidor.Feiticaria] += 0.25f; mec = pt ? "A Feitiçaria enche 25% mais rápido" : "Sorcery refills 25% faster"; break;
            case Grupo.Invocador: player.maxMinions += 1; mec = pt ? "+1 servo" : "+1 minion"; break;
            case Grupo.Mago: player.manaCost -= 0.1f; mec = pt ? "10% menos mana" : "10% less mana"; break;
            case Grupo.Arqueiro: player.ammoCost80 = true; mec = pt ? "20% de chance de não gastar munição" : "20% chance not to consume ammo"; break;
            default: player.endurance += 0.04f; mec = pt ? "4% menos dano recebido" : "4% less damage taken"; break;
        }
        GeradosPlayer gp = player.GetModPlayer<GeradosPlayer>();
        gp.ConjuntoOrigem = (int)D.Origem;
        gp.GuardiaoDef = D;
        gp.GuardiaoTipo = Item.type;
        player.setBonus = (pt ? $"+{(int)(bonus * 100)}% de dano da classe\n{mec}\nGolpes às vezes liberam o poder da origem\nUm guardião da origem gira à sua volta e atira nos inimigos"
                              : $"+{(int)(bonus * 100)}% class damage\n{mec}\nHits sometimes release the origin's power\nAn origin guardian circles you and shoots enemies");
    }

    public override void AddRecipes()
    {
        if (D.Tipo == Tipo.Mascara)
        {
            Receita(0, 4, TileID.Loom, ItemID.Silk, 4);
            return;
        }
        int barras = D.Tipo switch { Tipo.Capacete => 8, Tipo.Peitoral => 12, _ => 10 };
        Receita(barras + D.Nivel * 3, 1 + D.Nivel * 2, TileID.Anvils);
    }
}

// ------------------------------------------------------------------ acessórios e cosméticos
[Autoload(false)]
public class AcessorioGerado : ItemGerado
{
    public AcessorioGerado(DefItem d) : base(d) { }

    protected override void Base()
    {
        Item.accessory = true;
        Item.defense = D.Defesa;
    }

    protected override void Descrever(List<string> linhas) => Textos.Acessorio(D, linhas);

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        int s = D.Estagio;
        DamageClass c = Classe(D.Grupo);
        switch (D.Familia)
        {
            case Familia.Amuleto: player.GetDamage(c) += 0.02f + 0.02f * s; break;
            case Familia.Anel: player.GetCritChance(c) += 2 + s; break;
            case Familia.Emblema: player.GetDamage(c) += 0.04f + 0.02f * s; break;
            case Familia.Botas:
                player.moveSpeed += 0.05f + 0.03f * s;
                player.accRunSpeed = Math.Max(player.accRunSpeed, 4.5f + 0.5f * s);
                break;
            case Familia.Asas:
                player.GetJumpState(ExtraJump.CloudInABottle).Enable();
                player.noFallDmg = true;
                break;
            case Familia.EscudoAcc:
                if (s >= 3) player.noKnockback = true;
                Escudos.AplicarPassiva(player, D);
                break;
            default:
                Berloque(player, s);
                break;
        }
        // cada acessório também reforça a mecânica da classe
        switch (D.Grupo)
        {
            case Grupo.Ladino: player.GetModPlayer<ImpetoPlayer>().GanhoPorAcerto *= 1.08f; break;
            case Grupo.Necromante: global::Ruptura.Common.Medidores.Med.De(player).Extra[(int)global::Ruptura.Common.Medidores.Medidor.Almas] += 10; break;
            case Grupo.Paladino: player.GetModPlayer<FePlayer>().GanhoPorAparar += 3f; break;
            case Grupo.Invocador: if (D.Familia is Familia.Emblema or Familia.Berloque) player.maxMinions += 1; break;
            case Grupo.Mago: player.statManaMax2 += 10; break;
        }
        player.GetModPlayer<GeradosPlayer>().Acessorios.Add(D);
        player.GetModPlayer<GeradosPlayer>().Poder(D, Item.type);
    }

    void Berloque(Player player, int s)
    {
        switch (Arte.Hash(D.Id) % 7)
        {
            case 0: Lighting.AddLight(player.Center, D.Tema.Cor.ToVector3() * 0.7f); break;
            case 1: player.lifeRegen += 1 + s / 2; break;
            case 2: player.pickSpeed -= 0.1f + 0.03f * s; break;
            case 3: player.endurance += 0.02f + 0.01f * s; break;
            case 4: player.breathMax += 60 * s; player.ignoreWater = s >= 3; break;
            case 5: player.statLifeMax2 += 10 * s; break;
            default: player.GetAttackSpeed(DamageClass.Generic) += 0.02f + 0.01f * s; break;
        }
    }

    public override void AddRecipes() => Receita(6 + D.Nivel * 3, 3 + D.Nivel * 2, TileID.TinkerersWorkbench);
}

[Autoload(false)]
public class CosmeticoGerado : ItemGerado
{
    public CosmeticoGerado(DefItem d) : base(d) { }

    protected override void Base()
    {
        Item.accessory = true;
        Item.vanity = true;
    }

    public override void AddRecipes() => Receita(0, 3, TileID.Loom, ItemID.Silk, 3);
}

// ------------------------------------------------------------------ materiais, consumíveis e ferramentas
[Autoload(false)]
public class MaterialGerado : ItemGerado
{
    public MaterialGerado(DefItem d) : base(d) { }

    protected override void Base()
    {
        Item.maxStack = Item.CommonMaxStack;
        Item.value = D.Valor / 20;
        Item.material = true;
        Item.width = Item.height = 20;
        if (D.Tipo == Tipo.Minerio)
        {
            int bloco = global::Ruptura.Content.Biomas.BlocosBiomas.TileDoMinerio(D.Origem);
            if (bloco > 0)
            {
                Item.useStyle = ItemUseStyleID.Swing;
                Item.useTurn = true;
                Item.useAnimation = 15;
                Item.useTime = 10;
                Item.autoReuse = true;
                Item.consumable = true;
                Item.createTile = bloco;
            }
        }
    }

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 25;

    protected override void Descrever(List<string> linhas)
    {
        if (D.Tipo == Tipo.Minerio) Textos.Minerio(D, linhas);
    }

    public override void AddRecipes()
    {
        if (D.Tipo != Tipo.Barra)
            return;
        var barras = Registro.Lista(D.Origem, Tipo.Barra);
        var minerios = Registro.Lista(D.Origem, Tipo.Minerio);
        var mats = Registro.Lista(D.Origem, Tipo.Material);
        int k = 0;
        for (int i = 0; i < barras.Count; i++) if (barras[i] == Type) k = i;
        int forno = D.Estagio >= 6 ? TileID.AdamantiteForge : TileID.Furnaces;
        if (k == 0)
        {
            if (minerios.Count > 0)
                CreateRecipe().AddIngredient(minerios[0], 3 + D.Estagio / 2).AddTile(forno).Register();
            return;
        }
        // barras refinadas: duas da anterior e o minério seguinte (ou um material da origem, se só houver um minério)
        Recipe r = CreateRecipe().AddIngredient(barras[k - 1], 2);
        if (minerios.Count > 1) r.AddIngredient(minerios[Math.Min(k, minerios.Count - 1)], 3);
        else if (mats.Count > 0) r.AddIngredient(mats[k % mats.Count], 1);
        r.AddTile(forno).Register();
    }
}

[Autoload(false)]
public class ConsumivelGerado : ItemGerado
{
    public ConsumivelGerado(DefItem d) : base(d) { }

    // poções: dois efeitos do jogo base combinados (índice vem do gerador)
    static readonly (string a, string b, int seg)[] Pocoes =
    {
        ("Ironskin", "Endurance", 300), ("Gills", "Flipper", 480), ("Swiftness", "Featherfall", 300), ("Wrath", "Rage", 240),
        ("NightOwl", "Hunter", 480), ("Regeneration", "Lifeforce", 300), ("Mining", "Spelunker", 480), ("MagicPower", "ManaRegeneration", 300),
        ("Archery", "AmmoReservation", 300), ("Thorns", "Ironskin", 300), ("Shine", "Dangersense", 480), ("Calm", "Heartreach", 480),
    };

    static int Buff(string nome)
    {
        var f = typeof(BuffID).GetField(nome);
        return f == null ? -1 : Convert.ToInt32(f.GetValue(null));
    }

    protected override void Base()
    {
        if (D.Tipo == Tipo.Comida)
        {
            int buff = D.Estagio switch { 1 => BuffID.WellFed, 2 => BuffID.WellFed2, _ => BuffID.WellFed3 };
            Item.DefaultToFood(22, 22, buff, 60 * 60 * (4 + 2 * D.Estagio));
            Item.rare = D.Raridade;
            Item.value = D.Valor / 10;
            return;
        }
        var p = Pocoes[Math.Clamp(D.Poder, 0, Pocoes.Length - 1)];
        Item.useStyle = ItemUseStyleID.DrinkLiquid;
        Item.useTime = Item.useAnimation = 17;
        Item.useTurn = true;
        Item.UseSound = SoundID.Item3;
        Item.consumable = true;
        Item.maxStack = Item.CommonMaxStack;
        Item.buffType = Math.Max(0, Buff(p.a));
        Item.buffTime = p.seg * 60;
        Item.value = D.Valor / 10;
        Item.width = 20;
        Item.height = 26;
    }

    protected override void Descrever(List<string> linhas)
    {
        if (D.Tipo != Tipo.Pocao) return;
        var p = Pocoes[Math.Clamp(D.Poder, 0, Pocoes.Length - 1)];
        Textos.Pocao(p.a, p.b, p.seg, linhas);
    }

    public override bool? UseItem(Player player)
    {
        if (D.Tipo == Tipo.Pocao)
        {
            var p = Pocoes[Math.Clamp(D.Poder, 0, Pocoes.Length - 1)];
            int b = Buff(p.b);
            if (b > 0) player.AddBuff(b, p.seg * 60);
        }
        return null;
    }

    public override void AddRecipes()
    {
        if (D.Tipo == Tipo.Pocao)
            Receita(0, 1, TileID.Bottles, ItemID.BottledWater, 1);
        else
            Receita(0, 2, TileID.CookingPots);
    }
}

[Autoload(false)]
public class FerramentaGerada : ItemGerado
{
    public FerramentaGerada(DefItem d) : base(d) { }

    protected override void Base()
    {
        Item.damage = D.Dano;
        Item.DamageType = DamageClass.Melee;
        Item.useTime = D.Uso;
        Item.useAnimation = D.Tipo == Tipo.Broca ? D.Uso : D.Uso + 4;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTurn = true;
        Item.autoReuse = true;
        Item.knockBack = 3f;
        Item.UseSound = SoundID.Item1;
        switch (D.Tipo)
        {
            case Tipo.Picareta:
            case Tipo.Broca: Item.pick = D.Poder; break;
            case Tipo.Machado: Item.axe = D.Poder; break;
            case Tipo.Martelo: Item.hammer = D.Poder; break;
        }
        if (D.Tipo == Tipo.Broca) Item.tileBoost = 1;
    }

    protected override void Descrever(List<string> linhas) => Textos.Ferramenta(D, linhas);

    public override void AddRecipes() => Receita(D.Tipo == Tipo.Broca ? 16 : 12, 2, TileID.Anvils);
}

// Espelhos (os "Espelho de ..." do catálogo): voltam para casa como o Espelho Mágico
[Autoload(false)]
public class EspelhoGerado : ItemGerado
{
    public EspelhoGerado(DefItem d) : base(d) { }

    protected override void Base()
    {
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 90;
        Item.UseSound = SoundID.Item6;
        Item.noMelee = true;
    }

    protected override void Descrever(List<string> linhas) => Textos.Espelho(linhas);

    public override void HoldItem(Player player)
    {
        if (player.itemAnimation <= 0) return;
        if (Main.rand.NextBool(2))
            Dust.NewDustDirect(player.position, player.width, player.height, D.Tema.Poeira, 0f, 0f, 150, default, 1.1f).noGravity = true;
        // no meio do uso, como o espelho do jogo
        if (player.itemAnimation == Item.useAnimation / 2 && player.whoAmI == Main.myPlayer)
        {
            for (int i = 0; i < 40; i++)
                Dust.NewDustDirect(player.position, player.width, player.height, D.Tema.Poeira, player.velocity.X * 0.5f, player.velocity.Y * 0.5f, 150, default, 1.4f).noGravity = true;
            player.Spawn(PlayerSpawnContext.RecallFromItem);
            for (int i = 0; i < 40; i++)
                Dust.NewDustDirect(player.position, player.width, player.height, D.Tema.Poeira, 0f, 0f, 150, default, 1.4f).noGravity = true;
        }
    }

    public override void AddRecipes() => Receita(8, 2, TileID.Anvils, ItemID.Glass, 10);
}

[Autoload(false)]
public class GanchoGerado : ItemGerado
{
    public GanchoGerado(DefItem d) : base(d) { }

    protected override void Base()
    {
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTime = Item.useAnimation = 20;
        Item.noUseGraphic = true;
        Item.noMelee = true;
        Item.shoot = ModContent.ProjectileType<ProjGancho>();
        Item.shootSpeed = D.Velocidade;
        Item.UseSound = SoundID.Item1;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        Projectile.NewProjectile(source, position, velocity, type, 0, 0f, player.whoAmI, 0, 0, Item.type);
        return false;
    }

    protected override void Descrever(List<string> linhas) => Textos.Gancho(D, linhas);

    public override void AddRecipes() => Receita(8, 2, TileID.Anvils, ItemID.Chain, 3);
}

[Autoload(false)]
public class MascoteGerado : ItemGerado
{
    public MascoteGerado(DefItem d) : base(d) { }

    protected override void Base()
    {
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTime = Item.useAnimation = 20;
        Item.UseSound = SoundID.Item2;
        Item.noMelee = true;
        Item.buffType = ModContent.BuffType<BuffMascote>();
        Item.shoot = ModContent.ProjectileType<ProjMascote>();
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        player.GetModPlayer<GeradosPlayer>().Mascote = Item.type;
        return false;
    }

    public override bool? UseItem(Player player)
    {
        player.GetModPlayer<GeradosPlayer>().Mascote = Item.type;
        if (player.whoAmI == Main.myPlayer)
            player.AddBuff(Item.buffType, 3600);
        return true;
    }

    protected override void Descrever(List<string> linhas) => Textos.Mascote(linhas);

    public override void AddRecipes() => Receita(0, 8, TileID.WorkBenches);
}

[Autoload(false)]
public class LoreGerado : ItemGerado
{
    public LoreGerado(DefItem d) : base(d) { }

    protected override void Base()
    {
        Item.maxStack = 1;
        Item.width = Item.height = 24;
    }
}
