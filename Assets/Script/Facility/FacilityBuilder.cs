using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 시설 건설 전후에 대화 이벤트를 연결하고, 실제 시설 생성을 담당하는 클래스입니다.
/// </summary>
public class FacilityBuilder : MonoBehaviour
{
    // =================================================================================
    // Public Member Variables (공개 멤버 변수)
    // =================================================================================

    // (없음)

    // =================================================================================
    // Private Member Variables (비공개 멤버 변수)
    // =================================================================================

    [Header("Dialogues")]
    [SerializeField]
    [Tooltip("건설 시작 전에 출력될 대화 데이터 목록입니다.")]
    private StoryDialogueData[] preBuildDialogue;

    [SerializeField]
    [Tooltip("건설 완료 후에 출력될 대화 데이터 목록입니다.")]
    private StoryDialogueData[] postBuildDialogue;

    [Header("Settings")]
    [SerializeField]
    [Tooltip("생성될 시설의 프리팹입니다.")]
    private GameObject facilityPrefab;

    [SerializeField]
    [Tooltip("시설이 생성될 트랜스폼 위치입니다.")]
    private Transform spawnPoint;

    // =================================================================================
    // Unity Event Functions (유니티 이벤트 함수)
    // =================================================================================

    // (없음)

    // =================================================================================
    // Public Methods (공개 메서드)
    // =================================================================================

    /// <summary>
    /// UI 버튼(예: '건설하기' 버튼)의 클릭 이벤트에 연결할 메서드입니다.
    /// 건설 전 대화를 먼저 실행하고, 완료 콜백으로 BuildFacility를 전달합니다.
    /// </summary>
    public void OnClickBuildButton()
    {
        // 건설 전 대화 시작 -> 대화가 끝나면 BuildFacility 호출
        DialogueUI.Instance.StartDialogue(preBuildDialogue, BuildFacility);
    }

    // =================================================================================
    // Private Methods (비공개 메서드)
    // =================================================================================

    /// <summary>
    /// 실제 시설을 인스턴스화하고 자원을 소모하는 로직입니다.
    /// 건설 전 대화가 종료된 후 콜백으로 호출됩니다.
    /// </summary>
    private void BuildFacility()
    {
        Debug.Log("시설 건설 시작...");

        // 시설 생성 (Instantiate)
        if (facilityPrefab != null)
        {
            Instantiate(facilityPrefab, spawnPoint.position, Quaternion.identity);

            // TODO: 자원 소모 로직 호출 (예: ResourceManager.UseMoney(...))
        }

        // 건설 후 대화 시작 (후속 작업이 없으므로 콜백은 null)
        DialogueUI.Instance.StartDialogue(postBuildDialogue, null);
    }

    // =================================================================================
    // Coroutines (코루틴)
    // =================================================================================

    // (없음)
}