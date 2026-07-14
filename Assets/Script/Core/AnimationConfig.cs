using UnityEngine;
using DG.Tweening;

/*
 * [DOTween Ease 타입 설명 및 가이드]
 * * 1. 접두사 (움직임의 시점)
 * - In...    : 시작할 때 효과 적용 (점점 빨라짐). 무거운 물체가 출발할 때 느낌.
 * - Out...   : 끝날 때 효과 적용 (점점 느려짐). UI가 나타나거나 물체가 멈출 때 가장 자연스러움.
 * - InOut... : 시작과 끝 모두 효과 적용 (빨라졌다 느려짐). 부드러운 왕복이나 반복 동작.
 * * 2. 접미사 (움직임의 성격/강도)
 * - ...Linear  : 등속 운동. 로봇이나 컨베이어 벨트 같은 기계적인 움직임.
 * - ...Sine    : 가장 부드러운 가속/감속. 호흡이나 둥둥 떠있는 느낌.
 * - ...Quad    : (추천) 적당한 가속/감속. UI 팝업, 이동 등 일반적인 연출의 표준.
 * - ...Cubic   : Quad보다 조금 더 급격한 변화.
 * - ...Quart   : Cubic보다 더 급격함.
 * - ...Quint   : Quart보다 더 급격함.
 * - ...Expo    : 아주 급격하게 휙! 하고 변함. 속도감이 필요할 때 사용.
 * * 3. 특수 효과 (강조 연출)
 * - ...Back    : 목표 지점을 살짝 지나쳤다가 돌아옴 (Out 기준). 쫀득한 느낌, 강조하고 싶을 때.
 * - ...Elastic : 고무줄처럼 띠용~ 하고 탄성 있게 움직임. 장난스러운 느낌.
 * - ...Bounce  : 공이 바닥에 튀기듯 통통통 튀며 자리를 잡음.
 */

/// <summary>
/// 게임 내 모든 DOTween 애니메이션 설정값을 관리하는 정적 클래스입니다.
/// 하드코딩을 방지하고 일관된 애니메이션 느낌을 주기 위해 사용합니다.
/// </summary>
public static class AnimationConfig
{
    // =================================================================================
    // 기본 설정
    // =================================================================================
    public const float DefaultDuration = 0.3f;
    public const Ease DefaultEase = Ease.OutQuad;

    // =================================================================================
    // Card (카드 관련)
    // =================================================================================
    [Header("Card Movement")]
    public const float CardMoveDuration = 0.3f; // Hand에서 정렬될 때 이동 시간
    public const float CardRotateDuration = 0.3f; // 회전 시간

    [Header("Card Interaction")]
    public const float CardHoverDuration = 0.2f; // 마우스 올렸을 때 반응 시간
    public const float CardHoverHeight = 40f;    // 마우스 올렸을 때 올라가는 Y 높이
    public const float CardDragRotationDuration = 0.4f; // 드래그 시작 시 회전 초기화 시간

    [Header("Card Idle")]
    public const float CardIdleDuration = 1.5f;  // 둥둥 떠다니는 애니메이션 주기
    public const float CardIdleHeight = 30f;     // 둥둥 떠다니는 높이 범위
    public const Ease CardIdleEase = Ease.InOutSine;

    [Header("Card Discard")]
    public const float CardDiscardDuration = 1.1f; // 카드가 버려질 때 날아가는 시간
    public const Ease CardDiscardEase = Ease.InBack;

    // =================================================================================
    // PuzzleSlot (슬롯 관련)
    // =================================================================================
    [Header("Slot Interaction")]
    public const float SlotHoverScale = 1.2f;    // 슬롯에 마우스 올렸을 때 크기 배율
    public const float SlotHoverDuration = 0.2f; // 슬롯 반응 시간
    public const float SlotShakeDuration = 0.5f; // 슬롯 흔들림 시간
    public const float SlotShakeStrength = 20f;  // 슬롯 흔들림 강도

    // =================================================================================
    // PuzzleManager (전체 문장 컨테이너 관련)
    // =================================================================================
    [Header("Sentence Container")]
    public const float SentenceEnterDuration = 0.8f; // 문장 등장 시간
    public const Ease SentenceEnterEase = Ease.OutQuad;

    public const float SentenceExitDuration = 0.8f;  // 문장 퇴장(해결 후) 시간
    public const Ease SentenceExitEase = Ease.InQuad;

    // =================================================================================
    // Facility Entry/Exit (시설 진입/퇴장 연출) 
    // =================================================================================
    [Header("Facility Transition")]
    public const float FacilityEntryDuration = 1.0f; // 시설 요소들이 화면 안으로 들어오는 시간
    public const Ease FacilityEntryEase = Ease.OutBack; // 쫀득하게 들어오는 느낌

    public const float FacilityExitDuration = 0.8f; // 시설 요소들이 화면 밖으로 나가는 시간
    public const Ease FacilityExitEase = Ease.InBack; // 안쪽으로 예비 동작 후 나가는 느낌

    // =================================================================================
    // GameManager & Feedback (게임 피드백 관련)
    // =================================================================================
    [Header("Damage Feedback")]
    public const float DamageShakeDuration = 0.3f; // 데미지 입었을 때 흔들리는 시간
    public const float DamageShakeStrengthUI = 30f; // UI 흔들림 강도 (픽셀)
    public const float DamageShakeStrengthCamera = 0.5f; // 카메라 흔들림 강도 (월드 유닛)
    public const int DamageShakeVibrato = 15;      // 흔들림 빈도
    public const float DamageShakeRandomness = 90f; // 흔들림 무작위성

    [Header("Game Flow Delays")]
    public const float PuzzleClearDelay = 0.8f; // 퍼즐 완료 후 UI 정리 전 대기 시간

    // =================================================================================
    // ResourceUI (자원 획득/소모 UI 연출)
    // =================================================================================
    [Header("Resource UI Feedback")]
    public const float ResourcePunchScale = 0.3f;       // 텍스트 갱신 시 펀치 효과 크기 (Vector3.one * 0.2f)
    public const float ResourcePunchDuration = 0.4f;    // 텍스트 펀치 효과 지속 시간

    public const float ResourceMoveDuration = 1.2f;     // 자원 획득 효과가 날아가는 시간
    public const Ease ResourceMoveEase = Ease.InBack;   // 자원 획득 효과 이징 타입

    public const float ResourceShakeDuration = 0.5f;    // 자원 아이콘 및 UI 흔들림 시간
    public const float ResourceShakeStrength = 15f;     // 자원 아이콘 및 UI 흔들림 강도
    public const int ResourceShakeVibrato = 20;         // 자원 아이콘 및 UI 흔들림 빈도
}