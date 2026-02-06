using System;
using System.Collections.Generic;
using Mediapipe.Tasks.Vision.HandLandmarker;
using UnityEngine;

namespace Mediapipe.Unity.Sample.HandLandmarkDetection
{
  using NormalizedLandmark = Mediapipe.Tasks.Components.Containers.NormalizedLandmark;
  public class PistolGestureDetector : MonoBehaviour
  {
    [SerializeField] private ShootingGameRunner _runner;
    [SerializeField] private float _cooldownDuration = 0.4f;
    [SerializeField] private float _rayExtension = 1f;
    [Header("Thumb Trigger")]
    [SerializeField, Tooltip("Thumb spread ratio above this = cocked")]
    private float _thumbCockedThreshold = 1.0f;
    [SerializeField, Tooltip("Thumb spread ratio below this = fired")]
    private float _thumbFiredThreshold = 0.7f;

    // Landmark indices
    private const int WRIST = 0;
    private const int THUMB_TIP = 4;
    private const int INDEX_MCP = 5;
    private const int INDEX_PIP = 6;
    private const int INDEX_TIP = 8;
    private const int MIDDLE_MCP = 9;
    private const int MIDDLE_TIP = 12;
    private const int RING_MCP = 13;
    private const int RING_TIP = 16;
    private const int PINKY_MCP = 17;
    private const int PINKY_TIP = 20;

    private enum TriggerState { Idle, ThumbUp, Fired, Cooldown }
    private TriggerState _triggerState = TriggerState.Idle;
    private float _cooldownTimer;
    private float _poseGraceTimer;
    private const float POSE_GRACE_DURATION = 0.25f;

    public bool IsPistolPose { get; private set; }
    public bool IsHandDetected { get; private set; }
    public Vector2 AimPosition { get; private set; }

    public event Action OnFire;

    private void OnEnable()
    {
      if (_runner != null)
        _runner.OnHandLandmarkResult += OnResult;
    }

    private void OnDisable()
    {
      if (_runner != null)
        _runner.OnHandLandmarkResult -= OnResult;
    }

    private void OnResult(HandLandmarkerResult result)
    {
      if (result.handLandmarks == null || result.handLandmarks.Count == 0 ||
          result.handLandmarks[0].landmarks == null || result.handLandmarks[0].landmarks.Count < 21)
      {
        IsHandDetected = false;
        IsPistolPose = false;
        return;
      }

      IsHandDetected = true;
      var lm = result.handLandmarks[0].landmarks;

      // Combine hand position (fingertip) + finger direction
      var mcp = new Vector2(lm[INDEX_MCP].x, lm[INDEX_MCP].y);
      var tip = new Vector2(lm[INDEX_TIP].x, lm[INDEX_TIP].y);
      var dir = (tip - mcp).normalized;
      AimPosition = tip + dir * _rayExtension;

      // Detect pistol pose
      IsPistolPose = CheckPistolPose(lm);
    }

    private void Update()
    {
      if (!IsHandDetected)
      {
        _triggerState = TriggerState.Idle;
        return;
      }

      switch (_triggerState)
      {
        case TriggerState.Idle:
          if (IsPistolPose && IsThumbUp())
          {
            _triggerState = TriggerState.ThumbUp;
          }
          break;

        case TriggerState.ThumbUp:
          // Grace period: pose can briefly break during thumb flick
          if (IsPistolPose)
            _poseGraceTimer = POSE_GRACE_DURATION;
          else
            _poseGraceTimer -= Time.deltaTime;

          if (_poseGraceTimer <= 0f)
          {
            _triggerState = TriggerState.Idle;
          }
          else if (IsThumbDown())
          {
            _triggerState = TriggerState.Fired;
            _cooldownTimer = _cooldownDuration;
            Debug.Log($"[Pistol] FIRE! spread={GetThumbSpread():F2} aim=({AimPosition.x:F2}, {AimPosition.y:F2})");
            OnFire?.Invoke();
          }
          break;

        case TriggerState.Fired:
          _triggerState = TriggerState.Cooldown;
          break;

        case TriggerState.Cooldown:
          _cooldownTimer -= Time.deltaTime;
          if (_cooldownTimer <= 0f)
          {
            _triggerState = TriggerState.Idle;
          }
          break;
      }
    }

    // Store latest landmarks for thumb checks in Update
    private List<NormalizedLandmark> _cachedLandmarks;

    private bool CheckPistolPose(List<NormalizedLandmark> lm)
    {
      _cachedLandmarks = lm;

      // Index extended: tip further from wrist than PIP
      bool indexExtended = IsExtended(lm, INDEX_TIP, INDEX_PIP, WRIST);

      // Count curled fingers (tip closer to wrist than PIP)
      bool middleCurled = IsCurled(lm, MIDDLE_TIP, 11, WRIST); // MIDDLE_PIP=11
      bool ringCurled = IsCurled(lm, RING_TIP, 15, WRIST);     // RING_PIP=15
      bool pinkyCurled = IsCurled(lm, PINKY_TIP, 19, WRIST);   // PINKY_PIP=19

      int curledCount = (middleCurled ? 1 : 0) + (ringCurled ? 1 : 0) + (pinkyCurled ? 1 : 0);

      // Require index extended + at least 2 of 3 fingers curled
      return indexExtended && curledCount >= 2;
    }

    private static bool IsExtended(List<NormalizedLandmark> lm, int tipIdx, int pipIdx, int wristIdx)
    {
      var wrist = new Vector2(lm[wristIdx].x, lm[wristIdx].y);
      float tipDist = Vector2.Distance(new Vector2(lm[tipIdx].x, lm[tipIdx].y), wrist);
      float pipDist = Vector2.Distance(new Vector2(lm[pipIdx].x, lm[pipIdx].y), wrist);
      return tipDist > pipDist;
    }

    private static bool IsCurled(List<NormalizedLandmark> lm, int tipIdx, int pipIdx, int wristIdx)
    {
      var wrist = new Vector2(lm[wristIdx].x, lm[wristIdx].y);
      float tipDist = Vector2.Distance(new Vector2(lm[tipIdx].x, lm[tipIdx].y), wrist);
      float pipDist = Vector2.Distance(new Vector2(lm[pipIdx].x, lm[pipIdx].y), wrist);
      return tipDist < pipDist;
    }

    // How far the thumb tip is from the index finger, normalized by palm size.
    // High = thumb spread away (cocked), Low = thumb closed toward index (fired).
    private float GetThumbSpread()
    {
      if (_cachedLandmarks == null || _cachedLandmarks.Count < 21) return 0f;
      var thumbTip = new Vector2(_cachedLandmarks[THUMB_TIP].x, _cachedLandmarks[THUMB_TIP].y);
      var indexPip = new Vector2(_cachedLandmarks[INDEX_PIP].x, _cachedLandmarks[INDEX_PIP].y);
      var wrist = new Vector2(_cachedLandmarks[WRIST].x, _cachedLandmarks[WRIST].y);
      var indexMcp = new Vector2(_cachedLandmarks[INDEX_MCP].x, _cachedLandmarks[INDEX_MCP].y);

      float thumbToIndex = Vector2.Distance(thumbTip, indexPip);
      float palmSize = Vector2.Distance(wrist, indexMcp);
      return palmSize > 0.001f ? thumbToIndex / palmSize : 0f;
    }

    private bool IsThumbUp()
    {
      return GetThumbSpread() > _thumbCockedThreshold;
    }

    private bool IsThumbDown()
    {
      return GetThumbSpread() < _thumbFiredThreshold;
    }
  }
}
