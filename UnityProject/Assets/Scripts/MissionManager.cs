using UnityEngine;

public class MissionManager : MonoBehaviour
{
    private Vector3 target;
    private bool complete;
    public string MissionTitle { get; private set; } = "Ekamra Welcome";
    public bool Complete => complete;

    public void Initialize(Vector3 missionTarget)
    {
        target = missionTarget;
    }

    private void Update()
    {
        if (complete) return;
        if (Vector3.Distance(transform.position, target) < 3f)
        {
            complete = true;
            Debug.Log("Mission complete: " + MissionTitle);
        }
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(10, 10, 300, 64), complete
            ? "MISSION COMPLETE\nReward: 100 coins"
            : "MISSION: " + MissionTitle + "\nReach the market and talk to Madhusmita");
    }
}

