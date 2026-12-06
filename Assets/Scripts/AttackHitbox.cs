using System.Collections.Generic;
using UnityEngine;

// Attack range shape. Put it on a player child object with a Box/Capsule Collider 2D || 공격 사거리 모양. 플레이어 자식 오브젝트에 Box/Capsule Collider 2D 와 함께 붙이고
// and size it to the blade reach in the Scene view || 씬 뷰에서 칼끝 범위에 맞게 크기를 조절.
// The collider is an always-on trigger. PlayerCombat calls FindTarget once on the hit frame || 콜라이더는 항상 켜 둔 트리거. 판정은 PlayerCombat 이 피격 프레임에 FindTarget 을 한 번만 호출해서 함.
[RequireComponent(typeof(Collider2D))]
public class AttackHitbox : MonoBehaviour
{
    [Tooltip("Label only. The real direction comes from the upAttack/middleAttack/downAttack slot in PlayerCombat || 표시용. 실제 방향은 PlayerCombat 의 upAttack/middleAttack/downAttack 슬롯으로 결정")]
    public AttackDirection attackDirection;

    private Collider2D rangeCollider;
    private ContactFilter2D filter;
    private readonly List<Collider2D> results = new List<Collider2D>();

    void Awake()
    {
        rangeCollider = GetComponent<Collider2D>();
        rangeCollider.isTrigger = true;

        // Ignore triggers (opponent hitboxes), find body colliders only → swords overlapping won't count as a hit || 트리거(상대 히트박스)는 무시하고 몸통 콜라이더만 찾음 → 칼끼리 겹쳐서 맞는 문제 방지
        filter = new ContactFilter2D();
        filter.useTriggers = false;
    }

    public PlayerCombat FindTarget(PlayerCombat owner)
    {
        results.Clear();
        rangeCollider.Overlap(filter, results);

        foreach (Collider2D col in results)
        {
            PlayerCombat target = col.GetComponentInParent<PlayerCombat>();

            if (target != null && target != owner)
            {
                return target;
            }
        }

        return null;
    }
}
