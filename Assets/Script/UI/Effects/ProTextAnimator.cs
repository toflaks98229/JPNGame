/// <summary>
/// TextMeshPro를 위한 고급 텍스트 애니메이터 스크립트입니다.
/// '디지털 타이포그래피 연출의 기술' 원칙에 기반하여 확장되었습니다.
///
/// 주요 기능:
/// - 태그 기반(<wave>)의 부분적 애니메이션 적용
/// - 다양한 반복 및 등장 애니메이션 효과
/// - 감성적 표현을 위한 이징(Easing) 함수 시스템
/// - 디즈니 애니메이션 원칙 적용 (앤티시페이션 등)
/// - 마우스 호버에 반응하는 인터랙티브 효과
/// - 애니메이션 시작/종료 시점의 이벤트 콜백
/// - UI / 월드 스페이스 환경에 따른 애니메이션 강도 자동 보정
///
/// Made by Gemini (기능 확장 및 재구성 버전)
/// </summary>
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System;
using Random = UnityEngine.Random;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// TextMeshPro 컴포넌트가 필요하며, 마우스 호버 이벤트를 감지하기 위한 인터페이스를 구현합니다.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class ProTextAnimator : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    // =================================================================================
    #region Enums & Structs
    // =================================================================================

    /// <summary>
    /// 적용할 수 있는 애니메이션의 종류를 정의합니다.
    /// </summary>
    public enum AnimationType
    {
        None,
        // --- 반복 애니메이션 ---
        Wave, Jitter, Pulse, Rainbow, Bounce, Wobble, Glitch, GradientSweep, Skew,
        // --- 1회성 등장 애니메이션 ---
        FadeIn, SlideIn, SpinIn,
        // --- 특수 효과 ---
        Typing
    }

    /// <summary>
    /// 다양한 이징(Easing) 함수의 종류를 정의합니다. 애니메이션의 속도 곡선을 결정합니다.
    /// </summary>
    public enum Ease
    {
        Linear,
        EaseInSine, EaseOutSine, EaseInOutSine,
        EaseInQuad, EaseOutQuad, EaseInOutQuad,
        EaseInCubic, EaseOutCubic, EaseInOutCubic,
        EaseInQuart, EaseOutQuart, EaseInOutQuart,
        EaseInQuint, EaseOutQuint, EaseInOutQuint,
        EaseInExpo, EaseOutExpo, EaseInOutExpo,
        EaseInCirc, EaseOutCirc, EaseInOutCirc,
        EaseInBack, EaseOutBack, EaseInOutBack, // 앤티시페이션(Anticipation) 효과에 유용
        EaseInElastic, EaseOutElastic, EaseInOutElastic,
        EaseInBounce, EaseOutBounce, EaseInOutBounce
    }

    /// <summary>
    /// 슬라이드인(SlideIn) 애니메이션의 방향을 정의합니다.
    /// </summary>
    public enum SlideDirection { FromBottom, FromTop, FromLeft, FromRight }


    /// <summary>
    /// 애니메이션이 적용될 텍스트 구간의 정보를 저장합니다. (태그 파싱 결과)
    /// </summary>
    private struct AnimationSegment
    {
        public AnimationType Type; // 적용할 애니메이션 타입
        public int StartIndex;     // 시작 글자 인덱스
        public int EndIndex;       // 끝 글자 인덱스 (이 인덱스 직전까지 적용됨)
    }

    #endregion

    // =================================================================================
    #region Public Member Variables (Inspector)
    // =================================================================================

    [Header("기본 애니메이션 설정")]
    [Tooltip("태그가 없는 텍스트에 기본으로 적용될 애니메이션입니다.")]
    public AnimationType defaultAnimationType = AnimationType.None;

    [Tooltip("활성화 시 자동으로 애니메이션을 시작합니다.")]
    public bool playOnAwake = true;

    [Header("Event Callbacks")]
    [Tooltip("애니메이션 시퀀스가 시작될 때 호출됩니다.")]
    public UnityEvent OnAnimationStart;

    [Tooltip("모든 1회성 애니메이션(등장, 타이핑)이 완료되었을 때 호출됩니다.")]
    public UnityEvent OnAnimationComplete;

    [TextArea(5, 10)]
    [Tooltip("에디터 테스트용: 여기에 태그를 포함한 텍스트를 입력하고 'Apply Text' 버튼을 누르세요.")]
    public string taggedTextForEditor = "이곳에 <wave>웨이브</wave> 효과와 <bounce>바운스</bounce> 효과를 테스트합니다. <rainbow>무지개</rainbow> 효과도!";

    // --- 효과별 상세 설정 ---
    [Header("Wave 효과 설정")]
    [Range(0.1f, 10f)] public float waveSpeed = 2f;
    [Range(0.1f, 50f)] public float waveAmplitude = 10f;
    [Range(0.1f, 5f)] public float waveFrequency = 0.5f;

    [Header("Jitter 효과 설정")]
    [Range(0.1f, 50f)] public float jitterIntensity = 5f;
    public bool jitterPerFrame = true;

    [Header("Pulse 효과 설정")]
    [Range(0.1f, 10f)] public float pulseSpeed = 3f;
    [Range(0.1f, 2f)] public float pulseMagnitude = 0.25f;

    [Header("Rainbow 효과 설정")]
    [Range(0.1f, 10f)] public float rainbowSpeed = 2f;

    [Header("Bounce 효과 설정")]
    [Range(0.1f, 20f)] public float bounceSpeed = 5f;
    [Range(0.1f, 50f)] public float bounceAmplitude = 10f;

    [Header("Wobble 효과 설정")]
    [Range(0.1f, 20f)] public float wobbleSpeed = 5f;
    [Range(0.1f, 45f)] public float wobbleAngle = 15f;

    [Header("Glitch 효과 설정")]
    [Range(1f, 100f)] public float glitchIntensity = 20f;
    [Range(0.01f, 0.5f)] public float glitchFrequency = 0.1f;

    [Header("Gradient Sweep 효과 설정")]
    public Color gradientColorA = Color.red;
    public Color gradientColorB = Color.blue;
    [Range(0.1f, 10f)] public float gradientSpeed = 1f;
    [Range(0.1f, 5f)] public float gradientWidth = 1f;

    [Header("Skew 효과 설정")]
    [Range(0.1f, 20f)] public float skewSpeed = 5f;
    [Range(0.1f, 50f)] public float skewIntensity = 10f;

    [Header("Fade In 효과 설정")]
    public Ease fadeInEase = Ease.EaseOutCubic;
    [Range(0.1f, 5f)] public float fadeInDuration = 1.0f;
    [Range(0.01f, 1f)] public float fadeInDelay = 0.05f;

    [Header("Slide In 효과 설정")]
    public Ease slideInEase = Ease.EaseOutBack;
    public SlideDirection slideInDirection = SlideDirection.FromBottom;
    [Range(1f, 200f)] public float slideInDistance = 50f;
    [Range(0.1f, 5f)] public float slideInDuration = 0.5f;
    [Range(0.01f, 1f)] public float slideInDelay = 0.03f;
    [Range(0f, 2f)] public float slideInAnticipation = 1.7f; // EaseIn/OutBack에서 사용되는 값

    [Header("Spin In 효과 설정")]
    public Ease spinInEase = Ease.EaseOutCubic;
    [Range(0.1f, 5f)] public float spinInDuration = 0.5f;
    [Range(0.01f, 1f)] public float spinInDelay = 0.05f;

    [Header("Typing 효과 설정")]
    [Tooltip("Default Animation Type이 Typing일 경우에만 작동합니다.")]
    [Range(1f, 100f)] public float typingSpeed = 20f;

    [Header("Hover Interaction")]
    [Tooltip("마우스 호버 효과를 활성화합니다.")]
    public bool enableHoverEffect = true;
    [Tooltip("마우스를 올렸을 때 적용할 애니메이션 타입입니다.")]
    public AnimationType hoverAnimationType = AnimationType.Pulse;
    [Tooltip("호버 효과의 강도/크기 입니다. (Pulse, Bounce 등에 사용)")]
    [Range(0.1f, 3f)] public float hoverMagnitude = 1.2f;

    [Header("Scale Correction")]
    [Tooltip("월드 스페이스 TextMeshPro의 애니메이션 강도를 조절하기 위한 배율입니다. UI의 경우 1, 월드 스페이스의 경우 0.01 ~ 0.1 사이의 작은 값을 권장합니다.")]
    public float worldSpaceScaleFactor = 0.05f;

    #endregion

    // =================================================================================
    #region Private Member Variables (Runtime)
    // =================================================================================

    /// <summary>
    /// 대상 TextMeshPro 컴포넌트입니다.
    /// </summary>
    private TMP_Text m_textComponent;

    /// <summary>
    /// 현재 애니메이션이 재생 중인지 여부를 나타냅니다.
    /// </summary>
    private bool isAnimating = false;

    /// <summary>
    /// 현재 실행 중인 메인 애니메이션 코루틴입니다.
    /// </summary>
    private Coroutine animationCoroutine;

    /// <summary>
    /// 텍스트의 원본 정점(vertex) 위치 데이터를 저장합니다. 애니메이션 계산의 기준이 됩니다.
    /// </summary>
    private Vector3[] originalVertices;

    /// <summary>
    /// 텍스트의 원본 색상 데이터를 저장합니다.
    /// </summary>
    private Color32[] originalColors;

    /// <summary>
    /// 파싱된 애니메이션 태그 정보를 저장하는 리스트입니다.
    /// </summary>
    private List<AnimationSegment> animationSegments = new List<AnimationSegment>();

    /// <summary>
    /// 1회성 등장 애니메이션이 시작된 시간입니다.
    /// </summary>
    private float animationStartTime;

    /// <summary>
    /// 마우스 커서가 현재 위에 있는 글자의 인덱스입니다. (-1이면 호버된 글자 없음)
    /// </summary>
    private int hoveredCharIndex = -1;

    /// <summary>
    /// UI 또는 월드 스페이스 환경에 따라 실제 애니메이션 강도에 적용될 배율입니다.
    /// </summary>
    private float m_effectiveScale = 1.0f;

    /// <summary>
    /// 텍스트가 외부에서 변경되었는지 감지하기 위해 이전 텍스트를 저장합니다.
    /// </summary>
    private string m_previousText;

    #endregion

    // =================================================================================
    #region Unity Event Functions
    // =================================================================================

    /// <summary>
    /// 컴포넌트가 처음 활성화될 때 호출됩니다. 컴포넌트 초기화 및 환경 감지를 수행합니다.
    /// </summary>
    private void Awake()
    {
        m_textComponent = GetComponent<TMP_Text>();

        // 텍스트 변경 감지를 위해 초기 텍스트를 저장합니다.
        m_previousText = m_textComponent.text;

        // 부모 중에 Canvas 컴포넌트가 있는지 여부로 UI/월드 스페이스 환경을 감지하고, 그에 맞는 배율(scale)을 설정합니다.
        if (GetComponentInParent<Canvas>() == null)
        {
            // 부모에 Canvas가 없으면 월드 스페이스 TextMeshPro로 판단합니다.
            m_effectiveScale = worldSpaceScaleFactor;
        }
        else
        {
            // 부모에 Canvas가 있으면 UI TextMeshProUGUI로 판단합니다.
            m_effectiveScale = 1.0f;
        }

        if (playOnAwake)
        {
            // 컴포넌트에 이미 있는 텍스트를 파싱하여 애니메이션을 시작합니다.
            SetText(m_textComponent.text);
        }
    }

    /// <summary>
    /// 매 프레임마다 호출됩니다. 애니메이션이 활성화 상태일 때 텍스트 메쉬를 업데이트합니다.
    /// </summary>
    private void Update()
    {
        // 텍스트가 외부 스크립트나 인스펙터에서 직접 변경되었는지 감지합니다.
        if (m_textComponent.text != m_previousText)
        {
            // 텍스트가 변경되었으므로, 모든 애니메이션 데이터와 상태를 초기화하고
            // 새 텍스트를 기준으로 애니메이션을 다시 시작합니다.
            SetText(m_textComponent.text);
            return; // SetText가 모든 것을 처리했으므로 이번 프레임의 나머지 Update 로직은 건너뜁니다.
        }

        if (!isAnimating) return;

        m_textComponent.ForceMeshUpdate();
        var textInfo = m_textComponent.textInfo;

        if (textInfo.characterCount == 0) return;

        // 원본 메쉬 데이터가 유효한지 확인하고, 유효하지 않으면 다시 생성합니다.
        if (originalVertices == null || originalColors == null || originalVertices.Length != textInfo.meshInfo[0].vertices.Length)
        {
            StartCoroutine(ForceUpdateAndStoreMeshData());
            return;
        }

        // 매 프레임 원본 데이터로부터 메쉬 정보를 복사하여 애니메이션 계산을 시작합니다.
        var meshInfo = textInfo.meshInfo[0];
        if (meshInfo.vertices.Length != originalVertices.Length) return; // 텍스트 변경 중 오류 방지

        System.Array.Copy(originalVertices, meshInfo.vertices, originalVertices.Length);
        System.Array.Copy(originalColors, meshInfo.colors32, originalColors.Length);

        // 1. 기본/태그 애니메이션을 적용합니다.
        // 태그가 적용된 세그먼트부터 처리
        foreach (var segment in animationSegments)
        {
            for (int i = segment.StartIndex; i < segment.EndIndex; i++)
            {
                ApplyAnimationToCharacter(i, segment.Type, textInfo, meshInfo.vertices, meshInfo.colors32, false);
            }
        }
        // 태그가 없는 부분에 기본 애니메이션 적용
        if (defaultAnimationType != AnimationType.None)
        {
            for (int i = 0; i < textInfo.characterCount; i++)
            {
                if (!IsCharacterInTaggedSegment(i))
                {
                    ApplyAnimationToCharacter(i, defaultAnimationType, textInfo, meshInfo.vertices, meshInfo.colors32, false);
                }
            }
        }

        // 2. 호버 효과가 있다면 기존 애니메이션 위에 덮어씁니다.
        if (enableHoverEffect && hoveredCharIndex != -1)
        {
            // 호버된 글자의 정점 정보만 원본으로 되돌린 후 효과를 적용합니다.
            ResetCharacterVertices(hoveredCharIndex, textInfo, meshInfo.vertices);
            ApplyAnimationToCharacter(hoveredCharIndex, hoverAnimationType, textInfo, meshInfo.vertices, meshInfo.colors32, true);
        }


        // 수정된 메쉬 정보를 TextMeshPro 컴포넌트에 다시 적용합니다.
        for (int i = 0; i < textInfo.meshInfo.Length; i++)
        {
            var currentMeshInfo = textInfo.meshInfo[i];
            if (i == 0) // 메인 메쉬(0번)만 업데이트합니다.
            {
                currentMeshInfo.mesh.vertices = meshInfo.vertices;
                currentMeshInfo.mesh.colors32 = meshInfo.colors32;
                m_textComponent.UpdateGeometry(currentMeshInfo.mesh, i);
            }
            // 색상 데이터가 변경되었으므로 업데이트 플래그를 전달합니다.
            if (currentMeshInfo.colors32 != null)
            {
                m_textComponent.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
            }
        }
    }

    /// <summary>
    /// 마우스 포인터가 이 UI 요소 영역에 들어왔을 때 호출됩니다. (IPointerEnterHandler 인터페이스 구현)
    /// </summary>
    /// <param name="eventData">이벤트 데이터입니다.</param>
    public void OnPointerEnter(PointerEventData eventData)
    {
        // 현재는 특별한 로직이 없지만, 향후 확장을 위해 인터페이스를 유지합니다.
    }

    /// <summary>
    /// 마우스 포인터가 이 UI 요소 영역에서 벗어났을 때 호출됩니다. (IPointerExitHandler 인터페이스 구현)
    /// </summary>
    /// <param name="eventData">이벤트 데이터입니다.</param>
    public void OnPointerExit(PointerEventData eventData)
    {
        hoveredCharIndex = -1; // 마우스가 영역을 벗어나면 호버 인덱스를 초기화합니다.
    }

    /// <summary>
    /// 마우스 포인터가 이 UI 요소 위에서 움직일 때 호출됩니다. (IPointerMoveHandler 인터페이스 구현)
    /// </summary>
    /// <param name="eventData">이벤트 데이터입니다.</param>
    public void OnPointerMove(PointerEventData eventData)
    {
        if (!enableHoverEffect) return;

        // 화면 좌표(마우스 위치)와 교차하는 가장 가까운 글자의 인덱스를 찾습니다.
        int charIndex = TMP_TextUtilities.FindIntersectingCharacter(m_textComponent, Input.mousePosition, null, true);

        // 찾은 글자가 유효하고, 이전과 다른 글자일 경우 호버 인덱스를 업데이트합니다.
        if (charIndex != -1 && charIndex < m_textComponent.textInfo.characterCount)
        {
            if (hoveredCharIndex != charIndex)
            {
                hoveredCharIndex = charIndex;
            }
        }
        else
        {
            hoveredCharIndex = -1; // 유효하지 않으면 호버를 해제합니다.
        }
    }

    #endregion

    // =================================================================================
    #region Public Methods
    // =================================================================================

    /// <summary>
    /// [수정됨] 새로운 텍스트를 설정하고 애니메이션을 처음부터 재생합니다.
    /// 텍스트 변경 시 모든 데이터를 안정적으로 초기화하고 다시 시작하도록 개선되었습니다.
    /// </summary>
    /// <param name="taggedText">애니메이션 태그가 포함된 텍스트입니다.</param>
    public void SetText(string taggedText)
    {
        // 이전 애니메이션 세그먼트 정보를 초기화합니다.
        animationSegments.Clear();

        // 태그를 파싱하여 순수 텍스트를 추출합니다.
        string cleanText = ParseTaggedText(taggedText);

        // TextMeshPro 컴포넌트의 텍스트를 설정합니다.
        m_textComponent.text = cleanText;

        // 변경된 텍스트를 m_previousText에 저장하여, Update()에서 불필요한 재실행을 방지합니다.
        m_previousText = cleanText;

        // 애니메이션을 처음부터 다시 시작합니다. Play() 내부에서 Stop()이 호출되어 기존 상태를 정리합니다.
        Play();
    }

    /// <summary>
    /// 현재 텍스트로 애니메이션을 시작하거나 재시작합니다.
    /// </summary>
    public void Play()
    {
        Stop(); // 기존 애니메이션이 있다면 중지합니다.
        originalVertices = null;
        originalColors = null;
        OnAnimationStart?.Invoke(); // 시작 이벤트를 호출합니다.

        // Typing 효과는 다른 애니메이션과 독립적으로 작동하는 특수 효과로 처리합니다.
        if (defaultAnimationType == AnimationType.Typing)
        {
            animationCoroutine = StartCoroutine(TypingEffect());
            return;
        }

        isAnimating = true;
        animationStartTime = Time.time;
        StartCoroutine(ForceUpdateAndStoreMeshData());

        // 1회성 애니메이션(FadeIn 등)이 있는지 확인하고, 있다면 완료 시점을 체크하는 코루틴을 실행합니다.
        if (HasOneShotAnimation())
        {
            animationCoroutine = StartCoroutine(CheckForCompletion());
        }
    }

    /// <summary>
    /// 현재 재생 중인 모든 애니메이션을 중지하고 텍스트를 원상태로 복구합니다.
    /// </summary>
    public void Stop()
    {
        isAnimating = false;
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }
        ResetText();
    }
    #endregion

    // =================================================================================
    #region Private Methods
    // =================================================================================

    /// <summary>
    /// 태그가 포함된 텍스트를 파싱하여 순수 텍스트와 애니메이션 세그먼트 정보를 분리합니다.
    /// </summary>
    /// <param name="taggedText">태그가 포함된 원본 텍스트입니다.</param>
    /// <returns>태그가 제거된 순수 텍스트를 반환합니다.</returns>
    private string ParseTaggedText(string taggedText)
    {
        if (string.IsNullOrEmpty(taggedText)) return string.Empty;

        // 정규식 패턴: <태그>(내용)</태그>
        string pattern = @"<(\w+)>(.*?)</\1>";
        StringBuilder cleanTextBuilder = new StringBuilder();
        int lastIndex = 0; // 마지막으로 처리된 텍스트의 인덱스

        foreach (Match match in Regex.Matches(taggedText, pattern))
        {
            // 태그 이전의 순수 텍스트를 추가
            cleanTextBuilder.Append(taggedText.Substring(lastIndex, match.Index - lastIndex));

            string tagName = match.Groups[1].Value.ToLower(); // 태그 이름 (소문자)
            string content = match.Groups[2].Value; // 태그 안의 내용

            if (tagName == "typing")
            {
                Debug.LogWarning("[ProTextAnimator] <typing> 태그는 지원하지 않습니다. 대신 'Default Animation Type'을 사용해주세요.");
                cleanTextBuilder.Append(content); // 타이핑 태그는 무시하고 내용만 추가
                lastIndex = match.Index + match.Length;
                continue;
            }

            AnimationType type = ToAnimationType(tagName); // 태그 이름을 AnimationType으로 변환

            if (type != AnimationType.None)
            {
                int startIndex = cleanTextBuilder.Length; // 현재까지의 순수 텍스트 길이가 시작 인덱스
                string cleanContent = Regex.Replace(content, "<.*?>", String.Empty); // 태그 안의 내용에서 중첩 태그 제거
                int endIndex = startIndex + cleanContent.Length; // 끝 인덱스 계산
                animationSegments.Add(new AnimationSegment { Type = type, StartIndex = startIndex, EndIndex = endIndex });
            }

            cleanTextBuilder.Append(content); // (중첩 태그 파싱을 위해 원본 content를 일단 추가)
            lastIndex = match.Index + match.Length; // 다음 검색 위치 업데이트
        }

        // 마지막 태그 이후의 나머지 텍스트 추가
        cleanTextBuilder.Append(taggedText.Substring(lastIndex));

        // 최종적으로 빌드된 텍스트에서 모든 태그를 제거하여 순수 텍스트만 반환
        return Regex.Replace(cleanTextBuilder.ToString(), "<.*?>", string.Empty);
    }

    /// <summary>
    /// 특정 인덱스의 글자에 지정된 애니메이션 효과를 적용합니다.
    /// </summary>
    /// <param name="charIndex">글자 인덱스입니다.</param>
    /// <param name="animType">적용할 애니메이션 타입입니다.</param>
    /// <param name="textInfo">TMP_TextInfo 객체입니다.</param>
    /// <param name="vertices">수정할 정점 배열입니다.</param>
    /// <param name="colors">수정할 색상 배열입니다.</param>
    /// <param name="isHoverEffect">호버 효과인지 여부입니다. 호버 효과는 일부 파라미터를 다르게 사용합니다.</param>
    private void ApplyAnimationToCharacter(int charIndex, AnimationType animType, TMP_TextInfo textInfo, Vector3[] vertices, Color32[] colors, bool isHoverEffect)
    {
        if (charIndex >= textInfo.characterCount) return;

        var charInfo = textInfo.characterInfo[charIndex];
        if (!charInfo.isVisible) return; // 보이지 않는 글자(공백 등)는 건너뜁니다.

        int vertexIndex = charInfo.vertexIndex; // 글자의 첫 번째 정점 인덱스
        // 글자의 중심점 계산
        Vector3 center = (vertices[vertexIndex + 0] + vertices[vertexIndex + 2]) / 2;

        switch (animType)
        {
            // 반복 애니메이션
            case AnimationType.Wave: ApplyWave(vertices, vertexIndex, charIndex); break;
            case AnimationType.Jitter: ApplyJitter(vertices, vertexIndex, charIndex); break;
            case AnimationType.Pulse: ApplyPulse(vertices, vertexIndex, center, charIndex, isHoverEffect); break;
            case AnimationType.Rainbow: ApplyRainbow(colors, vertexIndex, charIndex); break;
            case AnimationType.Bounce: ApplyBounce(vertices, vertexIndex, charIndex, isHoverEffect); break;
            case AnimationType.Wobble: ApplyWobble(vertices, vertexIndex, center, charIndex); break;
            case AnimationType.Glitch: ApplyGlitch(vertices, vertexIndex, charIndex); break;
            case AnimationType.GradientSweep: ApplyGradientSweep(colors, vertexIndex, center); break;
            case AnimationType.Skew: ApplySkew(vertices, vertexIndex, charIndex); break;

            // 1회성 등장 애니메이션 (호버 효과로는 작동하지 않음)
            case AnimationType.FadeIn: if (!isHoverEffect) ApplyFadeIn(colors, vertexIndex, charIndex); break;
            case AnimationType.SlideIn: if (!isHoverEffect) ApplySlideIn(vertices, colors, vertexIndex, charIndex); break;
            case AnimationType.SpinIn: if (!isHoverEffect) ApplySpinIn(vertices, colors, vertexIndex, center, charIndex); break;
        }
    }

    /// <summary>
    /// 텍스트의 모든 애니메이션 효과를 제거하고 원본 상태로 되돌립니다.
    /// </summary>
    private void ResetText()
    {
        if (m_textComponent == null) return;

        if (defaultAnimationType == AnimationType.Typing)
        {
            m_textComponent.maxVisibleCharacters = int.MaxValue; // 타이핑 중이었다면 모든 글자 표시
        }

        if (originalVertices == null || originalColors == null) return; // 원본 데이터가 없으면 복구 불가

        m_textComponent.ForceMeshUpdate();
        var textInfo = m_textComponent.textInfo;
        if (textInfo.characterCount == 0 || textInfo.meshInfo.Length == 0) return;

        var meshInfo = textInfo.meshInfo[0];
        if (meshInfo.vertices.Length != originalVertices.Length) return; // 원본과 현재 메쉬가 다르면 중단

        // 원본 정점과 색상으로 복구
        meshInfo.mesh.vertices = originalVertices;
        meshInfo.mesh.colors32 = originalColors;
        m_textComponent.UpdateGeometry(meshInfo.mesh, 0); // 메쉬 업데이트
    }

    /// <summary>
    /// 특정 글자의 정점 위치만 원본 상태로 되돌립니다. (호버 효과 적용 전에 호출됩니다.)
    /// </summary>
    /// <param name="charIndex">리셋할 글자의 인덱스입니다.</param>
    /// <param name="textInfo">TMP_TextInfo 객체입니다.</param>
    /// <param name="vertices">수정할 정점 배열입니다.</param>
    private void ResetCharacterVertices(int charIndex, TMP_TextInfo textInfo, Vector3[] vertices)
    {
        if (charIndex >= textInfo.characterCount) return;
        var charInfo = textInfo.characterInfo[charIndex];
        if (!charInfo.isVisible) return;
        int vertexIndex = charInfo.vertexIndex;

        // 해당 글자의 정점 4개를 원본 위치로 복구
        for (int i = 0; i < 4; i++)
        {
            vertices[vertexIndex + i] = originalVertices[vertexIndex + i];
        }
    }

    /// <summary>
    /// 특정 글자가 태그로 감싸인 구간에 포함되는지 확인합니다.
    /// </summary>
    /// <param name="charIndex">확인할 글자의 인덱스입니다.</param>
    /// <returns>태그 구간에 포함되면 true를 반환합니다.</returns>
    private bool IsCharacterInTaggedSegment(int charIndex)
    {
        foreach (var segment in animationSegments)
        {
            if (charIndex >= segment.StartIndex && charIndex < segment.EndIndex)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 특정 글자가 1회성 애니메이션 태그 구간에 있는지 확인합니다.
    /// </summary>
    /// <param name="charIndex">확인할 글자의 인덱스입니다.</param>
    /// <returns>1회성 애니메이션 태그 구간에 포함되면 true를 반환합니다.</returns>
    private bool IsCharacterInTaggedSegmentWithOneShot(int charIndex)
    {
        foreach (var segment in animationSegments)
        {
            if (charIndex >= segment.StartIndex && charIndex < segment.EndIndex && IsOneShot(segment.Type))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 문자열 형태의 태그 이름을 AnimationType 열거형으로 변환합니다.
    /// </summary>
    /// <param name="tagName">변환할 태그 이름입니다.</param>
    /// <returns>변환된 AnimationType을 반환합니다. 실패 시 None 반환.</returns>
    private AnimationType ToAnimationType(string tagName)
    {
        try
        {
            // 태그 이름의 첫 글자를 대문자로 변경 (e.g., "wave" -> "Wave")
            string enumName = char.ToUpper(tagName[0]) + tagName.Substring(1);
            return (AnimationType)Enum.Parse(typeof(AnimationType), enumName);
        }
        catch (ArgumentException)
        {
            Debug.LogWarning($"[ProTextAnimator] 알 수 없는 태그: <{tagName}>. 무시합니다.");
            return AnimationType.None;
        }
    }

    /// <summary>
    /// 현재 설정된 애니메이션 중에 1회성(등장) 애니메이션이 포함되어 있는지 확인합니다.
    /// </summary>
    /// <returns>1회성 애니메이션이 있으면 true를 반환합니다.</returns>
    private bool HasOneShotAnimation()
    {
        if (IsOneShot(defaultAnimationType)) return true;
        foreach (var segment in animationSegments)
        {
            if (IsOneShot(segment.Type)) return true;
        }
        return false;
    }

    /// <summary>
    /// 특정 애니메이션 타입이 1회성인지 확인하는 헬퍼 함수입니다.
    /// </summary>
    /// <param name="type">확인할 애니메이션 타입입니다.</param>
    /// <returns>1회성이면 true를 반환합니다.</returns>
    private bool IsOneShot(AnimationType type)
    {
        return type == AnimationType.FadeIn || type == AnimationType.SlideIn || type == AnimationType.SpinIn;
    }

    #endregion

    // =================================================================================
    #region Animation Implementations
    // =================================================================================

    // --- 반복 애니메이션 ---

    /// <summary>
    /// Wave (물결) 효과 적용
    /// </summary>
    private void ApplyWave(Vector3[] vertices, int index, int charIndex)
    {
        float effectiveAmplitude = waveAmplitude * m_effectiveScale; // 환경 배율 적용
        float yOffset = Mathf.Sin(Time.time * waveSpeed + charIndex * waveFrequency) * effectiveAmplitude;
        for (int i = 0; i < 4; i++) vertices[index + i] += new Vector3(0, yOffset, 0);
    }

    /// <summary>
    /// Jitter (흔들림) 효과 적용
    /// </summary>
    private void ApplyJitter(Vector3[] vertices, int index, int charIndex)
    {
        float effectiveIntensity = jitterIntensity * m_effectiveScale; // 환경 배율 적용
        float xOffset, yOffset;
        if (jitterPerFrame)
        {
            // 매 프레임 완전 랜덤
            xOffset = Random.Range(-1f, 1f);
            yOffset = Random.Range(-1f, 1f);
        }
        else
        {
            // Perlin Noise를 사용한 부드러운 랜덤
            xOffset = (Mathf.PerlinNoise(Time.time * 5f + charIndex, 0) * 2f - 1f);
            yOffset = (Mathf.PerlinNoise(0, Time.time * 5f + charIndex) * 2f - 1f);
        }
        for (int i = 0; i < 4; i++) vertices[index + i] += new Vector3(xOffset, yOffset, 0) * effectiveIntensity;
    }

    /// <summary>
    /// Pulse (맥박) 효과 적용
    /// </summary>
    private void ApplyPulse(Vector3[] vertices, int index, Vector3 center, int charIndex, bool isHover)
    {
        float magnitude = isHover ? (hoverMagnitude - 1f) : pulseMagnitude;
        float speed = isHover ? pulseSpeed * 2f : pulseSpeed; // 호버 시 더 빠르게
        float scale = 1.0f + Mathf.Sin(Time.time * speed + charIndex * 0.5f) * magnitude;
        // 중심점을 기준으로 확대/축소
        for (int i = 0; i < 4; i++)
        {
            vertices[index + i] = (vertices[index + i] - center) * scale + center;
        }
    }

    /// <summary>
    /// Rainbow (무지개) 효과 적용
    /// </summary>
    private void ApplyRainbow(Color32[] colors, int vertexIndex, int charIndex)
    {
        // HSV 색상 공간을 사용하여 색상을 계산 (H 값만 변경)
        Color c = Color.HSVToRGB((Time.time * rainbowSpeed + charIndex * 0.1f) % 1f, 1f, 1f);
        c.a = colors[vertexIndex].a / 255f; // 원본 알파값 유지
        for (int i = 0; i < 4; i++) colors[vertexIndex + i] = (Color32)c;
    }

    /// <summary>
    /// Bounce (통통 튀김) 효과 적용
    /// </summary>
    private void ApplyBounce(Vector3[] vertices, int index, int charIndex, bool isHover)
    {
        float effectiveAmplitude = (isHover ? hoverMagnitude * 10f : bounceAmplitude) * m_effectiveScale; // 환경 배율 적용
        float yOffset = Mathf.Abs(Mathf.Sin(Time.time * bounceSpeed + charIndex * 0.5f)) * effectiveAmplitude; // Abs로 항상 위로 튀도록
        for (int i = 0; i < 4; i++) vertices[index + i] += new Vector3(0, yOffset, 0);
    }

    /// <summary>
    /// Wobble (비틀거림) 효과 적용
    /// </summary>
    private void ApplyWobble(Vector3[] vertices, int index, Vector3 center, int charIndex)
    {
        float angle = Mathf.Sin(Time.time * wobbleSpeed + charIndex * 0.5f) * wobbleAngle;
        Quaternion rotation = Quaternion.Euler(0, 0, angle);
        // 중심점을 기준으로 회전
        for (int i = 0; i < 4; i++)
        {
            vertices[index + i] = rotation * (vertices[index + i] - center) + center;
        }
    }

    /// <summary>
    /// Glitch (글리치) 효과 적용
    /// </summary>
    private void ApplyGlitch(Vector3[] vertices, int index, int charIndex)
    {
        if (Random.value < glitchFrequency) // 낮은 확률로 발생
        {
            float effectiveIntensity = glitchIntensity * m_effectiveScale; // 환경 배율 적용
            Vector3 offset = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * effectiveIntensity;
            for (int i = 0; i < 4; i++) vertices[index + i] += offset;
        }
    }

    /// <summary>
    /// Gradient Sweep (그라데이션 쓸기) 효과 적용
    /// </summary>
    private void ApplyGradientSweep(Color32[] colors, int vertexIndex, Vector3 center)
    {
        float sweepPos = Time.time * gradientSpeed;
        float charPos = (center.x - originalVertices[vertexIndex].x) / 100f; // (월드/로컬 X좌표에 따라 위치 결정)
        float gradientPos = Mathf.Repeat(sweepPos + charPos * gradientWidth, 1f);
        Color c = Color.Lerp(gradientColorA, gradientColorB, gradientPos);
        c.a = colors[vertexIndex].a / 255f; // 원본 알파값 유지
        for (int i = 0; i < 4; i++) colors[vertexIndex + i] = (Color32)c;
    }

    /// <summary>
    /// Skew (기울임) 효과 적용
    /// </summary>
    private void ApplySkew(Vector3[] vertices, int index, int charIndex)
    {
        float effectiveIntensity = skewIntensity * m_effectiveScale; // 환경 배율 적용
        float skewAmount = Mathf.Sin(Time.time * skewSpeed + charIndex * 0.5f) * effectiveIntensity;
        Vector3 offset = new Vector3(skewAmount, 0, 0);
        // 상단 정점(1, 2)과 하단 정점(0, 3)을 반대 방향으로 밀어 기울임
        vertices[index + 1] += offset; // Top-Left
        vertices[index + 2] += offset; // Top-Right
        vertices[index + 0] -= offset; // Bottom-Left
        vertices[index + 3] -= offset; // Bottom-Right
    }


    // --- 1회성 등장 애니메이션 ---

    /// <summary>
    /// Fade In (페이드 인) 효과 적용
    /// </summary>
    private void ApplyFadeIn(Color32[] colors, int vertexIndex, int charIndex)
    {
        byte originalAlpha = originalColors[vertexIndex].a;
        if (originalAlpha == 0) return;

        float charStartTime = charIndex * fadeInDelay; // 글자마다 시작 시간 차등
        float elapsedTime = Time.time - (animationStartTime + charStartTime);
        float t = Mathf.Clamp01(elapsedTime / fadeInDuration);
        float progress = EasingFunctions.Apply(fadeInEase, t); // 이징 적용

        byte alpha = (byte)(progress * originalAlpha);
        for (int i = 0; i < 4; i++) colors[vertexIndex + i].a = alpha;
    }

    /// <summary>
    /// Slide In (슬라이드 인) 효과 적용
    /// </summary>
    private void ApplySlideIn(Vector3[] vertices, Color32[] colors, int vertexIndex, int charIndex)
    {
        float charStartTime = charIndex * slideInDelay;
        float elapsedTime = Time.time - (animationStartTime + charStartTime);
        float t = Mathf.Clamp01(elapsedTime / slideInDuration);
        float progress = EasingFunctions.Apply(slideInEase, t, slideInAnticipation); // 이징 적용 (Anticipation 값 전달)

        // Alpha (페이드인도 동시에 적용)
        byte originalAlpha = originalColors[vertexIndex].a;
        byte alpha = (byte)(progress * originalAlpha);
        for (int i = 0; i < 4; i++) colors[vertexIndex + i].a = alpha;

        // Position
        Vector3 startOffset = Vector3.zero;
        float effectiveDistance = slideInDistance * m_effectiveScale; // 환경 배율 적용
        switch (slideInDirection)
        {
            case SlideDirection.FromBottom: startOffset = new Vector3(0, -effectiveDistance, 0); break;
            case SlideDirection.FromTop: startOffset = new Vector3(0, effectiveDistance, 0); break;
            case SlideDirection.FromLeft: startOffset = new Vector3(-effectiveDistance, 0, 0); break;
            case SlideDirection.FromRight: startOffset = new Vector3(effectiveDistance, 0, 0); break;
        }
        Vector3 finalOffset = Vector3.Lerp(startOffset, Vector3.zero, progress); // 시작 위치에서 0으로 이동
        for (int i = 0; i < 4; i++) vertices[vertexIndex + i] += finalOffset;
    }

    /// <summary>
    /// Spin In (회전하며 등장) 효과 적용
    /// </summary>
    private void ApplySpinIn(Vector3[] vertices, Color32[] colors, int vertexIndex, Vector3 center, int charIndex)
    {
        float charStartTime = charIndex * spinInDelay;
        float elapsedTime = Time.time - (animationStartTime + charStartTime);
        float t = Mathf.Clamp01(elapsedTime / spinInDuration);
        float progress = EasingFunctions.Apply(spinInEase, t); // 이징 적용

        // Alpha (페이드인도 동시에 적용)
        byte originalAlpha = originalColors[vertexIndex].a;
        byte alpha = (byte)(progress * originalAlpha);
        for (int i = 0; i < 4; i++) colors[vertexIndex + i].a = alpha;

        // Rotation
        float angle = Mathf.Lerp(360f, 0f, progress); // 360도에서 0도로 회전
        Quaternion rotation = Quaternion.Euler(0, 0, angle);
        for (int i = 0; i < 4; i++)
        {
            // 원본 위치를 기준으로 회전 (현재 위치를 기준으로 하면 누적되어 이상해짐)
            vertices[vertexIndex + i] = rotation * (originalVertices[vertexIndex + i] - center) + center;
        }
    }


    #endregion

    // =================================================================================
    #region Coroutines
    // =================================================================================

    /// <summary>
    /// TextMeshPro가 메쉬를 완전히 생성할 때까지 기다린 후(한 프레임), 원본 메쉬 데이터를 저장합니다.
    /// </summary>
    private IEnumerator ForceUpdateAndStoreMeshData()
    {
        // 한 프레임을 기다려 TMP가 메쉬를 완전히 생성하도록 합니다.
        yield return null;
        m_textComponent.ForceMeshUpdate();

        var textInfo = m_textComponent.textInfo;
        if (textInfo.characterCount == 0 || textInfo.meshInfo.Length == 0) yield break;

        var meshInfo = textInfo.meshInfo[0];
        originalVertices = (Vector3[])meshInfo.vertices.Clone(); // 원본 정점 복사
        originalColors = (Color32[])meshInfo.colors32.Clone(); // 원본 색상 복사
    }

    /// <summary>
    /// 타이핑 효과를 구현하는 코루틴입니다.
    /// </summary>
    private IEnumerator TypingEffect()
    {
        isAnimating = true;
        m_textComponent.maxVisibleCharacters = 0; // 모든 글자를 숨깁니다.
        yield return new WaitForSeconds(0.1f); // 텍스트가 업데이트될 시간을 줍니다.

        int totalVisibleCharacters = m_textComponent.textInfo.characterCount;
        int counter = 0;
        while (counter <= totalVisibleCharacters)
        {
            m_textComponent.maxVisibleCharacters = counter; // 보이는 글자 수를 1씩 늘립니다.
            counter++;
            yield return new WaitForSeconds(1f / typingSpeed); // 설정된 속도만큼 대기
        }
        isAnimating = false;
        OnAnimationComplete?.Invoke(); // 완료 이벤트를 호출합니다.
    }

    /// <summary>
    /// 모든 1회성 애니메이션이 완료되었는지 주기적으로 확인하고, 완료 시 콜백을 호출합니다.
    /// </summary>
    private IEnumerator CheckForCompletion()
    {
        float maxDuration = 0;
        // 가장 오래 걸리는 애니메이션의 총 시간을 계산합니다.
        for (int i = 0; i < m_textComponent.textInfo.characterCount; i++)
        {
            if (IsOneShot(defaultAnimationType) || IsCharacterInTaggedSegmentWithOneShot(i))
            {
                // TODO: 각 효과별(Fade, Slide, Spin) 지속시간과 딜레이를 정확히 계산해야 함
                // 여기서는 가장 긴 fadeIn을 기준으로 근사합니다.
                maxDuration = Mathf.Max(maxDuration, i * fadeInDelay + fadeInDuration);
                // (SlideIn, SpinIn의 딜레이와 지속시간도 비교해야 함)
                maxDuration = Mathf.Max(maxDuration, i * slideInDelay + slideInDuration);
                maxDuration = Mathf.Max(maxDuration, i * spinInDelay + spinInDuration);
            }
        }
        // 계산된 시간만큼 기다립니다.
        yield return new WaitForSeconds(maxDuration + 0.1f);

        OnAnimationComplete?.Invoke(); // 완료 이벤트를 호출합니다.

        // 반복 애니메이션이 없다면 애니메이션 상태를 비활성화 합니다.
        // (단, 1회성 애니메이션과 반복 애니메이션이 섞여있으면 계속 isAnimating = true 상태여야 함)
        // 이 로직은 단순화를 위해 생략되었으며, 현재는 1회성 애니메이션 완료 후에도 반복 애니메이션은 계속됩니다.
    }

    #endregion

    // =================================================================================
    #region Easing Functions
    // =================================================================================

    /// <summary>
    /// 애니메이션의 속도 곡선을 계산하는 정적 헬퍼 클래스입니다.
    /// 출처: https://easings.net/
    /// </summary>
    private static class EasingFunctions
    {
        /// <summary>
        /// 지정된 이징 함수를 적용하여 값을 반환합니다.
        /// </summary>
        /// <param name="ease">적용할 이징 타입</param>
        /// <param name="t">시간 (0.0 ~ 1.0)</param>
        /// <param name="anticipation">EaseIn/OutBack에서 사용되는 '당기는' 강도</param>
        /// <returns>변환된 값</returns>
        public static float Apply(Ease ease, float t, float anticipation = 1.70158f)
        {
            switch (ease)
            {
                case Ease.EaseInSine: return 1 - Mathf.Cos((t * Mathf.PI) / 2);
                case Ease.EaseOutSine: return Mathf.Sin((t * Mathf.PI) / 2);
                case Ease.EaseInOutSine: return -(Mathf.Cos(Mathf.PI * t) - 1) / 2;
                case Ease.EaseInQuad: return t * t;
                case Ease.EaseOutQuad: return 1 - (1 - t) * (1 - t);
                case Ease.EaseInOutQuad: return t < 0.5 ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;
                case Ease.EaseInCubic: return t * t * t;
                case Ease.EaseOutCubic: return 1 - Mathf.Pow(1 - t, 3);
                case Ease.EaseInOutCubic: return t < 0.5 ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;
                case Ease.EaseInQuart: return t * t * t * t;
                case Ease.EaseOutQuart: return 1 - Mathf.Pow(1 - t, 4);
                case Ease.EaseInOutQuart: return t < 0.5 ? 8 * t * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 4) / 2;
                case Ease.EaseInQuint: return t * t * t * t * t;
                case Ease.EaseOutQuint: return 1 - Mathf.Pow(1 - t, 5);
                case Ease.EaseInOutQuint: return t < 0.5 ? 16 * t * t * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 5) / 2;
                case Ease.EaseInExpo: return t == 0 ? 0 : Mathf.Pow(2, 10 * t - 10);
                case Ease.EaseOutExpo: return t == 1 ? 1 : 1 - Mathf.Pow(2, -10 * t);
                case Ease.EaseInOutExpo:
                    return t == 0 ? 0 : t == 1 ? 1 : t < 0.5 ? Mathf.Pow(2, 20 * t - 10) / 2
                        : (2 - Mathf.Pow(2, -20 * t + 10)) / 2;
                case Ease.EaseInCirc: return 1 - Mathf.Sqrt(1 - Mathf.Pow(t, 2));
                case Ease.EaseOutCirc: return Mathf.Sqrt(1 - Mathf.Pow(t - 1, 2));
                case Ease.EaseInOutCirc:
                    return t < 0.5 ? (1 - Mathf.Sqrt(1 - Mathf.Pow(2 * t, 2))) / 2
                        : (Mathf.Sqrt(1 - Mathf.Pow(-2 * t + 2, 2)) + 1) / 2;
                case Ease.EaseInBack:
                    float c1 = anticipation;
                    return (c1 + 1) * t * t * t - c1 * t * t;
                case Ease.EaseOutBack:
                    float c3 = anticipation;
                    return 1 + c3 * Mathf.Pow(t - 1, 3) + c3 * Mathf.Pow(t - 1, 2);
                case Ease.EaseInOutBack:
                    float c2 = anticipation * 1.525f;
                    return t < 0.5
                      ? (Mathf.Pow(2 * t, 2) * ((c2 + 1) * 2 * t - c2)) / 2
                      : (Mathf.Pow(2 * t - 2, 2) * ((c2 + 1) * (t * 2 - 2) + c2) + 2) / 2;
                case Ease.EaseInElastic:
                    float c4 = (2 * Mathf.PI) / 3;
                    return t == 0 ? 0 : t == 1 ? 1 : -Mathf.Pow(2, 10 * t - 10) * Mathf.Sin((t * 10 - 10.75f) * c4);
                case Ease.EaseOutElastic:
                    float c5 = (2 * Mathf.PI) / 3;
                    return t == 0 ? 0 : t == 1 ? 1 : Mathf.Pow(2, -10 * t) * Mathf.Sin((t * 10 - 0.75f) * c5) + 1;
                case Ease.EaseInOutElastic:
                    float c6 = (2 * Mathf.PI) / 4.5f;
                    return t == 0 ? 0 : t == 1 ? 1 : t < 0.5
                      ? -(Mathf.Pow(2, 20 * t - 10) * Mathf.Sin((20 * t - 11.125f) * c6)) / 2
                      : (Mathf.Pow(2, -20 * t + 10) * Mathf.Sin((20 * t - 11.125f) * c6)) / 2 + 1;
                case Ease.EaseInBounce: return 1 - Apply(Ease.EaseOutBounce, 1 - t);
                case Ease.EaseOutBounce:
                    float n1 = 7.5625f;
                    float d1 = 2.75f;
                    if (t < 1 / d1) return n1 * t * t;
                    else if (t < 2 / d1) return n1 * (t -= 1.5f / d1) * t + 0.75f;
                    else if (t < 2.5 / d1) return n1 * (t -= 2.25f / d1) * t + 0.9375f;
                    else return n1 * (t -= 2.625f / d1) * t + 0.984375f;
                case Ease.EaseInOutBounce:
                    return t < 0.5
                        ? (1 - Apply(Ease.EaseOutBounce, 1 - 2 * t)) / 2
                        : (1 + Apply(Ease.EaseOutBounce, 2 * t - 1)) / 2;
                default: return t; // Linear
            }
        }
    }
    #endregion
}


#if UNITY_EDITOR
/// <summary>
/// ProTextAnimator 컴포넌트를 위한 커스텀 에디터 스크립트입니다.
/// 인스펙터 창에서 효과별 설정을 접고 펼 수 있는 UI(Foldout)를 제공하여 가독성을 높입니다.
/// </summary>
[CustomEditor(typeof(ProTextAnimator))]
public class ProTextAnimatorEditor : Editor
{
    // =================================================================================
    #region Private Member Variables
    // =================================================================================

    /// <summary>
    /// 각 효과 설정 UI의 접힘/펼침 상태를 저장하는 딕셔너리입니다.
    /// Key: Foldout의 고유 이름 (e.g., "Wave")
    /// Value: 펼쳐져 있으면 true
    /// </summary>
    private Dictionary<string, bool> foldoutStates = new Dictionary<string, bool>();

    #endregion

    // =================================================================================
    #region Public Methods
    // =================================================================================

    /// <summary>
    /// 인스펙터 GUI를 그립니다. (Unity Editor가 호출)
    /// </summary>
    public override void OnInspectorGUI()
    {
        serializedObject.Update(); // 수정된 프로퍼티를 가져옵니다.
        ProTextAnimator animator = (ProTextAnimator)target; // 대상 컴포넌트를 가져옵니다.

        EditorGUILayout.LabelField("기본 설정", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("defaultAnimationType"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("playOnAwake"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("OnAnimationStart"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("OnAnimationComplete"));

        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField("에디터 테스트", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("taggedTextForEditor"), new GUIContent("Tagged Text"));
        if (GUILayout.Button("Apply Text from Editor Field"))
        {
            if (Application.isPlaying) // 플레이 모드에서만 작동
            {
                animator.SetText(animator.taggedTextForEditor);
            }
            else
            {
                Debug.LogWarning("[ProTextAnimator] 에디터 테스트는 플레이 모드에서만 가능합니다.");
            }
        }

        EditorGUILayout.Space(20);
        EditorGUILayout.LabelField("효과별 상세 설정", EditorStyles.boldLabel);

        // 모든 효과에 대한 설정 UI를 폴드아웃으로 표시합니다.
        DrawFoldout("Wave", "Wave 효과 설정", () => {
            DrawProperty("waveSpeed", "속도");
            DrawProperty("waveAmplitude", "높낮이");
            DrawProperty("waveFrequency", "빈도");
        });
        DrawFoldout("Jitter", "Jitter 효과 설정", () => {
            DrawProperty("jitterIntensity", "강도");
            DrawProperty("jitterPerFrame", "프레임마다 변경");
        });
        DrawFoldout("Pulse", "Pulse 효과 설정", () => {
            DrawProperty("pulseSpeed", "속도");
            DrawProperty("pulseMagnitude", "크기");
        });
        DrawFoldout("Rainbow", "Rainbow 효과 설정", () => {
            DrawProperty("rainbowSpeed", "색상 변경 속도");
        });
        DrawFoldout("Bounce", "Bounce 효과 설정", () => {
            DrawProperty("bounceSpeed", "속도");
            DrawProperty("bounceAmplitude", "높이");
        });
        DrawFoldout("Wobble", "Wobble 효과 설정", () => {
            DrawProperty("wobbleSpeed", "속도");
            DrawProperty("wobbleAngle", "최대 각도");
        });
        DrawFoldout("Glitch", "Glitch 효과 설정", () => {
            DrawProperty("glitchIntensity", "강도");
            DrawProperty("glitchFrequency", "빈도 (0~1)");
        });
        DrawFoldout("GradientSweep", "Gradient Sweep 효과 설정", () => {
            DrawProperty("gradientColorA", "색상 A");
            DrawProperty("gradientColorB", "색상 B");
            DrawProperty("gradientSpeed", "속도");
            DrawProperty("gradientWidth", "그라데이션 폭");
        });
        DrawFoldout("Skew", "Skew 효과 설정", () => {
            DrawProperty("skewSpeed", "속도");
            DrawProperty("skewIntensity", "강도");
        });
        DrawFoldout("FadeIn", "Fade In 효과 설정", () => {
            DrawProperty("fadeInEase", "이징(Easing)");
            DrawProperty("fadeInDuration", "나타나는 시간");
            DrawProperty("fadeInDelay", "글자 간 딜레이");
        });
        DrawFoldout("SlideIn", "Slide In 효과 설정", () => {
            DrawProperty("slideInEase", "이징(Easing)");
            DrawProperty("slideInDirection", "방향");
            DrawProperty("slideInDistance", "거리");
            DrawProperty("slideInDuration", "슬라이드 시간");
            DrawProperty("slideInDelay", "글자 간 딜레이");
            DrawProperty("slideInAnticipation", "앤티시페이션 강도");
        });
        DrawFoldout("SpinIn", "Spin In 효과 설정", () => {
            DrawProperty("spinInEase", "이징(Easing)");
            DrawProperty("spinInDuration", "회전 시간");
            DrawProperty("spinInDelay", "글자 간 딜레이");
        });
        DrawFoldout("Typing", "Typing 효과 설정", () => {
            DrawProperty("typingSpeed", "타이핑 속도 (글자/초)");
        });
        DrawFoldout("Hover", "Hover 효과 설정", () => {
            DrawProperty("enableHoverEffect", "활성화");
            DrawProperty("hoverAnimationType", "호버 애니메이션");
            DrawProperty("hoverMagnitude", "호버 효과 강도");
        });
        DrawFoldout("ScaleCorrection", "Scale Correction", () => {
            DrawProperty("worldSpaceScaleFactor", "월드 스페이스 배율");
        });


        serializedObject.ApplyModifiedProperties(); // 변경된 사항을 적용합니다.
    }

    #endregion

    // =================================================================================
    #region Private Methods
    // =================================================================================

    /// <summary>
    /// 인스펙터에 SerializedProperty 필드를 그리는 헬퍼 함수입니다.
    /// </summary>
    /// <param name="propertyName">프로퍼티 이름입니다.</param>
    /// <param name="label">인스펙터에 표시될 라벨입니다.</param>
    private void DrawProperty(string propertyName, string label)
    {
        EditorGUILayout.PropertyField(serializedObject.FindProperty(propertyName), new GUIContent(label));
    }

    /// <summary>
    /// 인스펙터에 Foldout(접고 펼치는) UI 그룹을 그리는 헬퍼 함수입니다.
    /// </summary>
    /// <param name="key">Foldout 상태를 식별하기 위한 고유 키입니다.</param>
    /// <param name="title">Foldout의 제목입니다.</param>
    /// <param name="content">Foldout이 펼쳐졌을 때 그릴 UI 콘텐츠(Action)입니다.</param>
    private void DrawFoldout(string key, string title, System.Action content)
    {
        if (!foldoutStates.ContainsKey(key))
        {
            foldoutStates[key] = false; // 기본값은 접힌 상태
        }

        // Foldout 헤더를 그리고, 펼침/접힘 상태를 업데이트합니다.
        foldoutStates[key] = EditorGUILayout.Foldout(foldoutStates[key], title, true, EditorStyles.foldoutHeader);
        if (foldoutStates[key]) // 펼쳐져 있다면
        {
            EditorGUI.indentLevel++; // 들여쓰기
            content(); // 내용 그리기
            EditorGUI.indentLevel--; // 들여쓰기 복구
        }
    }

    #endregion
}
#endif