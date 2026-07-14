using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어의 4가지 핵심 자원(기름, 돈, 음식, 물)과 체력을 관리하는 클래스입니다.
/// 수치 변경 시 UI 업데이트를 위한 이벤트를 발생시킵니다.
/// </summary>
public class Resources : MonoBehaviour
{
    // =================================================================================
    // Public Member Variables (공개 멤버 변수)
    // =================================================================================

    [Header("Oil Settings")]
    [Tooltip("기름(Oil)의 최대 보유량입니다.")]
    public int maxOil = 100;

    [Tooltip("현재 보유 중인 기름(Oil)의 양입니다.")]
    public int oil = 0;

    [Header("Money Settings")]
    [Tooltip("돈(Money)의 최대 보유량입니다.")]
    public int maxMoney = 1000;

    [Tooltip("현재 보유 중인 돈(Money)의 양입니다.")]
    public int money = 0;

    [Header("Food Settings")]
    [Tooltip("음식(Food)의 최대 보유량입니다.")]
    public int maxFood = 100;

    [Tooltip("현재 보유 중인 음식(Food)의 양입니다.")]
    public int food = 0;

    [Header("Water Settings")]
    [Tooltip("물(Water)의 최대 보유량입니다.")]
    public int maxWater = 100;

    [Tooltip("현재 보유 중인 물(Water)의 양입니다.")]
    public int water = 0;

    [Header("Health Settings")]
    [Tooltip("플레이어의 최대 체력입니다.")]
    public int maxHealth = 3;

    [Tooltip("플레이어의 현재 체력입니다.")]
    public int currentHealth;

    // --- Events for UI (UI 업데이트를 위한 델리게이트 이벤트) ---

    /// <summary>
    /// 기름 수치가 변경될 때 호출되는 이벤트입니다. 변경된 값을 매개변수로 전달합니다.
    /// </summary>
    public event Action<int> OnOilChanged;

    /// <summary>
    /// 돈 수치가 변경될 때 호출되는 이벤트입니다. 변경된 값을 매개변수로 전달합니다.
    /// </summary>
    public event Action<int> OnMoneyChanged;

    /// <summary>
    /// 음식 수치가 변경될 때 호출되는 이벤트입니다. 변경된 값을 매개변수로 전달합니다.
    /// </summary>
    public event Action<int> OnFoodChanged;

    /// <summary>
    /// 물 수치가 변경될 때 호출되는 이벤트입니다. 변경된 값을 매개변수로 전달합니다.
    /// </summary>
    public event Action<int> OnWaterChanged;

    /// <summary>
    /// 체력 수치가 변경될 때 호출되는 이벤트입니다. 변경된 값을 매개변수로 전달합니다.
    /// </summary>
    public event Action<int> OnHealthChanged;

    // =================================================================================
    // Private Member Variables (비공개 멤버 변수)
    // =================================================================================

    // 현재 선언된 비공개 변수가 없습니다.

    // =================================================================================
    // Unity Event Functions (유니티 이벤트 함수)
    // =================================================================================

    /// <summary>
    /// 게임 오브젝트가 시작될 때 호출됩니다.
    /// 체력을 초기화하고, 모든 UI 리스너들에게 현재 상태를 알립니다.
    /// </summary>
    private void Start()
    {
        // 체력을 최대치로 초기화
        currentHealth = maxHealth;

        // 초기 UI 동기화를 위해 모든 이벤트 강제 호출
        NotifyAllChanges();
    }

    // =================================================================================
    // Public Methods (공개 메서드)
    // =================================================================================

    /// <summary>
    /// 현재 모든 자원의 상태를 구독자(UI 등)에게 강제로 알립니다.
    /// 주로 게임 로드 직후나 초기화 시 UI 갱신을 위해 사용됩니다.
    /// </summary>
    public void NotifyAllChanges()
    {
        OnOilChanged?.Invoke(oil);
        OnMoneyChanged?.Invoke(money);
        OnFoodChanged?.Invoke(food);
        OnWaterChanged?.Invoke(water);
        OnHealthChanged?.Invoke(currentHealth);
    }

    // --- Oil Management (기름 관리) ---

    /// <summary>
    /// 기름을 지정된 양만큼 추가합니다. 최대치를 초과할 수 없습니다.
    /// </summary>
    /// <param name="amount">추가할 기름의 양</param>
    public void AddOil(int amount)
    {
        oil += amount;
        if (oil > maxOil) oil = maxOil;

        // 변경 사항 알림
        OnOilChanged?.Invoke(oil);
    }

