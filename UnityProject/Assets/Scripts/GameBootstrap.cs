using UnityEngine;

public class GameBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateWorld()
    {
        if (Object.FindObjectOfType<GameBootstrap>() == null)
        {
            new GameObject("Game Bootstrap").AddComponent<GameBootstrap>();
        }
    }

    private void Awake()
    {
        // Legacy first-person prototype is disabled in favor of ThirdPersonGameBootstrap.
        return;

        Physics.gravity = new Vector3(0, -20f, 0);
        CreateGround();
        CreateRoad();
        CreateLandmarks();
        CreatePlayer();
        CreateShopkeeper();
        CreateMissionMarker();
    }

    private void CreateGround()
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Bhubaneswar Demo Ground";
        ground.transform.localScale = new Vector3(6f, 1f, 6f);
        ground.GetComponent<Renderer>().material.color = new Color(0.35f, 0.55f, 0.28f);
    }

    private void CreateRoad()
    {
        GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
        road.name = "Janpath Road";
        road.transform.position = new Vector3(0, 0.03f, 0);
        road.transform.localScale = new Vector3(8f, 0.05f, 60f);
        road.GetComponent<Renderer>().material.color = new Color(0.18f, 0.18f, 0.19f);
    }

    private void CreateLandmarks()
    {
        CreateBuilding("Lingaraj Temple", new Vector3(-18, 3, 20), new Vector3(8, 6, 8), new Color(0.78f, 0.67f, 0.48f));
        CreateBuilding("Market", new Vector3(8, 2, 8), new Vector3(10, 4, 8), new Color(0.7f, 0.45f, 0.25f));
        CreateBuilding("Railway Building", new Vector3(-15, 2.5f, -18), new Vector3(12, 5, 6), new Color(0.55f, 0.65f, 0.72f));
    }

    private void CreateBuilding(string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject building = GameObject.CreatePrimitive(PrimitiveType.Cube);
        building.name = name;
        building.transform.position = position;
        building.transform.localScale = scale;
        building.GetComponent<Renderer>().material.color = color;
    }

    private void CreatePlayer()
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.transform.position = new Vector3(0, 1.1f, -12);
        player.GetComponent<Renderer>().material.color = Color.blue;
        Object.Destroy(player.GetComponent<CapsuleCollider>());
        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.5f;
        controller.center = new Vector3(0, 0, 0);
        player.AddComponent<PlayerMotor>();

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        cameraObject.transform.SetParent(player.transform);
        cameraObject.transform.localPosition = new Vector3(0, 0.65f, 0);

        MissionManager missions = player.AddComponent<MissionManager>();
        missions.Initialize(new Vector3(8, 1, 8));
        player.AddComponent<DemoSaveManager>();
    }

    private void CreateShopkeeper()
    {
        GameObject npc = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        npc.name = "Madhusmita - Odia Shopkeeper";
        npc.transform.position = new Vector3(8, 1.1f, 12);
        npc.GetComponent<Renderer>().material.color = new Color(0.85f, 0.55f, 0.15f);
        npc.AddComponent<ShopkeeperInteraction>();
    }

    private void CreateMissionMarker()
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "Mission Marker";
        marker.transform.position = new Vector3(8, 0.25f, 8);
        marker.transform.localScale = new Vector3(1.5f, 0.25f, 1.5f);
        marker.GetComponent<Renderer>().material.color = Color.yellow;
    }
}
