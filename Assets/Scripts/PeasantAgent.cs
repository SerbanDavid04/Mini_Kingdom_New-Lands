using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
public class PeasantAgent : MonoBehaviour
{
    public float speed = 2f;

    [Tooltip("Seconds between automatic checks for available tools.")]
    public float autoAssignInterval = 0.5f;

    static readonly List<PeasantAgent> all = new();
    public static IReadOnlyList<PeasantAgent> All => all;

    static float nextAutoAssign;

    ToolPickup targetTool;

    SpriteRenderer sr;
    Animator anim;

    float groundY;

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();

        groundY = transform.position.y; // flat ground assumption
    }

    public bool IsFree => targetTool == null;

    public void AssignTool(ToolPickup tool)
    {
        targetTool = tool;
    }

    void Update()
    {
        // Periodically auto-assign peasants to tools (Kingdom-like)
        if (Time.time >= nextAutoAssign)
        {
            nextAutoAssign = Time.time + autoAssignInterval;
            AutoAssignFreePeasantsToTools();
        }

        // No target -> idle
        if (targetTool == null || targetTool.IsPickedUp)
        {
            targetTool = null;
            anim.SetFloat("Speed", 0f);
            return;
        }

        Vector3 pos = transform.position;
        float targetX = targetTool.transform.position.x;

        float dx = targetX - pos.x;
        float newX = Mathf.MoveTowards(pos.x, targetX, speed * Time.deltaTime);

        float moved = Mathf.Abs(newX - pos.x);

        pos.x = newX;
        pos.y = groundY;
        transform.position = pos;

        // Flip sprite
        if (Mathf.Abs(dx) > 0.001f)
            sr.flipX = dx < 0f;

        // Drive animation (Idle / Run)
        float speedParam = moved / Mathf.Max(Time.deltaTime, 0.0001f);
        anim.SetFloat("Speed", speedParam);

        // Close enough -> pick up tool
        if (Mathf.Abs(targetX - transform.position.x) < 0.05f)
            targetTool.TryPickup(this);
    }

    // ---------- STATIC ASSIGNMENT LOGIC ----------

    public static void AssignClosestToTool(ToolPickup tool)
    {
        if (tool == null || tool.IsPickedUp) return;

        PeasantAgent best = null;
        float bestDist = float.PositiveInfinity;

        foreach (var p in all)
        {
            if (p == null || !p.IsFree) continue;

            float d = Mathf.Abs(p.transform.position.x - tool.transform.position.x);
            if (d < bestDist)
            {
                bestDist = d;
                best = p;
            }
        }

        if (best != null && tool.TryClaim(best))
            best.AssignTool(tool);
    }

    static void AutoAssignFreePeasantsToTools()
    {
        foreach (var tool in ToolPickup.All)
        {
            if (tool == null || tool.IsPickedUp || tool.ClaimedBy != null)
                continue;

            PeasantAgent best = null;
            float bestDist = float.PositiveInfinity;

            foreach (var p in all)
            {
                if (p == null || !p.IsFree) continue;

                float d = Mathf.Abs(p.transform.position.x - tool.transform.position.x);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }

            if (best != null && tool.TryClaim(best))
                best.AssignTool(tool);
        }
    }
}
