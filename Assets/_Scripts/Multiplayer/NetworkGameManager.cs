using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Fusion;
using System.Collections.Generic;
using System.Linq;

public class NetworkGameManager : NetworkBehaviour
{
    [Header("UI References")]
    public GameObject gameStartUI;
    public TextMeshProUGUI gameStartCountdownText;
    public TextMeshProUGUI roundCountdownText;
    public TextMeshProUGUI gameStatusText;
    public TextMeshProUGUI player1ScoreText;
    public TextMeshProUGUI player2ScoreText;
    public TextMeshProUGUI player1NameText;
    public TextMeshProUGUI player2NameText;
    public GameObject gameOverPanel;
    public TextMeshProUGUI finalResultText;
    public Button restartButton;
    public Button leaveRoomButton;

    [Header("Game Settings")]
    public float countdownDuration = 1f;
    public int winsNeeded = 3;

    // Networked properties
    [Networked] public int Player1Score { get; set; }
    [Networked] public int Player2Score { get; set; }
    [Networked] public int CurrentRound { get; set; }
    [Networked] public GameState CurrentState { get; set; }
    [Networked] public bool IsGameActive { get; set; }
    [Networked] public RPSChoice Player1Choice { get; set; }
    [Networked] public RPSChoice Player2Choice { get; set; }
    [Networked] public TickTimer CountdownTimer { get; set; }
    [Networked] public int CountdownValue { get; set; }

    // Local references
    private List<NetworkPlayer> players = new List<NetworkPlayer>();
    private Dictionary<PlayerRef, RPSChoice> playerChoices = new Dictionary<PlayerRef, RPSChoice>();

    // Events
    public System.Action OnGameStart;
    public System.Action OnRoundStart;
    public System.Action OnRoundEnd;
    public System.Action OnGameEnd;

    //to handle late-joining players:
    public override void Spawned()
    {
        Debug.Log($"[DEBUG] NetworkGameManager spawned. HasStateAuthority: {Object.HasStateAuthority}");

        // Setup UI button listeners
        if (restartButton != null)
            restartButton.onClick.AddListener(RequestRestart);
        if (leaveRoomButton != null)
            leaveRoomButton.onClick.AddListener(LeaveRoom);

        // Initialize UI
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        // Set initial state based on authority
        if (Object.HasStateAuthority)
        {
            Debug.Log("[DEBUG] SERVER: Setting initial game state");
            CurrentState = GameState.WaitingForPlayers;
            IsGameActive = false;
            Player1Score = 0;
            Player2Score = 0;
            CurrentRound = 0;
        }
        else
        {
            Debug.Log($"[DEBUG] CLIENT: Waiting for state sync. Current state: {CurrentState}");
            // Client will sync state automatically through Fusion's networked properties
            // But we need to ensure events are triggered when state changes
            StartCoroutine(MonitorStateChanges());
        }

        UpdateUI();
    }

    // Add this method to monitor state changes for clients:
    private System.Collections.IEnumerator MonitorStateChanges()
    {
        GameState lastState = GameState.WaitingForPlayers;
        bool wasGameActive = false;

        while (this != null && Object != null)
        {
            // Check if state changed
            if (CurrentState != lastState || IsGameActive != wasGameActive)
            {
                Debug.Log($"[DEBUG] CLIENT: State changed from {lastState} to {CurrentState}, Active: {IsGameActive}");

                // Trigger appropriate events based on new state
                HandleStateChange(lastState, CurrentState);

                lastState = CurrentState;
                wasGameActive = IsGameActive;
            }

            yield return new WaitForSeconds(0.1f); // Check every 100ms
        }
    }

    // Add this method to handle state changes:
    private void HandleStateChange(GameState oldState, GameState newState)
    {
        Debug.Log($"[DEBUG] Handling state change: {oldState} → {newState}");

        switch (newState)
        {
            case GameState.GameStart:
                if (oldState == GameState.WaitingForPlayers)
                {
                    Debug.Log("[DEBUG] CLIENT: Game starting - triggering OnGameStart");
                    OnGameStart?.Invoke();
                }
                break;

            case GameState.RoundStart:
            case GameState.RoundActive:
                Debug.Log("[DEBUG] CLIENT: Round starting - triggering OnRoundStart");
                OnRoundStart?.Invoke();
                break;

            case GameState.RoundEnd:
                Debug.Log("[DEBUG] CLIENT: Round ending - triggering OnRoundEnd");
                OnRoundEnd?.Invoke();
                break;

            case GameState.GameEnd:
                Debug.Log("[DEBUG] CLIENT: Game ending - triggering OnGameEnd");
                OnGameEnd?.Invoke();
                break;
        }
    }

