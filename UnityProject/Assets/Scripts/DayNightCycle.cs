using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    public float cycleDuration = 300f;

    private void Update()
    {
        float angle = (Time.time / cycleDuration) * 360f;
        transform.rotation = Quaternion.Euler(angle, 30f, 0f);
        float sunHeight = Mathf.Clamp01(Vector3.Dot(transform.forward, Vector3.down) * -1f + 0.5f);
        RenderSettings.ambientLight = Color.Lerp(new Color(0.08f,0.10f,0.16f), new Color(0.55f,0.58f,0.60f), sunHeight);
    }
}

