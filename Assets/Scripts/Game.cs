using UnityEngine;

public class Game : MonoBehaviour
{
    public CanvasGroup canvasGroup;
    private bool IsGameStarted = false;
    public UI UI;
    public Music Music;
    public Sounds Sounds;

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
        UI.HideStartScreen();
        Music.PlayGameMusic();
    }

    public void OnPlayAgainButtonClicked()
    {
        InitializeGame();
        UI.HideGameOverScreen();
    }
    
    public void OnTimerDone()
    {
        UI.ShowGameOverScreen();
        Music.PlayMenuMusic();
    }
    
    public void InitializeGame()
    {
        UI.HideStartScreen();
        Music.PlayGameMusic();
    }
}
