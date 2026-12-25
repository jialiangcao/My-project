using UnityEngine;
using UnityEngine.UI;

namespace Game.Sounds
{
    /// <summary>Makes every button and checkbox below this object click.</summary>
    public class MenuSounds : MonoBehaviour
    {
        [SerializeField] SoundCue click;

        // Start, so buttons that others create in Awake are there already.
        void Start()
        {
            foreach (Button button in GetComponentsInChildren<Button>(true)) button.onClick.AddListener(click.Play);
            foreach (Toggle toggle in GetComponentsInChildren<Toggle>(true)) toggle.onValueChanged.AddListener(_ => click.Play());
        }
    }
}
