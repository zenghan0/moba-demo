using UnityEngine;

// 电脑英雄：每隔一小段时间看一次局势，按优先级选一件事做
public class BotHero : Hero
{
    [Header("性格")]
    public float reactionTime = 0.5f;
    public float retreatHealth = 0.3f;
    public float returnHealth = 0.85f;
    public float aimError = 1.4f;

    [Header("和玩家用同一个职业时，差多少")]
    public float healthShare = 0.63f;
    public float damageShare = 0.63f;
    public float slowerAttack = 1.3f;
    public float slowerSkills = 1.4f;
    public int ultimateLevel = 6;

    private float nextThinkTime;
    private bool retreating;
    private bool hunting;
    private bool shopping;
    private RuneSeal[] seals = { };

    // 电脑不会累也不会看错，所以数值要弱一些
    protected override void CopyNumbers(SkillSet kind)
    {
        base.CopyNumbers(kind);
        health = Mathf.RoundToInt(health * healthShare);
        attackDamage = Mathf.RoundToInt(attackDamage * damageShare);
        attackInterval *= slowerAttack;
        Hasten(1f - slowerSkills);
        rUnlockLevel = ultimateLevel;
    }

    // 找敌人时看多远。近战也要看得和远程差不多，不然会对着小兵发呆
    private float Reach => Mathf.Max(attackRange, 4.5f);

    void Start() { seals = FindObjectsByType<RuneSeal>(); }

    protected override void Think()
    {
        if (Time.time < nextThinkTime) return;
        nextThinkTime = Time.time + reactionTime;

        // 正在读条就等着。回城时挨打会自动中断，下次就能重新想办法
        if (Travel.Busy) return;

        if (ShouldRetreat())
        {
            Retreat();
            return;
        }

        if (TryShop()) return;
        if (TryWakeWard()) return;
        if (TryTeleport()) return;

        if (TryFightHero()) return;
        if (TryLastHit()) return;
        if (TryPush()) return;
        if (TryHunt()) return;
        FollowMinions();
    }

    // 1. 残血回家，血回够了再出来
    bool ShouldRetreat()
    {
        float ratio = (float)health / MaxHealth;
        if (ratio < retreatHealth) retreating = true;
        if (ratio > returnHealth) retreating = false;
        return retreating;
    }

    void Retreat()
    {
        Hero chaser = FindNearestEnemy<Hero>(7f);
        if (chaser != null) Skills.Escape(chaser);

        // 周围安全、离家又远，回城比走路快
        if (FlatDistance(spawnPoint) > 25f && FindNearestEnemy<Unit>(9f) == null) Travel.Recall();
        else MoveTo(spawnPoint);
    }

    // 在家就买装备。有了两件以后，下一笔钱留着去神秘商店雇人，雇完回城
    bool TryShop()
    {
        bool atHome = FlatDistance(spawnPoint) < 6f;
        if (atHome && !WantsHelper()) BuyAll(Shop.BaseItems);

        if (!shopping) shopping = atHome && WantsHelper() && Gold >= 350;
        if (!shopping) return false;

        // 路上碰到对方英雄，先不去了
        if (FindNearestEnemy<Hero>(9f) != null) return shopping = false;

        Shop shop = Shop.Near(this);
        if (shop == null || !shop.mystery)
        {
            MoveTo(Ground.Shops[isEnemy ? 1 : 0]);
            return true;
        }
        BuyAll(Shop.MysteryItems);
        shopping = false;
        Travel.Recall();
        return true;
    }

    [Header("镇守法阵")]
    // 镇守法阵被关了以后，至少过这么久才去重新打开，给对方留出进攻的时间
    public float wakeDelay = 40f;

    // 自己的镇守法阵被关了、人又在附近，就去符文开关上站着把它打开
    bool TryWakeWard()
    {
        foreach (RuneSeal seal in seals)
        {
            if (!seal.CanTurnOn || seal.field.isEnemy != isEnemy || seal.field.OffFor < wakeDelay) continue;
            if (FlatDistance(seal.transform.position) > 18f || FindNearestEnemy<Hero>(8f) != null) continue;
            MoveTo(seal.transform.position);
            return true;
        }
        return false;
    }

    bool WantsHelper()
    {
        int things = 0;
        foreach (ShopItem item in Shop.BaseItems) things += CountOf(item);
        foreach (Unit unit in All)
            if (unit is Mercenary hired && hired.Owner == this && !hired.IsDead) return false;
        return things >= 2;
    }

    // 每次挑买得最少的那样，买到买不起为止。护符和药水用在他身上看不出来，不买
    void BuyAll(ShopItem[] items)
    {
        while (items == Shop.MysteryItems || !WantsHelper())
        {
            ShopItem best = null;
            foreach (ShopItem item in items)
                if (item.price >= 200 && CanBuy(item) && (best == null || CountOf(item) < CountOf(best))) best = item;
            if (best == null || !Buy(best)) return;
        }
    }

