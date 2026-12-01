using Colony.Core;
using Colony.Data;
using NUnit.Framework;
using UnityEditor;

namespace Colony.Tests.Project
{
    /// <summary>
    /// Checks the project's own data and settings, which a wrong click in the Editor can
    /// break without any code changing.
    /// </summary>
    public sealed class ProjectSetupTests
    {
        private const string SIMULATION_SETTINGS_PATH = "Assets/_Project/Data/SimulationSettings.asset";
        private const string MAIN_SCENE_PATH = "Assets/_Project/Scenes/Main.unity";

        [Test]
        public void SimulationSettingsAsset_ProjectData_CreatesSimulation()
        {
            SimulationSettings settings =
                AssetDatabase.LoadAssetAtPath<SimulationSettings>(SIMULATION_SETTINGS_PATH);

            Assert.That(settings, Is.Not.Null, $"Missing asset: {SIMULATION_SETTINGS_PATH}");
            Assert.DoesNotThrow(() => new Simulation(dayLengthSeconds: settings.DayLengthSeconds));
        }

        [Test]
        public void BuildScenes_ProjectSettings_MainSceneIsFirstAndOnly()
        {
            EditorBuildSettingsScene[] sceneArray = EditorBuildSettings.scenes;

            Assert.That(sceneArray.Length, Is.EqualTo(1));
            Assert.That(sceneArray[0].path, Is.EqualTo(MAIN_SCENE_PATH));
            Assert.That(sceneArray[0].enabled, Is.True);
        }
    }
}
