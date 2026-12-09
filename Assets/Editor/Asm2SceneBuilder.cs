using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class Asm2SceneBuilder
{
    private const string FontPath = "Assets/Fonts/ArialVietnamese SDF.asset";
    private const string InputActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";

    [MenuItem("Tools/ASM2/Build SampleScene")]
    public static void Build()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
        {
            Debug.LogError("ASM2 builder: không tìm thấy font " + FontPath);
            return;
        }

        Canvas canvas = EnsureCanvas();
        EnsureEventSystem();

        DestroyChild(canvas.transform, "PanelLogin");
        DestroyChild(canvas.transform, "PanelGame");
        GameObject oldApi = GameObject.Find("Api");
        if (oldApi != null) Object.DestroyImmediate(oldApi);
        GameUI oldGui = canvas.GetComponent<GameUI>();
        if (oldGui != null) Object.DestroyImmediate(oldGui);

        GameObject panelLogin = CreatePanel(canvas.transform, "PanelLogin", new Color(0.09f, 0.11f, 0.16f, 1f));
        GameObject panelGame = CreatePanel(canvas.transform, "PanelGame", new Color(0.07f, 0.10f, 0.13f, 1f));

        // PanelLogin
        GameObject titleLogin = CreateViaMenu("GameObject/UI (Canvas)/Text - TextMeshPro", panelLogin.transform, "TitleLogin", new Vector2(0, 190), new Vector2(700, 90));
        SetTmpText(titleLogin, "Đăng nhập", 48);

        GameObject inputUsername = CreateViaMenu("GameObject/UI (Canvas)/Input Field - TextMeshPro", panelLogin.transform, "InputUsername", new Vector2(0, 80), new Vector2(520, 62));
        SetInputPlaceholder(inputUsername, "Tên đăng nhập");

        GameObject inputPassword = CreateViaMenu("GameObject/UI (Canvas)/Input Field - TextMeshPro", panelLogin.transform, "InputPassword", new Vector2(0, -5), new Vector2(520, 62));
        SetInputPlaceholder(inputPassword, "Mật khẩu");
        TMP_InputField passwordField = inputPassword.GetComponent<TMP_InputField>();
        passwordField.contentType = TMP_InputField.ContentType.Password;
        passwordField.inputType = TMP_InputField.InputType.Password;

        GameObject buttonLogin = CreateViaMenu("GameObject/UI (Canvas)/Button - TextMeshPro", panelLogin.transform, "ButtonLogin", new Vector2(0, -100), new Vector2(320, 64));
        SetButtonLabel(buttonLogin, "Đăng nhập");

        GameObject textLoginStatus = CreateViaMenu("GameObject/UI (Canvas)/Text - TextMeshPro", panelLogin.transform, "TextLoginStatus", new Vector2(0, -190), new Vector2(700, 90));
        SetTmpText(textLoginStatus, "", 24);
        EnableWrap(textLoginStatus);

        // PanelGame
        GameObject textWelcome = CreateViaMenu("GameObject/UI (Canvas)/Text - TextMeshPro", panelGame.transform, "TextWelcome", new Vector2(0, 440), new Vector2(1400, 70));
        SetTmpText(textWelcome, "Xin chào · Số dư: 0 Xu", 34);

        GameObject inputCharacterName = CreateViaMenu("GameObject/UI (Canvas)/Input Field - TextMeshPro", panelGame.transform, "InputCharacterName", new Vector2(-450, 300), new Vector2(520, 62));
        SetInputPlaceholder(inputCharacterName, "Tên nhân vật");
        inputCharacterName.GetComponent<TMP_InputField>().characterLimit = 50;

        GameObject dropdownClass = CreateViaMenu("GameObject/UI (Canvas)/Dropdown - TextMeshPro", panelGame.transform, "DropdownClass", new Vector2(-450, 215), new Vector2(520, 62));
        ResetDropdown(dropdownClass, "Warrior");

        GameObject buttonCreate = CreateViaMenu("GameObject/UI (Canvas)/Button - TextMeshPro", panelGame.transform, "ButtonCreate", new Vector2(-450, 120), new Vector2(320, 64));
        SetButtonLabel(buttonCreate, "Tạo nhân vật");

        GameObject dropdownCharacters = CreateViaMenu("GameObject/UI (Canvas)/Dropdown - TextMeshPro", panelGame.transform, "DropdownCharacters", new Vector2(450, 300), new Vector2(520, 62));
        ResetDropdown(dropdownCharacters, "Chưa có nhân vật");

        GameObject textStats = CreateViaMenu("GameObject/UI (Canvas)/Text - TextMeshPro", panelGame.transform, "TextStats", new Vector2(450, 110), new Vector2(520, 280));
        SetTmpText(textStats, "Chưa có nhân vật – hãy tạo ở khung bên trái", 28);
        TMP_Text statsText = textStats.GetComponent<TMP_Text>();
        statsText.horizontalAlignment = HorizontalAlignmentOptions.Left;
        statsText.verticalAlignment = VerticalAlignmentOptions.Top;
        EnableWrap(textStats);

        GameObject buttonLevelUp = CreateViaMenu("GameObject/UI (Canvas)/Button - TextMeshPro", panelGame.transform, "ButtonLevelUp", new Vector2(450, -80), new Vector2(320, 64));
        SetButtonLabel(buttonLevelUp, "Thăng cấp");

        GameObject textGameStatus = CreateViaMenu("GameObject/UI (Canvas)/Text - TextMeshPro", panelGame.transform, "TextGameStatus", new Vector2(0, -210), new Vector2(1400, 90));
        SetTmpText(textGameStatus, "", 24);
        EnableWrap(textGameStatus);

        GameObject buttonLogout = CreateViaMenu("GameObject/UI (Canvas)/Button - TextMeshPro", panelGame.transform, "ButtonLogout", new Vector2(0, -320), new Vector2(320, 64));
        SetButtonLabel(buttonLogout, "Đăng xuất");

        // Font tiếng Việt cho mọi TMP_Text (kể cả trong dropdown/template/input).
        foreach (TMP_Text t in Object.FindObjectsOfType<TMP_Text>(true))
        {
            t.font = font;
        }

        // Api object.
        GameObject apiObj = new GameObject("Api");
        ApiClient apiClient = apiObj.AddComponent<ApiClient>();
        SerializedObject apiSo = new SerializedObject(apiClient);
        apiSo.FindProperty("baseUrl").stringValue = "http://localhost:5254";
        apiSo.ApplyModifiedPropertiesWithoutUndo();

        // GameUI trên Canvas + wiring Inspector refs.
        GameUI gui = canvas.gameObject.AddComponent<GameUI>();
        SerializedObject so = new SerializedObject(gui);
        SetRef(so, "panelLogin", panelLogin);
        SetRef(so, "panelGame", panelGame);
        SetRef(so, "inputUsername", inputUsername.GetComponent<TMP_InputField>());
        SetRef(so, "inputPassword", inputPassword.GetComponent<TMP_InputField>());
        SetRef(so, "buttonLogin", buttonLogin.GetComponent<Button>());
        SetRef(so, "textLoginStatus", textLoginStatus.GetComponent<TMP_Text>());
        SetRef(so, "textWelcome", textWelcome.GetComponent<TMP_Text>());
        SetRef(so, "inputCharacterName", inputCharacterName.GetComponent<TMP_InputField>());
        SetRef(so, "dropdownClass", dropdownClass.GetComponent<TMP_Dropdown>());
        SetRef(so, "buttonCreate", buttonCreate.GetComponent<Button>());
        SetRef(so, "dropdownCharacters", dropdownCharacters.GetComponent<TMP_Dropdown>());
        SetRef(so, "textStats", textStats.GetComponent<TMP_Text>());
        SetRef(so, "buttonLevelUp", buttonLevelUp.GetComponent<Button>());
        SetRef(so, "textGameStatus", textGameStatus.GetComponent<TMP_Text>());
        SetRef(so, "buttonLogout", buttonLogout.GetComponent<Button>());
        SetRef(so, "apiClient", apiClient);
        so.ApplyModifiedPropertiesWithoutUndo();

        panelGame.SetActive(false);
        panelLogin.SetActive(true);

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        EditorSceneManager.SaveScene(canvas.gameObject.scene);
        Selection.activeGameObject = canvas.gameObject;
        Debug.Log("ASM2 builder: scene built and saved.");
    }

    private static Canvas EnsureCanvas()
    {
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = go.GetComponent<Canvas>();
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static void EnsureEventSystem()
    {
        EventSystem es = Object.FindObjectOfType<EventSystem>();
        if (es == null)
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem));
            es = go.GetComponent<EventSystem>();
        }

        StandaloneInputModule standalone = es.GetComponent<StandaloneInputModule>();
        if (standalone != null) Object.DestroyImmediate(standalone);

        InputSystemUIInputModule module = es.GetComponent<InputSystemUIInputModule>();
        if (module == null) module = es.gameObject.AddComponent<InputSystemUIInputModule>();

        InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        if (asset != null) module.actionsAsset = asset;
    }

    private static void DestroyChild(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child != null) Object.DestroyImmediate(child.gameObject);
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static GameObject CreateViaMenu(string menuPath, Transform parent, string name, Vector2 pos, Vector2 size)
    {
        Selection.activeGameObject = parent.gameObject;
        EditorApplication.ExecuteMenuItem(menuPath);
        GameObject created = Selection.activeGameObject;
        if (created == null || created.transform.parent == null)
        {
            // Fallback: lấy con cuối cùng của Canvas.
            Transform canvasT = parent;
            while (canvasT.parent != null) canvasT = canvasT.parent;
            created = canvasT.GetChild(canvasT.childCount - 1).gameObject;
        }

        created.name = name;
        created.transform.SetParent(parent, false);
        SetCenter(created, pos, size);
        return created;
    }

    private static void SetCenter(GameObject go, Vector2 pos, Vector2 size)
    {
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
    }

    private static void SetTmpText(GameObject go, string text, float fontSize)
    {
        TMP_Text t = go.GetComponent<TMP_Text>();
        if (t == null) return;
        t.text = text;
        t.fontSize = fontSize;
    }

    private static void EnableWrap(GameObject go)
    {
        TMP_Text t = go.GetComponent<TMP_Text>();
        if (t == null) return;
        t.enableWordWrapping = true;
        t.overflowMode = TextOverflowModes.Overflow;
    }

    private static void SetButtonLabel(GameObject buttonGo, string label)
    {
        TMP_Text t = buttonGo.GetComponentInChildren<TMP_Text>(true);
        if (t != null)
        {
            t.text = label;
            t.fontSize = 28;
        }
    }

    private static void SetInputPlaceholder(GameObject inputGo, string placeholder)
    {
        TMP_InputField field = inputGo.GetComponent<TMP_InputField>();
        if (field == null) return;
        field.text = string.Empty;
        TMP_Text placeholderText = field.placeholder as TMP_Text;
        if (placeholderText != null)
        {
            placeholderText.text = placeholder;
            placeholderText.fontSize = 24;
        }
        if (field.textComponent != null)
        {
            field.textComponent.fontSize = 24;
        }
    }

    private static void ResetDropdown(GameObject go, string option)
    {
        TMP_Dropdown dd = go.GetComponent<TMP_Dropdown>();
        if (dd == null) return;
        dd.ClearOptions();
        dd.AddOptions(new List<string> { option });
        dd.SetValueWithoutNotify(0);
        dd.RefreshShownValue();
    }

    private static void SetRef(SerializedObject so, string propertyName, Object value)
    {
        SerializedProperty p = so.FindProperty(propertyName);
        if (p != null) p.objectReferenceValue = value;
    }
}
