using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 하나의 대화 시퀀스(여러 줄의 대사 모음)를 저장하는 에셋입니다.
/// 특정 시설(Facility) 및 특정 상황(Situation)과 연결됩니다.
/// </summary>
[CreateAssetMenu(fileName = "NewStory", menuName = "Dialogue/Story Data")]
public class StoryData : ScriptableObject
{
    // =================================================================================
    // Public Member Variables (공개 멤버 변수)
    // =================================================================================

    [Header("Basic Info")]
    /// <summary>
    /// 이 대화 에셋을 식별하는 고유 ID입니다. (예: Gas_01)
    /// </summary>
    [Tooltip("이 대화의 고유 ID입니다.")]
    public string storyID;

    /// <summary>
    /// 이 대화가 발생하거나 연관된 시설의 타입입니다.
    /// </summary>
    [Tooltip("이 대화가 속한 시설 타입입니다.")]
    public FacilityType facilityType;

    /// <summary>
    /// [NEW] 이 대화가 발생할 구체적인 상황 태그입니다.
    /// (예: "Intro_LackOil", "Intro_Thirst", "Outro_Normal", "Outro_Perfect")
    /// </summary>
    [Tooltip("이 대화가 발생할 구체적인 상황입니다. (빈칸이면 해당 시설의 일반 대화로 취급)")]
    public string situation;

    [Header("Dialogues")]
    /// <summary>
    /// 순차적으로 출력될 대사 데이터들의 리스트입니다.
    /// </summary>
    [Tooltip("순차적으로 출력될 대사 목록입니다.")]
    public List<StoryDialogueData> dialogues = new List<StoryDialogueData>();
}