    // 刚从家里出发、兵线又离得远时，传送过去
    bool TryTeleport()
    {
        if (FlatDistance(spawnPoint) > 8f || Travel.TeleportReadyIn > 0f) return false;

        Vector3 front = FrontPoint();
        if (FlatDistance(front) < 25f || IsDangerous(front)) return false;
        Travel.Teleport(front);
        return Travel.Busy;
    }

    // 2. 对方英雄在附近、自己不吃亏、也不在对方塔下时，跟它打
    bool TryFightHero()
    {
        Hero enemy = FindNearestEnemy<Hero>(9f);
        if (enemy == null || IsDangerous(enemy.transform.position)) return false;

        bool canKill = enemy.health < qDamage + attackDamage * 2;
        bool healthier = (float)health / MaxHealth + 0.15f >= (float)enemy.health / enemy.MaxHealth;
        if (!canKill && !healthier) return false;

        Vector2 miss = Random.insideUnitCircle * aimError;
        Vector3 aim = enemy.transform.position + new Vector3(miss.x, 0f, miss.y);

        Skills.AgainstHero(enemy, aim, canKill);

        Attack(enemy);
        return true;
    }

    // 3. 补刀：有小兵一下就能打死，就打它
    bool TryLastHit()
    {
        foreach (Unit unit in All)
        {
            if (!(unit is MinionAI) || !IsAttackable(unit)) continue;
            if (unit.health > attackDamage || !InRange(unit, Reach + 2f)) continue;
            if (IsDangerous(unit.transform.position)) continue;

            Attack(unit);
            return true;
        }

        return false;
    }

    // 4. 推线：打身边的小兵，安全时拆塔和基地
    bool TryPush()
    {
        Unit victim = FindNearestEnemy<MinionAI>(Reach + 1f);
        // 守店的佣兵是中立的，别去惹
        Mercenary hired = FindNearestEnemy<Mercenary>(Reach + 1f);
        if (victim == null && hired != null && !hired.IsNeutral) victim = hired;
        if (victim == null) victim = FindNearestEnemy<TowerHealth>(Reach + 4f);
        if (victim == null) victim = FindNearestEnemy<Guardian>(Reach + 3f);
        // 飞龙有护盾时先打岩甲兽
        if (victim is Guardian dragon && dragon.IsShielded)
        {
            RockBeast beast = FindNearestEnemy<RockBeast>(Reach + 9f);
            if (beast != null) victim = beast;
        }
        // 水晶在小湾里，离兵线远一些
        if (victim == null) victim = FindNearestEnemy<FrostTower>(Reach + 2f);
        if (victim == null) victim = FindNearestEnemy<Crystal>(Reach + 11f);
        if (victim == null) victim = FindNearestEnemy<Nexus>(Reach + 6f);
        if (victim == null || IsDangerous(victim.transform.position)) return false;

        if (victim is MinionAI) Skills.AgainstCrowd(victim);
        Attack(victim);
        return true;
    }

    // 5. 线上没事、血够、等级也够，就去打野怪
    bool TryHunt()
    {
        // 开打以后标准放宽，不然掉一点血就放弃，等于白打
        float enough = hunting ? 0.4f : 0.75f;
        Monster monster = FindNearestEnemy<Monster>(30f);
        hunting = monster != null && Level >= 4 && (float)health / MaxHealth > enough;
        if (!hunting) return false;

        Skills.AgainstCrowd(monster);
        if (InRange(monster, qRange * 0.7f)) CastQ(monster.transform.position);
        Attack(monster);
        return true;
    }

    // 6. 没事做就跟在最前面的己方小兵后面
    void FollowMinions()
    {
        Vector3 point = FrontPoint();
        MoveTo(IsDangerous(point) ? new Vector3(-1.5f, 0f, 0f) : point);
    }

    // 最前面的己方小兵身后一点的位置。前后不看坐标，看沿着兵线走了多远
    Vector3 FrontPoint()
    {
        // 没有小兵时，在自己的塔附近等
        float front = 38f;
        foreach (Unit unit in All)
            if (unit is MinionAI && unit.isEnemy == isEnemy)
                front = Mathf.Max(front, FromHome(unit) - 2.5f);

        return Ground.LanePoint(isEnemy ? Ground.LaneLength - front : front) + Vector3.left * 1.5f;
    }

    // 沿着兵线，从自己的基地算起走了多少米
    float FromHome(Unit unit)
    {
        float progress = Ground.LaneProgress(unit.transform.position);
        return isEnemy ? Ground.LaneLength - progress : progress;
    }

    // 某点在对方塔的射程里，而且没有足够的己方小兵帮忙扛塔
    bool IsDangerous(Vector3 point)
    {
        foreach (Unit unit in All)
        {
            if (!(unit is TowerHealth tower) || tower.isEnemy == isEnemy) continue;
            if (tower.FlatDistance(point) > tower.attackRange + 1f) continue;

            int helpers = 0;
            foreach (Unit other in All)
                if (other is MinionAI && other.isEnemy == isEnemy
                    && tower.InRange(other, tower.attackRange))
                    helpers++;

            if (helpers < 2) return true;
        }

        return false;
    }
}
