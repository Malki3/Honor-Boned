using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Demo choreography director. Drives both fighters through the same public calls the gamepad uses, so hit/parry/damage rules are the real ones. || 데모 연출 감독. 패드가 쓰는 것과 같은 공개 함수로 두 캐릭터를 조종하므로 판정/패리/데미지는 실제 게임 규칙 그대로.
// Not part of the scene: created at Play when Honor Boned > Demo Mode is ticked (PlayerPrefs flag). || 씬에 넣지 않음: Honor Boned > Demo Mode 를 켜면 Play 시작 때 자동 생성 (PlayerPrefs 플래그).
// Survives scene reloads and runs the script of the current round (RoundManager.CurrentRound). || 씬이 다시 로드돼도 유지되고 현재 라운드(RoundManager.CurrentRound)의 대본을 실행.
public class DemoDirector : MonoBehaviour
{
    public const string PrefKey = "HonorBoned.DemoMode";

    [Header("Cinematics (demo only) || 연출 (데모 전용)")]
    public bool cinematics = true;

    [Header("Spacing || 간격")]
    [Tooltip("Gap between the fighters while sizing each other up (must be outside sword reach) || 서로 탐색할 때 두 캐릭터 사이 거리 (칼 사거리 밖이어야 함)")]
    public float standoffGap = 6.5f;
    [Tooltip("Keep walking this long (s) after entering sword range, so the blade lands convincingly || 사거리에 들어온 뒤 이만큼(초) 더 걸어서 칼이 자연스럽게 닿게 함")]
    public float closeExtra = 0.12f;
    [Tooltip("Fighters never walk past this |x| || 이 |x| 밖으로는 걷지 않음")]
    public float screenLimitX = 7.5f;

    private enum Def { Hit, Block, Parry }

    private class Fighter
    {
        public string label;
        public PlayerCombat c;
        public PlayerMovement m;
        public PlayerHealth h;
        public CombatState prev;
        public int lastHp;
        public int mode;          // Dance: -1 back, 0 still, 1 forward || 대치 동작: -1 뒤, 0 정지, 1 앞
        public float modeUntil;
        public int lastSign;      // For counting direction reversals (debug) || 방향 전환 횟수 세기용 (디버그)
        public int reversals;

        public bool Free { get { return c.State == CombatState.Idle || c.State == CombatState.Walk; } }
        public float X { get { return c.transform.position.x; } }

        public AttackHitbox Box(AttackDirection d)
        {
            switch (d)
            {
                case AttackDirection.Up: return c.upAttack;
                case AttackDirection.Down: return c.downAttack;
                default: return c.middleAttack;
            }
        }

        public bool InRange(AttackDirection d)
        {
            AttackHitbox b = Box(d);
            return b != null && b.FindTarget(c) != null;
        }

        public bool InRangeAny()
        {
            return InRange(AttackDirection.Up) || InRange(AttackDirection.Middle) || InRange(AttackDirection.Down);
        }
    }

    private static DemoDirector instance;

    private RoundManager roundManager;
    private Fighter K;   // Knight (P1) || 기사 (P1)
    private Fighter S;   // Skeleton (P2) || 해골 (P2)
    private CombatSettings settings;
    private System.Random rng;
    private bool roundSeen;

    // Cinematic state || 연출 상태
    private Camera cam;
    private float baseSize;
    private Vector3 basePos;
    private float zoomTarget = 1f, zoomCur = 1f, zoomVel, zoomUntil;
    private Vector3 zoomFocus;
    private float hitstopUntil, slowUntil, slowFactor = 1f, slowFade = 0.3f;

    // ───────────── Boot || 시작 ─────────────

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (PlayerPrefs.GetInt(PrefKey, 0) != 1 || instance != null)
        {
            return;
        }

        GameObject go = new GameObject("DemoDirector");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DemoDirector>();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    void Start()
    {
        Begin();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Begin();
    }

    void Begin()
    {
        StopAllCoroutines();
        K = null;
        S = null;
        Time.timeScale = 1f;
        hitstopUntil = 0f;
        slowUntil = 0f;
        zoomTarget = zoomCur = 1f;
        zoomVel = 0f;
        roundSeen = false;
        StartCoroutine(Main());
    }

