using UnityEngine;

public enum CombatState
{
    
    //Merge-Test
    Idle,
    Walk,
    GuardChange,
    Attack,
    BlockStart,   // Stance → block pose || 기본 자세 → 방어 자세
    BlockIdle,    // Holding block (loop) || 방어 유지 (루프)
    BlockHit,     // Hit while blocking || 방어 중 피격
    BlockEnd,     // Block pose → stance (no other action until it ends) || 방어 자세 → 기본 자세 (끝날 때까지 다른 행동 불가)
    Parry,        // Deflect + automatic counter || 흘리기 + 자동 반격
    Parried,      // Got parried (stagger, returns to mid after) || 패리 당함 (경직, 끝나면 중단 복귀)
    HitStun,      // Hit stun || 피격 경직
    Dead
}

// Combat state machine. Hit timing is computed from the action start time, not animation events || 전투 상태 머신. 판정 타이밍은 애니메이션 이벤트가 아니라 동작 시작 시각 기준 시간으로 계산.
// The animation plays from frame 0 when the action starts, so visuals and hits share one clock || 동작 시작과 동시에 애니메이션을 0프레임부터 재생하므로 그림과 판정이 같은 시계로 움직인다.
//
// Animator state naming: {Top|Mid|Low}_{Action} || Animator 상태 이름 규칙: {Top|Mid|Low}_{동작}
//   Top_Idle, Top_Forward, Top_Back, Top_Attack, Top_BlockStart, Top_BlockIdle, Top_BlockHit,
//   Top_BlockEnd, Top_Parry, Top_Hit  (same for Mid_, Low_ || Mid_, Low_ 도 동일)
//   Guard change || 가드 전환: Top_To_Mid, Top_To_Low, Mid_To_Top, Mid_To_Low, Low_To_Top, Low_To_Mid
//   Shared || 공용: Parried, Death
// No transitions needed (code switches states with Animator.Play) || 트랜지션은 필요 없음 (코드에서 Animator.Play 로 직접 전환).
[RequireComponent(typeof(PlayerHealth))]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerCombat : MonoBehaviour
{
    [Header("References")]
    public CombatSettings settings;
    public Animator animator;

    [Header("Attack range (child hitbox per direction || 방향별 자식 히트박스)")]
    public AttackHitbox upAttack;
    public AttackHitbox middleAttack;
    public AttackHitbox downAttack;

    [Header("Debug")]
    public bool logCombat = true;

    public CombatState State { get { return state; } }
    public AttackDirection CurrentGuard { get { return currentGuard; } }

    public bool CanMove
    {
        get { return state == CombatState.Idle || state == CombatState.Walk; }
    }

    public bool IsBlockActive
    {
        get
        {
            return blockHeld &&
                   (state == CombatState.BlockStart ||
                    state == CombatState.BlockIdle ||
                    state == CombatState.BlockHit);
        }
    }

    private PlayerHealth health;
    private PlayerMovement movement;

    private CombatState state = CombatState.Idle;
    private AttackDirection currentGuard = AttackDirection.Middle;
    private AttackDirection desiredGuard = AttackDirection.Middle;

    private float stateStartTime;
    private float stateDuration;
    private string currentAnim;

    private bool hitResolved;
    private bool counterResolved;
    private PlayerCombat counterTarget;

    private bool blockHeld;
    private float lastBlockPressTime = float.NegativeInfinity;
    private float blockActiveTime = float.NegativeInfinity;   // Time block turned on from a fresh press (for parry check) || 새로 눌러서 방어가 켜진 시각 (패리 판정용)
    private float lastAttackPressTime = float.NegativeInfinity;

    void Awake()
    {
        health = GetComponent<PlayerHealth>();
        movement = GetComponent<PlayerMovement>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        health.OnDied += HandleDeath;
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.OnDied -= HandleDeath;
        }
    }

    void Start()
    {
        if (settings == null)
        {
            Debug.LogError(gameObject.name + ": CombatSettings is not assigned.");
            enabled = false;
            return;
        }

        EnterIdle();
    }

    // ───────────── Input (called by PlayerInputHandler) || 입력 (PlayerInputHandler 가 호출) ─────────────

    public void SetDesiredGuard(AttackDirection guard)
    {
        desiredGuard = guard;
    }

    public void AttackPressed()
    {
        lastAttackPressTime = Time.time;
    }

    public void BlockPressed()
    {
        blockHeld = true;
        lastBlockPressTime = Time.time;
    }

    public void BlockReleased()
    {
        // Block judgment turns off the moment it's released || 떼는 순간 방어 판정 OFF
        blockHeld = false;
    }

    // ───────────── For round code || 라운드 담당용 ─────────────

    public void ResetForRound(Vector3 position)
    {
        transform.position = position;
        health.ResetHealth();

        currentGuard = AttackDirection.Middle;
        desiredGuard = AttackDirection.Middle;
        blockHeld = false;
        hitResolved = false;
        counterResolved = false;
        counterTarget = null;
        lastAttackPressTime = float.NegativeInfinity;
        lastBlockPressTime = float.NegativeInfinity;
        blockActiveTime = float.NegativeInfinity;

        EnterIdle();
    }

    // ───────────── State update || 상태 업데이트 ─────────────

    void Update()
    {
        float elapsed = Time.time - stateStartTime;

        switch (state)
        {
            case CombatState.Idle:
            case CombatState.Walk:
                movement.UpdateFacing();

                // Guard change first → stick + button on the same frame attacks/blocks in the new guard || 가드 변경을 먼저 → 스틱과 버튼을 같은 프레임에 눌러도 새 가드로 공격/방어
                if (desiredGuard != currentGuard)
                {
                    StartGuardChange(desiredGuard);
                }

                if (TryStartAction())
                {
                    break;
                }

                if (state == CombatState.GuardChange)
                {
                    break;
                }

                UpdateLocomotion();
                break;

            case CombatState.GuardChange:
                // Guard already switched at transition start, so attack/block can cancel it || 가드는 전환 시작 시 이미 바뀌었으므로 공격/방어로 끊을 수 있음
                if (TryStartAction())
                {
                    break;
                }

                if (elapsed >= stateDuration)
                {
                    EnterIdle();
                }
                break;

            case CombatState.Attack:
                if (!hitResolved && elapsed >= settings.FrameToTime(settings.HitFrame(currentGuard)))
                {
                    ResolveOwnHit();
                }

                // State may have changed during the hit check (trade/parry) || 판정 도중 맞교환/패리로 상태가 바뀌었을 수 있음
                if (state == CombatState.Attack && elapsed >= stateDuration)
                {
                    EnterIdle();
                }
                break;

            case CombatState.BlockStart:
            case CombatState.BlockHit:
                if (elapsed >= stateDuration)
                {
                    if (blockHeld)
                    {
                        EnterState(CombatState.BlockIdle, GuardAnim("BlockIdle"));
                    }
                    else
                    {
                        EnterBlockEnd();
                    }
                }
                break;

            case CombatState.BlockIdle:
                if (!blockHeld)
                {
                    EnterBlockEnd();
                }
                break;

            case CombatState.BlockEnd:
            case CombatState.HitStun:
                if (elapsed >= stateDuration)
                {
                    EnterIdle();
                }
                break;

            case CombatState.Parry:
                if (!counterResolved && elapsed >= settings.FrameToTime(settings.CounterHitFrame(currentGuard)))
                {
                    ResolveCounter();
                }

                if (state == CombatState.Parry && elapsed >= stateDuration)
                {
                    EnterIdle();
                }
                break;

            case CombatState.Parried:
                if (elapsed >= stateDuration)
                {
                    // After being parried, return to mid guard || 패리 당한 뒤에는 중단으로 복귀
                    currentGuard = AttackDirection.Middle;
                    EnterIdle();
                }
                break;

            case CombatState.Dead:
                break;
        }
    }

    // Start an action: block (if held) first, then attack (if pressed within buffer) || 방어(누르고 있으면) > 공격(버퍼 안에 눌렀으면) 순서로 행동 시작
    private bool TryStartAction()
    {
        float buffer = settings.FramesToSeconds(settings.inputBufferFrames);

        if (blockHeld)
        {
            bool freshPress = Time.time - lastBlockPressTime <= buffer;
            StartBlock(freshPress);
            return true;
        }

        if (Time.time - lastAttackPressTime <= buffer)
        {
            lastAttackPressTime = float.NegativeInfinity;
            StartAttack();
            return true;
        }

        return false;
    }

    private void UpdateLocomotion()
    {
        int walkDirection = movement.WalkDirection;

        if (walkDirection == 0)
        {
            if (state != CombatState.Idle)
            {
                EnterIdle();
            }
            return;
        }

        string anim = GuardAnim(walkDirection > 0 ? "Forward" : "Back");

        if (state != CombatState.Walk || currentAnim != anim)
        {
            EnterState(CombatState.Walk, anim);
        }
    }

    // ───────────── Starting actions || 동작 시작 ─────────────

    private void EnterIdle()
    {
        EnterState(CombatState.Idle, GuardAnim("Idle"));
    }

    private void StartGuardChange(AttackDirection target)
    {
        string anim = GuardName(currentGuard) + "_To_" + GuardName(target);

        // Guard switches immediately for hit checks; the transition animation is visual only || 판정상 가드는 즉시 전환. 전환 애니메이션은 보이는 것만.
        currentGuard = target;

        if (!HasAnim(anim))
        {
            EnterIdle();
            return;
        }

        EnterState(CombatState.GuardChange, anim);
    }

    private void StartAttack()
    {
        hitResolved = false;
        EnterState(CombatState.Attack, GuardAnim("Attack"));
        Log("attacks " + currentGuard);
    }

    private void StartBlock(bool freshPress)
    {
        // Only a fresh press can parry. Block held since a previous action can only block || 새로 누른 방어만 패리 판정 대상. 다른 동작 중부터 계속 누르고 있던 방어는 일반 방어만.
        blockActiveTime = freshPress ? Time.time : float.NegativeInfinity;
        EnterState(CombatState.BlockStart, GuardAnim("BlockStart"));
    }

    private void EnterBlockEnd()
    {
        EnterState(CombatState.BlockEnd, GuardAnim("BlockEnd"));
    }

    private void StartParry(PlayerCombat attacker)
    {
        counterResolved = false;
        counterTarget = attacker;
        EnterState(CombatState.Parry, GuardAnim("Parry"));
    }

    // ───────────── Hit resolution || 판정 ─────────────

    private void ResolveOwnHit()
    {
        hitResolved = true;

        float hitTime = stateStartTime + settings.FrameToTime(settings.HitFrame(currentGuard));

        AttackHitbox hitbox = GetHitbox(currentGuard);

        if (hitbox == null)
        {
            Debug.LogWarning(gameObject.name + ": no AttackHitbox assigned for " + currentGuard);
            return;
        }

        PlayerCombat target = hitbox.FindTarget(this);

        if (target == null)
        {
            Log("missed");
            return;
        }

        target.ReceiveAttack(currentGuard, this, hitTime);
    }

    // Called exactly once on the attacker's hit frame || 공격자의 피격 프레임에 딱 한 번 호출됨
    public void ReceiveAttack(AttackDirection direction, PlayerCombat attacker, float hitTime)
    {
        if (state == CombatState.Dead)
        {
            return;
        }

        // Trade: if my attack also reached its hit frame, resolve it first so both get hit || 맞교환: 내 공격도 이미 피격 프레임에 도달했으면 먼저 처리해서 둘 다 맞게
        if (state == CombatState.Attack && !hitResolved &&
            Time.time - stateStartTime >= settings.FrameToTime(settings.HitFrame(currentGuard)))
        {
            ResolveOwnHit();
        }

        if (state == CombatState.Dead)
        {
            return;
        }

        bool sameGuard = direction == currentGuard;

        // Block pressed after the hit frame is too late → hit || 피격 프레임 이후에 누른 방어는 늦은 것 → 피격
        bool blocking = IsBlockActive && blockActiveTime <= hitTime;

        if (sameGuard && blocking)
        {
            float sincePress = hitTime - blockActiveTime;

            if (sincePress < settings.FramesToSeconds(settings.parryWindowFrames))
            {
                Log("PARRIED " + attacker.gameObject.name);
                StartParry(attacker);
                attacker.OnParried(this);
                return;
            }

            int chip = Mathf.Max(1, Mathf.RoundToInt(settings.attackDamage * settings.blockChipMultiplier));
            Log("blocked (chip " + chip + ")");
            health.TakeDamage(chip);

            if (state != CombatState.Dead)
            {
                EnterState(CombatState.BlockHit, GuardAnim("BlockHit"));
            }
            return;
        }

        int damage = settings.attackDamage;

        if (sameGuard)
        {
            damage = Mathf.RoundToInt(settings.attackDamage * settings.sameGuardUnblockedMultiplier);
        }

        Log("hit (" + damage + ")" + (sameGuard ? " same guard, not blocking" : ""));
        health.TakeDamage(damage);

        // Getting hit cancels an attack in progress → hit stun || 공격 중에 맞아도 공격은 끊기고 피격으로
        if (state != CombatState.Dead)
        {
            EnterState(CombatState.HitStun, GuardAnim("Hit"));
        }
    }

    public void OnParried(PlayerCombat parrier)
    {
        if (state == CombatState.Dead)
        {
            return;
        }

        Log("got parried");
        EnterState(CombatState.Parried, "Parried");
    }

    private void ResolveCounter()
    {
        counterResolved = true;

        if (counterTarget == null)
        {
            return;
        }

        counterTarget.ReceiveCounter(settings.parryCounterDamage);
    }

    // Parry counter is guaranteed damage. The Parried animation already includes the hit reaction, so no animation change || 패리 반격은 확정 데미지. Parried 애니메이션에 피격 리액션이 이미 들어 있어서 애니메이션은 안 바꿈.
    public void ReceiveCounter(int damage)
    {
        if (state == CombatState.Dead)
        {
            return;
        }

        Log("counter hit (" + damage + ")");
        health.TakeDamage(damage);
    }

    private void HandleDeath()
    {
        Log("died");
        EnterState(CombatState.Dead, "Death");
    }

    // ───────────── Animation || 애니메이션 ─────────────

    private void EnterState(CombatState newState, string anim)
    {
        state = newState;
        stateStartTime = Time.time;
        stateDuration = PlayAnim(anim);
    }

    // Plays the state from frame 0 and returns its length (s). Fallback length if missing || 상태를 0프레임부터 재생하고 길이(초)를 돌려줌. 상태가 없으면 대체 길이.
    private float PlayAnim(string anim)
    {
        currentAnim = anim;

        if (HasAnim(anim))
        {
            animator.Play(anim, 0, 0f);
            animator.Update(0f);   // Switch immediately so the length can be read this frame || 즉시 전환시켜서 이번 프레임에 길이를 읽을 수 있게
            return animator.GetCurrentAnimatorStateInfo(0).length;
        }

        // Missing animations warn once and use the fallback length (lets you test with placeholder squares) || 아직 안 만든 애니메이션은 경고 한 번만 띄우고 대체 길이로 진행 (사각형 플레이스홀더로도 테스트 가능)
        if (missingAnimWarned.Add(anim))
        {
            Debug.LogWarning(gameObject.name + ": Animator state '" + anim + "' not found. Using fallback length.");
        }
        return settings.FramesToSeconds(settings.fallbackActionFrames);
    }

    private readonly System.Collections.Generic.HashSet<string> missingAnimWarned =
        new System.Collections.Generic.HashSet<string>();

    private bool HasAnim(string anim)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return false;
        }

        return animator.HasState(0, Animator.StringToHash(anim)) ||
               animator.HasState(0, Animator.StringToHash("Base Layer." + anim));
    }

    private string GuardAnim(string action)
    {
        return GuardName(currentGuard) + "_" + action;
    }

    private static string GuardName(AttackDirection guard)
    {
        switch (guard)
        {
            case AttackDirection.Up: return "Top";
            case AttackDirection.Down: return "Low";
            default: return "Mid";
        }
    }

    private AttackHitbox GetHitbox(AttackDirection direction)
    {
        switch (direction)
        {
            case AttackDirection.Up: return upAttack;
            case AttackDirection.Down: return downAttack;
            default: return middleAttack;
        }
    }

    private void Log(string message)
    {
        if (logCombat)
        {
            Debug.Log(gameObject.name + " " + message);
        }
    }
}
