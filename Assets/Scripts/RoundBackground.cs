using UnityEngine;

// Picks this round's map. The scene reloads every round, so reading the round number in Awake is enough. || 이번 라운드의 맵을 고름. 씬이 라운드마다 다시 로드되므로 Awake 에서 라운드 번호만 읽으면 됨.
// Round 1 = Dungeon, 2 = Castle, 3 = Forest (set in the Inspector, index 0 = round 1). || 1라운드 = 던전, 2라운드 = 캐슬, 3라운드 = 숲 (인스펙터에서 설정, 0번 = 1라운드).
public class RoundBackground : MonoBehaviour
{
    [Tooltip("Renderer that shows the map || 맵을 보여주는 렌더러")]
    public SpriteRenderer target;

    [Tooltip("Map per round: index 0 = round 1, 1 = round 2, 2 = round 3 || 라운드별 맵: 0번 = 1라운드, 1번 = 2라운드, 2번 = 3라운드")]
    public Sprite[] roundMaps;

    void Awake()
    {
        Apply();
    }

    public void Apply()
    {
        if (target == null || roundMaps == null || roundMaps.Length == 0)
        {
            return;
        }

        // More rounds than maps: keep the last map || 맵보다 라운드가 많으면 마지막 맵 유지
        int index = Mathf.Clamp(RoundManager.CurrentRound - 1, 0, roundMaps.Length - 1);

        if (roundMaps[index] != null)
        {
            target.sprite = roundMaps[index];
        }
    }
}
