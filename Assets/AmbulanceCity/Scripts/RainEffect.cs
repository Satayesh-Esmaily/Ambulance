using UnityEngine;

public class RainEffect : MonoBehaviour
{
    public Transform[] drops;

    void Start() { foreach (var d in drops) d.localPosition = new Vector3(Random.Range(-22f, 22f), Random.Range(-13f, 13f), 10); }

    void Update()
    {
        foreach (var d in drops)
        {
            d.localPosition += new Vector3(-4, -22, 0) * Time.deltaTime;
            if (d.localPosition.y < -13) d.localPosition = new Vector3(Random.Range(-18f, 26f), 13, 10);
        }
    }
}
