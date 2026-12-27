using UnityEngine;

// 小兵：沿路前进，优先打敌方小兵，其次打塔、守护者、霜符塔、水晶和基地，最后打英雄
public class MinionAI : Unit
{
    public Unit opponent;
    // 走在兵线中间还是偏一点，这样一波兵不会排成一列
    public float laneOffset;
    public float speed = 2f;
    public float aggroRange = 6f;
    // 水晶不在兵线上，塔倒了以后要从更远的地方就拐过去
    public float crystalSight = 17f;
    public float attackRange = 1f;
    public int attackDamage = 20;
    public float attackInterval = 1f;
    public bool ranged;

    private float nextAttackTime;
    private float nextSearchTime;

    // 按倍率强化血量和攻击（后期的敌方小兵会更强）
    public void Strengthen(float multiplier)
    {
        health = Mathf.RoundToInt(health * multiplier);
        MaxHealth = health;
        attackDamage = Mathf.RoundToInt(attackDamage * multiplier);
    }

    protected override void Update()
    {
        base.Update();
        SpreadOut();

        if (Time.time >= nextSearchTime)
        {
            nextSearchTime = Time.time + 0.25f;
            ChooseOpponent();
        }

        // 追着的英雄钻进草丛，就跟丢了
        if (IsValidTarget(opponent) && opponent.IsHiddenFrom(this)) opponent = null;

        if (!IsValidTarget(opponent))
        {
            FollowLane();
            return;
        }

        if (!InRange(opponent, attackRange))
        {
            MoveTowards(opponent.transform.position, speed);
            return;
        }

        if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackInterval;
            transform.LookAt(new Vector3(
                opponent.transform.position.x, transform.position.y, opponent.transform.position.z
            ));
            PlayAction(ranged ? "Shoot" : "Attack");

            if (ranged)
                Projectile.LaunchAt(this, opponent, attackDamage, BarColor);
            else
            {
                Effects.Burst(opponent.Center, Color.white, 6, 4f, 0.2f, 0.25f);
                opponent.TakeDamage(attackDamage, this);
            }
        }
    }

    // 看看自己在兵线的第几米，再朝前面 3 米的地方走。到了拐角，“前面”自然就转弯了
    void FollowLane()
    {
        float ahead = Ground.LaneProgress(transform.position) + (isEnemy ? -3f : 3f);
        MoveTowards(Ground.LanePoint(ahead) + new Vector3(laneOffset, 0f, -laneOffset), speed);
    }

    // 身体留在地上播放倒下的动作，小兵本身马上离开战场
    protected override void Die()
    {
        if (Body != null) Body.LeaveBody(1.8f);
        base.Die();
    }

    void ChooseOpponent()
    {
        bool keep = IsValidTarget(opponent)
            && opponent is MinionAI
            && InRange(opponent, aggroRange);
        if (keep) return;

        opponent = FindNearestEnemy<MinionAI>(aggroRange);
        if (opponent == null) opponent = FindNearestEnemy<Mercenary>(aggroRange);
        if (opponent == null) opponent = FindNearestEnemy<TowerHealth>(aggroRange);
        if (opponent == null) opponent = FindNearestEnemy<Guardian>(aggroRange);
        if (opponent == null) opponent = FindNearestEnemy<FrostTower>(aggroRange);
        if (opponent == null) opponent = FindNearestEnemy<Crystal>(crystalSight);
        if (opponent == null) opponent = FindNearestEnemy<Nexus>(aggroRange);
        if (opponent == null) opponent = FindNearestEnemy<Hero>(aggroRange);
    }

    // 小兵之间互相推开一点，避免叠在一起
    void SpreadOut()
    {
        Vector3 push = Vector3.zero;

        foreach (Unit unit in All)
        {
            if (unit == this || !(unit is MinionAI)) continue;

            Vector3 away = transform.position - unit.transform.position;
            away.y = 0f;
            float overlap = radius + unit.radius - away.magnitude;
            if (overlap <= 0f) continue;

            if (away.sqrMagnitude < 0.0001f)
                away = Random.insideUnitSphere;
            away.y = 0f;
            push += away.normalized * overlap;
        }

        if (push != Vector3.zero)
            transform.position = KeepOutOfStructures(
                transform.position + Vector3.ClampMagnitude(push, 2f * Time.deltaTime),
                push, 0f
            );
    }
}
