using UnityEngine;

// Round shields: rounds won fill green from the inner shield, rounds lost fill cracked red from the outer one
// || 라운드 방패: 이긴 라운드는 안쪽 방패부터 초록, 진 라운드는 바깥쪽 방패부터 금 간 빨강으로 채움
public class RoundCounterUI : MonoBehaviour
{
    public RoundManager roundManager;
    public int player = 1;              // 1 or 2 || 1 또는 2
    public GameObject[] winMarks;       // green fill per shield, [0] = inner || 방패별 초록 채움, [0] = 안쪽
    public GameObject[] lossMarks;      // cracked red fill per shield || 방패별 금 간 빨강 채움

    void Start()
    {
        if (roundManager != null)
        {
            roundManager.OnWinsChanged += Refresh;
        }
        Refresh();
    }

    void OnDestroy()
    {
        if (roundManager != null)
        {
            roundManager.OnWinsChanged -= Refresh;
        }
    }

    void Refresh()
    {
        int slots = winMarks.Length;
        int wins = RoundManager.GetWins(player);
        int losses = RoundManager.GetWins(player == 1 ? 2 : 1);

        // Wins take priority when the shields run out || 방패가 모자라면 승리를 먼저 표시
        int green = Mathf.Min(wins, slots);
        int red = Mathf.Min(losses, slots - green);

        for (int i = 0; i < slots; i++)
        {
            if (winMarks[i] != null) winMarks[i].SetActive(i < green);
            if (i < lossMarks.Length && lossMarks[i] != null) lossMarks[i].SetActive(i >= slots - red);
        }
    }
}
