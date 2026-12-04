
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

    [Header("Elementos del gameplay")]
    public GameObject[] gameplayElements;

    [Header("Puntaje final")]
    public Text victoryScoreText;
    public Text defeatScoreText;

    // =====================================================
    // ANIMACIÓN DEL CÓMIC
    // =====================================================

    [Header("Viñetas de la página izquierda")]
    public RectTransform[] leftComicPanels;

    [Header("Viñetas de la página derecha")]
    public RectTransform[] rightComicPanels;

    [Header("Configuración de animación")]
    [Min(0f)] public float comicSlideDuration = 0.5f;
    [Min(0f)] public float comicPanelInterval = 0.15f;
    [Min(0f)] public float comicSlideDistance = 1400f;

    private Vector2[] leftOriginalPositions;
    private Vector2[] rightOriginalPositions;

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
    // SECUENCIA DE PANTALLAS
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

        CacheComicPositions();

        StartCoroutine(PlayIntroductionSequence());
    }

    private IEnumerator PlayIntroductionSequence()
    {
        SetPanel(comicPanel, true);

        // Primero izquierda y después derecha
        yield return StartCoroutine(AnimateComicPanels());

        // Tiempo para leer el cómic completo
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
    // ANIMACIÓN DE VIÑETAS
    // =====================================================

    private void CacheComicPositions()
    {
        leftOriginalPositions = GetOriginalPositions(leftComicPanels);
        rightOriginalPositions = GetOriginalPositions(rightComicPanels);
    }

    private Vector2[] GetOriginalPositions(RectTransform[] panels)
    {
        if (panels == null)
            return new Vector2[0];

        Vector2[] positions = new Vector2[panels.Length];

        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] != null)
                positions[i] = panels[i].anchoredPosition;
        }

        return positions;
    }

    // =====================================================
    // ANIMACIÓN SECUENCIAL DE LAS DOS PÁGINAS
    // =====================================================

    private IEnumerator AnimateComicPanels()
    {
        // Preparar ambas páginas fuera de pantalla
        PreparePanelsForAnimation(
            leftComicPanels,
            leftOriginalPositions,
            -1f
        );

        PreparePanelsForAnimation(
            rightComicPanels,
            rightOriginalPositions,
            1f
        );

        // PRIMERO: entran las viñetas de la página izquierda
        yield return StartCoroutine(
            AnimateSinglePage(
                leftComicPanels,
                leftOriginalPositions,
                -1f
            )
        );

        // SEGUNDO: entran las viñetas de la página derecha
        yield return StartCoroutine(
            AnimateSinglePage(
                rightComicPanels,
                rightOriginalPositions,
                1f
            )
        );

        // Asegurar posiciones finales
        RestorePanelPositions(
            leftComicPanels,
            leftOriginalPositions
        );

        RestorePanelPositions(
            rightComicPanels,
            rightOriginalPositions
        );
    }

    // =====================================================
    // ANIMAR UNA PÁGINA COMPLETA
    // =====================================================

    private IEnumerator AnimateSinglePage(
        RectTransform[] panels,
        Vector2[] originalPositions,
        float direction
    )
    {
        float totalTime = GetAnimationTotalTime(panels);
        float elapsed = 0f;

        while (elapsed < totalTime)
        {
            AnimatePage(
                panels,
                originalPositions,
                direction,
                elapsed
            );

            elapsed += Time.deltaTime;
            yield return null;
        }

        RestorePanelPositions(
            panels,
            originalPositions
        );
    }

    // =====================================================
    // PREPARAR VIÑETAS FUERA DE PANTALLA
    // =====================================================

    private void PreparePanelsForAnimation(
        RectTransform[] panels,
        Vector2[] originalPositions,
        float direction
    )
    {
        if (panels == null)
            return;

        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] == null)
                continue;

            Vector2 startPosition = originalPositions[i];

            startPosition.x += comicSlideDistance * direction;

            panels[i].anchoredPosition = startPosition;
        }
    }

    // =====================================================
    // CALCULAR DURACIÓN DE UNA PÁGINA
    // =====================================================

    private float GetAnimationTotalTime(RectTransform[] panels)
    {
        if (panels == null || panels.Length == 0)
            return 0f;

        float lastDelay = (panels.Length - 1) * comicPanelInterval;

        return lastDelay + comicSlideDuration;
    }

    // =====================================================
    // DESPLAZAR VIÑETAS
    // =====================================================

    private void AnimatePage(
        RectTransform[] panels,
        Vector2[] originalPositions,
        float direction,
        float elapsed
    )
    {
        if (panels == null)
            return;

        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] == null)
                continue;

            float delay = i * comicPanelInterval;

            float progress;

            if (comicSlideDuration <= 0f)
                progress = elapsed >= delay ? 1f : 0f;
            else
                progress = Mathf.Clamp01(
                    (elapsed - delay) / comicSlideDuration
                );

            progress = Mathf.SmoothStep(0f, 1f, progress);

            Vector2 startPosition = originalPositions[i];
            startPosition.x += comicSlideDistance * direction;

            panels[i].anchoredPosition = Vector2.Lerp(
                startPosition,
                originalPositions[i],
                progress
            );
        }
    }

    // =====================================================
    // RESTAURAR POSICIONES
    // =====================================================

    private void RestorePanelPositions(
        RectTransform[] panels,
        Vector2[] originalPositions
    )
    {
        if (panels == null)
            return;

        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] != null)
                panels[i].anchoredPosition = originalPositions[i];
        }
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
