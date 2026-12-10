using System;
using UnityEngine;
using UnityEngine.UI;

public class SelectHeightAndSideUI : MonoBehaviour
{
    [SerializeField] private Toggle m_leftToggle;
    [SerializeField] private Toggle m_rightToggle;
    [SerializeField] private Toggle m_lowToggle;
    [SerializeField] private Toggle m_highToggle;
    [SerializeField] private Button m_confirmButton;

    private Action<CardHeight, CardSide> m_onConfirmed;

    private void Start()
    {
        m_confirmButton?.onClick.AddListener(OnConfirmButtonClicked);
    }

    private void OnConfirmButtonClicked()
    {
        if (!m_leftToggle.isOn && !m_rightToggle.isOn)
        {
            Debug.LogWarning("Please select a side (left or right).");
            return;
        }

        if (!m_lowToggle.isOn && !m_highToggle.isOn)
        {
            Debug.LogWarning("Please select a height (low or high).");
            return;
        }

        CardSide side = m_leftToggle.isOn ? CardSide.Left : CardSide.Right;
        CardHeight height = m_highToggle.isOn ? CardHeight.High : CardHeight.Low;

        Action<CardHeight, CardSide> callback = m_onConfirmed;
        m_onConfirmed = null;
        Hide();
        callback?.Invoke(height, side);
    }

    public void DisplayUI(Action<CardHeight, CardSide> onConfirmed)
    {
        m_onConfirmed = onConfirmed;
        m_leftToggle.isOn = false;
        m_rightToggle.isOn = false;
        m_lowToggle.isOn = false;
        m_highToggle.isOn = false;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        m_onConfirmed = null;
        gameObject.SetActive(false);
    }
}
