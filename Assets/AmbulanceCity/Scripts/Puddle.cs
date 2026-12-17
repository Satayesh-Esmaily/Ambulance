using UnityEngine;

public class Puddle : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        other.GetComponent<CarController>().Slip(1.2f);
        GameManager.I.Say("Wet road! You skidded");
    }
}
