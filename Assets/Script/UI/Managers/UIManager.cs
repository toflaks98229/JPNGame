using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;
using System;

/// <summary>
/// 게임 내의 모든 UI 패널(시설, 프롬프트 등)과 시각적 연출(흔들림 효과, 시설 진입 연출)을 전담하여 관리하는 클래스입니다.
/// GameManager로부터 UI 제어 권한을 이관받았습니다.
/// </summary>
public class UIManager : MonoBehaviour
{
    // =================================================================================
    // Public Member Variables (Singleton)
    // =================================================================================

    /// <summary>
    /// 어디서든 UI에 접근할 수 있도록 싱글톤 인스턴스를 제공합니다.
    /// </summary>
    public static UIManager Instance { get; private set; }

    // =================================================================================
    // Private Member Variables (UI References)
    // =================================================================================

    [Header("Prompt UI")]
    [SerializeField]
    [Tooltip("시설 접근 시 진입 여부를 묻는 '예/아니오' 프롬프트 UI 오브젝트입니다.")]
    private GameObject facilityPromptUI;

    [Header("Facility Entry Animation Elements")]
    [Tooltip("시설 진입 시 연출될 플레이어 이미지 UI입니다.")]
    [SerializeField] private RectTransform playerImage;
    [SerializeField] private RectTransform playerImageSpawnPoint; // 화면 밖
    [SerializeField] private RectTransform playerImageAnchor;     // 화면 안 (목표 지점)

    [Tooltip("시설 진입 시 연출될 시설 직원 이미지 UI입니다.")]
    [SerializeField] private RectTransform facilityStaff;
    [SerializeField] private RectTransform facilityStaffSpawnPoint;
    [SerializeField] private RectTransform facilityStaffAnchor;

    [Tooltip("시설 진입 시 연출될 시설 내부 배경/이미지 UI입니다.")]
    [SerializeField] private RectTransform facilityInside;
    [SerializeField] private RectTransform facilityInsideSpawnPoint;
    [SerializeField] private RectTransform facilityInsideAnchor;

    [Header("Facility Panels (Interactions)")]
    [SerializeField]
    [Tooltip("주유소 상호작용 시 표시될 UI 패널입니다.")]
    private GameObject gasStationUI;

    [SerializeField]
    [Tooltip("편의점 상호작용 시 표시될 UI 패널입니다.")]
    private GameObject convenienceStoreUI;

    [SerializeField]
    [Tooltip("레스토랑 상호작용 시 표시될 UI 패널입니다.")]
    private GameObject restaurantUI;

    [SerializeField]
    [Tooltip("은행 상호작용 시 표시될 UI 패널입니다.")]
    private GameObject bankUI;

    [Header("Visual Effects References")]
    [SerializeField]
    [Tooltip("퍼즐 오답 시 화면 흔들림 효과를 줄 UI의 최상위 RectTransform입니다.")]
    private RectTransform puzzleCanvasRoot;

    // =================================================================================
    // Unity Event Functions
    // =================================================================================

