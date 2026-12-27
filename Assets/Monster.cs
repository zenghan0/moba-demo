using System.Collections;
using UnityEngine;

// 中立野怪：平时不理人，挨打才还手，被引得太远就回家回血。击杀它的英雄得到经验和增益
public class Monster : Unit
{
    [Header("战斗")]
    public int attackDamage = 26;
    public float attackRange = 1.6f;
    public float attackInterval = 1.4f;
    public float hitDelay = 0.4f;
    public float speed = 3.2f;
    // 离家多远就放弃追赶
    public float leash = 7f;

    [Header("奖励和重生")]
    public BuffKind gift;
    public float buffSeconds = 60f;
    public float respawnTime = 75f;
    public int healthPerRespawn = 80;
    public Sprite face;

    private GolemBody golem;
    private Vector3 home;
    private Quaternion homeTurn;
    private Unit target;
    private float nextAttackTime;
    private float healBuffer;

    public override bool IsNeutral => true;
    public override Color BarColor => Hero.BuffColor(gift);

    protected override void Awake()
    {
        base.Awake();
        golem = GetComponentInChildren<GolemBody>();
        home = transform.position;
        homeTurn = transform.rotation;
    }

    protected override void Update()
    {
        base.Update();
        if (IsDead) return;

        if (!IsValidTarget(target) || target.FlatDistance(home) > leash || target.IsHiddenFrom(this))
            target = null;

        if (target == null) GoHome();
        else if (!InRange(target, attackRange)) MoveTowards(target.transform.position, speed);
        else if (Time.time >= nextAttackTime) StartCoroutine(Smash(target));
    }

    void GoHome()
    {
        if (FlatDistance(home) > 0.1f) MoveTowards(home, speed * 1.5f);
        else transform.rotation = Quaternion.RotateTowards(transform.rotation, homeTurn, 240f * Time.deltaTime);

        // 脱离战斗后，每秒回四分之一的血
        if (health >= MaxHealth) return;
        healBuffer += MaxHealth * 0.25f * Time.deltaTime;
        int whole = Mathf.FloorToInt(healBuffer);
        healBuffer -= whole;
        health = Mathf.Min(MaxHealth, health + whole);
    }

    // 举起拳头，过一会儿才砸中，这段时间里可以躲开
    IEnumerator Smash(Unit victim)
    {
        nextAttackTime = Time.time + attackInterval;
        Vector3 toward = victim.transform.position - transform.position;
        toward.y = 0f;
        if (toward != Vector3.zero) transform.rotation = Quaternion.LookRotation(toward);

        golem.Swing(hitDelay);
        yield return new WaitForSeconds(hitDelay);
        if (IsDead || !IsValidTarget(victim) || !InRange(victim, attackRange + 0.6f)) yield break;

        Effects.Shockwave(victim.transform.position, BarColor, 1.4f, 0.35f);
        Effects.Burst(victim.Center, BarColor, 14, 5f, 0.25f, 0.35f);
        victim.TakeDamage(attackDamage, this);
    }

    public override void TakeDamage(int amount, Unit attacker = null)
    {
        if (target == null) target = attacker;
        base.TakeDamage(amount, attacker);
    }

    protected override void Die()
    {
        target = null;
        StartCoroutine(Respawn());
    }

    // 碎成一地石头，时间到了再拼起来，每次都更结实
    IEnumerator Respawn()
    {
        SetClickable(false);
        golem.Crumble();
        yield return new WaitForSeconds(respawnTime);

        transform.SetPositionAndRotation(home, homeTurn);
        golem.Rebuild();
        Effects.Shockwave(home, BarColor, 3f, 0.8f);
        yield return new WaitForSeconds(GolemBody.RebuildTime);

        MaxHealth += healthPerRespawn;
        health = MaxHealth;
        SetClickable(true);
    }

    void SetClickable(bool on)
    {
        GetComponent<Collider>().enabled = on;
    }
}
