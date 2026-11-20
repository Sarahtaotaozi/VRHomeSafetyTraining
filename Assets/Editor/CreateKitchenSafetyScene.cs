using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class CreateKitchenSafetyScene
{
    private const string ScenePath = "Assets/Scenes/KitchenSafety.unity";
    private const string ApartmentPath = "Assets/HomeSafetyAssets/Prefabs/Apartment_04.prefab";
    private const string RigPath = "Assets/VRTemplateAssets/Prefabs/Setup/Complete XR Origin Set Up Hands Variant.prefab";
    private const string SimulatorPath = "Assets/Samples/XR Interaction Toolkit/3.5.1/XR Interaction Simulator/XR Interaction Simulator.prefab";

    [MenuItem("Home Safety/Add Kitchen XR Simulator")]
    public static void AddKitchenSimulator()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "KitchenSafety" || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Open KitchenSafety and exit Play mode before adding the simulator.");
            return;
        }

        if (GameObject.Find("XR Interaction Simulator") != null)
        {
            Debug.Log("XR Interaction Simulator is already in the scene.");
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPath);
        if (prefab == null)
        {
            Debug.LogError("XR Interaction Simulator prefab was not found.");
            return;
        }

        GameObject simulator = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        simulator.name = "XR Interaction Simulator";
        Undo.RegisterCreatedObjectUndo(simulator, "Add XR Interaction Simulator");
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Added XR Interaction Simulator. Save the scene before testing.");
    }

    [MenuItem("Home Safety/Create Kitchen Safety Scene")]
    public static void Create()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject apartment = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ApartmentPath), scene);
        GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RigPath), scene);
        rig.name = "XR Origin Hands (XR Rig)";
        rig.transform.SetPositionAndRotation(new Vector3(8.5f, 0f, -11.5f), Quaternion.Euler(0f, 180f, 0f));

        AddHazard(apartment, "Stove_01", "Knob.001", KitchenHazard.HazardType.Stove);
        AddHazard(apartment, "Stove_01", "Oven_Door", KitchenHazard.HazardType.Oven);
        AddHazard(apartment, "Fridge_01", "Door.Fridge.R", KitchenHazard.HazardType.Refrigerator);
        AddHazard(apartment, "Cabinet_Base_Sink_01", "Faucet_Handle", KitchenHazard.HazardType.Sink);

        GameObject managerObject = new GameObject("KitchenProgressManager");
        ProgressManager manager = managerObject.AddComponent<ProgressManager>();
        manager.totalHazards = 6;
        CreateProgressUi(manager);

        foreach (KitchenHazard hazard in Object.FindObjectsByType<KitchenHazard>(FindObjectsSortMode.None))
            hazard.progressManager = manager;

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Created KitchenSafety scene with four kitchen hazards.");
    }

    [MenuItem("Home Safety/Setup Existing Kitchen Scene")]
    public static void SetupExisting()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "KitchenSafety")
        {
            Debug.LogError("Open KitchenSafety.unity before running this command.");
            return;
        }

        GameObject apartment = GameObject.Find("Apartment_04");
        if (apartment == null)
        {
            Debug.LogError("Could not find Apartment_04 in the active scene.");
            return;
        }

        if (PrefabUtility.IsAnyPrefabInstanceRoot(apartment))
            PrefabUtility.UnpackPrefabInstance(apartment, PrefabUnpackMode.OutermostRoot, InteractionMode.UserAction);

        AddHazard(apartment, "Stove_01", "Knob.001", KitchenHazard.HazardType.Stove);
        AddHazard(apartment, "Stove_01", "Oven_Door", KitchenHazard.HazardType.Oven);
        AddHazard(apartment, "Fridge_01", "Door.Fridge.R", KitchenHazard.HazardType.Refrigerator);
        AddHazard(apartment, "Cabinet_Base_Sink_01", "Faucet_Handle", KitchenHazard.HazardType.Sink);
        AddImportedHazard("Assets/money pack/Prefabs/400dol.prefab", "FlammableMoneyHazard", new Vector3(9.7f, 1.45f, -12.4f));
        AddImportedHazard("Assets/Low Poly Stylized Knife Pack/Prefabs/1mat/Knife01_1mat.prefab", "KnifeHazard", new Vector3(9.2f, 1.3f, -13.1f));

        ProgressManager manager = Object.FindFirstObjectByType<ProgressManager>();
        if (manager == null)
            manager = new GameObject("KitchenProgressManager").AddComponent<ProgressManager>();
        manager.totalHazards = 6;
        if (manager.progressText == null || manager.progressBar == null)
            CreateProgressUi(manager);
        foreach (KitchenHazard hazard in Object.FindObjectsByType<KitchenHazard>(FindObjectsSortMode.None))
            hazard.progressManager = manager;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings(scene.path);
        AssetDatabase.SaveAssets();
        Debug.Log("Configured KitchenSafety with six hazards and a 0/6 progress bar.");
    }

    private static void AddImportedHazard(string assetPath, string objectName, Vector3 position)
    {
        if (GameObject.Find(objectName) != null)
            return;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            Debug.LogWarning($"Could not find imported asset at {assetPath}.");
            return;
        }
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = objectName;
        instance.transform.position = position;
        if (instance.GetComponent<Collider>() == null)
            instance.AddComponent<BoxCollider>();
        Rigidbody body = instance.GetComponent<Rigidbody>();
        if (body == null)
            body = instance.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        KitchenHazard hazard = instance.AddComponent<KitchenHazard>();
        SerializedObject serialized = new SerializedObject(hazard);
        serialized.FindProperty("hazardType").enumValueIndex = assetPath.Contains("money") ? 0 : 1;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddHazard(GameObject apartment, string parentName, string targetName, KitchenHazard.HazardType type)
    {
        Transform parent = FindDeep(apartment.transform, parentName);
        Transform target = parent == null ? null : FindDeep(parent, targetName);
        if (target == null)
        {
            Debug.LogWarning($"Could not find kitchen hazard target {parentName}/{targetName}.");
            return;
        }

        if (target.GetComponent<Collider>() == null)
            target.gameObject.AddComponent<BoxCollider>();
        XRGrabInteractable oldGrab = target.GetComponent<XRGrabInteractable>();
        if (oldGrab != null)
            Object.DestroyImmediate(oldGrab);
        Rigidbody body = target.GetComponent<Rigidbody>();
        if (body == null)
            body = target.gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        KitchenHazard hazard = target.GetComponent<KitchenHazard>();
        if (hazard == null)
            hazard = target.gameObject.AddComponent<KitchenHazard>();
        SerializedObject serialized = new SerializedObject(hazard);
        serialized.FindProperty("hazardType").enumValueIndex = (int)type;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name)
            return root;
        foreach (Transform child in root)
        {
            Transform result = FindDeep(child, name);
            if (result != null)
                return result;
        }
        return null;
    }

    private static void CreateProgressUi(ProgressManager manager)
    {
        GameObject canvasObject = new GameObject("KitchenProgressCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        GameObject sliderObject = new GameObject("ProgressBar", typeof(RectTransform), typeof(Slider));
        sliderObject.transform.SetParent(canvasObject.transform, false);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.5f, 1f);
        sliderRect.anchorMax = new Vector2(0.5f, 1f);
        sliderRect.anchoredPosition = new Vector2(0f, -45f);
        sliderRect.sizeDelta = new Vector2(420f, 28f);
        Slider slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 6f;

        GameObject textObject = new GameObject("ProgressText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(canvasObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 1f);
        textRect.anchorMax = new Vector2(0.5f, 1f);
        textRect.anchoredPosition = new Vector2(0f, -15f);
        textRect.sizeDelta = new Vector2(420f, 28f);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 24f;
        text.text = "Hazards Found: 0/6";
        manager.progressText = text;
        manager.progressBar = slider;
    }

    private static void AddToBuildSettings(string scenePath)
    {
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (scene.path == scenePath)
                return;
        EditorBuildSettingsScene[] oldScenes = EditorBuildSettings.scenes;
        EditorBuildSettingsScene[] newScenes = new EditorBuildSettingsScene[oldScenes.Length + 1];
        oldScenes.CopyTo(newScenes, 0);
        newScenes[newScenes.Length - 1] = new EditorBuildSettingsScene(scenePath, true);
        EditorBuildSettings.scenes = newScenes;
    }
}
