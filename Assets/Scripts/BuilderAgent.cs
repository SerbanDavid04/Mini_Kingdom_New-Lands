using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
public class BuilderAgent : MonoBehaviour
{
    [Tooltip("World units per second while travelling to work sites.")]
    public float speed = 0.75f;
    public float arriveThreshold = 0.05f;

    static readonly List<BuilderAgent> all = new();
    public static IReadOnlyList<BuilderAgent> All => all;

    SpriteRenderer sr;
    Animator anim;
    float groundY;

    Transform destination;
    bool hasDestination;
    float destinationOffsetX;

    public bool IsBusy { get; private set; }
    bool isBuilding;

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        groundY = transform.position.y;
    }

    public void GoTo(Transform target, float offsetX = 0f)
    {
        destination = target;
        hasDestination = destination != null;
        destinationOffsetX = offsetX;
        IsBusy = hasDestination;
        SetBuilding(false);
    }

    public void Stop()
    {
        destination = null;
        hasDestination = false;
        IsBusy = false;
        SetBuilding(false);
        if (anim != null)
            anim.SetFloat("Speed", 0f);
    }

    public bool IsAt(Transform target, float radius)
    {
        if (target == null) return false;
        return Mathf.Abs(transform.position.x - (target.position.x + destinationOffsetX)) <= radius;
    }

    void Update()
    {
        float moved = 0f;

        if (!hasDestination || destination == null)
        {
            IsBusy = false;
            UpdateAnimator(0f);
            return;
        }

        Vector3 pos = transform.position;
        float targetX = destination.position.x + destinationOffsetX;

        float prevX = pos.x;
        float dx = targetX - pos.x;
        pos.x = Mathf.MoveTowards(pos.x, targetX, speed * Time.deltaTime);
        moved = Mathf.Abs(pos.x - prevX);
        pos.y = groundY;
        transform.position = pos;

        if (sr != null && Mathf.Abs(dx) > 0.001f)
            sr.flipX = dx < 0f;

        UpdateAnimator(moved);

        if (Mathf.Abs(targetX - pos.x) <= arriveThreshold)
        {
            // Arrived; stay busy until the job owner stops us.
        }
    }

    void UpdateAnimator(float movedDelta)
    {
        if (anim == null) return;

        if (isBuilding)
        {
            anim.SetFloat("Speed", 0f);
            return;
        }

        float dt = Time.deltaTime;
        float speedParam = dt > 0f ? movedDelta / dt : 0f;
        anim.SetFloat("Speed", speedParam);
    }

    public void SetBuilding(bool building)
    {
        if (isBuilding == building) return;
        isBuilding = building;
        if (anim != null)
        {
            anim.SetBool("IsBuilding", building);
            if (building)
                anim.SetFloat("Speed", 0f);
        }
    }
}