    /// <summary>
    /// 기름을 지정된 양만큼 사용합니다. 0 미만으로 내려갈 수 없습니다.
    /// </summary>
    /// <param name="amount">사용할 기름의 양</param>
    public void UseOil(int amount)
    {
        oil -= amount;
        if (oil < 0) oil = 0;

        // 변경 사항 알림
        OnOilChanged?.Invoke(oil);
    }

    // --- Money Management (돈 관리) ---

    /// <summary>
    /// 돈을 지정된 양만큼 추가합니다. 최대치를 초과할 수 없습니다.
    /// </summary>
    /// <param name="amount">추가할 돈의 양</param>
    public void AddMoney(int amount)
    {
        money += amount;
        if (money > maxMoney) money = maxMoney;

        // 변경 사항 알림
        OnMoneyChanged?.Invoke(money);
    }

    /// <summary>
    /// 돈을 지정된 양만큼 사용합니다. 0 미만으로 내려갈 수 없습니다.
    /// </summary>
    /// <param name="amount">사용할 돈의 양</param>
    public void UseMoney(int amount)
    {
        money -= amount;
        if (money < 0) money = 0;

        // 변경 사항 알림
        OnMoneyChanged?.Invoke(money);
    }

    // --- Food Management (음식 관리) ---

    /// <summary>
    /// 음식을 지정된 양만큼 추가합니다. 최대치를 초과할 수 없습니다.
    /// </summary>
    /// <param name="amount">추가할 음식의 양</param>
    public void AddFood(int amount)
    {
        food += amount;
        if (food > maxFood) food = maxFood;

        // 변경 사항 알림
        OnFoodChanged?.Invoke(food);
    }

    /// <summary>
    /// 음식을 지정된 양만큼 사용합니다. 0 미만으로 내려갈 수 없습니다.
    /// </summary>
    /// <param name="amount">사용할 음식의 양</param>
    public void UseFood(int amount)
    {
        food -= amount;
        if (food < 0) food = 0;

        // 변경 사항 알림
        OnFoodChanged?.Invoke(food);
    }

    // --- Water Management (물 관리) ---

    /// <summary>
    /// 물을 지정된 양만큼 추가합니다. 최대치를 초과할 수 없습니다.
    /// </summary>
    /// <param name="amount">추가할 물의 양</param>
    public void AddWater(int amount)
    {
        water += amount;
        if (water > maxWater) water = maxWater;

        // 변경 사항 알림
        OnWaterChanged?.Invoke(water);
    }

    /// <summary>
    /// 물을 지정된 양만큼 사용합니다. 0 미만으로 내려갈 수 없습니다.
    /// </summary>
    /// <param name="amount">사용할 물의 양</param>
    public void UseWater(int amount)
    {
        water -= amount;
        if (water < 0) water = 0;

        // 변경 사항 알림
        OnWaterChanged?.Invoke(water);
    }

    // --- Health Management (체력 관리) ---

    /// <summary>
    /// 체력을 지정된 양만큼 회복합니다. 최대치를 초과할 수 없습니다.
    /// </summary>
    /// <param name="amount">회복할 체력의 양</param>
    public void AddHealth(int amount)
    {
        currentHealth += amount;
        if (currentHealth > maxHealth) currentHealth = maxHealth;

        // 변경 사항 알림
        OnHealthChanged?.Invoke(currentHealth);
    }

    /// <summary>
    /// 체력을 지정된 양만큼 감소시킵니다. 0 미만으로 내려갈 수 없습니다.
    /// 체력이 0이 되면 경고 로그를 출력합니다.
    /// </summary>
    /// <param name="amount">감소시킬 체력의 양</param>
    public void UseHealth(int amount)
    {
        currentHealth -= amount;
        if (currentHealth < 0) currentHealth = 0;

        // 변경 사항 알림
        OnHealthChanged?.Invoke(currentHealth);

        if (currentHealth == 0)
        {
            Debug.LogWarning("체력이 0이 되었습니다!");
            // TODO: 게임 오버 로직 호출
        }
    }

    /// <summary>
    /// 플레이어의 사망 여부(체력이 0 이하인지)를 반환합니다.
    /// </summary>
    /// <returns>사망했으면 true, 생존했으면 false</returns>
    public bool IsDead()
    {
        return currentHealth <= 0;
    }

    // =================================================================================
    // Private Methods (비공개 메서드)
    // =================================================================================

    // 현재 선언된 비공개 메서드가 없습니다.
}