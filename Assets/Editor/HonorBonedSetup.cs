using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

// One-click scene setup for Player1 / Player2 || Player1 / Player2 원클릭 씬 세팅
// Menu: Honor Boned > Setup Players In Scene || 메뉴: Honor Boned > Setup Players In Scene
// Safe to run again: it only adds what's missing and re-applies settings || 여러 번 실행해도 됨: 없는 것만 추가하고 설정을 다시 적용
// Undo (Cmd+Z) reverts it || Cmd+Z 로 되돌릴 수 있음
public static class HonorBonedSetup
{
    private const string SettingsPath = "Assets/Settings/CombatSettings.asset";
    private const string ActionsPath = "Assets/Settings/Player.inputactions";
    private const string ActionMapName = "Player";

    // Hitbox reach in front of the body (world units, tune in the Scene view later) || 몸통 앞 히트박스 길이 (월드 단위, 나중에 씬 뷰에서 조절)
    private const float Reach = 1.2f;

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
        Selection.activeObject = settings;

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

        // Physics: no gravity, locked Y and rotation || 물리: 중력 없음, Y 위치와 회전 고정
        Rigidbody2D rb = GetOrAdd<Rigidbody2D>(player);
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezePositionY | RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // Body collider (not a trigger) || 몸통 콜라이더 (트리거 아님)
        Collider2D body = player.GetComponent<Collider2D>();
        if (body == null)
        {
            body = Undo.AddComponent<BoxCollider2D>(player);
        }
        body.isTrigger = false;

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

        // Attack range boxes in front of the body (built facing right) || 몸통 앞 공격 범위 박스 (오른쪽 보는 기준으로 생성)
        Bounds bounds = GetBodyBounds(player, body);
        combat.upAttack = MakeHitbox(player, "Hitbox_Up", AttackDirection.Up, bounds);
        combat.middleAttack = MakeHitbox(player, "Hitbox_Mid", AttackDirection.Middle, bounds);
        combat.downAttack = MakeHitbox(player, "Hitbox_Down", AttackDirection.Down, bounds);

        EditorUtility.SetDirty(rb);
        EditorUtility.SetDirty(body);
        EditorUtility.SetDirty(health);
        EditorUtility.SetDirty(movement);
        EditorUtility.SetDirty(combat);
        EditorUtility.SetDirty(handler);
    }

    private static Bounds GetBodyBounds(GameObject player, Collider2D body)
    {
        SpriteRenderer sprite = player.GetComponent<SpriteRenderer>();

        if (sprite != null && sprite.sprite != null)
        {
            return sprite.bounds;
        }

        return body.bounds;
    }

    private static AttackHitbox MakeHitbox(GameObject player, string name, AttackDirection direction, Bounds bounds)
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

        BoxCollider2D box = GetOrAdd<BoxCollider2D>(go);
        box.isTrigger = true;
        box.offset = Vector2.zero;

        AttackHitbox hitbox = GetOrAdd<AttackHitbox>(go);
        hitbox.attackDirection = direction;

        // Up = top third, Mid = middle third, Down = bottom third || 상단 = 위 1/3, 중단 = 가운데 1/3, 하단 = 아래 1/3
        int band = direction == AttackDirection.Up ? 2 : direction == AttackDirection.Middle ? 1 : 0;
        float bandHeight = bounds.size.y / 3f;

        Vector3 worldCenter = new Vector3(
            bounds.max.x + Reach * 0.5f,
            bounds.min.y + bandHeight * (band + 0.5f),
            player.transform.position.z);

        go.transform.localPosition = player.transform.InverseTransformPoint(worldCenter);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        // Cancel out the parent's scale so the box is Reach wide in world units || 부모 스케일을 상쇄해서 월드 기준 Reach 길이로
        Vector3 parentScale = player.transform.lossyScale;
        box.size = new Vector2(
            Reach / Mathf.Abs(parentScale.x),
            bandHeight / Mathf.Abs(parentScale.y));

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
