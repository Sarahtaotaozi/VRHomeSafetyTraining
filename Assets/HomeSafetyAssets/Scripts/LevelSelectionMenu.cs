using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Builds a head-relative world-space menu for Quest and the Unity XR simulator.
public class LevelSelectionMenu : MonoBehaviour
{
    private const string SelectionScene = "LevelSelection";
    private const string LivingRoomScene = "HomeSafety";
    private const string KitchenScene = "KitchenSafety";
    private static string completedRoom;
    private bool choosingRoom;
    private bool loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetMenuState()
    {
        completedRoom = null;
    }

    private void Start()
    {
        string finishedRoom = completedRoom;
        completedRoom = null;

        Camera camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("Level selection requires the XR rig's Main Camera.", this);
            return;
        }

        RectTransform panel = CreatePanel("Level Selection", camera);
        CreateTitle(panel, "HOME SAFETY TRAINING");
        TextMeshProUGUI subtitle = CreateSubtitle(panel, "Practice spotting hazards around the home");
        if (finishedRoom != null)
        {
            ShowRoomChoices(panel, subtitle, finishedRoom);
            return;
        }

        Button startButton = CreateEntryButton(panel, "Start");
        startButton.onClick.AddListener(() =>
        {
            startButton.gameObject.SetActive(false);
            ShowRoomChoices(panel, subtitle);
        });
    }

    internal static bool ShowLevelComplete(string finishedRoom, int hazardsResolved)
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("Level completion requires the XR rig's Main Camera.");
            return false;
        }

        RectTransform panel = CreatePanel("Level Complete", camera);
        CreateTitle(panel, "Level Complete");
        string roomTitle = finishedRoom == KitchenScene ? "Kitchen" : "Living Room";
        CreateSubtitle(panel, $"{roomTitle} · {hazardsResolved} hazards resolved");
        Button continueButton = CreateEntryButton(panel, "Continue");
        continueButton.onClick.AddListener(() =>
        {
            if (!continueButton.interactable)
                return;

            completedRoom = finishedRoom;
            if (TryLoadLevel(SelectionScene, continueButton))
                continueButton.interactable = false;
            else
                completedRoom = null;
        });
        DrawInFrontOfRoom(panel);
        return true;
    }

    private static void DrawInFrontOfRoom(RectTransform panel)
    {
        panel.gameObject.AddComponent<HazardAdviceOverlay>();
        panel.GetComponent<Canvas>().sortingOrder = 110;
    }

    private static RectTransform CreatePanel(string name, Camera camera)
    {
        EventSystem events = EventSystem.current;
        if (events == null)
        {
            GameObject eventObject = new GameObject("Menu EventSystem", typeof(EventSystem));
            events = eventObject.GetComponent<EventSystem>();
        }

        XRUIInputModule input = events.GetComponent<XRUIInputModule>();
        if (input == null && events.GetComponent<BaseInputModule>() == null)
            input = events.gameObject.AddComponent<XRUIInputModule>();
        if (input != null)
        {
            input.enableXRInput = true;
            input.enableMouseInput = Application.isEditor;
            input.enableTouchInput = false;
        }

        GameObject canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas),
            typeof(TrackedDeviceGraphicRaycaster));
        canvasObject.transform.SetParent(camera.transform, false);
        canvasObject.transform.localPosition = new Vector3(0f, 0f, 1.5f);
        canvasObject.transform.localRotation = Quaternion.identity;
        canvasObject.transform.localScale = Vector3.one * 0.0015f;
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
#if UNITY_EDITOR
        canvasObject.AddComponent<SimulatorMenuRaycaster>();
#endif
        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(760f, 500f);

        Image background = CreateImage("Background", rect, Vector2.zero, new Vector2(760f, 500f), new Color(0.055f, 0.09f, 0.15f, 0.98f));
        background.raycastTarget = false;
        return rect;
    }

    private static void CreateTitle(RectTransform parent, string title)
    {
        CreateLabel("Title", parent, title, new Vector2(0f, 175f), new Vector2(690f, 65f), 38f, FontStyles.Bold);
    }

    private static TextMeshProUGUI CreateSubtitle(RectTransform parent, string subtitle)
    {
        return CreateLabel("Subtitle", parent, subtitle, new Vector2(0f, 115f), new Vector2(690f, 44f), 25f, FontStyles.Normal);
    }

    private static Button CreateEntryButton(RectTransform parent, string title)
    {
        // The entry button is outside the room buttons' hit areas.
        Button button = CreateButton(parent, title, new Vector2(0f, -165f), new Vector2(360f, 64f));
        CreateLabel("Label", (RectTransform)button.transform, title, Vector2.zero,
            new Vector2(340f, 54f), 29f, FontStyles.Bold);
        return button;
    }

    private void ShowRoomChoices(RectTransform parent, TextMeshProUGUI subtitle, string finishedRoom = null)
    {
        if (choosingRoom) return;

        choosingRoom = true;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        subtitle.text = finishedRoom == null ? "Choose a room to begin" : "Choose your next room";

        AddRoomChoices(parent, sceneName =>
        {
            if (!loading)
                loading = TryLoadLevel(sceneName, this);
        }, finishedRoom);
    }

    private static void AddRoomChoices(RectTransform parent, UnityAction<string> select, string finishedRoom = null)
    {
        string livingRoomTitle = finishedRoom == LivingRoomScene ? "Replay Living Room" : "Living Room";
        string kitchenTitle = finishedRoom == KitchenScene ? "Replay Kitchen" : "Kitchen";
        CreateRoomButton(parent, livingRoomTitle, "Find and resolve 5 hazards", new Vector2(-183f, -20f),
            () => select(LivingRoomScene));
        CreateRoomButton(parent, kitchenTitle, "Find and resolve 6 hazards", new Vector2(183f, -20f),
            () => select(KitchenScene));
    }

    private static bool TryLoadLevel(string sceneName, Object context)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"The level '{sceneName}' is not in the build scene list.", context);
            return false;
        }
        return SceneManager.LoadSceneAsync(sceneName) != null;
    }

    private static void CreateRoomButton(RectTransform parent, string title, string subtitle, Vector2 position, UnityAction select)
    {
        Button button = CreateButton(parent, title, position, new Vector2(332f, 210f));
        button.onClick.AddListener(select);
        RectTransform rect = (RectTransform)button.transform;
        CreateLabel(title, rect, title, new Vector2(0f, 24f), new Vector2(300f, 48f), 29f, FontStyles.Bold);
        CreateLabel(title + " Description", rect, subtitle, new Vector2(0f, -26f), new Vector2(300f, 36f), 20f, FontStyles.Normal);
    }

    private static Button CreateButton(RectTransform parent, string title, Vector2 position, Vector2 size)
    {
        Image image = CreateImage(title + " Button", parent, position, size, Color.white);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.12f, 0.28f, 0.39f);
        colors.highlightedColor = new Color(0.20f, 0.46f, 0.62f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.14f, 0.35f, 0.52f);
        colors.fadeDuration = 0.08f;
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
