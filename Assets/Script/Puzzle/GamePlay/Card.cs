using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

/// <summary>
/// 개별 카드 UI 객체를 제어하는 클래스입니다.
/// 드래그 앤 드롭, 애니메이션, 데이터 표시 기능을 담당합니다.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class Card : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    // =================================================================================
    // Public Member Variables
    // =================================================================================

    [Header("Card Data")]
    [Tooltip("이 카드가 나타내는 조사 텍스트 (예: 'は', 'が', 'を')")]
    public string particleType;

    // =================================================================================
    // Private Member Variables
    // =================================================================================

    [SerializeField]
    [Tooltip("드래그 중 Raycast를 제어하기 위한 CanvasGroup 컴포넌트입니다.")]
    private CanvasGroup canvasGroup;

    /// <summary>
    /// 이 카드를 관리하는 Hand 클래스의 참조입니다.
    /// </summary>
    private Hand hand;

    /// <summary>
    /// 카드의 RectTransform 컴포넌트입니다.
    /// </summary>
    private RectTransform rectTransform;

    /// <summary>
    /// 현재 카드가 드래그 중인지 여부입니다.
    /// </summary>
    private bool isDragging = false;

    /// <summary>
    /// 카드의 배경/이미지 컴포넌트입니다.
    /// </summary>
    private Image cardImage;

    /// <summary>
    /// 카드에 표시되는 텍스트 컴포넌트입니다.
    /// </summary>
    private TextMeshProUGUI cardText;

    /// <summary>
    /// 마우스 포인터와 카드 중심 사이의 오프셋입니다.
    /// </summary>
    private Vector2 dragOffset;

    // =================================================================================
    // Unity Event Functions
    // =================================================================================

    /// <summary>
    /// 컴포넌트 초기화를 수행합니다.
    /// </summary>
    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    /// <summary>
    /// 자식 컴포넌트를 가져오고 초기 텍스트를 설정합니다.
    /// </summary>
    private void Start()
    {
        cardImage = GetComponentInChildren<Image>();
        cardText = GetComponentInChildren<TextMeshProUGUI>();

        if (cardText != null)
        {
            cardText.text = particleType;
        }

        // 둥둥 떠다니는 대기 애니메이션 시작
        StartIdleAnimation();
    }

    // =================================================================================
    // Public Methods
    // =================================================================================

    /// <summary>
    /// 카드를 버릴 때 호출됩니다. 지정된 위치로 날아가서 파괴됩니다.
    /// </summary>
    /// <param name="discardPoint">카드가 이동할 목표 지점</param>
    public void Discard(Transform discardPoint)
    {
        cardImage.rectTransform.DOKill();
        transform.DOKill();

        // AnimationConfig를 사용한 퇴장 애니메이션
        transform.DOMove(discardPoint.position, AnimationConfig.CardDiscardDuration)
            .SetEase(AnimationConfig.CardDiscardEase)
            .OnComplete(() =>
            {
                Destroy(gameObject);
            });
    }

    /// <summary>
    /// 카드를 초기화합니다. Hand와 CanvasGroup 참조, 텍스트 데이터를 설정합니다.
    /// </summary>
    /// <param name="handInstance">소유자 Hand 인스턴스</param>
    /// <param name="canvasGroup">부모의 CanvasGroup</param>
    /// <param name="particleType">표시할 조사 텍스트</param>
    public void Init(Hand handInstance, CanvasGroup canvasGroup, string particleType)
    {
        this.hand = handInstance;
        this.canvasGroup = canvasGroup;
        this.particleType = particleType;
    }

    /// <summary>
    /// 카드가 슬롯에 드롭되어 정답 처리되었을 때, 슬롯 위치에 고정시킵니다.
    /// (복제본을 생성하여 슬롯에 배치합니다)
    /// </summary>
    /// <param name="slot">대상 슬롯의 Transform</param>
    public void SnapToSlot(Transform slot)
    {
        // 슬롯 하위에 복제본 생성
        GameObject clone = Instantiate(gameObject, slot);

        clone.transform.localPosition = Vector3.zero;
        clone.transform.localRotation = Quaternion.identity;
        clone.transform.localScale = Vector3.one;

        // 복제본은 상호작용 비활성화
        Card cloneCard = clone.GetComponent<Card>();
        if (cloneCard != null)
        {
            cloneCard.enabled = false;
        }

        CanvasGroup cloneCanvasGroup = clone.GetComponent<CanvasGroup>();
        if (cloneCanvasGroup != null)
        {
            cloneCanvasGroup.blocksRaycasts = false;
        }

        clone.transform.DOKill();
        Image cloneImage = clone.GetComponentInChildren<Image>();
        if (cloneImage != null)
        {
            cloneImage.transform.localPosition = Vector3.zero;
            cloneImage.transform.DOKill();
        }
    }

    /// <summary>
    /// 카드가 둥둥 떠다니는 대기 애니메이션을 재생합니다.
    /// </summary>
    public void StartIdleAnimation()
    {
        if (cardImage != null)
        {
            cardImage.rectTransform.DOKill();

            // Y축으로 반복해서 움직이는 애니메이션 (AnimationConfig 사용)
            cardImage.rectTransform.DOLocalMoveY(AnimationConfig.CardIdleHeight, AnimationConfig.CardIdleDuration)
                .SetEase(AnimationConfig.CardIdleEase)
                .SetLoops(-1, LoopType.Yoyo);
        }
    }

    // --- Interface Implementations (Event Handlers) ---

    /// <summary>
    /// 마우스가 카드 위에 올라갔을 때 호출됩니다.
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isDragging) return;

        if (cardImage != null)
        {
            cardImage.rectTransform.DOKill();

            // 살짝 떠오르는 효과 (AnimationConfig 사용)
            cardImage.rectTransform.DOLocalMoveY(AnimationConfig.CardHoverHeight, AnimationConfig.CardHoverDuration)
                .SetEase(AnimationConfig.DefaultEase);
        }
    }

    /// <summary>
    /// 마우스가 카드에서 벗어났을 때 호출됩니다.
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        if (isDragging) return;

        if (cardImage != null)
        {
            cardImage.rectTransform.DOKill();

            // 원위치로 복귀 후 대기 애니메이션 재개
            cardImage.rectTransform.DOLocalMove(Vector3.zero, AnimationConfig.CardHoverDuration)
                .SetEase(AnimationConfig.DefaultEase)
                .OnComplete(StartIdleAnimation);
        }
    }

    /// <summary>
    /// 마우스를 클릭(터치)했을 때 호출됩니다. 드래그를 시작합니다.
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (hand == null) return;

        isDragging = true;

        transform.DOKill();
        if (cardImage != null)
        {
            cardImage.rectTransform.DOKill();
            cardImage.rectTransform.localRotation = Quaternion.identity;
            cardImage.rectTransform.localPosition = Vector3.zero;
        }

        // 잡았을 때 회전 초기화
        transform.DOLocalRotate(Vector3.zero, AnimationConfig.CardDragRotationDuration);

        // Raycast 통과하도록 설정 (드롭될 곳 감지를 위해)
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = false;
        }

        // 드래그 오프셋 계산
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform.parent as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint);
        dragOffset = (Vector2)rectTransform.localPosition - localPoint;

        hand.OnCardDragStart(this);
    }

    /// <summary>
    /// 드래그 중일 때 매 프레임 호출됩니다. 카드를 마우스 위치로 이동시킵니다.
    /// </summary>
    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform.parent as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint);

        rectTransform.localPosition = localPoint + dragOffset;
    }

    /// <summary>
    /// 마우스 클릭을 놓았을 때 호출됩니다. 드래그를 종료합니다.
    /// </summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isDragging) return;
        isDragging = false;

        if (hand == null) return;

        // Raycast 다시 활성화
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
        }

        hand.OnCardDragEnd(this);
    }

    public void DisableCard()
    {
        this.enabled = false;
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