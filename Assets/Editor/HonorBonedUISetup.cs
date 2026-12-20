using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// One-click UI + music setup, copied from the Willis merge scene || 윌리스 머지 씬의 UI + 음악 구성을 그대로 만드는 원클릭 세팅
// Menu: Honor Boned > Setup UI And Music In Scene || 메뉴: Honor Boned > Setup UI And Music In Scene
// Safe to run again: existing objects are reused and their settings re-applied || 여러 번 실행해도 됨: 있는 오브젝트는 재사용하고 설정만 다시 적용
// Undo (Cmd+Z) reverts it || Cmd+Z 로 되돌릴 수 있음
//
// Canvas
//   StartScreen (CanvasGroup)  StartScreen / Button-Play / Button-HowToPlay / Button-Quit / HonorBoned
//   Panel-WinnerPlayer1 (CanvasGroup, Knight)    Menu Bar / Button-PlayAgain / Button-Quit / WinnerKnight
//   Panel-WinnerPlayer2 (CanvasGroup, Skeleton)  Menu Bar / Button-PlayAgain / Button-Quit / WinnerSkeleton
//   Panel-HowToPlay (CanvasGroup)  HowToPlayText / Button-Back   (menu: Honor Boned > Setup How To Play Panel)
// Root: MusicSource1, MusicSource2, Music, Game, UI
public static class HonorBonedUISetup
{
    private const string ButtonsPath = "Assets/Art/Wallpaper & Buttons/";
    private const string UIArtPath = "Assets/Art/UI/";
    private const string MusicPath = "Assets/Music/";

    [MenuItem("Honor Boned/Setup UI And Music In Scene")]
    public static void SetupUIAndMusic()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        RoundManager roundManager = Object.FindAnyObjectByType<RoundManager>();

        if (canvasObject == null || roundManager == null)
        {
            EditorUtility.DisplayDialog("Honor Boned", "Canvas / RoundManager not found in the open scene.", "OK");
            return;
        }

        // ---------- Music objects ----------
        AudioSource source1 = GetOrCreateRoot("MusicSource1").GetComponentOrAdd<AudioSource>();
        AudioSource source2 = GetOrCreateRoot("MusicSource2").GetComponentOrAdd<AudioSource>();

        Music music = GetOrCreateRoot("Music").GetComponentOrAdd<Music>();
        SetRef(music, "GameMusic", LoadClip("Winds of Valor.mp3"));
        SetRef(music, "MenuMusic", LoadClip("Moonspire.mp3"));
        SetRef(music, "CurrentSource", source1);
        SetRef(music, "IncomingSource", source2);

        // ---------- Start screen ----------
        GameObject startScreen = GetOrCreateChild(canvasObject.transform, "StartScreen");
        Stretch(startScreen);
        startScreen.GetComponentOrAdd<Image>();
        CanvasGroup startGroup = startScreen.GetComponentOrAdd<CanvasGroup>();

        MakeImage(startScreen.transform, "StartScreen", ButtonsPath + "StartScreen.PNG",
                  new Vector2(2.1122f, -42.4914f), new Vector2(1924.2f, 1442.261f));
        Button playButton = MakeButton(startScreen.transform, "Button-Play", ButtonsPath + "Ruby Button - Play.PNG",
                                       new Vector2(-360f, 28f), new Vector2(251.0848f, 196.6274f));
        Button howToPlayButton = MakeButton(startScreen.transform, "Button-HowToPlay", ButtonsPath + "Sapphire Button - How To Play.PNG",
                   new Vector2(-176f, -183f), new Vector2(432.8611f, 195.43f));
        Button startQuitButton = MakeButton(startScreen.transform, "Button-Quit", ButtonsPath + "Amethyst Button - Quit.PNG",
                                            new Vector2(0f, -401f), new Vector2(324.8528f, 193.0652f));
        MakeImage(startScreen.transform, "HonorBoned", ButtonsPath + "HonorBoned - Title.PNG",
                  new Vector2(-339f, 321f), new Vector2(940.2679f, 474.273f));

        // ---------- Winner panels (P1 = Knight, P2 = Skeleton) ----------
        Button[] playAgain = new Button[2];
        Button[] panelQuit = new Button[2];
        CanvasGroup[] panelGroups = new CanvasGroup[2];
        GameObject knightArt = null;

