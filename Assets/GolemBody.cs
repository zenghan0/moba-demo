using UnityEngine;

// 石灵的身体：几块浮着的石头。没有骨骼动画，每块石头该在哪里都由代码算
public class GolemBody : MonoBehaviour
{
    public const float RebuildTime = 1f;

    public Transform leftFist;
    public Transform rightFist;

    private Transform[] stones;
    private Vector3[] homes;
    private Quaternion[] turns;
    private Vector3[] rubble;

    private float whole = 1f;     // 1 是拼好的，0 是散在地上
    private float wholeGoal = 1f;
    private float swing = 1f;     // 挥拳进度，1 表示没在挥
    private float swingTime = 1f;
    private bool useLeft;

    void Awake()
    {
        stones = new Transform[transform.childCount];
        homes = new Vector3[stones.Length];
        turns = new Quaternion[stones.Length];
        rubble = new Vector3[stones.Length];

        for (int i = 0; i < stones.Length; i++)
        {
            stones[i] = transform.GetChild(i);
            homes[i] = stones[i].localPosition;
            turns[i] = stones[i].localRotation;
            // 散开时落在脚下一圈
            Vector3 around = Quaternion.Euler(0f, i * 137f, 0f) * Vector3.forward * (0.5f + 0.13f * i);
            rubble[i] = around + Vector3.up * 0.12f;
        }
    }

    public void Swing(float hitDelay)
    {
        useLeft = !useLeft;
        swing = 0f;
        // 拳头在动作的 60% 处砸到底
        swingTime = hitDelay / 0.6f;
    }

    public void Crumble() { wholeGoal = 0f; }

    public void Rebuild() { wholeGoal = 1f; }

    void Update()
    {
        float speed = wholeGoal > whole ? 1f / RebuildTime : 2.2f;
        whole = Mathf.MoveTowards(whole, wholeGoal, speed * Time.deltaTime);
        swing = Mathf.MoveTowards(swing, 1f, Time.deltaTime / swingTime);

        for (int i = 0; i < stones.Length; i++)
        {
            Vector3 place = homes[i] + Vector3.up * Mathf.Sin(Time.time * 1.8f + i * 0.9f) * 0.05f;
            if (stones[i] == (useLeft ? leftFist : rightFist)) place += FistOffset(place.x);

            // 掉下去越来越快，所以用平方
            float fallen = (1f - whole) * (1f - whole);
            stones[i].localPosition = Vector3.Lerp(place, rubble[i], fallen);
            stones[i].localRotation = turns[i] * Quaternion.Euler(fallen * 80f, fallen * i * 50f, 0f);
        }
    }

    // 先向后上方举起，再向前砸下，最后收回
    Vector3 FistOffset(float side)
    {
        Vector3 up = new Vector3(0f, 0.9f, -0.2f), down = new Vector3(-side * 0.7f, -0.6f, 1.1f);
        if (swing < 0.35f) return Vector3.Lerp(Vector3.zero, up, swing / 0.35f);
        if (swing < 0.6f) return Vector3.Lerp(up, down, (swing - 0.35f) / 0.25f);
        return Vector3.Lerp(down, Vector3.zero, (swing - 0.6f) / 0.4f);
    }
}
