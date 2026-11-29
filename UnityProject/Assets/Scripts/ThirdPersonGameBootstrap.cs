using System;
using UnityEngine;

public class ThirdPersonGameBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartDemo()
    {
        if (FindObjectOfType<ThirdPersonGameBootstrap>() == null)
            new GameObject("3D Bhubaneswar Demo").AddComponent<ThirdPersonGameBootstrap>();
    }

    private void Awake()
    {
        Physics.gravity = new Vector3(0, -20f, 0);
        CreateWorld();
        CreatePlayer();
        CreateCivilians();
        CreatePolice();
        CreateTraffic();
        CreateShopkeeper();
    }

    private void CreateWorld()
    {
        CreateGround(new Vector3(0, -0.05f, 0), new Vector3(120, 0.1f, 120), new Color(0.28f, 0.45f, 0.25f));
        CreateRoad(new Vector3(0, 0.02f, 0), new Vector3(14, 0.05f, 110));
        CreateRoad(new Vector3(0, 0.02f, 0), new Vector3(110, 0.05f, 14));
        CreateBuilding("Lingaraj Temple", new Vector3(-32, 5, 28), new Vector3(18, 10, 18), new Color(0.78f, 0.64f, 0.43f));
        CreateBuilding("Janpath Market", new Vector3(24, 4, 18), new Vector3(22, 8, 14), new Color(0.75f, 0.42f, 0.25f));
        CreateBuilding("Bhubaneswar Railway Station", new Vector3(-36, 5, -34), new Vector3(28, 10, 12), new Color(0.50f, 0.60f, 0.68f));
        CreateBuilding("Ekamra Haat", new Vector3(38, 4, -28), new Vector3(20, 8, 16), new Color(0.72f, 0.52f, 0.33f));
        CreateLandmarkTrees();
        CreateLighting();
        RenderSettings.skybox = null;
        Camera.main?.SetReplacementShader(null, "");
    }

    private void CreateGround(Vector3 position, Vector3 scale, Color color)
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Green City Ground"; ground.transform.position = position; ground.transform.localScale = scale;
        ground.GetComponent<Renderer>().material.color = color;
    }

    private void CreateRoad(Vector3 position, Vector3 scale)
    {
        GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
        road.name = "Road"; road.transform.position = position; road.transform.localScale = scale;
        road.GetComponent<Renderer>().material.color = new Color(0.12f, 0.14f, 0.16f);
    }

    private void CreateBuilding(string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject building = GameObject.CreatePrimitive(PrimitiveType.Cube);
        building.name = name; building.transform.position = position; building.transform.localScale = scale;
        building.GetComponent<Renderer>().material.color = color;
        for (float x = -scale.x / 2 + 2f; x < scale.x / 2; x += 4f)
        {
            for (float y = -scale.y / 2 + 2f; y < scale.y / 2; y += 3f)
            {
                GameObject window = GameObject.CreatePrimitive(PrimitiveType.Cube);
                window.name = name + " Window";
                window.transform.position = position + new Vector3(x, y, scale.z / 2 + 0.02f);
                window.transform.localScale = new Vector3(1.5f, 1.2f, 0.08f);
                window.GetComponent<Renderer>().material.color = new Color(0.55f, 0.75f, 0.82f);
            }
        }
    }

    private void CreateLandmarkTrees()
    {
        for (int i = 0; i < 18; i++)
        {
            float x = -48 + (i % 6) * 19f;
            float z = -44 + (i / 6) * 27f;
            if (Mathf.Abs(x) < 12f) x += 18f;
            CreateTree(new Vector3(x, 0, z));
        }
    }

    private void CreateTree(Vector3 position)
    {
        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Tree"; trunk.transform.position = position + Vector3.up * 2f; trunk.transform.localScale = new Vector3(0.5f, 2f, 0.5f);
        trunk.GetComponent<Renderer>().material.color = new Color(0.35f, 0.19f, 0.08f);
        GameObject leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leaves.transform.position = position + Vector3.up * 5f; leaves.transform.localScale = new Vector3(4f, 4f, 4f);
        leaves.GetComponent<Renderer>().material.color = new Color(0.12f, 0.48f, 0.18f);
    }

    private void CreatePlayer()
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player"; player.transform.position = new Vector3(0, 1.2f, -36f);
        player.GetComponent<Renderer>().material.color = new Color(0.95f, 0.68f, 0.20f);
        Destroy(player.GetComponent<CapsuleCollider>());
        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 2f; controller.radius = 0.5f; controller.center = Vector3.up;
        player.AddComponent<ThirdPersonController>();
        player.AddComponent<ThirdPersonMissionManager>();

        GameObject cameraObject = new GameObject("Main Camera"); cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>(); cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<ThirdPersonCamera>();
    }

    private void CreateCivilians()
    {
        Vector3[] positions = { new Vector3(8,1,-20), new Vector3(-12,1,8), new Vector3(30,1,-2), new Vector3(-25,1,-10) };
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject civilian = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            civilian.name = "Civilian " + (i + 1); civilian.transform.position = positions[i];
            civilian.GetComponent<Renderer>().material.color = i % 2 == 0 ? new Color(0.75f,0.55f,0.35f) : new Color(0.35f,0.55f,0.75f);
            civilian.AddComponent<CivilianActor>();
        }
    }

    private void CreatePolice()
    {
        // Police officers activate through WantedSystem when combat occurs.
        new GameObject("Police System").AddComponent<WantedPoliceSystem>();
    }

    private void CreateTraffic()
    {
        Vector3[] positions = { new Vector3(-4,0.8f,10), new Vector3(4,0.8f,-18), new Vector3(22,0.8f,3) };
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject car = GameObject.CreatePrimitive(PrimitiveType.Cube);
            car.name = "Traffic Vehicle " + (i + 1); car.transform.position = positions[i]; car.transform.localScale = new Vector3(3.2f,1.2f,5.8f);
            car.GetComponent<Renderer>().material.color = i == 0 ? Color.yellow : i == 1 ? Color.red : Color.blue;
            car.AddComponent<TrafficVehicle>();
        }
    }

    private void CreateShopkeeper()
    {
        GameObject shopkeeper = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        shopkeeper.name = "Madhusmita"; shopkeeper.transform.position = new Vector3(24,1.2f,24);
        shopkeeper.GetComponent<Renderer>().material.color = new Color(0.90f,0.45f,0.20f);
        shopkeeper.AddComponent<ShopkeeperInteraction>();
    }

    private void CreateLighting()
    {
        // Create a directional light to simulate sunlight
        GameObject lightGameObject = new GameObject("Sunlight");
        Light light = lightGameObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.color = Color.white;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);

        // Create ambient light
        RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.5f);
    }
}
