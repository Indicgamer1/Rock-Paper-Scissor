using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum RPSChoice
{
    Rock,
    Paper,
    Scissors,
    None
}

public enum GameState
{
    WaitingForPlayers,  // Add this new state
    GameStart,
    RoundStart,
    RoundActive,
    RoundEnd,
    GameEnd
}

public class RPSGameManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject gameStartUI;
    public TextMeshProUGUI gameStartCountdownText;
    public TextMeshProUGUI roundCountdownText;
    public TextMeshProUGUI gameStatusText;
    public TextMeshProUGUI playerScoreText;
    public TextMeshProUGUI aiScoreText;
    public GameObject gameOverPanel;
    public TextMeshProUGUI finalResultText;
    public Button restartButton;
    [Header("Game Settings")]
    public float countdownDuration = 1f;
    public int maxRounds = 5;
    public int winsNeeded = 3;

    [Header("Player References")]
    public Player player;
    public AI ai;

    // Game State
    private int playerScore = 0;
    private int aiScore = 0;
    private int currentRound = 0;
    private GameState currentState;

    // Events
    public System.Action OnGameStart;
    public System.Action OnRoundStart;
    public System.Action OnRoundEnd;
    public System.Action OnGameEnd;

    void Start()
    {
        restartButton.onClick.AddListener(RestartGame);
        InitializeGame();
    }

    void InitializeGame()
    {
        if(gameOverPanel != null)gameOverPanel.SetActive(false);
        
        // Clear countdown texts
        gameStartCountdownText.text = "";
        roundCountdownText.text = "";
        
        StartGame();
    }

    public void StartGame()
    {
        currentState = GameState.GameStart;
        playerScore = 0;
        aiScore = 0;
        currentRound = 0;
        
        UpdateUI();
        StartCoroutine(GameStartCountdown());
    }

    IEnumerator GameStartCountdown()
    {
        gameStartUI.SetActive(true);
        gameStatusText.text = "Get Ready!";
        
        OnGameStart?.Invoke();
        
        // Game start countdown
        for (int i = 3; i >= 1; i--)
        {
            gameStartCountdownText.text = i.ToString();
            yield return new WaitForSeconds(countdownDuration);
        }

        gameStartUI.SetActive(false);
        
        StartNextRound();
    }

    void StartNextRound()
    {
        if (currentState == GameState.GameEnd) return;
        
        currentRound++;
        currentState = GameState.RoundStart;
        
        UpdateUI();
        gameStatusText.text = $"Round {currentRound}";
        
        OnRoundStart?.Invoke();
        
        StartCoroutine(RoundCountdown());
    }

    IEnumerator RoundCountdown()
    {
        currentState = GameState.RoundActive;
        
        roundCountdownText.gameObject.SetActive(true);
        // Round countdown
        for (int i = 3; i >= 1; i--)
        {
            roundCountdownText.text = i.ToString();
            
            yield return new WaitForSeconds(countdownDuration);
            
            if (i == 1)
            {
                ai.MakeChoice();
            }
        }
        
        roundCountdownText.gameObject.SetActive(false);
        currentState = GameState.RoundEnd;

        OnRoundEnd?.Invoke();
        
        yield return new WaitForSeconds(0.5f);

        EvaluateRound();
    }

    void EvaluateRound()
    {
        RPSChoice playerChoice = player.GetChoice();
        RPSChoice aiChoice = ai.GetChoice();
        
        string result = "";
        
        // Check if anyone didn't choose
        if (playerChoice == RPSChoice.None && aiChoice == RPSChoice.None)
        {
            result = "No one chose! Round replayed!";
            // Don't increment scores, play another round
        }
        else if (playerChoice == RPSChoice.None)
        {
            result = "You didn't choose! AI wins the round!";
            aiScore++;
        }
        else if (aiChoice == RPSChoice.None)
        {
            result = "AI didn't choose! You win the round!";
            playerScore++;
        }
        else
        {
            // Both players chose, determine winner
            RPSResult roundResult = DetermineWinner(playerChoice, aiChoice);
            
            switch (roundResult)
            {
                case RPSResult.PlayerWins:
                    result = $"Your {playerChoice} beats {aiChoice}! You win!";
                    playerScore++;
                    break;
                case RPSResult.AIWins:
                    result = $"{aiChoice} beats your {playerChoice}! AI wins!";
                    aiScore++;
                    break;
                case RPSResult.Tie:
                    result = $"Both chose {playerChoice}! It's a tie!";
                    break;
            }
        }
        
        Debug.Log(result);
        
        UpdateUI();
        
        // Check for game end conditions
        if (playerScore >= winsNeeded || aiScore >= winsNeeded)
        {
            StartCoroutine(EndGame());
        }
        else
        {
            // Continue to next round after showing result
            StartCoroutine(NextRoundDelay());
        }
    }

    IEnumerator NextRoundDelay()
    {
        yield return new WaitForSeconds(2f);
        
        // Reset choices for next round
        player.ResetChoice();
        ai.ResetChoice();
        
        StartNextRound();
    }

    RPSResult DetermineWinner(RPSChoice playerChoice, RPSChoice aiChoice)
    {
        if (playerChoice == aiChoice) return RPSResult.Tie;
        
        if ((playerChoice == RPSChoice.Rock && aiChoice == RPSChoice.Scissors) ||
            (playerChoice == RPSChoice.Paper && aiChoice == RPSChoice.Rock) ||
            (playerChoice == RPSChoice.Scissors && aiChoice == RPSChoice.Paper))
        {
            return RPSResult.PlayerWins;
        }
        
        return RPSResult.AIWins;
    }

    IEnumerator EndGame()
    {
        currentState = GameState.GameEnd;
        OnGameEnd?.Invoke();
        
        yield return new WaitForSeconds(0.5f);
        
        string finalResult = "";
        if (playerScore > aiScore)
        {
            finalResult = "🎉 Player WON THE GAME! 🎉";
        }
        else
        {
            finalResult = "💀 AI WON THE GAME! 💀";
        }
        
        Debug.Log(finalResult);
        
        gameOverPanel.SetActive(true);
    }

    void UpdateUI()
    {
        playerScoreText.text = playerScore.ToString();
        aiScoreText.text = aiScore.ToString();
    }

    public bool IsRoundActive()
    {
        return currentState == GameState.RoundActive;
    }

    public void RestartGame()
    {
        gameOverPanel.SetActive(false);
        gameStartCountdownText.text = "";
        roundCountdownText.text = "";
        
        // Reset player and AI choices
        player.ResetChoice();
        ai.ResetChoice();
        StartGame();
    }
}

public enum RPSResult
{
    PlayerWins,
    AIWins,
    Tie
}