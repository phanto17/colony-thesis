using System;
using System.Collections.Generic;
using System.IO;
using Colony.Building;
using Colony.Core;
using Colony.Data;
using Colony.Economy;
using Colony.Persistence;
using Colony.Population;
using Colony.UI;
using UnityEngine;

namespace Colony.Game
{
    /// <summary>
    /// The one place where the game's objects are created and handed to each other.
    /// Scene components never look each other up; they receive what they need from here.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const float HALF = 0.5f;
        private const string QUICK_SAVE_FILE_NAME = "colony-save.json";

        [SerializeField] private SimulationSettings _simulationSettings;
        [SerializeField] private GameDatabase _gameDatabase;
        [SerializeField] private StorageSettings _storageSettings;
        [SerializeField] private EnergySettings _energySettings;
        [SerializeField] private PopulationSettings _populationSettings;
        [SerializeField] private BuildGridSettings _buildGridSettings;
        [SerializeField] private MapLayout _mapLayout;
        [SerializeField] private Camera _camera;
        [SerializeField] private IsometricCameraRig _cameraRig;
        [SerializeField] private BuildingPlacementController _placementController;
        [SerializeField] private PlacedBuildingsView _placedBuildingsView;
        [SerializeField] private GroundFeaturesView _groundFeaturesView;
        [SerializeField] private BuildingPickerView _buildingPicker;
        [SerializeField] private HudView _hud;
        [SerializeField] private TimeControlsView _timeControls;
        [SerializeField] private FactoryPanelView _factoryPanel;

        private PrototypeControls _controls;
        private Simulation _simulation;
        private PopulationSystem _population;
        private ColonySaver _saver;
        private SaveFileConverter _saveFileConverter;
        private SaveFileStore _saveFileStore;

        private void Awake()
        {
            if (!AreReferencesAssigned())
            {
                Debug.LogError(
                    $"{nameof(GameBootstrap)}: assign every field in the Inspector, and a game database " +
                    "with at least one building. The game was not started.",
                    this);
                return;
            }

            IReadOnlyList<string> dataProblemList = FindDataProblems();
            if (dataProblemList.Count > 0)
            {
                LogDataProblems(dataProblemList);
                return;
            }

            _simulation = new Simulation(dayLengthSeconds: _simulationSettings.DayLengthSeconds);

            GlobalStorage storage = new GlobalStorage(_gameDatabase.Resources, _storageSettings, _simulation.EventBus);
            storage.AddStartingStock();

            PowerSystem power = new PowerSystem(
                storage,
                _energySettings,
                _simulation.EventBus,
                _simulation.Calendar,
                _simulation.Clock.TickSeconds);
            _simulation.AddSystem(power);

            // After the power balance, so a tick that cuts the power stops mining and production
            // at once. Mining comes first, so a factory can use what was mined in the same tick.
            MiningSystem mining = new MiningSystem(storage, power, _simulation.Clock.TickSeconds);
            _simulation.AddSystem(mining);

            ProductionSystem production = new ProductionSystem(storage, power, _simulation.Clock.TickSeconds);
            _simulation.AddSystem(production);

            _population = new PopulationSystem(
                _simulation.Calendar,
                storage,
                _populationSettings,
                _simulation.EventBus);
            // The event bus belongs to this object, so the subscription ends with it.
            _simulation.EventBus.Subscribe<ColonyLost>(PauseWhenColonyLost);

            BuildGridGeometry geometry = new BuildGridGeometry(
                _buildGridSettings.CellSizeMetres,
                _buildGridSettings.ColumnCount,
                _buildGridSettings.RowCount);
            GroundMap ground = GroundMap.Create(
                _mapLayout,
                _buildGridSettings.ColumnCount,
                _buildGridSettings.RowCount);
            BuildGrid grid = new BuildGrid(ground);
            BuildingRegistry registry = new BuildingRegistry(grid, storage, power, production, mining);
            BuildSite site = new BuildSite(_camera, geometry, _buildGridSettings.BuildLevelHeightMetres);

            _saver = new ColonySaver(_simulation, registry, storage, power, _population);
            _saveFileConverter = new SaveFileConverter(_gameDatabase);
            _saveFileStore = new SaveFileStore(Path.Combine(Application.persistentDataPath, QUICK_SAVE_FILE_NAME));

            _controls = new PrototypeControls();
            _controls.Enable();

            _cameraRig.Initialize(_controls, _buildGridSettings.BuildLevelHeightMetres, GetPanLimitMetres());
            _groundFeaturesView.Initialize(_mapLayout, site);
            _placedBuildingsView.Initialize(registry, site);
            _buildingPicker.Initialize(_gameDatabase.Buildings);
            _hud.Initialize(
                _simulation.Calendar,
                storage,
                _gameDatabase.Resources,
                power,
                _population,
                _simulation.EventBus);
            _timeControls.Initialize(_simulation.Clock, _simulationSettings.GameSpeeds, _population);
            _factoryPanel.Initialize(registry, production, _gameDatabase.Recipes);
            _placementController.Initialize(
                _controls,
                site,
                registry,
                _buildingPicker,
                _factoryPanel,
                _hud,
                _gameDatabase.Buildings);
        }

