using UnityEngine;

public class TrafficVehicle : MonoBehaviour
{
    private float direction = 1f;

    private void Start()
    {
        direction = transform.position.z > 0 ? -1f : 1f;
    }

    private void Update()
    {
        transform.Translate(Vector3.forward * direction * 4f * Time.deltaTime, Space.World);
        if (transform.position.z > 52f) transform.position = new Vector3(transform.position.x, transform.position.y, -52f);
        if (transform.position.z < -52f) transform.position = new Vector3(transform.position.x, transform.position.y, 52f);
    }
}

