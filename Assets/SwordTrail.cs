using UnityEngine;

// 挂在剑上：挥剑的一瞬间，剑尖划出一道光
public class SwordTrail : MonoBehaviour
{
    public Vector3 tip = new Vector3(0f, 1.2f, 0f);

    private TrailRenderer trail;
    private float stopTime;

    void Start()
    {
        GameObject point = new GameObject("SwordTip");
        point.transform.SetParent(transform, false);
        point.transform.localPosition = tip;

        Effects.AddTrail(point, new Color(1f, 0.85f, 0.4f), 0.7f, 0.18f);
        trail = point.GetComponent<TrailRenderer>();
        trail.emitting = false;
    }

    public void Swing(float seconds)
    {
        stopTime = Time.time + seconds;
    }

    void Update()
    {
        trail.emitting = Time.time < stopTime;
    }
}
