using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One place seen in first person: a set of screens (one per direction you can face),
/// each a full-screen UI object with a background image and hotspots on top.
/// Make one per location as a prefab (copy SampleRoom), swap the backgrounds, move the hotspots.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class FirstPersonRoom : MonoBehaviour
{
    [Tooltip("Screens in turning order (right arrow goes to the next). Empty = use the direct children.")]
    [SerializeField] private List<RectTransform> screens = new List<RectTransform>();
    [Tooltip("Turning right from the last screen comes back to the first (like walls of a room).")]
    [SerializeField] private bool wrapAround = true;

    public bool WrapAround => wrapAround;

    public int ScreenCount
    {
        get
        {
            CollectScreens();
            return screens.Count;
        }
    }

    /// <summary>Activates screen <paramref name="index"/> and hides the others.</summary>
    public void ShowScreen(int index)
    {
        CollectScreens();
        for (int i = 0; i < screens.Count; i++)
        {
            if (screens[i] != null)
            {
                screens[i].gameObject.SetActive(i == index);
            }
        }
    }

    public RectTransform GetScreen(int index)
    {
        CollectScreens();
        return index >= 0 && index < screens.Count ? screens[index] : null;
    }

    /// <summary>Sets options from code (tests, rooms built at runtime).</summary>
    public void Configure(bool wrap, params RectTransform[] roomScreens)
    {
        wrapAround = wrap;
        screens = new List<RectTransform>(roomScreens);
    }

    private void CollectScreens()
    {
        screens.RemoveAll(s => s == null);
        if (screens.Count > 0)
        {
            return;
        }

        foreach (Transform child in transform)
        {
            if (child is RectTransform rect)
            {
                screens.Add(rect);
            }
        }
    }
}