    bool Bind()
    {
        roundManager = FindAnyObjectByType<RoundManager>();

        if (roundManager == null || roundManager.player1 == null || roundManager.player2 == null)
        {
            Debug.LogWarning("DemoDirector: RoundManager / players not found.");
            return false;
        }

        K = MakeFighter("Knight", roundManager.player1);
        S = MakeFighter("Skeleton", roundManager.player2);
        settings = K.c.settings;

        if (roundManager.player1Input != null) roundManager.player1Input.externalControl = true;
        if (roundManager.player2Input != null) roundManager.player2Input.externalControl = true;

        K.h.OnHealthChanged += (cur, max) => OnHp(K, cur);
        S.h.OnHealthChanged += (cur, max) => OnHp(S, cur);
        K.h.OnDied += () => OnKo(K);
        S.h.OnDied += () => OnKo(S);

        cam = Camera.main;
        if (cam != null)
        {
            baseSize = cam.orthographicSize;
            basePos = cam.transform.position;
        }

        // Same seed every run so the take is repeatable || 매번 같은 시드 → 같은 영상 재현
        rng = new System.Random(2026 + RoundManager.CurrentRound);
        return true;
    }

    Fighter MakeFighter(string label, PlayerHealth health)
    {
        Fighter f = new Fighter();
        f.label = label;
        f.h = health;
        f.c = health.GetComponent<PlayerCombat>();
        f.m = health.GetComponent<PlayerMovement>();
        f.lastHp = health.CurrentHealth;
        return f;
    }

    bool Over
    {
        get
        {
            if (K == null || S == null || K.h == null || S.h == null || K.c == null || S.c == null) return true;
            if (K.h.IsDead || S.h.IsDead) return true;
            return roundSeen && !roundManager.IsRoundActive;
        }
    }

    // ───────────── Main flow || 전체 흐름 ─────────────

    IEnumerator Main()
    {
        yield return null;
        yield return null;

        if (!Bind())
        {
            yield break;
        }

        if (!RoundManager.MatchStarted)
        {
            // Let the start screen show for a moment, then press Start || 시작 화면을 잠깐 보여준 뒤 Start 를 누름
            yield return new WaitForSecondsRealtime(2.5f);

            if (roundManager.game != null)
            {
                roundManager.game.OnStartButtonClicked();
            }
        }

        while (!roundManager.IsRoundActive)
        {
            yield return null;
        }

        roundSeen = true;
        Debug.Log("DemoDirector: round " + RoundManager.CurrentRound + " script");

        yield return Wait(0.8f);

        switch (RoundManager.CurrentRound)
        {
            case 1: yield return StartCoroutine(Round1()); break;
            case 2: yield return StartCoroutine(Round2()); break;
            default: yield return StartCoroutine(Round3()); break;
        }

        ReleaseAll();
    }

    void ReleaseAll()
    {
        if (K == null || S == null) return;
        K.m.SetMoveInput(0f);
        S.m.SetMoveInput(0f);
        K.c.BlockReleased();
        S.c.BlockReleased();
    }

    // Runs the steps in order and stops as soon as a fighter dies || 단계를 순서대로 실행하고, 누가 죽으면 바로 멈춤
    IEnumerator Run(params System.Func<IEnumerator>[] steps)
    {
        foreach (System.Func<IEnumerator> step in steps)
        {
            if (Over)
            {
                yield break;
            }

            yield return StartCoroutine(step());
        }
    }

    // ───────────── Round scripts || 라운드 대본 ─────────────
    // HP 100. Hit 20, block chip 3, parry counter 20, same-guard unblocked 6. || HP 100. 정타 20, 방어 칩 3, 패리 반격 20, 같은 방향 무방어 6.

