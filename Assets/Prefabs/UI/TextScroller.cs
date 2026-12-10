using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class TextScroller : NetworkBehaviour
{
    public GameObject PanelContainenr;
    public RectTransform textRectA;
    public RectTransform textRectB;
    public float scrollSpeed = 100f; // Pixels per second

    private float textWidth;
    private float canvasWidth;

    public override void OnNetworkSpawn()
    {
        if (!IsServer) { return; }
        AbilitySpawner.Instance.OnMaterializeAbility += PresentText;

    }



    public override void OnNetworkDespawn()
    {
        if (!IsServer) { return; }
        AbilitySpawner.Instance.OnMaterializeAbility -= PresentText;
    }

    private void PresentText(Transform transform, float warningDuration)
    {
        if (!IsServer) { return; }
        // 1. Get the dynamic dimensions
        canvasWidth = this.gameObject.GetComponent<RectTransform>().rect.width;

        PanelContainenr.SetActive(true);
        // 1. Get the dynamic dimensions
        canvasWidth = this.gameObject.GetComponent<RectTransform>().rect.width;
        textWidth = this.gameObject.GetComponent<RectTransform>().rect.width;

        textRectA.parent.gameObject.SetActive(true);
        textRectA.anchoredPosition = new Vector2(textWidth, 0);

        textRectB.parent.gameObject.SetActive(true);
        textRectB.anchoredPosition = new Vector2(textWidth, 0);

        // Calculate dynamic duration based on speed so it stays consistent
        float duration = textWidth / scrollSpeed;


        //  offset by its current position
        textRectA.DOAnchorPosX(0, warningDuration / 1.2f)
           .SetEase(Ease.Linear)
           .SetLoops(-1, LoopType.Incremental)
           .OnStepComplete(() => ResetTextAnchors(textRectA, textWidth));

        textRectB.DOAnchorPosX(0, warningDuration / 1.2f)
            .SetEase(Ease.Linear)
            .SetLoops(-1, LoopType.Incremental)
            .OnStepComplete(() => ResetTextAnchors(textRectB, textWidth));
    }

    public void ResetTextAnchors(RectTransform textTransform, float textWidth)
    {
        // Turn of parent to avoid weird glitching where it randomly starts on and off on the side wasting resources silently. 
        textTransform.anchoredPosition = new Vector2(textWidth + (textWidth/2), 0);
      //  textTransform.parent.gameObject.SetActive(false);
    }
    private void OnDisable()
    {
       
    }
}
