using System.Collections;
using UnityEngine;

public enum Trade { Heavy, Archer, Healer }

// 商店旁的佣兵。没人雇时是中立的，守着商店：不主动打人，动了一个，三个一起还手。
// 被雇走以后跟着主人打；倒下后过一阵子，又会有人回到原位等下一个雇主
public class Mercenary : Unit
{
    [Header("战斗")]
    public Trade trade;
    public int attackDamage = 14;
    public float attackRange = 1.2f;
    public float attackInterval = 1.2f;
    public float hitDelay = 0.3f;
    public float speed = 5.5f;

    [Header("守店")]
    public float leash = 9f;
    public float returnTime = 45f;

    [Header("被雇以后")]
    public float sight = 8f;
    // 主人每升一级，雇的时候就多这么多
    public int healthPerLevel = 25;
    public int damagePerLevel = 2;
    // 站在主人身边的哪个位置
    public Vector3 place;

    [Header("专长")]
    // 重甲：替主人挡下的伤害比例
    public float shield = 0.25f;
    // 治疗：每次回多少血，隔多久一次
    public int heal = 35;
    public float healInterval = 4f;

    private static readonly Color Yellow = new Color(1f, 0.8f, 0.12f);
    private static readonly Color Green = new Color(0.4f, 1f, 0.5f);

    public Hero Owner { get; private set; }
    public override bool IsNeutral => Owner == null;
    // 血条一直是黄色，一眼就能认出佣兵。跟了谁，看细边、脚下光圈和子弹的颜色
    public override Color BarColor => Yellow;
    public override Color BorderColor => IsNeutral ? base.BorderColor : base.BarColor;
    private Color SideColor => IsNeutral ? Yellow : base.BarColor;
    // 在原位闲着，才能被雇走
    public bool IsForHire => IsNeutral && !IsDead && target == null;

    private Vector3 home;
    private Quaternion homeTurn;
    private int baseHealth;
    private int baseDamage;
    private Unit target;
    private float nextAttackTime;
    private float nextHealTime;
    private float healBuffer;
    private GameObject ring;

    protected override void Awake()
    {
        base.Awake();
        home = transform.position;
        homeTurn = transform.rotation;
        baseHealth = MaxHealth;
        baseDamage = attackDamage;
    }

    protected override void Update()
    {
        base.Update();
        if (IsDead) return;

        if (IsNeutral) GuardShop();
        else FollowOwner();
    }

    // ---------- 守店 ----------

    void GuardShop()
    {
        if (!IsValidTarget(target) || target.FlatDistance(home) > leash || target.IsHiddenFrom(this)) target = null;

        if (target != null) Fight();
        else if (FlatDistance(home) > 0.1f) MoveTowards(home, speed);
        else transform.rotation = Quaternion.RotateTowards(transform.rotation, homeTurn, 240f * Time.deltaTime);

        // 没人惹了，每秒回四分之一的血
        if (target != null || health >= MaxHealth) return;
        healBuffer += MaxHealth * 0.25f * Time.deltaTime;
        int whole = Mathf.FloorToInt(healBuffer);
        healBuffer -= whole;
        Heal(whole);
    }

    public override void TakeDamage(int amount, Unit attacker = null)
    {
        base.TakeDamage(amount, attacker);
        if (!IsNeutral || attacker == null) return;

        // 喊上守同一家店的人
        foreach (Unit unit in All)
            if (unit is Mercenary friend && friend.IsNeutral && !friend.IsDead
                && friend.target == null && Ground.Distance(friend.home, home) < 12f)
                friend.target = attacker;
    }

    // ---------- 雇佣 ----------

    public void Join(Hero owner)
    {
        Owner = owner;
        isEnemy = owner.isEnemy;
        MaxHealth = health = baseHealth + healthPerLevel * owner.Level;
        attackDamage = baseDamage + damagePerLevel * owner.Level;
        ring = Effects.AddRing(transform, SideColor * 0.5f, 0.9f);
        Effects.Shockwave(transform.position, SideColor, 2f, 0.6f);
    }

    void FollowOwner()
    {
        // 主人回城或传送走了，跟过去
        if (!Owner.IsDead && FlatDistance(Owner.transform.position) > 17f)
        {
            Effects.Burst(Center, SideColor, 20, 5f, 0.3f, 0.5f);
            transform.position = KeepOutOfStructures(Owner.transform.position + place, Vector3.zero, 0f);
            Effects.Burst(Center, SideColor, 20, 5f, 0.3f, 0.5f);
            target = null;
        }

        if (trade == Trade.Healer) HealFriends();

        // 主人倒下了，先回家等他
        Vector3 post = (Owner.IsDead ? Owner.SpawnPoint : Owner.transform.position) + place;
        if (!IsWorthFighting(target, post)) target = FindTarget(post);

        if (target != null) Fight();
        else if (FlatDistance(post) > 0.6f) MoveTowards(post, Mathf.Max(speed, Owner.RunSpeed) + 0.3f);
    }

