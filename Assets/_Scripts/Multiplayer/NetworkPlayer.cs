using Fusion;
using TMPro;
using UnityEngine;

public struct RPSNetworkInputData : INetworkInput
{
    public RPSChoice choiceInput;
    public bool choiceMade;
    public NetworkButtons buttons; 

    // Constructor for easy creation
    public RPSNetworkInputData(RPSChoice choice, bool made)
    {
        choiceInput = choice;
        choiceMade = made;
        buttons = default;
    }
}
public class NetworkPlayer : NetworkBehaviour
{
    [Header("Display References")]
    public SpriteRenderer choiceSpriteRenderer;
    public SpriteRenderer playerSpriteRenderer; // Add this for different player appearances

    [Header("Button Sprites")]
    public Sprite rockSprite;
    public Sprite paperSprite;
    public Sprite scissorsSprite;

    [Header("Player Visual Settings")]
    public Color player1Color = Color.blue;
    public Color player2Color = Color.red;

    [Networked] public RPSChoice CurrentChoice { get; set; }
    [Networked] public bool HasMadeChoice { get; set; }
    [Networked] public int PlayerID { get; set; }
    [Networked] public bool IsHost { get; set; }

    private NetworkGameManager gameManager;
    private FusionNetworkManager fusionManager;
    private Animator animator;
    private bool isLocalPlayer;
    private RPSChoice pendingChoice = RPSChoice.None;
    private bool pendingChoiceMade = false;

    public override void Spawned()
    {
        Debug.Log($"[DEBUG] NetworkPlayer spawned. InputAuthority: {Object.InputAuthority.PlayerId}, HasInputAuthority: {Object.HasInputAuthority}, IsValid: {Object.IsValid}");

        animator = GetComponent<Animator>();

        // Wait a frame to ensure network object is fully initialized
        StartCoroutine(InitializeAfterSpawn());
    }

    private System.Collections.IEnumerator InitializeAfterSpawn()
    {
        // Wait for network object to be fully ready
        yield return new WaitForEndOfFrame();

        // Double-check authority after initialization
        isLocalPlayer = Object.HasInputAuthority;

        Debug.Log($"[DEBUG] Player initialization complete - IsLocal: {isLocalPlayer}, PlayerID: {PlayerID}, InputAuthority: {Object.InputAuthority.PlayerId}");

        gameManager = FindFirstObjectByType<NetworkGameManager>();
        fusionManager = FindFirstObjectByType<FusionNetworkManager>();

        if (gameManager == null)
        {
            Debug.LogError("[DEBUG] NetworkGameManager not found!");
        }

        if (fusionManager == null)
        {
            Debug.LogError("[DEBUG] FusionNetworkManager not found!");
        }

        // Subscribe to game events
        if (gameManager != null)
        {
            gameManager.OnGameStart += OnGameStart;
            gameManager.OnRoundStart += OnRoundStart;
            gameManager.OnRoundEnd += OnRoundEnd;
            gameManager.OnGameEnd += OnGameEnd;
        }

        // Subscribe to LocalPlayerInput for local player only
        if (isLocalPlayer)
        {
            Debug.Log("[DEBUG] Setting up local player input");

            // Use a coroutine to find LocalPlayerInput as it might not be ready yet
            StartCoroutine(FindAndConnectLocalInput());
        }

        //UpdateVisualAppearance();
        UpdateChoiceDisplay();
    }

    private System.Collections.IEnumerator FindAndConnectLocalInput()
    {
        LocalPlayerInput localInput = null;
        int attempts = 0;
        const int maxAttempts = 10;

        while (localInput == null && attempts < maxAttempts)
        {
            localInput = FindFirstObjectByType<LocalPlayerInput>();
            if (localInput == null)
            {
                Debug.Log($"[DEBUG] LocalPlayerInput not found, attempt {attempts + 1}/{maxAttempts}");
                yield return new WaitForSeconds(0.1f);
                attempts++;
            }
        }

        if (localInput != null)
        {
            localInput.OnChoiceMade += MakeChoice;
            Debug.Log("[DEBUG] LocalPlayerInput connected successfully");

            // Notify LocalPlayerInput that we're ready
            localInput.GetComponent<LocalPlayerInput>().FindLocalPlayer();
        }
        else
        {
            Debug.LogError("[DEBUG] LocalPlayerInput not found after multiple attempts!");
        }
    }

    void OnDestroy()
    {
        Debug.Log($"[DEBUG] NetworkPlayer destroyed. PlayerID: {PlayerID}");

        // Unsubscribe from game events
        if (gameManager != null)
        {
            gameManager.OnGameStart -= OnGameStart;
            gameManager.OnRoundStart -= OnRoundStart;
            gameManager.OnRoundEnd -= OnRoundEnd;
            gameManager.OnGameEnd -= OnGameEnd;
        }

        // Unsubscribe from LocalPlayerInput
        if (isLocalPlayer)
        {
            var localInput = FindFirstObjectByType<LocalPlayerInput>();
            if (localInput != null)
            {
                localInput.OnChoiceMade -= MakeChoice;
            }
        }
    }

    public void SetPlayerProperties(int playerId, bool isHostPlayer)
    {
        if (Object.HasStateAuthority)
        {
            PlayerID = playerId;
            IsHost = isHostPlayer;
            Debug.Log($"[DEBUG] Player properties set - ID: {playerId}, IsHost: {isHostPlayer}");
            
        }
    }

