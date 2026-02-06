using System.Collections.Generic;
using UnityEngine;

namespace Mediapipe.Unity.Sample.HandLandmarkDetection
{
  public class TargetSpawner : MonoBehaviour
  {
    [SerializeField] private Camera _camera;
    [SerializeField] private GameObject _targetPrefab;
    [SerializeField] private float _spawnZ = 80f;
    [SerializeField] private int _startingTargetCount = 5;
    [SerializeField] private int _targetsPerWaveIncrease = 1;
    [SerializeField] private int _maxTargetsPerWave = 11;
    [Header("Spawn Margins (viewport 0-1)")]
    [SerializeField] private float _marginX = 0.1f;
    [SerializeField] private float _marginY = 0.1f;

    private readonly List<Target> _activeTargets = new List<Target>();
    private int _currentWave;

    // 11 predefined normalized positions spread across the screen
    private static readonly Vector2[] _predefinedPositions = new Vector2[]
    {
      new Vector2(0.15f, 0.20f),
      new Vector2(0.50f, 0.15f),
      new Vector2(0.85f, 0.20f),
      new Vector2(0.25f, 0.45f),
      new Vector2(0.50f, 0.40f),
      new Vector2(0.75f, 0.45f),
      new Vector2(0.15f, 0.65f),
      new Vector2(0.50f, 0.70f),
      new Vector2(0.85f, 0.65f),
      new Vector2(0.35f, 0.85f),
      new Vector2(0.65f, 0.85f),
    };

    public IReadOnlyList<Target> ActiveTargets => _activeTargets;

    public void SpawnWave()
    {
      if (_camera == null)
      {
        _camera = Camera.main;
        if (_camera == null)
        {
          Debug.LogError("[TargetSpawner] No camera assigned and no MainCamera found!");
          return;
        }
      }

      ClearTargets();
      _currentWave++;

      int count = Mathf.Min(_startingTargetCount + (_currentWave - 1) * _targetsPerWaveIncrease, _maxTargetsPerWave);
      count = Mathf.Min(count, _predefinedPositions.Length);

      // Shuffle positions
      var positions = new List<Vector2>(_predefinedPositions);
      ShuffleList(positions);

      for (int i = 0; i < count; i++)
      {
        var norm = positions[i];
        var worldPos = ViewportToWorld(norm);

        var go = Instantiate(_targetPrefab, worldPos, Quaternion.identity, transform);
        var target = go.GetComponent<Target>();
        if (target == null)
          target = go.AddComponent<Target>();
        target.OnHit += OnTargetHit;
        _activeTargets.Add(target);
      }
    }

    private Vector3 ViewportToWorld(Vector2 normalized)
    {
      // Apply margins so targets don't spawn at screen edges
      float vx = Mathf.Lerp(_marginX, 1f - _marginX, normalized.x);
      float vy = Mathf.Lerp(_marginY, 1f - _marginY, 1f - normalized.y);

      var ray = _camera.ViewportPointToRay(new Vector3(vx, vy, 0f));
      var plane = new Plane(Vector3.forward, new Vector3(0f, 0f, _spawnZ));
      if (plane.Raycast(ray, out float enter))
        return ray.GetPoint(enter);

      return new Vector3(0f, 0f, _spawnZ);
    }

    public bool AllTargetsHit()
    {
      return _activeTargets.Count == 0;
    }

    public void ResetWaves()
    {
      _currentWave = 0;
      ClearTargets();
    }

    private void OnTargetHit(Target target)
    {
      _activeTargets.Remove(target);
    }

    private void ClearTargets()
    {
      foreach (var t in _activeTargets)
      {
        if (t != null && t.gameObject != null)
          Destroy(t.gameObject);
      }
      _activeTargets.Clear();
    }

    private static void ShuffleList<T>(List<T> list)
    {
      for (int i = list.Count - 1; i > 0; i--)
      {
        int j = Random.Range(0, i + 1);
        (list[i], list[j]) = (list[j], list[i]);
      }
    }
  }
}
