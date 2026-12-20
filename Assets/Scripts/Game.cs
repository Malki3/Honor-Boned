using UnityEngine;

public class Game : MonoBehaviour
{
    public CanvasGroup canvasGroup;
    public UI UI;
    public Music Music;
    
    private bool IsGameStarted = false;
    private bool IsGameRunning = false;

    public void Start()
    {
        CanvasGroupDisplayer.Show(canvasGroup); 
        UI.HideGameOverScreen();
        UI.ShowStartScreen();
        Music.PlayMenuMusic();
    }
   
    public void OnStartButtonClicked()
    {
        CanvasGroupDisplayer.Hide(canvasGroup);
        IsGameStarted = true;
        IsGameRunning = true;
        UI.HideStartScreen();
        Music.PlayGameMusic();
    }

    public void OnPlayAgainButtonClicked()
    {
        UI.HideGameOverScreen();
        InitializeGame();
    }
    
    public void OnTimerDone()
    {
        IsGameRunning = false;
        UI.ShowGameOverScreen();
        Music.PlayMenuMusic();
    }
    
    public void InitializeGame()
    {
        IsGameRunning = true;
        UI.HideStartScreen();
        Music.PlayGameMusic();
    }
}