    // Round 1: Knight wins. Probing, a parry, then a combo || 1라운드: 기사 승. 탐색 → 패리 → 연타
    IEnumerator Round1()
    {
        const AttackDirection U = AttackDirection.Up;
        const AttackDirection M = AttackDirection.Middle;
        const AttackDirection D = AttackDirection.Down;

        return Run(
            () => Meet(),
            () => Dance(4.5f),
            () => Strike(S, K, M, Def.Block),                                    // Skeleton mid, knight blocks (chip 3) || 해골 중단, 기사 방어
            () => Wait(0.5f),
            () => Dance(1.5f),
            () => Strike(S, K, D, Def.Parry),                                    // Skeleton low, knight parries (-20) || 해골 하단, 기사 패리
            () => Strike(K, S, U, Def.Hit, bGuard: M, combo: true),              // Knight up (-20) || 기사 상단
            () => Strike(K, S, D, Def.Hit, bGuard: M, combo: true),              // Knight low (-20) || 기사 하단
            () => Wait(0.4f),
            () => Strike(S, K, U, Def.Hit, bGuard: M),                           // Skeleton fights back || 해골 반격
            () => Strike(K, S, U, Def.Hit, bGuard: M),                           // (-20)
            () => Strike(K, S, D, Def.Hit, bGuard: M, combo: true)               // Final blow || 마무리
        );
    }

    // Round 2: Skeleton wins. Pressure and a feint || 2라운드: 해골 승. 압박과 페인트
    IEnumerator Round2()
    {
        const AttackDirection U = AttackDirection.Up;
        const AttackDirection M = AttackDirection.Middle;
        const AttackDirection D = AttackDirection.Down;

        return Run(
            () => Meet(),
            () => Dance(2f),
            () => Strike(S, K, U, Def.Hit, bGuard: M),                           // (-20 knight)
            () => Strike(S, K, D, Def.Hit, bGuard: M, combo: true),              // (-20 knight)
            () => Wait(0.5f),
            () => Strike(K, S, M, Def.Hit, bGuard: D),                           // Knight answers (-20 skeleton) || 기사 반격
            () => Strike(S, K, M, Def.Block),                                    // Knight blocks mid (chip 3) || 기사 중단 방어
            () => Wait(0.4f),
            () => Strike(S, K, U, Def.Hit, bGuard: D, feint: D, brace: true),    // Feint low then up (-20 knight) || 하단 페인트 후 상단
            () => Strike(S, K, D, Def.Hit, bGuard: M, combo: true),              // (-20 knight)
            () => Strike(S, K, U, Def.Hit, bGuard: M, combo: true)               // Knight falls || 기사 쓰러짐
        );
    }

    // Round 3: Knight wins the decider || 3라운드: 기사 승 (결승)
    IEnumerator Round3()
    {
        const AttackDirection U = AttackDirection.Up;
        const AttackDirection M = AttackDirection.Middle;
        const AttackDirection D = AttackDirection.Down;

        return Run(
            () => Meet(),
            () => Dance(8f),                                                     // Long standoff || 긴 대치
            () => Strike(S, K, D, Def.Parry),                                    // Parry (-20 skeleton) || 패리
            () => Wait(0.3f),
            () => Trade(K, U, S, D),                                             // Trade blows (-20 each) || 맞교환
            () => Wait(0.4f),
            () => Strike(K, S, M, Def.Block),                                    // Skeleton blocks (chip 3) || 해골 방어
            () => Strike(S, K, U, Def.Hit, bGuard: M),                           // Skeleton hits (-20 knight) || 해골 적중
            () => Strike(K, S, D, Def.Hit, bGuard: M),                           // Knight hits (-20 skeleton) || 기사 적중
            () => Dance(1.5f),
            () => Strike(S, K, U, Def.Parry),                                    // Second parry (-20 skeleton) || 두 번째 패리
            () => Strike(K, S, U, Def.Hit, bGuard: M, combo: true)               // Finishing blow || 결정타
        );
    }

    // ───────────── Building blocks || 동작 부품 ─────────────

    IEnumerator Wait(float seconds)
    {
        float end = Time.time + seconds;

        while (Time.time < end && !Over)
        {
            yield return null;
        }
    }

    IEnumerator WaitFree(Fighter f, float timeout = 4f)
    {
        float end = Time.time + timeout;

        while (!f.Free && Time.time < end && !Over)
        {
            yield return null;
        }
    }

    float Gap { get { return Mathf.Abs(K.X - S.X); } }

