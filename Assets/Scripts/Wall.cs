using UnityEngine;

public class Wall : MonoBehaviour
{
    public int maxHp = 10;
    int hp;
    BuildSite rebuildSite;

    void Awake() => hp = maxHp;

    public void RegisterBuildSite(BuildSite site)
    {
        rebuildSite = site;
    }

    public void Damage(int amount)
    {
        hp -= amount;
        if (hp <= 0)
        {
            rebuildSite?.Reactivate();
            Destroy(gameObject);
        }
    }
}
