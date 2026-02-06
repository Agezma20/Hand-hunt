using UnityEngine;

namespace Mediapipe.Unity.Sample.HandLandmarkDetection
{
  public class GameManager : MonoBehaviour
  {
    [SerializeField] private PistolGestureDetector _gestureDetector;
    [SerializeField] private AimCursor _aimCursor;
    [SerializeField] private TargetSpawner _targetSpawner;
    [SerializeField] private ShootingGameUI _ui;
    [SerializeField] private AimCalibrator _calibrator;
    [SerializeField] private GameObject _shootVfxPrefab;
    [SerializeField] private float _gameDuration = 60f;

    public enum GameState { Menu, Playing, GameOver }

    public GameState CurrentState { get; private set; } = GameState.Menu;
    public int Score { get; private set; }
    public float TimeRemaining { get; private set; }
    public int Wave { get; private set; }

    private void OnEnable()
    {
      if (_gestureDetector != null)
        _gestureDetector.OnFire += OnFire;
    }

    private void OnDisable()
    {
      if (_gestureDetector != null)
        _gestureDetector.OnFire -= OnFire;
    }

    private void Update()
    {
      if (Input.GetKeyDown(KeyCode.C) && _calibrator != null && !_calibrator.IsCalibrating)
      {
        _calibrator.StartCalibration();
      }

      if (Input.GetKeyDown(KeyCode.Space) && CurrentState != GameState.Playing)
      {
        StartGame();
      }

      if (CurrentState != GameState.Playing) return;

      TimeRemaining -= Time.deltaTime;
      if (TimeRemaining <= 0f)
      {
        TimeRemaining = 0f;
        EndGame();
        return;
      }

      // Check if all targets hit → next wave
      if (_targetSpawner.AllTargetsHit())
      {
        Wave++;
        _targetSpawner.SpawnWave();
      }
    }

    public void StartGame()
    {
      Score = 0;
      Wave = 1;
      TimeRemaining = _gameDuration;
      CurrentState = GameState.Playing;

      _targetSpawner.ResetWaves();
      _targetSpawner.SpawnWave();

      _ui.ShowHUD();
    }

    public void RestartGame()
    {
      StartGame();
    }

    private void EndGame()
    {
      CurrentState = GameState.GameOver;
      _targetSpawner.ResetWaves();
      _ui.ShowGameOver(Score);
    }

    private void SpawnShootVfx(Vector3 position)
    {
      if (_shootVfxPrefab == null) return;
      var vfx = Instantiate(_shootVfxPrefab, position, Quaternion.identity);
      Destroy(vfx, 2f);
    }

    private void OnFire()
    {
      if (CurrentState != GameState.Playing) return;

      _ui.ShowMuzzleFlash();

      var aimPos = _aimCursor.SmoothedWorldPosition;
      SpawnShootVfx(aimPos);
      var targets = _targetSpawner.ActiveTargets;

      for (int i = targets.Count - 1; i >= 0; i--)
      {
        if (targets[i] != null && targets[i].TryHit(aimPos))
        {
          Score += targets[i].PointValue;
          break; // Only hit one target per shot
        }
      }
    }
  }
}
