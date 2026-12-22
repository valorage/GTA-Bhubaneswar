using UnityEngine;

/// <summary>Orbit camera behind the player or their vehicle, with wall collision and auto-follow while driving.</summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public float sensitivity = 2.2f;
    private float yaw, pitch = 14f, distance = 4.5f, idleMouse;
    private Vector3 shakeOffset;
    private float shake;
    private Camera cam;
    private float baseFov;
    private readonly RaycastHit[] hits = new RaycastHit[24];

    public void Shake(float amount) => shake = Mathf.Max(shake, amount);

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        cam = GetComponent<Camera>();
        baseFov = cam != null ? cam.fieldOfView : 62f;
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
            // Swing behind the vehicle soon after the mouse goes idle, faster at speed.
            if (idleMouse > 0.5f && Mathf.Abs(v.Speed) > 2f)
            {
                float behind = v.transform.eulerAngles.y + (v.Speed < -1f ? 180f : 0f);
                float follow = Mathf.Lerp(2f, 5f, Mathf.Clamp01(Mathf.Abs(v.Speed) / v.maxSpeed));
                yaw = Mathf.LerpAngle(yaw, behind, 1f - Mathf.Exp(-follow * Time.deltaTime));
                pitch = Mathf.Lerp(pitch, 12f, 1f - Mathf.Exp(-1.5f * Time.deltaTime));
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
        int count = Physics.SphereCastNonAlloc(pivot, 0.25f, back, hits, wantDistance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit h = hits[i];
            if (h.collider.transform.IsChildOf(target) || h.collider.transform.IsChildOf(player.transform)) continue;
            // Only walls and buildings block the view: ignore people, passing vehicles and thin
            // poles, pillars and lamps, which used to make the camera pop in and out while driving.
            if (h.collider.attachedRigidbody != null) continue;
            Vector3 e = h.collider.bounds.extents;
            if (e.x < 0.6f && e.z < 0.6f) continue;
            if (h.distance > 0f) allowed = Mathf.Min(allowed, h.distance - 0.1f);
        }
        distance = allowed < distance ? Mathf.Lerp(distance, allowed, 1f - Mathf.Exp(-25f * Time.deltaTime))
                                      : Mathf.Lerp(distance, allowed, 1f - Mathf.Exp(-3f * Time.deltaTime));
        distance = Mathf.Max(0.8f, distance);

        // A touch more field of view at speed.
        if (cam != null)
        {
            float speed01 = player.InVehicle ? Mathf.Clamp01(Mathf.Abs(player.vehicle.Speed) / player.vehicle.maxSpeed) : 0f;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov + 9f * speed01, 1f - Mathf.Exp(-3f * Time.deltaTime));
        }

        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 2f);
        shakeOffset = Random.insideUnitSphere * shake * 0.3f;
        transform.position = pivot + back * distance + shakeOffset;
        transform.rotation = Quaternion.LookRotation(pivot - transform.position + Vector3.up * 0.0f);
    }
}
