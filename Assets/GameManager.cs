using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// 一局游戏的流程：按时间出兵、判定胜负、重新开始
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("小兵预制体")]
    public MinionAI allyMelee;
    public MinionAI allyCaster;
    public MinionAI enemyMelee;
    public MinionAI enemyCaster;
    public MinionAI allySuper;
    public MinionAI enemySuper;

    [Header("出兵")]
    public float firstWaveDelay = 3f;
    public float waveInterval = 22f;
    public int meleePerWave = 3;
    public int castersPerWave = 2;
    // 从基地沿着兵线往前多少米出兵
    public float spawnAhead = 5f;
    // 每过一波，敌方小兵的血量和攻击提高的比例；0 表示双方一样强，想要更难可以调到 0.02
    public float enemyGrowthPerWave = 0f;

    [Header("地图")]
    public Vector2 mapHalfSize = new Vector2(14f, 34f);

    public int Wave { get; private set; }
    public bool IsOver { get; private set; }
    public bool PlayerWon { get; private set; }
    public bool IsPaused { get; private set; }
    public float PlayTime => Time.timeSinceLevelLoad;

    void Awake()
    {
        Instance = this;
        Unit.mapHalfSize = mapHalfSize;
        Time.timeScale = 1f;

        // 画面跟着显示器刷新，不让显卡白白跑到几百帧
        QualitySettings.vSyncCount = 1;
    }

    // 退出播放时把时间恢复正常
    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    IEnumerator Start()
    {
        yield return new WaitForSeconds(firstWaveDelay);

        while (true)
        {
            Wave++;
            StartCoroutine(SpawnWave(1f + enemyGrowthPerWave * (Wave - 1)));
            yield return new WaitForSeconds(waveInterval);
        }
    }

    IEnumerator SpawnWave(float enemyStrength)
    {
        // 水晶碎着的一方，要多面对一个超级兵
        if (Crystal.IsBroken(true)) Spawn(allySuper, 0f, -1f);
        if (Crystal.IsBroken(false)) Spawn(enemySuper, 0f, 1f).Strengthen(enemyStrength);

        for (int i = 0; i < meleePerWave + castersPerWave; i++)
        {
            bool melee = i < meleePerWave;
            float x = (i % 3 - 1) * 1.2f;

            Spawn(melee ? allyMelee : allyCaster, x, -1f);
            Spawn(melee ? enemyMelee : enemyCaster, x, 1f).Strengthen(enemyStrength);

            yield return new WaitForSeconds(0.5f);
        }
    }

    MinionAI Spawn(MinionAI prefab, float x, float side)
    {
        // side 是 -1 表示蓝方，从兵线的起点出兵；1 表示红方，从终点出兵
        Vector3 position = Ground.LanePoint(side < 0f ? spawnAhead : Ground.LaneLength - spawnAhead);
        position += new Vector3(x, prefab.transform.position.y, -x);
        MinionAI minion = Instantiate(prefab, position, Quaternion.Euler(0f, side * -90f, 0f));
        minion.laneOffset = x;
        return minion;
    }

    // 暂停：时间流速变成 0，移动、冷却、出兵就全停了
    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused || IsOver ? 0f : 1f;
    }

    public void EndGame(bool playerWon)
    {
        if (IsOver) return;
        IsOver = true;
        PlayerWon = playerWon;
        Time.timeScale = 0f;
    }

    public void Restart()
    {
        string path = SceneManager.GetActiveScene().path;
#if UNITY_EDITOR
        // 编辑器里不要求场景已经加进 Build 列表
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            path, new LoadSceneParameters(LoadSceneMode.Single)
        );
#else
        SceneManager.LoadScene(path);
#endif
    }
}
