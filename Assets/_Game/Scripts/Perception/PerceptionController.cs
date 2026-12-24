using System.Collections.Generic;
using Game.Drugs;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Perception
{
    /// <summary>
    /// Changes what you see, based on your own drugs and meter. It runs only on your computer and
    /// only touches the picture, never positions, hitboxes or health, so the game stays fair.
    ///
    /// A Volume is Unity's way to apply screen effects. Its weight says how strongly, from 0 to 1.
    /// </summary>
    public class PerceptionController : MonoBehaviour
    {
        [SerializeField] PerceptionSettings settings;

        readonly Dictionary<VolumeProfile, Volume> drugVolumes = new();
        readonly HashSet<VolumeProfile> wantedViews = new();
        Volume meterVolume;
        float meterStrength;

        public PerceptionSettings Settings => settings;

        /// <summary>True while a drug makes the health and ammo display lie.</summary>
        public bool IsHudLying { get; private set; }

        /// <summary>How strong flashes should be: 1, or less if the player asked to reduce them.</summary>
        public float FlashStrength => ComfortSettings.ReduceEffects ? settings.reducedStrength : 1f;

        void Awake() => meterVolume = CreateVolume(settings.meterView, priority: 0f);

        void Update()
        {
            DrugSystem drugs = FindLocalDrugs();
            ReadActiveDrugs(drugs);
            FadeDrugViews();
            UpdateMeterView(drugs != null ? drugs.Meter : 0);
        }

        static DrugSystem FindLocalDrugs()
        {
            NetworkManager network = NetworkManager.Singleton;
            NetworkObject player = network != null ? network.LocalClient?.PlayerObject : null;
            return player != null ? player.GetComponent<DrugSystem>() : null;
        }

        void ReadActiveDrugs(DrugSystem drugs)
        {
            wantedViews.Clear();
            IsHudLying = false;
            if (drugs == null) return;

            for (int i = 0; i < drugs.ActiveCount; i++)
            {
                DrugDefinition drug = drugs.GetActive(i, out _);
                if (drug == null) continue;
                IsHudLying |= drug.liesAboutHud;
                if (drug.view == null) continue;

                wantedViews.Add(drug.view);
                if (!drugVolumes.ContainsKey(drug.view))
                    drugVolumes[drug.view] = CreateVolume(drug.view, priority: 1f);
            }
        }

        void FadeDrugViews()
        {
            float step = Time.deltaTime / settings.fadeTime;
            foreach ((VolumeProfile view, Volume volume) in drugVolumes)
                volume.weight = Mathf.MoveTowards(volume.weight, wantedViews.Contains(view) ? 1f : 0f, step);
        }

        void UpdateMeterView(int meter)
        {
            // InverseLerp turns the meter into 0 at the start point and 1 at the full point.
            float target = Mathf.InverseLerp(settings.distortionStartsAt, settings.distortionFullAt, meter);
            meterStrength = Mathf.MoveTowards(meterStrength, target, Time.deltaTime / settings.fadeTime);

            if (ComfortSettings.ReduceEffects)
            {
                meterVolume.weight = meterStrength * settings.reducedStrength; // Weaker, and steady.
                return;
            }

            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * settings.wobbleSpeed);
            meterVolume.weight = meterStrength * (1f - settings.wobbleAmount * wave);
        }

        Volume CreateVolume(VolumeProfile view, float priority)
        {
            var holder = new GameObject($"View: {view.name}");
            holder.transform.SetParent(transform, false);
            var volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = priority;
            volume.weight = 0f;
            volume.sharedProfile = view;
            return volume;
        }
    }
}
