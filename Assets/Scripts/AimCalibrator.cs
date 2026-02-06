using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mediapipe.Unity.Sample.HandLandmarkDetection
{
  public class AimCalibrator : MonoBehaviour
  {
    [SerializeField] private PistolGestureDetector _gestureDetector;
    [SerializeField] private Camera _camera;
    [SerializeField] private GameObject _markerPrefab;
    [SerializeField] private float _worldZ = 80f;

    // World-space corners matching AimCursor clamp bounds
    private static readonly Vector3[] _cornerWorldPositions = new Vector3[]
    {
      new Vector3(-9f, -5f, 80f), // bottom-left
      new Vector3( 9f, -5f, 80f), // bottom-right
      new Vector3(-9f,  5f, 80f), // top-left
      new Vector3( 9f,  5f, 80f), // top-right
    };

    private Vector2[] _targetViewportPositions;

    private readonly List<Vector2> _rawSamples = new List<Vector2>();
    private readonly List<Vector2> _targetSamples = new List<Vector2>();
    private int _currentIndex = -1;
    private GameObject _currentMarker;

    // Affine transform: calibrated = A * raw + B
    // calibrated_x = _ax * raw_x + _bx * raw_y + _cx
    // calibrated_y = _ay * raw_x + _by * raw_y + _cy
    private float _ax = 1f, _bx, _cx;
    private float _ay, _by = 1f, _cy;

    public bool IsCalibrated { get; private set; }
    public bool IsCalibrating => _targetViewportPositions != null && _currentIndex >= 0 && _currentIndex < _targetViewportPositions.Length;
    public int CurrentPoint => _currentIndex;
    public int TotalPoints => _cornerWorldPositions.Length;

    public event Action OnCalibrationComplete;

    public void StartCalibration()
    {
      // Convert world corners to viewport positions for this camera
      _targetViewportPositions = new Vector2[_cornerWorldPositions.Length];
      for (int i = 0; i < _cornerWorldPositions.Length; i++)
      {
        var vp = _camera.WorldToViewportPoint(_cornerWorldPositions[i]);
        // AimCursor applies viewport.y = 1 - norm.y, so store targets in pre-flip space
        _targetViewportPositions[i] = new Vector2(vp.x, 1f - vp.y);
      }

      IsCalibrated = false;
      _rawSamples.Clear();
      _targetSamples.Clear();
      _currentIndex = 0;

      _gestureDetector.OnFire += OnFire;
      ShowMarker(_currentIndex);
    }

    public void CancelCalibration()
    {
      _gestureDetector.OnFire -= OnFire;
      _currentIndex = -1;
      DestroyMarker();
    }

    /// <summary>
    ///   Remap a raw normalized aim position using the calibration transform.
    /// </summary>
    public Vector2 Calibrate(Vector2 raw)
    {
      if (!IsCalibrated) return raw;
      return new Vector2(
        _ax * raw.x + _bx * raw.y + _cx,
        _ay * raw.x + _by * raw.y + _cy
      );
    }

    private void OnFire()
    {
      if (!IsCalibrating) return;

      // Record the raw aim position and the known target
      var raw = _gestureDetector.AimPosition;
      var target = _targetViewportPositions[_currentIndex];

      _rawSamples.Add(raw);
      _targetSamples.Add(target);

      Debug.Log($"Calibration point {_currentIndex + 1}/{TotalPoints}: raw=({raw.x:F3},{raw.y:F3}) → target=({target.x:F3},{target.y:F3})");

      _currentIndex++;

      if (_currentIndex >= _targetViewportPositions.Length)
      {
        // All points collected
        _gestureDetector.OnFire -= OnFire;
        DestroyMarker();
        ComputeAffineTransform();
        _currentIndex = -1;
        IsCalibrated = true;
        Debug.Log("Calibration complete!");
        OnCalibrationComplete?.Invoke();
      }
      else
      {
        ShowMarker(_currentIndex);
      }
    }

    private void ShowMarker(int index)
    {
      DestroyMarker();

      var worldPos = _cornerWorldPositions[index];

      if (_markerPrefab != null)
      {
        _currentMarker = Instantiate(_markerPrefab, worldPos, Quaternion.identity);
      }
      else
      {
        // Fallback: create a simple sphere
        _currentMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _currentMarker.transform.position = worldPos;
        _currentMarker.transform.localScale = Vector3.one * 3f;
        var renderer = _currentMarker.GetComponent<Renderer>();
        if (renderer != null)
          renderer.material.color = UnityEngine.Color.yellow;
      }
    }

    private void DestroyMarker()
    {
      if (_currentMarker != null)
      {
        Destroy(_currentMarker);
        _currentMarker = null;
      }
    }

    private Vector3 ViewportToWorldAtZ(Vector2 viewportPos)
    {
      var ray = _camera.ViewportPointToRay(new Vector3(viewportPos.x, viewportPos.y, 0f));
      var plane = new Plane(Vector3.forward, new Vector3(0f, 0f, _worldZ));
      if (plane.Raycast(ray, out float enter))
        return ray.GetPoint(enter);
      return new Vector3(0f, 0f, _worldZ);
    }

    /// <summary>
    ///   Solve for the affine transform using least squares.
    ///   target = M * [raw_x, raw_y, 1]^T
    ///   Normal equation: (A^T A) params = A^T b
    /// </summary>
    private void ComputeAffineTransform()
    {
      int n = _rawSamples.Count;
      if (n < 3)
      {
        Debug.LogWarning("Need at least 3 calibration points for affine transform");
        return;
      }

      // Build A^T*A (3x3) and A^T*bx, A^T*by (3x1) for normal equations
      float sumXX = 0, sumXY = 0, sumX = 0;
      float sumYY = 0, sumY = 0;
      float sumDxX = 0, sumDxY = 0, sumDx = 0;
      float sumDyX = 0, sumDyY = 0, sumDy = 0;

      for (int i = 0; i < n; i++)
      {
        float sx = _rawSamples[i].x;
        float sy = _rawSamples[i].y;
        float dx = _targetSamples[i].x;
        float dy = _targetSamples[i].y;

        sumXX += sx * sx;
        sumXY += sx * sy;
        sumX += sx;
        sumYY += sy * sy;
        sumY += sy;

        sumDxX += dx * sx;
        sumDxY += dx * sy;
        sumDx += dx;

        sumDyX += dy * sx;
        sumDyY += dy * sy;
        sumDy += dy;
      }

      // Solve 3x3 system: ATA * params = ATb
      // Using Cramer's rule
      // | sumXX  sumXY  sumX | | a |   | sumDxX |
      // | sumXY  sumYY  sumY | | b | = | sumDxY |
      // | sumX   sumY   n    | | c |   | sumDx  |

      float det = Determinant3(
        sumXX, sumXY, sumX,
        sumXY, sumYY, sumY,
        sumX, sumY, n
      );

      if (Mathf.Abs(det) < 1e-10f)
      {
        Debug.LogWarning("Calibration matrix is singular, using identity");
        return;
      }

      // Solve for x-component coefficients
      _ax = Determinant3(sumDxX, sumXY, sumX, sumDxY, sumYY, sumY, sumDx, sumY, n) / det;
      _bx = Determinant3(sumXX, sumDxX, sumX, sumXY, sumDxY, sumY, sumX, sumDx, n) / det;
      _cx = Determinant3(sumXX, sumXY, sumDxX, sumXY, sumYY, sumDxY, sumX, sumY, sumDx) / det;

      // Solve for y-component coefficients
      _ay = Determinant3(sumDyX, sumXY, sumX, sumDyY, sumYY, sumY, sumDy, sumY, n) / det;
      _by = Determinant3(sumXX, sumDyX, sumX, sumXY, sumDyY, sumY, sumX, sumDy, n) / det;
      _cy = Determinant3(sumXX, sumXY, sumDyX, sumXY, sumYY, sumDyY, sumX, sumY, sumDy) / det;

      Debug.Log($"Calibration transform: x = {_ax:F3}*rx + {_bx:F3}*ry + {_cx:F3}");
      Debug.Log($"Calibration transform: y = {_ay:F3}*rx + {_by:F3}*ry + {_cy:F3}");
    }

    private static float Determinant3(
      float a, float b, float c,
      float d, float e, float f,
      float g, float h, float i)
    {
      return a * (e * i - f * h)
           - b * (d * i - f * g)
           + c * (d * h - e * g);
    }
  }
}
