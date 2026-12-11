using System.Collections;
using UnityEngine;

public class LowHealthBackground : MonoBehaviour
{
    public SpriteRenderer LowHealthSpriteRenderer;
    public Sprite LowHealthGreen;
    public Sprite LowHealthYellow;
    public Sprite LowHealthRed;
    
    public void ShowLowHealthGreen()
    {
        LowHealthSpriteRenderer.sprite = LowHealthGreen;
        StartCoroutine(FadeDown());
    }
    
    public void ShowLowHealthYellow()
    {
        LowHealthSpriteRenderer.sprite = LowHealthYellow;
        StartCoroutine(FadeDown());
    }
    
    public void ShowLowHealthRed()
    {
        LowHealthSpriteRenderer.sprite = LowHealthRed;
        StartCoroutine(FadeDown());
    }

    IEnumerator FadeDown()
    {
        int alpha = 255;
        
        while (LowHealthSpriteRenderer.color.a > 0)
        {
            LowHealthSpriteRenderer.color = new Color(LowHealthSpriteRenderer.color.r,
                LowHealthSpriteRenderer.color.g, LowHealthSpriteRenderer.color.b, alpha);
            alpha = alpha - 5;
            yield return new WaitForEndOfFrame();
        }
        
        LowHealthSpriteRenderer.color = new Color(LowHealthSpriteRenderer.color.r,
            LowHealthSpriteRenderer.color.g, LowHealthSpriteRenderer.color.b, 0);
    }
}
