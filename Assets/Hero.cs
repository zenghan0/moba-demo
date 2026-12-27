using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 野怪给的增益：紫焰是灼烧、回血、加速，黄岩是减伤。暗影来自隐身药水
public enum BuffKind { Violet, Amber, Shadow }

// 英雄的共同能力：移动、普攻、技能冷却、升级、复活。
// 它只负责“怎么做”。“什么时候做”由子类决定：玩家看键鼠（HeroMovement），电脑看局势（BotHero）；
// “会什么技能”由身上的 SkillSet 决定，所以同一个职业谁都能用
public abstract class Hero : Unit
{
    // 现在是什么职业。下面这些数值开局时从它那里抄过来，之后升级、买装备只改这里的
    public SkillSet Skills { get; private set; }

    [NonSerialized] public float speed, attackRange, attackInterval, hitDelay, regenPerSecond;
    [NonSerialized] public int attackDamage;
    [NonSerialized] public bool melee;
    [NonSerialized] public float qCooldown, qRange, wCooldown, wRadius, eCooldown, eDistance, eSpeed, rCooldown, rRange;
    [NonSerialized] public int qDamage, wDamage, rDamage, rUnlockLevel;
    [NonSerialized] public int healthPerLevel, damagePerLevel, skillDamagePerLevel;

    [Header("升级、回血和复活")]
    public int maxLevel = 10;
    public float baseHealPerSecond = 80f;
    public float baseHealRadius = 6f;
    public float respawnTime = 5f;

    // 复活后免费疾跑几秒
    public float respawnSprint = 3f;

    [Header("金币")]
    public float goldPerSecond = 1f;

    [Header("紫焰增益：回血、加速、灼烧")]
    public float buffRegenRatio = 0.015f;
    public float buffSpeedBonus = 0.2f;
    public int burnDamage = 10;
    public int burnPerLevel = 2;

    [Header("黄岩增益：减伤")]
    public float amberReduction = 0.2f;

    public int Level { get; private set; } = 1;
    public int Exp { get; private set; }
    public int ExpToNext => 60 + 40 * Level;
    public int LastHits { get; private set; }
    public int Kills { get; private set; }
    public int Deaths { get; private set; }
    public float QReadyIn => Mathf.Max(0f, qReadyTime - Time.time);
    public float WReadyIn => Mathf.Max(0f, wReadyTime - Time.time);
    public float EReadyIn => Mathf.Max(0f, eReadyTime - Time.time);
    public float RReadyIn => Mathf.Max(0f, rReadyTime - Time.time);
    public bool RUnlocked => Level >= rUnlockLevel;
    public float RespawnIn => Mathf.Max(0f, respawnAt - Time.time);
    // 回城和传送单独写在 HeroTravel 里
    public HeroTravel Travel { get; private set; }
    // 疾跑写在 Sprint 里
    public Sprint Sprint { get; private set; }
    // 流光和光翼的颜色，每个英雄不一样
    public Color Glow => Skills != null ? Skills.Glow : Color.white;
    public Vector3 SpawnPoint => spawnPoint;
    public Unit CurrentTarget => attackTarget;

    private Vector3 target;
    private Unit attackTarget;
    private float nextAttackTime;
    private float qReadyTime;
    private float wReadyTime;
    private float eReadyTime;
    private float rReadyTime;
    private bool attackMoving;
    private Vector3 dashDirection;
    private float dashRemaining;
    private float dashSpeed;
    private float healBuffer;
    protected Vector3 spawnPoint;
    private float respawnAt;

    // 子类在这里决定这一帧要下什么命令
    protected abstract void Think();

    public float MoveSpeed => speed * Skills.SpeedFactor * (Has(BuffKind.Violet) ? 1f + buffSpeedBonus : 1f);
    // 算上疾跑，现在实际能跑多快
    public float RunSpeed => MoveSpeed * Sprint.Boost;
    public bool CanAttack => Skills.CanAttack;

    protected override void Awake()
    {
        base.Awake();
        spawnPoint = transform.position;
        target = spawnPoint;
        Travel = GetComponent<HeroTravel>();
        Sprint = gameObject.AddComponent<Sprint>();
    }

