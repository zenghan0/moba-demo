using UnityEngine;

// 飞龙的身体。和石灵一样没有骨骼动画，翅膀、脖子、尾巴每一节转多少度都由代码算
public class DragonBody : GuardianBody
{
    // 每一节都是上一节的子物体，转一节，后面的就全跟着动
    public Transform leftWing;
    public Transform rightWing;
    public Transform leftTip;
    public Transform rightTip;
    public Transform[] neck;
    public Transform[] tail;

    private const float FlyHeight = 1.7f;

    protected override void Pose(float flying, float fallen)
    {
        // 飞着时扇翅膀，睡着时只有很慢的呼吸
        float flap = Mathf.Sin(Time.time * 7f);
        float breathing = Mathf.Sin(Time.time * 1.6f) * 0.04f;
        transform.localPosition = Vector3.up * (0.45f + breathing + flying * (FlyHeight + flap * 0.12f));
        transform.localRotation = Quaternion.Euler(0f, 0f, fallen * 70f);

        TurnWing(rightWing, rightTip, 1f, flying, flap);
        TurnWing(leftWing, leftTip, -1f, flying, flap);

        // 前一半仰头，后一半猛地往前低
        float nod = Swing < 0.5f ? -Swing * 60f : Mathf.Lerp(45f, 0f, (Swing - 0.5f) * 2f);
        if (Swing >= 1f) nod = 0f;
        for (int i = 0; i < neck.Length; i++)
        {
            Quaternion asleep = Quaternion.Euler(12f, -38f, 0f);
            // 靠身体的几节往上抬，靠头的往下弯，脖子就成了 S 形
            Quaternion flight = Quaternion.Euler((i == 0 ? -40f : 20f) + nod / neck.Length, Mathf.Sin(Time.time * 1.7f - i) * 5f, 0f);
            neck[i].localRotation = Quaternion.Slerp(asleep, flight, flying);
        }

        for (int i = 0; i < tail.Length; i++)
        {
            Quaternion asleep = Quaternion.Euler(0f, 24f, 0f);
            // 每一节比前一节慢一点，摆起来就像波浪
            Quaternion flight = Quaternion.Euler(4f, Mathf.Sin(Time.time * 2.6f - i * 0.7f) * 13f, 0f);
            tail[i].localRotation = Quaternion.Slerp(asleep, flight, flying);
        }
    }

    // side 是 1 表示右翅膀，-1 表示左翅膀，左右对称
    static void TurnWing(Transform wing, Transform tip, float side, float flying, float flap)
    {
        Quaternion folded = Quaternion.Euler(0f, side * 62f, side * -28f);
        Quaternion spread = Quaternion.Euler(0f, 0f, side * (12f + flap * 32f));
        wing.localRotation = Quaternion.Slerp(folded, spread, flying);

        Quaternion foldedTip = Quaternion.Euler(0f, side * 45f, side * -10f);
        Quaternion spreadTip = Quaternion.Euler(0f, side * 8f, side * (-6f + Mathf.Sin(Time.time * 7f - 0.9f) * 24f));
        tip.localRotation = Quaternion.Slerp(foldedTip, spreadTip, flying);
    }
}