    //StartNetworkGame to be clearer about authority:
    public void StartNetworkGame()
    {
        Debug.Log($"[DEBUG] StartNetworkGame called. HasStateAuthority: {Object.HasStateAuthority}");

        if (!Object.HasStateAuthority)
        {
            Debug.LogWarning("[DEBUG] CLIENT: Cannot start game - no state authority (this is normal for clients)");
            return;
        }

        Debug.Log("[DEBUG] SERVER: Starting network game");

        // Trigger the event first
        OnGameStart?.Invoke();

        // Set initial game state
        Player1Score = 0;
        Player2Score = 0;
        CurrentRound = 0;
        IsGameActive = true;
        CurrentState = GameState.GameStart;

        // Start the game countdown
        StartCoroutine(DelayedGameStart());
    }

    private System.Collections.IEnumerator DelayedGameStart()
    {
        Debug.Log("[DEBUG] SERVER: Starting delayed game countdown");
        yield return new WaitForSeconds(1f); // Give time for all players to be ready
        StartGameCountdown();
    } 

    public override void FixedUpdateNetwork()
    {
        // Handle countdown timer
        if (Object.HasStateAuthority && CountdownTimer.Expired(Runner))
        {
            HandleCountdownExpired();
        }
    }

    void HandleCountdownExpired()
    {
        Debug.Log($"[DEBUG] Countdown expired in state: {CurrentState}, value: {CountdownValue}");

        switch (CurrentState)
        {
            case GameState.GameStart:
                if (CountdownValue > 1)
                {
                    CountdownValue--;
                    CountdownTimer = TickTimer.CreateFromSeconds(Runner, countdownDuration);
                    RPC_UpdateGameStartCountdown(CountdownValue.ToString());
                }
                else
                {
                    RPC_HideGameStartUI();
                    StartNextRound();
                }
                break;

            case GameState.RoundActive:
                if (CountdownValue > 1)
                {
                    CountdownValue--;
                    CountdownTimer = TickTimer.CreateFromSeconds(Runner, countdownDuration);
                    RPC_UpdateRoundCountdown(CountdownValue.ToString());
                }
                else
                {
                    Debug.Log("[DEBUG] Round countdown finished - evaluating round");
                    RPC_HideRoundCountdown();
                    CurrentState = GameState.RoundEnd;
                    OnRoundEnd?.Invoke();
                    EvaluateRound();
                }
                break;
        }
    }

   

    void StartGameCountdown()
    {
        Debug.Log("[DEBUG] Starting game countdown");

        RPC_ShowGameStartUI(true);
        RPC_UpdateGameStatus("Get Ready!");

       

        CountdownValue = 5;
        CountdownTimer = TickTimer.CreateFromSeconds(Runner, countdownDuration);
        RPC_UpdateGameStartCountdown(CountdownValue.ToString());
    }

    void StartNextRound()
    {
        if (CurrentState == GameState.GameEnd || !IsGameActive)
        {
            Debug.LogWarning("[DEBUG] Cannot start round - game ended or not active");
            return;
        }

        CurrentRound++;
        CurrentState = GameState.RoundStart;
        Player1Choice = RPSChoice.None;
        Player2Choice = RPSChoice.None;
        playerChoices.Clear();

        Debug.Log($"[DEBUG] Starting round {CurrentRound}");

        RPC_UpdateRoundUI(CurrentRound);
        OnRoundStart?.Invoke();

        StartRoundCountdown();
    }

    void StartRoundCountdown()
    {
        Debug.Log("[DEBUG] Starting round countdown");

        CurrentState = GameState.RoundActive;
        RPC_ShowRoundCountdown(true);

        CountdownValue = 5;
        CountdownTimer = TickTimer.CreateFromSeconds(Runner, countdownDuration);
        RPC_UpdateRoundCountdown(CountdownValue.ToString());
    }

