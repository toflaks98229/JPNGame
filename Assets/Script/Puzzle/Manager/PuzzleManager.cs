using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using DG.Tweening;
using UnityEngine.XR;

/// <summary>
/// 문장의 구성 요소(텍스트, 빈칸) 정보를 담는 데이터 클래스입니다.
/// </summary>
[System.Serializable]
public class SentenceSegment
{
    [Tooltip("이 세그먼트가 드롭박스(빈칸)인지 여부입니다.")]
    public bool isDropBox;

    [Tooltip("isDropBox=false: 표시될 텍스트, isDropBox=true: 이 슬롯의 정답")]
    public string text;

    [Tooltip("텍스트의 후리가나 (선택 사항)")]
    public string furigana;

    [Tooltip("텍스트의 한국어 해석 (선택 사항)")]
    public string translation;
}

/// <summary>
/// DialogueData를 기반으로 연속적인 퍼즐(대화)을 생성하고 관리하며,
/// Hand(카드) 시스템의 제어 권한을 전담하는 클래스입니다.
/// [Refactoring] 의존성을 인스펙터에서 주입받도록 변경하여 안전성을 확보했습니다.
/// </summary>
public class PuzzleManager : MonoBehaviour
{
    // =================================================================================
    // Public Member Variables
    // =================================================================================

    // (없음)

    // =================================================================================
    // Private Member Variables
    // =================================================================================

    [Header("Prefabs")]
    [SerializeField]
    [Tooltip("일반 텍스트(TextChunk)를 생성하기 위한 프리팹입니다.")]
    private GameObject textChunkPrefab;

    [SerializeField]
    [Tooltip("빈칸 슬롯(DropSlot)을 생성하기 위한 프리팹입니다.")]
    private GameObject dropSlotPrefab;

    [Header("References (Must Assign)")]
    [SerializeField]
    [Tooltip("카드를 생성하고 관리할 Hand 컴포넌트입니다. 반드시 인스펙터에서 할당해야 합니다.")]
    private Hand hand;

    [Header("UI Transforms")]
    [SerializeField]
    [Tooltip("문장 요소들이 배치될 부모 컨테이너입니다.")]
    private RectTransform sentenceContainer;

    [SerializeField]
    [Tooltip("문장이 생성될 시작 위치(화면 밖)입니다.")]
    private RectTransform sentenceSpawnPoint;

    [SerializeField]
    [Tooltip("문장이 활성화되어 위치할 목표 지점(화면 중앙)입니다.")]
    private RectTransform sentenceAnchor;

    [SerializeField]
    [Tooltip("문장이 완료된 후 사라질 위치(화면 밖)입니다.")]
    private RectTransform sentenceDiscardPoint;

    [Header("Puzzle Settings")]
    [SerializeField]
    [Tooltip("오답 시 플레이어가 입을 데미지 양입니다.")]
    private int damageOnIncorrect = 1;

    // --- State Variables ---

    private List<PuzzleSlot> unsolvedSlots = new List<PuzzleSlot>();
    private Queue<PuzzleData> puzzleQueue = new Queue<PuzzleData>();
    private int currentMistakeCount = 0;
    private int totalSentences = 0;

    // =================================================================================
    // Unity Event Functions
    // =================================================================================

    /// <summary>
    /// 컴포넌트 초기화 시 호출됩니다. 필수 참조가 할당되었는지 검증합니다.
    /// </summary>
    private void Awake()
    {
        // [Safety Check] Hand 참조 누락 방지
        if (hand == null)
        {
            Debug.LogError("[PuzzleManager] Critical Error: 'Hand' 컴포넌트가 할당되지 않았습니다! 인스펙터를 확인하세요.");
            // 비상시를 대비한 방어 코드 (권장하지 않으나 에디터에서 실수했을 때 멈춤 방지)
            hand = FindObjectOfType<Hand>();
        }

        if (textChunkPrefab == null || dropSlotPrefab == null)
        {
            Debug.LogError("[PuzzleManager] Prefab 참조가 누락되었습니다.");
        }
    }

