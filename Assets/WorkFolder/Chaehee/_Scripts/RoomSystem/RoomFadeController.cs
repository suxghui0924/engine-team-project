using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class RoomFadeController : MonoBehaviour
{
    [SerializeField] private Image fadeImage;
    [SerializeField, Min(0.5f)] private float fadeDuration;
    private Tween fadeTween;


    public IEnumerator FadeToBlack()
    {
        yield return FadeTo(1f);
    }

    public IEnumerator FadeFromBlack()
    {
        yield return FadeTo(0f);
    }


    private IEnumerator FadeTo(float targetAlpha) 
    {
        if (fadeImage == null) yield break;

        fadeTween?.Kill(); 

        fadeTween = fadeImage.DOFade(targetAlpha, fadeDuration)
            .SetEase(Ease.Linear)
            .SetUpdate(true);
        
        yield return fadeTween.WaitForCompletion();
    }

    private void OnDestroy()
    {
        fadeTween?.Kill();
    }
    
}
