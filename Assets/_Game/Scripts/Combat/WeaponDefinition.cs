using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// One weapon's numbers. To add a weapon: right-click in Data/Weapons, Create > Game > Weapon.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Weapon")]
    public class WeaponDefinition : ScriptableObject
    {
        [Header("Damage")]
        [Tooltip("Players have 100 health.")]
        [Min(0)] public int damage = 20;
        [Tooltip("Metres.")]
        [Min(1f)] public float range = 100f;

        [Header("Firing")]
        [Min(0.1f)] public float shotsPerSecond = 8f;
        [Tooltip("On: hold to keep firing. Off: one shot per click.")]
        public bool automatic = true;
        [Tooltip("How far a shot can stray from the crosshair, in degrees.")]
        [Range(0f, 20f)] public float spread = 0.5f;

        [Header("Ammo")]
        [Min(1)] public int magazineSize = 30;
        [Tooltip("Seconds.")]
        [Min(0f)] public float reloadTime = 1.6f;

        [Header("Recoil (degrees per shot)")]
        [Min(0f)] public float recoilUp = 0.5f;
        [Tooltip("Random kick to either side, up to this much.")]
        [Min(0f)] public float recoilSide = 0.2f;

        public float SecondsPerShot => 1f / shotsPerSecond;
    }
}
