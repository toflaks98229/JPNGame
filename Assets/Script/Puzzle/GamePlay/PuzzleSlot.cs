using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;

/// <summary>
/// 문장 퍼즐의 빈칸(슬롯)을 관리하는 클래스입니다.
/// 카드를 드롭 받아 정답 여부를 판단하고 피드백을 제공합니다.
/// </summary>
public class PuzzleSlot : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
    // =================================================================================
    // Public Member Variables
    // =================================================================================

    [HideInInspector]
    /// <summary>
    /// 이 슬롯에 들어가야 할 정답 텍스트입니다.
    /// </summary>
    public string correctParticle;

    [HideInInspector]
    /// <summary>
    /// 퍼즐 매니저에 대한 참조입니다.
    /// </summary>
    public PuzzleManager puzzleManager;

    // =================================================================================
    // Private Member Variables
    // =================================================================================

    /// <summary>
    /// 이 슬롯이 이미 해결되었는지 여부입니다.
    /// </summary>
    private bool isSolved = false;

    // =================================================================================
    // Unity Event Functions
    // =================================================================================

    /// <summary>
    /// 초기화를 수행합니다.
    /// </summary>
    void Start() { }

    /// <summary>
    /// 매 프레임 호출됩니다.
    /// </summary>
    void Update() { }

    // =================================================================================
    // Public Methods
    // =================================================================================

    /// <summary>
    /// 마우스가 슬롯 위로 올라왔을 때 호출됩니다. 강조 효과를 재생합니다.
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isSolved) return;

        Debug.Log("PuzzleSlot: 마우스 진입");

        // AnimationConfig를 사용한 강조(확대 및 흔들림) 효과
        transform.DOScale(Vector3.one * AnimationConfig.SlotHoverScale, AnimationConfig.SlotHoverDuration);
        transform.DOShakeRotation(AnimationConfig.SlotShakeDuration, new Vector3(0, 0, 10), (int)AnimationConfig.SlotShakeStrength, 20, true);
    }

    /// <summary>
    /// 마우스가 슬롯에서 벗어났을 때 호출됩니다. 원래 상태로 복귀합니다.
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        if (isSolved) return;

        Debug.Log("PuzzleSlot: 마우스 이탈");

        // 원래 크기와 회전으로 복구
        transform.DOScale(Vector3.one, AnimationConfig.SlotHoverDuration);
        transform.DORotate(Vector3.zero, AnimationConfig.SlotHoverDuration);
    }

    /// <summary>
    /// 카드가 슬롯에 드롭되었을 때 호출됩니다. 정답을 검사합니다.
    /// </summary>
    public void OnDrop(PointerEventData eventData)
    {
        if (isSolved) return;

        Card card = eventData.pointerDrag.GetComponent<Card>();
        if (card != null)
        {
            Debug.Log($"드롭된 카드: {card.particleType} | 정답: {correctParticle}");

            if (card.particleType == correctParticle)
            {
                // --- 정답 처리 ---
                Debug.Log("정답입니다!");
                isSolved = true;

                // 카드를 슬롯에 고정
                card.SnapToSlot(transform);

                // 매니저에게 해결 알림
                if (puzzleManager != null)
                {
                    puzzleManager.NotifySlotSolved(this);
                }

                // 애니메이션 초기화
                transform.DOKill();
                transform.localScale = Vector3.one;
                transform.localRotation = Quaternion.identity;
            }
            else
            {
                // --- 오답 처리 ---
                Debug.Log("틀렸습니다!");

                // 매니저에게 실패 알림 (데미지 처리 등)
                if (puzzleManager != null)
                {
                    puzzleManager.NotifySlotFailed(this);
                }
            }
        }
    }

    // =================================================================================
    // Private Methods
    // =================================================================================

    // (현재 사용되는 Private 메서드 없음)

    // =================================================================================
    // Coroutines
    // =================================================================================

    // (현재 사용되는 Coroutine 없음)
}