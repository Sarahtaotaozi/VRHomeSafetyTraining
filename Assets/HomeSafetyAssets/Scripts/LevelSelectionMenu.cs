using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Builds a head-relative world-space menu so the same buttons work in VR and the simulator.
public class LevelSelectionMenu : MonoBehaviour
{
    private const string LivingRoomScene = "HomeSafety";
    private const string KitchenScene = "KitchenSafety";
    private bool choosingRoom;
    private bool loading;

    private void Start()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("Level selection requires the XR rig's Main Camera.", this);
            return;
        }

        if (EventSystem.current == null)
        {
            GameObject events = new GameObject("Menu EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<XRUIInputModule>();
        }

        GameObject canvasObject = new GameObject("Level Selection", typeof(RectTransform), typeof(Canvas),
            typeof(TrackedDeviceGraphicRaycaster), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(camera.transform, false);
        canvasObject.transform.localPosition = new Vector3(0f, 0f, 1.5f);
        canvasObject.transform.localRotation = Quaternion.identity;
        canvasObject.transform.localScale = Vector3.one * 0.0015f;
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(760f, 500f);

        Image background = CreateImage("Background", rect, Vector2.zero, new Vector2(760f, 500f), new Color(0.055f, 0.09f, 0.15f, 0.98f));
        background.raycastTarget = false;
        CreateLabel("Title", rect, "HOME SAFETY TRAINING", new Vector2(0f, 175f), new Vector2(690f, 65f), 38f, FontStyles.Bold);
        TextMeshProUGUI subtitle = CreateLabel("Subtitle", rect, "Practice spotting hazards around the home",
            new Vector2(0f, 115f), new Vector2(690f, 44f), 25f, FontStyles.Normal);
        Button startButton = CreateButton(rect, "Start", new Vector2(0f, -165f), new Vector2(360f, 64f));
        CreateLabel("Start Label", (RectTransform)startButton.transform, "Start", Vector2.zero,
            new Vector2(340f, 54f), 29f, FontStyles.Bold);
        startButton.onClick.AddListener(() => ShowRoomChoices(rect, subtitle, startButton));
    }

    private void ShowRoomChoices(RectTransform parent, TextMeshProUGUI subtitle, Button startButton)
    {
        if (choosingRoom) return;

        choosingRoom = true;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        startButton.gameObject.SetActive(false);
        subtitle.text = "Choose a room to begin";

        // Keep both targets outside the Start button's hit area.
        CreateRoomButton(parent, "Living Room", "Find and resolve 5 hazards", new Vector2(0f, 42f),
            () => LoadLevel(LivingRoomScene));
        CreateRoomButton(parent, "Kitchen", "Find and resolve 6 hazards", new Vector2(0f, -72f),
            () => LoadLevel(KitchenScene));
    }

    private void LoadLevel(string sceneName)
    {
        if (!choosingRoom || loading) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"The level '{sceneName}' is not in the build scene list.", this);
            return;
        }
        loading = true;
        SceneManager.LoadScene(sceneName);
    }

    private static void CreateRoomButton(RectTransform parent, string title, string subtitle, Vector2 position, UnityAction select)
    {
        Button button = CreateButton(parent, title, position, new Vector2(610f, 96f));
        button.onClick.AddListener(select);
        RectTransform rect = (RectTransform)button.transform;
        CreateLabel(title, rect, title, new Vector2(0f, 16f), new Vector2(580f, 40f), 29f, FontStyles.Bold);
        CreateLabel(title + " Description", rect, subtitle, new Vector2(0f, -19f), new Vector2(580f, 32f), 20f, FontStyles.Normal);
    }

    private static Button CreateButton(RectTransform parent, string title, Vector2 position, Vector2 size)
    {
        Image image = CreateImage(title + " Button", parent, position, size, new Color(0.12f, 0.28f, 0.39f, 1f));
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.65f, 0.9f, 1f);
        colors.pressedColor = new Color(0.45f, 0.78f, 0.88f);
        button.colors = colors;
        return button;
    }

    private static Image CreateImage(string name, RectTransform parent, Vector2 position, Vector2 size, Color color)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        child.transform.SetParent(parent, false);
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = child.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TextMeshProUGUI CreateLabel(string name, RectTransform parent, string value, Vector2 position, Vector2 size, float fontSize, FontStyles style)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        child.transform.SetParent(parent, false);
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        TextMeshProUGUI text = child.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }
}
