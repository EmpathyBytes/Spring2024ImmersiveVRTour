using System.Collections.Generic;
using UnityEngine;

public class LightDimmer : MonoBehaviour
{
    public List<LightControl> lights = new List<LightControl>();

    // Optional: LED indicators / rocker animation on the wall switch.
    [SerializeField] private DimmerSwitchVisual switchVisual;

    // Starts at level 3 (0.8) which matches the intensity the room's lights are authored at.
    private int currentLevel = 3;
    private int totalLevels = 5;

    private void Start()
    {
        if (switchVisual != null) switchVisual.SetLevel(currentLevel, false);
    }

    public void OnButtonPressed()
    {
        currentLevel = (currentLevel + 1) % totalLevels;

        foreach (LightControl light in lights)
        {
            light.SetLevel(currentLevel);
        }

        if (switchVisual != null) switchVisual.SetLevel(currentLevel);
    }
}
