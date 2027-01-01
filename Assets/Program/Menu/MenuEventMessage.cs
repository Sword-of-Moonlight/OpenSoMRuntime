using TMPro;
using UnityEngine;

public class MenuEventMessage : MenuBase
{
    [SerializeField] TextMeshProUGUI textField;

    public override void Initialize()
    {
        base.Initialize();
    }

    public override void Open()
    {
        GameManager.Instance.Pause(this);

        base.Open();
    }

    public override void Close()
    {
        GameManager.Instance.Resume(this);

        base.Close();
    }

    public void SetText(string text) =>
        textField.SetText(text);
}