        for (int i = 0; i < 2; i++)
        {
            GameObject panel = GetOrCreateChild(canvasObject.transform, "Panel-WinnerPlayer" + (i + 1));
            Stretch(panel);
            Image background = panel.GetComponentOrAdd<Image>();
            background.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            background.type = Image.Type.Sliced;
            background.fillCenter = true;
            background.color = Color.white;
            panelGroups[i] = panel.GetComponentOrAdd<CanvasGroup>();

            MakeImage(panel.transform, "Menu Bar", UIArtPath + "Game Timer.PNG",
                      new Vector2(26f, -243f), new Vector2(1291.478f, 744.0793f));
            playAgain[i] = MakeButton(panel.transform, "Button-PlayAgain", ButtonsPath + "Play Again Button.PNG",
                                      new Vector2(-144f, -224f), new Vector2(436.9139f, 197.2562f));
            panelQuit[i] = MakeButton(panel.transform, "Button-Quit", ButtonsPath + "Amethyst Button - Quit.PNG",
                                      new Vector2(258f, -225.5212f), new Vector2(327.1241f, 194.4175f));

            string artName = i == 0 ? "WinnerKnight" : "WinnerSkeleton";
            string artFile = i == 0 ? "Winner - Knight.png" : "Winner - Skeleton.png";
            GameObject art = MakeImage(panel.transform, artName, UIArtPath + artFile,
                                       new Vector2(37f, 276f), new Vector2(886.3624f, 444.28f));
            if (i == 0)
            {
                knightArt = art;
            }
        }

        // ---------- Logic objects ----------
        UI ui = GetOrCreateRoot("UI").GetComponentOrAdd<UI>();
        SetRef(ui, "StartScreenCanvasGroup", startGroup);
        SetRef(ui, "Player1WinnerCanvasGroup", panelGroups[0]);
        SetRef(ui, "Player2WinnerCanvasGroup", panelGroups[1]);
        SetRef(ui, "Player1WinnerArt", knightArt);

        Game game = GetOrCreateRoot("Game").GetComponentOrAdd<Game>();
        SetRef(game, "canvasGroup", startGroup);
        SetRef(game, "UI", ui);
        SetRef(game, "Music", music);
        SetRef(game, "roundManager", roundManager);

        SetRef(roundManager, "game", game);

        // ---------- Button events ----------
        Wire(playButton, game, "OnStartButtonClicked");
        Wire(howToPlayButton, game, "OnHowToPlayButtonClicked");
        Wire(startQuitButton, game, "OnQuitButtonClicked");
        for (int i = 0; i < 2; i++)
        {
            Wire(playAgain[i], game, "OnPlayAgainButtonClicked");
            Wire(panelQuit[i], game, "OnQuitButtonClicked");
        }

        // Winner panels start hidden, start screen visible || 승리 패널은 숨김, 시작 화면은 보임
        foreach (CanvasGroup group in panelGroups)
        {
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }
        startGroup.alpha = 1f;
        startGroup.interactable = true;
        startGroup.blocksRaycasts = true;

        BuildHowToPlay(canvasObject, ui, game);

        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        EditorSceneManager.SaveScene(canvasObject.scene);

