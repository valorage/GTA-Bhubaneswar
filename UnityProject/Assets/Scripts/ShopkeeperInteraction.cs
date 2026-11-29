using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class ShopkeeperInteraction : MonoBehaviour
{
    private bool chatOpen;
    private string userMessage = "Namaste";
    private string npcReply = "ଦୋକାନରେ ସ୍ୱାଗତ!";
    private string apiUrl = "http://localhost:8080/api/chat";
    private Transform player;

    private int selectedItem = -1;
    private readonly string[] itemNames = { "1. Odia Tea - INR 20", "2. Jagannath Prasad - INR 30", "3. Bottled Water - INR 10" };
    private readonly int[] itemPrices = { 20, 30, 10 };
    private int cash = 250;

    private void Start()
    {
        GameObject playerObject = GameObject.Find("Player");
        if (playerObject != null) player = playerObject.transform;
    }

    private void Update()
    {
        if (player != null && Vector3.Distance(player.position, transform.position) < 4f)
        {
            if (Input.GetKeyDown(KeyCode.E)) chatOpen = true;
        }
        else if (chatOpen && player != null)
        {
            chatOpen = false;
        }
    }

    private void OnGUI()
    {
        if (player != null && Vector3.Distance(player.position, transform.position) < 4f)
        {
            GUI.Box(new Rect(Screen.width / 2 - 150, Screen.height - 70, 300, 50), "[E] Talk to Madhusmita");
        }

        if (!chatOpen) return;

        Rect panel = new Rect(Screen.width / 2 - 300, Screen.height / 2 - 200, 600, 400);
        GUI.Box(panel, "Madhusmita - Odia Shopkeeper");
        GUI.Label(new Rect(panel.x + 20, panel.y + 40, panel.width - 40, 160), npcReply);
        userMessage = GUI.TextField(new Rect(panel.x + 20, panel.y + 210, panel.width - 180, 28), userMessage, 120);
        if (GUI.Button(new Rect(panel.x + panel.width - 150, panel.y + 210, 130, 28), "Send"))
            StartCoroutine(SendMessage());
        if (GUI.Button(new Rect(panel.x + panel.width - 70, panel.y + 10, 50, 22), "Close")) chatOpen = false;

        // Shop menu
        GUI.Label(new Rect(panel.x + 20, panel.y + 250, 200, 20), "Shop Menu:");
        for (int i = 0; i < itemNames.Length; i++)
        {
            if (GUI.Button(new Rect(panel.x + 20, panel.y + 275 + i * 25, 200, 20), itemNames[i]))
            {
                selectedItem = i;
                npcReply = "ଆପଣ " + itemNames[i] + " ବାଣିଜ୍ୟ କରିଛନ୍ତି।";
            }
        }

        // Cash balance
        GUI.Label(new Rect(panel.x + 250, panel.y + 250, 200, 20), "Cash: INR " + cash);

        if (selectedItem >= 0)
        {
            if (GUI.Button(new Rect(panel.x + 250, panel.y + 275, 160, 28), "Pay INR " + itemPrices[selectedItem]))
            {
                if (cash >= itemPrices[selectedItem])
                {
                    cash -= itemPrices[selectedItem];
                    npcReply = "ଆପଣଙ୍କୁ ଧନ୍ୟବାଦ! " + itemNames[selectedItem] + " ଆପଣଙ୍କର।";
                    selectedItem = -1;
                }
                else npcReply = "Sorry, your cash balance is too low.";
            }
        }
    }

    private IEnumerator SendMessage()
    {
        npcReply = "...";
        ChatRequest request = new ChatRequest { npcId = "market_shopkeeper", message = userMessage, language = "or-IN" };
        string json = JsonUtility.ToJson(request);
        using (UnityWebRequest webRequest = new UnityWebRequest(apiUrl, "POST"))
        {
            byte[] body = System.Text.Encoding.UTF8.GetBytes(json);
            webRequest.uploadHandler = new UploadHandlerRaw(body);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                ChatResponse response = JsonUtility.FromJson<ChatResponse>(webRequest.downloadHandler.text);
                npcReply = response.reply;
            }
            else
            {
                npcReply = "ସର୍ଭର ସହ ସଂଯୋଗ ହେଉନାହିଁ। ବାହାରେ 'java -jar' ସହ AI ସର୍ଭର ଚଲାନ୍ତୁ।";
            }
        }
    }

    [Serializable]
    private class ChatRequest
    {
        public string npcId;
        public string message;
        public string language;
    }

    [Serializable]
    private class ChatResponse
    {
        public string reply;
    }
}
