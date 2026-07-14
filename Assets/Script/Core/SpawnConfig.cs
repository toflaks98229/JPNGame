using UnityEngine;

/// <summary>
/// 게임 내 시설 생성 조건, 주기, 자원 임계값 등 밸런싱 데이터를 관리하는 설정 파일입니다.
/// 기획자가 이 에셋을 수정하여 게임의 난이도와 흐름을 조절할 수 있습니다.
/// </summary>
[CreateAssetMenu(fileName = "SpawnConfig", menuName = "Game/Spawn Config")]
public class SpawnConfig : ScriptableObject
{
    // ScriptableObject는 데이터 컨테이너이므로 주로 Public 변수로 구성됩니다.

    // =================================================================================
    // Public Member Variables
    // =================================================================================

    [Header("Time & Speed")]
    [Tooltip("시설이 생성되는 기본 주기(초)입니다.")]
    [Range(1f, 60f)]
    public float spawnInterval = 5f;

    [Tooltip("스폰 주기에 적용될 랜덤 오차 범위(초)입니다. (예: 2.0이면 ±2초)")]
    [Range(0f, 5f)]
    public float spawnTimeVariance = 2.0f;

    [Tooltip("플레이어가 시설로 이동하는 속도입니다.")]
    [Range(1f, 20f)]
    public float playerMoveSpeed = 5f;

    [Header("Resource Thresholds (Ratio 0.0 ~ 1.0)")]
    [Tooltip("기름이 이 비율 미만일 때 주유소가 우선 등장합니다.")]
    [Range(0f, 1f)]
    public float oilThresholdRatio = 0.3f;

    [Tooltip("음식이 이 비율 미만일 때 편의점이 우선 등장합니다.")]
    [Range(0f, 1f)]
    public float foodThresholdRatio = 0.3f;

    [Tooltip("물이 이 비율 미만일 때 편의점이 우선 등장합니다.")]
    [Range(0f, 1f)]
    public float waterThresholdRatio = 0.3f;

    [Header("Resource Thresholds (Absolute)")]
    [Tooltip("돈이 이 값 미만일 때 은행이 우선 등장합니다.")]
    public int moneyThreshold = 100;

    [Header("Rewards")]
    [Tooltip("퍼즐 한 문제당 지급되는 기본 보상량입니다.")]
    public int baseRewardPerProblem = 30;
}