using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using System;

public abstract class MenuWidget : Selectable, ISubmitHandler, IPointerClickHandler
{
    [field: Header("Configuration (MenuWidget)")]
    [field: SerializeField] protected string LocalisationKey { get; private set; }

    [field: Header("References (MenuWidget, Internal)")]
    [field: SerializeField] protected SoMMenuAssets SomMenuAssets { get; private set; }

    /// <summary>
    /// Selectable Implementation.<br/>
    /// Called when the object is selected in the event system
    /// </summary>
    public override void OnSelect(BaseEventData eventData) =>
        base.OnSelect(eventData);

    /// <summary>
    /// Selectable Implementation.<br/>
    /// Called when the object is unselected in the event system
    /// </summary>
    public override void OnDeselect(BaseEventData eventData) =>
        base.OnDeselect(eventData);

    /// <summary>
    /// ISubmitHandler Implementation.<br/>
    /// </summary>
    public virtual void OnSubmit(BaseEventData eventData)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// IPointerClickHandler Implementation.<br/>
    /// </summary>
    public virtual void OnPointerClick(PointerEventData eventData)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// MonoBehaviour Implementation.<br/>
    /// Initial Widget State.
    /// </summary>

    protected override void OnEnable()
    {
        // Apply skinning to the widget.
        Skin();
        Localise();

        base.OnEnable();
    }

    /// <summary>
    /// Applies menu assets skin to widget.  If somMenuAssets is null, then no skinning should be applied.
    /// </summary>
    protected abstract void Skin();

    /// <summary>
    /// Applies localisation to the widget.
    /// </summary>
    protected virtual void Localise()
    {

    }
}
