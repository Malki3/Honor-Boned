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
//   HUD  HPBar-P1 / HPBar-P2 (Frame, Trail, Fill) + Rounds-P1 / Rounds-P2 (2 shields with gems)   (menu: Honor Boned > Setup HP Bars And Round Shields)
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

    // ---------- HP bars + round shields ----------

    // Opening of the frame art (normalized, bottom-left origin), measured from HB_HealthBarFrame.png || 틀 그림의 안쪽 빈 칸 (0~1, 왼쪽 아래 기준). HB_HealthBarFrame.png 에서 잰 값
    private static readonly Vector2 BarOpeningMin = new Vector2(0.1128f, 0.3746f);
    private static readonly Vector2 BarOpeningMax = new Vector2(0.8840f, 0.6792f);
    private const float BarThickness = 0.8f;   // vertical scale of the HP bar || 체력바 세로 배율

    [MenuItem("Honor Boned/Setup HP Bars And Round Shields")]
    public static void SetupHUD()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        RoundManager roundManager = Object.FindAnyObjectByType<RoundManager>();
        if (canvasObject == null || roundManager == null || roundManager.player1 == null || roundManager.player2 == null)
        {
            EditorUtility.DisplayDialog("Honor Boned", "Canvas / RoundManager (with player1, player2) not found.", "OK");
            return;
        }

        Sprite frame = EnsureSprite(UIArtPath + "HB_HealthBarFrame.png");
        Sprite white = EnsureSprite(UIArtPath + "HB_White.png");
        Sprite shield = EnsureSprite(UIArtPath + "HB_RoundShield.png");
        Sprite shieldWin = EnsureSprite(UIArtPath + "HB_ShieldWin.png");
        Sprite shieldLoss = EnsureSprite(UIArtPath + "HB_ShieldLoss.png");

        // HUD sits under the start screen and panels || HUD 는 시작 화면, 패널들보다 아래에 그려짐
        GameObject hud = GetOrCreateChild(canvasObject.transform, "HUD");
        Stretch(hud);
        hud.transform.SetSiblingIndex(0);

        // Each bar goes on the side where that player starts || 각 체력바는 그 플레이어가 시작하는 쪽에 배치
        bool p1OnRight = roundManager.player1.transform.position.x > roundManager.player2.transform.position.x;

        for (int p = 1; p <= 2; p++)
        {
            bool right = p == 1 ? p1OnRight : !p1OnRight;
            float side = right ? -1f : 1f;            // The right-side bar is mirrored || 오른쪽 체력바는 좌우 반전
            Vector2 corner = right ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            PlayerHealth health = p == 1 ? roundManager.player1 : roundManager.player2;

            // Bar || 체력바
            GameObject bar = GetOrCreateChild(hud.transform, "HPBar-P" + p);
            RectTransform barRect = (RectTransform)bar.transform;
            barRect.anchorMin = barRect.anchorMax = corner;
            barRect.pivot = new Vector2(0.5f, 0.5f);
            barRect.sizeDelta = new Vector2(827f, 322f);
            barRect.anchoredPosition = new Vector2(400f * side, -128f);
            barRect.localScale = new Vector3(side, BarThickness, 1f);   // thinner bar || 체력바 두께 조절

            Image frameImage = Layer(bar.transform, "Frame", frame, Color.white, Vector2.zero, Vector2.one, 0f);
            Image trail = Layer(bar.transform, "Trail", white, new Color(1f, 0.92f, 0.72f, 1f), BarOpeningMin, BarOpeningMax, 3f);
            Image fill = Layer(bar.transform, "Fill", white, new Color(0.72f, 0.1f, 0.08f, 1f), BarOpeningMin, BarOpeningMax, 3f);
            foreach (Image filled in new[] { trail, fill })
            {
                filled.type = Image.Type.Filled;
                filled.fillMethod = Image.FillMethod.Horizontal;
                filled.fillOrigin = (int)Image.OriginHorizontal.Left;   // outer edge (right bar is mirrored) || 바깥쪽 끝 기준 (오른쪽 바는 반전됨)
                filled.fillAmount = 1f;
            }
            frameImage.raycastTarget = false;

            HealthBarUI barUI = bar.GetComponentOrAdd<HealthBarUI>();
            SetRef(barUI, "health", health);
            SetRef(barUI, "fill", fill);
            SetRef(barUI, "trail", trail);

            // Round shields under the inner end of the bar || 체력바 안쪽 끝 아래의 라운드 방패
            GameObject rounds = GetOrCreateChild(hud.transform, "Rounds-P" + p);
            RectTransform roundsRect = (RectTransform)rounds.transform;
            roundsRect.anchorMin = roundsRect.anchorMax = corner;
            roundsRect.pivot = new Vector2(0.5f, 0.5f);
            roundsRect.sizeDelta = new Vector2(240f, 101f);
            roundsRect.anchoredPosition = new Vector2(690f * side, -222f);
            roundsRect.localScale = new Vector3(side, 1f, 1f);

            GameObject[] wins = new GameObject[2];
            GameObject[] losses = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                // i = 0 is the inner shield || i = 0 이 안쪽 방패
                GameObject sh = GetOrCreateChild(rounds.transform, "Shield" + (i + 1));
                RectTransform shRect = (RectTransform)sh.transform;
                shRect.anchorMin = shRect.anchorMax = new Vector2(0.5f, 0.5f);
                shRect.pivot = new Vector2(0.5f, 0.5f);
                shRect.sizeDelta = new Vector2(140f, 101f);
                shRect.anchoredPosition = new Vector2(i == 0 ? 48f : -48f, 0f);
                Image shImage = sh.GetComponentOrAdd<Image>();
                shImage.sprite = shield;
                shImage.raycastTarget = false;

                Transform oldGem = sh.transform.Find("Gem");   // from the first version || 첫 버전의 노란 점
                if (oldGem != null) Undo.DestroyObjectImmediate(oldGem.gameObject);

                // Same size as the shield art, so the fill lines up with its inside || 방패 그림과 같은 크기라 안쪽에 딱 맞음
                Image win = Layer(sh.transform, "Win", shieldWin, Color.white, Vector2.zero, Vector2.one, 0f);
                Image loss = Layer(sh.transform, "Loss", shieldLoss, Color.white, Vector2.zero, Vector2.one, 0f);
                win.gameObject.SetActive(false);
                loss.gameObject.SetActive(false);
                wins[i] = win.gameObject;
                losses[i] = loss.gameObject;
            }

            RoundCounterUI counter = rounds.GetComponentOrAdd<RoundCounterUI>();
            SetRef(counter, "roundManager", roundManager);
            SerializedObject so = new SerializedObject(counter);
            so.FindProperty("player").intValue = p;
            SetArray(so.FindProperty("winMarks"), wins);
            SetArray(so.FindProperty("lossMarks"), losses);
            so.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        EditorSceneManager.SaveScene(canvasObject.scene);
        Debug.Log("Honor Boned: HP bars + round shields done and scene saved.");
    }

    // Child image stretched to a normalized rect of the parent || 부모의 (0~1) 영역에 맞춰 늘린 자식 이미지
    private static Image Layer(Transform parent, string name, Sprite sprite, Color color, Vector2 min, Vector2 max, float inset)
    {
        GameObject go = GetOrCreateChild(parent, name);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        rt.localScale = Vector3.one;
        Image image = go.GetComponentOrAdd<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void SetArray(SerializedProperty arr, GameObject[] items)
    {
        arr.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            arr.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }

    // Makes sure a PNG imports as a single sprite || PNG 가 스프라이트 1장으로 들어오게 설정
    private static Sprite EnsureSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        return LoadSprite(path);
    }

    // ---------- Debug (Play Mode only): test the HP bars without a gamepad || 디버그 (플레이 중에만): 게임패드 없이 체력바 테스트 ----------

    [MenuItem("Honor Boned/Debug/Hit P1 (20)")] static void HitP1() { DebugHit(1, 20); }
    [MenuItem("Honor Boned/Debug/Hit P2 (20)")] static void HitP2() { DebugHit(2, 20); }
    [MenuItem("Honor Boned/Debug/Chip P1 (3)")] static void ChipP1() { DebugHit(1, 3); }
    [MenuItem("Honor Boned/Debug/Chip P2 (3)")] static void ChipP2() { DebugHit(2, 3); }

    [MenuItem("Honor Boned/Debug/Hit P1 (20)", true)]
    [MenuItem("Honor Boned/Debug/Hit P2 (20)", true)]
    [MenuItem("Honor Boned/Debug/Chip P1 (3)", true)]
    [MenuItem("Honor Boned/Debug/Chip P2 (3)", true)]
    static bool DebugValid() { return EditorApplication.isPlaying; }

    static void DebugHit(int player, int damage)
    {
        RoundManager rm = Object.FindAnyObjectByType<RoundManager>();
        PlayerHealth h = rm == null ? null : (player == 1 ? rm.player1 : rm.player2);
        if (h != null) h.TakeDamage(damage);
    }

    // ---------- Character size ----------

    private const float CharacterScale = 1.8f;   // on-screen size of both fighters || 두 캐릭터의 화면 크기 배율
    private const float StartX = 4.5f;           // start distance from the center || 시작 위치 (중앙에서 거리)

    // Scales both player roots (body, hitboxes and sprite together), spreads the start positions,
    // and scales walk speeds by the same ratio so the feet don't slide. Safe to run again.
    // || 두 플레이어 루트를 키움 (몸통, 공격 판정, 그림 같이), 시작 위치를 벌리고,
    // || 걸을 때 발이 미끄러지지 않게 이동 속도도 같은 비율로 맞춤. 여러 번 실행해도 됨.
    [MenuItem("Honor Boned/Setup Character Size")]
    public static void SetupCharacterSize()
    {
        RoundManager rm = Object.FindAnyObjectByType<RoundManager>();
        if (rm == null || rm.player1 == null || rm.player2 == null)
        {
            EditorUtility.DisplayDialog("Honor Boned", "RoundManager with player1 / player2 not found.", "OK");
            return;
        }

        Transform p1 = rm.player1.transform;
        Transform p2 = rm.player2.transform;
        float ratio = CharacterScale / Mathf.Abs(p1.localScale.y);

        // P1 (Knight) on the left, P2 (Skeleton) on the right || P1 (기사) 왼쪽, P2 (해골) 오른쪽
        foreach (Transform t in new[] { p1, p2 })
        {
            Undo.RecordObject(t, "Setup Character Size");
            t.localScale = new Vector3(CharacterScale, CharacterScale, 1f);
            float x = t == p1 ? -StartX : StartX;
            t.position = new Vector3(x, t.position.y, t.position.z);
        }

        if (Mathf.Abs(ratio - 1f) > 0.001f)
        {
            CombatSettings settings = AssetDatabase.LoadAssetAtPath<CombatSettings>("Assets/Settings/CombatSettings.asset");
            if (settings != null)
            {
                Undo.RecordObject(settings, "Setup Character Size");
                settings.forwardSpeed *= ratio;
                settings.backSpeed *= ratio;
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
        }

        EditorSceneManager.MarkSceneDirty(p1.gameObject.scene);
        EditorSceneManager.SaveScene(p1.gameObject.scene);
        Debug.Log("Honor Boned: character size x" + CharacterScale + " (speed ratio " + ratio.ToString("0.00") + "), scene saved.");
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
