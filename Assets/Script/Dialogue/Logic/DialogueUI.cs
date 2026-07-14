using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System;

/// <summary>
/// 대화창 UI를 제어하는 시스템입니다.
/// 타자기 효과(Typing Effect)를 지원하며, 클릭 시 스킵 기능 및 대화 종료 후 콜백 실행을 담당합니다.
/// </summary>
public class DialogueUI : MonoBehaviour
{
    // =================================================================================
    // Public Member Variables (공개 멤버 변수)
    // =================================================================================

    /// <summary>
    /// 싱글톤 인스턴스입니다. 외부에서 DialogueUI.Instance로 접근하여 대화를 요청합니다.
    /// </summary>
    public static DialogueUI Instance { get; private set; }

    // =================================================================================
    // Private Member Variables (비공개 멤버 변수)
    // =================================================================================

    [Header("UI References")]
    [SerializeField]
    [Tooltip("대화창 전체 패널(부모 오브젝트)입니다.")]
    private GameObject dialoguePanel;

    [SerializeField]
    [Tooltip("화자의 이름을 표시할 TextMeshProUGUI 컴포넌트입니다.")]
    private TextMeshProUGUI nameText;

    [SerializeField]
    [Tooltip("대사 내용을 표시할 TextMeshProUGUI 컴포넌트입니다.")]
    private TextMeshProUGUI bodyText;

    [SerializeField]
    [Tooltip("화자 이미지를 표시할 Image 컴포넌트입니다.")]
    private Image speakerImage;

    [SerializeField]
    [Tooltip("대화가 끝났음을 표시하는 마커 이미지입니다.")]
    private Image dialogueEndMarker;

    [Header("Settings")]
    [SerializeField]
    [Tooltip("한 글자가 타이핑되는 데 걸리는 시간입니다. 작을수록 빠릅니다.")]
    private float typingSpeed = 0.05f;

    [Header("Default Settings")]
    [SerializeField]
    [Tooltip("게임 시작(Scene Load) 시 자동으로 출력될 초기 대화 데이터 목록입니다.")]
    private StoryDialogueData[] startDialogues;

    // --- Internal State Variables (내부 상태 변수) ---

    /// <summary>
    /// 출력 대기 중인 대화 데이터 큐입니다. 선입선출(FIFO)로 처리됩니다.
    /// </summary>
    private Queue<StoryDialogueData> sentences = new Queue<StoryDialogueData>();

    /// <summary>
    /// 대화가 모두 끝난 후 실행할 콜백 함수(델리게이트)입니다. (예: 건설 시작, 팝업 닫기 등)
    /// </summary>
    private Action onDialogueComplete;

    /// <summary>
    /// 현재 텍스트 타이핑 효과가 진행 중인지 여부를 나타냅니다.
    /// </summary>
    private bool isTyping = false;

    /// <summary>
    /// 현재 출력 중인 전체 문장 문자열입니다. 타이핑 스킵(한 번에 보여주기) 기능 구현에 사용됩니다.
    /// </summary>
    private string currentFullSentence;

    /// <summary>
    /// 현재 실행 중인 DOTween 인스턴스입니다. 스킵 시 애니메이션을 즉시 중단(Kill)하기 위해 참조를 저장합니다.
    /// </summary>
    private Tween typingTween;

    // =================================================================================
    // Unity Event Functions (유니티 이벤트 함수)
    // =================================================================================

