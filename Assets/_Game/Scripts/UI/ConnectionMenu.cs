using Game.Networking;
using Game.Player;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The start menu (host or join), and the in-game menu opened with Esc. It only shows state and
    /// passes clicks to ConnectionManager.
    /// </summary>
    public class ConnectionMenu : MonoBehaviour
    {
        [SerializeField] ConnectionManager connection;
        [SerializeField] InputSystemUIInputModule uiInput;
        [Tooltip("Shows the arena behind the menu while there is no player.")]
        [SerializeField] GameObject menuCamera;

        [Header("Start menu")]
        [SerializeField] GameObject startPanel;
        [SerializeField] Button hostButton;
        [SerializeField] TMP_InputField joinField;
        [SerializeField] Button joinButton;
        [SerializeField] Button hostLocalButton;
        [SerializeField] Button practiceButton;
        [SerializeField] Button cancelButton;
        [SerializeField] TMP_Text statusText;

        [Header("In game")]
        [Tooltip("Shows the join code until an opponent arrives.")]
        [SerializeField] TMP_Text waitingText;
        [SerializeField] GameObject gamePanel;
        [SerializeField] TMP_Text joinInfoText;
        [SerializeField] Button copyButton;
        [SerializeField] GameObject botFightsToggle;
        [SerializeField] Button resumeButton;
        [SerializeField] Button leaveButton;

        void Awake()
        {
            hostButton.onClick.AddListener(connection.HostOnline);
            joinButton.onClick.AddListener(() => connection.Join(joinField.text));
            joinField.onSubmit.AddListener(text => connection.Join(text));
            hostLocalButton.onClick.AddListener(connection.HostLocal);
            practiceButton.onClick.AddListener(connection.HostPractice);
            cancelButton.onClick.AddListener(connection.Leave);
            leaveButton.onClick.AddListener(connection.Leave);
            resumeButton.onClick.AddListener(() => SetGameMenuOpen(false));
            copyButton.onClick.AddListener(() => GUIUtility.systemCopyBuffer = connection.JoinInfo);
        }

        void OnEnable()
        {
            connection.StateChanged += Refresh;
            Refresh();
        }

        void OnDisable() => connection.StateChanged -= Refresh;

        void Update()
        {
            NetworkPlayer player = LocalPlayer;
            menuCamera.SetActive(player == null);

            bool online = connection.State == LinkState.Online;
            NetworkManager network = NetworkManager.Singleton;
            waitingText.gameObject.SetActive(online && !connection.IsPractice && network.IsHost && network.ConnectedClientsIds.Count == 1);

            if (online && player != null && uiInput.cancel.action.WasPressedThisFrame())
                SetGameMenuOpen(!gamePanel.activeSelf);
        }

        static NetworkPlayer LocalPlayer
        {
            get
            {
                NetworkManager network = NetworkManager.Singleton;
                NetworkObject player = network != null ? network.LocalClient?.PlayerObject : null;
                return player != null ? player.GetComponent<NetworkPlayer>() : null;
            }
        }

        void Refresh()
        {
            bool offline = connection.State == LinkState.Offline;
            bool connecting = connection.State == LinkState.Connecting;

            startPanel.SetActive(offline || connecting);
            gamePanel.SetActive(false);
            hostButton.interactable = joinButton.interactable = offline;
            joinField.interactable = hostLocalButton.interactable = practiceButton.interactable = offline;
            cancelButton.gameObject.SetActive(connecting);
            statusText.text = connecting ? "Connecting..." : connection.Message;
            waitingText.text = $"Waiting for an opponent. Join code: <b>{connection.JoinInfo}</b>";
        }

        void SetGameMenuOpen(bool open)
        {
            gamePanel.SetActive(open);
            if (LocalPlayer != null) LocalPlayer.SetControlsEnabled(!open);

            bool hasInfo = connection.JoinInfo.Length > 0;
            joinInfoText.text = hasInfo ? $"Join code: <b>{connection.JoinInfo}</b>" : "";
            copyButton.gameObject.SetActive(hasInfo);
            joinInfoText.gameObject.SetActive(hasInfo);
            botFightsToggle.SetActive(connection.IsPractice);
        }
    }
}
