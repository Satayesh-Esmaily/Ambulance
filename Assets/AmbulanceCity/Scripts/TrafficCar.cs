using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class TrafficCar : MonoBehaviour
{
    public Vector2[] path;
    public float speed = 5;
    public int next = 1;

    Rigidbody2D rb;
    Vector2 onPath;
    float shift;

    void Start() { rb = GetComponent<Rigidbody2D>(); onPath = transform.position; }

    void FixedUpdate()
    {
        var gm = GameManager.I;
        if (gm.State != GameState.Playing) return;

        Vector2 dir = (path[next] - onPath).normalized;
        Vector2 toPlayer = (Vector2)gm.Player.transform.position - rb.position;
        bool yield = gm.SirenOn && toPlayer.magnitude < 14;
        bool blocked = !yield && toPlayer.magnitude < 3.5f && Vector2.Dot(toPlayer.normalized, dir) > 0.7f;

        shift = Mathf.MoveTowards(shift, yield ? 0.9f : 0, 3 * Time.fixedDeltaTime);
        float v = blocked ? 0 : yield ? speed * 0.3f : speed;
        onPath = Vector2.MoveTowards(onPath, path[next], v * Time.fixedDeltaTime);
        if (Vector2.Distance(onPath, path[next]) < 0.05f) next = (next + 1) % path.Length;

        Vector2 right = new Vector2(dir.y, -dir.x);
        rb.MovePosition(onPath + right * shift);
        rb.MoveRotation(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90);
    }
}
