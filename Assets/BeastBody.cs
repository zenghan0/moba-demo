using UnityEngine;

// 岩甲兽的身体：背上一片片岩甲，四条腿，前爪很大。睡着时整个沉在地下，地面只留一道发光的裂缝
public class BeastBody : GuardianBody
{
    // 从脖子到尾巴尖，每一节都是上一节的子物体
    public Transform[] spine;
    public Transform head;
    // 左前、右前、左后、右后
    public Transform[] legs;
    public Transform crack;

    // 在睡觉：不全沉下去，背甲露在外面
    public bool Dozing { get; set; }

    private const float Depth = 2.6f;
    private const float DozeDepth = 1.15f;

    private float doze;
    private float stir;

    private Vector3 lastPlace;
    private float stride;
    private float walk;

    // 翻个身
    public void Stir() { stir = 1f; }

    protected override void Pose(float up, float fallen)
    {
        doze = Mathf.MoveTowards(doze, Dozing ? 1f : 0f, Time.deltaTime);
        stir = Mathf.MoveTowards(stir, 0f, Time.deltaTime * 1.4f);
        float shake = stir * Mathf.Sin(Time.time * 26f);

        // 走了多远，腿就摆多少，这样脚不会打滑
        Vector3 place = transform.parent.position;
        float moved = (place - lastPlace).magnitude;
        lastPlace = place;
        if (moved < 1f) stride += moved * 3.2f;
        walk = Mathf.MoveTowards(walk, moved > 0.001f ? 1f : 0f, Time.deltaTime * 5f);

        // 钻出来时头先朝上，出来以后才放平
        float breathing = Mathf.Sin(Time.time * 1.8f) * 0.025f;
        float sunk = fallen > 0f ? 0f : 1f - up;
        transform.localPosition = Vector3.up * (breathing * (1f + doze * 2f) - sunk * Mathf.Lerp(Depth, DozeDepth, doze) + stir * 0.12f);
        // 攻击：先扬起前身，再重重砸下去
        float rear = Swing < 0.5f ? Mathf.Sin(Swing * Mathf.PI) * -24f : Mathf.Lerp(12f, 0f, (Swing - 0.5f) * 2f);
        if (Swing >= 1f) rear = 0f;
        transform.localRotation = Quaternion.Euler(rear - sunk * Mathf.Lerp(55f, 0f, doze), 0f, fallen * 80f + shake * 4f);

        head.localRotation = Quaternion.Euler(8f - rear * 0.4f, Mathf.Sin(Time.time * 0.9f) * 10f * (1f - walk), 0f);
        for (int i = 0; i < spine.Length; i++)
            spine[i].localRotation = Quaternion.Euler(i < 3 ? 0f : -7f, Mathf.Sin(Time.time * 1.6f - i * 0.6f) * (i < 3 ? 2f : 9f), 0f);
        for (int i = 0; i < legs.Length; i++)
        {
            // 对角的两条腿一起动
            float side = i == 0 || i == 3 ? 1f : -1f;
            legs[i].localRotation = Quaternion.Euler(Mathf.Sin(stride) * side * 26f * walk + (i < 2 ? rear : 0f), 0f, 0f);
        }

        crack.localScale = Vector3.one * (fallen > 0f ? 0f : Mathf.Clamp01(sunk * 1.6f));
    }
}
