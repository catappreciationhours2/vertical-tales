using UnityEngine;

// Anything the player can hit.
//   canKill    = false -> this hit can't take the last point of health (Mycena's hits)
//   isMomentum = true  -> the hit came from a dash attack (bonus damage; shown bigger on screen)
public interface IDamageable
{
    void TakeDamage(int damage, Vector2 attackerPosition, float knockbackForce, bool canKill = true, bool isMomentum = false);
}
