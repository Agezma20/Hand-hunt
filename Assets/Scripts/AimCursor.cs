using UnityEngine;

namespace Mediapipe.Unity.Sample.HandLandmarkDetection
{
  public class AimCursor : MonoBehaviour
  {
    [SerializeField] private PistolGestureDetector _gestureDetector;
    [SerializeField] private AimCalibrator _calibrator;
    [SerializeField] private Camera _camera;
    [SerializeField] private float _worldZ = 80f;
    [SerializeField] private float _smoothSpeed = 15f;
    [Range(0.1f, 2f)]
    [SerializeField] private float _sensitivity = 0.5f;

    public Vector3 SmoothedWorldPosition { get; private set; }

    private void Update()
    {
      if (_gestureDetector == null || _camera == null) return;
      if (!_gestureDetector.IsHandDetected) return;

      var norm = _gestureDetector.AimPosition;

      // Apply calibration if available
      if (_calibrator != null && _calibrator.IsCalibrated)
      {
        norm = _calibrator.Calibrate(norm);
      }
      else
      {
        // Fallback: scale around center to reduce sensitivity
        norm = new Vector2(
          0.5f + (norm.x - 0.5f) * _sensitivity,
          0.5f + (norm.y - 0.5f) * _sensitivity
        );
      }

      // Cast a ray from the camera through the viewport point
      var viewport = new Vector3(norm.x, 1f - norm.y, 0f);
      var ray = _camera.ViewportPointToRay(viewport);

      // Intersect with the z=_worldZ plane
      var plane = new Plane(Vector3.forward, new Vector3(0f, 0f, _worldZ));
      if (plane.Raycast(ray, out float enter))
      {
        var targetPos = ray.GetPoint(enter);
        targetPos.x = Mathf.Clamp(targetPos.x, -9f, 9f);
        targetPos.y = Mathf.Clamp(targetPos.y, -5f, 5f);

        SmoothedWorldPosition = Vector3.Lerp(SmoothedWorldPosition, targetPos, Time.deltaTime * _smoothSpeed);
        transform.position = SmoothedWorldPosition;
      }
    }
  }
}
