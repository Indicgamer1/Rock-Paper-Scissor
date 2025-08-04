using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LocalPlayerInput : MonoBehaviour
{
    [Header("UI References")]
    public Button rockButton;
    public Button paperButton;
    public Button scissorsButton;

    [Header("Debug Info")]
    public TextMeshProUGUI debugText; // Optional debug text to show input status

    private NetworkPlayer localNetworkPlayer;
    private bool isSetupComplete = false;

    // Event to notify when a choice is made
    public System.Action<RPSChoice> OnChoiceMade;

    void Start()
    {
        Debug.Log("[DEBUG] LocalPlayerInput Start");
        SetupButtons();
        SetButtonsInteractable(false);

        // Try to find local player immediately
        FindLocalPlayer();

        // If not found, retry periodically
        if (localNetworkPlayer == null)
        {
            InvokeRepeating(nameof(FindLocalPlayer), 0.5f, 0.5f);
        }
    }

    public void FindLocalPlayer()
    {
        if (isSetupComplete) return;

        // Find the local NetworkPlayer
        var players = FindObjectsOfType<NetworkPlayer>();
        Debug.Log($"[DEBUG] Found {players.Length} NetworkPlayer objects");

        foreach (var player in players)
        {
            // Check if the NetworkObject exists and is properly initialized
            if (player.Object != null && player.Object.IsValid)
            {
                Debug.Log($"[DEBUG] Checking player - PlayerID: {player.PlayerID}, HasInputAuthority: {player.Object.HasInputAuthority}, InputAuthority: {player.Object.InputAuthority}");

                if (player.Object.HasInputAuthority)
                {
                    localNetworkPlayer = player;
                    Debug.Log($"[DEBUG] Local player found! PlayerID: {player.PlayerID}");

                    // Setup game manager events
                    SetupGameManagerEvents();
                    isSetupComplete = true;

                    // Stop looking for player
                    CancelInvoke(nameof(FindLocalPlayer));

                    UpdateDebugInfo();

                    // Check if game is already in progress and enable buttons if needed
                    CheckGameStateAndUpdateButtons();
                    return;
                }
            }
            else
            {
                Debug.Log($"[DEBUG] Player object invalid or null - Object: {player.Object}, IsValid: {player.Object?.IsValid}");
            }
        }

        if (localNetworkPlayer == null)
        {
            Debug.LogWarning("[DEBUG] Local NetworkPlayer not found yet");
        }
    }

    void CheckGameStateAndUpdateButtons()
    {
        var gameManager = FindFirstObjectByType<NetworkGameManager>();
        if (gameManager != null)
        {
            Debug.Log($"[DEBUG] Checking game state - IsRoundActive: {gameManager.IsRoundActive()}");

            if (gameManager.IsRoundActive())
            {
                Debug.Log("[DEBUG] Game is already active, enabling buttons");
                SetButtonsInteractable(true);
                UpdateDebugInfo("Round is active - Make your choice!");
            }
        }
    }

    void SetupGameManagerEvents()
    {
        // Subscribe to game events from NetworkGameManager
        var gameManager = FindFirstObjectByType<NetworkGameManager>();
        if (gameManager != null)
        {
            Debug.Log("[DEBUG] Subscribing to GameManager events");
            gameManager.OnGameStart += OnGameStart;
            gameManager.OnRoundStart += OnRoundStart;
            gameManager.OnRoundEnd += OnRoundEnd;
            gameManager.OnGameEnd += OnGameEnd;
        }
        else
        {
            Debug.LogError("[DEBUG] NetworkGameManager not found for event subscription");
        }
    }

    void OnDestroy()
    {
        // Unsubscribe from game events
        var gameManager = FindFirstObjectByType<NetworkGameManager>();
        if (gameManager != null)
        {
            gameManager.OnGameStart -= OnGameStart;
            gameManager.OnRoundStart -= OnRoundStart;
            gameManager.OnRoundEnd -= OnRoundEnd;
            gameManager.OnGameEnd -= OnGameEnd;
        }
    }

    void SetupButtons()
    {
        Debug.Log("[DEBUG] Setting up input buttons");

        if (rockButton != null)
        {
            rockButton.onClick.AddListener(() => MakeChoice(RPSChoice.Rock));
            Debug.Log("[DEBUG] Rock button listener added");
        }
        else Debug.LogError("[DEBUG] Rock button is null!");

        if (paperButton != null)
        {
            paperButton.onClick.AddListener(() => MakeChoice(RPSChoice.Paper));
            Debug.Log("[DEBUG] Paper button listener added");
        }
        else Debug.LogError("[DEBUG] Paper button is null!");

        if (scissorsButton != null)
        {
            scissorsButton.onClick.AddListener(() => MakeChoice(RPSChoice.Scissors));
            Debug.Log("[DEBUG] Scissors button listener added");
        }
        else Debug.LogError("[DEBUG] Scissors button is null!");
    }

    void MakeChoice(RPSChoice choice)
    {
        Debug.Log($"[DEBUG] Button pressed: {choice}");

        if (localNetworkPlayer == null)
        {
            Debug.LogError("[DEBUG] Cannot make choice - local player not found");
            UpdateDebugInfo("Local player not found!");
            return;
        }

        var gameManager = FindFirstObjectByType<NetworkGameManager>();
        if (gameManager != null && !gameManager.IsRoundActive())
        {
            Debug.LogWarning("[DEBUG] Cannot make choice - round not active");
            UpdateDebugInfo("Round not active!");
            return;
        }

        Debug.Log($"[DEBUG] Making choice: {choice}");
        UpdateDebugInfo($"Choice made: {choice}");

        // Notify the NetworkPlayer of the choice
        OnChoiceMade?.Invoke(choice);

        // Update button visuals
        UpdateButtonVisuals(choice);

        // Disable buttons after choice is made
        SetButtonsInteractable(false);
    }

    void UpdateButtonVisuals(RPSChoice choice)
    {
        ResetButtonColors();

        switch (choice)
        {
            case RPSChoice.Rock:
                SetButtonColor(rockButton, Color.green);
                break;
            case RPSChoice.Paper:
                SetButtonColor(paperButton, Color.green);
                break;
            case RPSChoice.Scissors:
                SetButtonColor(scissorsButton, Color.green);
                break;
        }
    }

    void ResetButtonColors()
    {
        SetButtonColor(rockButton, Color.white);
        SetButtonColor(paperButton, Color.white);
        SetButtonColor(scissorsButton, Color.white);
    }

    void SetButtonColor(Button button, Color color)
    {
        if (button != null)
        {
            ColorBlock cb = button.colors;
            cb.normalColor = color;
            cb.selectedColor = color;
            button.colors = cb;
        }
    }

    void UpdateDebugInfo(string info = null)
    {
        if (debugText != null)
        {
            if (info != null)
            {
                debugText.text = info;
            }
            else
            {
                debugText.text = $"Local Player: {(localNetworkPlayer != null ? "Found" : "Not Found")}\n" +
                               $"Setup Complete: {isSetupComplete}";
            }
        }
    }

    void OnGameStart()
    {
        Debug.Log("[DEBUG] LocalPlayerInput - Game Start");
        SetButtonsInteractable(false);
        UpdateDebugInfo("Game Started");
    }

    void OnRoundStart()
    {
        Debug.Log($"[DEBUG] LocalPlayerInput - Round Start - Local player found: {localNetworkPlayer != null}");

        if (localNetworkPlayer == null)
        {
            Debug.LogWarning("[DEBUG] Local player not found during OnRoundStart, trying to find again");
            FindLocalPlayer();
        }

        if (localNetworkPlayer != null)
        {
            Debug.Log("[DEBUG] Enabling buttons for round start");
            SetButtonsInteractable(true);
            UpdateDebugInfo("Round Started - Make your choice!");
        }
        else
        {
            Debug.LogError("[DEBUG] Still cannot find local player - buttons will remain disabled");
            UpdateDebugInfo("ERROR: Local player not found!");
        }
    }

    // Also improve the SetButtonsInteractable method with more detailed logging:
    void SetButtonsInteractable(bool interactable)
    {
        Debug.Log($"[DEBUG] Setting buttons interactable: {interactable}");
        Debug.Log($"[DEBUG] Button states - Rock: {rockButton != null}, Paper: {paperButton != null}, Scissors: {scissorsButton != null}");

        if (rockButton != null)
        {
            rockButton.interactable = interactable;
            Debug.Log($"[DEBUG] Rock button set to: {rockButton.interactable}");
        }
        if (paperButton != null)
        {
            paperButton.interactable = interactable;
            Debug.Log($"[DEBUG] Paper button set to: {paperButton.interactable}");
        }
        if (scissorsButton != null)
        {
            scissorsButton.interactable = interactable;
            Debug.Log($"[DEBUG] Scissors button set to: {scissorsButton.interactable}");
        }

        if (!interactable)
        {
            ResetButtonColors();
        }

        UpdateDebugInfo($"Buttons active: {interactable}");
    }


    void OnRoundEnd()
    {
        Debug.Log("[DEBUG] LocalPlayerInput - Round End");
        SetButtonsInteractable(false);
        UpdateDebugInfo("Round Ended");
    }

    void OnGameEnd()
    {
        Debug.Log("[DEBUG] LocalPlayerInput - Game End");
        SetButtonsInteractable(false);
        UpdateDebugInfo("Game Ended");
    }
}