using UnityEngine;
using System.Collections.Generic;

public class WantedPoliceSystem : MonoBehaviour
{
    public bool wanted;
    public int stars;
    public float escapeTimer;
    private readonly List<GameObject> officers = new List<GameObject>();
    private Transform player;

    private void Start() { player = GameObject.Find("Player")?.transform; }

    public void Trigger(string reason)
    {
        if (wanted) return;
        wanted = true; stars = 1; escapeTimer = 0;
        Debug.Log("WANTED: " + reason);
        for (int i = 0; i < 3; i++)
        {
            if (player == null) break;
            GameObject officer = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            officer.name = "Odisha Police " + (i + 1);
            officer.transform.position = player.position + new Vector3((i - 1) * 12f, 1.2f, -10f);
            officer.GetComponent<Renderer>().material.color = new Color(0.12f, 0.28f, 0.62f);
            officers.Add(officer);
        }
    }

    private void Update()
    {
        if (!wanted || player == null) return;
        float closest = 999f;
        foreach (GameObject officer in officers)
        {
            if (officer == null) continue;
            Vector3 direction = player.position - officer.transform.position;
            float distance = direction.magnitude;
            closest = Mathf.Min(closest, distance);
            officer.transform.position += direction.normalized * 5f * Time.deltaTime;
            officer.transform.LookAt(player.position);
            if (distance < 1.8f)
            {
                wanted = false; stars = 0;
                officers.Clear();
                Debug.Log("MISSION UNSUCCESSFUL: Police caught you. Press R to restart.");
                return;
            }
        }
        if (closest > 35f)
        {
            escapeTimer += Time.deltaTime;
            if (escapeTimer > 12f) ClearWanted();
        }
        else escapeTimer = 0;
    }

    private void ClearWanted()
    {
        wanted = false; stars = 0; escapeTimer = 0;
        foreach (GameObject officer in officers) if (officer != null) Destroy(officer);
        officers.Clear();
        Debug.Log("Escape successful: wanted level cleared.");
    }

    private void OnGUI()
    {
        if (!wanted) return;
        GUI.Box(new Rect(Screen.width / 2 - 120, 15, 240, 55), "WANTED LEVEL  ★");
        GUI.Label(new Rect(Screen.width / 2 - 100, 42, 200, 24), "Stay away from police to escape");
    }
}

