using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

/// <summary>
/// 시설의 타입과 해당 프리팹을 연결하기 위한 데이터 클래스입니다.
/// </summary>
[System.Serializable]
public class FacilityPrefabData
{
    /// <summary>
    /// 시설의 종류 (주유소, 편의점 등)
    /// </summary>
    public FacilityType type;

    /// <summary>
    /// 해당 시설 타입에 매칭되는 게임 오브젝트 프리팹
    /// </summary>
    public GameObject prefab;
}

/// <summary>
/// 게임의 전반적인 흐름(시설 스폰, 플레이어 상호작용, 자원 관리 등)을 총괄하는 싱글톤 클래스입니다.
/// </summary>
[RequireComponent(typeof(Resources))]
public class GameManager : MonoBehaviour
{
    // =================================================================================
    // Public Member Variables
    // =================================================================================

    /// <summary>
    /// GameManager의 싱글톤 인스턴스입니다. 외부에서 접근 가능합니다.
    /// </summary>
    public static GameManager Instance;

    /// <summary>
    /// 플레이어의 자원(체력, 돈, 기름 등)을 관리하는 컴포넌트 참조입니다.
    /// </summary>
    [Tooltip("플레이어 자원(Resources) 컴포넌트 참조 (자동 할당됨)")]
    public Resources resources;

    /// <summary>
    /// 게임이 일시 정지 상태인지 여부를 나타냅니다.
    /// </summary>
    [Header("Game State")]
    public bool isGamePaused = false;

    /// <summary>
    /// 플레이어가 이동 중인지(연출 포함) 여부를 나타냅니다.
    /// </summary>
    public bool isMoving = false;

    /// <summary>
    /// 현재 맵에 시설이 스폰되어 있거나, 플레이어가 상호작용 중인 상태인지를 나타냅니다.
    /// </summary>
    [Tooltip("현재 시설이 스폰되어 활성화 상태인지 여부입니다.")]
    public bool isFacilitySpawned = false;

    // =================================================================================
    // Private Member Variables
    // =================================================================================

    /// <summary>
    /// 게임 밸런스 데이터(스폰 주기, 확률 등)를 담고 있는 스크립터블 오브젝트입니다.
    /// </summary>
    [Header("Configuration (Must Assign)")]
    [SerializeField]
    [Tooltip("게임 밸런스 설정 파일(ScriptableObject)입니다. 반드시 할당해야 합니다.")]
    private SpawnConfig spawnConfig;

    /// <summary>
    /// 시설이 생성될 위치(Transform)입니다.
    /// </summary>
    [Header("Spawn Settings")]
    [SerializeField] private Transform facilitySpawnPoint;

    /// <summary>
    /// 시설 타입별 프리팹 리스트입니다.
    /// </summary>
    [SerializeField] private List<FacilityPrefabData> facilityPrefabs;

    /// <summary>
    /// 퍼즐 데이터베이스 참조입니다.
    /// </summary>
    [Header("Puzzle & Story System")]
    [SerializeField] private PuzzleDatabase puzzleDatabase;

    /// <summary>
    /// 시설 진입 시 발생할 스토리(대화) 데이터베이스입니다.
    /// </summary>
    [SerializeField] private StoryDatabase introStoryDatabase;

    /// <summary>
    /// 시설 이용 완료 시 발생할 스토리(대화) 데이터베이스입니다.
    /// </summary>
    [SerializeField] private StoryDatabase outroStoryDatabase;

    /// <summary>
    /// 퍼즐 시스템을 관리하는 매니저 참조입니다.
    /// </summary>
    [Header("References (Must Assign)")]
    [SerializeField]
    [Tooltip("씬에 존재하는 PuzzleManager에 대한 참조입니다.")]
    private PuzzleManager puzzleManager;

    /// <summary>
    /// 현재 접촉 중인 시설 컴포넌트입니다.
    /// </summary>
    private Facilities contactfacilitie;

    /// <summary>
    /// 다음 시설 스폰까지 남은 시간입니다.
    /// </summary>
    private float spawnTimer;

    /// <summary>
    /// 시설 진입 전 플레이어의 원래 위치를 저장하는 변수입니다.
    /// </summary>
    private Vector3 originalPlayerPos;

    /// <summary>
    /// 카메라 흔들림 효과 등을 위해 참조하는 메인 카메라 Transform입니다.
    /// </summary>
    private Transform mainCameraTransform;