    // 变成某个职业：换上它的身体，抄下它的数值
    public void Become(SkillSet kind)
    {
        // 第一次是场景里摆着的那个模型
        Transform old = Skills != null ? Skills.transform : GetComponentInChildren<UnitAnimator>()?.transform;
        if (old != null)
        {
            // Destroy 要到这一帧结束才生效，先关掉、挪走，免得还被当成自己的一部分
            old.gameObject.SetActive(false);
            old.SetParent(null);
            Destroy(old.gameObject);
        }

        Skills = Instantiate(kind, transform);
        Skills.name = "Model";
        Skills.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        Skills.Begin(this);
        CopyNumbers(kind);
        MaxHealth = health;
        FindBody();
        Sprint.NewWings();
    }

    protected virtual void CopyNumbers(SkillSet kind)
    {
        health = kind.health;
        barHeight = kind.barHeight;
        speed = kind.speed;
        attackRange = kind.attackRange;
        attackDamage = kind.attackDamage;
        attackInterval = kind.attackInterval;
        melee = kind.melee;
        hitDelay = kind.hitDelay;
        regenPerSecond = kind.regenPerSecond;
        qCooldown = kind.qCooldown;
        qRange = kind.qRange;
        qDamage = kind.qDamage;
        wCooldown = kind.wCooldown;
        wRadius = kind.wRadius;
        wDamage = kind.wDamage;
        eCooldown = kind.eCooldown;
        eDistance = kind.eDistance;
        eSpeed = kind.eSpeed;
        rUnlockLevel = kind.rUnlockLevel;
        rCooldown = kind.rCooldown;
        rRange = kind.rRange;
        rDamage = kind.rDamage;
        healthPerLevel = kind.healthPerLevel;
        damagePerLevel = kind.damagePerLevel;
        skillDamagePerLevel = kind.skillDamagePerLevel;
    }

    protected override void Update()
    {
        base.Update();
        // 还没选好人物时什么都不做
        if (IsDead || Skills == null) return;
        // 时间停了，按键却还能按，所以要单独拦住
        GameManager game = GameManager.Instance;
        if (game != null && (game.IsOver || game.IsPaused)) return;

        Regenerate();
        EarnSlowly();

        if (dashRemaining > 0f)
        {
            Dash();
            return;
        }

        Think();

        // 冲刺在下一帧开始移动
        if (dashRemaining <= 0f)
            MoveAndAttack();
    }

    // ---------- 命令：子类通过这些方法指挥英雄 ----------

    protected void MoveTo(Vector3 point)
    {
        Travel.Interrupt();
        attackTarget = null;
        attackMoving = false;
        point.y = transform.position.y;
        target = KeepOutOfStructures(point, Vector3.zero, 0f);
    }

    // 走向某点，路上遇到敌人就停下来打
    protected void AttackMoveTo(Vector3 point)
    {
        MoveTo(point);
        attackMoving = true;
    }

    protected void Attack(Unit unit)
    {
        Travel.Interrupt();
        attackTarget = unit;
        attackMoving = false;
    }

    public void Stop()
    {
        MoveTo(transform.position);
    }

    // 一下子出现在某个地方
    public void AppearAt(Vector3 point)
    {
        transform.position = KeepOutOfStructures(point, Vector3.zero, 0f);
        Stop();
    }

    public bool IsAttackable(Unit unit)
    {
        return IsValidTarget(unit) && IsFoe(unit);
    }

    // ---------- 金币和买东西 ----------

    public int Gold { get; private set; }
    private float goldBuffer;
    // 每样东西买过几次
    private readonly Dictionary<ShopItem, int> bag = new Dictionary<ShopItem, int>();

    // 什么都不做也有一点零钱，落后的一方不至于一直买不起
    void EarnSlowly()
    {
        goldBuffer += goldPerSecond * Time.deltaTime;
        int whole = Mathf.FloorToInt(goldBuffer);
        goldBuffer -= whole;
        Gold += whole;
    }

    public int CountOf(ShopItem item)
    {
        return bag.TryGetValue(item, out int count) ? count : 0;
    }

    public bool CanBuy(ShopItem item)
    {
        Shop shop = Shop.Near(this);
        return !IsDead && shop != null && shop.Sells(item) && Gold >= item.price && CountOf(item) < item.limit && item.blocked(this) == "";
    }

