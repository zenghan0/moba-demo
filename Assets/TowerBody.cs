using UnityEngine;

// 符文塔会动的部分：塔顶的水晶、绕着它转的两个符文环、塔身旁边浮着的石板。
// 瞄准敌人时转得更快，一眼就看出塔醒着
public class TowerBody : MonoBehaviour
{
    public Transform crystal;
    public Transform outerRing;
    public Transform innerRing;
    public Transform plates;
    // 从下到上的几段符文
    public Renderer[] runes;

    // 0 没有目标，1 马上开火
    public float Charge { private get; set; }

    private float spin;
    private float crystalHeight;
    private Color runeColor;

    void Awake()
    {
        crystalHeight = crystal.localPosition.y;
        runeColor = runes[0].sharedMaterial.color;
    }

    void Update()
    {
        spin += Time.deltaTime * (30f + Charge * 220f);
        crystal.localPosition = Vector3.up * (crystalHeight + Mathf.Sin(Time.time * 1.5f) * 0.07f);
        crystal.localRotation = Quaternion.Euler(0f, spin, 0f);
        crystal.localScale = Vector3.one * (1f + Charge * 0.12f);
        // 两个环朝不同方向歪着转，像陀螺仪
        outerRing.localRotation = Quaternion.Euler(0f, spin * 0.6f, 0f) * Quaternion.Euler(24f, 0f, 0f);
        innerRing.localRotation = Quaternion.Euler(0f, -spin * 0.9f, 0f) * Quaternion.Euler(-62f, 0f, 0f);
        plates.localRotation = Quaternion.Euler(0f, Time.time * 9f, 0f);
        plates.localPosition = Vector3.up * Mathf.Sin(Time.time * 1.1f) * 0.06f;

        // 蓄力时符文从下往上一段段点亮，全亮了就开火
        for (int i = 0; i < runes.Length; i++)
        {
            float lit = Mathf.Clamp01(Charge * runes.Length - i);
            runes[i].material.color = runeColor * Mathf.Lerp(0.4f, 1.6f, lit);
        }
    }
}
