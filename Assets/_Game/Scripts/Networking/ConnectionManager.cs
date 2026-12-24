using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Game.Networking
{
    public enum LinkState { Offline, Connecting, Online }

    /// <summary>
    /// The only class that hosts, joins or leaves a game. There are two ways to connect:
    /// - Online: through Unity's relay, using a join code. Works across the internet with no router setup.
    /// - Local: straight to an IP address. For the same Wi-Fi, or testing without internet.
    /// Either way one player is the host and runs the match. Steam would be a third way, added here.
    /// </summary>
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public class ConnectionManager : MonoBehaviour
    {
        const string SessionType = "match";
        const string FullMessage = "That game is full.";

        [SerializeField] SpawnPoints spawnPoints;
        [Tooltip("Used for local games only.")]
        [SerializeField] ushort localPort = 7777;
        [Tooltip("2 for 1v1. Raise to 4 for 2v2, and add more spawn points.")]
        [SerializeField, Min(1)] int maxPlayers = 2;

        NetworkManager network;
        UnityTransport transport;
        ISession session;      // The online game we're in. Null for local games.
        bool onlineInProgress; // Creating or joining an online game right now.
        bool leavingOnPurpose;

        // Host only: which spawn slot each connected player has.
        readonly Dictionary<ulong, int> slots = new();

        public LinkState State { get; private set; } = LinkState.Offline;

        /// <summary>Why we are offline, for showing to the player. Empty if there's nothing to say.</summary>
        public string Message { get; private set; } = "";

        /// <summary>What a friend types to join: a code for online games, an IP address for local ones.</summary>
        public string JoinInfo { get; private set; } = "";

        /// <summary>True for a game alone against a bot, which nobody else can join.</summary>
        public bool IsPractice { get; private set; }

        public event Action StateChanged;

        void Awake()
        {
            network = GetComponent<NetworkManager>();
            transport = GetComponent<UnityTransport>();
        }

        void Start()
        {
            network.ConnectionApprovalCallback = ApproveConnection;
            network.OnClientConnectedCallback += OnClientConnected;
            network.OnClientDisconnectCallback += OnClientDisconnected;
            network.OnClientStopped += OnNetworkStopped;
        }

        void OnDestroy()
        {
            if (network == null) return;
            network.OnClientConnectedCallback -= OnClientConnected;
            network.OnClientDisconnectCallback -= OnClientDisconnected;
            network.OnClientStopped -= OnNetworkStopped;
        }

        /// <summary>Host a game that anyone with the join code can enter.</summary>
        public async void HostOnline()
        {
            if (!BeginConnecting()) return;

            SessionOptions options = new SessionOptions
            {
                Type = SessionType,
                MaxPlayers = maxPlayers,
                IsPrivate = true, // Only reachable by code.
            }.WithRelayNetwork();

            await RunOnline(async () => await MultiplayerService.Instance.CreateSessionAsync(options));
        }

        /// <summary>Join by code ("K7QX2M") or by IP address ("192.168.1.20").</summary>
        public async void Join(string codeOrAddress)
        {
            string text = codeOrAddress.Trim();
            if (text.Length == 0)
            {
                SetState(LinkState.Offline, "Type the code your friend gave you.");
                return;
            }

            if (text.Contains('.'))
            {
                JoinLocal(text);
                return;
            }

            if (!BeginConnecting()) return;
            var options = new JoinSessionOptions { Type = SessionType };
            await RunOnline(() => MultiplayerService.Instance.JoinSessionByCodeAsync(text.ToUpperInvariant(), options));
        }

        /// <summary>Host a game on this Wi-Fi network only, without using Unity's servers.</summary>
        public void HostLocal()
        {
            if (!BeginConnecting()) return;

            JoinInfo = GetLocalAddress();
            // 0.0.0.0 means "accept connections from other computers", not just this one.
            transport.SetConnectionData("127.0.0.1", localPort, "0.0.0.0");
            if (!network.StartHost())
                SetState(LinkState.Offline, $"Couldn't host. Port {localPort} may already be in use.");
        }

        /// <summary>
        /// Play alone against a bot. You still host a game, just one only this computer can reach, so
        /// everything works exactly as it does online. BotSpawner adds the bot.
        /// </summary>
        public void HostPractice()
        {
            if (!BeginConnecting()) return;

            IsPractice = true;
            transport.SetConnectionData("127.0.0.1", localPort, "127.0.0.1");
            if (!network.StartHost())
                SetState(LinkState.Offline, $"Couldn't start. Port {localPort} may already be in use.");
        }

        /// <summary>Leave the game, or give up connecting. If you are the host, it ends for everyone.</summary>
        public void Leave()
        {
            if (State == LinkState.Offline) return;
            leavingOnPurpose = true;

            // An online request can't be interrupted; RunOnline leaves as soon as it finishes.
            if (onlineInProgress) return;

            if (session != null) LeaveSession();
            else network.Shutdown(); // OnNetworkStopped runs once this finishes.
        }

        void JoinLocal(string address)
        {
            if (!IPAddress.TryParse(address, out _))
            {
                SetState(LinkState.Offline, "That isn't a valid IP address.");
                return;
            }

            if (!BeginConnecting()) return;
            transport.SetConnectionData(address, localPort);
            if (!network.StartClient())
                SetState(LinkState.Offline, "Couldn't start connecting.");
        }

        bool BeginConnecting()
        {
            if (State != LinkState.Offline) return false;
            slots.Clear();
            leavingOnPurpose = false;
            JoinInfo = "";
            IsPractice = false;
            SetState(LinkState.Connecting);
            return true;
        }

        /// <summary>Signs in, then creates or joins a session. The session starts Netcode for us.</summary>
        async Task RunOnline(Func<Task<ISession>> createOrJoin)
        {
            onlineInProgress = true;
            string problem = "";
            try
            {
                await SignIn();
                if (!leavingOnPurpose) session = await createOrJoin();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Online connection failed: {exception}");
                problem = Explain(exception);
            }
            onlineInProgress = false;

            if (this == null) return; // The game closed while we were waiting.

            if (session == null)
            {
                SetState(LinkState.Offline, leavingOnPurpose ? "" : problem);
                return;
            }

            if (leavingOnPurpose || !network.IsListening)
            {
                LeaveSession();
                return;
            }

            JoinInfo = session.Code;
            SetState(LinkState.Online);
        }

        /// <summary>Unity's servers need to tell players apart. This is an invisible guest account.</summary>
        static async Task SignIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions();
#if UNITY_EDITOR
                // Multiplayer Play Mode runs several players on one computer. Without its own
                // profile, each would sign in as the same person and couldn't join the others.
                options.SetProfile("editor" + (uint)Application.dataPath.GetHashCode());
#endif
                await UnityServices.InitializeAsync(options);
            }

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        async void LeaveSession()
        {
            ISession leaving = session;
            session = null; // Cleared first, so OnNetworkStopped doesn't leave it a second time.
            try
            {
                // A host deletes the game, so its code stops working straight away.
                if (leaving.IsHost) await leaving.AsHost().DeleteAsync();
                else await leaving.LeaveAsync();
            }
            catch (Exception exception)
            {
                // Expected if the game is already gone. We're leaving either way.
                Debug.Log($"Leaving the session: {exception.Message}");
            }

            if (this == null) return;
            if (network.IsListening) network.Shutdown();
            else if (State != LinkState.Offline) SetState(LinkState.Offline);
        }

        static string Explain(Exception exception)
        {
            if (exception is SessionException { Error: SessionError.SessionNotFound })
                return "No game has that code. It may have ended.";
            // Codes never use some characters, such as Z, so a typo can be rejected before searching.
            if (exception.Message.Contains("session code", StringComparison.OrdinalIgnoreCase))
                return "That isn't a valid code. Check it for typos.";
            if (exception.Message.Contains("full", StringComparison.OrdinalIgnoreCase))
                return FullMessage;
            if (Application.internetReachability == NetworkReachability.NotReachable)
                return "You're not connected to the internet.";
            return "Couldn't connect. Check the code and your internet, then try again.";
        }

        /// <summary>Runs on the host for every player who tries to join, including the host.</summary>
        void ApproveConnection(NetworkManager.ConnectionApprovalRequest request,
                               NetworkManager.ConnectionApprovalResponse response)
        {
            int slot = FindFreeSlot();
            if (slot < 0)
            {
                response.Approved = false;
                response.Reason = FullMessage;
                return;
            }

            slots[request.ClientNetworkId] = slot;
            Transform spawn = spawnPoints.Get(slot);
            response.Approved = true;
            response.CreatePlayerObject = true;
            response.Position = spawn.position;
            response.Rotation = spawn.rotation;
        }

        int FindFreeSlot()
        {
            int openSlots = IsPractice ? 1 : maxPlayers; // The bot has the other one.
            for (int slot = 0; slot < openSlots; slot++)
                if (!slots.ContainsValue(slot)) return slot;
            return -1;
        }

        void OnClientConnected(ulong clientId)
        {
            // Online games become Online in RunOnline, once the join code is known.
            if (clientId == network.LocalClientId && !onlineInProgress) SetState(LinkState.Online);
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (network.IsServer) slots.Remove(clientId);
        }

        /// <summary>The connection ended, for any reason.</summary>
        void OnNetworkStopped(bool wasHost)
        {
            if (onlineInProgress) return; // RunOnline reports what went wrong.

            string reason = "";
            if (!leavingOnPurpose)
            {
                if (State == LinkState.Online) reason = "Lost connection to the host.";
                else if (network.DisconnectReason == FullMessage) reason = FullMessage;
                else reason = "Couldn't reach that game.";
            }

            SetState(LinkState.Offline, reason);
            if (session != null) LeaveSession();
        }

        void SetState(LinkState state, string message = "")
        {
            State = state;
            Message = message;
            StateChanged?.Invoke();
        }

        /// <summary>This computer's address on the local network.</summary>
        static string GetLocalAddress()
        {
            try
            {
                // Ask the system which address it would use to reach the outside world.
                // "Connecting" a UDP socket only picks a route; nothing is sent.
                using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.Connect("8.8.8.8", 65530);
                return ((IPEndPoint)socket.LocalEndPoint).Address.ToString();
            }
            catch (SocketException)
            {
                return "127.0.0.1"; // No network, so only this computer can join.
            }
        }
    }
}
