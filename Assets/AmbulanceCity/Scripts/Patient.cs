using UnityEngine;

public class Patient : MonoBehaviour
{
    public enum Severity { Green, Yellow, Red }
    public Severity severity;
    public float vital = 100;
    public Transform ring;

    public float SeverityFactor { get { return severity == Severity.Red ? 1.5f : severity == Severity.Yellow ? 1f : 0.7f; } }

    void Update() { if (ring) ring.localScale = Vector3.one * (1 + Mathf.PingPong(Time.time * SeverityFactor, 0.35f)); }


    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Player") && other.GetComponent<CarController>().Speed < 3) GameManager.I.PickUp(this);
    }
}
