using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Mediapipe.Unity.Sample.HandLandmarkDetection
{
  using Image = UnityEngine.UI.Image;
  public class ShootingGameUI : MonoBehaviour
  {
    [Header("Panels")]
    [SerializeField] private GameObject _menuPanel;
    [SerializeField] private GameObject _hudPanel;
    [SerializeField] private GameObject _gameOverPanel;

    [Header("HUD")]
    [SerializeField] private Text _scoreText;
    [SerializeField] private Text _timerText;

    [Header("Game Over")]
    [SerializeField] private Text _finalScoreText;

    [Header("Buttons")]
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _restartButton;

    [Header("Effects")]
    [SerializeField] private Image _muzzleFlashImage;
    [SerializeField] private float _muzzleFlashDuration = 0.08f;

    [Header("References")]
    [SerializeField] private GameManager _gameManager;

    private void Awake()
    {
      if (_startButton != null)
        _startButton.onClick.AddListener(OnStartClicked);
      if (_restartButton != null)
        _restartButton.onClick.AddListener(OnRestartClicked);

      if (_muzzleFlashImage != null)
        _muzzleFlashImage.gameObject.SetActive(false);
    }

    private void Start()
    {
      ShowMenu();
    }

    private void Update()
    {
      if (_gameManager == null) return;

      if (_gameManager.CurrentState == GameManager.GameState.Playing)
      {
        if (_scoreText != null)
          _scoreText.text = $"Score: {_gameManager.Score}";
        if (_timerText != null)
          _timerText.text = $"Time: {Mathf.CeilToInt(_gameManager.TimeRemaining)}";
      }
    }

    public void ShowMenu()
    {
      SetPanelActive(_menuPanel, true);
      SetPanelActive(_hudPanel, false);
      SetPanelActive(_gameOverPanel, false);
    }

    public void ShowHUD()
    {
      SetPanelActive(_menuPanel, false);
      SetPanelActive(_hudPanel, true);
      SetPanelActive(_gameOverPanel, false);
    }

    public void ShowGameOver(int finalScore)
    {
      SetPanelActive(_menuPanel, false);
      SetPanelActive(_hudPanel, false);
      SetPanelActive(_gameOverPanel, true);

      if (_finalScoreText != null)
        _finalScoreText.text = $"Final Score: {finalScore}";
    }

    public void ShowMuzzleFlash()
    {
      if (_muzzleFlashImage != null)
        StartCoroutine(MuzzleFlashRoutine());
    }

    private IEnumerator MuzzleFlashRoutine()
    {
      _muzzleFlashImage.gameObject.SetActive(true);
      yield return new WaitForSeconds(_muzzleFlashDuration);
      _muzzleFlashImage.gameObject.SetActive(false);
    }

    private void OnStartClicked()
    {
      _gameManager?.StartGame();
    }

    private void OnRestartClicked()
    {
      _gameManager?.RestartGame();
    }

    private static void SetPanelActive(GameObject panel, bool active)
    {
      if (panel != null)
        panel.SetActive(active);
    }
  }
}
