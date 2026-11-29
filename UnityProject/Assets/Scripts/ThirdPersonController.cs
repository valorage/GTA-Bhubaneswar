using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ThirdPersonController : MonoBehaviour
{
    public float walkSpeed = 5f;
    public float runSpeed = 9f;
    private CharacterController controller;

    private void Awake() { controller = GetComponent<CharacterController>(); }

    private void Update()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Transform cameraTransform = Camera.main != null ? Camera.main.transform : null;
        Vector3 forward = cameraTransform != null ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized : Vector3.forward;
        Vector3 right = cameraTransform != null ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized : Vector3.right;
        Vector3 move = (forward * vertical + right * horizontal).normalized;
        if (move.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), 12f * Time.deltaTime);
        }
        float speed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;
        Vector3 velocity = move * speed + Vector3.down * 9f;
        controller.Move(velocity * Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.H))
        {
            WantedPoliceSystem wanted = FindObjectOfType<WantedPoliceSystem>();
            if (wanted != null) wanted.Trigger("You attacked a civilian");
        }
    }
}

