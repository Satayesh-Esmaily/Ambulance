using UnityEngine;


[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public CarController target;
    public float smoothTime = 0.25f, baseSize = 9, speedZoom = 3, introSeconds = 5;

    Camera cam;
    Vector3 velocity, focus;
    Vector3[] shots;
    float timer;
    static float shake;

    public static void Shake(float amount) { shake = amount; }

    void Start()
    {
        cam = GetComponent<Camera>();
        shake = 0;
        var patient = FindObjectOfType<Patient>();
        Vector3 h = GameManager.I.Hospital.transform.position;
        Vector3 p = patient != null ? patient.transform.position : h;
        shots = new[] { h, p, target.transform.position };
        focus = At(h);
        transform.position = focus;
        cam.orthographicSize = 16;
    }

    Vector3 At(Vector3 p) { return new Vector3(p.x, p.y, -10); }

    void LateUpdate()
    {
        var gm = GameManager.I;
        if (gm.State == GameState.Intro)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / introSeconds) * (shots.Length - 1);
            int i = Mathf.Min((int)t, shots.Length - 2);
            focus = Vector3.Lerp(At(shots[i]), At(shots[i + 1]), Mathf.SmoothStep(0, 1, t - i));
            cam.orthographicSize = Mathf.Lerp(16, baseSize, timer / introSeconds);
            if (timer >= introSeconds || GameInput.Confirm) gm.BeginPlay();
        }
        else
        {
            Vector3 ahead = target.transform.up * (target.Speed * 0.3f);
            focus = Vector3.SmoothDamp(focus, At(target.transform.position + ahead), ref velocity, smoothTime);
            float size = baseSize + speedZoom * Mathf.Clamp01(target.Speed / target.maxSpeed);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, size, Time.deltaTime * 2);
        }
        shake = Mathf.MoveTowards(shake, 0, Time.deltaTime);
        transform.position = focus + (Vector3)(Random.insideUnitCircle * shake);
    }
}