    private void Start()
    {
        // Start에서의 무거운 FindObjectOfType 제거됨
    }

    // =================================================================================
    // Public Methods
    // =================================================================================

    public void StartDialogueSession(DialogueData dialogue)
    {
        if (dialogue == null || dialogue.sentences.Count == 0) return;

        puzzleQueue.Clear();
        foreach (var p in dialogue.sentences)
        {
            puzzleQueue.Enqueue(p);
        }

        currentMistakeCount = 0;
        totalSentences = dialogue.sentences.Count;

        StartCoroutine(LoadNextPuzzle(0f));
    }

    public void StopPuzzleSession()
    {
        StopAllCoroutines();

        foreach (Transform child in sentenceContainer)
        {
            Destroy(child.gameObject);
        }
        unsolvedSlots.Clear();
        puzzleQueue.Clear();

        if (hand != null)
        {
            hand.Discard();
        }
    }

    public void NotifySlotSolved(PuzzleSlot solvedSlot)
    {
        if (unsolvedSlots.Contains(solvedSlot))
        {
            unsolvedSlots.Remove(solvedSlot);
        }

        if (unsolvedSlots.Count == 0)
        {
            Debug.Log("문장 해결 완료!");
            StartCoroutine(TransitionToNextPuzzle());
        }
    }

    public void NotifySlotFailed(PuzzleSlot failedSlot)
    {
        currentMistakeCount++;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TakeDamage(damageOnIncorrect);
        }
    }

    // =================================================================================
    // Private Methods
    // =================================================================================

    private void SpawnPuzzleUI(PuzzleData puzzleData)
    {
        foreach (Transform child in sentenceContainer)
        {
            Destroy(child.gameObject);
        }
        unsolvedSlots.Clear();

        foreach (var segment in puzzleData.segments)
        {
            if (segment.isDropBox)
            {
                GameObject slotObj = Instantiate(dropSlotPrefab, sentenceContainer);
                PuzzleSlot slot = slotObj.GetComponent<PuzzleSlot>();
                slot.correctParticle = segment.text;
                slot.puzzleManager = this;
                unsolvedSlots.Add(slot);
            }
            else
            {
                GameObject textObj = Instantiate(textChunkPrefab, sentenceContainer);
                TextChunk textChunk = textObj.GetComponent<TextChunk>();
                if (textChunk != null)
                {
                    textChunk.SetData(segment.text, segment.furigana, segment.translation);
                }
            }
        }
    }

    // =================================================================================
    // Coroutines
    // =================================================================================

    private IEnumerator TransitionToNextPuzzle()
    {
        sentenceContainer.DOMove(sentenceDiscardPoint.position, AnimationConfig.SentenceExitDuration)
            .SetEase(AnimationConfig.SentenceExitEase);

        if (hand != null) hand.DisableCard();

        yield return new WaitForSeconds(AnimationConfig.SentenceExitDuration);

        yield return StartCoroutine(LoadNextPuzzle(0.2f));
    }

    private IEnumerator LoadNextPuzzle(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (puzzleQueue.Count > 0)
        {
            PuzzleData nextPuzzle = puzzleQueue.Dequeue();

            SpawnPuzzleUI(nextPuzzle);

            if (hand != null)
            {
                List<string> requiredAnswers = new List<string>();
                foreach (var segment in nextPuzzle.segments)
                {
                    if (segment.isDropBox) requiredAnswers.Add(segment.text);
                }
                hand.GenerateNewHand(requiredAnswers);
            }

            sentenceContainer.position = sentenceSpawnPoint.position;
            sentenceContainer.DOMove(sentenceAnchor.position, AnimationConfig.SentenceEnterDuration)
                .SetEase(AnimationConfig.SentenceEnterEase);
        }
        else
        {
            Debug.Log($"대화 종료! 결과 보고.");

            if (hand != null)
            {
                hand.DisableCard();
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDialogueSequenceComplete(totalSentences, currentMistakeCount);
            }
        }
    }
}