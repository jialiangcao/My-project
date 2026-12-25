using System;
using Game.Visuals;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>Shows on a player's body what is affecting them. Only reads state.</summary>
    [RequireComponent(typeof(Health), typeof(StatusEffects))]
    public class StatusVisuals : MonoBehaviour
    {
        [Serializable]
        struct Visual
        {
            public StatusType type;
            public AppearingEffect effect;
            [Tooltip("For things that would cover your own view.")]
            public bool onlyForOthers;
        }

        [SerializeField] AppearingEffect shield;
        [SerializeField] Visual[] visuals;
        [Tooltip("Drawn to the player this one is being pulled to.")]
        [SerializeField] ChainLinks chain;
        [Tooltip("Only on for your own player.")]
        [SerializeField] GameObject ownCamera;

        Health health;
        StatusEffects effects;
        int lastShield;

        void Awake()
        {
            health = GetComponent<Health>();
            effects = GetComponent<StatusEffects>();
        }

        void LateUpdate()
        {
            shield.Show(health.Shield > 0);
            if (health.Shield < lastShield) shield.Flash();
            lastShield = health.Shield;

            foreach (Visual visual in visuals)
                visual.effect.Show(effects.Has(visual.type) && !(visual.onlyForOthers && ownCamera.activeSelf));

            chain.Show(effects.GetPull(out _));
        }
    }
}
