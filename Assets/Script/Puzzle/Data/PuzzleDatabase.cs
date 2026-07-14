using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 특정 시설 타입과 그곳에서 발생할 수 있는 대화(Dialogue) 목록을 연결하는 클래스입니다.
/// </summary>
[System.Serializable]
public class FacilityDialogueSet
{
    [Tooltip("연결할 시설 타입 (예: 주유소, 편의점 등)")]
    public FacilityType facilityType;

    [Tooltip("해당 시설에서 등장할 수 있는 대화(Dialogue) 세트 목록입니다.")]
    public List<DialogueData> dialogues;
}

/// <summary>
/// 게임 내 모든 대화 데이터를 시설 종류별로 관리하고 제공하는 메인 데이터베이스입니다.
/// </summary>
[CreateAssetMenu(fileName = "PuzzleDatabase", menuName = "Puzzle/Puzzle Database")]
public class PuzzleDatabase : ScriptableObject
{
    // =================================================================================
    // Public Member Variables
    // =================================================================================

    [Header("대화 데이터베이스")]
    [Tooltip("시설 타입별로 정리된 대화 세트 리스트입니다.")]
    public List<FacilityDialogueSet> facilityDialogueSets;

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
    /// 요청한 시설 타입에 해당하는 대화 세트 중 하나를 무작위로 선택하여 반환합니다.
    /// </summary>
    /// <param name="type">시설 타입 (주유소, 식당 등)</param>
    /// <returns>선택된 DialogueData (없으면 null)</returns>
    public DialogueData GetRandomDialogue(FacilityType type)
    {
        // 시설 타입에 맞는 데이터 세트를 찾습니다.
        var set = facilityDialogueSets.Find(s => s.facilityType == type);

        // 데이터가 존재하면 그중 하나를 랜덤으로 반환합니다.
        if (set != null && set.dialogues != null && set.dialogues.Count > 0)
        {
            return set.dialogues[Random.Range(0, set.dialogues.Count)];
        }

        Debug.LogWarning($"[PuzzleDatabase] {type}에 해당하는 DialogueData가 없습니다!");
        return null;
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