        Debug.Log("Honor Boned: UI + music setup done and scene saved.");
    }

    // ---------- How To Play ----------

    // Panel text (rich text) || 패널 글 (리치 텍스트)
    private const string HowToPlayText =
        "<size=150%><b>HOW TO PLAY</b></size>\n" +
        "<i>Hearken, warrior. Herein lie the ways of the duel.</i>\n\n" +
        "<color=#E8C77A><b>THY COMMANDS</b></color>\n" +
        "<b>Left Stick</b> \u2014 Advance upon thy foe, or give ground.\n" +
        "<b>Right Stick</b> \u2014 Hold thy blade high, at the middle, or low.\n" +
        "<b>L2</b> \u2014 Hold fast to raise thy guard. Press it but a breath ere the blow lands, and thou shalt parry and answer with a counterstroke.\n" +
        "<b>R2</b> \u2014 Strike from the guard thou holdest.\n\n" +
        "<color=#E8C77A><b>THE CODE OF THE DUEL</b></color>\n" +
        "Strike where thy foe's guard is not, and thy blow shall land true.\n" +
        "Strike into his guard, and but a sliver of thy blow shall bite.\n" +
        "Guard where the blow doth fall, and thou shalt suffer naught but a scratch.\n" +
        "Parry too soon, and 'tis but a block. Too late, and thou art struck.\n" +
        "Whilst thou holdest thy guard, thy blade may not change its stance.\n\n" +
        "<color=#E8C77A><b>VICTORY</b></color>\n" +
        "Fell thy foe, or stand the hale when the hourglass runs dry (two minutes).\n" +
        "Two rounds won claim the match.";

    [MenuItem("Honor Boned/Setup How To Play Panel")]
    public static void SetupHowToPlay()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        UI ui = Object.FindAnyObjectByType<UI>();
        Game game = Object.FindAnyObjectByType<Game>();

        if (canvasObject == null || ui == null || game == null)
        {
            EditorUtility.DisplayDialog("Honor Boned", "Canvas / UI / Game not found. Run 'Setup UI And Music In Scene' first.", "OK");
            return;
        }

        BuildHowToPlay(canvasObject, ui, game);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        EditorSceneManager.SaveScene(canvasObject.scene);
        Debug.Log("Honor Boned: How To Play panel done and scene saved.");
    }

    private static void BuildHowToPlay(GameObject canvasObject, UI ui, Game game)
    {
        // Full-screen dark panel drawn above the start screen || 시작 화면 위에 그려지는 전체 화면 어두운 패널
        GameObject panel = GetOrCreateChild(canvasObject.transform, "Panel-HowToPlay");
        Stretch(panel);
        Image background = panel.GetComponentOrAdd<Image>();
        background.sprite = null;
        background.color = new Color(0.05f, 0.04f, 0.04f, 1f);
        CanvasGroup group = panel.GetComponentOrAdd<CanvasGroup>();

        Transform startScreen = canvasObject.transform.Find("StartScreen");
        int top = startScreen != null ? startScreen.GetSiblingIndex() + 1 : canvasObject.transform.childCount - 1;
        panel.transform.SetSiblingIndex(Mathf.Min(top, canvasObject.transform.childCount - 1));

        // Text || 글
        GameObject textObject = GetOrCreateChild(panel.transform, "HowToPlayText");
        RectTransform textRect = (RectTransform)textObject.transform;
        textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = new Vector2(0f, 70f);
        textRect.sizeDelta = new Vector2(1400f, 820f);
        TextMeshProUGUI text = textObject.GetComponentOrAdd<TextMeshProUGUI>();
        text.text = HowToPlayText;
        text.fontSize = 34f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 18f;
        text.fontSizeMax = 34f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.95f, 0.92f, 0.85f, 1f);
        text.lineSpacing = 8f;
        text.raycastTarget = false;

        // Back button (Ruby "Menu") || 뒤로 버튼 (루비 "Menu")
        Button back = MakeButton(panel.transform, "Button-Back", ButtonsPath + "Ruby Button - Menu.PNG",
                                 new Vector2(0f, -430f), new Vector2(300f, 150f));
        Image backImage = back.GetComponent<Image>();
        backImage.preserveAspect = true;
        Wire(back, game, "OnHowToPlayBackClicked");

        // Start screen How To Play button || 시작 화면 How To Play 버튼
        if (startScreen != null)
        {
            Transform howButton = startScreen.Find("Button-HowToPlay");
            Button how = howButton != null ? howButton.GetComponent<Button>() : null;
            if (how != null)
            {
                for (int i = how.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                {
                    UnityEventTools.RemovePersistentListener(how.onClick, i);
                }
                Wire(how, game, "OnHowToPlayButtonClicked");
            }
        }

        SetRef(ui, "HowToPlayCanvasGroup", group);

        // Hidden at start || 처음엔 숨김
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    // ---------- helpers ----------

    private static T GetComponentOrAdd<T>(this GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(go);
    }

    private static GameObject GetOrCreateRoot(string name)
    {
        GameObject go = GameObject.Find(name);
        if (go == null)
        {
            go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Setup UI And Music");
        }
        return go;
    }

    private static GameObject GetOrCreateChild(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            return existing.gameObject;
        }

        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Setup UI And Music");
        go.transform.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI");
        return go;
    }

    private static void Stretch(GameObject go)
    {
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static GameObject MakeImage(Transform parent, string name, string spritePath, Vector2 position, Vector2 size)
    {
        GameObject go = GetOrCreateChild(parent, name);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;

        Image image = go.GetComponentOrAdd<Image>();
        image.sprite = LoadSprite(spritePath);
        image.type = Image.Type.Simple;
        return go;
    }

    private static Button MakeButton(Transform parent, string name, string spritePath, Vector2 position, Vector2 size)
    {
        GameObject go = MakeImage(parent, name, spritePath, position, size);
        Button button = go.GetComponentOrAdd<Button>();
        button.targetGraphic = go.GetComponent<Image>();

        // Rebuild the click list so re-running never doubles it || 다시 실행해도 중복되지 않게 클릭 목록을 비우고 다시 연결
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        }
        return button;
    }

    private static void Wire(Button button, Game game, string methodName)
    {
        UnityEngine.Events.UnityAction action = (UnityEngine.Events.UnityAction)System.Delegate.CreateDelegate(
            typeof(UnityEngine.Events.UnityAction), game, methodName);
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    private static Sprite LoadSprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (sprite == null)
        {
            Debug.LogWarning("Sprite not found: " + path);
        }
        return sprite;
    }

    private static AudioClip LoadClip(string fileName)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath + fileName);
        if (clip == null)
        {
            Debug.LogWarning("Audio clip not found: " + MusicPath + fileName);
        }
        return clip;
    }

    private static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);

        if (property == null)
        {
            Debug.LogWarning("Field not found: " + target.GetType().Name + "." + field);
            return;
        }

        property.objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }
}