    // 不离开主人太远，也不替主人去招惹野怪和守店的佣兵
    bool IsWorthFighting(Unit unit, Vector3 post)
    {
        return IsValidTarget(unit) && IsFoe(unit) && !unit.IsHiddenFrom(this)
            && unit.FlatDistance(post) <= sight + unit.radius
            && (!unit.IsNeutral || unit == Owner.CurrentTarget);
    }

    // 主人在打谁就帮着打谁，否则打最近的
    Unit FindTarget(Vector3 post)
    {
        if (IsWorthFighting(Owner.CurrentTarget, post)) return Owner.CurrentTarget;

        Unit best = null;
        foreach (Unit unit in All)
            if (IsWorthFighting(unit, post) && (best == null || FlatDistance(unit.transform.position) < FlatDistance(best.transform.position)))
                best = unit;
        return best;
    }

    void HealFriends()
    {
        if (Time.time < nextHealTime) return;

        // 主人和主人雇的人里，谁伤得最重就治谁
        Unit worst = null;
        foreach (Unit unit in All)
        {
            bool friend = unit == Owner || unit is Mercenary other && other.Owner == Owner;
            if (!friend || unit.IsDead || !InRange(unit, 9f) || Hurt(unit) < 0.12f) continue;
            if (worst == null || Hurt(unit) > Hurt(worst)) worst = unit;
        }
        if (worst == null) return;

        nextHealTime = Time.time + healInterval;
        PlayAction("Shoot");
        worst.Heal(heal);
        Effects.Shockwave(worst.transform.position, Green, 1.5f, 0.5f);
        Effects.Burst(worst.Center, Green, 25, 3f, 0.3f, 0.7f);
    }

    static float Hurt(Unit unit) { return 1f - (float)unit.health / unit.MaxHealth; }

    // 替主人挡下一部分，返回还剩多少要主人自己扛
    public int Cover(int amount, Unit attacker)
    {
        if (trade != Trade.Heavy || IsDead || FlatDistance(Owner.transform.position) > 6f) return amount;

        int mine = Mathf.RoundToInt(amount * shield);
        if (mine > 0) TakeDamage(mine, attacker);
        return amount - mine;
    }

    // ---------- 打架 ----------

    void Fight()
    {
        if (!InRange(target, attackRange))
        {
            MoveTowards(target.transform.position, speed);
            return;
        }

        Vector3 toward = target.transform.position - transform.position;
        toward.y = 0f;
        if (toward != Vector3.zero) transform.rotation = Quaternion.LookRotation(toward);
        if (Time.time < nextAttackTime) return;

        nextAttackTime = Time.time + attackInterval;
        PlayAction(trade == Trade.Heavy ? "Attack" : "Shoot");
        StartCoroutine(Strike(target));
    }

    IEnumerator Strike(Unit victim)
    {
        yield return new WaitForSeconds(hitDelay);
        if (IsDead || !IsValidTarget(victim) || !IsFoe(victim)) yield break;

        if (trade != Trade.Heavy) Projectile.LaunchAt(this, victim, attackDamage, trade == Trade.Healer ? Green : SideColor);
        else if (InRange(victim, attackRange + 1f))
        {
            Effects.Burst(victim.Center, Color.white, 10, 5f, 0.22f, 0.3f);
            victim.TakeDamage(attackDamage, this);
        }
    }

    // ---------- 倒下和回来 ----------

    protected override void Die()
    {
        target = null;
        if (ring != null) Destroy(ring);
        GetComponent<Collider>().enabled = false;
        StartCoroutine(ComeBack());
    }

    IEnumerator ComeBack()
    {
        PlayAction("Die");
        yield return new WaitForSeconds(1.6f);
        Show(false);
        yield return new WaitForSeconds(returnTime);

        // 换了一个人，和原来的雇主没关系了
        Owner = null;
        isEnemy = false;
        MaxHealth = health = baseHealth;
        attackDamage = baseDamage;
        transform.SetPositionAndRotation(home, homeTurn);
        Show(true);
        PlayAction("Idle");
        GetComponent<Collider>().enabled = true;
        Effects.Shockwave(home, Yellow, 2f, 0.6f);
    }

    void Show(bool visible)
    {
        foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.enabled = visible;
    }
}
