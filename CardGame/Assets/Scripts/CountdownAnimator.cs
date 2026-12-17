using System.Collections;
using System.Runtime.Serialization.Formatters;
using TMPro;
using UnityEngine;

public class CountdownAnimator : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI m_text;
    [SerializeField] float m_startingSize = 72;
    [SerializeField] float m_endingSize = 144;
    private const string k_KO = "KO";
    private const string k_TKO = "TKO";
    Coroutine countdown = null;
    Coroutine textAnim = null;
    private bool m_isPlaying = false;

    public bool IsPlaying => m_isPlaying;

    void Start()
    {
        if (!m_isPlaying)
            Reset();
    }

    public void PlayCountdown(int seconds)
    {
        CancelCountdown();
        CancelTextAnim();
        m_isPlaying = true;
        gameObject.SetActive(true);
        countdown = StartCoroutine(CountdownRoutine(seconds));
    }

    public void PlayTKO()
    {
        CancelCountdown();
        CancelTextAnim();
        m_isPlaying = true;
        gameObject.SetActive(true);
        m_text.text = k_TKO;
        countdown = StartCoroutine(TKORoutine());
    }

    public void Reset()
    {
        m_isPlaying = false;
        CancelCountdown();
        CancelTextAnim();
        gameObject.SetActive(false);
        m_text.text = "1";
        m_text.fontSize = m_startingSize;
    }

    IEnumerator CountdownRoutine(int time)
    {
        int tick = 1;
        while (tick < time + 1)
        {
            CancelTextAnim();
            m_text.text = tick.ToString();
            textAnim = StartCoroutine(AnimateTextRoutine());
            if(MusicManager.m_instance != null)
                MusicManager.m_instance.PlayCountdown(tick - 1);
            yield return new WaitForSecondsRealtime(1);
            tick++;
        }

        if (time >= 10)
        {
            CancelTextAnim();
            m_text.text = k_KO;
            if(MusicManager.m_instance != null)
                MusicManager.m_instance.PlayKO();
            textAnim = StartCoroutine(AnimateTextRoutine());
            yield return textAnim;
            m_isPlaying = false;
            countdown = null;
        }
        else
        {
            Reset();
        }
    }

    IEnumerator TKORoutine()
    {
        if(MusicManager.m_instance != null)
            MusicManager.m_instance.PlayTKO();
        textAnim = StartCoroutine(AnimateTextRoutine());
        yield return textAnim;
        m_isPlaying = false;
        countdown = null;
    }


    IEnumerator AnimateTextRoutine()
    {
        float elapsed = 0f;
        m_text.fontSize = m_startingSize;

        while (elapsed < 1f)
        {
            elapsed += Time.deltaTime;
            m_text.fontSize = Mathf.Lerp(m_startingSize, m_endingSize, elapsed / 1f);
            yield return null;
        }

        m_text.fontSize = m_endingSize;
    }

    private void CancelTextAnim()
    {
        if (textAnim != null)
        {
            StopCoroutine(textAnim);
            textAnim = null;
        }
    }

    private void CancelCountdown()
    {
        if (countdown != null)
        {
            StopCoroutine(countdown);
            countdown = null;
        }
    }
}
