using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// 시설 진입 여부를 묻는 프롬프트 UI의 연출을 담당하는 클래스입니다.
/// 등장 시 바운스 효과와 버튼 클릭 시 떨림 효과를 제공합니다.
/// </summary>
public class FacilityPromptUI : MonoBehaviour
{
    // =================================================================================
    // Private Member Variables
    // =================================================================================

    [Header("UI Components")]
    [SerializeField]
    [Tooltip("UI 전체의 스케일 연출 대상이 되는 루트 패널(또는 배경 이미지)입니다.")]
    private RectTransform panelRoot;

    [SerializeField]
    [Tooltip("'예(Yes)' 버튼입니다.")]
    private Button yesButton;

    [SerializeField]
    [Tooltip("'아니오(No)' 버튼입니다.")]
    private Button noButton;

    [Header("Animation Settings")]
    [SerializeField]
    [Tooltip("등장 시 스케일이 0에서 1로 커지는 시간입니다.")]
    private float popUpDuration = 0.5f;

    [SerializeField]
    [Tooltip("등장 시 사용할 바운스 이징입니다.")]
    private Ease popUpEase = Ease.OutBack;

    [SerializeField]
    [Tooltip("버튼 클릭 시 흔들림 강도입니다.")]
    private float shakeStrength = 10f;

    [SerializeField]
    [Tooltip("버튼 클릭 시 흔들림 시간입니다.")]
    private float shakeDuration = 0.3f;

    // =================================================================================
    // Unity Event Functions
    // =================================================================================

    private void Awake()
    {
        // 버튼에 리스너 추가 (기존 GameManager 연결은 인스펙터에서 유지하되, 연출만 여기서 추가)
        if (yesButton != null)
        {
            yesButton.onClick.AddListener(() => PlayShakeEffect(yesButton.transform));
        }

        if (noButton != null)
        {
            noButton.onClick.AddListener(() => PlayShakeEffect(noButton.transform));
        }
    }

    /// <summary>
    /// 오브젝트가 활성화될 때마다 호출되어 등장 연출을 재생합니다.
    /// </summary>
    private void OnEnable()
    {
        if (panelRoot != null)
        {
            // 1. 초기 상태 설정 (크기 0)
            panelRoot.localScale = Vector3.zero;

            // 2. DOTween 등장 연출
            panelRoot.DOScale(Vector3.one, popUpDuration)
                .SetEase(popUpEase)
                .SetUpdate(true); // isGamePaused 상태에서도 UI 연출은 재생되도록 true 설정
        }
    }

    // =================================================================================
    // Private Methods
    // =================================================================================

    /// <summary>
    /// 버튼 클릭 시 흔들림 효과를 재생합니다.
    /// </summary>
    private void PlayShakeEffect(Transform target)
    {
        target.DOKill(true); // 기존 트윈 중지 및 완료 상태로
        target.DOShakePosition(shakeDuration, shakeStrength, 20, 90f, false, true)
            .SetUpdate(true); // 일시정지 상태에서도 작동
    }
}