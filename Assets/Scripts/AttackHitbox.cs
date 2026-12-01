
using UnityEngine;

public class AttackHitbox : MonoBehaviour
{
    public AttackDirection attackDirection;
    public int damage = 10;

    private Collider2D attackCollider;
    private PlayerCombat attacker;
    private bool hasHit;

    void Awake()
    {
        attackCollider = GetComponent<Collider2D>();
        attackCollider.enabled = false;
    }

    public void Activate(PlayerCombat player)
    {
        attacker = player;
        hasHit = false;
        attackCollider.enabled = true;
    }

    public void Deactivate()
    {
        attackCollider.enabled = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit)
        {
            return;
        }

        PlayerCombat target = other.GetComponentInParent<PlayerCombat>();

        if (target != null && target != attacker)
        {
            hasHit = true;
            target.ReceiveAttack(attackDirection, damage, attacker);
        }
    }
}