    void UpdateVisualAppearance()
    {

        Debug.Log("UpdateVisualAppearance");
        // Set different sprites and colors for different players
        if (playerSpriteRenderer != null)
        {
            if (PlayerID == 1)
            {
                playerSpriteRenderer.color = player1Color;
            }
            else
            {
                playerSpriteRenderer.color = player2Color;
            }
        }

        // Flip sprite for player 2 if needed
        if (PlayerID == 1)
        {
            transform.localScale = new Vector3(-1, 1, 1);
            transform.localPosition = new Vector3(0,-7,0);
        }
        else
        {
            transform.localScale = new Vector3(1, -1, 1);
            transform.localPosition = new Vector3(0, 7, 0);
        }
    }

    void OnGameStart()
    {
        Debug.Log($"[DEBUG] Game start - Player {PlayerID}");
        ResetChoice();
        UpdateVisualAppearance();
    }

    void OnRoundStart()
    {
        Debug.Log($"[DEBUG] Round start - Player {PlayerID}, IsLocal: {isLocalPlayer}");

        if (animator != null)
        {
            animator.SetTrigger("ShakeHand");
        }
        ResetChoice();

    }

    void OnRoundEnd()
    {
        Debug.Log($"[DEBUG] Round end - Player {PlayerID}, Choice: {CurrentChoice}");
        UpdateChoiceDisplay();
    }

    void OnGameEnd()
    {
        Debug.Log($"[DEBUG] Game end - Player {PlayerID}");
        ResetChoice();
    }

    public void MakeChoice(RPSChoice choice)
    {
        Debug.Log($"[DEBUG] Player {PlayerID} making choice: {choice}, IsLocal: {isLocalPlayer}, IsRoundActive: {gameManager?.IsRoundActive()}");

        // Only allow choice during active round
        if (gameManager != null && !gameManager.IsRoundActive())
        {
            Debug.LogWarning($"[DEBUG] Choice rejected - round not active");
            return;
        }

        // Only allow local player to make choices
        if (!isLocalPlayer)
        {
            Debug.LogWarning($"[DEBUG] Choice rejected - not local player");
            return;
        }

        // Store choice for next network update
        pendingChoice = choice;
        pendingChoiceMade = true;

        Debug.Log($"[DEBUG] Choice stored: {choice} for player {PlayerID}");

        // NEW API: Send input to FusionNetworkManager
        if (fusionManager != null)
        {
            RPSNetworkInputData inputData = new RPSNetworkInputData(choice, true);
            fusionManager.SetInputData(inputData);
            Debug.Log($"[DEBUG] Input sent to FusionNetworkManager: {choice}");
        }
        else
        {
            Debug.LogError("[DEBUG] FusionNetworkManager not found - cannot send input!");
        }
    }

    public override void FixedUpdateNetwork()
    {
        //Debug.Log($"[DEBUG] FixedUpdateNetwork - Player {PlayerID}, HasInputAuthority: {Object.HasInputAuthority}");

        // NEW API: Handle networked input for choice making
        if (GetInput<RPSNetworkInputData>(out var input))
        {
           // Debug.Log($"[DEBUG] GetInput SUCCESS (New API) - Choice: {input.choiceInput}, Made: {input.choiceMade}, HasMadeChoice: {HasMadeChoice}");

            if (input.choiceMade && !HasMadeChoice)
            {
                Debug.Log($"[DEBUG] Processing networked choice: {input.choiceInput} for player {PlayerID}");

                CurrentChoice = input.choiceInput;
                HasMadeChoice = true;

                // Submit choice to game manager (only server processes this)
                if (gameManager != null)
                {
                    Debug.Log($"[DEBUG] Submitting choice to GameManager: Player {Object.InputAuthority.PlayerId}, Choice: {input.choiceInput}");
                    gameManager.SubmitChoice(Object.InputAuthority, input.choiceInput);
                }
                else
                {
                    Debug.LogError("[DEBUG] GameManager is null - cannot submit choice!");
                }
            }
        }
        else
        {
            Debug.LogWarning($"[DEBUG] GetInput FAILED (New API) for player {PlayerID}");
        }
    }

    public RPSNetworkInputData GetNetworkInput()
    {
        if (pendingChoiceMade)
        {
            RPSNetworkInputData input = new RPSNetworkInputData(pendingChoice, true);
            Debug.Log($"[DEBUG] GetNetworkInput - Player {PlayerID} sending choice: {pendingChoice}");

            // Reset pending input
            pendingChoiceMade = false;
            pendingChoice = RPSChoice.None;

            return input;
        }
        else
        {
           // Debug.Log($"[DEBUG] GetNetworkInput - Player {PlayerID} no pending input");
            return new RPSNetworkInputData(RPSChoice.None, false);
        }
    }

    void UpdateChoiceDisplay()
    {
        // Update sprite display based on current networked choice
        if (choiceSpriteRenderer != null)
        {
            choiceSpriteRenderer.sprite = CurrentChoice switch
            {
                RPSChoice.Rock => rockSprite,
                RPSChoice.Paper => paperSprite,
                RPSChoice.Scissors => scissorsSprite,
                _=> rockSprite
            };

            // Hide sprite if no choice made
          //  choiceSpriteRenderer.gameObject.SetActive(CurrentChoice != RPSChoice.None);
        }
    }

    public RPSChoice GetChoice()
    {
        return CurrentChoice;
    }

    public void ResetChoice()
    {
        Debug.Log($"[DEBUG] Resetting choice for player {PlayerID}");

        if (Object.HasStateAuthority)
        {
            CurrentChoice = RPSChoice.None;
            HasMadeChoice = false;
        }

        // Also reset pending choices for local player
        if (isLocalPlayer)
        {
            pendingChoice = RPSChoice.None;
            pendingChoiceMade = false;
        }

        UpdateChoiceDisplay();
    }
}