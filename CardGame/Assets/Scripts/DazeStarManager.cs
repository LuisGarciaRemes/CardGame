using UnityEngine;

public class DazeStarManager : MonoBehaviour
{
    [SerializeField] private GameObject[] stars;
    [SerializeField] private float[] alpha;
    [SerializeField] private float xRadius;
    [SerializeField] private float yRadius;
    [SerializeField] private float speed;
    [SerializeField] private float rotSpeed;

    private RectTransform[] m_starRects;

    private void Start()
    {
        m_starRects = new RectTransform[stars.Length];

        for (int i = 0; i < stars.Length; i++)
        {
            m_starRects[i] = stars[i].GetComponent<RectTransform>();
            m_starRects[i].localRotation = Quaternion.Euler(0.0f, 0.0f, Random.Range(0.0f, 360.0f));
        }
    }

    void Update()
    {
        for (int i = 0; i < stars.Length; i++)
        {
            float angle = alpha[i];
            m_starRects[i].anchoredPosition = new Vector2(xRadius * Mathf.Cos(angle), yRadius * Mathf.Sin(angle));
            m_starRects[i].Rotate(0.0f, 0.0f, rotSpeed * 60.0f * Time.deltaTime);
            alpha[i] += Time.deltaTime * speed;

            if (alpha[i] >= Mathf.PI * 2.0f)
                alpha[i] -= Mathf.PI * 2.0f;
        }
    }
}