    /// <summary>
    /// 싱글톤을 초기화하고 게임 시작 시 모든 패널을 숨깁니다.
    /// </summary>
    private void Awake()
    {
        // 싱글톤 초기화
        if (Instance == null)
        {
            Instance = this;
            // 필요하다면 DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        // 게임 시작 시 모든 패널 초기화 (숨김)
        HideAllPanels();

        // 연출용 UI들도 초기 위치(SpawnPoint)로 이동시켜 둡니다.
        InitializeEntryUI();
    }

    // =================================================================================
    // Public Methods (UI Control)
    // =================================================================================

    /// <summary>
    /// 시설 진입 여부를 묻는 프롬프트 UI를 켜거나 끕니다.
    /// </summary>
    /// <param name="isShow">활성화 여부</param>
    public void ShowFacilityPrompt(bool isShow)
    {
        if (facilityPromptUI != null)
        {
            facilityPromptUI.SetActive(isShow);
        }
    }

    /// <summary>
    /// 특정 시설 타입에 맞는 UI 패널을 활성화합니다.
    /// </summary>
    /// <param name="type">활성화할 시설 타입</param>
    public void ShowFacilityPanel(FacilityType type)
    {
        // 먼저 다른 패널들이 켜져있을 수 있으므로 안전하게 모두 끕니다.
        HideAllFacilityPanels();

        switch (type)
        {
            case FacilityType.GasStation:
                if (gasStationUI != null) gasStationUI.SetActive(true);
                break;
            case FacilityType.ConvenienceStore:
                if (convenienceStoreUI != null) convenienceStoreUI.SetActive(true);
                break;
            case FacilityType.Restaurant:
                if (restaurantUI != null) restaurantUI.SetActive(true);
                break;
            case FacilityType.Bank:
                if (bankUI != null) bankUI.SetActive(true);
                break;
            default:
                Debug.LogWarning($"[UIManager] {type}에 해당하는 UI 패널이 연결되지 않았습니다.");
                break;
        }
    }

    /// <summary>
    /// 화면에 떠 있는 모든 시설 관련 UI와 프롬프트를 닫습니다.
    /// </summary>
    public void HideAllPanels()
    {
        ShowFacilityPrompt(false);
        HideAllFacilityPanels();
    }

    // =================================================================================
    // Public Methods (Animation Control) [NEW]
    // =================================================================================

    /// <summary>
    /// 시설 진입 시 PlayerImage, FacilityStaff, FacilityInside를 
    /// SpawnPoint에서 Anchor로 이동시키는 연출을 재생합니다.
    /// </summary>
    public void PlayFacilityEntryAnimation(Action onComplete = null)
    {
        // 1. 시작 전 위치 초기화 (혹시 모르니 SpawnPoint로 강제 이동)
        InitializeEntryUI();

        Sequence entrySeq = DOTween.Sequence();

        // 2. PlayerImage 이동
        if (playerImage != null && playerImageAnchor != null)
        {
            playerImage.gameObject.SetActive(true);
            entrySeq.Join(playerImage.DOAnchorPos(playerImageAnchor.anchoredPosition, AnimationConfig.FacilityEntryDuration)
                .SetEase(AnimationConfig.FacilityEntryEase));
        }

        // 3. FacilityStaff 이동 (약간의 시차를 두고 싶다면 Join 대신 Insert 사용 가능)
        if (facilityStaff != null && facilityStaffAnchor != null)
        {
            facilityStaff.gameObject.SetActive(true);
            entrySeq.Join(facilityStaff.DOAnchorPos(facilityStaffAnchor.anchoredPosition, AnimationConfig.FacilityEntryDuration)
                .SetEase(AnimationConfig.FacilityEntryEase));
        }

        // 4. FacilityInside 이동
        if (facilityInside != null && facilityInsideAnchor != null)
        {
            facilityInside.gameObject.SetActive(true);
            entrySeq.Join(facilityInside.DOAnchorPos(facilityInsideAnchor.anchoredPosition, AnimationConfig.FacilityEntryDuration)
                .SetEase(AnimationConfig.FacilityEntryEase));
        }

        entrySeq.OnComplete(() => onComplete?.Invoke());
    }

    /// <summary>
    /// 시설 퇴장(퍼즐/대화 종료) 시 PlayerImage, FacilityStaff, FacilityInside를 
    /// Anchor에서 다시 SpawnPoint로 되돌려 보내는 연출을 재생합니다.
    /// </summary>
    public void PlayFacilityExitAnimation(Action onComplete = null)
    {
        Sequence exitSeq = DOTween.Sequence();

        // 1. PlayerImage 복귀
        if (playerImage != null && playerImageSpawnPoint != null)
        {
            exitSeq.Join(playerImage.DOAnchorPos(playerImageSpawnPoint.anchoredPosition, AnimationConfig.FacilityExitDuration)
                .SetEase(AnimationConfig.FacilityExitEase));
        }

        // 2. FacilityStaff 복귀
        if (facilityStaff != null && facilityStaffSpawnPoint != null)
        {
            exitSeq.Join(facilityStaff.DOAnchorPos(facilityStaffSpawnPoint.anchoredPosition, AnimationConfig.FacilityExitDuration)
                .SetEase(AnimationConfig.FacilityExitEase));
        }

        // 3. FacilityInside 복귀
        if (facilityInside != null && facilityInsideSpawnPoint != null)
        {
            exitSeq.Join(facilityInside.DOAnchorPos(facilityInsideSpawnPoint.anchoredPosition, AnimationConfig.FacilityExitDuration)
                .SetEase(AnimationConfig.FacilityExitEase));
        }

        exitSeq.OnComplete(() =>
        {
            // 애니메이션이 끝나면 비활성화하여 리소스 절약
            if (playerImage != null) playerImage.gameObject.SetActive(false);
            if (facilityStaff != null) facilityStaff.gameObject.SetActive(false);
            if (facilityInside != null) facilityInside.gameObject.SetActive(false);

            onComplete?.Invoke();
        });
    }

    /// <summary>
    /// 퍼즐 오답 등으로 인한 데미지 연출(화면 흔들림)을 재생합니다.
    /// </summary>
    public void PlayDamageShakeEffect()
    {
        if (puzzleCanvasRoot != null)
        {
            puzzleCanvasRoot.DOKill(true);
            puzzleCanvasRoot.DOShakeAnchorPos(
                AnimationConfig.DamageShakeDuration,
                AnimationConfig.DamageShakeStrengthUI,
                AnimationConfig.DamageShakeVibrato,
                AnimationConfig.DamageShakeRandomness,
                false
            );
        }
    }

    // =================================================================================
    // Private Methods
    // =================================================================================

    /// <summary>
    /// 연출용 UI 요소들을 초기 위치(SpawnPoint)로 이동시키고 비활성화합니다.
    /// </summary>
    private void InitializeEntryUI()
    {
        if (playerImage != null && playerImageSpawnPoint != null)
        {
            playerImage.anchoredPosition = playerImageSpawnPoint.anchoredPosition;
            // playerImage.gameObject.SetActive(false); // 애니메이션 시작 직전에 켤 것이므로 여기선 꺼둘 수도 있음
        }

        if (facilityStaff != null && facilityStaffSpawnPoint != null)
        {
            facilityStaff.anchoredPosition = facilityStaffSpawnPoint.anchoredPosition;
        }

        if (facilityInside != null && facilityInsideSpawnPoint != null)
        {
            facilityInside.anchoredPosition = facilityInsideSpawnPoint.anchoredPosition;
        }
    }

    /// <summary>
    /// 시설 상호작용 패널들만 끕니다. (프롬프트 제외)
    /// </summary>
    private void HideAllFacilityPanels()
    {
        if (gasStationUI != null) gasStationUI.SetActive(false);
        if (convenienceStoreUI != null) convenienceStoreUI.SetActive(false);
        if (restaurantUI != null) restaurantUI.SetActive(false);
        if (bankUI != null) bankUI.SetActive(false);
    }
}