    // Both walk toward each other until standoffGap || 둘 다 standoffGap 까지 서로 다가감
    IEnumerator Meet()
    {
        float end = Time.time + 8f;

        while (Gap > standoffGap && Time.time < end && !Over)
        {
            K.m.SetMoveInput(K.m.FacingSign);
            S.m.SetMoveInput(S.m.FacingSign);
            yield return null;
        }

        K.m.SetMoveInput(0f);
        S.m.SetMoveInput(0f);
    }

    // Both circle at the standoff distance, never entering sword reach, with random guard fidgeting || 칼 사거리 밖에서 앞뒤로 움직이고 가드를 바꾸며 대치
    IEnumerator Dance(float duration)
    {
        float end = Time.time + duration;
        K.modeUntil = S.modeUntil = 0f;

        while (Time.time < end && !Over)
        {
            DanceStep(K);
            DanceStep(S);
            yield return null;
        }

        K.m.SetMoveInput(0f);
        S.m.SetMoveInput(0f);
        Debug.Log("DemoDirector: dance " + duration.ToString("0.0") + "s, direction reversals knight=" + K.reversals + " skeleton=" + S.reversals);
        K.reversals = S.reversals = 0;
        K.lastSign = S.lastSign = 0;
    }

    void DanceStep(Fighter f)
    {
        float gap = Gap;
        Fighter other = f == K ? S : K;

        // Pick a new move only when the last one is finished, and never reverse a move halfway. Reversing every frame restarted the walk animation each time and made both fighters shake. || 이전 동작이 끝났을 때만 새 동작을 고르고, 동작 도중에는 방향을 뒤집지 않음. 매 프레임 뒤집으면 걷기 애니메이션이 매번 처음부터 다시 시작돼서 둘 다 떨렸음.
        if (Time.time >= f.modeUntil)
        {
            int roll = rng.Next(0, 10);
            int pick = roll < 4 ? 1 : (roll < 7 ? -1 : 0);

            if (pick > 0 && gap < standoffGap + 0.4f) pick = 0;       // Too close to step in || 너무 가까워서 더 못 들어감
            if (pick < 0 && gap > standoffGap + 2.5f) pick = 1;       // Too far to back off || 너무 멀어서 더 못 물러남
            if (gap < standoffGap - 0.2f) pick = -1;                  // Pushed too close: back off || 너무 붙었으면 물러남

            f.mode = pick;
            f.modeUntil = Time.time + 0.45f + (float)rng.NextDouble() * 0.6f;

            if (rng.Next(0, 10) < 4)
            {
                f.c.SetDesiredGuard((AttackDirection)rng.Next(0, 3));
            }
        }

        // At a limit, stop (never reverse) and rest a beat before the next pick || 한계에 닿으면 반대로 가지 않고 멈춘 뒤 잠깐 쉬었다가 다음 동작을 고름
        bool stop = false;

        if (f.mode > 0 && (gap <= standoffGap || f.InRangeAny() || other.InRangeAny()))
        {
            stop = true;
        }

        if (f.mode < 0)
        {
            float outward = -f.m.FacingSign;

            if (gap > standoffGap + 2.5f) stop = true;
            if (Mathf.Abs(f.X) > screenLimitX && Mathf.Sign(f.X) == Mathf.Sign(outward)) stop = true;
        }

        if (stop)
        {
            f.mode = 0;
            f.modeUntil = Time.time + 0.35f;
        }

        f.m.SetMoveInput(f.mode * f.m.FacingSign);

        if (f.mode != 0)
        {
            if (f.lastSign != 0 && f.mode != f.lastSign) f.reversals++;
            f.lastSign = f.mode;
        }
    }

    IEnumerator Approach(Fighter a, AttackDirection dir)
    {
        float end = Time.time + 6f;
        bool walked = false;

        while (!a.InRange(dir) && Time.time < end && !Over)
        {
            a.m.SetMoveInput(a.m.FacingSign);
            walked = true;
            yield return null;
        }

        if (walked)
        {
            float extra = Time.time + closeExtra;

            while (Time.time < extra && !Over)
            {
                yield return null;
            }
        }

        a.m.SetMoveInput(0f);
    }

