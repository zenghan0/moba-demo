using UnityEngine;
using UnityEngine.UI;

// 屏幕上方的播报：说一句话，停一会儿，自己淡出。后来的会盖掉前面的
public class Announcer : MonoBehaviour
{
    public Text words;
    public CanvasGroup group;
    public float seconds = 3.5f;

    private static Announcer current;
    private float left;

    void Awake()
    {
        current = this;
        group.alpha = 0f;
    }

    public static void Say(string text, Color color)
    {
        if (current == null) return;
        current.words.text = text;
        current.words.color = Color.Lerp(color, Color.white, 0.25f);
        current.left = current.seconds;
    }

    void Update()
    {
        left = Mathf.Max(0f, left - Time.deltaTime);
        group.alpha = Mathf.Clamp01(left / 0.6f);
    }
}
