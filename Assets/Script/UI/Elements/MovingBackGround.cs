using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

/// <summary>
/// [DOTween 버전]
/// 배경 이미지를 일정한 속도로 스크롤하여 무한히 움직이는 효과를 주는 클래스입니다.
/// </summary>
public class MovingBackGround : MonoBehaviour
{
    // =================================================================================
    // Public Member Variables
    // =================================================================================

    /// <summary>
    /// 배경이 현재 움직이고 있는지 여부를 나타냅니다.
    /// </summary>
    public bool isMove = false;

    // =================================================================================
    // Private Member Variables
    // =================================================================================

    [SerializeField]
    [Range(1f, 200f)]
    [Tooltip("배경이 스크롤되는 속도입니다.")]
    private float speed = 3f;

    [SerializeField]
    [Tooltip("배경이 반복되는 위치 값(주로 배경 이미지의 가로 길이)입니다. 이 값만큼 이동하면 위치가 초기화됩니다.")]
    private float posValue;

    /// <summary>
    /// 배경 스크롤 애니메이션을 담당하는 DOTween 트윈 인스턴스입니다.
    /// </summary>
    private Tween moveTween;

    // =================================================================================
    // Unity Event Functions
    // =================================================================================

    /// <summary>
    /// 컴포넌트 초기화 시 호출됩니다. 배경 위치를 설정하고 이동 트윈을 생성합니다.
    /// </summary>
    private void Start()
    {
        // 1. 배경의 시작 위치를 x=0으로 초기화합니다.
        Vector3 startPos = new Vector3(0, transform.position.y, transform.position.z);
        transform.position = startPos;

        // 2. 속도(speed)를 기반으로 한 번 루프 도는 데 걸리는 시간(duration)을 계산합니다.
        // (시간 = 거리 / 속력)
        float duration = posValue / speed;

        // 3. DOTween 트윈을 생성합니다.
        // 현재 위치에서 -posValue까지 이동하며, 무한 반복(LoopType.Restart)되도록 설정합니다.
        moveTween = transform.DOMoveX(-posValue, duration)
            .SetEase(Ease.Linear)           // 등속 운동
            .SetLoops(-1, LoopType.Restart) // 무한 반복 (끝나면 시작점으로 점프)
            .SetAutoKill(false)             // 재사용을 위해 자동 소멸 방지
            .Pause();                       // 시작 시 바로 재생하지 않고 대기

        // 4. 초기 설정에서 움직이도록 되어있다면 재생을 시작합니다.
        if (isMove)
        {
            StartMove();
        }
    }

    /// <summary>
    /// 매 프레임 호출됩니다. 게임 상태(일시정지 등)에 따라 배경 움직임을 제어합니다.
    /// </summary>
    private void Update()
    {
        // 트윈이 없거나 GameManager가 없으면 아무 작업도 하지 않습니다.
        if (moveTween == null || GameManager.Instance == null)
        {
            return;
        }

        // 1. 게임이 일시정지 상태라면 배경 이동을 멈춥니다.
        if (GameManager.Instance.isGamePaused)
        {
            moveTween.Pause();
        }
        // 2. 게임이 진행 중이고 배경이 움직여야 하는 상태라면 이동을 재생합니다.
        else if (isMove)
        {
            moveTween.Play();
        }
    }

    /// <summary>
    /// 오브젝트가 파괴될 때 호출됩니다. 메모리 누수 방지를 위해 트윈을 제거합니다.
    /// </summary>
    private void OnDestroy()
    {
        if (moveTween != null)
        {
            moveTween.Kill(); // 실행 중인 트윈을 안전하게 종료
        }
    }

    // =================================================================================
    // Public Methods
    // =================================================================================

    /// <summary>
    /// 배경 스크롤 움직임을 시작합니다.
    /// </summary>
    public void StartMove()
    {
        isMove = true;
        // 게임이 일시정지 상태가 아닐 때만 즉시 트윈을 재생합니다.
        if (GameManager.Instance == null || !GameManager.Instance.isGamePaused)
        {
            moveTween.Play();
        }
    }

    /// <summary>
    /// 배경 스크롤 움직임을 멈춥니다.
    /// </summary>
    public void StopMove()
    {
        isMove = false;
        if (moveTween != null)
        {
            moveTween.Pause();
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