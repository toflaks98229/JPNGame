using UnityEngine;
using System.Collections.Generic;
using System.Linq; // Linq 사용

/// <summary>
/// 시설 타입(Key)과 해당 시설의 일반 대화 목록(Value)을 연결하기 위한 헬퍼 클래스입니다.
/// </summary>
[System.Serializable]
public class StoryDialogueSet
{
    public FacilityType facilityType;
    public List<StoryData> stories;
}

/// <summary>
/// 게임 내 모든 일반 대화(Story) 데이터를 중앙에서 관리하는 데이터베이스 에셋입니다.
/// </summary>
[CreateAssetMenu(fileName = "StoryDatabase", menuName = "Dialogue/Story Database")]
public class StoryDatabase : ScriptableObject
{
    // =================================================================================
    // Public Member Variables (공개 멤버 변수)
    // =================================================================================

    [Header("대화 데이터베이스")]
    public List<StoryDialogueSet> storySets = new List<StoryDialogueSet>();

    // =================================================================================
    // Public Methods (공개 메서드)
    // =================================================================================

    /// <summary>
    /// 시설 타입에 해당하는 대화 중 하나를 랜덤으로 반환합니다. (기존 메서드 유지)
    /// </summary>
    public StoryData GetRandomStory(FacilityType type)
    {
        return GetRandomStory(type, null);
    }

    /// <summary>
    /// [NEW] 시설 타입과 '특정 상황(Situation)'에 일치하는 대화 중 하나를 랜덤으로 반환합니다.
    /// </summary>
    /// <param name="type">시설 타입</param>
    /// <param name="situationTag">찾을 상황 태그 (예: "Intro_LackWater"). null이면 태그 무관하게 검색.</param>
    public StoryData GetRandomStory(FacilityType type, string situationTag)
    {
        var set = storySets.Find(s => s.facilityType == type);
        if (set != null && set.stories.Count > 0)
        {
            // 1. 상황 태그가 지정된 경우, 해당 태그를 가진 스토리만 필터링
            List<StoryData> candidates;

            if (!string.IsNullOrEmpty(situationTag))
            {
                candidates = set.stories.Where(s => s.situation == situationTag).ToList();

                // 해당 상황에 맞는 스토리가 하나도 없다면? -> (선택사항) 일반 스토리라도 반환할지, null을 줄지 결정
                // 여기서는 유연함을 위해 fallback으로 전체 리스트를 사용하거나 null을 리턴할 수 있습니다.
                // 현재는 엄격하게 null을 리턴하여 상황에 맞는 대사가 없음을 알립니다.
                if (candidates.Count == 0) return null;
            }
            else
            {
                candidates = set.stories;
            }

            return candidates[Random.Range(0, candidates.Count)];
        }
        return null;
    }

    /// <summary>
    /// 특정 ID(storyID)를 가진 StoryData를 검색합니다.
    /// </summary>
    public StoryData GetStoryByID(string id)
    {
        foreach (var set in storySets)
        {
            foreach (var story in set.stories)
            {
                if (story.storyID == id) return story;
            }
        }
        return null;
    }
}