using System;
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
        [SerializeField] ScreenTransition transition;

        [Header("Start menu")]
        [SerializeField] GameObject startPanel;
        [SerializeField] Button hostButton;
        [SerializeField] TMP_InputField joinField;
        [SerializeField] Button joinButton;
        [SerializeField] Button hostLocalButton;
        [SerializeField] Button practiceButton;
        [Tooltip("On the loading screen.")]
        [SerializeField] Button cancelButton;
        [SerializeField] TMP_Text statusText;

        [Header("In game")]
        [Tooltip("Shows the join code until an opponent arrives.")]
        [SerializeField] GameObject waitingBox;
        [SerializeField] TMP_Text waitingText;
        [SerializeField] GameObject gamePanel;
        [Tooltip("The two halves of the Esc menu. Only one shows at a time.")]
        [SerializeField] GameObject gameButtons, gameSettings;
        [SerializeField] Button openSettingsButton, closeSettingsButton;
        [SerializeField] TMP_Text joinInfoText;
        [SerializeField] Button copyButton;
        [SerializeField] GameObject botFightsToggle;
        [SerializeField] Button resumeButton;
        [SerializeField] Button leaveButton;

        bool wasOnline, leaving;

        void Awake()
        {
            hostButton.onClick.AddListener(() => Enter(connection.HostOnline, "Hosting"));
            joinButton.onClick.AddListener(Join);
            joinField.onSubmit.AddListener(_ => Join());
            hostLocalButton.onClick.AddListener(() => Enter(connection.HostLocal, "Hosting"));
            practiceButton.onClick.AddListener(() => Enter(connection.HostPractice, "Entering the dungeon"));
            cancelButton.onClick.AddListener(connection.Leave);
            leaveButton.onClick.AddListener(Leave);
            resumeButton.onClick.AddListener(() => SetGameMenuOpen(false));
            openSettingsButton.onClick.AddListener(() => ShowSettings(true));
            closeSettingsButton.onClick.AddListener(() => ShowSettings(false));
            copyButton.onClick.AddListener(() => GUIUtility.systemCopyBuffer = connection.JoinInfo);
        }

        void Join()
        {
            if (joinField.text.Trim().Length == 0) connection.Join(""); // Only shows what's wrong.
            else Enter(() => connection.Join(joinField.text), "Joining");
        }

        /// <summary>Starts a game behind the loading screen, which stays until you're in it or it failed.</summary>
        void Enter(Action start, string title)
        {
            if (connection.State != LinkState.Offline) return;
            transition.Run(start, title: title, withTip: true, showFor: 1.2f,
                           until: () => connection.State == LinkState.Offline || LocalPlayer != null);
        }

        void Leave()
        {
            leaving = true;
            transition.Run(connection.Leave, title: "Leaving",
                           until: () => connection.State == LinkState.Offline && LocalPlayer == null);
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
            waitingBox.SetActive(online && !connection.IsPractice && network.IsHost && network.ConnectedClientsIds.Count == 1);

            if (online && player != null && !leaving && uiInput.cancel.action.WasPressedThisFrame())
            {
                if (gamePanel.activeSelf && gameSettings.activeSelf) ShowSettings(false); // One step back.
                else SetGameMenuOpen(!gamePanel.activeSelf);
            }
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
            statusText.text = connection.Message;
            waitingText.text = $"Waiting for an opponent.  Join code: <color=#FFFFFF>{connection.JoinInfo}</color>";

            if (offline && wasOnline && !leaving) transition.Open(); // The other side ended it.
            wasOnline = connection.State == LinkState.Online;
            if (offline) leaving = false;
        }

        void ShowSettings(bool show)
        {
            gameButtons.SetActive(!show);
            gameSettings.SetActive(show);
        }

        void SetGameMenuOpen(bool open)
        {
            ShowSettings(false);
            gamePanel.SetActive(open);
            if (LocalPlayer != null) LocalPlayer.SetControlsEnabled(!open);

            bool hasInfo = connection.JoinInfo.Length > 0;
            joinInfoText.text = hasInfo ? $"Join code: <color=#FFFFFF>{connection.JoinInfo}</color>" : "";
            copyButton.gameObject.SetActive(hasInfo);
            joinInfoText.gameObject.SetActive(hasInfo);
            botFightsToggle.SetActive(connection.IsPractice);
        }
    }
}
