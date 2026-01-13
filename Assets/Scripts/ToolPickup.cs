using System.Collections.Generic;
using UnityEngine;

public enum ToolType { Hammer, Bow }

public class ToolPickup : MonoBehaviour
{
    public ToolType toolType;

    public GameObject builderPrefab;
    public GameObject archerPrefab;

    public static readonly List<ToolPickup> All = new();

    public bool IsPickedUp { get; private set; }
    public PeasantAgent ClaimedBy { get; private set; }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public bool TryClaim(PeasantAgent peasant)
    {
        if (IsPickedUp) return false;
        if (ClaimedBy != null) return false;
        ClaimedBy = peasant;
        return true;
    }

    public void TryPickup(PeasantAgent peasant)
    {
        if (IsPickedUp) return;
        if (peasant == null) return;

        // If claimed, only that peasant can take it
        if (ClaimedBy != null && ClaimedBy != peasant) return;

        IsPickedUp = true;

        GameObject prefab = toolType == ToolType.Hammer ? builderPrefab : archerPrefab;

        // Keep the same sorting as the peasant so new units render in front of the camp.
        var peasantSr = peasant.GetComponent<SpriteRenderer>();
        int sortingLayerID = peasantSr != null ? peasantSr.sortingLayerID : 0;
        int sortingOrder = peasantSr != null ? peasantSr.sortingOrder : 0;

        if (prefab != null)
        {
            var spawned = Instantiate(prefab, peasant.transform.position, Quaternion.identity);

            // Make workers respect the day/night cycle.
            // Builders return to camp at night; archers guard walls at night.
            if (toolType == ToolType.Bow)
            {
                if (spawned.GetComponent<ArcherNightGuard>() == null)
                    spawned.AddComponent<ArcherNightGuard>();
            }
            else
            {
                // Builder
                if (spawned.GetComponent<BuilderAgent>() == null)
                    spawned.AddComponent<BuilderAgent>();

                if (spawned.GetComponent<NpcCampRetreatOnNight>() == null)
                    spawned.AddComponent<NpcCampRetreatOnNight>();
            }

            var sr = spawned.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingLayerID = sortingLayerID;
                sr.sortingOrder = sortingOrder;
            }
        }
        else
        {
            Debug.LogError($"Missing prefab for {toolType}", this);
        }

        Destroy(peasant.gameObject);
        Destroy(gameObject);
    }
}
