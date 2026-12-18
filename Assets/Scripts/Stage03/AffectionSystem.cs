using System;
using UnityEngine;

public sealed class AffectionSystem
{
    public const int Minimum = -100;
    public const int Maximum = 100;
    public int Value { get; private set; }
    public event Action<int, int> Changed;

    public void Apply(int points)
    {
        int previous = Value;
        Value = Mathf.Clamp(previous + points, Minimum, Maximum);
        Changed?.Invoke(Value, Value - previous);
    }

    public void Reset()
    {
        Value = 0;
        Changed?.Invoke(0, 0);
    }
}
