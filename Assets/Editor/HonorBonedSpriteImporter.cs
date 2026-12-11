using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Imports the Blender sprite sheets (HB_sprites) into the project || 블렌더 스프라이트 시트(HB_sprites)를 프로젝트로 가져옴
// Menu: Honor Boned > Import Sprite Sheets... || 메뉴: Honor Boned > Import Sprite Sheets...
//   1. Copies sheet PNGs into Assets/Art/Characters/{Knight|Skeleton}/Sheets || 시트 PNG 를 Assets/Art/Characters/{Knight|Skeleton}/Sheets 로 복사
//   2. Slices them from each sheet's JSON (cell size, PPU, foot pivot) || 시트별 JSON(칸 크기, PPU, 발 기준점)으로 슬라이스
//   3. Builds 30 fps clips named after Animator states (Mid_Attack ...) || Animator 상태 이름(Mid_Attack 등)으로 30fps 클립 생성
//   4. Builds one Animator Controller per character (no transitions) || 캐릭터별 Animator Controller 생성 (트랜지션 없음)
//   5. Runs Setup Players In Scene so P1 = Knight, P2 = Skeleton || Setup Players In Scene 실행 → P1 = 기사, P2 = 해골
// Safe to run again after re-exporting from Blender; existing clips/controllers are updated in place || 블렌더에서 다시 뽑은 뒤 재실행해도 됨, 기존 클립/컨트롤러를 그 자리에서 갱신
public static class HonorBonedSpriteImporter
{
    public const string ArtRoot = "Assets/Art/Characters";
    private const string PrefKey = "HonorBoned.SpriteSourceFolder";
    private const float Fps = 30f;

    // Character folder name → file prefix || 캐릭터 폴더 이름 → 파일 접두어
    private static readonly string[][] Characters =
    {
        new[] { "Knight", "KN" },
        new[] { "Skeleton", "SK" },
    };

    // Matches the JSON written by the Blender exporter || 블렌더 익스포터가 쓴 JSON 형식
    [Serializable]
    private class SheetInfo
    {
        public string name;
        public int frames;
        public int cols;
        public int rows;
        public int[] cell;
        public int ppu;
        public int[] pivot_px;   // from the cell's bottom-left || 칸의 왼쪽 아래 기준
        public bool loop;
        public string facing;
        public int[] frame_times;   // Optional: Blender source frame of each sprite (uneven sampling) || 선택: 스프라이트마다의 블렌더 원본 프레임 (간격이 일정하지 않을 때)
    }

    private class Sheet
    {
        public string character;
        public string assetPath;
        public SheetInfo info;
    }

    public static string ControllerPath(string character)
    {
        return ArtRoot + "/" + character + "/" + character + ".controller";
    }

    [MenuItem("Honor Boned/Import Sprite Sheets...")]
    public static void ImportMenu()
    {
        string home = Environment.GetEnvironmentVariable("HOME") ?? "";
        string defaultPath = EditorPrefs.GetString(PrefKey, Path.Combine(home, "HCT/HB_sprites"));
        string source = EditorUtility.OpenFolderPanel("Select the HB_sprites folder", defaultPath, "");

        if (string.IsNullOrEmpty(source))
        {
            return;
        }

        EditorPrefs.SetString(PrefKey, source);
        Import(source);
    }

    // Re-run the import from the last picked folder without the folder dialog || 폴더 창 없이 마지막으로 고른 폴더에서 다시 가져오기
    [MenuItem("Honor Boned/Reimport Sprite Sheets (Last Folder)")]
    public static void ReimportLastFolder()
    {
        string home = Environment.GetEnvironmentVariable("HOME") ?? "";
        string source = EditorPrefs.GetString(PrefKey, Path.Combine(home, "HCT/HB_sprites"));

        if (!Directory.Exists(source))
        {
            ImportMenu();
            return;
        }

        Import(source);
    }

