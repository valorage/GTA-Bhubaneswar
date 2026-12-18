using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Something the player can use with E (talk, pick up, start mission...).</summary>
public class Interactable : MonoBehaviour
{
    public static readonly List<Interactable> All = new List<Interactable>();
    public string prompt = "Interact";
    public float radius = 2.5f;
    public Func<bool> available = () => true;
    public Action onInteract;

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);
}
