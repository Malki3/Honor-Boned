using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

// One-click scene setup for Player1 / Player2 || Player1 / Player2 원클릭 씬 세팅
// Menu: Honor Boned > Setup Players In Scene || 메뉴: Honor Boned > Setup Players In Scene
// Safe to run again: it only adds what's missing and re-applies settings || 여러 번 실행해도 됨: 없는 것만 추가하고 설정을 다시 적용
// Undo (Cmd+Z) reverts it || Cmd+Z 로 되돌릴 수 있음
//
// Player layout (root origin = feet) || 플레이어 구조 (루트 원점 = 발밑)
//   PlayerN            Rigidbody2D, body BoxCollider2D, combat scripts || 몸통 콜라이더, 전투 스크립트
//   ├── Visual         SpriteRenderer + Animator (character controller) || 스프라이트 + 애니메이터
//   ├── Hitbox_Up / Hitbox_Mid / Hitbox_Down   attack range boxes || 공격 범위 박스
public static class HonorBonedSetup
{
    private const string SettingsPath = "Assets/Settings/CombatSettings.asset";
    private const string ActionsPath = "Assets/Settings/Player.inputactions";
    private const string ActionMapName = "Player";

    // P1 = Knight, P2 = Skeleton || P1 = 기사, P2 = 해골
    private static readonly string[] CharacterForPlayer = { "Knight", "Skeleton" };

    // Body size in world units, from the idle sprite (about 213 px tall at 128 PPU) || 몸통 크기 (월드 단위), 아이들 스프라이트 기준 (128 PPU 에서 약 213px)
    private const float BodyWidth = 0.7f;
    private const float BodyHeight = 1.7f;

    // Sword-tip reach from the feet pivot at each attack's hit frame (measured from the sheets) || 피격 프레임의 발 기준점→칼끝 거리 (시트에서 측정)
    private const float ReachUp = 2.27f;
    private const float ReachMiddle = 2.24f;
    private const float ReachDown = 1.84f;

    [MenuItem("Honor Boned/Setup Players In Scene")]
    public static void SetupPlayers()
    {
        GameObject player1 = GameObject.Find("Player1");
        GameObject player2 = GameObject.Find("Player2");

        if (player1 == null || player2 == null)
        {
            EditorUtility.DisplayDialog("Honor Boned", "Player1 / Player2 not found in the open scene.", "OK");
            return;
        }

        CombatSettings settings = LoadOrCreateSettings();
        InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);

        if (actions == null)
        {
            Debug.LogWarning("Input actions not found at " + ActionsPath);
        }

        SetupPlayer(player1, 0, player2, settings, actions);
        SetupPlayer(player2, 1, player1, settings, actions);

        EditorSceneManager.MarkSceneDirty(player1.scene);

