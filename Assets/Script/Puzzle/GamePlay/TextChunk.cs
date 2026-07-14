using UnityEngine;
using TMPro;
using System.Xml;

/// <summary>
/// 문장의 텍스트 부분(한자, 후리가나, 해석)을 UI에 표시하는 클래스입니다.
/// </summary>
public class TextChunk : MonoBehaviour
{
    // =================================================================================
    // Public Member Variables
    // =================================================================================

    [Tooltip("메인 텍스트 (한자 등)")]
    public TextMeshProUGUI mainText;

    [Tooltip("후리가나 텍스트 (mainText 위에 위치)")]
    public TextMeshProUGUI furiganaText;

    [Tooltip("한국어 해석 텍스트 (mainText 아래에 위치)")]
    public TextMeshProUGUI translationText;

    // =================================================================================
    // Private Member Variables
    // =================================================================================

    // (없음)

    // =================================================================================
    // Unity Event Functions
    // =================================================================================

    // (없음)

    // =================================================================================
    // Public Methods
    // =================================================================================

    /// <summary>
    /// 텍스트 데이터를 받아 UI 컴포넌트에 설정합니다.
    /// </summary>
    /// <param name="main">표시할 메인 텍스트</param>
    /// <param name="furigana">후리가나 (없으면 빈 문자열)</param>
    /// <param name="translation">해석 (없으면 빈 문자열)</param>
    public void SetData(string main, string furigana, string translation)
    {
        if (mainText != null)
        {
            mainText.text = main;
            // 내용에 맞춰 크기 조절
            mainText.rectTransform.sizeDelta = new Vector2(mainText.preferredWidth, mainText.preferredHeight);
        }

        bool hasFurigana = !string.IsNullOrEmpty(furigana);
        if (furiganaText != null)
        {
            furiganaText.text = furigana;
        }

        bool hasTranslation = !string.IsNullOrEmpty(translation);
        if (translationText != null)
        {
            translationText.text = translation;
        }
    }

    // =================================================================================
    // Private Methods
    // =================================================================================

    // (없음)

    // =================================================================================
    // Coroutines
    // =================================================================================

    // (없음)
}