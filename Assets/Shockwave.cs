using UnityEngine;

// 贴地光圈：一边变大一边变淡，放完就消失
public class Shockwave : MonoBehaviour
{
    private Material material;
    private Color color;
    private float radius;
    private float duration;
    private float age;

    public void Begin(Color color, float radius, float duration)
    {
        this.color = color;
        this.radius = radius;
        this.duration = duration;
        material = GetComponent<Renderer>().material;
        Refresh();
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= duration)
            Destroy(gameObject);
        else
            Refresh();
    }

    void Refresh()
    {
        float progress = age / duration;

        // 先快后慢地扩大
        float eased = 1f - (1f - progress) * (1f - progress);
        transform.localScale = Vector3.one * radius * 2f * Mathf.Lerp(0.3f, 1.15f, eased);

        Color faded = color * 2f;
        faded.a = 1f - progress;
        material.color = faded;
    }

    void OnDestroy()
    {
        Destroy(material);
    }
}
