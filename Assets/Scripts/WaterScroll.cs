using UnityEngine;

public class WaterScroll : MonoBehaviour
{
    public Transform water1;
    public Transform water2;
    public float speed = 0.3f;

    float width;

    void Start()
    {
        // Get the width of the sprite in world units
        var sr = water1.GetComponent<SpriteRenderer>();
        width = sr.bounds.size.x;
    }

    void Update()
    {
        water1.position += Vector3.left * speed * Time.deltaTime;
        water2.position += Vector3.left * speed * Time.deltaTime;

        // If one piece goes fully left, move it to the right of the other
        if (water1.position.x <= water2.position.x - width)
        {
            water1.position = new Vector3(
                water2.position.x + width,
                water1.position.y,
                water1.position.z
            );
        }

        if (water2.position.x <= water1.position.x - width)
        {
            water2.position = new Vector3(
                water1.position.x + width,
                water2.position.y,
                water2.position.z
            );
        }
    }
}