    // =================================================================================
    // Unity Event Functions
    // =================================================================================

    /// <summary>
    /// 객체 초기화 및 싱글톤 설정을 수행합니다.
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        resources = GetComponent<Resources>();
        if (resources == null) Debug.LogError("[GameManager] Resources 컴포넌트가 없습니다!");

        if (spawnConfig == null)
        {
            Debug.LogError("[GameManager] Critical: SpawnConfig가 할당되지 않았습니다!");
            spawnConfig = ScriptableObject.CreateInstance<SpawnConfig>();
        }

        if (puzzleManager == null)
        {
            Debug.LogError("[GameManager] PuzzleManager가 할당되지 않았습니다!");
        }
    }

    /// <summary>
    /// 게임 시작 시 초기 스폰 타이머를 설정하고 카메라 참조를 가져옵니다.
    /// </summary>
    private void Start()
    {
        // 초기 타이머 설정 (랜덤성 부여)
        ResetSpawnTimer();
        if (Camera.main != null) mainCameraTransform = Camera.main.transform;
    }

    /// <summary>
    /// 매 프레임 호출되며 스폰 타이머를 갱신하고 시설 생성을 트리거합니다.
    /// </summary>
    private void Update()
    {
        if (isGamePaused) return;

        // 시설이 스폰되어 있는 상태라면(다가오는 중이거나 상호작용 중), 타이머를 멈춥니다.
        if (!isFacilitySpawned)
        {
            spawnTimer -= Time.deltaTime;

            if (spawnTimer <= 0f)
            {
                SpawnFacilities();
                // 다음 스폰 시간 설정
                ResetSpawnTimer();
            }
        }
    }

    /// <summary>
    /// 시설물과 충돌했을 때 호출되어 상호작용 UI를 표시합니다.
    /// </summary>
    private void OnTriggerEnter2D(Collider2D collision)
    {
        Facilities facilities = collision.GetComponent<Facilities>();
        if (facilities != null)
        {
            if (facilities.isContacted || isMoving) return;

            isMoving = true;
            isGamePaused = true;
            contactfacilitie = facilities;
            originalPlayerPos = transform.position;

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowFacilityPrompt(true);
            }
            else
            {
                OnFacilityApproachYes();
            }
        }
    }

    // =================================================================================
    // Public Methods
    // =================================================================================

    /// <summary>
    /// 유저가 시설 진입(Yes)을 선택했을 때 호출됩니다. 시설로 이동 및 이벤트를 시작합니다.
    /// </summary>
    public void OnFacilityApproachYes()
    {
        if (UIManager.Instance != null) UIManager.Instance.ShowFacilityPrompt(false);
        StartCoroutine(MoveToFacilityAndStartEvent(contactfacilitie));
    }

    /// <summary>
    /// 유저가 시설 진입(No)을 거부했을 때 호출됩니다. 게임을 다시 진행 상태로 돌립니다.
    /// </summary>
    public void OnFacilityApproachNo()
    {
        if (UIManager.Instance != null) UIManager.Instance.ShowFacilityPrompt(false);

        if (contactfacilitie != null)
        {
            contactfacilitie.isContacted = true;
        }

        isGamePaused = false;
        isMoving = false;
        contactfacilitie = null;

        // 상호작용 종료 -> 시설 없음 처리 -> 타이머 가동
        isFacilitySpawned = false;
    }

    /// <summary>
    /// 시설 UI를 닫고 원래 위치로 복귀하며 게임 상태를 초기화합니다.
    /// </summary>
    public void OnCloseFacilityUI()
    {
        if (UIManager.Instance != null) UIManager.Instance.HideAllPanels();

        if (puzzleManager != null)
        {
            puzzleManager.StopPuzzleSession();
        }

        // [NEW] 퇴장 연출 (SpawnPoint로 복귀)
        if (UIManager.Instance != null)
        {
            UIManager.Instance.PlayFacilityExitAnimation();
        }

        StartCoroutine(MovePlayerBack(originalPlayerPos));

        isGamePaused = false;
        isMoving = false;
        contactfacilitie = null;

        // 상호작용 종료 -> 시설 없음 처리 -> 타이머 가동
        isFacilitySpawned = false;
    }

    /// <summary>
    /// 시설 버튼을 클릭했을 때 호출되며, 자원 변화 로직을 수행합니다.
    /// </summary>
    /// <param name="facilityTypeIndex">시설 타입(Enum)의 정수형 인덱스</param>
    public void OnUseFacility(int facilityTypeIndex)
    {
        if (!System.Enum.IsDefined(typeof(FacilityType), facilityTypeIndex))
        {
            Debug.LogError($"[GameManager] 정의되지 않은 시설 타입 인덱스입니다: {facilityTypeIndex}");
            OnCloseFacilityUI();
            return;
        }

        FacilityType type = (FacilityType)facilityTypeIndex;

        switch (type)
        {
            case FacilityType.GasStation:
                resources.AddOil(50);
                resources.UseMoney(20);
                break;
            case FacilityType.ConvenienceStore:
                resources.AddFood(10);
                resources.AddWater(10);
                resources.UseMoney(15);
                break;
            case FacilityType.Restaurant:
                resources.AddFood(30);
                resources.UseMoney(25);
                break;
            case FacilityType.Bank:
                resources.AddMoney(100);
                break;
        }

        OnCloseFacilityUI();
    }

    /// <summary>
    /// 플레이어에게 데미지를 입히고 화면 흔들림 효과를 재생합니다.
    /// </summary>
    /// <param name="damage">입힐 데미지 양</param>
    public void TakeDamage(int damage)
    {
        resources.UseHealth(damage);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.PlayDamageShakeEffect();
        }

        if (mainCameraTransform != null)
        {
            mainCameraTransform.DOKill(true);
            mainCameraTransform.DOShakePosition(AnimationConfig.DamageShakeDuration, AnimationConfig.DamageShakeStrengthCamera, AnimationConfig.DamageShakeVibrato, AnimationConfig.DamageShakeRandomness, false, true);
        }
    }

    /// <summary>
    /// 대화 및 퍼즐 시퀀스가 완료되었을 때 호출되어 결과를 정산하고 보상을 지급합니다.
    /// </summary>
    /// <param name="totalProblems">총 문제 수</param>
    /// <param name="mistakes">틀린 횟수</param>
    public void OnDialogueSequenceComplete(int totalProblems, int mistakes)
    {
        float accuracy = 1.0f;
        if (totalProblems > 0)
        {
            accuracy = Mathf.Max(0.2f, 1.0f - ((float)mistakes / (totalProblems * 2)));
        }

        int baseReward = spawnConfig.baseRewardPerProblem;

        if (contactfacilitie != null)
        {
            int calculatedReward = Mathf.RoundToInt(baseReward * totalProblems * accuracy);

            switch (contactfacilitie.type)
            {
                case FacilityType.GasStation: resources.AddOil(calculatedReward); break;
                case FacilityType.ConvenienceStore:
                    int half = Mathf.Max(1, calculatedReward / 2);
                    resources.AddFood(half); resources.AddWater(half);
                    break;
                case FacilityType.Restaurant: resources.AddFood(Mathf.RoundToInt(calculatedReward * 1.5f)); break;
                case FacilityType.Bank: resources.AddMoney(calculatedReward * 2); break;
                default: resources.AddMoney(calculatedReward); break;
            }
        }
        else
        {
            resources.AddMoney(Mathf.RoundToInt(baseReward * totalProblems * accuracy));
        }

        if (mistakes == 0) resources.AddHealth(1);

        PlayOutroDialogue();
    }

    // =================================================================================
    // Private Methods
    // =================================================================================

    /// <summary>
    /// SpawnConfig의 설정을 기반으로 다음 스폰 타이머를 재설정합니다.
    /// </summary>
    private void ResetSpawnTimer()
    {
        // SpawnConfig에서 분산값 가져오기
        float variance = Random.Range(-spawnConfig.spawnTimeVariance, spawnConfig.spawnTimeVariance);
        spawnTimer = Mathf.Max(1.0f, spawnConfig.spawnInterval + variance); // 최소 1초는 보장
        Debug.Log($"[GameManager] 다음 시설 스폰까지: {spawnTimer:F2}초 (오차: {variance:F2})");
    }

    /// <summary>
    /// 현재 자원 상태를 분석하여 적절한 시설 타입을 결정하고 생성을 시작합니다.
    /// </summary>
    private void SpawnFacilities()
    {
        // 스폰 시작 시 플래그 활성화 -> 타이머 일시 정지됨
        isFacilitySpawned = true;

        FacilityType targetType;

        float maxOil = resources.maxOil;
        float maxFood = resources.maxFood;
        float maxWater = resources.maxWater;

        if (resources.oil < maxOil * spawnConfig.oilThresholdRatio)
        {
            targetType = FacilityType.GasStation;
        }
        else if (resources.food < maxFood * spawnConfig.foodThresholdRatio ||
                 resources.water < maxWater * spawnConfig.waterThresholdRatio)
        {
            targetType = FacilityType.ConvenienceStore;
        }
        else if (resources.money < spawnConfig.moneyThreshold)
        {
            targetType = FacilityType.Bank;
        }
        else
        {
            int typeCount = System.Enum.GetValues(typeof(FacilityType)).Length;
            targetType = (FacilityType)Random.Range(0, typeCount);
        }

        StoryData introStory = null;
        if (introStoryDatabase != null)
        {
            introStory = introStoryDatabase.GetRandomStory(targetType);
        }

        if (introStory != null && DialogueUI.Instance != null)
        {
            DialogueUI.Instance.StartDialogue(
                introStory.dialogues.ToArray(),
                () => CreateFacility(targetType)
            );
        }
        else
        {
            CreateFacility(targetType);
        }
    }

    /// <summary>
    /// 실제 시설 프리팹을 인스턴스화하고 이동을 시작시킵니다.
    /// </summary>
    /// <param name="type">생성할 시설의 타입</param>
    private void CreateFacility(FacilityType type)
    {
        if (facilitySpawnPoint == null) return;

        FacilityPrefabData data = facilityPrefabs.Find(x => x.type == type);
        if (data != null && data.prefab != null)
        {
            GameObject obj = Instantiate(data.prefab, facilitySpawnPoint.position, Quaternion.identity);
            Facilities facilityComp = obj.GetComponent<Facilities>();
            if (facilityComp != null)
            {
                facilityComp.type = type;
                facilityComp.StartMove();
            }
        }
    }

    /// <summary>
    /// 모든 활동이 끝난 후 아웃트로 대화를 재생합니다.
    /// </summary>
    private void PlayOutroDialogue()
    {
        StoryData outroStory = null;
        if (outroStoryDatabase != null && contactfacilitie != null)
        {
            outroStory = outroStoryDatabase.GetRandomStory(contactfacilitie.type);
        }

        if (outroStory != null && DialogueUI.Instance != null)
        {
            DialogueUI.Instance.StartDialogue(
                outroStory.dialogues.ToArray(),
                () => StartCoroutine(CloseUIWithDelay(AnimationConfig.PuzzleClearDelay))
            );
        }
        else
        {
            StartCoroutine(CloseUIWithDelay(AnimationConfig.PuzzleClearDelay));
        }
    }

    // =================================================================================
    // Coroutines
    // =================================================================================

    /// <summary>
    /// 플레이어를 시설 위치로 이동시키고, 도착 시 시설 이벤트와 퍼즐 세션을 시작합니다.
    /// </summary>
    private IEnumerator MoveToFacilityAndStartEvent(Facilities facility)
    {
        Vector3 targetPos = new Vector3(transform.position.x, facility.transform.position.y, transform.position.z);

        while (Vector3.Distance(transform.position, targetPos) > 0.01f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, spawnConfig.playerMoveSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = targetPos;
        facility.StartFacilitieEvent();

        // [NEW] 시설 진입 연출 재생 (PlayerImage, FacilityStaff, FacilityInside)
        if (UIManager.Instance != null)
        {
            UIManager.Instance.PlayFacilityEntryAnimation();
        }

        if (puzzleManager != null && puzzleDatabase != null)
        {
            DialogueData dialogueToLoad = puzzleDatabase.GetRandomDialogue(facility.type);
            if (dialogueToLoad != null)
            {
                puzzleManager.StartDialogueSession(dialogueToLoad);
            }
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowFacilityPanel(facility.type);
        }
    }

    /// <summary>
    /// 플레이어를 원래 위치로 복귀시킵니다.
    /// </summary>
    private IEnumerator MovePlayerBack(Vector3 targetPos)
    {
        while (Vector3.Distance(transform.position, targetPos) > 0.01f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, spawnConfig.playerMoveSpeed * Time.deltaTime);
            yield return null;
        }
        transform.position = targetPos;
    }

    /// <summary>
    /// 일정 시간 지연 후 UI를 닫는 코루틴입니다.
    /// </summary>
    private IEnumerator CloseUIWithDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        OnCloseFacilityUI();
    }
}