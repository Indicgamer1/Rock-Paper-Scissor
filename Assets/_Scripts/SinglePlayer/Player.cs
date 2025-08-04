using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class Player : MonoBehaviour
{
    [Header("UI References")]
    public Button rockButton;
    public Button paperButton;
    public Button scissorsButton;
    public SpriteRenderer choiceSpriteRenderer;
    
    [Header("Button Sprites (Optional)")]
    public Sprite rockSprite;
    public Sprite paperSprite;
    public Sprite scissorsSprite;

    private RPSChoice currentChoice = RPSChoice.None;
    private RPSGameManager gameManager;
    private Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();
        
        gameManager = FindFirstObjectByType<RPSGameManager>();
        
        // Setup button listeners
        rockButton.onClick.AddListener(() => MakeChoice(RPSChoice.Rock));
        paperButton.onClick.AddListener(() => MakeChoice(RPSChoice.Paper));
        scissorsButton.onClick.AddListener(() => MakeChoice(RPSChoice.Scissors));
        
        // Subscribe to game events
        if (gameManager != null)
        {
            gameManager.OnGameStart += OnGameStart;
            gameManager.OnRoundStart += OnRoundStart;
            gameManager.OnRoundEnd += OnRoundEnd;
            gameManager.OnGameEnd += OnGameEnd;
        }
        
        SetButtonsInteractable(false);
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
        SetButtonsInteractable(false);
    }

    void OnRoundStart()
    {
        animator.SetTrigger("ShakeHand");
        ResetChoice();
        SetButtonsInteractable(true);
    }

    void OnRoundEnd()
    {
        UpdateChoiceDisplay();
        SetButtonsInteractable(false);
    }

    void OnGameEnd()
    {
        SetButtonsInteractable(false);
        ResetChoice();
    }

    public void MakeChoice(RPSChoice choice)
    {
        // Only allow choice during active round
        if (gameManager != null && !gameManager.IsRoundActive())
            return;

        currentChoice = choice;
        //UpdateChoiceDisplay();
        UpdateButtonVisuals();

        // Provide feedback that choice was made
        //SetButtonsInteractable(false);
    }

    void UpdateChoiceDisplay()
    {
        // Update text display
        if (choiceSpriteRenderer != null){
            choiceSpriteRenderer.sprite = currentChoice switch
            {
                RPSChoice.Rock => rockSprite,
                RPSChoice.Paper => paperSprite,
                RPSChoice.Scissors => scissorsSprite,
                _ => rockSprite
            };
        }
        
        // Visual feedback on buttons
        //UpdateButtonVisuals();
    }

    void UpdateButtonVisuals()
    {
        // Reset all button colors
        ResetButtonColors();
        
        // Highlight selected choice
        switch (currentChoice)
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

    void SetButtonsInteractable(bool interactable)
    {
        if (rockButton != null) rockButton.interactable = interactable;
        if (paperButton != null) paperButton.interactable = interactable;
        if (scissorsButton != null) scissorsButton.interactable = interactable;
        
        if (!interactable)
        {
            ResetButtonColors();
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
}