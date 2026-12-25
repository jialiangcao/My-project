using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// One weapon's numbers. Every gun fires one shot per click and never runs out of ammo.
    /// To add a weapon: right-click in Data/Weapons, Create > Game > Weapon.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Weapon")]
    public class WeaponDefinition : ScriptableObject
    {
        [Header("Damage")]
        [Tooltip("Players have 100 health.")]
        [Min(0)] public int damage = 4;
        [Min(0)] public int headshotDamage = 8;
        [Tooltip("Metres.")]
        [Min(1f)] public float range = 100f;

        [Header("Firing")]
        [Tooltip("The fastest you can click.")]
        [Min(0.1f)] public float shotsPerSecond = 4f;
        [Tooltip("How far a shot can stray from the crosshair, in degrees.")]
        [Range(0f, 20f)] public float spread;

        [Header("Recoil (degrees per shot)")]
        [Min(0f)] public float recoilUp = 0.8f;
        [Tooltip("Each shot kicks this far to the left or to the right, at random.")]
        [Min(0f)] public float recoilSide = 0.5f;

        public float SecondsPerShot => 1f / shotsPerSecond;
    }
}
