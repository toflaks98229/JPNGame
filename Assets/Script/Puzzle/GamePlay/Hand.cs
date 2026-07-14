using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Splines;
using DG.Tweening;
using UnityEngine.XR;

/// <summary>
/// 플레이어의 손(Hand)에 있는 카드들을 관리하는 클래스입니다.
/// 스플라인(Spline)을 따라 카드를 배치하고 정렬하며, 정답 보장 시스템이 추가되었습니다.
/// </summary>
public class Hand : MonoBehaviour
{
    // =================================================================================
    // Public Member Variables
    // =================================================================================

    // (없음)

    // =================================================================================
    // Private Member Variables
    // =================================================================================

    [SerializeField]
    [Tooltip("손에 들 수 있는 최대 카드 수입니다.")]
    private int maxCardCount = 10;

    [SerializeField]
    [Tooltip("생성할 카드 UI의 프리팹입니다.")]
    private GameObject cardPrefab;

    [SerializeField]
    [Tooltip("카드를 배치할 기준이 되는 곡선(Spline) 컨테이너입니다.")]
    private SplineContainer splineContainer;

    [SerializeField]
    [Tooltip("생성된 카드 오브젝트들이 위치할 부모 Transform입니다.")]
    private Transform cardContainer;

    [SerializeField]
    [Tooltip("카드가 처음 생성될 때의 시작 위치입니다.")]
    private Transform spawPoint;

    [SerializeField]
    [Tooltip("카드를 버릴 때 이동할 목표 위치입니다.")]
    private Transform cardDiscardPoint;

    [Header("카드 풀 설정")]
    [Tooltip("기본적으로 등장할 수 있는 랜덤 조사 목록입니다.")]
    [SerializeField]
    private List<string> initialParticles = new List<string> { "は", "が", "を", "に", "で", "へ", "と", "の", "も" };

    [SerializeField]
    [Tooltip("카드를 순차적으로 생성/삭제할 때의 딜레이 시간(초)입니다.")]
    private float cardSpawnDelay = 0.1f;

    [SerializeField]
    [Tooltip("현재 손에 들고 있는 카드들의 실시간 리스트입니다.")]
    private List<Card> cardsInHand = new List<Card>();

    // =================================================================================
    // Unity Event Functions
    // =================================================================================

    /// <summary>
    /// 컴포넌트 초기화 시 호출됩니다.
    /// </summary>
    private void Start()
    {
        // 초기화 로직이 필요하다면 여기에 작성
    }

    // =================================================================================
    // Public Methods
    // =================================================================================

    /// <summary>
    /// 기존 카드를 모두 버리고, 정답이 포함된 새로운 손패를 생성합니다.
    /// </summary>
    /// <param name="guaranteedParticles">반드시 포함되어야 할 정답 텍스트 리스트</param>
    public void GenerateNewHand(List<string> guaranteedParticles)
    {
        // 1. 카드 패 날려보내기
        Discard(); 

        // 2. 새 덱 구성
        List<string> newDeck = new List<string>();
        if (guaranteedParticles != null) newDeck.AddRange(guaranteedParticles);

        HashSet<string> existingWords = new HashSet<string>(newDeck);
        List<string> availableCandidates = new List<string>();
        foreach (string particle in initialParticles)
        {
            if (!existingWords.Contains(particle)) availableCandidates.Add(particle);
        }

        while (newDeck.Count < maxCardCount && availableCandidates.Count > 0)
        {
            int randomIndex = Random.Range(0, availableCandidates.Count);
            string pickedParticle = availableCandidates[randomIndex];
            newDeck.Add(pickedParticle);
            availableCandidates.RemoveAt(randomIndex);
        }

        ShuffleList(newDeck);
        StartCoroutine(SpawnCardsCoroutine(newDeck));
    }

    /// <summary>
    /// (기존 유지) 카드를 뽑아 손패를 채웁니다. (초기 시작용)
    /// </summary>
    public void Draw()
    {
        GenerateNewHand(new List<string>());
    }

    /// <summary>
    /// 손패의 모든 카드 상호작용을 비활성화합니다.
    /// </summary>
    public void DisableCard()
    {
        foreach (Card card in cardsInHand)
        {
            if (card != null) card.DisableCard();
        }
    }

    /// <summary>
    /// 손에 있는 모든 카드를 순차적으로 버리는 연출을 시작합니다.
    /// </summary>
    public void Discard()
    {
        // 순차적으로 버리는 코루틴 시작
        StartCoroutine(DiscardCardsCoroutine());
    }

