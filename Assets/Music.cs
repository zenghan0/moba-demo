using System;
using UnityEngine;

// 一首歌。每首录得有响有轻，用 level 调到差不多；from 和 to 去掉头尾没声音的几秒
[Serializable]
public class Tune
{
    public AudioClip clip;
    public float level = 1f;
    public float from;
    public float to;
}

// 背景音乐：选人、选地图时一首，每张地图各一首。换歌时旧的慢慢变小，新的慢慢变大
public class Music : MonoBehaviour
{
    private const string VolumeKey = "MusicVolume";
    private const float FadeTime = 2f;

    private static Music instance;

    public Tune menu;
    // 顺序和 MapSelect 的地图一样
    public Tune[] maps;

    // 两个播放器轮流用，这样新旧两首才能同时响一小会儿
    private AudioSource now;
    private AudioSource before;
    // 淡入淡出走到哪了，0 到 1。最后再乘上音量，这样拖滑块马上就能听出来
    private Tune playing;
    private Tune leaving;
    private float fadeIn;
    private float fadeOut;
    private float volume;

    // 0 到 1。存在电脑里，下次打开游戏还是这么响
    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 0.6f);
        set
        {
            PlayerPrefs.SetFloat(VolumeKey, value);
            if (instance != null) instance.volume = value;
        }
    }

    void Awake()
    {
        // “重新开始”会重新打开场景。已经有一个在放歌了，就不用第二个
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        volume = Volume;
        now = NewPlayer();
        before = NewPlayer();
    }

    AudioSource NewPlayer()
    {
        AudioSource player = gameObject.AddComponent<AudioSource>();
        player.playOnAwake = false;
        player.volume = 0f;
        // 0 表示不分远近，哪里听都一样响
        player.spatialBlend = 0f;
        return player;
    }

    void Update()
    {
        Tune wanted = HeroSelect.IsOpen || MapSelect.IsOpen ? menu : maps[MapSelect.Current];
        // 快放完时自己接自己，听起来就是循环的
        bool ending = playing != null && now.time > playing.to - FadeTime;
        if (playing != wanted || ending || !now.isPlaying) Play(wanted);

        // 暂停时 deltaTime 是 0，音乐不能跟着停，所以用不受暂停影响的时间
        float step = Time.unscaledDeltaTime / FadeTime;
        fadeIn = Mathf.MoveTowards(fadeIn, 1f, step);
        fadeOut = Mathf.MoveTowards(fadeOut, 0f, step);
        now.volume = volume * fadeIn * playing.level;
        before.volume = leaving == null ? 0f : volume * fadeOut * leaving.level;
        if (fadeOut <= 0f && before.isPlaying) before.Stop();
    }

    void Play(Tune tune)
    {
        (now, before) = (before, now);
        fadeOut = fadeIn;
        fadeIn = 0f;
        (playing, leaving) = (tune, playing);
        now.clip = tune.clip;
        now.volume = 0f;
        now.Play();
        now.time = tune.from;
    }
}
