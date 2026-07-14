using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Linq;

/// <summary>
/// Resources 스크립트의 자원 변동 이벤트를 감지하여
/// 화면 상의 TextMeshPro UI를 갱신하고, 획득/소모 연출(DOTween)을 수행하는 클래스입니다.
/// [Refactoring] GameManager 싱글톤을 통한 안전한 참조 획득 방식으로 변경되었습니다.
/// </summary>
public class ResourceUI : MonoBehaviour
{
    // =================================================================================
    // Public Member Variables (공개 멤버 변수)
    // =================================================================================

    // 없음

    // =================================================================================
    // Private Member Variables (비공개 멤버 변수)
    // =================================================================================

    [Header("UI References")]
    [SerializeField] private RectTransform oilUI;
    [SerializeField] private RectTransform moneyUI;
    [SerializeField] private RectTransform foodUI;
    [SerializeField] private RectTransform waterUI;
    [SerializeField] private RectTransform healtUI;

    [Header("Dependencies")]
    // [Refactoring] 직렬화 필드로 두어 수동 할당도 가능하게 하되, 없으면 GameManager에서 가져옵니다.
    [SerializeField]
    private Resources resourceManager;

    [SerializeField] private RectTransform resourceUISpawnPoint;
    [SerializeField] private GameObject resourceUI;

    [Header("Effect Settings")]
    [SerializeField] private float scatterRange = 100f;
    [SerializeField] private float scatterDuration = 0.5f;
    [SerializeField] private float flyDuration = 0.8f;
    [SerializeField] private float spawnInterval = 0.1f;

    [Header("Health UI Settings")]
    [SerializeField] private float floatStrength = 10f;  // 위아래 이동 거리
    [SerializeField] private float floatDuration = 1.5f; // 이동 시간 (속도)

    // 편의 프로퍼티 (Getter) - UI 컴포넌트 캐싱용
    private TextMeshProUGUI oilText => oilUI.GetComponentInChildren<TextMeshProUGUI>();
    private TextMeshProUGUI moneyText => moneyUI.GetComponentInChildren<TextMeshProUGUI>();
    private TextMeshProUGUI foodText => foodUI.GetComponentInChildren<TextMeshProUGUI>();
    private TextMeshProUGUI waterText => waterUI.GetComponentInChildren<TextMeshProUGUI>();
    private Image oilImage => oilUI.GetComponentInChildren<Image>();
    private Image moneyImage => moneyUI.GetComponentInChildren<Image>();
    private Image foodImage => foodUI.GetComponentInChildren<Image>();
    private Image waterImage => waterUI.GetComponentInChildren<Image>();
    private Image[] healthImage => healtUI.GetComponentsInChildren<Image>();

    // 내부 상태 변수
    private int currentOil = 0;
    private int currentMoney = 0;
    private int currentFood = 0;
    private int currentWater = 0;

    // =================================================================================
    // Unity Event Functions (유니티 이벤트 함수)
    // =================================================================================

    /// <summary>
    /// 게임 시작 시 의존성(Resources)을 연결하고, 초기 UI 상태를 설정하며 이벤트를 구독합니다.
    /// </summary>
    private void Start()
    {
        // 1. 참조 확보 (우선순위: 인스펙터 할당 > GameManager 싱글톤)
        if (resourceManager == null)
        {
            if (GameManager.Instance != null)
            {
                resourceManager = GameManager.Instance.resources;
            }
        }

        // 2. 초기화 및 구독
        if (resourceManager != null)
        {
            resourceManager.OnOilChanged += UpdateOilUI;
            resourceManager.OnMoneyChanged += UpdateMoneyUI;
            resourceManager.OnFoodChanged += UpdateFoodUI;
            resourceManager.OnWaterChanged += UpdateWaterUI;
            resourceManager.OnHealthChanged += UpdateHealthUI;

            // 값 동기화
            currentOil = resourceManager.oil;
            currentMoney = resourceManager.money;
            currentFood = resourceManager.food;
            currentWater = resourceManager.water;

            // UI 즉시 갱신
            UpdateTextUI(oilText, currentOil);
            UpdateTextUI(moneyText, currentMoney);
            UpdateTextUI(foodText, currentFood);
            UpdateTextUI(waterText, currentWater);

            InitializeHealthUI(resourceManager.currentHealth);
        }
        else
        {
            Debug.LogError("[ResourceUI] Critical Error: Resources 컴포넌트에 연결할 수 없습니다. GameManager가 씬에 존재하는지 확인하세요.");
        }
    }

    /// <summary>
    /// 객체 파괴 시 이벤트 구독을 해제하여 메모리 누수를 방지합니다.
    /// </summary>
    private void OnDestroy()
    {
        if (resourceManager != null)
        {
            resourceManager.OnOilChanged -= UpdateOilUI;
            resourceManager.OnMoneyChanged -= UpdateMoneyUI;
            resourceManager.OnFoodChanged -= UpdateFoodUI;
            resourceManager.OnWaterChanged -= UpdateWaterUI;
            resourceManager.OnHealthChanged -= UpdateHealthUI;
        }
    }