    /// <summary>
    /// 싱글톤 인스턴스를 초기화하고, 시작 시 대화창 패널을 초기화(숨김)합니다.
    /// </summary>
    private void Awake()
    {
        // 싱글톤 패턴 초기화
        if (Instance == null)
        {
            Instance = this;
            // 씬 전환 시 파괴되지 않게 하려면 아래 주석 해제
            // DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        // 게임 시작 시 패널 및 UI 요소 초기화
        DisablePanel();

        // 대화 종료 마커(화살표 등)에 둥실거리는 애니메이션 적용
        if (dialogueEndMarker != null)
        {
            dialogueEndMarker.rectTransform
                .DOAnchorPosY(10f, 0.5f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetRelative(true);
        }
    }

    /// <summary>
    /// 시작 대화(startDialogues)가 설정되어 있다면 자동으로 대화를 시작합니다.
    /// </summary>
    private void Start()
    {
        if (startDialogues != null && startDialogues.Length > 0)
        {
            StartDialogue(startDialogues);
        }
    }

    /// <summary>
    /// 매 프레임 사용자 입력을 감지합니다.
    /// 대화창이 활성화된 상태에서 클릭이나 스페이스바 입력 시 대화를 진행하거나 타이핑을 스킵합니다.
    /// </summary>
    private void Update()
    {
        // 패널이 켜져있을 때만 입력 감지
        if (dialoguePanel != null && dialoguePanel.activeSelf)
        {
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
            {
                HandleInput();
            }
        }
    }

    // =================================================================================
    // Public Methods (공개 메서드)
    // =================================================================================

    /// <summary>
    /// 외부에서 대화를 시작할 때 호출하는 메서드입니다.
    /// </summary>
    /// <param name="data">출력할 대화 데이터 배열</param>
    /// <param name="onComplete">대화가 모두 종료된 후 실행할 로직 (없으면 null)</param>
    public void StartDialogue(StoryDialogueData[] data, Action onComplete = null)
    {
        // 종료 시 실행할 콜백 저장
        onDialogueComplete = onComplete;

        // 큐 초기화 및 전달받은 데이터 삽입
        sentences.Clear();
        foreach (var d in data)
        {
            sentences.Enqueue(d);
        }

        // 패널 활성화 및 첫 문장 출력 시작
        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        DisplayNextSentence();
    }

    // =================================================================================
    // Private Methods (비공개 메서드)
    // =================================================================================

    /// <summary>
    /// 사용자 입력을 처리합니다.
    /// 타이핑 중이면 즉시 완성된 문장을 보여주고, 이미 완성된 상태면 다음 문장으로 넘어갑니다.
    /// </summary>
    private void HandleInput()
    {
        if (isTyping)
        {
            // 타이핑 중이라면 트윈을 중단하고 전체 문장을 즉시 표시 (Skip)
            if (typingTween != null && typingTween.IsActive())
            {
                typingTween.Kill();
            }
            bodyText.text = currentFullSentence;
            bodyText.maxVisibleCharacters = 99999; // 모든 글자가 보이도록 설정
            isTyping = false;

            if (dialogueEndMarker != null)
            {
                dialogueEndMarker.enabled = true; // 타이핑 완료 후 마커 표시
            }
        }
        else
        {
            // 타이핑이 끝난 상태라면 다음 대사로 진행
            DisplayNextSentence();
        }
    }

    /// <summary>
    /// 큐에서 다음 문장 데이터를 꺼내와 화면에 출력합니다.
    /// 큐가 비었다면 대화를 종료합니다.
    /// </summary>
    private void DisplayNextSentence()
    {
        // 더 이상 대사가 없으면 대화 종료 처리
        if (sentences.Count == 0)
        {
            EndDialogue();
            return;
        }

        // 큐에서 데이터 꺼내기 (StoryDialogueData 타입 사용)
        StoryDialogueData currentData = sentences.Dequeue();

        // 화자 이름 설정
        if (nameText != null) nameText.text = currentData.speakerName;

        // 화자 이미지 설정 (이미지가 있는 경우에만 활성화)
        if (speakerImage != null)
        {
            if (currentData.speakerSprite != null)
            {
                speakerImage.sprite = currentData.speakerSprite;
                speakerImage.enabled = true;
            }
            else
            {
                // 스프라이트가 없으면 이미지를 숨김
                speakerImage.enabled = false;
            }
        }

        // 타이핑 효과 시작
        currentFullSentence = currentData.sentence;
        StartCoroutine(TypeSentenceRoutine(currentFullSentence));
    }

    /// <summary>
    /// 대화를 종료하고 패널을 닫습니다.
    /// 설정된 콜백(onDialogueComplete)이 있다면 실행합니다.
    /// </summary>
    private void EndDialogue()
    {
        Debug.Log("대화 종료.");
        if (bodyText != null) bodyText.maxVisibleCharacters = 99999;

        // 패널 및 UI 요소 초기화 (숨김 처리)
        DisablePanel();

        // 등록된 콜백 실행 (예: 건설 시작, 튜토리얼 종료 등)
        // 패널을 끈 뒤에 실행해야 다음 로직(예: 씬 전환, UI 팝업 등)이 깔끔하게 보임
        onDialogueComplete?.Invoke();
        onDialogueComplete = null;
    }

    /// <summary>
    /// 대화창 패널을 비활성화하고 텍스트 및 이미지를 초기화(복구)합니다.
    /// </summary>
    private void DisablePanel()
    {
        // 1. 패널 비활성화
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        // 2. 화자 이미지 초기화 (숨김 및 스프라이트 해제)
        if (speakerImage != null)
        {
            speakerImage.sprite = null;
            speakerImage.enabled = false;
        }

        // 3. 텍스트 내용 초기화 (공백 처리)
        if (nameText != null)
        {
            nameText.text = "";
        }
        if (bodyText != null)
        {
            bodyText.text = "";
        }

        // 4. 대화 종료 마커 숨김
        if (dialogueEndMarker != null)
        {
            dialogueEndMarker.enabled = false;
        }
    }

    // =================================================================================
    // Coroutines (코루틴)
    // =================================================================================

    /// <summary>
    /// DOTween을 사용하여 텍스트가 한 글자씩 타자기로 치듯이 나오는 효과를 주는 코루틴입니다.
    /// TextMeshPro의 maxVisibleCharacters 속성을 조절하여 RichText 태그 문제 없이 깔끔하게 타이핑합니다.
    /// </summary>
    /// <param name="sentence">출력할 전체 문장</param>
    private IEnumerator TypeSentenceRoutine(string sentence)
    {
        isTyping = true;
        bodyText.text = sentence; // 전체 텍스트 미리 설정 (내용은 세팅하되 보이진 않음)
        bodyText.maxVisibleCharacters = 0; // 보이는 글자 수 0으로 초기화

        if (dialogueEndMarker != null)
        {
            dialogueEndMarker.enabled = false; // 타이핑 중에는 마커 숨김          
        }

        // 문장의 길이만큼 maxVisibleCharacters를 0부터 증가시키는 트윈 애니메이션
        int totalLength = sentence.Length;

        // 타이핑 속도에 맞춰 지속 시간 계산
        float duration = totalLength * typingSpeed;

        typingTween = DOTween.To(
            () => bodyText.maxVisibleCharacters,
            x => bodyText.maxVisibleCharacters = x,
            totalLength,
            duration
        ).SetEase(Ease.Linear);

        // 트윈이 끝날 때까지 대기
        yield return typingTween.WaitForCompletion();

        // 완료 후 안전하게 전체 공개 (RichText 태그 등으로 인한 글자 수 오차 방지)
        bodyText.maxVisibleCharacters = 99999;
        isTyping = false;

        if (dialogueEndMarker != null)
        {
            dialogueEndMarker.enabled = true; // 타이핑 완료 후 마커 표시         
        }
    }
}