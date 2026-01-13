using System.Collections.Generic;
using UnityEngine;

public class Rabbit : MonoBehaviour
{
    [Tooltip("Max distance from its home position when wandering.")]
    public float wanderRadius = 1.5f;
    [Tooltip("Movement speed while wandering.")]
    public float speed = 1.0f;
    [Tooltip("Seconds between picking a new wander point.")]
    public Vector2 retargetInterval = new Vector2(2f, 4f);

    [Header("Loot")]
    [Tooltip("Coin prefab to spawn when the rabbit dies.")]
    public Coin coinPrefab;

    public static readonly List<Rabbit> All = new();

    float groundY;

    Vector3 home;
    Vector3 target;
    float nextRetarget;
    SpriteRenderer sr;

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void Awake()
    {
        home = transform.position;
        groundY = transform.position.y;
        sr = GetComponent<SpriteRenderer>();
        PickNewTarget();
    }

    void Update()
    {
        if (Time.time >= nextRetarget)
            PickNewTarget();

        Vector3 pos = transform.position;
        Vector3 dir = (target - pos).normalized;
        pos += dir * speed * Time.deltaTime;
        pos.y = groundY; // lock to ground
        transform.position = pos;


        if (sr != null && Mathf.Abs(dir.x) > 0.01f)
            sr.flipX = dir.x < 0f;

        // Close enough -> retarget soon
        if ((target - pos).sqrMagnitude < 0.05f)
            PickNewTarget();
    }

    void PickNewTarget()
    {
        float xOffset = Random.Range(-wanderRadius, wanderRadius);
        target = new Vector3(
            home.x + xOffset,
            groundY,
            0f
        );

        nextRetarget = Time.time + Random.Range(retargetInterval.x, retargetInterval.y);
    }


    public void Kill()
    {
        if (coinPrefab != null)
        {
            Vector3 dropPos = new Vector3(transform.position.x, groundY, transform.position.z);
            Instantiate(coinPrefab, dropPos, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
