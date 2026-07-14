using System;
using UnityEngine;

/// <summary>
/// 시설 내에서 출력되는 개별 대사 한 줄에 대한 정보를 담는 데이터 구조체입니다.
/// 인스펙터에서 직렬화되어 StoryData 내에서 배열로 관리됩니다.
/// </summary>
[Serializable]
public class StoryDialogueData
{
    // =================================================================================
    // Public Member Variables (공개 멤버 변수)
    // =================================================================================

    /// <summary>
    /// 현재 대사를 말하는 화자의 이름입니다. (예: 건축가, 조수, 플레이어 등)
    /// </summary>
    [Tooltip("현재 대사를 말하는 화자의 이름입니다. (예: 건축가, 플레이어 등)")]
    public string speakerName;

    /// <summary>
    /// 화자가 말하는 실제 대사 내용입니다.
    /// 인스펙터에서 3~5줄의 텍스트 박스로 표시되어 긴 문장도 편집하기 쉽습니다.
    /// </summary>
    [Tooltip("화자가 말하는 실제 대사 내용입니다. 3~5줄의 텍스트 박스로 표시됩니다.")]
    [TextArea(3, 5)]
    public string sentence;

    /// <summary>
    /// 대화 UI 왼쪽에 표시될 화자의 얼굴 이미지(스프라이트)입니다.
    /// </summary>
    [Tooltip("화자의 얼굴 이미지 또는 아이콘입니다. 대화 UI에 표시됩니다.")]
    public Sprite speakerSprite;
}