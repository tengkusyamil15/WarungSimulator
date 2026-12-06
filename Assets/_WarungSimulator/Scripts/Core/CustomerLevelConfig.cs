using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CustomerLevelConfig", menuName = "Warung Simulator/Customer Level Config")]
public class CustomerLevelConfig : ScriptableObject
{
    [Serializable]
    public class Level
    {
        public string levelName = "Level";
        [Min(5f)] public float patienceSeconds = 60f;
        [Range(1, 5)] public int minItems = 1;
        [Range(1, 5)] public int maxItems = 2;
        [Min(1)] public int customersToComplete = 3;
        [Min(0f)] public float spawnDelay = 4f;
    }

    public List<Level> levels = new List<Level>
    {
        new Level { levelName = "Level 1", patienceSeconds = 60f, minItems = 1, maxItems = 2, customersToComplete = 3, spawnDelay = 4f },
        new Level { levelName = "Level 2", patienceSeconds = 50f, minItems = 2, maxItems = 3, customersToComplete = 4, spawnDelay = 3f },
        new Level { levelName = "Level 3", patienceSeconds = 40f, minItems = 3, maxItems = 5, customersToComplete = 5, spawnDelay = 2f },
    };

    public int Count => levels != null ? levels.Count : 0;

    public Level Get(int index)
    {
        if (levels == null || levels.Count == 0) return null;
        return levels[Mathf.Clamp(index, 0, levels.Count - 1)];
    }

    private void OnValidate()
    {
        if (levels == null) return;
        foreach (Level l in levels)
        {
            if (l == null) continue;
            l.minItems = Mathf.Clamp(l.minItems, 1, 5);
            l.maxItems = Mathf.Clamp(l.maxItems, l.minItems, 5);
        }
    }
}