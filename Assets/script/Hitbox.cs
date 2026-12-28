using UnityEngine;

// Added automatically by Health. Set everything on the Health component
public class Hitbox : MonoBehaviour
{
    private Health owner;
    private Collider zoneCollider;

    public void Setup(Health health, Collider col)
    {
        owner = health;
        zoneCollider = col;
    }

    // Called by ArrowPhysics when an arrow sticks here
    public void OnArrowHit(float impactSpeed)
    {
        if (owner != null)
            owner.HitZoneStruck(zoneCollider, impactSpeed);
    }
}