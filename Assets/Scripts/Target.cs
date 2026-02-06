using System;
using System.Collections;
using UnityEngine;

namespace Mediapipe.Unity.Sample.HandLandmarkDetection
{
  using Color = UnityEngine.Color;
  public class Target : MonoBehaviour
  {
    [SerializeField] private float _hitRadius = 2f;
    [SerializeField] private int _pointValue = 100;
    [SerializeField] private float _hitAnimDuration = 0.3f;

    private Renderer _renderer;
    private Color _originalColor;
    private bool _isHit;

    public int PointValue => _pointValue;
    public bool IsHit => _isHit;

    public event Action<Target> OnHit;

    private void Awake()
    {
      _renderer = GetComponentInChildren<Renderer>();
      if (_renderer != null)
        _originalColor = _renderer.material.color;
    }

    public bool TryHit(Vector3 aimWorldPosition)
    {
      if (_isHit) return false;

      float dist = Vector3.Distance(transform.position, aimWorldPosition);
      if (dist <= _hitRadius)
      {
        _isHit = true;
        StartCoroutine(HitAnimation());
        OnHit?.Invoke(this);
        return true;
      }
      return false;
    }

    private IEnumerator HitAnimation()
    {
      float elapsed = 0f;
      Vector3 startScale = transform.localScale;
      Vector3 endScale = startScale * 1.5f;

      while (elapsed < _hitAnimDuration)
      {
        elapsed += Time.deltaTime;
        float t = elapsed / _hitAnimDuration;

        if (_renderer != null)
          _renderer.material.color = Color.Lerp(Color.red, new Color(1f, 0f, 0f, 0f), t);
        transform.localScale = Vector3.Lerp(startScale, endScale, t);

        yield return null;
      }

      Destroy(gameObject);
    }
  }
}
