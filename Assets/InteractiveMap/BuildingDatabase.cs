using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

public class BuildingDatabase : MonoBehaviour
{
    [SerializeField]
    private TextAsset customDescriptions;

    private static BuildingDatabase instance;

    private void Awake() => instance = this;

    private static Dictionary<string, string> descriptions;

    public static bool TryGetDescription(string buildingName, string osmId, out string description)
    {
        if (descriptions == null)
        {
            var raw =
                instance != null
                && instance.customDescriptions != null
                && !string.IsNullOrWhiteSpace(instance.customDescriptions.text)
                    ? JsonConvert.DeserializeObject<Dictionary<string, string>>(
                        instance.customDescriptions.text
                    )
                    : null;

            descriptions = raw != null ? new(raw) : new();
        }

        if (
            !string.IsNullOrEmpty(buildingName)
            && descriptions.TryGetValue(buildingName, out description)
        )
            return true;

        if (!string.IsNullOrEmpty(osmId) && descriptions.TryGetValue(osmId, out description))
            return true;

        description = null;
        return false;
    }
}
