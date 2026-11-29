using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    public float speed = 6f;
    public float lookSensitivity = 2f;
    private CharacterController controller;
    private Transform view;
    private float pitch;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        view = transform.Find("Main Camera");
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            Cursor.lockState = CursorLockMode.None;
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
            Cursor.lockState = CursorLockMode.Locked;

        float mouseX = Input.GetAxis("Mouse X") * lookSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * lookSensitivity;
        transform.Rotate(Vector3.up * mouseX);
        pitch = Mathf.Clamp(pitch - mouseY, -75f, 75f);
        if (view != null) view.localRotation = Quaternion.Euler(pitch, 0, 0);

        Vector3 movement = (transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical")).normalized;
        if (Input.GetKey(KeyCode.LeftShift)) movement *= 1.6f;
        if (controller != null)
        {
            controller.Move((movement * speed + Vector3.down * 9f) * Time.deltaTime);
        }
    }
}

