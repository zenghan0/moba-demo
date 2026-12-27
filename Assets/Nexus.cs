// 基地：己方水晶完好时打不动，被打掉后游戏结束
public class Nexus : Unit
{
    public Crystal guardCrystal;

    public override bool IsStructure => true;
    public override bool CanBeTargeted => base.CanBeTargeted && (guardCrystal == null || guardCrystal.IsDead);

    protected override void Die()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.EndGame(isEnemy);

        base.Die();
    }
}
