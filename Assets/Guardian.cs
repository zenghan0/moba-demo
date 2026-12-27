using System.Collections;
using UnityEngine;

// 守护者。该做什么由 GuardTeam 派任务，这里只负责怎么做：换地方、打架、撑不住就撤。
// 直接用这个类的是基地守护龙，岩甲兽在它的基础上改
public class Guardian : Unit
{
    [Header("攻击")]
    public int attackDamage = 24;
    public float attackRange = 5f;
    public float attackInterval = 1.8f;
    public float hitDelay = 0.45f;
    // 会打到目标周围这么大的一圈
    public float fireRadius = 2f;

    [Header("移动")]
    public float speed = 5f;
    public float sight = 11f;
    // 离守的地方多远就不再追
    public float leash = 13f;

    [Header("各个任务站在哪里")]
    public Vector3 sleepPost;
    public Vector3 crystalPost;
    public Vector3 restPost;
    public Vector3 basePost;

    [Header("撤退和守护增益")]
    // 守水晶时，血剩这么多就撤
    public float retreatRatio = 1f / 3f;
    // 最后一战前至少回到这么多血
    public float lastStandRatio = 0.5f;
    public float empoweredDamage = 1.15f;
    public float empoweredHaste = 1.15f;
    // 飞龙被岩甲兽保护时，只受这么多伤害
    public float shieldedShare = 0.4f;

    public Duty Duty { get; private set; } = Duty.Sleep;
    // 守水晶时血已经打到底，该撤了
    public bool IsWornOut { get; private set; }
    public bool IsAwake => Duty == Duty.HoldCrystal || Duty == Duty.LastStand;
    // 醒着、站好了、没倒下
    public bool IsReady => IsAwake && !moving && !IsDead && !(IsWornOut && Duty == Duty.HoldCrystal);
    public bool IsEmpowered { get; private set; }
    // 正在钻地突袭：打不到它，但还算在场，守护连线不断
    public bool IsRushing { get; private set; }
    public bool IsShielded => shield != null;
    // 有保护时被谁打了，队长要派岩甲兽去找他
    public event System.Action<Unit> HitWhileShielded;

    public override bool CanBeTargeted => base.CanBeTargeted && IsReady;
    public override bool ShowBar => base.ShowBar && IsReady;

    protected GuardianBody body { get; private set; }
    private Vector3 home;
    private Quaternion homeTurn;
    private bool moving;
    protected bool IsMoving => moving;
    private Coroutine move;
    private Unit target;
    private float nextAttackTime;
    private ParticleSystem aura;
    private GameObject auraRing;
    private Renderer shield;
    private Color shieldColor;
    private float shieldFlash;

    protected override void Awake()
    {
        base.Awake();
        body = GetComponentInChildren<GuardianBody>();
        home = transform.position;
        homeTurn = transform.rotation;
    }

    protected override void Update()
    {
        base.Update();
        if (shield != null)
        {
            // 平时很淡，挨打时亮一下
            shieldFlash = Mathf.MoveTowards(shieldFlash, 0f, Time.deltaTime * 3f);
            Color light = shieldColor * (0.5f + shieldFlash * 1.6f);
            light.a = 1f;
            shield.material.color = light;
            // 光圈总是正对镜头，从哪边看都像一个罩子
            shield.transform.rotation = Camera.main.transform.rotation;
        }
        if (IsReady) Fight();
        else if (!moving && !IsDead) GoHome();
    }

    // ---------- 任务 ----------

    public void TakeDuty(Duty duty)
    {
        if (duty == Duty) return;

        // 最后一战结束，说明水晶长好了：回满血，倒下的也重新站起来
        if (Duty == Duty.LastStand)
        {
            if (IsDead) transform.position = PostFor(duty);
            health = MaxHealth;
            IsWornOut = false;
        }
        if (duty == Duty.LastStand) health = Mathf.Max(health, Mathf.CeilToInt(MaxHealth * lastStandRatio));

        Duty = duty;
        target = null;
        if (move != null) StopCoroutine(move);
        IsRushing = false;
        move = StartCoroutine(TakePost(PostFor(duty)));
    }

    // 突袭之类的特殊动作：做完之前不能打它，它也不普通攻击
    protected void Rush(IEnumerator steps)
    {
        if (move != null) StopCoroutine(move);
        move = StartCoroutine(RushSteps(steps));
    }

    IEnumerator RushSteps(IEnumerator steps)
    {
        moving = IsRushing = true;
        yield return steps;
        moving = IsRushing = false;
    }

    protected bool TooFarFromHome(Vector3 place) { return Ground.Distance(place, home) > leash; }
    protected void Chase(Unit prey) { target = prey; }

    Vector3 PostFor(Duty duty)
    {
        switch (duty)
        {
            case Duty.HoldCrystal: return crystalPost;
            case Duty.Rest: return restPost;
            case Duty.LastStand: return basePost;
            default: return sleepPost;
        }
    }

    IEnumerator TakePost(Vector3 place)
    {
        moving = true;
        home = place;
        if (FlatDistance(place) > 0.5f) yield return Relocate(place);

        body.SetAwake(IsAwake);
        if (IsAwake) Arrive();
        moving = false;
    }

