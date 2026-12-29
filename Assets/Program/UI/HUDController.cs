using UnityEngine;
using UnityEngine.UI;

using System.Collections.Generic;

using TMPro;
using DG.Tweening;

public class HUDController : MonoBehaviour
{
    [Header("Configuration (Message Queue)")]
    [SerializeField] float messageQueueAnimTimeIn   = 0.5F;
    [SerializeField] float messageQueueAnimTimeOut  = 0.5F;
    [SerializeField] float messageQueueAnimTimeHold = 1F;

    MessageQueueState messageQueueState = MessageQueueState.NoMessage;
    Queue<string> messageQueue = new Queue<string>();

    [Header("References (External)")]
    [SerializeField] SoMMenuAssets menuAssets;

    [Header("References (Internal)")]
    [SerializeField] GameObject compassBase;
    [SerializeField] Image compassFrameImage;
    [SerializeField] Image compassArrowImage;

    [SerializeField] GameObject statusBase;
    [SerializeField] Image statusPoisonImage;
    [SerializeField] Image statusParalyzeImage;
    [SerializeField] Image statusBlindImage;
    [SerializeField] Image statusCurseImage;
    [SerializeField] Image statusSlowImage;

    [SerializeField] GameObject gaugeBase;
    [SerializeField] Image gaugeFrameImage;
    [SerializeField] Image gaugePowerBarImage;
    [SerializeField] Image gaugeFocusBarImage;
    [SerializeField] Image[] gaugeHPTickerImages;
    [SerializeField] Image[] gaugeMPTicketImages;

    [SerializeField] TextMeshProUGUI notificationMessageField;


    /// <summary>
    /// Enable the HUD
    /// </summary>
    public void Enable()
    {
        gameObject.SetActive(true);
    }

    /// <summary>
    /// Disable the HUD
    /// </summary>
    public void Disable()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Queue a message for display
    /// </summary>
    public void QueueMessage(string messageText) =>
        messageQueue.Enqueue(messageText);

    /// <summary>
    /// MonoBehaviour Implementation.<br/>
    /// </summary>
    void Awake()
    {
        // Compass Set up
        compassBase.SetActive(GameManager.Instance.ProjectData.defaultCompassType != 0);

        if (compassBase.activeInHierarchy)
        {
            compassFrameImage.sprite = menuAssets.CompassFrameSprite;
            compassArrowImage.sprite = menuAssets.CompassArrowSprite;
        }


        // Status Set up
        statusBase.SetActive(true); // No option for this - but we should add one...

        if (statusBase.activeInHierarchy)
        {
            statusPoisonImage.sprite   = menuAssets.StatusPoisonSprite;
            statusParalyzeImage.sprite = menuAssets.StatusParalyzeSprite;
            statusBlindImage.sprite    = menuAssets.StatusBlindSprite;
            statusCurseImage.sprite    = menuAssets.StatusCurseSprite;
            statusSlowImage.sprite     = menuAssets.StatusSlowSprite;
        }


        // Gauge Set up
        gaugeBase.SetActive(GameManager.Instance.ProjectData.defaultGaugeType != 0);

        if (gaugeBase.activeInHierarchy)
        {
            gaugeFrameImage.sprite    = menuAssets.GaugeFrameSprite;
            gaugePowerBarImage.sprite = menuAssets.GaugePowerBarSprite;
            gaugeFocusBarImage.sprite = menuAssets.GaugeFocusBarSprite;

            SetTickerNumber(gaugeHPTickerImages, 50);
            SetTickerNumber(gaugeMPTicketImages, 30);
        }
    }

    /// <summary>
    /// MonoBehaviour Implementation.<br/>
    /// </summary>
    void FixedUpdate()
    {
        /**
         * Message Queue
        **/
        switch (messageQueueState)
        {
            case MessageQueueState.NoMessage:
                if (messageQueue.Count > 0)
                {
                    // Dequeue a message for display
                    notificationMessageField.text = messageQueue.Dequeue();

                    // Set initial field state
                    notificationMessageField.color = new Color(1F, 1F, 1F, 0F);

                    // Set state to fade in...
                    messageQueueState = MessageQueueState.FadeIn;
                }
                break;

            case MessageQueueState.FadeIn:
                notificationMessageField.DOFade(1F, messageQueueAnimTimeIn).OnComplete(() => messageQueueState = MessageQueueState.Hold);
                messageQueueState = MessageQueueState.FadeInWait;
                break;

            case MessageQueueState.Hold:
                DOVirtual.DelayedCall(messageQueueAnimTimeHold, () => messageQueueState = MessageQueueState.FadeOut);
                messageQueueState = MessageQueueState.HoldWait;
                break;

            case MessageQueueState.FadeOut:
                notificationMessageField.DOFade(0F, messageQueueAnimTimeOut).OnComplete(() => messageQueueState = MessageQueueState.NoMessage);
                messageQueueState = MessageQueueState.FadeOutWait;
                break;    
        }

        /**
         * Bar Pulsing (broken...)
        **/
        float pulseBaseTime = ((Time.time * 4F) % (2F * Mathf.PI));
        float pulsePowerMod = 0F;
        float pulseFocusMod = (Mathf.PI * 0.5F);

        gaugePowerBarImage.color = new Color(1, 1, 1, 0.375F + (Mathf.Cos(pulseBaseTime + pulsePowerMod) * 0.625F));
        gaugeFocusBarImage.color = new Color(1, 1, 1, 0.375F + (Mathf.Cos(pulseBaseTime + pulseFocusMod) * 0.625F));
    }

    void SetTickerNumber(Image[] images, int number)
    {
        // Seperate number into H, T and O
        int H = (number / 100);
        int T = (number / 10) % 10;
        int U = (number % 10);

        // Set images...
        images[0].sprite = menuAssets.GaugeNumberSprites[H];
        images[1].sprite = menuAssets.GaugeNumberSprites[T];
        images[2].sprite = menuAssets.GaugeNumberSprites[U];
    }
}
