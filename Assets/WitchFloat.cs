using UnityEngine;

// 女法师不走路，飘在空中：轻轻上下浮动，移动时身体前倾，头发、裙子和尾巴往后摆，法杖浮在身边。
// 碰撞和点击范围在英雄身上，不跟着动，所以打起来和别人一样公平
public class WitchFloat : MonoBehaviour
{
    [Header("各个部件")]
    public Transform body;
    public Transform staff;
    public Transform hair;
    public Transform skirt;
    public MeshFilter tail;
    public Renderer groundGlow;

    [Header("漂浮")]
    public float height = 0.38f;
    public float bob = 0.07f;
    public float lean = 16f;

    private const int Rings = 14, Sides = 8;

    private Hero owner;
    private Animator animator;
    private Vector3 lastPosition;
    private Quaternion hairRest, skirtRest;
    private Vector3 staffRest;
    // 0 停着，1 全速前进；落后于真实速度一点，看起来才有惯性
    private float rush;
    private float lift = 1f;
    private float thrust;
    private Mesh tube;

    void Awake()
    {
        owner = GetComponentInParent<Hero>();
        animator = GetComponentInChildren<Animator>();
        lastPosition = transform.position;
        hairRest = hair.localRotation;
        skirtRest = skirt.localRotation;
        staffRest = staff.localPosition;
        Effects.UseGlow(groundGlow, new Color(0.5f, 0.42f, 1f) * 0.55f);
    }

    // 动画先摆好姿势，再在上面加漂浮
    void LateUpdate()
    {
        if (Time.deltaTime > 0f)
        {
            Vector3 step = transform.position - lastPosition;
            lastPosition = transform.position;
            // 往前是正，被能量波推着后退时是负
            float forward = Vector3.Dot(step, transform.forward) / Time.deltaTime;
            rush = Mathf.Lerp(rush, Mathf.Clamp(forward / 6f, -1f, 1.3f), Time.deltaTime * 6f);

            bool down = owner != null && owner.IsDead;
            lift = Mathf.MoveTowards(lift, down ? 0f : 1f, Time.deltaTime * 2.5f);
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            bool casting = state.IsName("Attack") || state.IsName("Shoot");
            thrust = Mathf.MoveTowards(thrust, casting ? 1f : 0f, Time.deltaTime * (casting ? 9f : 3f));
        }
        Pose(Time.time);
    }

    public void Pose(float time)
    {
        float wave = Mathf.Sin(time * 2.1f);
        body.localPosition = Vector3.up * ((height + wave * bob) * lift);
        body.localRotation = Quaternion.Euler(rush * lean * lift, 0f, 0f);

        if (Application.isPlaying)
        {
            hair.localRotation = Quaternion.Euler(rush * 22f + Mathf.Sin(time * 1.7f) * 3f, 0f, Mathf.Sin(time * 1.3f) * 2.5f) * hairRest;
            skirt.localRotation = Quaternion.Euler(rush * 14f + Mathf.Sin(time * 1.9f + 1f) * 2.5f, 0f, Mathf.Sin(time * 1.5f) * 2f) * skirtRest;
            staff.localPosition = staffRest + new Vector3(0f, Mathf.Sin(time * 2.1f - 0.9f) * 0.08f, thrust * 0.35f) + Vector3.down * (1f - lift) * 0.3f;
            staff.localRotation = Quaternion.Euler(6f + thrust * 42f + rush * 10f, 0f, -7f + Mathf.Sin(time * 1.4f) * 3f + (1f - lift) * 80f);
            groundGlow.enabled = lift > 0.5f && body.GetComponentInChildren<Renderer>().enabled;
        }
        BendTail(time);
    }

    // 尾巴是一根管子，每一帧沿着弯曲的中线重新摆一遍。越靠近尾尖摆得越晚、幅度越大
    void BendTail(float time)
    {
        if (tube == null)
        {
            tube = new Mesh { name = "Tail" };
            tail.sharedMesh = tube;
        }

        Vector3[] points = new Vector3[(Rings + 1) * (Sides + 1)];
        Vector2[] uv = new Vector2[points.Length];
        int[] corners = new int[Rings * Sides * 6];
        Vector3 at = Vector3.zero;
        const float length = 1.45f;

        for (int ring = 0; ring <= Rings; ring++)
        {
            float t = ring / (float)Rings;
            // 先往后下方，再向上勾起来，像一个 S
            float up = Mathf.Lerp(-38f, 92f, Mathf.SmoothStep(0f, 1f, t)) - Mathf.Max(0f, rush) * 45f * t + Mathf.Sin(time * 2f - t * 3f) * 10f * t;
            float side = Mathf.Sin(time * 1.6f - t * 2.6f) * 34f * t + 16f * t;
            // Euler 的 x 为正时朝下，所以要反过来
            Quaternion turn = Quaternion.Euler(-up, 180f + side, 0f);
            float thick = 0.055f + 0.055f * Mathf.Exp(-Mathf.Pow((t - 0.84f) / 0.13f, 2f));
            if (t > 0.86f) thick *= Mathf.Sqrt(Mathf.Clamp01((1f - t) / 0.14f));

            for (int edge = 0; edge <= Sides; edge++)
            {
                float angle = edge * Mathf.PI * 2f / Sides;
                int i = ring * (Sides + 1) + edge;
                points[i] = at + turn * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * thick;
                uv[i] = new Vector2(0.5f, 1f - t);
                if (ring == Rings || edge == Sides) continue;
                int c = (ring * Sides + edge) * 6, below = i + Sides + 1;
                corners[c] = i; corners[c + 1] = i + 1; corners[c + 2] = below;
                corners[c + 3] = i + 1; corners[c + 4] = below + 1; corners[c + 5] = below;
            }
            at += turn * Vector3.forward * (length / Rings);
        }

        tube.vertices = points;
        tube.uv = uv;
        tube.triangles = corners;
        tube.RecalculateNormals();
        tube.RecalculateBounds();
    }

    void OnDestroy()
    {
        if (tube != null) Destroy(tube);
    }
}
