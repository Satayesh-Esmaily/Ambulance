using UnityEngine;

public class Hospital : MonoBehaviour
{
    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Player")) GameManager.I.Deliver();
    }
}
