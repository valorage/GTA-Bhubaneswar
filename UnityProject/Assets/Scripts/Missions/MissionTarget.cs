using System;
using UnityEngine;

/// <summary>Marks a mission object that reacts to being punched or rammed (e.g. the chain snatcher).</summary>
public class MissionTarget : MonoBehaviour
{
    public Action onHit;
    public void Hit() => onHit?.Invoke();
}
