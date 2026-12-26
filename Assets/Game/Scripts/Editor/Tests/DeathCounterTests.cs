#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using Bramblelume.Core;
using Bramblelume.Level;
using Bramblelume.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Bramblelume.Editor.Tests
{
    /// <summary>
    /// EditMode regression tests for the HUD Death Counter cache guard,
    /// StageManager duplicate-death protection, and version changelog integrity.
    /// </summary>
    public class DeathCounterTests
    {
        private readonly List<GameObject> tempObjects = new List<GameObject>();

        private GameObject CreateTempObject(string name)
        {
            GameObject go = new GameObject(name);
            tempObjects.Add(go);
            return go;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = tempObjects.Count - 1; i >= 0; i--)
            {
                if (tempObjects[i] != null)
                {
                    Object.DestroyImmediate(tempObjects[i]);
                }
            }
            tempObjects.Clear();
            StageManager.ResetPersistedRunState();
        }

        [Test]
        public void UpdateDeathsCount_WhileTextIsNull_DoesNotPoisonCache()
        {
            GameObject hudGo = CreateTempObject("Test_HUD");
            HUDController hud = hudGo.AddComponent<HUDController>();

            // Call before deathsText exists (and with statusHudContainer null so fallback does not spawn one)
            hud.UpdateDeathsCount(2);

            GameObject textGo = CreateTempObject("Test_DeathsText");
            TextMeshProUGUI deathsText = textGo.AddComponent<TextMeshProUGUI>();
            deathsText.text = "DEATHS 0";

            FieldInfo deathsTextField = typeof(HUDController).GetField("deathsText", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(deathsTextField, "Expected private field 'deathsText' on HUDController.");
            deathsTextField.SetValue(hud, deathsText);

            hud.UpdateDeathsCount(2);

            Assert.AreEqual("DEATHS 2", deathsText.text);
        }

        [Test]
        public void HandlePlayerDefeated_CalledTwiceConsecutively_IncrementsTotalDefeatsOnce()
        {
            // Presence of a HUDController prevents StageManager from starting a respawn coroutine in EditMode
            GameObject hudGo = CreateTempObject("Test_HUD_ForStage");
            hudGo.AddComponent<HUDController>();

            GameObject smGo = CreateTempObject("Test_StageManager");
            StageManager stageManager = smGo.AddComponent<StageManager>();

            int eventFireCount = 0;
            stageManager.OnPlayerDefeatedCountChanged += _ => eventFireCount++;

            stageManager.HandlePlayerDefeated();
            stageManager.HandlePlayerDefeated();

            Assert.AreEqual(1, stageManager.TotalDefeats);
            Assert.AreEqual(1, eventFireCount);
        }

        [Test]
        public void ValidateVersionConsistency_ReturnsTrue()
        {
            bool valid = BramblelumeVersionInfo.ValidateVersionConsistency(out string err);
            Assert.IsTrue(valid, $"Version consistency validation failed: {err}");
        }
    }
}
#endif