    // 买成了返回 true。先检查，再扣钱，最后才给东西
    public bool Buy(ShopItem item)
    {
        if (!CanBuy(item)) return false;

        Gold -= item.price;
        bag[item] = CountOf(item) + 1;
        item.effect(this);
        Effects.Shockwave(transform.position, new Color(1f, 0.8f, 0.3f), 1.8f, 0.5f);
        Effects.Burst(Center, new Color(1f, 0.8f, 0.3f), 30, 5f, 0.3f, 0.6f);
        return true;
    }

    // 永久变强，死了也不会掉
    public void Strengthen(int moreHealth, int moreDamage, float moreSpeed)
    {
        MaxHealth += moreHealth;
        health += moreHealth;
        attackDamage += moreDamage;
        speed += moreSpeed;
    }

    // 装备带来的减伤
    [HideInInspector] public float itemReduction;

    public void Harden(float share) { itemReduction += share; }

    public void Hasten(float share)
    {
        qCooldown *= 1f - share;
        wCooldown *= 1f - share;
        eCooldown *= 1f - share;
        rCooldown *= 1f - share;
    }

    // ---------- 增益 ----------

    // 每种增益到什么时候结束，下标就是 BuffKind 的编号。每种各算各的，可以同时有
    private readonly float[] buffEnds = new float[3];

    public float BuffLeft(BuffKind kind)
    {
        return Mathf.Max(0f, buffEnds[(int)kind] - Time.time);
    }

    public bool Has(BuffKind kind)
    {
        return BuffLeft(kind) > 0f;
    }

    public static Color BuffColor(BuffKind kind)
    {
        if (kind == BuffKind.Shadow) return new Color(0.35f, 0.5f, 0.75f);
        return kind == BuffKind.Violet ? new Color(0.68f, 0.28f, 1f) : new Color(1f, 0.7f, 0.12f);
    }

    // 等级越高烧得越疼
    public int BurnDamage => burnDamage + burnPerLevel * Level;

    public void GainBuff(BuffKind kind, float seconds)
    {
        if (IsDead) return;

        // 还没结束就又拿到，只重新计时，不再多开一份光点
        bool isNew = !Has(kind);
        buffEnds[(int)kind] = Time.time + seconds;

        Effects.Shockwave(transform.position, BuffColor(kind), 2.4f, 0.7f);
        Effects.Burst(Center, BuffColor(kind), 40, 6f, 0.35f, 0.7f);
        if (isNew) StartCoroutine(GlowWhileBuffed(kind));
    }

    IEnumerator GlowWhileBuffed(BuffKind kind)
    {
        ParticleSystem sparkles = Effects.AddSparkles(transform, BuffColor(kind), 22f, 0.28f);
        while (Has(kind))
        {
            // 躲进草丛时不能被光点出卖
            ParticleSystem.EmissionModule emission = sparkles.emission;
            emission.enabled = !OutOfSight;
            yield return null;
        }
        Effects.Release(sparkles);
    }

    public override void TakeDamage(int amount, Unit attacker = null)
    {
        if (Skills != null) amount = Skills.Soften(amount);
        amount = Mathf.CeilToInt(amount * (1f - itemReduction));
        if (Has(BuffKind.Amber)) amount = Mathf.CeilToInt(amount * (1f - amberReduction));
        foreach (Unit unit in All)
            if (unit is Mercenary guard && guard.Owner == this) amount = guard.Cover(amount, attacker);
        base.TakeDamage(amount, attacker);
    }

    // 上一次掉血是什么时候，站符文开关时要看
    public float LastHurtTime { get; private set; } = -99f;

    protected override void LoseHealth(int amount, Unit attacker)
    {
        LastHurtTime = Time.time;
        Travel.OnHurt();
        base.LoseHealth(amount, attacker);
    }

    // ---------- 草丛 ----------

    // 玩家现在看不见这个英雄（血条和小地图也要跟着隐藏）
    public bool OutOfSight { get; private set; }
    private float revealedUntil;
    // 上一次打中别人是什么时候
    public float LastHitTime { get; private set; } = -99f;

