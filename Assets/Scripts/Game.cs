using UnityEngine;

public class Game : MonoBehaviour
{
    public CanvasGroup canvasGroup;
    public UI UI;
    public Music Music;
    public RoundManager roundManager; // Round / match logic || 라운드 / 경기 로직
    
    private bool IsGameStarted = false;
    private bool IsGameRunning = false;

    public void Start()
    {
        UI.HideGameOverScreen();
        UI.HideHowToPlay();

        if (RoundManager.MatchStarted)
        {
            // Scene reloaded for the next round or a rematch: skip the start screen || 다음 라운드/재경기로 씬이 다시 로드됨: 시작 화면 건너뜀
            CanvasGroupDisplayer.Hide(canvasGroup);
            UI.HideStartScreen();
            IsGameStarted = true;
            IsGameRunning = true;
            Music.PlayGameMusic();
            return;
        }

        CanvasGroupDisplayer.Show(canvasGroup); 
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

        if (roundManager != null)
        {
            roundManager.BeginMatch();
        }
    }

    // Start screen > How To Play button || 시작 화면 > How To Play 버튼
    public void OnHowToPlayButtonClicked()
    {
        UI.ShowHowToPlay();
    }

    // How To Play panel > Back (Menu) button || How To Play 패널 > 뒤로(Menu) 버튼
    public void OnHowToPlayBackClicked()
    {
        UI.HideHowToPlay();
    }

    public void OnPlayAgainButtonClicked()
    {
        UI.HideGameOverScreen();

        if (roundManager != null)
        {
            roundManager.RestartMatch();
        }
        else
        {
            InitializeGame();
        }
    }

    public void OnQuitButtonClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    
    // Called by RoundManager when the match is decided (winner 1 / 2, 0 = draw) || 경기가 끝나면 RoundManager 가 호출 (winner 1 / 2, 0 = 무승부)
    public void OnMatchOver(int winner)
    {
        IsGameRunning = false;
        UI.ShowGameOverScreen(winner);
        Music.PlayMenuMusic();
    }

    public void OnTimerDone()
    {
        IsGameRunning = false;
        UI.ShowGameOverScreen(0);
        Music.PlayMenuMusic();
    }
    
    public void InitializeGame()
    {
        IsGameRunning = true;
        UI.HideStartScreen();
        Music.PlayGameMusic();
    }
}