    // One exchange: a attacks in dir, b answers with def. Verifies the damage and retries a whiff. || 한 합: a 가 dir 방향으로 공격, b 는 def 로 대응. 데미지를 확인하고 헛친 경우 재시도.
    //   bGuard: b's guard for Hit | brace: b holds block (does not help if the guard differs) | feint: a first shows this guard | combo: don't wait for b to recover
    //   bGuard: Hit 일 때 b 의 가드 | brace: b 가 방어 버튼을 누르고 있음(가드가 다르면 소용없음) | feint: a 가 먼저 이 가드를 보여줌 | combo: b 회복을 안 기다림
    IEnumerator Strike(Fighter a, Fighter b, AttackDirection dir, Def def,
                       AttackDirection? bGuard = null, AttackDirection? feint = null,
                       bool combo = false, bool brace = false)
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            if (Over) yield break;

            a.m.SetMoveInput(0f);
            b.m.SetMoveInput(0f);

            yield return StartCoroutine(WaitFree(a));

            // Block/parry need b ready to start the block now || 방어/패리는 b 가 바로 방어를 시작할 수 있어야 함
            if (!combo || def != Def.Hit)
            {
                yield return StartCoroutine(WaitFree(b));
            }

            if (Over) yield break;

            int hpA = a.h.CurrentHealth;
            int hpB = b.h.CurrentHealth;

            yield return StartCoroutine(Approach(a, dir));

            AttackDirection defGuard;
            if (def != Def.Hit)
            {
                defGuard = dir;
            }
            else if (bGuard.HasValue)
            {
                defGuard = bGuard.Value;
            }
            else
            {
                defGuard = dir == AttackDirection.Middle ? AttackDirection.Down : AttackDirection.Middle;
            }

            a.c.SetDesiredGuard(feint.HasValue ? feint.Value : dir);
            b.c.SetDesiredGuard(defGuard);

            yield return Wait(combo ? 0.12f : 0.4f);

            if (feint.HasValue)
            {
                a.c.SetDesiredGuard(dir);
                yield return Wait(0.2f);
            }

            if (Over) yield break;

            // Fire || 발사
            float t0 = Time.time;
            float hitT = t0 + settings.FrameToTime(settings.HitFrame(dir));
            a.c.AttackPressed();

            if (def == Def.Block)
            {
                b.c.BlockPressed();                       // Pressed early = plain block (chip) || 일찍 누르면 일반 방어(칩)
            }
            else if (def == Def.Parry)
            {
                float pressAt = hitT - 0.075f;            // Middle of the 4-frame parry window || 4프레임 패리 창의 한가운데

                while (Time.time < pressAt && !Over)
                {
                    yield return null;
                }

                b.c.BlockPressed();
            }
            else if (brace)
            {
                b.c.BlockPressed();
            }

            float holdUntil = hitT + (def == Def.Parry ? 0.1f : 0.45f);

            while (Time.time < holdUntil && !Over)
            {
                yield return null;
            }

            b.c.BlockReleased();

            yield return StartCoroutine(WaitFree(a));

            if (!combo || def != Def.Hit)
            {
                yield return StartCoroutine(WaitFree(b));
            }

            // Verify || 확인
            int dB = hpB - b.h.CurrentHealth;
            int dA = hpA - a.h.CurrentHealth;
            int expB, expA;

            switch (def)
            {
                case Def.Block:
                    expB = Mathf.Max(1, Mathf.RoundToInt(settings.attackDamage * settings.blockChipMultiplier));
                    expA = 0;
                    break;
                case Def.Parry:
                    expB = 0;
                    expA = settings.parryCounterDamage;
                    break;
                default:
                    expB = defGuard == dir ? Mathf.RoundToInt(settings.attackDamage * settings.sameGuardUnblockedMultiplier) : settings.attackDamage;
                    expA = 0;
                    break;
            }

            if ((dB == expB && dA == expA) || a.h.IsDead || b.h.IsDead)
            {
                yield break;
            }

            Debug.LogWarning("DemoDirector: " + a.label + " " + dir + " vs " + b.label + " " + def +
                             " expected (" + expB + "/" + expA + ") got (" + dB + "/" + dA + ") gap " + Gap.ToString("0.00") + " attempt " + attempt);

            if (dA == 0 && dB == 0)
            {
                continue;   // Whiff: try again || 헛침: 다시
            }

