using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AI : MonoBehaviour
{
    public SpriteRenderer choiceSpriteRenderer;
    
    [Header("Choice Sprites")]
    public Sprite rockSprite;
    public Sprite paperSprite;
    public Sprite scissorsSprite;
    
    [Header("AI Behavior")]
    [Range(0f, 1f)]
    public float smartPlayChance = 0.3f; // Chance AI will try to counter player's previous choice
    [Range(0f, 1f)]
    public float adaptiveChance = 0.2f; // Chance AI will adapt to player patterns
    
    private RPSChoice currentChoice = RPSChoice.None;
    private RPSGameManager gameManager;
    private Player player;
    
    // AI Memory for strategic play
    private RPSChoice lastPlayerChoice = RPSChoice.None;
    private RPSChoice playerMostUsedChoice = RPSChoice.None;
    private int[] playerChoiceHistory = new int[3]; // Rock, Paper, Scissors count
    
    Animator animator;

    void Start()
    {
        gameManager = FindFirstObjectByType<RPSGameManager>();
        player = FindFirstObjectByType<Player>();
        
        animator = GetComponent<Animator>();
        
        // Subscribe to game events
        if (gameManager != null)
        {
            gameManager.OnGameStart += OnGameStart;
            gameManager.OnRoundStart += OnRoundStart;
            gameManager.OnRoundEnd += OnRoundEnd;
            gameManager.OnGameEnd += OnGameEnd;
        }
        
        UpdateChoiceDisplay();
    }

    void OnDestroy()
    {
        // Unsubscribe from events to prevent memory leaks
        if (gameManager != null)
        {
            gameManager.OnGameStart -= OnGameStart;
            gameManager.OnRoundStart -= OnRoundStart;
            gameManager.OnRoundEnd -= OnRoundEnd;
            gameManager.OnGameEnd -= OnGameEnd;
        }
    }

    void OnGameStart()
    {
        ResetChoice();
        ResetAIMemory();
    }

    void OnRoundStart()
    {
        animator.SetTrigger("ShakeHand");
        ResetChoice();
    }

    void OnRoundEnd()
    {
        UpdateChoiceDisplay();
        
        // Learn from player's choice for next round
        if (player != null)
        {
            RPSChoice playerChoice = player.GetChoice();
            if (playerChoice != RPSChoice.None)
            {
                UpdatePlayerHistory(playerChoice);
                lastPlayerChoice = playerChoice;
            }
        }
    }

    void OnGameEnd()
    {
        ResetChoice();
    }

    public void MakeChoice()
    {
        // AI makes choice at the last second (called from GameManager)
        currentChoice = DetermineAIChoice();
        //UpdateChoiceDisplay();
    }

    RPSChoice DetermineAIChoice()
    {
        float randomValue = Random.Range(0f, 1f);
        
        // Strategic play based on player history
        if (randomValue < smartPlayChance && lastPlayerChoice != RPSChoice.None)
        {
            return GetCounterChoice(lastPlayerChoice);
        }
        
        // Adaptive play based on player's most used choice
        if (randomValue < (smartPlayChance + adaptiveChance) && playerMostUsedChoice != RPSChoice.None)
        {
            return GetCounterChoice(playerMostUsedChoice);
        }
        
        // Random choice (default behavior)
        return GetRandomChoice();
    }

    RPSChoice GetCounterChoice(RPSChoice opponentChoice)
    {
        switch (opponentChoice)
        {
            case RPSChoice.Rock:
                return RPSChoice.Paper;
            case RPSChoice.Paper:
                return RPSChoice.Scissors;
            case RPSChoice.Scissors:
                return RPSChoice.Rock;
            default:
                return GetRandomChoice();
        }
    }

    RPSChoice GetRandomChoice()
    {
        int randomChoice = Random.Range(1, 3);
        return (RPSChoice)randomChoice;
    }

    void UpdatePlayerHistory(RPSChoice playerChoice)
    {
        // Update choice frequency tracking
        switch (playerChoice)
        {
            case RPSChoice.Rock:
                playerChoiceHistory[0]++;
                break;
            case RPSChoice.Paper:
                playerChoiceHistory[1]++;
                break;
            case RPSChoice.Scissors:
                playerChoiceHistory[2]++;
                break;
        }
        
        // Determine most used choice
        int maxIndex = 0;
        for (int i = 1; i < playerChoiceHistory.Length; i++)
        {
            if (playerChoiceHistory[i] > playerChoiceHistory[maxIndex])
            {
                maxIndex = i;
            }
        }
        
        playerMostUsedChoice = (RPSChoice)maxIndex;
    }

    void ResetAIMemory()
    {
        lastPlayerChoice = RPSChoice.None;
        playerMostUsedChoice = RPSChoice.None;
        for (int i = 0; i < playerChoiceHistory.Length; i++)
        {
            playerChoiceHistory[i] = 0;
        }
    }

    void UpdateChoiceDisplay()
    {
        if (choiceSpriteRenderer != null){
            choiceSpriteRenderer.sprite = currentChoice switch
            {
                RPSChoice.Rock => rockSprite,
                RPSChoice.Paper => paperSprite,
                RPSChoice.Scissors => scissorsSprite,
                _ => rockSprite
            };
        }
    }

    public RPSChoice GetChoice()
    {
        return currentChoice;
    }

    public void ResetChoice()
    {
        currentChoice = RPSChoice.None;
        UpdateChoiceDisplay();
    }
    
    [ContextMenu("Get Ai Analysis")]
    public string GetAIAnalysis()
    {
        return $"Player's most used: {playerMostUsedChoice}, Last choice: {lastPlayerChoice}, " +
               $"History: R{playerChoiceHistory[0]} P{playerChoiceHistory[1]} S{playerChoiceHistory[2]}";
    }
}