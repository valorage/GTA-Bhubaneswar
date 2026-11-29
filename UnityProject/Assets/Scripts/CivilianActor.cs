using UnityEngine;

public class CivilianActor : MonoBehaviour
{
    private Vector3 start;
    private float phase;

    private void Start() { start = transform.position; phase = Random.Range(0f, 6f); }

    private void Update()
    {
        Vector3 offset = new Vector3(Mathf.Sin(Time.time * 0.25f + phase), 0, Mathf.Cos(Time.time * 0.25f + phase)) * 1.2f;
        transform.position = start + offset;
        transform.rotation = Quaternion.LookRotation(offset.sqrMagnitude > 0.01f ? offset : Vector3.forward);
    }
}