    public void Reveal(float seconds)
    {
        revealedUntil = Time.time + seconds;
        LastHitTime = Time.time;
        // 药水只要动了手就失效
        buffEnds[(int)BuffKind.Shadow] = 0f;
    }

    // 喝了隐身药水，或者躲在草丛里、刚才没动手、对方也没有人在同一片草丛，才算藏住了
    public override bool IsHiddenFrom(Unit viewer)
    {
        if (Has(BuffKind.Shadow)) return true;
        Bush bush = Bush.At(transform.position);
        if (bush == null || Time.time < revealedUntil) return false;

        foreach (Unit unit in All)
            if (unit.isEnemy == viewer.isEnemy && !unit.IsDead && bush.Contains(unit.transform.position))
                return false;

        return true;
    }

    void LateUpdate()
    {
        Hero player = HeroMovement.Instance;
        if (IsDead || player == null || player.isEnemy == isEnemy) return;

        bool hidden = IsHiddenFrom(player);
        if (hidden == OutOfSight) return;
        OutOfSight = hidden;
        SetVisible(!hidden);
    }

    // ---------- 移动和普攻 ----------

    void MoveAndAttack()
    {
        if (attackTarget != null
            && (!IsValidTarget(attackTarget) || attackTarget.IsHiddenFrom(this)))
            attackTarget = null;

        // 攻击移动时，目标死后继续找下一个，没有敌人就接着走
        Unit victim = attackTarget;
        if (victim == null && attackMoving)
            victim = FindNearestEnemy<Unit>(melee ? 5f : attackRange);

        if (victim == null)
        {
            MoveTowards(target, RunSpeed);
            return;
        }

        // 目标死后英雄停在原地
        if (!attackMoving) target = transform.position;

        if (!InRange(victim, attackRange))
        {
            MoveTowards(victim.transform.position, RunSpeed);
            return;
        }

        Face(victim.transform.position - transform.position);

        if (CanAttack && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackInterval;
            PlayAction("Attack");

            if (melee)
                StartCoroutine(Slash(victim));
            else
                Skills.Strike(victim);
        }
    }

    // 先挥剑，等剑落到敌人身上再扣血
    IEnumerator Slash(Unit victim)
    {
        SwordTrail sword = GetComponentInChildren<SwordTrail>();
        if (sword != null) sword.Swing(0.45f);

        yield return new WaitForSeconds(hitDelay);

        // 等待的这段时间里，自己可能死了，敌人也可能死了或跑远了
        if (IsDead || !IsValidTarget(victim) || !InRange(victim, attackRange + 1f))
            yield break;

        Skills.Strike(victim);
    }

    void Face(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(direction);
    }

    // ---------- 技能 ----------

    // 四个技能的流程一样：冷却好了才能放，放成了才开始冷却。具体做什么交给职业
    public void CastQ(Vector3 aim) { if (QReadyIn <= 0f && Skills.CastQ(aim)) qReadyTime = Time.time + qCooldown; }
    public void CastW(Vector3 aim) { if (WReadyIn <= 0f && Skills.CastW(aim)) wReadyTime = Time.time + wCooldown; }
    public void CastE(Vector3 aim) { if (EReadyIn <= 0f && Skills.CastE(aim)) eReadyTime = Time.time + eCooldown; }
    public void CastR(Vector3 aim) { if (RUnlocked && RReadyIn <= 0f && Skills.CastR(aim)) rReadyTime = Time.time + rCooldown; }

    // 从英雄指向某点的水平方向
    Vector3 DirectionTo(Vector3 point)
    {
        Vector3 direction = point - transform.position;
        direction.y = 0f;
        return direction.sqrMagnitude < 0.01f ? transform.forward : direction.normalized;
    }

    // 转过去面对某点，返回那个方向
    public Vector3 TurnTo(Vector3 point)
    {
        Vector3 direction = DirectionTo(point);
        Face(direction);
        return direction;
    }

    // 沿一个方向冲出去，脸朝哪边不变，所以也能用来后退
    public void DashTo(Vector3 direction, float distance, float pace, Color color)
    {
        dashDirection = direction;
        dashRemaining = distance;
        dashSpeed = pace;
        Effects.Shockwave(transform.position, color, 1.2f);
        StartCoroutine(DashTrail(color));
    }

