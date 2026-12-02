using UnityEngine;

public sealed class TrialPickup : MonoBehaviour
{
    [SerializeField] private bool addsTime;

    public bool AddsTime => addsTime;
    public void SetTimeBonus() => addsTime = true;
}
