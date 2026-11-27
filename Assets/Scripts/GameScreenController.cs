using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameScreenController : MonoBehaviour
{
    // =====================================================
    // CONFIGURACIÓN GENERAL
    // =====================================================

    [Header("Modo de funcionamiento")]
    [Tooltip("Activar en la escena Menu. Desactivar en GameScene.")]
    public bool isMenuScene = false;

    [Header("Nombres de escenas")]
    public string gameplaySceneName = "GameScene";
    public string menuSceneName = "Menu";

    // =====================================================
    // MENÚ PRINCIPAL
    // =====================================================

    [Header("Configuración del menú")]
    public Text menuPromptText;
    public string menuPrompt = "PRESIONE CUALQUIER COLOR PARA COMENZAR";

    [Tooltip("Estas teclas deben coincidir con las asignadas a Aura, Nyx, Pulse y Ray.")]
    public KeyCode[] startKeys =
    {
        KeyCode.Minus,
        KeyCode.Comma,
        KeyCode.Period,
        KeyCode.N
    };

    // =====================================================
    // CONTROL DE GAME SCENE
    // =====================================================

    [Header("Referencia al controlador del juego")]
    public RhythmLaneController rhythmController;

    [Header("Paneles de introducción")]
    public GameObject comicPanel;
    public GameObject loadingPanel;
    public GameObject tutorialPanel;

    [Header("Paneles de resultados")]
    public GameObject victoryPanel;
    public GameObject defeatPanel;

    [Header("Elementos que se muestran durante el gameplay")]
    [Tooltip("Asignar LaneArea, ProgressBar, LivesContainer, ScoreText y ComboText.")]
    public GameObject[] gameplayElements;

    [Header("Puntaje final")]
    public Text victoryScoreText;
    public Text defeatScoreText;

    // =====================================================
    // DURACIONES
    // =====================================================

    [Header("Duración de cada pantalla (segundos)")]
    [Min(0f)] public float comicDuration = 5f;
    [Min(0f)] public float loadingDuration = 3f;
    [Min(0f)] public float tutorialDuration = 5f;
    [Min(0f)] public float resultDuration = 5f;

    private bool resultShown = false;
    private bool loadingGameplay = false;

    private void Start()
    {
        if (isMenuScene)
        {
            InitializeMenu();
        }
        else
        {
            InitializeGameScene();
        }
    }

    private void Update()
    {
        if (!isMenuScene || loadingGameplay)
            return;

        if (AnyStartKeyPressed())
        {
            loadingGameplay = true;
            SceneManager.LoadScene(gameplaySceneName);
        }
    }

    // =====================================================
    // MENÚ PRINCIPAL
    // =====================================================

    private void InitializeMenu()
    {
        if (menuPromptText != null)
        {
            menuPromptText.text = menuPrompt;
            menuPromptText.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogWarning(
                "Menu Prompt Text no está asignado en GameScreenController."
            );
        }
    }

    private bool AnyStartKeyPressed()
    {
        if (startKeys == null)
            return false;

        foreach (KeyCode key in startKeys)
        {
            if (key != KeyCode.None && Input.GetKeyDown(key))
                return true;
        }

        return false;
    }

    // =====================================================
    // SECUENCIA DE PANTALLAS DE GAME SCENE
    // =====================================================

    private void InitializeGameScene()
    {
        SetPanel(comicPanel, false);
        SetPanel(loadingPanel, false);
        SetPanel(tutorialPanel, false);
        SetPanel(victoryPanel, false);
        SetPanel(defeatPanel, false);

        SetGameplayElements(false);

        if (rhythmController == null)
        {
            Debug.LogError(
                "Rhythm Controller no está asignado en GameScreenController."
            );
            return;
        }

        StartCoroutine(PlayIntroductionSequence());
    }

    private IEnumerator PlayIntroductionSequence()
    {
        SetPanel(comicPanel, true);
        yield return new WaitForSeconds(comicDuration);

        SetPanel(comicPanel, false);
        SetPanel(loadingPanel, true);
        yield return new WaitForSeconds(loadingDuration);

        SetPanel(loadingPanel, false);
        SetPanel(tutorialPanel, true);
        yield return new WaitForSeconds(tutorialDuration);

        SetPanel(tutorialPanel, false);
        SetGameplayElements(true);

        if (rhythmController != null)
            rhythmController.StartGame();
    }

    // =====================================================
    // RESULTADOS
    // =====================================================

    public void ShowResult(bool victory, int finalScore)
    {
        if (isMenuScene || resultShown)
            return;

        resultShown = true;

        StopAllCoroutines();

        SetPanel(comicPanel, false);
        SetPanel(loadingPanel, false);
        SetPanel(tutorialPanel, false);

        SetGameplayElements(false);

        SetPanel(victoryPanel, victory);
        SetPanel(defeatPanel, !victory);

        if (victory)
        {
            if (victoryScoreText != null)
                victoryScoreText.text = "Puntaje final: " + finalScore;
            else
                Debug.LogWarning(
                    "Victory Score Text no está asignado en GameScreenController."
                );
        }
        else
        {
            if (defeatScoreText != null)
                defeatScoreText.text = "Puntaje final: " + finalScore;
            else
                Debug.LogWarning(
                    "Defeat Score Text no está asignado en GameScreenController."
                );
        }

        StartCoroutine(ReturnToMenuAfterDelay());
    }

    private IEnumerator ReturnToMenuAfterDelay()
    {
        yield return new WaitForSeconds(resultDuration);
        SceneManager.LoadScene(menuSceneName);
    }

    // =====================================================
    // UTILIDADES
    // =====================================================

    private void SetPanel(GameObject panel, bool state)
    {
        if (panel != null)
            panel.SetActive(state);
    }

    private void SetGameplayElements(bool state)
    {
        if (gameplayElements == null)
            return;

        foreach (GameObject element in gameplayElements)
        {
            if (element != null)
                element.SetActive(state);
        }
    }
}
