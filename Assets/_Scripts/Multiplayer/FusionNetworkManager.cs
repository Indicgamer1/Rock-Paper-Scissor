using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using UnityEngine.SceneManagement;
using System.Linq;

public class FusionNetworkManager : MonoBehaviour, INetworkRunnerCallbacks
{
    [Header("Connection Status")]
    public TextMeshProUGUI connectionStatusText;
    public GameObject connectingPanel;
    public GameObject lobbyPanel;
    public GameObject startPanel;
    public GameObject gamePanel;

    [Header("Lobby UI")]
    public Button createRoomButton;
    public Button joinRoomButton;
    public Button quickMatchButton;
    public TMP_InputField roomNameInput;
    public TextMeshProUGUI playerListText;
    public TextMeshProUGUI roomId;
    public Button startGameButton;
    public Button leaveRoomButton;

    [Header("Game References")]
    public NetworkGameManager gameManager;
    public NetworkPrefabRef playerPrefab;

    [Header("Player Spawn Settings")]
    public Vector3 player1SpawnPosition = new Vector3(-3f, 0f, 0f);
    public Vector3 player2SpawnPosition = new Vector3(3f, 0f, 0f);

    private NetworkRunner _runner;
    private bool _isHost = false;
    private string _sessionName;

    // Store current input
    private RPSNetworkInputData _currentInputData;
    private bool _hasInputData = false;