            yield break;
        }
    }

    // Both attack on the same frame, different directions: each lands (-20 each) || 같은 프레임에 서로 다른 방향으로 공격: 둘 다 적중 (각 -20)
    IEnumerator Trade(Fighter a, AttackDirection da, Fighter b, AttackDirection db)
    {
        a.m.SetMoveInput(0f);
        b.m.SetMoveInput(0f);
        yield return StartCoroutine(WaitFree(a));
        yield return StartCoroutine(WaitFree(b));

        yield return StartCoroutine(Approach(a, da));

        if (!b.InRange(db))
        {
            yield return StartCoroutine(Approach(b, db));
        }

        a.c.SetDesiredGuard(da);
        b.c.SetDesiredGuard(db);
        yield return Wait(0.4f);

        if (Over) yield break;

        a.c.AttackPressed();
        b.c.AttackPressed();

        yield return Wait(0.6f);
        yield return StartCoroutine(WaitFree(a));
        yield return StartCoroutine(WaitFree(b));
    }

    // ───────────── Cinematics (demo only) || 연출 (데모 전용) ─────────────

    void OnHp(Fighter f, int cur)
    {
        int drop = f.lastHp - cur;
        f.lastHp = cur;

        if (!cinematics || drop <= 0)
        {
            return;
        }

        if (drop >= 10)
        {
            HitStop(0.07f);
            Zoom(1.1f, 0.35f, f.c.transform.position + Vector3.up * 1.5f);
        }
        else
        {
            HitStop(0.03f);
        }
    }

    void OnKo(Fighter victim)
    {
        if (!cinematics)
        {
            return;
        }

        Slow(0.25f, 1.2f, 0.4f);
        Zoom(1.35f, 1.8f, victim.c.transform.position + Vector3.up * 1.5f);
    }

    void HitStop(float seconds)
    {
        hitstopUntil = Mathf.Max(hitstopUntil, Time.unscaledTime + seconds);
    }

    void Slow(float factor, float realSeconds, float fade)
    {
        slowFactor = factor;
        slowFade = fade;
        slowUntil = Time.unscaledTime + realSeconds;
    }

    void Zoom(float zoom, float holdSeconds, Vector3 focus)
    {
        zoomTarget = zoom;
        zoomUntil = Time.unscaledTime + holdSeconds;
        zoomFocus = focus;
    }

    void Update()
    {
        if (K == null || S == null || K.c == null || S.c == null || !cinematics)
        {
            return;
        }

        // Parry cue: slow-mo + zoom while the counter plays || 패리 연출: 반격이 나가는 동안 슬로모션 + 줌
        TrackParry(K);
        TrackParry(S);

        float now = Time.unscaledTime;
        float scale = 1f;

        if (now < slowUntil)
        {
            float left = slowUntil - now;
            scale = left < slowFade ? Mathf.Lerp(1f, slowFactor, left / slowFade) : slowFactor;
        }

        if (now < hitstopUntil)
        {
            scale = 0f;
        }

        Time.timeScale = scale;
    }

    void TrackParry(Fighter f)
    {
        CombatState s = f.c.State;

        if (s == CombatState.Parry && f.prev != CombatState.Parry)
        {
            Slow(0.35f, 0.9f, 0.3f);
            Vector3 mid = (K.c.transform.position + S.c.transform.position) * 0.5f + Vector3.up * 1.5f;
            Zoom(1.18f, 0.9f, mid);
        }

        f.prev = s;
    }

    void LateUpdate()
    {
        if (!cinematics || cam == null || !cam.orthographic)
        {
            return;
        }

        if (Time.unscaledTime > zoomUntil)
        {
            zoomTarget = 1f;
        }

        zoomCur = Mathf.SmoothDamp(zoomCur, zoomTarget, ref zoomVel, 0.15f, Mathf.Infinity, Time.unscaledDeltaTime);
        cam.orthographicSize = baseSize / zoomCur;

        // Zoom toward the focus point so it stays put on screen || 초점이 화면에서 제자리에 있도록 초점 쪽으로 확대
        float w = 1f - 1f / zoomCur;
        Vector3 p = basePos;
        p.x = basePos.x + (zoomFocus.x - basePos.x) * w;
        p.y = basePos.y + (zoomFocus.y - basePos.y) * w;
        cam.transform.position = p;
    }
}
