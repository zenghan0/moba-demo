using UnityEngine;

// 守护者现在该做什么
public enum Duty { Sleep, HoldCrystal, Rest, LastStand }

// 一方两只守护者的“队长”，挂在水晶上。每一帧看局势，给它们派任务：
// 塔倒 → 岩甲兽守水晶 → 它只剩三分之一血就撤，换飞龙 → 飞龙也撑不住就退到水晶旁 → 水晶碎了，两只一起守基地
public class GuardTeam : MonoBehaviour
{
    public RockBeast beast;
    public Guardian dragon;

    private static readonly Color Gold = new Color(1f, 0.78f, 0.25f);

    private Crystal crystal;
    private LaserBeam link;
    // 离得比这远，连线就断；要靠近一些才重新连上，免得在边上闪来闪去
    public float linkRange = 17f;
    private bool linked;

    void Awake()
    {
        crystal = GetComponent<Crystal>();
        // 有人打被保护的飞龙，岩甲兽就去找他
        dragon.HitWhileShielded += attacker =>
        {
            link.Fire();
            beast.Ambush(attacker);
        };
    }

    void Update()
    {
        beast.TakeDuty(DutyFor(beast, true));
        dragon.TakeDuty(DutyFor(dragon, beast.IsWornOut));
        UpdateLink();
    }

    // myTurn：前面那只已经撤下来，轮到自己了
    Duty DutyFor(Guardian guardian, bool myTurn)
    {
        if (crystal.IsDead) return Duty.LastStand;
        if (crystal.guardTower != null || !myTurn) return Duty.Sleep;
        return guardian.IsWornOut ? Duty.Rest : Duty.HoldCrystal;
    }

    // 守护增益：最后一战时两只都站着、离得不远才有。岩甲兽替飞龙挡伤害，
    // 所以要先打倒岩甲兽，或者把它引开
    void UpdateLink()
    {
        bool both = (beast.IsReady || beast.IsRushing) && dragon.IsReady && beast.Duty == Duty.LastStand && dragon.Duty == Duty.LastStand;
        if (Ground.Distance(beast.transform.position, dragon.transform.position) > (linked ? linkRange : linkRange - 2.5f)) both = false;
        if (both != linked)
        {
            linked = both;
            beast.SetEmpowered(both, Gold);
            dragon.SetEmpowered(both, Gold);
            dragon.SetShield(both, Gold);
            if (both) Announcer.Say((crystal.isEnemy ? "敌方" : "我方") + "岩甲兽在保护飞龙：先打倒它，或者把它引开", Gold);
        }

        if (link == null) link = LaserBeam.Create(Gold);
        if (linked) link.Show(beast.Center, dragon.Center, 0.6f);
        else link.Hide();
    }
}