    // =================================================================================
    // Public Methods (공개 메서드)
    // =================================================================================

    // 없음

    // =================================================================================
    // Private Methods (비공개 메서드)
    // =================================================================================

    /// <summary>
    /// 게임 시작 시 하트들을 초기화하고, 둥실거리는 애니메이션을 시작합니다.
    /// </summary>
    /// <param name="currentHealth">초기 체력 값</param>
    private void InitializeHealthUI(int currentHealth)
    {
        if (healthImage == null || healthImage.Length == 0) return;

        for (int i = 0; i < healthImage.Length; i++)
        {
            Image img = healthImage[i];

            // 1. 활성화/비활성화 초기 상태 설정
            img.enabled = (i < currentHealth);
            img.transform.localScale = Vector3.one;
            img.color = (currentHealth <= 1) ? Color.red : Color.white;

            // 2. 활성화된 하트에만 둥실거리는 효과 적용
            if (img.enabled)
            {
                ApplyFloatingEffect(img);
            }
        }
    }

    /// <summary>
    /// 특정 이미지에 랜덤한 둥실거림(Floating) 효과를 부여합니다.
    /// 모든 하트가 동일하게 움직이지 않도록 랜덤성을 부여합니다.
    /// </summary>
    /// <param name="targetImg">대상 이미지</param>
    private void ApplyFloatingEffect(Image targetImg)
    {
        // 기존 움직임이 겹치지 않게 제거 (색상/스케일 트윈은 건드리지 않기 위해 Position만 Kill 권장하지만, 초기화라 전체 Kill 사용)
        targetImg.transform.DOKill();

        // 랜덤성 부여 (모든 하트가 똑같이 움직이면 어색하므로)
        float randomDelay = Random.Range(0f, 1f);           // 시작 시간 랜덤
        float randomDuration = Random.Range(floatDuration * 0.8f, floatDuration * 1.2f); // 속도 약간 다르게
        float randomDist = Random.Range(floatStrength * 0.8f, floatStrength * 1.2f);     // 높이 약간 다르게

        // 둥실둥실 애니메이션 (Relative=true 필수)
        targetImg.rectTransform
            .DOAnchorPosY(randomDist, randomDuration)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine)
            .SetRelative(true)
            .SetDelay(randomDelay); // 랜덤한 타이밍에 시작
    }

    /// <summary>
    /// 텍스트 UI를 갱신하고 강조(PunchScale) 효과를 적용합니다.
    /// </summary>
    /// <param name="text">대상 TextMeshProUGUI</param>
    /// <param name="value">표시할 값</param>
    private void UpdateTextUI(TextMeshProUGUI text, int value)
    {
        if (text == null) return;
        text.text = value.ToString();
        text.transform.DOKill();
        text.transform.DOPunchScale(Vector3.one * AnimationConfig.ResourcePunchScale, AnimationConfig.ResourcePunchDuration);
    }

    // --- Event Handlers (이벤트 핸들러) ---

    private void UpdateOilUI(int newValue)
    {
        if (oilText != null && oilUI != null)
        {
            StartCoroutine(SpawnResourceEffects(oilUI, oilImage, oilText, currentOil, newValue));
            currentOil = newValue;
        }
    }

    private void UpdateMoneyUI(int newValue)
    {
        if (moneyText != null && moneyUI != null)
        {
            StartCoroutine(SpawnResourceEffects(moneyUI, moneyImage, moneyText, currentMoney, newValue));
            currentMoney = newValue;
        }
    }

    private void UpdateFoodUI(int newValue)
    {
        if (foodText != null && foodUI != null)
        {
            StartCoroutine(SpawnResourceEffects(foodUI, foodImage, foodText, currentFood, newValue));
            currentFood = newValue;
        }
    }

    private void UpdateWaterUI(int newValue)
    {
        if (waterText != null && waterUI != null)
        {
            StartCoroutine(SpawnResourceEffects(waterUI, waterImage, waterText, currentWater, newValue));
            currentWater = newValue;
        }
    }

    /// <summary>
    /// 체력 변화 시 호출되며, 하트 아이콘의 활성화/비활성화 및 애니메이션을 처리합니다.
    /// </summary>
    /// <param name="value">변경된 현재 체력</param>
    private void UpdateHealthUI(int value)
    {
        if (healthImage == null || healthImage.Length == 0) return;

        Color targetColor = (value <= 1) ? Color.red : Color.white;

        for (int i = 0; i < healthImage.Length; i++)
        {
            Image img = healthImage[i];

            // 1. 활성화 되어야 하는 하트 (생존)
            if (i < value)
            {
                // 꺼져있던 게 켜질 때 (회복) -> ★ 중요: 둥실거림 효과를 다시 걸어줘야 함
                if (!img.enabled)
                {
                    img.enabled = true;
                    img.transform.localScale = Vector3.one;
                    img.color = targetColor;

                    // [추가] 다시 나타날 때 둥실거림 시작
                    ApplyFloatingEffect(img);
                }
                else
                {
                    // 이미 켜져있는 경우 (색상 변경만 체크)
                    if (img.color != targetColor)
                    {
                        // 색상 변경 트윈 (Position 트윈은 건드리지 않음)
                        img.DOColor(targetColor, 0.2f);
                    }
                    img.transform.localScale = Vector3.one;
                }
            }
            // 2. 비활성화 되어야 하는 하트 (피격)
            else
            {
                if (img.enabled)
                {
                    // [주의] 여기서 DOKill()을 하면 둥실거림도 멈춤 -> 의도된 사항 (사라지는데 움직일 필요 없음)
                    img.DOKill();

                    Sequence seq = DOTween.Sequence();
                    seq.Append(img.transform.DOScale(1.2f, 0.1f))
                       .Append(img.transform.DOScale(0f, 0.2f))
                       .OnComplete(() =>
                       {
                           img.enabled = false;
                           img.transform.localScale = Vector3.one;
                       });
                }
            }
        }
    }

    // =================================================================================
    // Coroutines (코루틴)
    // =================================================================================

    /// <summary>
    /// 자원 획득 시 UI 파티클이 흩뿌려졌다가 목표 UI로 날아가는 연출을 수행하는 코루틴입니다.
    /// 마지막 파티클이 도착하면 실제 UI 텍스트 값을 갱신합니다.
    /// </summary>
    /// <param name="targetUI">효과가 도착할 UI Transform</param>
    /// <param name="targetImage">흔들림 효과를 줄 이미지</param>
    /// <param name="targetText">값을 갱신할 텍스트</param>
    /// <param name="previousValue">이전 값</param>
    /// <param name="newValue">새로운 값</param>
    private IEnumerator SpawnResourceEffects(RectTransform targetUI, Image targetImage, TextMeshProUGUI targetText, int previousValue, int newValue)
    {
        int diff = newValue - previousValue;
        if (diff <= 0)
        {
            UpdateTextUI(targetText, newValue);
            yield break;
        }

        // 변화량에 따라 파티클 개수 조절 (최소 1개, 최대 20개)
        int particleCount = Mathf.Clamp(diff / 5, 1, 20);
        float valuePerParticle = (float)diff / particleCount;
        float currentDisplayValue = previousValue;

        for (int i = 0; i < particleCount; i++)
        {
            // 파티클 생성 및 위치 초기화
            GameObject effectObj = Instantiate(resourceUI, resourceUISpawnPoint);
            effectObj.transform.position = resourceUISpawnPoint.position;

            Vector3 scatterPos = resourceUISpawnPoint.position + (Vector3)(Random.insideUnitCircle * scatterRange);

            Sequence seq = DOTween.Sequence();
            // 1단계: 주변으로 흩어짐
            seq.Append(effectObj.transform.DOMove(scatterPos, scatterDuration).SetEase(Ease.OutQuad));
            // 2단계: 목표 UI로 날아감
            seq.Append(effectObj.transform.DOMove(targetImage.rectTransform.position, flyDuration).SetEase(Ease.InBack));

            bool isLast = (i == particleCount - 1);

            seq.OnComplete(() =>
            {
                // UI 값 갱신 (마지막 파티클이면 최종값, 아니면 점진적 증가)
                if (isLast) UpdateTextUI(targetText, newValue);
                else
                {
                    currentDisplayValue += valuePerParticle;
                    UpdateTextUI(targetText, (int)currentDisplayValue);
                }

                // 도착 시 아이콘 및 UI 흔들림 효과
                targetImage.rectTransform.DOKill();
                targetImage.rectTransform.DOShakeRotation(AnimationConfig.ResourceShakeDuration, AnimationConfig.ResourceShakeStrength, AnimationConfig.ResourceShakeVibrato);

                targetUI.DOKill();
                targetUI.DOShakeRotation(AnimationConfig.ResourceShakeDuration, AnimationConfig.ResourceShakeStrength, AnimationConfig.ResourceShakeVibrato);

                // 마지막 파티클 처리 시 회전/크기 초기화
                if (isLast)
                {
                    targetUI.DOKill(); targetImage.DOKill(); targetText.DOKill();
                    targetUI.DOLocalRotate(Vector3.zero, AnimationConfig.ResourceShakeDuration);
                    targetImage.rectTransform.DOLocalRotate(Vector3.zero, AnimationConfig.ResourceShakeDuration);
                    targetText.transform.DOScale(Vector3.one, AnimationConfig.ResourceShakeDuration);
                }

                Destroy(effectObj);
            });

            yield return new WaitForSeconds(spawnInterval);
        }
    }
}