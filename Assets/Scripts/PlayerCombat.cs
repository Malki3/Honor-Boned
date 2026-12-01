
using UnityEngine;
using System.Collections;

public class PlayerCombat : MonoBehaviour
{
    public AttackHitbox upAttack;
    public AttackHitbox middleAttack;
    public AttackHitbox downAttack;

    public float attackDuration = 0.2f;
    public float parryDuration = 0.3f;

    private PlayerHealth health;

    private AttackDirection defenseDirection;
    private bool isBlocking;
    private bool isParrying;

    void Start()
    {
        health = GetComponent<PlayerHealth>();
    }

    public void Attack(AttackDirection direction)
    {
        AttackHitbox selectedAttack = null;

        switch (direction)
        {
            case AttackDirection.Up:
                selectedAttack = upAttack;
                break;

            case AttackDirection.Middle:
                selectedAttack = middleAttack;
                break;

            case AttackDirection.Down:
                selectedAttack = downAttack;
                break;
        }

        if (selectedAttack != null)
        {
            StartCoroutine(PerformAttack(selectedAttack));
        }
    }

    IEnumerator PerformAttack(AttackHitbox attack)
    {
        attack.Activate(this);

        yield return new WaitForSeconds(attackDuration);

        attack.Deactivate();
    }

    public void Block(AttackDirection direction)
    {
        defenseDirection = direction;
        isBlocking = true;
        isParrying = false;
    }

    public void Parry(AttackDirection direction)
    {
        defenseDirection = direction;
        isParrying = true;
        isBlocking = false;

        StartCoroutine(EndParry());
    }

    IEnumerator EndParry()
    {
        yield return new WaitForSeconds(parryDuration);
        isParrying = false;
    }

    public void StopBlocking()
    {
        isBlocking = false;
    }

    public void ReceiveAttack(
        AttackDirection direction,
        int damage,
        PlayerCombat attacker)
    {
        if (isParrying && defenseDirection == direction)
        {
            Debug.Log(gameObject.name + " parried the attack!");

            attacker.OnParried();
            return;
        }

        if (isBlocking && defenseDirection == direction)
        {
            Debug.Log(gameObject.name + " blocked the attack!");
            return;
        }

        Debug.Log(gameObject.name + " was hit!");

        health.TakeDamage(damage);
    }

    public void OnParried()
    {
        Debug.Log(gameObject.name + " got parried!");
    }
}

