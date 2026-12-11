using UnityEngine;

public class Game : MonoBehaviour
{
    public UI UI;
   
    public Music Music;
    public Sounds Sounds;

    public void Start()
    {
        UI.HideGameOverScreen();
        UI.ShowStartScreen();
        Music.PlayMenuMusic();
    }
    
   
    public void OnStartButtonClicked()
    {
        UI.HideStartScreen();
        Sounds.PlayPoopSound();
        Music.PlayGameMusic();
    }

    public void OnPlayAgainButtonClicked()
    {
        InitializeGame();
        Sounds.PlayPoopSound();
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