    public static void Import(string source)
    {
        List<Sheet> sheets = CopySheets(source);

        if (sheets.Count == 0)
        {
            EditorUtility.DisplayDialog("Honor Boned",
                "No sheets found. Pick the HB_sprites folder that contains Knight/ and Skeleton/.", "OK");
            return;
        }

        try
        {
            for (int i = 0; i < sheets.Count; i++)
            {
                EditorUtility.DisplayProgressBar("Honor Boned", "Slicing " + Path.GetFileName(sheets[i].assetPath),
                    (float)i / sheets.Count);
                ConfigureSheet(sheets[i]);
            }

            foreach (string[] character in Characters)
            {
                EditorUtility.DisplayProgressBar("Honor Boned", "Building clips for " + character[0], 1f);
                BuildCharacter(character[0], sheets.Where(s => s.character == character[0]).ToList());
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Honor Boned: imported " + sheets.Count + " sheets.");

        // Hook the new controllers up to Player1 / Player2 || 새 컨트롤러를 Player1 / Player2 에 연결
        HonorBonedSetup.SetupPlayers();
    }

    // Copy every sheet PNG that has a JSON next to it (skips frames/, _Deprecated, _qa) || JSON 이 옆에 있는 시트 PNG 만 복사 (frames/, _Deprecated, _qa 제외)
    private static List<Sheet> CopySheets(string source)
    {
        var sheets = new List<Sheet>();

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string[] character in Characters)
            {
                string characterDir = Path.Combine(source, character[0]);

                if (!Directory.Exists(characterDir))
                {
                    Debug.LogWarning("Honor Boned: folder not found: " + characterDir);
                    continue;
                }

                foreach (string subDir in Directory.GetDirectories(characterDir))
                {
                    string subName = Path.GetFileName(subDir);

                    if (subName.StartsWith("_") || subName == "frames")
                    {
                        continue;
                    }

                    foreach (string jsonPath in Directory.GetFiles(subDir, "*.json"))
                    {
                        string pngPath = Path.ChangeExtension(jsonPath, ".png");

                        if (!File.Exists(pngPath))
                        {
                            continue;
                        }

                        SheetInfo info = JsonUtility.FromJson<SheetInfo>(File.ReadAllText(jsonPath));
                        info.name = Path.GetFileNameWithoutExtension(pngPath);

                        string destDir = ArtRoot + "/" + character[0] + "/Sheets/" + subName;
                        Directory.CreateDirectory(destDir);

                        string destPath = destDir + "/" + Path.GetFileName(pngPath);
                        File.Copy(pngPath, destPath, true);

                        sheets.Add(new Sheet { character = character[0], assetPath = destPath, info = info });
                    }
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.Refresh();
        return sheets;
    }

    // Texture settings + grid slicing with the foot pivot from JSON || 텍스처 설정 + JSON 의 발 기준점으로 그리드 슬라이스
    private static void ConfigureSheet(Sheet sheet)
    {
        SheetInfo info = sheet.info;
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(sheet.assetPath);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = info.ppu;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 8192;   // Sheets are up to 8064 px wide (KN_Death); default 2048 would shrink them || 시트 가로가 최대 8064px (KN_Death), 기본 2048 이면 축소됨
        importer.textureCompression = TextureImporterCompression.CompressedHQ;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        // Keep sprite IDs on re-import so existing clips stay linked || 재임포트 시 스프라이트 ID 유지 → 기존 클립 연결 유지
        var existingIds = new Dictionary<string, GUID>();
        foreach (SpriteRect rect in provider.GetSpriteRects())
        {
            existingIds[rect.name] = rect.spriteID;
        }

        int cellW = info.cell[0];
        int cellH = info.cell[1];
        Vector2 pivot = new Vector2((float)info.pivot_px[0] / cellW, (float)info.pivot_px[1] / cellH);

        var rects = new List<SpriteRect>();

        // Frames run left→right, top→bottom; Unity rects start at the bottom || 프레임 순서는 왼→오, 위→아래 / 유니티 좌표는 아래에서 시작
        for (int i = 0; i < info.frames; i++)
        {
            int col = i % info.cols;
            int row = i / info.cols;
            string spriteName = info.name + "_" + (i + 1).ToString("00");

            GUID id;
            if (!existingIds.TryGetValue(spriteName, out id))
            {
                id = GUID.Generate();
            }

            rects.Add(new SpriteRect
            {
                name = spriteName,
                rect = new Rect(col * cellW, (info.rows - 1 - row) * cellH, cellW, cellH),
                alignment = SpriteAlignment.Custom,
                pivot = pivot,
                spriteID = id
            });
        }

        provider.SetSpriteRects(rects.ToArray());

        ISpriteNameFileIdDataProvider nameIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameIds != null)
        {
            nameIds.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        }

        provider.Apply();
        importer.SaveAndReimport();
    }

    private static void BuildCharacter(string character, List<Sheet> sheets)
    {
        if (sheets.Count == 0)
        {
            return;
        }

        string animDir = ArtRoot + "/" + character + "/Animations";
        Directory.CreateDirectory(animDir);
        AssetDatabase.Refresh();

        string prefix = sheets[0].info.name.Split('_')[0];
        var clips = new Dictionary<string, AnimationClip>();

        foreach (Sheet sheet in sheets)
        {
            bool loop;
            string state = StateName(sheet.info.name, out loop);

            if (state == null)
            {
                Debug.LogWarning("Honor Boned: no Animator state for " + sheet.info.name + " (skipped)");
                continue;
            }

            AnimationClip clip = BuildClip(sheet.assetPath, animDir + "/" + prefix + "_" + state + ".anim", loop, sheet.info.frame_times);

            if (clip != null)
            {
                clips[state] = clip;
            }
        }

        BuildController(ControllerPath(character), clips);
    }

    // Sheet name → Animator state name used by PlayerCombat || 시트 이름 → PlayerCombat 이 쓰는 Animator 상태 이름
    private static string StateName(string sheetName, out bool loop)
    {
        string[] p = sheetName.Split('_');   // e.g. KN_Block_Mid_Hold, KN_Trans_Top_To_Mid
        loop = false;

        if (p.Length < 2)
        {
            return null;
        }

        switch (p[1])
        {
            case "Idle":
                loop = true;
                return p[2] + "_Idle";

            case "Move":
                loop = true;   // Walk cycles must loop even if the JSON says false || JSON 이 false 여도 걷기는 반복
                return p[2] + "_" + p[3];

            case "Attack":
                return p[2] + "_Attack";

            case "Parry":
                return p[2] + "_Parry";

            case "Hit":
                return p[2] == "Parried" ? "Parried" : p[2] + "_Hit";

            case "Block":
                switch (p[3])
                {
                    case "In": return p[2] + "_BlockStart";
                    case "Hold": loop = true; return p[2] + "_BlockIdle";
                    case "Hit": return p[2] + "_BlockHit";
                    case "Out": return p[2] + "_BlockEnd";
                }
                return null;

            case "Trans":
                return p.Length >= 5 ? p[2] + "_To_" + p[4] : null;

            case "Death":
                return "Death";
        }

        return null;
    }

    // "KN_Death_101" → 101 || 이름 끝 숫자 → 프레임 번호
    private static int FrameNumber(string spriteName)
    {
        int n;
        return int.TryParse(spriteName.Substring(spriteName.LastIndexOf('_') + 1), out n) ? n : 0;
    }

    private static AnimationClip BuildClip(string sheetPath, string clipPath, bool loop, int[] frameTimes)
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath)
            .OfType<Sprite>()
            .OrderBy(s => FrameNumber(s.name))   // Numeric order: _99 before _100 (text order would break past 99 frames) || 숫자 순서: _99 다음 _100 (글자 순서면 100장 넘을 때 꼬임)
            .ToArray();

        if (sprites.Length == 0)
        {
            Debug.LogWarning("Honor Boned: no sprites in " + sheetPath);
            return null;
        }

        var clip = new AnimationClip();
        clip.frameRate = Fps;

        // One key per frame. Unity already gives the last sprite key one frame (1/30 s), so a loop gets NO closing key
        // (a closing key would show the last frame twice → a 1-frame hitch every cycle, and walk speed would stop matching the feet).
        // One-shot clips keep the closing key as before so their length is unchanged.
        // || 프레임마다 키 1개. 유니티가 마지막 스프라이트 키에 이미 1프레임(1/30초)을 줌 → 반복(loop) 클립은 끝 키를 넣지 않음
        // (끝 키가 있으면 마지막 프레임이 두 번 보여서 매 사이클 1프레임 멈칫 → 걷기 속도와 발이 안 맞음).
        // 한 번 재생 클립은 길이가 바뀌지 않도록 기존처럼 끝 키 유지.
        int keyCount = loop ? sprites.Length : sprites.Length + 1;
        var keys = new ObjectReferenceKeyframe[keyCount];
        // With frame_times each sprite is placed at its Blender frame, so slow parts sampled every 2nd/3rd frame keep their real timing
        // || frame_times 가 있으면 스프라이트를 블렌더 원본 프레임 위치에 둠 → 2~3프레임 간격으로 뽑은 느린 구간도 원래 속도 유지
        bool useTimes = frameTimes != null && frameTimes.Length == sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            float time = useTimes ? (frameTimes[i] - frameTimes[0]) / Fps : i / Fps;
            keys[i] = new ObjectReferenceKeyframe { time = time, value = sprites[i] };
        }
        if (!loop)
        {
            float endTime = useTimes ? (frameTimes[sprites.Length - 1] - frameTimes[0] + 1) / Fps : sprites.Length / Fps;
            keys[sprites.Length] = new ObjectReferenceKeyframe { time = endTime, value = sprites[sprites.Length - 1] };
        }

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (existing != null)
        {
            string clipName = existing.name;
            EditorUtility.CopySerialized(clip, existing);
            existing.name = clipName;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        AssetDatabase.CreateAsset(clip, clipPath);
        return clip;
    }

    private static void BuildController(string path, Dictionary<string, AnimationClip> clips)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        }

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

        foreach (ChildAnimatorState child in stateMachine.states.ToArray())
        {
            stateMachine.RemoveState(child.state);
        }

        int index = 0;
        AnimatorState defaultState = null;

        foreach (KeyValuePair<string, AnimationClip> pair in clips.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            // Grid layout so the Animator window stays readable || Animator 창에서 보기 좋게 격자 배치
            Vector3 position = new Vector3(300 + (index % 4) * 240, (index / 4) * 60, 0);
            AnimatorState state = stateMachine.AddState(pair.Key, position);
            state.motion = pair.Value;

            if (pair.Key == "Mid_Idle")
            {
                defaultState = state;
            }

            index++;
        }

        if (defaultState != null)
        {
            stateMachine.defaultState = defaultState;
        }

        EditorUtility.SetDirty(controller);
        Debug.Log("Honor Boned: " + path + " → " + clips.Count + " states");
    }
}
