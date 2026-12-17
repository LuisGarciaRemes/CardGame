using UnityEngine;

public class BellAnimator : MonoBehaviour
{
    [SerializeField] private float m_rotationSpeed = 100f;
    [SerializeField] private float m_rotationAngle = 30f;
    [SerializeField] private float m_rotationDuration = 1f;

    private float m_timer = 0f;
    private Vector3 m_target = Vector3.forward;
    private bool m_isPlaying = false;

    public bool IsPlaying => m_isPlaying;

    void Start()
    {
        if (!m_isPlaying)
            Reset();
    }

    public void Reset()
    {
        m_isPlaying = false;
        gameObject.SetActive(false);
        m_timer = m_rotationDuration;
        transform.localRotation = Quaternion.identity;
        m_target = Vector3.forward;
    }

    public void PlayAnimation()
    {
        m_isPlaying = true;
        m_timer = m_rotationDuration;
        transform.localRotation = Quaternion.identity;
        m_target = Vector3.forward;
        gameObject.SetActive(true);
        if (MusicManager.m_instance != null)
            MusicManager.m_instance.PlayBell();
    }

    public void Update()
    {
        if (!m_isPlaying)
            return;

        transform.Rotate(m_target, m_rotationSpeed * Time.deltaTime);

        float angle = Mathf.DeltaAngle(0f, transform.localEulerAngles.z);
        if (angle >= m_rotationAngle)
        {
            m_target = Vector3.back;
        }
        else if (angle <= -m_rotationAngle)
        {
            m_target = Vector3.forward;
        }

        if (m_timer <= 0f)
        {
            Reset();
        }
        else
        {
            m_timer -= Time.deltaTime;
        }
    }
}
