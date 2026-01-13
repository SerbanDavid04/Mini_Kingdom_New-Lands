using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerController2D : MonoBehaviour
{
    public float speed = 6f;

    Rigidbody2D rb;
    SpriteRenderer sr;
    Animator anim;

    float x; // store input

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();

        // Optional but often helps for character movement:
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    void Update()
    {
        x = Input.GetAxisRaw("Horizontal");

        if (sr != null && Mathf.Abs(x) > 0.01f)
            sr.flipX = x < 0f;

        anim.SetBool("IsMoving", Mathf.Abs(x) > 0.01f); // match your Animator param
    }

    void FixedUpdate()
    {
        rb.velocity = new Vector2(x * speed, rb.velocity.y);
    }
}