        private void Update()
        {
            // Null when Awake stopped early.
            if (_simulation == null)
            {
                return;
            }

            if (_controls.WasQuickSavePressedThisFrame)
            {
                QuickSave();
            }
            else if (_controls.WasQuickLoadPressedThisFrame)
            {
                QuickLoad();
            }

            if (_controls.WasPausePressedThisFrame)
            {
                _timeControls.TogglePause();
            }

            // Unscaled time: the simulation has its own pause and speed, so Unity's time
            // scale must not change it a second time.
            _simulation.Update(Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            _controls?.Dispose();
        }

        /// <summary>
        /// The game is over (GDD section 15): time stops, so the "Colony lost" message on the HUD
        /// stays over a frozen colony.
        /// </summary>
        private void PauseWhenColonyLost(ColonyLost lost)
        {
            _simulation.Clock.Pause();
        }

        private void QuickSave()
        {
            try
            {
                _saveFileStore.Write(_saveFileConverter.ToJson(_saver.Capture()));
            }
            catch (SaveFileException exception)
            {
                _hud.ShowMessage(HudText.FormatSaveFailed(exception.Message));
                Debug.LogWarning($"{nameof(GameBootstrap)}: {exception.Message}", this);
                return;
            }

            _hud.ShowMessage(HudText.GAME_SAVED_MESSAGE);
        }

        /// <summary>
        /// Replaces the colony with the quick save. If there is no save yet or the save cannot
        /// be used, the game that was running goes on unchanged and the HUD says why.
        /// </summary>
        private void QuickLoad()
        {
            try
            {
                if (!_saveFileStore.TryRead(out string saveText))
                {
                    _hud.ShowMessage(HudText.NO_SAVED_GAME_MESSAGE);
                    return;
                }

                _saver.Apply(_saveFileConverter.FromJson(saveText));
            }
            catch (SaveFileException exception)
            {
                _hud.ShowMessage(HudText.FormatLoadFailed(exception.Message));
                Debug.LogWarning($"{nameof(GameBootstrap)}: {exception.Message}", this);
                return;
            }

            // Pause and speed are not saved. A lost colony stays frozen under "Colony lost";
            // any other colony runs, even when the game before the load had stopped.
            if (_population.IsLost)
            {
                _simulation.Clock.Pause();
            }
            else
            {
                _simulation.Clock.Resume();
            }

            _hud.ShowMessage(HudText.GAME_LOADED_MESSAGE);
        }

        private bool AreReferencesAssigned()
        {
            return _simulationSettings != null
                && _gameDatabase != null
                && _gameDatabase.Buildings.Count > 0
                && _storageSettings != null
                && _energySettings != null
                && _populationSettings != null
                && _buildGridSettings != null
                && _mapLayout != null
                && _camera != null
                && _cameraRig != null
                && _placementController != null
                && _placedBuildingsView != null
                && _groundFeaturesView != null
                && _buildingPicker != null
                && _hud != null
                && _timeControls != null
                && _factoryPanel != null;
        }

        private IReadOnlyList<string> FindDataProblems()
        {
            List<string> problemList = new List<string>(_gameDatabase.Validate());
            problemList.AddRange(_simulationSettings.Validate());
            problemList.AddRange(_storageSettings.Validate(_gameDatabase.Resources));
            problemList.AddRange(_energySettings.Validate(_gameDatabase.Resources, _storageSettings));
            problemList.AddRange(_populationSettings.Validate(_gameDatabase.Resources));
            problemList.AddRange(_buildGridSettings.Validate());
            problemList.AddRange(_mapLayout.Validate(_gameDatabase, _buildGridSettings));
            return problemList;
        }

        private void LogDataProblems(IReadOnlyList<string> dataProblemList)
        {
            string problemLines = string.Join(Environment.NewLine, dataProblemList);
            Debug.LogError(
                $"{nameof(GameBootstrap)}: the game data has {dataProblemList.Count} problem(s), so " +
                $"the game was not started. Fix them in the assets:{Environment.NewLine}{problemLines}",
                _gameDatabase);
        }

        private Vector2 GetPanLimitMetres()
        {
            float halfCellSizeMetres = _buildGridSettings.CellSizeMetres * HALF;
            return new Vector2(
                _buildGridSettings.ColumnCount * halfCellSizeMetres,
                _buildGridSettings.RowCount * halfCellSizeMetres);
        }
    }
}
