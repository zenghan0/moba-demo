using UnityEngine;

// 守护者身体的共同部分：睡还是醒、倒没倒下、攻击动作走到哪了。
// 具体摆成什么姿势，由每种身体自己的 Pose 决定
public abstract class GuardianBody : MonoBehaviour
{
    // 攻击从这里发出去
    public Transform mouth;

    // 攻击动作的进度：前一半蓄力，后一半出手，1 表示没在攻击
    protected float Swing { get; private set; } = 1f;

    private float awake;       // 0 睡着，1 完全醒来
    private float awakeGoal;
    private float fallen;      // 1 表示已经倒下
    private float fallenGoal;
    private float swingTime = 1f;

    public void SetAwake(bool on)
    {
        awakeGoal = on ? 1f : 0f;
        fallenGoal = 0f;
    }

    public void Attack(float hitDelay)
    {
        Swing = 0f;
        swingTime = hitDelay / 0.5f;
    }

    public void Fall() { fallenGoal = 1f; }

    void Update()
    {
        awake = Mathf.MoveTowards(awake, awakeGoal, Time.deltaTime / 1.2f);
        fallen = Mathf.MoveTowards(fallen, fallenGoal, Time.deltaTime / 1.2f);
        Swing = Mathf.MoveTowards(Swing, 1f, Time.deltaTime / swingTime);

        // 倒下后慢慢缩小消失
        transform.localScale = Vector3.one * (1f - fallen * fallen * fallen);
        Pose(Mathf.SmoothStep(0f, 1f, awake) * (1f - fallen), fallen);
    }

    // up：0 趴着，1 完全起来。fallen：0 正常，1 倒下
    protected abstract void Pose(float up, float fallen);
}
