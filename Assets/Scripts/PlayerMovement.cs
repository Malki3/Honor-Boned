using UnityEngine;

// Left/right movement + facing the opponent. PlayerCombat's state decides when movement is allowed || 좌우 이동 + 상대 바라보기. 언제 움직일 수 있는지는 PlayerCombat 상태가 결정.
// Animations are in-place, so actual position changes happen only here || 애니메이션은 제자리(in-place)이므로 실제 위치 이동은 여기서만 함.
// Rigidbody2D setup || Rigidbody2D 설정: Gravity Scale 0, Constraints → Freeze Position Y + Freeze Rotation Z, Interpolate
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    public CombatSettings settings;
    public Transform opponent;

    public bool FacingRight { get { return facingRight; } }
    public int FacingSign { get { return facingRight ? 1 : -1; } }

    // +1 = toward opponent (Forward), -1 = away (Back), 0 = still || +1 = 상대 쪽으로(Forward), -1 = 뒤로(Back), 0 = 정지
    public int WalkDirection
    {
        get
        {
            if (settings == null || Mathf.Abs(moveInputX) < settings.moveDeadzone)
            {
                return 0;
            }

            return (int)Mathf.Sign(moveInputX) == FacingSign ? 1 : -1;
        }
    }

    private Rigidbody2D rb;
    private PlayerCombat combat;
    private float moveInputX;
    private bool facingRight = true;   // Assumes the source sprites face right || 스프라이트 원본이 오른쪽을 보고 있다는 전제

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        combat = GetComponent<PlayerCombat>();
    }

    void Start()
    {
        UpdateFacing();
    }

    public void SetMoveInput(float x)
    {
        moveInputX = x;
    }

    void FixedUpdate()
    {
        float velocityX = 0f;

        if (combat.CanMove && settings != null)
        {
            int direction = WalkDirection;

            if (direction > 0)
            {
                velocityX = FacingSign * settings.forwardSpeed;
            }
            else if (direction < 0)
            {
                velocityX = -FacingSign * settings.backSpeed;
            }
        }

        rb.linearVelocity = new Vector2(velocityX, 0f);
    }
    
    public void ResetMovement()
    {
        moveInputX = 0f;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    // Always face the opponent, even walking back. Called by PlayerCombat only in Idle/Walk (no flipping mid-attack) || 뒤로 걸을 때도 항상 상대를 바라봄. PlayerCombat 이 Idle/Walk 상태에서만 호출 (공격 중 뒤집힘 방지).
    public void UpdateFacing()
    {
        if (opponent == null)
        {
            return;
        }

        bool shouldFaceRight = opponent.position.x > transform.position.x;

        if (shouldFaceRight != facingRight)
        {
            Flip();
        }
    }

    void Flip()
    {
        facingRight = !facingRight;

        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
    }
}
