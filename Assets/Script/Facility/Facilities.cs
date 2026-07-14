using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using DG.Tweening;

/// <summary>
/// 편의시설의 종류를 정의하는 열거형입니다.
/// </summary>
public enum FacilityType
{
    ConvenienceStore, // 편의점
    Restaurant,       // 레스토랑
    GasStation,       // 주유소
    Bank              // 은행
}

/// <summary>
/// [DOTween 버전]
/// 플레이어와 상호작용하는 편의시설(주유소, 은행 등)을 관리하는 클래스입니다.
/// 화면 오른쪽에서 왼쪽으로 이동하며, 플레이어와 충돌 시 이벤트를 발생시킵니다.
/// </summary>
public class Facilities : MonoBehaviour
{
    // =================================================================================
    // Public Member Variables
    // =================================================================================

    /// <summary>
    /// 시설의 외형을 담당하는 SpriteRenderer 컴포넌트입니다.
    /// </summary>
    public SpriteRenderer spriteRenderer;

    /// <summary>
    /// 이 시설의 종류를 나타냅니다. (Inspector에서 설정)
    /// </summary>
    public FacilityType type;

    /// <summary>
    /// 플레이어가 이 시설과 이미 접촉(상호작용)했는지 여부를 저장합니다.
    /// 중복 이벤트를 방지하기 위해 사용됩니다.
    /// </summary>
    public bool isContacted = false;

    /// <summary>
    /// 이 시설이 현재 이동 중인지 여부를 나타냅니다.
    /// </summary>
    public bool isMove = false;

    // =================================================================================
    // Private Member Variables
    // =================================================================================

    [SerializeField]
    [Range(1f, 200f)]
    [Tooltip("시설이 왼쪽으로 이동하는 속도입니다.")]
    private float speed = 3f;

    [SerializeField]
    [Tooltip("시설이 이동할 최종 목표 X 좌표입니다. (화면 왼쪽 밖)")]
    private float targetX = -50f;

    /// <summary>
    /// 시설 이동 애니메이션을 담당하는 DOTween 트윈 인스턴스입니다.
    /// </summary>
    private Tween moveTween;

    // =================================================================================
    // Unity Event Functions
    // =================================================================================

    /// <summary>
    /// 컴포넌트 초기화 시 호출됩니다. 렌더러 설정 및 이동 트윈을 생성합니다.
    /// </summary>
    private void Start()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer == null)
        {
            Debug.LogError("Facilities: SpriteRenderer 컴포넌트를 찾을 수 없습니다!");
            return;
        }

        // 1. 현재 위치에서 목표 지점(targetX)까지의 거리를 계산합니다.
        float distance = Mathf.Abs(targetX - transform.position.x);

        // 2. 속도를 기반으로 이동에 걸리는 시간을 계산합니다. (시간 = 거리 / 속력)
        float duration = distance / speed;

        // 3. DOTween 트윈을 생성합니다.
        moveTween = transform.DOMoveX(targetX, duration)
            .SetEase(Ease.Linear) // 등속 운동
            .SetAutoKill(false)   // 일시정지/재생을 위해 자동 소멸 방지
            .Pause();             // 생성 시 대기 상태로 시작

        // 4. 트윈이 완료되면(화면 밖으로 나가면) 오브젝트를 파괴하여 정리합니다.
        moveTween.OnComplete(() =>
        {
            Destroy(gameObject);
        });

        // 5. 초기 설정상 움직여야 한다면 이동을 시작합니다.
        if (isMove)
        {
            StartMove();
        }
    }

    /// <summary>
    /// 매 프레임 호출됩니다. GameManager의 상태에 따라 이동을 제어합니다.
    /// </summary>
    void Update()
    {
        // 트윈이 없거나 GameManager가 없으면 로직을 수행하지 않습니다.
        if (moveTween == null || GameManager.Instance == null)
        {
            return;
        }

        // 1. 게임이 일시정지 상태라면 이동을 멈춥니다.
        if (GameManager.Instance.isGamePaused)
        {
            moveTween.Pause();
        }
        // 2. 게임이 진행 중이고 이동해야 하는 상태라면 이동을 계속합니다.
        else if (isMove)
        {
            moveTween.Play();
        }
    }

    /// <summary>
    /// 오브젝트 파괴 시 호출됩니다. 트윈을 정리합니다.
    /// </summary>
    private void OnDestroy()
    {
        if (moveTween != null)
        {
            moveTween.Kill(); // 트윈을 안전하게 종료
        }
    }

    // =================================================================================
    // Public Methods
    // =================================================================================

    /// <summary>
    /// 시설의 이동을 시작합니다.
    /// </summary>
    public void StartMove()
    {
        isMove = true;
        // 게임이 일시정지 상태가 아닐 때만 즉시 이동을 시작합니다.
        if (moveTween != null && (GameManager.Instance == null || !GameManager.Instance.isGamePaused))
        {
            moveTween.Play();
        }
    }

    /// <summary>
    /// 시설의 이동을 멈춥니다.
    /// </summary>
    public void StopMove()
    {
        isMove = false;
        if (moveTween != null)
        {
            moveTween.Pause();
        }
    }

    /// <summary>
    /// 시설 이벤트를 시작함을 알립니다. (GameManager 등 외부에서 호출)
    /// 플레이어와의 상호작용 상태를 갱신합니다.
    /// </summary>
    public void StartFacilitieEvent()
    {
        // 이미 상호작용한 경우 중복 실행을 방지합니다.
        isContacted = true;

        // 실제 자원 변경 등의 로직은 GameManager에서 처리합니다.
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