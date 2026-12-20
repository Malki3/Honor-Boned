using UnityEngine;
using UnityEngine.InputSystem;

// DualSense input → commands to PlayerCombat / PlayerMovement || 듀얼센스 입력 → PlayerCombat / PlayerMovement 명령.
//   Left stick = move, right stick = guard (top/mid/low), L2 = block/parry, R2 = attack || 왼쪽 스틱 = 이동, 오른쪽 스틱 = 가드(상/중/하), L2 = 방어/패리, R2 = 공격
// The actions asset must have these actions in the "Player" map || Actions 에셋의 "Player" 맵에 아래 이름의 액션이 있어야 함:
//   Move   (Value, Vector2)  ← Gamepad Left Stick
//   Guard  (Value, Vector2)  ← Gamepad Right Stick
//   Block  (Button)          ← Gamepad Left Trigger
//   Attack (Button)          ← Gamepad Right Trigger
// Each player gets its own copy of the actions, locked to one gamepad (no PlayerInput component needed) || 플레이어마다 액션 복사본을 만들어 패드 하나에만 묶음 (PlayerInput 컴포넌트 필요 없음)
// Runs earlier in execution order so PlayerCombat gets input in the same frame || 실행 순서를 앞으로 당겨서, 같은 프레임 안에 PlayerCombat 이 입력을 받도록 함.
[DefaultExecutionOrder(-50)]
public class PlayerInputHandler : MonoBehaviour
{
    [Tooltip("0 = P1, 1 = P2. Uses the gamepad with this index (by connection order) || 0 = P1, 1 = P2. 연결된 게임패드 중 이 번호의 패드를 사용 (연결 순서 기준)")]
    public int playerIndex = 0;

    public CombatSettings settings;

    [Tooltip("Assets/Settings/Player.inputactions")]
    public InputActionAsset actions;

    [Header("Action names")]
    public string actionMapName = "Player";
    public string moveActionName = "Move";
    public string guardActionName = "Guard";
    public string blockActionName = "Block";
    public string attackActionName = "Attack";

    private PlayerCombat combat;
    private PlayerMovement movement;

    private InputActionAsset playerActions;   // This player's own copy || 이 플레이어 전용 복사본
    private InputActionMap actionMap;
    private InputAction moveAction;
    private InputAction guardAction;
    private InputAction blockAction;
    private InputAction attackAction;

    private Gamepad pairedGamepad;
    private bool warnedNoGamepad;
    private bool controlsEnabled = true;

    [Tooltip("On: a script (DemoDirector) drives this player, so gamepad polling is skipped || 켜짐: 스크립트(DemoDirector)가 이 플레이어를 조종하므로 패드 입력은 읽지 않음")]
    public bool externalControl = false;
    private AttackDirection lastGuardInput = AttackDirection.Middle;

    void Awake()
    {
        combat = GetComponent<PlayerCombat>();
        movement = GetComponent<PlayerMovement>();

        if (actions == null)
        {
            Debug.LogError(gameObject.name + ": Input actions asset is not assigned on PlayerInputHandler.");
            enabled = false;
            return;
        }

        // Copy the asset so the two players don't share one set of actions || 두 플레이어가 액션을 공유하지 않도록 에셋을 복사
        playerActions = Instantiate(actions);

        // No device until a gamepad is paired → no input at all || 패드가 붙기 전에는 장치 없음 → 입력 없음
        playerActions.devices = new InputDevice[0];

        actionMap = playerActions.FindActionMap(actionMapName, true);
        moveAction = actionMap.FindAction(moveActionName, true);
        guardAction = actionMap.FindAction(guardActionName, true);
        blockAction = actionMap.FindAction(blockActionName, true);
        attackAction = actionMap.FindAction(attackActionName, true);
    }

    void OnEnable()
    {
        if (actionMap != null)
        {
            actionMap.Enable();
        }
    }

    void OnDisable()
    {
        if (actionMap != null)
        {
            actionMap.Disable();
        }
    }

    void OnDestroy()
    {
        if (playerActions != null)
        {
            Destroy(playerActions);
        }
    }

    void Start()
    {
        TryPairGamepad();
    }

    // Lock this player's actions to the gamepad with this player index || 이 플레이어 번호의 패드에만 액션을 묶음
    private void TryPairGamepad()
    {
        if (playerIndex >= Gamepad.all.Count)
        {
            pairedGamepad = null;
            playerActions.devices = new InputDevice[0];

            // No gamepad for me → no input (acts as a dummy when testing solo) || 내 패드가 없으면 입력 없음 (혼자 테스트 시 허수아비)
            if (!warnedNoGamepad)
            {
                warnedNoGamepad = true;
                Debug.LogWarning(gameObject.name + ": no gamepad for player index " + playerIndex + ". Standing still until one is connected.");
            }
            return;
        }

        warnedNoGamepad = false;

        Gamepad gamepad = Gamepad.all[playerIndex];

        if (gamepad == pairedGamepad)
        {
            return;
        }

        pairedGamepad = gamepad;
        playerActions.devices = new InputDevice[] { gamepad };

        Debug.Log(gameObject.name + " paired with " + gamepad.displayName + " (index " + playerIndex + ", id " + gamepad.deviceId + ")");
    }
    
    public void SetControlsEnabled(bool enabled) // Method allows scripts to enable or disable the controls
    {
        controlsEnabled = enabled;

        if (!enabled)
        {
            movement.SetMoveInput(0f);
            combat.BlockReleased();
            combat.SetDesiredGuard(AttackDirection.Middle);
        }
    }

    void Update()
    {
        // Gamepad connected or reconnected later || 패드가 나중에 연결/재연결된 경우
        if (pairedGamepad == null || !pairedGamepad.added)
        {
            TryPairGamepad();
        }
        if (externalControl)
        {
            return;
        }

        if (!controlsEnabled)
        {
            movement.SetMoveInput(0f);
            return;
        }

        movement.SetMoveInput(moveAction.ReadValue<Vector2>().x);
        combat.SetDesiredGuard(ReadGuard(guardAction.ReadValue<Vector2>()));

        if (blockAction.WasPressedThisFrame())
        {
            combat.BlockPressed();
        }

        if (blockAction.WasReleasedThisFrame())
        {
            combat.BlockReleased();
        }

        if (attackAction.WasPressedThisFrame())
        {
            combat.AttackPressed();
        }
    }

    private AttackDirection ReadGuard(Vector2 stick)
    {
        float threshold = settings != null ? settings.guardStickThreshold : 0.5f;
        bool returnToMiddle = settings == null || settings.neutralReturnsToMiddle;

        if (stick.magnitude < threshold)
        {
            return returnToMiddle ? AttackDirection.Middle : lastGuardInput;
        }

        if (stick.y > threshold)
        {
            lastGuardInput = AttackDirection.Up;
        }
        else if (stick.y < -threshold)
        {
            lastGuardInput = AttackDirection.Down;
        }
        else
        {
            lastGuardInput = AttackDirection.Middle;   // Pushing sideways = mid || 옆으로 밀면 중단
        }

        return lastGuardInput;
    }
}
