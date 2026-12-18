using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Dev tool: enters Play mode, lets the city run for a few seconds, then saves screenshots
/// from fixed viewpoints plus the live gameplay camera, and a short self-check report.
/// Menu: Tools > Master Canteen > Capture Preview Screenshots.
/// Command line: Unity.exe -batchmode -projectPath UnityProject -executeMethod PreviewCapture.Run -logFile -
/// Output: UnityProject/Captures/ (git-ignored).
/// </summary>
[InitializeOnLoad]
public static class PreviewCapture
{
    private const string Key = "PreviewCapture.Active";
    private static int frames;
    private static Vector3[] startPositions;

    static PreviewCapture()
    {
        if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick;
    }

    [MenuItem("Tools/Master Canteen/Capture Preview Screenshots")]
    public static void Run()
    {
        SessionState.SetBool(Key, true);
        GameManager.SavingDisabled = true;
        frames = 0;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        if (!EditorApplication.isPlaying) EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        GameManager.SavingDisabled = true;
        frames++;
        if (frames == 30)
        {
            startPositions = new Vector3[TrafficManager.All.Count];
            for (int i = 0; i < startPositions.Length; i++) startPositions[i] = TrafficManager.All[i] != null ? TrafficManager.All[i].transform.position : Vector3.zero;
        }
        if (frames < 400) return;

        EditorApplication.update -= Tick;
        SessionState.SetBool(Key, false);
        try { CaptureAll(); }
        catch (System.Exception e) { Debug.LogError("Capture failed: " + e); }
        if (Application.isBatchMode) EditorApplication.Exit(0);
        else EditorApplication.ExitPlaymode();
    }

    private static void CaptureAll()
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures"));
        Directory.CreateDirectory(dir);
        Camera cam = Camera.main;

        // 1. The real gameplay view, HUD excluded (IMGUI is not part of camera rendering).
        Save(cam, Path.Combine(dir, "0_gameplay_camera.png"));

        var follow = cam.GetComponent<ThirdPersonCamera>();
        follow.enabled = false;
        Shot(cam, dir, "1_square_aerial", new Vector3(45, 32, -55), new Vector3(0, 0, 5));
        Shot(cam, dir, "2_square_street", new Vector3(-9, 1.7f, -34), new Vector3(4, 2.5f, 10));
        Shot(cam, dir, "3_home", new Vector3(98, 4.5f, 58), new Vector3(113, 1.5f, 73));
        Shot(cam, dir, "4_shop", new Vector3(56, 2.2f, 109), new Vector3(60, 1.6f, 118));
        Shot(cam, dir, "5_station", new Vector3(-128, 14, -45), new Vector3(-185, 4, 0));
        Shot(cam, dir, "6_overview", new Vector3(60, 230, -230), new Vector3(0, 0, 0));
        Shot(cam, dir, "7_janpath_traffic", new Vector3(6, 2.2f, -70), new Vector3(0, 1.5f, -20));
        Shot(cam, dir, "8_lane", new Vector3(104, 2.0f, 20), new Vector3(98, 2f, 60));
        Shot(cam, dir, "9_chai_stall", new Vector3(26, 2.2f, -12), new Vector3(20, 1.4f, -18));
        follow.enabled = true;

        // Self-check report.
        int moved = 0, total = 0;
        for (int i = 0; i < startPositions.Length && i < TrafficManager.All.Count; i++)
        {
            var v = TrafficManager.All[i];
            if (v == null || v.GetComponent<TrafficAgent>() == null) continue;
            total++;
            if (Vector3.Distance(v.transform.position, startPositions[i]) > 3f) moved++;
        }
        int renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
        string report =
            $"traffic moving: {moved}/{total}\n" +
            $"pedestrians: {Pedestrian.All.Count}\n" +
            $"renderers: {renderers}\n" +
            $"interactables: {Interactable.All.Count}\n" +
            $"player at: {PlayerController.Instance.transform.position}\n" +
            $"mission marker: {MissionSystem.Instance.NextMarker}\n" +
            $"game data: {GameData.Data.npcs.Count} npcs, {GameData.Data.missions.Count} missions\n" +
            $"clock: {GameManager.Instance.ClockText}\n";
        report += SmokeTest();
        File.WriteAllText(Path.Combine(dir, "report.txt"), report);
        Debug.Log("PREVIEW REPORT\n" + report + "Saved to " + dir);
    }

    /// <summary>Exercises the shop, dues, vehicle and wanted systems without the AI server.</summary>
    private static string SmokeTest()
    {
        var gm = GameManager.Instance;
        var shop = Object.FindObjectsByType<AiNpc>(FindObjectsSortMode.None);
        AiNpc bapi = System.Array.Find(shop, n => n.npcId == "bapi_bhai");
        var sb = new System.Text.StringBuilder("--- smoke test ---\n");
        void Check(string what, bool ok) => sb.Append(ok ? "PASS " : "FAIL ").Append(what).Append('\n');

        gm.flags.Add("dues_owed");
        int cash0 = gm.Cash + 100;
        gm.AddCash(100);
        var req = new NpcTalkRequest { npcId = "bapi_bhai", playerMessage = "Bhai, gote khira packet dia", context = gm.BuildContext(bapi) };
        var reply = OfflineFallback.Reply(req);
        Check("fallback understands 'khira' as a milk sale", reply.actions.Exists(a => a.type == "SELL" && a.itemId == "milk"));
        Check("fallback mentions the dues", reply.english.Contains("owes"));
        foreach (var a in reply.actions) gm.ApplyNpcAction(bapi, a);
        Check("milk in inventory", gm.HasItem("milk"));
        Check("charged Rs 30", gm.Cash == cash0 - 30);

        req.playerMessage = "ok, I will pay the baki also";
        req.context = gm.BuildContext(bapi);
        foreach (var a in OfflineFallback.Reply(req).actions) gm.ApplyNpcAction(bapi, a);
        Check("dues paid (Rs 40)", gm.flags.Contains("dues_paid") && gm.Cash == cash0 - 70);

        var bad = new NpcAction { type = "SELL", itemId = "not_in_shop", quantity = 1 };
        Check("unknown item rejected", gm.ApplyNpcAction(bapi, bad) == null);
        var greedy = new NpcAction { type = "SELL", itemId = "bread", quantity = 1, amount = 1 };
        int before = gm.Cash; gm.ApplyNpcAction(bapi, greedy);
        Check("AI can't sell below 80% of price", before - gm.Cash == 32);

        Vehicle scooter = TrafficManager.All.Find(v => v != null && v.name == "Subham's scooter");
        PlayerController.Instance.EnterVehicle(scooter);
        Check("player rides the scooter", PlayerController.Instance.InVehicle && scooter.PhysicsMode);
        PlayerController.Instance.ExitVehicle();
        Check("player gets off", !PlayerController.Instance.InVehicle);

        WantedSystem.Instance.ReportCrime(1, "test");
        Check("wanted level 1 after a crime", WantedSystem.Instance.Stars == 1);
        WantedSystem.Instance.Clear();
        return sb.ToString();
    }

    private static void Shot(Camera cam, string dir, string name, Vector3 from, Vector3 at)
    {
        cam.transform.position = from;
        cam.transform.rotation = Quaternion.LookRotation(at - from);
        Save(cam, Path.Combine(dir, name + ".png"));
    }

    private static void Save(Camera cam, string path)
    {
        const int w = 1600, h = 900;
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }
}
