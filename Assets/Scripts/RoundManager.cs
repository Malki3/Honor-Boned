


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
    public float roundTransitionDuration = 8.5f;

    [Header("UI")]
    public TMP_Text timerText;
    public TMP_Text winnerText;

    // These survive scene reloads.
    private static int currentRound = 1;
    private static int firstRoundWinner = 0;

    private float timeRemaining;

    private bool roundActive = false;
    private bool matchOver = false;

    private string pendingMatchResult;

    void Start()
    {
        player1.OnDied += Player1Died;
        player2.OnDied += Player2Died;

        if (winnerText != null)
        {
            winnerText.text = "";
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
            EndMatch("Match Draw!", false);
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
                EndMatch("Player " + winner + " Wins the Match!", deathAnimation);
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
            EndMatch("Player " + winner + " Wins the Match!", deathAnimation);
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

    void EndMatch(string result, bool deathAnimation)
    {
        matchOver = true;
        roundActive = false;

        SetPlayerControls(false);

        pendingMatchResult = result;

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

    // Call this when starting a completely new match.
    public static void ResetMatchProgress()
    {
        currentRound = 1;
        firstRoundWinner = 0;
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