    /// <summary>
    /// 카드의 드래그가 시작될 때 호출됩니다.
    /// </summary>
    public void OnCardDragStart(Card card)
    {
        if (cardsInHand.Contains(card))
        {
            cardsInHand.Remove(card);
        }
        UpdateCardPosition();
    }

    /// <summary>
    /// 카드의 드래그가 끝났을 때 호출됩니다.
    /// </summary>
    public void OnCardDragEnd(Card draggedCard)
    {
        int insertIndex = cardsInHand.Count;
        for (int i = 0; i < cardsInHand.Count; i++)
        {
            if (draggedCard.transform.localPosition.x < cardsInHand[i].transform.localPosition.x)
            {
                insertIndex = i;
                break;
            }
        }

        cardsInHand.Insert(insertIndex, draggedCard);
        UpdateCardPosition();
        draggedCard.StartIdleAnimation();
    }

    /// <summary>
    /// 손패 목록에서 특정 카드를 제거합니다.
    /// </summary>
    public void RemoveCard(Card card)
    {
        if (cardsInHand.Contains(card))
        {
            cardsInHand.Remove(card);
        }
    }

    // =================================================================================
    // Private Methods
    // =================================================================================

    /// <summary>
    /// 리스트를 무작위로 섞습니다.
    /// </summary>
    private void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int rnd = Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[rnd];
            list[rnd] = temp;
        }
    }

    /// <summary>
    /// 스플라인 곡선을 따라 손에 있는 카드들의 위치와 회전을 업데이트합니다.
    /// </summary>
    private void UpdateCardPosition()
    {
        if (cardsInHand.Count == 0 || splineContainer == null) return;

        float cardSpacing = 1f / maxCardCount;
        float firstCardPosition = 0.5f - (cardsInHand.Count - 1) * cardSpacing / 2f;
        Spline spline = splineContainer.Spline;

        if (spline == null) return;

        for (int i = 0; i < cardsInHand.Count; i++)
        {
            float p = firstCardPosition + i * cardSpacing;
            p = Mathf.Clamp01(p);

            Vector3 targetPosition = spline.EvaluatePosition(p);
            Vector3 up = spline.EvaluateUpVector(p);

            float angle = Mathf.Atan2(up.y, up.x) * Mathf.Rad2Deg + 90f;
            Quaternion rotation2D = Quaternion.Euler(0, 0, angle);

            if (cardsInHand[i] != null)
            {
                cardsInHand[i].transform.DOLocalMove(targetPosition, AnimationConfig.CardMoveDuration);
                cardsInHand[i].transform.DOLocalRotate(rotation2D.eulerAngles, AnimationConfig.CardRotateDuration);
                cardsInHand[i].transform.SetSiblingIndex(i);
            }
        }
    }

    // =================================================================================
    // Coroutines
    // =================================================================================

    /// <summary>
    /// 딜레이를 두고 카드를 순차적으로 생성하는 코루틴입니다.
    /// </summary>
    private IEnumerator SpawnCardsCoroutine(List<string> deck)
    {
        if (cardPrefab == null || cardContainer == null) yield break;

        foreach (string particle in deck)
        {
            if (cardsInHand.Count >= maxCardCount) break;

            GameObject cardObj = Instantiate(cardPrefab, cardContainer);
            Card newCard = cardObj.GetComponent<Card>();

            if (newCard != null)
            {
                newCard.Init(this, cardContainer.GetComponent<CanvasGroup>(), particle);
                newCard.transform.localPosition = spawPoint.localPosition;

                cardsInHand.Add(newCard);
                UpdateCardPosition();

                yield return new WaitForSeconds(cardSpawnDelay);
            }
        }
    }

    /// <summary>
    /// 딜레이를 두고 카드를 순차적으로 버리는(날려보내는) 코루틴입니다.
    /// </summary>
    private IEnumerator DiscardCardsCoroutine()
    {
        // 1. 현재 핸드에 있는 카드들을 임시 리스트로 복사 (반복문 중 수정을 피하기 위해)
        List<Card> cardsToDiscard = new List<Card>(cardsInHand);

        // 2. 메인 리스트는 즉시 비워서 로직상 손패가 없는 것으로 처리
        cardsInHand.Clear();

        // 3. 모든 카드 상호작용 비활성화
        foreach (Card card in cardsToDiscard)
        {
            if (card != null)
            {
                card.DisableCard();
            }
        }

        // 4. 순차적으로 날려보내기
        foreach (Card card in cardsToDiscard)
        {
            if (card != null)
            {             
                card.Discard(cardDiscardPoint);
                // 생성 딜레이와 동일한 간격으로 사라지게 하여 통일감 부여
                yield return new WaitForSeconds(cardSpawnDelay);
            }
        }
    }
}