        Debug.Log("Honor Boned: Player1 / Player2 setup done. Save the scene (Cmd+S).");
    }

    private static CombatSettings LoadOrCreateSettings()
    {
        CombatSettings settings = AssetDatabase.LoadAssetAtPath<CombatSettings>(SettingsPath);

        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<CombatSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Created " + SettingsPath);
        }

        return settings;
    }

    private static void SetupPlayer(GameObject player, int index, GameObject opponent,
                                    CombatSettings settings, InputActionAsset actions)
    {
        Undo.RegisterFullObjectHierarchyUndo(player, "Setup Honor Boned Player");

        NormalizeRoot(player);

        // Physics: no gravity, locked Y and rotation || 물리: 중력 없음, Y 위치와 회전 고정
        Rigidbody2D rb = GetOrAdd<Rigidbody2D>(player);
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezePositionY | RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // Body collider standing on the feet origin || 발밑 원점 위에 서는 몸통 콜라이더
        BoxCollider2D body = player.GetComponent<BoxCollider2D>();
        if (body == null)
        {
            body = Undo.AddComponent<BoxCollider2D>(player);
        }
        body.isTrigger = false;
        body.size = new Vector2(BodyWidth, BodyHeight);
        body.offset = new Vector2(0f, BodyHeight * 0.5f);

        PlayerHealth health = GetOrAdd<PlayerHealth>(player);

        PlayerMovement movement = GetOrAdd<PlayerMovement>(player);
        movement.settings = settings;
        movement.opponent = opponent.transform;

        PlayerCombat combat = GetOrAdd<PlayerCombat>(player);
        combat.settings = settings;

        PlayerInputHandler handler = GetOrAdd<PlayerInputHandler>(player);
        handler.playerIndex = index;
        handler.settings = settings;
        handler.actions = actions;
        handler.actionMapName = ActionMapName;

        // PlayerInput is no longer used (it let one gamepad drive both players) || PlayerInput 은 더 이상 안 씀 (패드 하나가 두 플레이어를 같이 움직이던 원인)
        PlayerInput oldInput = player.GetComponent<PlayerInput>();
        if (oldInput != null)
        {
            Undo.DestroyObjectImmediate(oldInput);
        }

        // Character sprite + animator || 캐릭터 스프라이트 + 애니메이터
        Animator animator = SetupVisual(player, CharacterForPlayer[index]);
        if (animator != null)
        {
            combat.animator = animator;
        }

        // Attack range boxes in front of the body (built facing right) || 몸통 앞 공격 범위 박스 (오른쪽 보는 기준으로 생성)
        combat.upAttack = MakeHitbox(player, "Hitbox_Up", AttackDirection.Up, ReachUp);
        combat.middleAttack = MakeHitbox(player, "Hitbox_Mid", AttackDirection.Middle, ReachMiddle);
        combat.downAttack = MakeHitbox(player, "Hitbox_Down", AttackDirection.Down, ReachDown);

        EditorUtility.SetDirty(rb);
        EditorUtility.SetDirty(body);
        EditorUtility.SetDirty(health);
        EditorUtility.SetDirty(movement);
        EditorUtility.SetDirty(combat);
        EditorUtility.SetDirty(handler);
    }

    // Placeholder squares were scaled up; move the root to the feet and reset scale to 1 || 플레이스홀더 사각형은 늘려 놓은 상태 → 루트를 발밑으로 옮기고 스케일 1로
    private static void NormalizeRoot(GameObject player)
    {
        Transform root = player.transform;

        // Already set up (has Visual): keep its scale, e.g. the character size from Setup Character Size || 이미 셋업됨 (Visual 있음): 스케일 유지 (Setup Character Size 로 키운 크기 등)
        if (root.localScale == Vector3.one || root.Find("Visual") != null)
        {
            return;
        }

        float feetY = root.position.y;
        Collider2D oldBody = player.GetComponent<Collider2D>();
        if (oldBody != null)
        {
            feetY = oldBody.bounds.min.y;
        }

        root.localScale = Vector3.one;
        root.position = new Vector3(root.position.x, feetY, root.position.z);
    }

    private static Animator SetupVisual(GameObject player, string character)
    {
        string controllerPath = HonorBonedSpriteImporter.ControllerPath(character);
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);

        if (controller == null)
        {
            Debug.LogWarning("Honor Boned: " + controllerPath + " not found. Run Honor Boned > Import Sprite Sheets first.");
            return null;
        }

        Transform existing = player.transform.Find("Visual");
        GameObject visual;

        if (existing != null)
        {
            visual = existing.gameObject;
        }
        else
        {
            visual = new GameObject("Visual");
            Undo.RegisterCreatedObjectUndo(visual, "Create Visual");
            visual.transform.SetParent(player.transform, false);
        }

        // Feet pivot sits on the root origin || 발밑 기준점이 루트 원점에 오도록
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;

        // Skeleton sheets face left → mirror so every character faces right in root space || 해골 시트는 왼쪽을 봄 → 좌우 반전해서 모두 오른쪽 기준으로
        bool sheetFacesLeft = character == "Skeleton";
        visual.transform.localScale = new Vector3(sheetFacesLeft ? -1f : 1f, 1f, 1f);

        SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(visual);
        renderer.sortingOrder = 1;
        renderer.sprite = FirstSprite(controller);

        Animator animator = GetOrAdd<Animator>(visual);
        animator.runtimeAnimatorController = controller;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // Hide the old placeholder square on the root || 루트의 기존 사각형은 숨김
        SpriteRenderer rootRenderer = player.GetComponent<SpriteRenderer>();
        if (rootRenderer != null)
        {
            rootRenderer.enabled = false;
            EditorUtility.SetDirty(rootRenderer);
        }

        EditorUtility.SetDirty(visual.transform);
        EditorUtility.SetDirty(renderer);
        EditorUtility.SetDirty(animator);

        return animator;
    }

    // First frame of the default state, so the character shows in the Scene view || 기본 상태의 첫 프레임 → 씬 뷰에서도 캐릭터가 보이게
    private static Sprite FirstSprite(AnimatorController controller)
    {
        AnimatorState state = controller.layers[0].stateMachine.defaultState;
        AnimationClip clip = state != null ? state.motion as AnimationClip : null;

        if (clip == null)
        {
            return null;
        }

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
        {
            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            if (keys.Length > 0)
            {
                return keys[0].value as Sprite;
            }
        }

        return null;
    }

    // Box from the front of the body to the sword tip || 몸통 앞면부터 칼끝까지의 박스
    private static AttackHitbox MakeHitbox(GameObject player, string name, AttackDirection direction, float reach)
    {
        Transform existing = player.transform.Find(name);
        GameObject go;

        if (existing != null)
        {
            go = existing.gameObject;
        }
        else
        {
            go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Create Hitbox");
            go.transform.SetParent(player.transform, false);
        }

        float front = BodyWidth * 0.5f;
        float length = Mathf.Max(0.1f, reach - front);

        go.transform.localPosition = new Vector3(front + length * 0.5f, BodyHeight * 0.5f, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        BoxCollider2D box = GetOrAdd<BoxCollider2D>(go);
        box.isTrigger = true;
        box.offset = Vector2.zero;
        box.size = new Vector2(length, BodyHeight);

        AttackHitbox hitbox = GetOrAdd<AttackHitbox>(go);
        hitbox.attackDirection = direction;

        EditorUtility.SetDirty(box);
        EditorUtility.SetDirty(hitbox);
        EditorUtility.SetDirty(go.transform);

        return hitbox;
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();

        if (component == null)
        {
            component = Undo.AddComponent<T>(go);
        }

        return component;
    }
}
