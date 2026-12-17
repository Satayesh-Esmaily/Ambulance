using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class CarController : MonoBehaviour
{
    public float acceleration = 16;
    public float maxSpeed = 13;
    public float turnSpeed = 170;
    [Range(0, 1)] public float grip = 0.9f;
    public SpriteRenderer redLight, blueLight;

    Rigidbody2D rb;
    float slipTime;

    public float Speed { get { return Velocity.magnitude; } }
    Vector2 Velocity
    {
#if UNITY_6000_0_OR_NEWER
        get { return rb.linearVelocity; }
        set { rb.linearVelocity = value; }
#else
        get { return rb.velocity; }
        set { rb.velocity = value; }
#endif
    }

    void Awake() { rb = GetComponent<Rigidbody2D>(); }

    public void Slip(float seconds) { slipTime = seconds; }

    void Update()
    {
        bool on = GameManager.I.SirenOn;
        bool phase = Mathf.Repeat(Time.time * 5, 1) < 0.5f;
        redLight.enabled = on && phase;
        blueLight.enabled = on && !phase;
    }

    void FixedUpdate()
    {
        bool playing = GameManager.I.State == GameState.Playing;
        float gas = playing ? GameInput.Gas : 0;
        float steer = playing ? GameInput.Steer : 0;
        slipTime -= Time.fixedDeltaTime;

        Vector2 forward = transform.up, side = transform.right;
        float along = Vector2.Dot(Velocity, forward);
        float lateral = Vector2.Dot(Velocity, side);

        along += gas * acceleration * Time.fixedDeltaTime;
        if (Mathf.Approximately(gas, 0)) along = Mathf.MoveTowards(along, 0, 8 * Time.fixedDeltaTime);
        float top = maxSpeed * (GameManager.I.SirenOn ? 1.2f : 1);
        along = Mathf.Clamp(along, -top * 0.4f, top);
        lateral *= slipTime > 0 ? 0.99f : 1 - grip * 0.25f;

        Velocity = forward * along + side * lateral;


        float turnFactor = along < -0.5f ? -1 : 1;   // also turns while standing still
        rb.MoveRotation(rb.rotation - steer * turnSpeed * turnFactor * Time.fixedDeltaTime);
        rb.angularVelocity = 0;
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        float impact = c.relativeVelocity.magnitude;
        GameManager.I.Crash(impact);
        if (impact > 3) CameraFollow.Shake(Mathf.Min(impact * 0.04f, 0.5f));
    }
}