    // Network callbacks
    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"[DEBUG] Player {player.PlayerId} joined. Is Host: {_isHost}, Is Server: {runner.IsServer}");

        // Update player list
        var players = new List<PlayerRef>();
        foreach (var p in runner.ActivePlayers)
        {
            players.Add(p);
        }
        UpdatePlayerList(players);

        // Spawn player object for the joining player
        if (runner.IsServer)
        {
            Vector3 spawnPosition = player.PlayerId == 1 ? player1SpawnPosition : player2SpawnPosition;
            Debug.Log($"[DEBUG] Spawning player {player.PlayerId} at position {spawnPosition}");

            var spawnedPlayer = runner.Spawn(playerPrefab, spawnPosition, Quaternion.identity, player);
            // Set player ID and visual properties
            if (spawnedPlayer.TryGetComponent<NetworkPlayer>(out var networkPlayer))
            {
                networkPlayer.SetPlayerProperties(player.PlayerId, _isHost && player.PlayerId == 1);
            }
        }
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"[DEBUG] Player {player.PlayerId} left");

        // Update player list
        var players = new List<PlayerRef>();
        foreach (var p in runner.ActivePlayers)
        {
            players.Add(p);
        }
        UpdatePlayerList(players);

        // Return to lobby if other player left during game
        if (gamePanel.activeInHierarchy)
        {
            gamePanel.SetActive(false);
            lobbyPanel.SetActive(true);
            connectionStatusText.text = "Other player left the game";
            LeaveRoom();
        }
    }

    public void OnConnectedToServer(NetworkRunner runner)
    {
        Debug.Log("[DEBUG] Connected to server");
        connectionStatusText.text = "Connected! Waiting for players...";
    }

    public void OnDisconnectedFromServer(NetworkRunner runner)
    {
        Debug.Log("[DEBUG] Disconnected from server");
        connectionStatusText.text = "Disconnected from server";
    }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {
        Debug.LogError($"[DEBUG] Connection failed: {reason}");
        connectionStatusText.text = $"Connection failed: {reason}";
    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
       // Debug.Log($"[DEBUG] OnInput (New API) called. HasInputData: {_hasInputData}");

        var data = new RPSNetworkInputData();

        if (_hasInputData)
        {
            data = _currentInputData;
            _hasInputData = false; // Reset after use
            Debug.Log($"[DEBUG] Providing input: Choice={data.choiceInput}, Made={data.choiceMade}");
        }
        else
        {
            // Try to get input from local player as fallback
            var localPlayers = FindObjectsOfType<NetworkPlayer>();
            foreach (var player in localPlayers)
            {
                if (player.Object != null && player.Object.HasInputAuthority)
                {
                   // Debug.Log($"[DEBUG] Getting input from local player {player.Object.InputAuthority.PlayerId}");
                    data = player.GetNetworkInput();
                    break;
                }
            }
        }

        input.Set(data);
    }

    // Method to receive input from NetworkPlayer
    public void SetInputData(RPSNetworkInputData inputData)
    {
        Debug.Log($"[DEBUG] SetInputData called: Choice={inputData.choiceInput}, Made={inputData.choiceMade}");
        _currentInputData = inputData;
        _hasInputData = true;
    }

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
    {
        Debug.LogWarning($"[DEBUG] Input missing (New API) for player {player.PlayerId}");
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        Debug.Log($"[DEBUG] Network shutdown: {shutdownReason}");
        connectionStatusText.text = $"Disconnected: {shutdownReason}";
    }

    // Other required callbacks
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ArraySegment<byte> data) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }

    void Start()
    {
        Debug.Log("[DEBUG] FusionNetworkManager Start");

        // Setup UI
        connectingPanel.SetActive(true);
        lobbyPanel.SetActive(false);
        startPanel.SetActive(false);
        gamePanel.SetActive(false);

        // Setup button listeners
        createRoomButton?.onClick.AddListener(CreateRoom);
        joinRoomButton?.onClick.AddListener(JoinRoom);
        quickMatchButton?.onClick.AddListener(QuickMatch);
        startGameButton?.onClick.AddListener(StartGame);
        leaveRoomButton?.onClick.AddListener(LeaveRoom);

        connectionStatusText.text = "Ready to connect...";
        connectingPanel.SetActive(false);
        lobbyPanel.SetActive(true);
    }

    async void CreateRoom()
    {
        _sessionName = string.IsNullOrWhiteSpace(roomNameInput.text)
            ? UnityEngine.Random.Range(1000, 9999).ToString()
            : roomNameInput.text.Trim();

        if (_sessionName.Length < 3)
        {
            connectionStatusText.text = "Room name must be at least 3 characters";
            return;
        }

        _isHost = true;
        Debug.Log($"[DEBUG] Creating room as HOST with name: {_sessionName}");

        lobbyPanel.SetActive(false);
        startPanel.SetActive(true);
        roomId.text = "Room ID: " + _sessionName;

        connectionStatusText.text = "Creating room...";
        await StartNetworkGame(GameMode.Host, _sessionName);
    }

    async void JoinRoom()
    {
        if (string.IsNullOrWhiteSpace(roomNameInput.text))
        {
            connectionStatusText.text = "Please enter a valid room name";
            return;
        }

        _sessionName = roomNameInput.text.Trim();
        if (_sessionName.Length < 3)
        {
            connectionStatusText.text = "Room name must be at least 3 characters";
            return;
        }

        _isHost = false;
        Debug.Log($"[DEBUG] Joining room as CLIENT with name: {_sessionName}");

        lobbyPanel.SetActive(false);
        startPanel.SetActive(true);
        roomId.text = "Room ID: " + _sessionName;

        connectionStatusText.text = "Joining room...";
        await StartNetworkGame(GameMode.Client, _sessionName);
    }
    //For Quick Room 
    async void QuickMatch()
    {
        _sessionName = "QuickMatch_" + UnityEngine.Random.Range(1000, 9999);
        _isHost = true;
        Debug.Log($"[DEBUG] Quick match as HOST with name: {_sessionName}");

        connectionStatusText.text = "Finding match...";
        await StartNetworkGame(GameMode.AutoHostOrClient, _sessionName);
    }

    async System.Threading.Tasks.Task StartNetworkGame(GameMode mode, string sessionName)
    {
        try
        {
            Debug.Log($"[DEBUG] Starting network game with mode: {mode}, session: {sessionName}");

            // Create the NetworkRunner
            _runner = gameObject.AddComponent<NetworkRunner>();
            _runner.ProvideInput = true; // CRITICAL: This must be set to true

            // Add this component as a callback handler
            _runner.AddCallbacks(this);

            // Create scene info
            var scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex);

            // Start the runner
            await _runner.StartGame(new StartGameArgs()
            {
                GameMode = mode,
                SessionName = sessionName,
                Scene = scene,
                SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>()
            });

            Debug.Log($"[DEBUG] Network game started successfully. ProvideInput: {_runner.ProvideInput}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[DEBUG] Failed to start network game: {e.Message}");
            connectionStatusText.text = $"Connection failed: {e.Message}";
        }
    }
    public void LeaveRoom()
    {
        SceneManager.LoadScene("MainMenu");
        Debug.Log("[DEBUG] Leaving room");

        if (_runner != null)
        {
            _runner.Shutdown();
        }

        // Reset UI
        gamePanel.SetActive(false);
        startPanel.SetActive(false);
        lobbyPanel.SetActive(true);
        connectionStatusText.text = "Disconnected";
      
    }

    public void UpdatePlayerList(List<PlayerRef> players)
    {
        if (playerListText == null) return;

        Debug.Log($"[DEBUG] Updating player list. Count: {players.Count}, Is Host: {_isHost}");

        string playerList = "Players in room:\n";
        for (int i = 0; i < players.Count; i++)
        {
            string playerRole = (i == 0) ? (_isHost ? "You (Host)" : "Host") : (_isHost ? "Client" : "You (Client)");
            playerList += $"• Player {i + 1} ({playerRole})\n";
        }

        playerListText.text = playerList;

        // Show start button only for host when room has 2 players
        if (startGameButton != null)
        {
            bool shouldShowButton = _isHost && players.Count == 2;
            Debug.Log($"[DEBUG] Start button visible: {shouldShowButton} (IsHost: {_isHost}, PlayerCount: {players.Count})");
            startGameButton.gameObject.SetActive(shouldShowButton);
        }

        if (players.Count == 2)
        {
            Debug.Log("[DEBUG] Two players connected, transitioning to game UI for both players");
            lobbyPanel.SetActive(false);
            startPanel.SetActive(false);
            gamePanel.SetActive(true);
            connectionStatusText.text = "In Room";
            // ONLY the host/server should start the actual game logic
            if (_runner != null && _runner.IsServer)
            {
                Debug.Log("[DEBUG] Server starting the game");
                StartCoroutine(DelayedGameStart());
            }
            else
            {
                Debug.Log("[DEBUG] Client waiting for server to start the game");
                // Client just waits - the server will start the game and sync state
            }
        }
    }

    private System.Collections.IEnumerator DelayedGameStart()
    {
        Debug.Log("[DEBUG] Starting delayed game start (SERVER ONLY)");

        // Wait a frame to ensure all network objects are spawned
        yield return new WaitForEndOfFrame();

        // Wait a bit more to ensure all players are ready
        yield return new WaitForSeconds(1f);

        // Only call StartGame() for UI transition (this is safe for server)
        StartGame();

        // Only the server should start the network game logic
        if (gameManager != null)
        {
            Debug.Log("[DEBUG] SERVER: Starting network game via GameManager");
            gameManager.StartNetworkGame();
        }
        else
        {
            Debug.LogError("[DEBUG] GameManager is null!");
        }
    }
    public void StartGame()
    {
        Debug.Log($"[DEBUG] StartGame called. Runner null: {_runner == null}, Is Server: {_runner?.IsServer}");

        // This method now just handles UI transitions, not game logic
        startPanel.SetActive(false);
        gamePanel.SetActive(true);
        lobbyPanel.SetActive(false);
        Debug.Log("[DEBUG] UI transition to game panel completed");
    }

    void OnDestroy()
    {
        if (_runner != null)
        {
            _runner.Shutdown();
        }
    }
}