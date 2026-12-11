using System.Collections.Generic;
using UnityEngine;

public class BackgroundRandomizer : MonoBehaviour
{
    public List<Sprite> Backgrounds;
    public SpriteRenderer BackgroundRenderer;

    public void SetRandomBackground()
    {
        int backgroundIndex = Random.Range(0, Backgrounds.Count);
        BackgroundRenderer.sprite = Backgrounds[backgroundIndex];
    }
}
