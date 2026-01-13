using UnityEngine;

public class PlayerSpriteFlipper : MonoBehaviour
{
    [Tooltip("SpriteRenderer to flip; defaults to this GameObject.")]
    public SpriteRenderer sprite;

    [Tooltip("Invert facing if your art points right by default.")]
    public bool invertFacing;

    [Header("Rider (optional)")]
    [Tooltip("Assign the rider/king transform to reposition on flip.")]
    public Transform rider;
    [Tooltip("Rider local offset when facing right.")]
    public Vector2 riderOffsetRight = new Vector2(0.0f, 0.0f);
    [Tooltip("Rider local offset when facing left.")]
    public Vector2 riderOffsetLeft = new Vector2(0.0f, 0.0f);

    [Header("Crown (optional)")]
    [Tooltip("Assign the crown transform to reposition on flip.")]
    public Transform crown;
    [Tooltip("Crown local offset when facing right.")]
    public Vector2 crownOffsetRight = new Vector2(0.0f, 0.25f);
    [Tooltip("Crown local offset when facing left.")]
    public Vector2 crownOffsetLeft = new Vector2(0.0f, 0.25f);

    void Reset()
    {
        if (sprite == null)
            sprite = GetComponent<SpriteRenderer>();
    }

    void Awake()
    {
        if (sprite == null)
            sprite = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        float x = Input.GetAxisRaw("Horizontal"); // A/D or arrows
        if (Mathf.Abs(x) < 0.01f) return;

        bool faceLeft = x < 0f;
        if (invertFacing) faceLeft = !faceLeft;

        if (sprite != null)
            sprite.flipX = faceLeft;

        if (rider != null)
        {
            Vector2 pos = faceLeft ? riderOffsetLeft : riderOffsetRight;
            rider.localPosition = new Vector3(pos.x, pos.y, rider.localPosition.z);
        }

        if (crown != null)
        {
            Vector2 pos = faceLeft ? crownOffsetLeft : crownOffsetRight;
            crown.localPosition = new Vector3(pos.x, pos.y, crown.localPosition.z);
        }
    }
}