    public void SubmitChoice(PlayerRef player, RPSChoice choice)
    {
        if (!Object.HasStateAuthority)
        {
            Debug.LogWarning("[DEBUG] Cannot submit choice - no state authority");
            return;
        }

        if (CurrentState != GameState.RoundActive)
        {
            Debug.LogWarning($"[DEBUG] Cannot submit choice - wrong state: {CurrentState}");
            return;
        }

        Debug.Log($"[DEBUG] Player {player.PlayerId} submitted choice: {choice}");

        // Store player choice
        playerChoices[player] = choice;

        // Update networked choices based on player ID
        if (player.PlayerId == 1)
            Player1Choice = choice;
        else if (player.PlayerId == 2)
            Player2Choice = choice;

        Debug.Log($"[DEBUG] Choices received: {playerChoices.Count}/{Runner.ActivePlayers.Count()}");

        // Check if all players have made their choice
        if (playerChoices.Count == Runner.ActivePlayers.Count())
        {
            Debug.Log("[DEBUG] All players have chosen - evaluating immediately");
            // All players have chosen, evaluate immediately
            CountdownTimer = TickTimer.None;
            CurrentState = GameState.RoundEnd;
            OnRoundEnd?.Invoke();
            RPC_HideRoundCountdown();
            EvaluateRound();
        }
    }

    void EvaluateRound()
    {
        if (!Object.HasStateAuthority) return;

        Debug.Log($"[DEBUG] Evaluating round - P1: {Player1Choice}, P2: {Player2Choice}");

        string result = "";
        int winner = 0; // 0 = tie, 1 = player1, 2 = player2

        if (Player1Choice == RPSChoice.None && Player2Choice == RPSChoice.None)
        {
            result = "No one chose! Round replayed!";
            Debug.Log("[DEBUG] No choices made");
        }
        else if (Player1Choice == RPSChoice.None)
        {
            result = "Player 2 wins! Player 1 didn't choose!";
            Player2Score++;
            winner = 2;
            Debug.Log("[DEBUG] Player 2 wins by default");
        }
        else if (Player2Choice == RPSChoice.None)
        {
            result = "Player 1 wins! Player 2 didn't choose!";
            Player1Score++;
            winner = 1;
            Debug.Log("[DEBUG] Player 1 wins by default");
        }
        else
        {
            RPSResult roundResult = DetermineWinner(Player1Choice, Player2Choice);
            Debug.Log($"[DEBUG] Round result: {roundResult}");

            switch (roundResult)
            {
                case RPSResult.PlayerWins: // Player 1 wins
                    result = $"Player 1's {Player1Choice} beats {Player2Choice}!";
                    Player1Score++;
                    winner = 1;
                    break;
                case RPSResult.AIWins: // Player 2 wins
                    result = $"Player 2's {Player2Choice} beats {Player1Choice}!";
                    Player2Score++;
                    winner = 2;
                    break;
                case RPSResult.Tie:
                    result = $"Both chose {Player1Choice}! It's a tie!";
                    break;
            }
        }

        Debug.Log($"[DEBUG] Round result: {result}, Scores - P1: {Player1Score}, P2: {Player2Score}");
        RPC_UpdateRoundResult(result);

        // Check for game end
        if (Player1Score >= winsNeeded || Player2Score >= winsNeeded)
        {
            Debug.Log("[DEBUG] Game ending condition met");
            StartCoroutine(EndGameCoroutine());
        }
        else
        {
            if (CurrentRound <= 5)
            {
                StartCoroutine(NextRoundCoroutine());
            }
            else
            {
                Debug.Log("[DEBUG] Game ending condition met");
                StartCoroutine(EndGameCoroutine());
            }
        }
    }

    System.Collections.IEnumerator NextRoundCoroutine()
    {
        yield return new WaitForSeconds(2f);

        // Reset choices for next round
        ResetPlayerChoices();

        if (Object.HasStateAuthority)
        {
            StartNextRound();
        }
    }

    RPSResult DetermineWinner(RPSChoice player1Choice, RPSChoice player2Choice)
    {
        if (player1Choice == player2Choice) return RPSResult.Tie;

        if ((player1Choice == RPSChoice.Rock && player2Choice == RPSChoice.Scissors) ||
            (player1Choice == RPSChoice.Paper && player2Choice == RPSChoice.Rock) ||
            (player1Choice == RPSChoice.Scissors && player2Choice == RPSChoice.Paper))
        {
            return RPSResult.PlayerWins; // Player 1 wins
        }

        return RPSResult.AIWins; // Player 2 wins
    }

