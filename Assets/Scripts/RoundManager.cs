


using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class RoundManager : MonoBehaviour
{
    [Header("Players")]
    public PlayerHealth player1;
    public PlayerHealth player2;

    public PlayerInputHandler player1Input;
    public PlayerInputHandler player2Input;

    [Header("Round Settings")]
    public float roundDuration = 120f;

    [Header("Round Transition")]
    public float roundTransitionDuration = 7.5f;

    [Header("UI")]
    public TMP_Text timerText;
    public TMP_Text winnerText;
    public Game game; // Start screen / winner panels / music || 시작 화면 / 승리 패널 / 음악

    // True once Play was pressed; survives scene reloads so later rounds skip the start screen || Play 를 한 번 누르면 true, 씬이 다시 로드돼도 유지돼서 다음 라운드엔 시작 화면을 건너뜀
    public static bool MatchStarted = false;

    // These survive scene reloads.
    private static int currentRound = 1;
    private static int firstRoundWinner = 0;

    // Rounds won this match (survive scene reloads) || 이번 경기에서 이긴 라운드 수 (씬 재로드에도 유지)
    private static int player1Wins = 0;
    private static int player2Wins = 0;

    // Fired when a round winner is decided (round shields listen to this) || 라운드 승자가 정해지면 알림 (라운드 방패가 받음)
    public event System.Action OnWinsChanged;

    // Read-only access for the demo director || 데모 감독용 읽기 전용 접근
    public static int CurrentRound { get { return currentRound; } }
    public bool IsRoundActive { get { return roundActive; } }

    public static int GetWins(int player)
    {
        return player == 1 ? player1Wins : player2Wins;
    }

    private float timeRemaining;

    private bool roundActive = false;
    private bool matchOver = false;

    private string pendingMatchResult;
    private int pendingMatchWinner; // 0 = draw || 0 = 무승부

    void Start()
    {
        player1.OnDied += Player1Died;
        player2.OnDied += Player2Died;

        if (winnerText != null)
        {
            winnerText.text = "";
        }

        if (!MatchStarted)
        {
            // Waiting at the start screen: freeze players and show the full timer || 시작 화면 대기 중: 플레이어 정지, 타이머는 가득 찬 상태로 표시
            roundActive = false;
            timeRemaining = roundDuration;
            SetPlayerControls(false);
            UpdateTimerUI();
            return;
        }

        StartRound();
    }

    void Update()
    {
        if (!roundActive || matchOver)
        {
            return;
        }

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0)
        {
            timeRemaining = 0;
            TimerExpired();
        }

        UpdateTimerUI();
    }

    // Called by the Play button on the start screen || 시작 화면의 Play 버튼이 호출
    public void BeginMatch()
    {
        MatchStarted = true;
        StartRound();
    }

    // Called by Play Again on the winner screen: new match, scene reloads without the start screen || 승리 화면의 Play Again 이 호출: 새 경기, 시작 화면 없이 씬 다시 로드
    public void RestartMatch()
    {
        ResetMatchProgress();
        ReloadScene();
    }

    void StartRound()
    {
        roundActive = true;
        timeRemaining = roundDuration;

        player1.ResetHealth();
        player2.ResetHealth();

        SetPlayerControls(true);

        UpdateTimerUI();

        Debug.Log("Round " + currentRound + " Started!");
    }

    void Player1Died()
    {
        if (!roundActive || matchOver)
        {
            return;
        }

        EndRound(2, true);
    }

    void Player2Died()
    {
        if (!roundActive || matchOver)
        {
            return;
        }

        EndRound(1, true);
    }

    void TimerExpired()
    {
        if (!roundActive || matchOver)
        {
            return;
        }

        if (player1.CurrentHealth > player2.CurrentHealth)
        {
            EndRound(1, false);
        }
        else if (player2.CurrentHealth > player1.CurrentHealth)
        {
            EndRound(2, false);
        }
        else
        {
            EndMatch("Match Draw!", 0, false);
        }
    }

    void EndRound(int winner, bool deathAnimation)
    {
        if (!roundActive || matchOver)
        {
            return;
        }

        roundActive = false;

        SetPlayerControls(false);

        Debug.Log("Player " + winner + " Wins Round " + currentRound);

        if (winner == 1) player1Wins++;
        else if (winner == 2) player2Wins++;
        if (OnWinsChanged != null)
        {
            OnWinsChanged();
        }

        // ROUND 1
        if (currentRound == 1)
        {
            firstRoundWinner = winner;
            currentRound = 2;

            ReloadAfterRound(deathAnimation);
        }

        // ROUND 2
        else if (currentRound == 2)
        {
            if (winner == firstRoundWinner)
            {
                EndMatch("Player " + winner + " Wins the Match!", winner, deathAnimation);
            }
            else
            {
                currentRound = 3;
                ReloadAfterRound(deathAnimation);
            }
        }

        // ROUND 3
        else
        {
            EndMatch("Player " + winner + " Wins the Match!", winner, deathAnimation);
        }
    }

    void ReloadAfterRound(bool deathAnimation)
    {
        float delay = deathAnimation ? roundTransitionDuration : 0f;

        Debug.Log("Reloading scene in " + delay + " seconds.");

        Invoke(nameof(ReloadScene), delay);
    }

    void ReloadScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void EndMatch(string result, int winner, bool deathAnimation)
    {
        matchOver = true;
        roundActive = false;

        SetPlayerControls(false);

        pendingMatchResult = result;
        pendingMatchWinner = winner;

        if (deathAnimation)
        {
            Invoke(nameof(ShowMatchResult), roundTransitionDuration);
        }
        else
        {
            ShowMatchResult();
        }
    }

    void ShowMatchResult()
    {
        if (winnerText != null)
        {
            winnerText.text = pendingMatchResult;
        }

        Debug.Log(pendingMatchResult);

        if (game != null)
        {
            game.OnMatchOver(pendingMatchWinner);
        }
    }

    void SetPlayerControls(bool enabled)
    {
        if (player1Input != null)
        {
            player1Input.SetControlsEnabled(enabled);
        }

        if (player2Input != null)
        {
            player2Input.SetControlsEnabled(enabled);
        }
    }

    void UpdateTimerUI()
    {
        if (timerText == null)
        {
            return;
        }

        int minutes = Mathf.FloorToInt(timeRemaining / 60);
        int seconds = Mathf.FloorToInt(timeRemaining % 60);

        timerText.text = minutes.ToString("00") + ":" +
                         seconds.ToString("00");
    }

    // Runs at the start of every Play session. Needed because Domain Reload is off in Enter Play Mode Settings, so static values would carry over from the last session.
    // || 플레이를 누를 때마다 실행. 프로젝트 설정에서 도메인 리로드가 꺼져 있어서, 안 하면 static 값이 지난 플레이 세션에서 그대로 넘어옴
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticsOnPlay()
    {
        MatchStarted = false;
        ResetMatchProgress();
    }

    // Call this when starting a completely new match.
    public static void ResetMatchProgress()
    {
        currentRound = 1;
        firstRoundWinner = 0;
        player1Wins = 0;
        player2Wins = 0;
    }

    void OnDestroy()
    {
        CancelInvoke();

        if (player1 != null)
        {
            player1.OnDied -= Player1Died;
        }

        if (player2 != null)
        {
            player2.OnDied -= Player2Died;
        }
    }
}



