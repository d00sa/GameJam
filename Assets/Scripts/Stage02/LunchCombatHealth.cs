using System;
using UnityEngine;

public sealed class LunchCombatHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maximum = 100;

    public int Current { get; private set; }
    public int Maximum => maximum;
    public bool IsAlive => Current > 0;

    public event Action<int, int> Changed;
    public event Action Depleted;

    private void Awake()
    {
        maximum = Mathf.Max(1, maximum);
        Current = maximum;
    }

    public void TakeDamage(int damage)
    {
        if (!IsAlive || damage <= 0)
            return;

        Current = Mathf.Max(0, Current - damage);
        Changed?.Invoke(Current, maximum);
        if (!IsAlive)
            Depleted?.Invoke();
    }

    public void Heal(int amount)
    {
        if (!IsAlive || amount <= 0 || Current >= maximum)
            return;

        Current += Mathf.Min(amount, maximum - Current);
        Changed?.Invoke(Current, maximum);
    }
}