    // 冲刺时身后留下光带和光点，冲完再停
    IEnumerator DashTrail(Color color)
    {
        GameObject holder = new GameObject("DashTrail");
        holder.transform.SetParent(transform, false);
        Effects.AddTrail(holder, color, 1.2f, 0.35f);
        ParticleSystem sparkles = Effects.AddSparkles(holder.transform, color, 200f, 0.4f);

        while (dashRemaining > 0f) yield return null;

        Effects.Release(sparkles);
        holder.transform.SetParent(null, true);
        Destroy(holder, 0.5f);
    }

    void Dash()
    {
        float step = Mathf.Min(dashSpeed * Time.deltaTime, dashRemaining);
        dashRemaining -= step;
        transform.position = KeepOutOfStructures(
            transform.position + dashDirection * step, dashDirection, 0f
        );
        if (attackTarget == null && !attackMoving) target = transform.position;
    }

    // ---------- 回血、升级、死亡 ----------

    void Regenerate()
    {
        bool atBase = FlatDistance(spawnPoint) <= baseHealRadius;
        float rate = atBase ? baseHealPerSecond : Skills.RegenRate;
        if (Has(BuffKind.Violet)) rate += MaxHealth * buffRegenRatio;
        healBuffer += rate * Time.deltaTime;

        int whole = Mathf.FloorToInt(healBuffer);
        healBuffer -= whole;
        health = Mathf.Min(MaxHealth, health + whole);
    }

    // 敌方单位死亡时调用：补刀拿全部经验，在附近只拿一半
    public void OnEnemyDied(Unit unit, bool killedByHero)
    {
        if (killedByHero && unit is MinionAI) LastHits++;
        if (killedByHero && unit is Hero) Kills++;
        if (killedByHero && unit is Monster monster) GainBuff(monster.gift, monster.buffSeconds);

        // 金币只给最后一刀，这就是“补刀”
        if (killedByHero)
        {
            Gold += unit.GoldReward;
            Effects.Burst(unit.Center, new Color(1f, 0.8f, 0.25f), 12, 4f, 0.25f, 0.6f);
        }

        if (killedByHero)
            GainExp(unit.expReward);
        else if (!IsDead && InRange(unit, 12f))
            GainExp(unit.expReward / 2);
    }

    void GainExp(int amount)
    {
        if (Level >= maxLevel) return;
        Exp += amount;

        while (Level < maxLevel && Exp >= ExpToNext)
        {
            Exp -= ExpToNext;
            Level++;
            MaxHealth += healthPerLevel;
            if (!IsDead) health += healthPerLevel;
            attackDamage += damagePerLevel;
            qDamage += skillDamagePerLevel;
            wDamage += skillDamagePerLevel;
            rDamage += skillDamagePerLevel * 2;

            if (!IsDead)
            {
                Color light = new Color(1f, 0.9f, 0.5f);
                Effects.Shockwave(transform.position, light, 1.8f, 0.7f);
                Effects.Burst(Center, light, 30, 5f, 0.3f, 0.8f);
            }
        }

        if (Level >= maxLevel) Exp = 0;
    }

    protected override void Die()
    {
        Deaths++;
        Travel.Interrupt();
        // 死了增益就没了
        for (int i = 0; i < buffEnds.Length; i++) buffEnds[i] = 0f;
        dashRemaining = 0f;
        attackTarget = null;
        attackMoving = false;
        StartCoroutine(Respawn());
    }

    IEnumerator Respawn()
    {
        float wait = respawnTime + Level;
        respawnAt = Time.time + wait;

        // 先播放倒下的动作，再隐藏身体
        float bodyTime = Body != null ? 1.5f : 0f;
        PlayAction("Die");
        yield return new WaitForSeconds(bodyTime);
        SetVisible(false);

        yield return new WaitForSeconds(wait - bodyTime);

        transform.position = spawnPoint;
        target = spawnPoint;
        health = MaxHealth;
        SetVisible(true);
        PlayAction("Idle");
        Sprint.Give(respawnSprint);
    }

    void SetVisible(bool visible)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = visible;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = visible;
    }
}
