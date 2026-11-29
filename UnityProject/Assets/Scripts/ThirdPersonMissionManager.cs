using UnityEngine;

public class ThirdPersonMissionManager : MonoBehaviour
{
    private int stage;
    private bool resultShown;

    private void Update()
    {
        Vector3[] objectives = {
            new Vector3(24, 1.2f, 24),
            new Vector3(-32, 1.2f, 28),
            new Vector3(-36, 1.2f, -34)
        };

        if (stage >= objectives.Length) return;
        if (Vector3.Distance(transform.position, objectives[stage]) < 4f && !resultShown)
        {
            resultShown = true;
            stage++;
            Debug.Log("MISSION ACCOMPLISHED: Objective " + stage);
        }
        if (Input.GetKeyDown(KeyCode.R))
        {
            transform.position = new Vector3(0, 1.2f, -36);
            stage = 0; resultShown = false;
            Debug.Log("Mission restarted");
        }
    }

    private void OnGUI()
    {
        string mission = stage == 0 ? "Market Trade — talk to Madhusmita" :
                         stage == 1 ? "Temple Visit — reach Lingaraj Temple" :
                         stage == 2 ? "Railway Arrival — reach the station" : "Chapter Complete";
        GUI.Box(new Rect(15, 100, 330, 70), "STORY DASHBOARD\nChapter " + (stage + 1) + ": Bhubaneswar\nNext: " + mission);
        if (resultShown)
        {
            GUI.Box(new Rect(Screen.width / 2 - 180, Screen.height / 2 - 60, 360, 120), "MISSION ACCOMPLISHED\nThe next objective is now shown in the story dashboard.");
            if (GUI.Button(new Rect(Screen.width / 2 - 55, Screen.height / 2 + 15, 110, 30), "Continue")) resultShown = false;
        }
    }
}

