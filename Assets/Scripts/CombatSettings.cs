using UnityEngine;

// Combat values shared by both players. Create one asset via Project > Create > Honor Boned > Combat Settings || 두 플레이어가 공유하는 전투 수치. Project 창 > Create > Honor Boned > Combat Settings 로 에셋 1개 만들고
// and assign the same asset to PlayerCombat / PlayerMovement / PlayerInputHandler on P1 and P2 || P1, P2 의 PlayerCombat / PlayerMovement / PlayerInputHandler 에 같은 에셋을 연결.
// Values changed in Play Mode stay saved in the asset, so use it for balance tuning || 플레이 모드에서 고친 값이 에셋에 그대로 저장되므로 밸런스 튜닝용으로 쓰면 됨.
[CreateAssetMenu(menuName = "Honor Boned/Combat Settings", fileName = "CombatSettings")]
public class CombatSettings : ScriptableObject
{
    [Header("Animation")]
    [Tooltip("Sprite animation frame rate (same as Blender; set clip Samples to this too) || 스프라이트 애니메이션 프레임레이트 (블렌더와 동일, 클립 Samples 도 이 값으로)")]
    public float animationFps = 30f;

    [Tooltip("Action length used when the Animator state is missing (frames) || Animator 에 해당 상태가 없을 때 대신 쓰는 동작 길이 (프레임)")]
    public int fallbackActionFrames = 15;

    [Header("Attack hit frames (input = frame 1 || 입력 = 1프레임)")]
    public int upHitFrame = 13;
    public int middleHitFrame = 12;
    public int downHitFrame = 13;

    [Header("Parry")]
    [Tooltip("Pressing block between H-3 and H of the attacker's hit frame H = parry (4 frames) || 공격자 피격 프레임 H 기준, H-3 ~ H 에 방어를 누르면 패리 (4프레임)")]
    public int parryWindowFrames = 4;

    [Tooltip("Frame where the counter-attack lands in the parry animation (sword tip furthest out, measured from the sheets) || 패리 애니메이션 안에서 반격이 꽂히는 프레임 (시트에서 칼끝이 가장 멀리 나간 프레임)")]
    public int upCounterHitFrame = 12;
    public int middleCounterHitFrame = 12;
    public int downCounterHitFrame = 11;

    [Header("Damage (based on 100 HP, placeholder || HP 100 기준, 임시값)")]
    public int attackDamage = 20;

    [Tooltip("Hit while in the same guard but not blocking || 같은 방향 가드인데 방어를 안 누르고 맞았을 때")]
    [Range(0f, 1f)] public float sameGuardUnblockedMultiplier = 0.3f;

    [Tooltip("Chip damage on a successful block (above 10% to discourage turtling) || 방어 성공 시 칩 데미지 (안티 터틀링용으로 10%보다 높게)")]
    [Range(0f, 1f)] public float blockChipMultiplier = 0.15f;

    [Tooltip("Guaranteed damage of the automatic parry counter || 패리 자동 반격 확정 데미지")]
    public int parryCounterDamage = 20;

    [Header("Movement")]
    public float forwardSpeed = 2.25f;
    public float backSpeed = 1f;
    [Range(0f, 1f)] public float moveDeadzone = 0.3f;

    [Header("Guard input (right stick || 오른쪽 스틱)")]
    [Range(0f, 1f)] public float guardStickThreshold = 0.5f;

    [Tooltip("On: releasing the stick returns to mid (top only while held up) || 켜짐: 스틱을 놓으면 중단 복귀 (위로 밀고 있는 동안만 상단)\nOff: keeps the last direction, push sideways for mid || 꺼짐: 마지막으로 민 방향 유지, 중단은 스틱을 옆으로")]
    public bool neutralReturnsToMiddle = true;

    [Header("Input buffer")]
    [Tooltip("Attack/block pressed during an action runs right after it ends if within these frames || 동작 중에 미리 누른 공격/방어를 이 프레임 안이면 끝나자마자 실행")]
    public int inputBufferFrames = 4;

    // Frame count → seconds || 프레임 수 → 초
    public float FramesToSeconds(int frames)
    {
        return frames / animationFps;
    }

    // Time when frame n is shown (frame 1 = 0 s) || n번째 프레임이 화면에 나오는 시각 (1프레임 = 0초)
    public float FrameToTime(int frame)
    {
        return (frame - 1) / animationFps;
    }

    public int HitFrame(AttackDirection direction)
    {
        switch (direction)
        {
            case AttackDirection.Up: return upHitFrame;
            case AttackDirection.Down: return downHitFrame;
            default: return middleHitFrame;
        }
    }

    public int CounterHitFrame(AttackDirection direction)
    {
        switch (direction)
        {
            case AttackDirection.Up: return upCounterHitFrame;
            case AttackDirection.Down: return downCounterHitFrame;
            default: return middleCounterHitFrame;
        }
    }
}
