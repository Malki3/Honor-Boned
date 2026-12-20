using TMPro;
using UnityEngine;

public class UI : MonoBehaviour
{
    public CanvasGroup StartScreenCanvasGroup;
    
    // Winner panels: P1 = Knight, P2 = Skeleton || 승리 패널: P1 = 기사, P2 = 해골
    public CanvasGroup Player1WinnerCanvasGroup;
    public CanvasGroup Player2WinnerCanvasGroup;
    public GameObject Player1WinnerArt; // Hidden on a draw || 무승부일 땐 숨김

    // How To Play panel, opened from the start screen || 시작 화면에서 여는 How To Play 패널
    public CanvasGroup HowToPlayCanvasGroup;

    public void HideStartScreen()
    {
        CanvasGroupDisplayer.Hide(StartScreenCanvasGroup);
    }
    
    public void ShowStartScreen()
    {
        CanvasGroupDisplayer.Show(StartScreenCanvasGroup);
    }
    
    public void ShowHowToPlay()
    {
        if (HowToPlayCanvasGroup != null) CanvasGroupDisplayer.Show(HowToPlayCanvasGroup);
    }

    public void HideHowToPlay()
    {
        if (HowToPlayCanvasGroup != null) CanvasGroupDisplayer.Hide(HowToPlayCanvasGroup);
    }

    public void HideGameOverScreen()
    {
        CanvasGroupDisplayer.Hide(Player1WinnerCanvasGroup);
        CanvasGroupDisplayer.Hide(Player2WinnerCanvasGroup);
    }
    
    // winner: 1 = Player 1, 2 = Player 2, 0 = draw (Player 1 panel without the winner art) || winner: 1 = 플레이어1, 2 = 플레이어2, 0 = 무승부 (승리 그림 없는 플레이어1 패널)
    public void ShowGameOverScreen(int winner)
    {
        HideGameOverScreen();

        if (winner == 2)
        {
            CanvasGroupDisplayer.Show(Player2WinnerCanvasGroup);
            return;
        }

        if (Player1WinnerArt != null)
        {
            Player1WinnerArt.SetActive(winner == 1);
        }
        CanvasGroupDisplayer.Show(Player1WinnerCanvasGroup);
    }
}