    System.Collections.IEnumerator EndGameCoroutine()
    {
        CurrentState = GameState.GameEnd;
        IsGameActive = false;
        OnGameEnd?.Invoke();

        yield return new WaitForSeconds(0.5f);

        string finalResult = "";
        if (Player1Score > Player2Score)
        {
            finalResult = " PLAYER 1 WINS THE GAME! ";
        }
        else if(Player1Score == Player2Score)
        {
            finalResult = " MATCH TIE! ";
        }
        else
        {
            finalResult = " PLAYER 2 WINS THE GAME! ";
        }
        Debug.Log($"[DEBUG] Game ended: {finalResult}");
        RPC_ShowGameOver(finalResult);
    }

    void ResetPlayerChoices()
    {
        Debug.Log("[DEBUG] Resetting all player choices");

        // Find all fusion players and reset their choices
        var fusionPlayers = FindObjectsOfType<NetworkPlayer>();
        foreach (var player in fusionPlayers)
        {
            player.ResetChoice();
        }
    }

    public bool IsRoundActive()
    {
        bool active = CurrentState == GameState.RoundActive;
        Debug.Log($"[DEBUG] IsRoundActive check: {active} (State: {CurrentState})");
        return active;
    }

    public void RequestRestart()
    {
        Debug.Log("[DEBUG] Restart requested");

        if (Object.HasStateAuthority)
        {
            RestartGame();
        }
    }

    void RestartGame()
    {
        Debug.Log("[DEBUG] Restarting game");

        RPC_HideGameOver();

        Player1Score = 0;
        Player2Score = 0;
        CurrentRound = 0;
        IsGameActive = true;
        CurrentState = GameState.GameStart;

        ResetPlayerChoices();
        StartGameCountdown();
    }

    public void LeaveRoom()
    {
        Debug.Log("[DEBUG] Leaving room from GameManager");
        Runner.Shutdown();
    }

    void UpdateUI()
    {
        if (player1ScoreText != null) player1ScoreText.text = Player1Score.ToString();
        if (player2ScoreText != null) player2ScoreText.text = Player2Score.ToString();

        if (player1NameText != null) player1NameText.text = "Player 1";
        if (player2NameText != null) player2NameText.text = "Player 2";
    }

    public override void Render()
    {
        UpdateUI();
    }

    // RPCs for UI updates
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_ShowGameStartUI(bool show)
    {
        Debug.Log($"[DEBUG] RPC ShowGameStartUI: {show}");
        if (gameStartUI != null) gameStartUI.SetActive(show);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_HideGameStartUI()
    {
        Debug.Log("[DEBUG] RPC HideGameStartUI");
        if (gameStartUI != null) gameStartUI.SetActive(false);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_UpdateGameStatus(string status)
    {
        Debug.Log($"[DEBUG] RPC UpdateGameStatus: {status}");
        if (gameStatusText != null) gameStatusText.text = status;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_UpdateGameStartCountdown(string text)
    {
        Debug.Log($"[DEBUG] RPC UpdateGameStartCountdown: {text}");
        if (gameStartCountdownText != null) gameStartCountdownText.text = text;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_ShowRoundCountdown(bool show)
    {
        Debug.Log($"[DEBUG] RPC ShowRoundCountdown: {show}");
        if (roundCountdownText != null) roundCountdownText.gameObject.SetActive(show);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_HideRoundCountdown()
    {
        Debug.Log("[DEBUG] RPC HideRoundCountdown");
        if (roundCountdownText != null) roundCountdownText.gameObject.SetActive(false);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_UpdateRoundCountdown(string text)
    {
        Debug.Log($"[DEBUG] RPC UpdateRoundCountdown: {text}");
        if (roundCountdownText != null) roundCountdownText.text = text;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_UpdateRoundUI(int round)
    {
        Debug.Log($"[DEBUG] RPC UpdateRoundUI: Round {round}");
        if (gameStatusText != null) gameStatusText.text = $"Round {round}";
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_UpdateRoundResult(string result)
    {
        Debug.Log($"[DEBUG] RPC UpdateRoundResult: {result}");
        if (gameStatusText != null) gameStatusText.text = result;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_ShowGameOver(string result)
    {
        Debug.Log($"[DEBUG] RPC ShowGameOver: {result}");
        if (finalResultText != null) finalResultText.text = result;
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_HideGameOver()
    {
        Debug.Log("[DEBUG] RPC HideGameOver");
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }
}