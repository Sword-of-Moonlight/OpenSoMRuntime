using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MenuWidgetTitle : MenuWidget
{
    [field: Header("References (MenuWidgetTitle, Internal)")]
    [field: SerializeField] public Image BackgroundImage { get; private set; }
    [field: SerializeField] public Image BorderImage { get; private set; }
    [field: SerializeField] public Image ThumbImage { get; private set; }
    [field: SerializeField] public TextMeshProUGUI TextField { get; private set; }

    /// <summary>
    /// MonoBehaviour Implementation.<br/>
    /// Initial Widget State.
    /// </summary>

    protected override void OnEnable()
    {
        // We don't want this to be interactable (and hopefully, not selectable)
        interactable = false;

        base.OnEnable();
    }

    protected override void Skin()
    {
        // First make sure menu assets are not null
        if (SomMenuAssets == null)
            return;

        // Background
        if (BackgroundImage != null && SomMenuAssets.FrameBackgroundInactive != null)
            BackgroundImage.sprite = SomMenuAssets.FrameBackgroundInactive;

        // Frame
        if (BorderImage != null && SomMenuAssets.FrameBorderSprite != null)
            BorderImage.sprite = SomMenuAssets.FrameBorderSprite;

        // Thumb
        if (ThumbImage != null && SomMenuAssets.FrameThumbSprite != null)
            ThumbImage.sprite = SomMenuAssets.FrameThumbSprite;
    }
}
