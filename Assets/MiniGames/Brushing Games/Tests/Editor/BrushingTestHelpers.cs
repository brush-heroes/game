using System.Reflection;
using UnityEngine;

namespace BrushHeroes.BrushingGames.Tests
{
    /// <summary>Utilidades compartidas para tests del minijuego Brushing.</summary>
    internal static class BrushingTestHelpers
    {
        static readonly FieldInfo ScoreInstanceBacking =
            typeof(BrushingScoreManager).GetField("<Instance>k__BackingField",
                BindingFlags.NonPublic | BindingFlags.Static);

        public static void ClearScoreManagerSingleton()
        {
            var managers = Object.FindObjectsOfType<BrushingScoreManager>(true);
            for (int i = 0; i < managers.Length; i++)
            {
                if (managers[i] != null)
                    Object.DestroyImmediate(managers[i].gameObject);
            }

            ScoreInstanceBacking?.SetValue(null, null);
        }

        public static BrushingScoreManager CreateScoreManager(string objectName = "BrushingScoreManager")
        {
            ClearScoreManagerSingleton();

            var go = new GameObject(objectName);
            var score = go.AddComponent<BrushingScoreManager>();

            if (BrushingScoreManager.Instance != score)
                ScoreInstanceBacking?.SetValue(null, score);

            return score;
        }
    }
}
