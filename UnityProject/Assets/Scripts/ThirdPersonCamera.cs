using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    private Transform target;
    public float distance = 8f;
    public float height = 4f;
    public float sensitivity = 2f;
    private float yaw;
    private float pitch = 18f;

    private void Start()
    {
        target = GameObject.Find("Player")?.transform;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void Update()
    {
        if (target == null) return;
        yaw += Input.GetAxis("Mouse X") * sensitivity;
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivity, 5f, 55f);
        if (Input.GetKeyDown(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
    }

    private void LateUpdate()
    {
        if (target == null) return;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 position = target.position - rotation * Vector3.forward * distance + Vector3.up * height;
        transform.position = position;
        transform.LookAt(target.position + Vector3.up * 1.5f);
    }
}

