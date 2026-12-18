using UnityEngine;

/// <summary>Orbit camera behind the player or their vehicle, with wall collision and auto-follow while driving.</summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public float sensitivity = 2.2f;
    private float yaw, pitch = 14f, distance = 4.5f, idleMouse;
    private Vector3 shakeOffset;
    private float shake;

    public void Shake(float amount) => shake = Mathf.Max(shake, amount);

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (PlayerController.Instance != null) yaw = PlayerController.Instance.transform.eulerAngles.y;
    }

    private void LateUpdate()
    {
        var player = PlayerController.Instance;
        if (player == null) return;
        bool blocked = GameManager.Instance != null && GameManager.Instance.InputBlocked;

        if (!blocked)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }
        else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        bool look = Cursor.lockState == CursorLockMode.Locked && !blocked;
        float mx = look ? Input.GetAxis("Mouse X") : 0f, my = look ? Input.GetAxis("Mouse Y") : 0f;
        yaw += mx * sensitivity;
        pitch = Mathf.Clamp(pitch - my * sensitivity, -10f, 70f);
        idleMouse = Mathf.Abs(mx) + Mathf.Abs(my) > 0.01f ? 0f : idleMouse + Time.deltaTime;

        Transform target; float wantDistance; float pivotHeight;
        if (player.InVehicle)
        {
            Vehicle v = player.vehicle;
            target = v.transform;
            wantDistance = v.twoWheeler ? 4.2f : Mathf.Max(6f, v.length * 1.5f);
            pivotHeight = v.height * 0.9f + 0.6f;
            // Swing behind the vehicle when the mouse is idle and we're moving.
            if (idleMouse > 1.2f && Mathf.Abs(v.Speed) > 3f)
            {
                float behind = v.transform.eulerAngles.y + (v.Speed < -1f ? 180f : 0f);
                yaw = Mathf.LerpAngle(yaw, behind, 2.5f * Time.deltaTime);
                pitch = Mathf.Lerp(pitch, 12f, Time.deltaTime);
            }
        }
        else
        {
            target = player.transform;
            wantDistance = 4.3f;
            pivotHeight = 1.6f;
        }

        Vector3 pivot = target.position + Vector3.up * pivotHeight;
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
        Vector3 back = rot * Vector3.back;
        float allowed = wantDistance;
        foreach (RaycastHit h in Physics.SphereCastAll(pivot, 0.25f, back, wantDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(target) || h.collider.transform.IsChildOf(player.transform)) continue;
            if (h.collider.GetComponentInParent<Pedestrian>() != null) continue;
            if (h.distance > 0f) allowed = Mathf.Min(allowed, h.distance - 0.1f);
        }
        distance = allowed < distance ? allowed : Mathf.Lerp(distance, allowed, 4f * Time.deltaTime);
        distance = Mathf.Max(0.8f, distance);

        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 2f);
        shakeOffset = Random.insideUnitSphere * shake * 0.3f;
        transform.position = pivot + back * distance + shakeOffset;
        transform.rotation = Quaternion.LookRotation(pivot - transform.position + Vector3.up * 0.0f);
    }
}
