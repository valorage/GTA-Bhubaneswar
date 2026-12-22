using UnityEngine;

/// <summary>
/// Entry point. Builds the Master Canteen area of Bhubaneswar at runtime: city, traffic,
/// people, story characters, police, missions, HUD, the player and the camera.
/// Works with any scene (Assets/Scenes/Demo.unity is the default).
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindFirstObjectByType<GameBootstrap>() == null)
            new GameObject("Master Canteen - Chapter 1").AddComponent<GameBootstrap>();
    }

    private void Awake()
    {
        Physics.gravity = new Vector3(0, -15f, 0);
        foreach (Camera c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) Destroy(c.gameObject);
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);

        var gm = gameObject.AddComponent<GameManager>();
        gameObject.AddComponent<WantedSystem>();
        gameObject.AddComponent<ChatWindow>();
        gameObject.AddComponent<Hud>();

        SetupLighting(gm);
        CityBuilder.BuildAll(transform);
        BuildSignalsAndNightLights(gm);

        TrafficManager.Spawn(new GameObject("Traffic").transform);
        Pedestrian.Populate(new GameObject("Pedestrians").transform, 80);
        SpawnStoryCast();

        // Subham's own scooter, parked in the yard.
        TrafficManager.Park(VehicleKind.Scooter, CityMap.ScooterAtHome, Quaternion.Euler(0, 0, 0), null, new System.Random(3)).name = "Subham's scooter";

        PlayerController.Create(CityMap.PlayerSpawn, Quaternion.Euler(0, -90, 0));
        var cam = new GameObject("Main Camera") { tag = "MainCamera" };
        var camera = cam.AddComponent<Camera>();
        camera.farClipPlane = 450f; camera.nearClipPlane = 0.15f; camera.fieldOfView = 62f;
        if (RenderSettings.skybox == null) camera.clearFlags = CameraClearFlags.SolidColor;
        cam.AddComponent<AudioListener>();
        cam.AddComponent<ThirdPersonCamera>();
        SoundFx.Loop(cam, SoundFx.AmbienceClip, 0.22f, 0f);

        gameObject.AddComponent<MissionSystem>(); // after the cast exists
    }

    private static void SetupLighting(GameManager gm)
    {
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.75f;
        gm.sun = sun;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; // sky / horizon / ground colours, set by the day cycle
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 140f;
        RenderSettings.fogEndDistance = 430f;
        // Load the sky from Resources so the shader ships in WebGL builds (Shader.Find alone can't pull it in).
        Material skyAsset = Resources.Load<Material>("Materials/CitySky");
        Shader sky = skyAsset != null ? skyAsset.shader : Shader.Find("Skybox/Procedural");
        if (sky != null && sky.isSupported)
        {
            var mat = skyAsset != null ? new Material(skyAsset) : new Material(sky);
            mat.SetFloat("_AtmosphereThickness", 1.1f);
            mat.SetColor("_SkyTint", new Color(0.55f, 0.62f, 0.7f));
            RenderSettings.skybox = mat;
        }
        else RenderSettings.skybox = null;
        QualitySettings.shadowDistance = 80f; // far shadows are barely visible through the haze but cost a lot in WebGL
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.High;
    }

    private static void BuildSignalsAndNightLights(GameManager gm)
    {
        Transform root = new GameObject("Signals").transform;
        // Each head faces the traffic it controls (keep-left approach lanes).
        Props.Signal(root, new Vector3(-12.8f, 0, -10.5f), Vector3.back, true);    // northbound
        Props.Signal(root, new Vector3(12.8f, 0, 10.5f), Vector3.forward, true);   // southbound
        Props.Signal(root, new Vector3(-12.8f, 0, 10.5f), Vector3.left, false);    // eastbound
        Props.Signal(root, new Vector3(12.8f, 0, -10.5f), Vector3.right, false);   // westbound

        Vector3[] lamps =
        {
            new Vector3(0, 7, 0), new Vector3(16, 6, 16), new Vector3(-16, 6, -16), new Vector3(-168, 7, 0),
            new Vector3(-168, 7, 35), new Vector3(60, 5, 113), new Vector3(110, 4, 72), new Vector3(160, 5, -98), new Vector3(21, 4, -15),
        };
        foreach (Vector3 p in lamps)
        {
            var l = new GameObject("Night light").AddComponent<Light>();
            l.transform.position = p;
            l.type = LightType.Point; l.range = 22f; l.intensity = 1.6f; l.color = new Color(1f, 0.82f, 0.55f);
            l.enabled = false;
            gm.nightLights.Add(l);
        }
    }

    private static void SpawnStoryCast()
    {
        Transform cast = new GameObject("Story cast").transform;

        var maaStyle = new HumanStyle
        {
            skin = new Color(0.6f, 0.43f, 0.3f), shirt = new Color(0.85f, 0.35f, 0.45f), pants = new Color(0.85f, 0.35f, 0.45f),
            hair = new Color(0.08f, 0.07f, 0.07f), female = true, height = 1.56f, accent = new Color(0.95f, 0.8f, 0.2f),
            shoes = Footwear.Sandals, shoeColor = new Color(0.5f, 0.3f, 0.2f), faceSeed = 11, detailed = true,
        };
        StoryCast.Maa = Pedestrian.Spawn(cast, maaStyle, CityMap.MaaSpot, Quaternion.Euler(0, -90, 0), true, "Maa");
        StoryCast.Maa.important = true;

        var bapiStyle = new HumanStyle
        {
            skin = new Color(0.52f, 0.37f, 0.26f), shirt = new Color(0.95f, 0.95f, 0.92f), pants = new Color(0.25f, 0.45f, 0.35f),
            hair = new Color(0.35f, 0.35f, 0.35f), lungi = true, height = 1.68f,
            collar = true, sleeves = Sleeves.Short, untucked = true, build = 1.18f, moustache = true, glasses = true, hairStyle = HairStyle.Receding,
            shoes = Footwear.Sandals, shoeColor = new Color(0.3f, 0.22f, 0.15f), faceSeed = 21, detailed = true,
        };
        StoryCast.Shopkeeper = Pedestrian.Spawn(cast, bapiStyle, CityMap.ShopkeeperSpot, Quaternion.Euler(0, 180, 0), true, "Bapi Bhai");
        AiNpc.Attach(StoryCast.Shopkeeper, "bapi_bhai", "Bapi Bhai", 3.3f);

        var chaiStyle = new HumanStyle
        {
            skin = new Color(0.45f, 0.31f, 0.21f), shirt = new Color(0.9f, 0.85f, 0.6f), pants = new Color(0.9f, 0.9f, 0.85f),
            hair = new Color(0.2f, 0.2f, 0.2f), lungi = true, height = 1.65f,
            vest = true, beardStyle = BeardStyle.Stubble, moustache = true, hairStyle = HairStyle.Curly, build = 0.96f,
            shoes = Footwear.Sandals, shoeColor = new Color(0.3f, 0.22f, 0.15f), faceSeed = 31,
        };
        var chai = Pedestrian.Spawn(cast, chaiStyle, CityMap.ChaiwalaSpot, Quaternion.Euler(0, 0, 0), true, "Mama");
        AiNpc.Attach(chai, "mama_chaiwala", "Mama (chai stall)", 3.2f);

        var rabiStyle = new HumanStyle
        {
            skin = new Color(0.5f, 0.35f, 0.24f), shirt = new Color(0.2f, 0.3f, 0.5f), pants = new Color(0.2f, 0.3f, 0.5f),
            hair = Color.black, height = 1.72f, cap = true,
            sleeves = Sleeves.Long, collar = true, beardStyle = BeardStyle.Goatee, moustache = true, watch = true,
            shoes = Footwear.Sneakers, shoeColor = new Color(0.3f, 0.3f, 0.32f), shoeAccent = new Color(0.8f, 0.4f, 0.1f), faceSeed = 41, detailed = true,
        };
        StoryCast.Rabi = Pedestrian.Spawn(cast, rabiStyle, CityMap.GarageSpot + new Vector3(2.5f, 0, -1.5f), Quaternion.Euler(0, 0, 0), true, "Rabi");
        StoryCast.Rabi.important = true;

        var jaguStyle = new HumanStyle
        {
            skin = new Color(0.48f, 0.33f, 0.22f), shirt = new Color(0.95f, 0.75f, 0.1f), pants = new Color(0.1f, 0.1f, 0.12f),
            hair = Color.black, height = 1.8f,
            collar = true, sleeves = Sleeves.Rolled, untucked = true, jeans = true, build = 1.1f, beardStyle = BeardStyle.Goatee, moustache = true,
            hairStyle = HairStyle.SidePart, watch = true, shoes = Footwear.Formal, shoeColor = new Color(0.25f, 0.12f, 0.06f), faceSeed = 51, detailed = true,
        };
        StoryCast.Jagu = Pedestrian.Spawn(cast, jaguStyle, CityMap.JaguSpot, Quaternion.Euler(0, 90, 0), true, "Jagu Bhai");
        StoryCast.Jagu.important = true;

        // Traffic constable on the podium in the middle of the square, waving traffic through.
        var cop = Pedestrian.Spawn(cast, HumanStyle.Police(), new Vector3(0, 0.8f, 0), Quaternion.Euler(0, 90, 0), true, "Traffic constable");
        cop.important = true;
        cop.rig.waving = true;
    }
}
