using UnityEngine;

// 地上先出现发光的裂缝，时间一到，一圈岩刺钻出来，停一会儿再缩回去
public class RockSpikes : MonoBehaviour
{
    public Transform crack;
    public Transform[] spikes;

    private float time = 99f;
    private float delay = 1f;

    void Awake() { Pose(); }

    public void Crack(Vector3 place, float hitDelay)
    {
        transform.position = new Vector3(place.x, Ground.HeightAt(place), place.z);
        transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        time = 0f;
        delay = hitDelay;
    }

    void Update()
    {
        time += Time.deltaTime;
        Pose();
    }

    void Pose()
    {
        float after = time - delay;
        crack.localScale = Vector3.one * (after < 0.5f ? Mathf.SmoothStep(0f, 1f, time / delay) : 0f);

        for (int i = 0; i < spikes.Length; i++)
        {
            // 冒出来很快，缩回去慢
            float up = after < 0f ? 0f : Mathf.Min(after / 0.08f, (0.75f - after - i * 0.02f) / 0.3f);
            up = Mathf.Clamp01(up);
            spikes[i].localScale = new Vector3(1f, Mathf.Max(up, 0.001f), 1f);
            spikes[i].gameObject.SetActive(up > 0f);
        }
    }
}
