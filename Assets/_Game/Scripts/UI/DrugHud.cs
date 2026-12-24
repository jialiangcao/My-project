using System.Text;
using Game.Drugs;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>The drug meter, the drugs you carry and the ones affecting you. Only reads state.</summary>
    public class DrugHud : MonoBehaviour
    {
        [SerializeField] TMP_Text meterText;
        [SerializeField] Image meterFill;
        [SerializeField] RectTransform overdoseMark;
        [SerializeField] TMP_Text[] slotTexts;
        [SerializeField] TMP_Text activeText;

        [Header("Look")]
        [SerializeField] Color normalColor = new(0.65f, 0.4f, 0.95f);
        [SerializeField] Color overdoseColor = new(0.95f, 0.25f, 0.2f);

        readonly StringBuilder builder = new();

        void Update()
        {
            NetworkManager network = NetworkManager.Singleton;
            NetworkObject player = network != null ? network.LocalClient?.PlayerObject : null;
            if (player == null || !player.TryGetComponent(out DrugSystem drugs)) return;

            ShowMeter(drugs);
            for (int i = 0; i < slotTexts.Length; i++) ShowSlot(i, drugs.GetCarried(i));
            ShowActive(drugs);
        }

        void ShowMeter(DrugSystem drugs)
        {
            // The bar is stretched between its anchors, so moving the right one resizes it.
            meterFill.rectTransform.anchorMax = new Vector2(drugs.Meter / DrugSystem.MaxMeter, 1f);
            meterFill.color = drugs.IsOverdosing ? overdoseColor : normalColor;
            meterText.text = drugs.IsOverdosing ? "OVERDOSE" : $"Meter {drugs.Meter}";
            meterText.color = drugs.IsOverdosing ? overdoseColor : Color.white;

            float mark = drugs.Settings.overdoseAbove / DrugSystem.MaxMeter;
            overdoseMark.anchorMin = new Vector2(mark, 0f);
            overdoseMark.anchorMax = new Vector2(mark, 1f);
        }

        void ShowSlot(int slot, DrugDefinition drug)
        {
            slotTexts[slot].text = drug != null ? $"[{slot + 1}] {drug.displayName}" : $"[{slot + 1}] -";
            slotTexts[slot].color = drug != null ? drug.color : new Color(1f, 1f, 1f, 0.45f);
        }

        void ShowActive(DrugSystem drugs)
        {
            builder.Clear();
            for (int i = 0; i < drugs.ActiveCount; i++)
            {
                DrugDefinition drug = drugs.GetActive(i, out float secondsLeft);
                if (drug == null) continue;
                string color = ColorUtility.ToHtmlStringRGB(drug.color);
                builder.AppendLine($"<color=#{color}>{drug.displayName}</color> {secondsLeft:0.0}");
            }
            activeText.SetText(builder);
        }
    }
}