    // 飞过去：先抬高，再落下。在天上时打不到它
    protected virtual IEnumerator Relocate(Vector3 place)
    {
        body.SetAwake(true);
        Vector3 from = transform.position;
        place.y = from.y = footHeight;
        float time = Mathf.Max(1.2f, Ground.Distance(from, place) / 13f);

        for (float t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            float smooth = Mathf.SmoothStep(0f, 1f, t);
            transform.position = Vector3.Lerp(from, place, smooth) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 3.5f;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(place - from), 300f * Time.deltaTime);
            yield return null;
        }
        transform.position = place;
    }

    protected virtual void Arrive()
    {
        nextAttackTime = Time.time + 1.5f;
        Effects.Shockwave(transform.position, BarColor, 5f, 0.8f);
        Effects.Burst(Center, BarColor, 60, 8f, 0.4f, 0.8f);
    }

    // 守水晶时不会被打死：血到底就撤，留着力气守基地
    protected override void LoseHealth(int amount, Unit attacker)
    {
        if (Duty == Duty.HoldCrystal)
        {
            int floor = Mathf.CeilToInt(MaxHealth * retreatRatio);
            amount = Mathf.Min(amount, health - floor);
            IsWornOut = health - amount <= floor;
        }
        base.LoseHealth(amount, attacker);
    }

    // ---------- 守护增益 ----------

    // 飞龙罩上一层淡淡的金色护盾
    public void SetShield(bool on, Color color)
    {
        if (on == IsShielded) return;
        if (!on)
        {
            Destroy(shield.gameObject);
            shield = null;
            return;
        }
        GameObject dome = Effects.AddRing(transform, color, 2.3f);
        dome.name = "Shield";
        dome.transform.position = Center + Vector3.up;
        shield = dome.GetComponent<Renderer>();
        shieldColor = color;
        shieldFlash = 1f;
    }

    public override void TakeDamage(int amount, Unit attacker = null)
    {
        if (!IsShielded || !CanBeTargeted)
        {
            base.TakeDamage(amount, attacker);
            return;
        }
        if (shieldFlash < 0.3f) Effects.Burst(Center, shieldColor, 12, 6f, 0.25f, 0.35f);
        shieldFlash = 1f;
        base.TakeDamage(Mathf.CeilToInt(amount * shieldedShare), attacker);
        HitWhileShielded?.Invoke(attacker);
    }

    public void SetEmpowered(bool on, Color color)
    {
        if (on == IsEmpowered) return;
        IsEmpowered = on;

        if (on)
        {
            aura = Effects.AddSparkles(transform, color, 40f, 0.35f);
            auraRing = Effects.AddRing(transform, color * 0.45f, radius + 1.1f);
            Effects.Shockwave(transform.position, color, 4f, 0.8f);
            return;
        }
        Effects.Release(aura);
        Destroy(auraRing);
    }

    // ---------- 打架 ----------

    void Fight()
    {
        if (!IsValidTarget(target) || target.FlatDistance(home) > leash || target.IsHiddenFrom(this))
        {
            target = FindNearestEnemy<Unit>(sight);
            if (target != null && target.FlatDistance(home) > leash) target = null;
        }

        if (target == null) GoHome();
        else if (!InRange(target, attackRange)) MoveTowards(target.transform.position, speed);
        else
        {
            Vector3 toward = target.transform.position - transform.position;
            toward.y = 0f;
            if (toward != Vector3.zero)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toward), 360f * Time.deltaTime);
            if (Time.time >= nextAttackTime) StartCoroutine(Shoot(target.transform.position));
        }
    }

    void GoHome()
    {
        if (FlatDistance(home) > 0.1f) MoveTowards(home, speed);
        else transform.rotation = Quaternion.RotateTowards(transform.rotation, homeTurn, 180f * Time.deltaTime);
    }

    // 先蓄力，再朝那个地方打。打的是地方不是人，走开就能躲掉
    IEnumerator Shoot(Vector3 place)
    {
        nextAttackTime = Time.time + (IsEmpowered ? attackInterval / empoweredHaste : attackInterval);
        body.Attack(hitDelay);
        ShowWarning(place);
        yield return new WaitForSeconds(hitDelay);
        if (!IsReady) yield break;
        ShowHit(place);
        HurtAround(place, fireRadius, IsEmpowered ? Mathf.RoundToInt(attackDamage * empoweredDamage) : attackDamage);
    }

    protected void HurtAround(Vector3 place, float range, int damage)
    {
        // 从后往前数，因为单位死亡时可能会离开这个列表
        for (int i = All.Count - 1; i >= 0; i--)
            if (IsFoe(All[i]) && IsValidTarget(All[i]) && All[i].FlatDistance(place) <= range + All[i].radius)
                All[i].TakeDamage(damage, this);
    }

    // 每种守护者的攻击长得不一样，伤害的算法一样。龙仰头就是预告，不用另外画
    protected virtual void ShowWarning(Vector3 place) { }

    protected virtual void ShowHit(Vector3 place)
    {
        Vector3 mouth = body.mouth.position;
        for (int i = 1; i <= 5; i++)
            Effects.Burst(Vector3.Lerp(mouth, place, i / 5f), BarColor, 10, 2.5f, 0.35f + i * 0.12f, 0.45f);
        Effects.Shockwave(place, BarColor, fireRadius, 0.45f);
    }

    // 只是倒下，不删除：水晶长好后还要回来
    protected override void Die()
    {
        target = null;
        body.Fall();
    }
}
