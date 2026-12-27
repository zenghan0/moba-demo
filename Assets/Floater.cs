using UnityEngine;

// 让石头浮在空中：慢慢上下起伏，顺便转一点
public class Floater : MonoBehaviour
{
    public float height = 0.12f;
    public float speed = 1.2f;
    public float spin = 0f;

    private Vector3 home;
    private float offset;

    void Awake()
    {
        home = transform.localPosition;
        // 位置不同，起伏的节奏就错开
        offset = home.x * 1.7f + home.z * 2.3f;
    }

    void Update()
    {
        transform.localPosition = home + Vector3.up * Mathf.Sin(Time.time * speed + offset) * height;
        transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
    }
}
