
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

public class RhythmLaneController : MonoBehaviour
{
    // =====================================================
    // PERSONAJES
    // =====================================================

    [System.Serializable]
    public class RhythmCharacter
    {
        public string characterName;
        public KeyCode key;
        public Color noteColor;
        public SpriteRenderer sprite;
    }

    private class RhythmNote
    {
        public RectTransform rectTransform;
        public Image image;

        public RhythmCharacter character;
        public RhythmCharacter character2;

        public RhythmCharacter pendingCharacter;
        public float pendingTime;
    }

    // Personajes que forman una seguidilla rápida de notas individuales.
    private List<RhythmCharacter> pendingSequence = new List<RhythmCharacter>();

    [Header("Personajes")]
    public RhythmCharacter aura;
    public RhythmCharacter nyx;
    public RhythmCharacter pulse;
    public RhythmCharacter ray;

    public SpriteRenderer cristySprite;

    private RhythmCharacter[] characters;

    // =====================================================
    // CONTROL DE PANTALLAS
    // =====================================================

    [Header("Control de pantallas")]
    public GameScreenController screenController;

    // =====================================================
    // ELEMENTOS DEL GAMEPLAY
    // =====================================================

    [Header("Elementos del gameplay en el Canvas")]
    public RectTransform laneArea;
    public Slider progressBar;
    public Text scoreText;
    public Text livesText; // Se conserva por compatibilidad, pero el contador visual lo reemplaza.
    public Text comboText;

    [Header("Contador visual de vidas")]
    public RectTransform livesContainer;
    [Tooltip("Asignar los cinco Image en orden: Life1, Life2, Life3, Life4, Life5.")]
    public Image[] lifeIcons;
    public Sprite activeLifeSprite;
    public Sprite inactiveLifeSprite;

    // =====================================================
    // CONFIGURACIÓN DE NOTAS
    // =====================================================

    [Header("Configuración de notas")]
    public RectTransform hitMarker;
    public Image notePrefab;

    public float noteSpeed = 350f;

    [FormerlySerializedAs("spawnInterval")]
    [Min(0.1f)]
    [Tooltip("Intervalo entre poses durante la primera fase (0-30 s).")]
    public float stage1SpawnInterval = 2f;

    [Min(0.1f)]
    [Tooltip("Intervalo entre poses durante la segunda fase (30-60 s).")]
    public float stage2SpawnInterval = 1.5f;

    [Min(0.1f)]
    [Tooltip("Intervalo entre poses durante la tercera fase (60-90 s).")]
    public float stage3SpawnInterval = 1.25f;

    public float noteSize = 40f;
    public float hitWindowPixels = 45f;

    private float currentSpawnInterval = 1.3f;

    [Header("Poses combinadas (dos colores simultáneos)")]
    [Range(0f, 1f)]
    [Tooltip("Probabilidad de una pose de dos colores simultáneos. Se mantiene baja.")]
    public float combinedNoteChance = 0.08f;

    public int pointsPerCombinedHit = 100;

    [Tooltip("Tiempo máximo entre las dos teclas de una pose combinada.")]
    public float chordWindow = 0.15f;

    [Header("Seguidillas rápidas (notas individuales consecutivas)")]
    [Range(0f, 1f)]
    [Tooltip("Probabilidad de iniciar una seguidilla durante la fase 1 (0-30 s).")]
    public float stage1SequenceChance = 0.02f;

    [Range(0f, 1f)]
    [Tooltip("Probabilidad de iniciar una seguidilla durante la fase 2 (30-60 s).")]
    public float stage2SequenceChance = 0.10f;

    [Range(0f, 1f)]
    [Tooltip("Probabilidad de iniciar una seguidilla durante la fase 3 (60-90 s).")]
    public float stage3SequenceChance = 0.18f;

    [Range(0f, 1f)]
    [Tooltip("Probabilidad de que la seguidilla tenga tres notas en lugar de dos.")]
    public float tripleSequenceChance = 0.35f;

    [Min(0.1f)]
    [Tooltip("Tiempo entre notas de una misma seguidilla.")]
    public float rapidSequenceSpawnInterval = 0.45f;

    private List<RhythmNote> activeNotes = new List<RhythmNote>();

    private float spawnTimer = 0f;

    // =====================================================
    // CONFIGURACIÓN DEL NIVEL
    // =====================================================

    [Header("Configuración del nivel")]
    [Tooltip("Duración total de la partida en segundos.")]
    public float levelDuration = 90f;

    [Tooltip("Duración de cada etapa de dificultad en segundos.")]
    public float difficultyStageDuration = 30f;

    public int maxLives = 5;
    public int pointsPerHit = 50;

    private int score = 0;
    private int lives = 0;
    private int combo = 0;

    private float elapsedTime = 0f;

    private bool gameStarted = false;
    private bool levelFinished = false;

    // =====================================================
    // REACCIONES VISUALES
    // =====================================================

    [Header("Duración de las reacciones")]
    public float successDisplayTime = 0.45f;

    [Header("Parpadeo al fallar")]
    public Color missColor = Color.black;
    public float blinkInterval = 0.12f;
    public int blinkCount = 2;

    private float reactionTimer = 0f;
    private float blinkTimer = 0f;

    private bool isBlinking = false;
    private bool blinkVisible = false;
    private bool successReaction = false;

    private int currentBlinkCount = 0;

    private RhythmCharacter reactionCharacter;
    private RhythmCharacter reactionCharacter2;

    // =====================================================
    // INICIO
    // =====================================================

    private void Start()
    {
        characters = new RhythmCharacter[]
        {
            aura,
            nyx,
            pulse,
            ray
        };

        InitializeLivesUI();

        // El contador numérico anterior queda reemplazado por los cristales.
        if (livesText != null)
            livesText.gameObject.SetActive(false);

        RestoreCharacterColors();

        UpdateUI();
    }

    private void Update()
    {
        if (!gameStarted || levelFinished)
            return;

        elapsedTime += Time.deltaTime;

        // Actualizar la dificultad según el tiempo transcurrido.
        UpdateDifficulty();

        UpdateLevelProgress();
        UpdateNotes();

        if (levelFinished)
            return;

        CheckInputs();

        if (levelFinished)
            return;

        UpdateReaction();

        spawnTimer += Time.deltaTime;

        float requiredSpawnInterval = GetRequiredSpawnInterval();

        if (spawnTimer >= requiredSpawnInterval)
        {
            SpawnNote();
            spawnTimer = 0f;
        }

        if (elapsedTime >= levelDuration)
        {
            WinGame();
        }
    }

    // =====================================================
    // ACTUALIZAR DIFICULTAD
    // =====================================================

    private void UpdateDifficulty()
    {
        float stageDuration = Mathf.Max(1f, difficultyStageDuration);

        if (elapsedTime < stageDuration)
        {
            currentSpawnInterval = stage1SpawnInterval;
        }
        else if (elapsedTime < stageDuration * 2f)
        {
            currentSpawnInterval = stage2SpawnInterval;
        }
        else
        {
            currentSpawnInterval = stage3SpawnInterval;
        }
    }

    // =====================================================
    // INICIAR PARTIDA
    // =====================================================

    public void StartGame()
    {
        ClearNotes();

        score = 0;
        lives = maxLives;
        combo = 0;

        elapsedTime = 0f;
        spawnTimer = 0f;
        pendingSequence.Clear();

        gameStarted = true;
        levelFinished = false;

        isBlinking = false;
        successReaction = false;

        reactionCharacter = null;
        reactionCharacter2 = null;

        // Comenzamos siempre en la primera etapa.
        UpdateDifficulty();

        RestoreCharacterColors();

        if (progressBar != null)
            progressBar.value = 0f;

        UpdateUI();
    }

    // =====================================================
    // GENERAR NOTAS
    // =====================================================

    private float GetRequiredSpawnInterval()
    {
        if (pendingSequence.Count > 0)
            return Mathf.Max(0.1f, rapidSequenceSpawnInterval);

        return Mathf.Max(0.1f, currentSpawnInterval);
    }

    private void SpawnNote()
    {
        if (laneArea == null || notePrefab == null || characters == null)
            return;

        if (characters.Length < 2)
            return;

        // Si una seguidilla está en curso, generar la siguiente nota individual.
        if (pendingSequence.Count > 0)
        {
            RhythmCharacter nextCharacter = pendingSequence[0];
            pendingSequence.RemoveAt(0);
            CreateSingleNote(nextCharacter);
            return;
        }

        // Las seguidillas tienen prioridad sobre las poses simultáneas.
        if (Random.value < GetCurrentSequenceChance())
        {
            PrepareSequence();
            return;
        }

        // Las poses de dos colores simultáneos conservan una probabilidad baja.
        if (Random.value < combinedNoteChance)
        {
            CreateCombinedNote();
            return;
        }

        RhythmCharacter character =
            characters[Random.Range(0, characters.Length)];

        CreateSingleNote(character);
    }

    private float GetCurrentSequenceChance()
    {
        float stageDuration = Mathf.Max(1f, difficultyStageDuration);

        if (elapsedTime < stageDuration)
            return stage1SequenceChance;

        if (elapsedTime < stageDuration * 2f)
            return stage2SequenceChance;

        return stage3SequenceChance;
    }

    private void PrepareSequence()
    {
        if (characters == null || characters.Length < 2)
            return;

        int sequenceLength =
            (characters.Length >= 3 && Random.value < tripleSequenceChance)
            ? 3
            : 2;

        // Mezclar personajes para que la seguidilla use colores diferentes.
        List<RhythmCharacter> availableCharacters =
            new List<RhythmCharacter>(characters);

        for (int i = availableCharacters.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            RhythmCharacter temp = availableCharacters[i];
            availableCharacters[i] = availableCharacters[randomIndex];
            availableCharacters[randomIndex] = temp;
        }

        pendingSequence.Clear();

        for (int i = 0; i < sequenceLength; i++)
            pendingSequence.Add(availableCharacters[i]);

        // La primera nota de la seguidilla aparece ahora.
        RhythmCharacter firstCharacter = pendingSequence[0];
        pendingSequence.RemoveAt(0);
        CreateSingleNote(firstCharacter);
    }

    private void CreateSingleNote(RhythmCharacter character)
    {
        if (character == null)
            return;

        Image newNote = Instantiate(notePrefab, laneArea);

        RectTransform noteRect = newNote.rectTransform;
        noteRect.sizeDelta = new Vector2(noteSize, noteSize);

        float spawnX = laneArea.rect.width / 2f + noteSize;
        noteRect.anchoredPosition = new Vector2(spawnX, 0f);

        RhythmNote rhythmNote = new RhythmNote();
        rhythmNote.rectTransform = noteRect;
        rhythmNote.image = newNote;
        rhythmNote.character = character;

        newNote.color = character.noteColor;
        activeNotes.Add(rhythmNote);
    }

    private void CreateCombinedNote()
    {
        Image newNote = Instantiate(notePrefab, laneArea);

        RectTransform noteRect = newNote.rectTransform;
        noteRect.sizeDelta = new Vector2(noteSize, noteSize);

        float spawnX = laneArea.rect.width / 2f + noteSize;
        noteRect.anchoredPosition = new Vector2(spawnX, 0f);

        RhythmNote rhythmNote = new RhythmNote();
        rhythmNote.rectTransform = noteRect;
        rhythmNote.image = newNote;

        int firstIndex = Random.Range(0, characters.Length);
        int secondIndex = Random.Range(0, characters.Length - 1);

        if (secondIndex >= firstIndex)
            secondIndex++;

        rhythmNote.character = characters[firstIndex];
        rhythmNote.character2 = characters[secondIndex];

        CreateCombinedVisual(
            newNote,
            rhythmNote.character.noteColor,
            rhythmNote.character2.noteColor
        );

        activeNotes.Add(rhythmNote);
    }

    private void CreateCombinedVisual(
        Image rootImage,
        Color firstColor,
        Color secondColor)
    {
        rootImage.enabled = false;

        Sprite noteSprite = rootImage.sprite;

        // Mitad izquierda.
        Image leftImage = CreateHalfImage(
            rootImage.rectTransform,
            noteSprite,
            "LeftColor",
            firstColor
        );

        RectTransform leftRect = leftImage.rectTransform;

        leftRect.anchorMin = new Vector2(0f, 0f);
        leftRect.anchorMax = new Vector2(0.5f, 1f);
        leftRect.offsetMin = Vector2.zero;
        leftRect.offsetMax = Vector2.zero;

        // Mitad derecha.
        Image rightImage = CreateHalfImage(
            rootImage.rectTransform,
            noteSprite,
            "RightColor",
            secondColor
        );

        RectTransform rightRect = rightImage.rectTransform;

        rightRect.anchorMin = new Vector2(0.5f, 0f);
        rightRect.anchorMax = new Vector2(1f, 1f);
        rightRect.offsetMin = Vector2.zero;
        rightRect.offsetMax = Vector2.zero;
    }

    private Image CreateHalfImage(
        RectTransform parent,
        Sprite sprite,
        string objectName,
        Color color)
    {
        GameObject halfObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        halfObject.transform.SetParent(parent, false);

        Image halfImage = halfObject.GetComponent<Image>();

        halfImage.sprite = sprite;
        halfImage.color = color;
        halfImage.raycastTarget = false;
        halfImage.type = Image.Type.Simple;

        return halfImage;
    }

    // =====================================================
    // MOVIMIENTO DE NOTAS
    // =====================================================

    private void UpdateNotes()
    {
        float markerX = GetMarkerX();

        for (int i = activeNotes.Count - 1; i >= 0; i--)
        {
            RhythmNote note = activeNotes[i];

            if (note == null || note.rectTransform == null)
            {
                activeNotes.RemoveAt(i);
                continue;
            }

            Vector2 position = note.rectTransform.anchoredPosition;

            position.x -= noteSpeed * Time.deltaTime;

            note.rectTransform.anchoredPosition = position;

            if (position.x < markerX - hitWindowPixels)
            {
                ResolveMiss(note);

                if (levelFinished)
                    return;
            }
        }
    }

    private float GetMarkerX()
    {
        if (hitMarker == null)
            return 0f;

        return hitMarker.anchoredPosition.x;
    }

    // =====================================================
    // DETECCIÓN DE TECLAS
    // =====================================================

    private void CheckInputs()
    {
        float markerX = GetMarkerX();

        for (int i = activeNotes.Count - 1; i >= 0; i--)
        {
            RhythmNote note = activeNotes[i];

            if (note == null || note.rectTransform == null)
                continue;

            float distance = Mathf.Abs(
                note.rectTransform.anchoredPosition.x - markerX
            );

            if (distance > hitWindowPixels)
                continue;

            bool firstKeyDown =
                Input.GetKeyDown(note.character.key);

            // ---------------------------------------------
            // POSE NORMAL
            // ---------------------------------------------

            if (note.character2 == null)
            {
                if (firstKeyDown)
                {
                    ResolveHit(note);
                    return;
                }

                continue;
            }

            // ---------------------------------------------
            // POSE COMBINADA
            // ---------------------------------------------

            bool secondKeyDown =
                Input.GetKeyDown(note.character2.key);

            // Ambas teclas en el mismo frame.
            if (firstKeyDown && secondKeyDown)
            {
                ResolveHit(note);
                return;
            }

            // Comprobar si expiró la primera pulsación.
            if (note.pendingCharacter != null &&
                Time.time - note.pendingTime > chordWindow)
            {
                note.pendingCharacter = null;
            }

            // Primera tecla.
            if (note.pendingCharacter == null)
            {
                if (firstKeyDown)
                {
                    note.pendingCharacter = note.character;
                    note.pendingTime = Time.time;
                    return;
                }

                if (secondKeyDown)
                {
                    note.pendingCharacter = note.character2;
                    note.pendingTime = Time.time;
                    return;
                }
            }
            else
            {
                // Esperar la segunda tecla.
                if (note.pendingCharacter == note.character &&
                    secondKeyDown)
                {
                    ResolveHit(note);
                    return;
                }

                if (note.pendingCharacter == note.character2 &&
                    firstKeyDown)
                {
                    ResolveHit(note);
                    return;
                }
            }
        }
    }

    // =====================================================
    // ACIERTO
    // =====================================================

    private void ResolveHit(RhythmNote note)
    {
        if (note == null || !activeNotes.Contains(note))
            return;

        // Puntaje según el tipo de pose.
        if (note.character2 != null)
            score += pointsPerCombinedHit;
        else
            score += pointsPerHit;

        combo++;

        activeNotes.Remove(note);

        if (note.image != null)
            Destroy(note.image.gameObject);

        reactionCharacter = note.character;
        reactionCharacter2 = note.character2;

        successReaction = true;
        isBlinking = false;

        reactionTimer = successDisplayTime;

        // Primer personaje.
        if (reactionCharacter != null &&
            reactionCharacter.sprite != null)
        {
            reactionCharacter.sprite.enabled = true;
            reactionCharacter.sprite.color =
                reactionCharacter.noteColor;
        }

        // Segundo personaje, si es una pose combinada.
        if (reactionCharacter2 != null &&
            reactionCharacter2.sprite != null)
        {
            reactionCharacter2.sprite.enabled = true;
            reactionCharacter2.sprite.color =
                reactionCharacter2.noteColor;
        }

        // Cristy toma el color normal o la mezcla de ambos.
        if (cristySprite != null)
        {
            cristySprite.enabled = true;

            if (reactionCharacter2 != null)
            {
                cristySprite.color = Color.Lerp(
                    reactionCharacter.noteColor,
                    reactionCharacter2.noteColor,
                    0.5f
                );
            }
            else
            {
                cristySprite.color =
                    reactionCharacter.noteColor;
            }
        }

        UpdateUI();
    }

    // =====================================================
    // ERROR
    // =====================================================

    private void ResolveMiss(RhythmNote note)
    {
        if (note == null || !activeNotes.Contains(note))
            return;

        activeNotes.Remove(note);

        if (note.image != null)
            Destroy(note.image.gameObject);

        lives--;

        combo = 0;

        reactionCharacter = note.character;
        reactionCharacter2 = note.character2;

        successReaction = false;
        isBlinking = true;

        blinkVisible = true;
        currentBlinkCount = 0;

        blinkTimer = 0f;

        // Primer personaje.
        if (reactionCharacter != null &&
            reactionCharacter.sprite != null)
        {
            reactionCharacter.sprite.enabled = true;
            reactionCharacter.sprite.color = missColor;
        }

        // Segundo personaje, si corresponde.
        if (reactionCharacter2 != null &&
            reactionCharacter2.sprite != null)
        {
            reactionCharacter2.sprite.enabled = true;
            reactionCharacter2.sprite.color = missColor;
        }

        if (cristySprite != null)
        {
            cristySprite.enabled = true;
            cristySprite.color = missColor;
        }

        UpdateUI();

        if (lives <= 0)
        {
            LoseGame();
        }
    }

    // =====================================================
    // ACTUALIZAR REACCIONES
    // =====================================================

    private void UpdateReaction()
    {
        if (successReaction)
        {
            reactionTimer -= Time.deltaTime;

            if (reactionTimer <= 0f)
            {
                successReaction = false;
                RestoreCharacterColors();
            }

            return;
        }

        if (!isBlinking)
            return;

        blinkTimer += Time.deltaTime;

        if (blinkTimer >= blinkInterval)
        {
            blinkTimer = 0f;

            blinkVisible = !blinkVisible;

            Color blinkColor =
                blinkVisible ? missColor : Color.white;

            if (reactionCharacter != null &&
                reactionCharacter.sprite != null)
            {
                reactionCharacter.sprite.enabled = true;
                reactionCharacter.sprite.color = blinkColor;
            }

            if (reactionCharacter2 != null &&
                reactionCharacter2.sprite != null)
            {
                reactionCharacter2.sprite.enabled = true;
                reactionCharacter2.sprite.color = blinkColor;
            }

            if (cristySprite != null)
            {
                cristySprite.enabled = true;
                cristySprite.color = blinkColor;
            }

            if (!blinkVisible)
            {
                currentBlinkCount++;

                if (currentBlinkCount >= blinkCount)
                {
                    isBlinking = false;
                    RestoreCharacterColors();
                }
            }
        }
    }

    // =====================================================
    // RESTAURAR COLORES
    // =====================================================

    private void RestoreCharacterColors()
    {
        if (characters != null)
        {
            foreach (RhythmCharacter character in characters)
            {
                if (character != null && character.sprite != null)
                {
                    character.sprite.enabled = true;
                    character.sprite.color = Color.white;
                }
            }
        }

        if (cristySprite != null)
        {
            cristySprite.enabled = true;
            cristySprite.color = Color.white;
        }
    }

    // =====================================================
    // PROGRESO DEL NIVEL
    // =====================================================

    private void UpdateLevelProgress()
    {
        if (levelDuration <= 0f)
            return;

        float progress = Mathf.Clamp01(elapsedTime / levelDuration);

        if (progressBar != null)
            progressBar.value = progress;

        UpdateUI();
    }

    // =====================================================
    // CONTADOR VISUAL DE VIDAS
    // =====================================================

    private void InitializeLivesUI()
    {
        // Si no se asignó el array manualmente, tomar los Image
        // que estén dentro de LivesContainer, respetando el orden de la jerarquía.
        if ((lifeIcons == null || lifeIcons.Length == 0) &&
            livesContainer != null)
        {
            lifeIcons = livesContainer.GetComponentsInChildren<Image>(true);
        }

        if (lifeIcons == null || lifeIcons.Length == 0)
        {
            Debug.LogWarning(
                "No se encontraron los cristales del contador de vidas. " +
                "Asigná los Life1-Live5 en Life Icons o colocá sus Image dentro de LivesContainer."
            );
            return;
        }

        if (activeLifeSprite == null || inactiveLifeSprite == null)
        {
            Debug.LogWarning(
                "Faltan asignar los sprites de cristal encendido y apagado."
            );
        }

        UpdateLivesDisplay();
    }

    private void UpdateLivesDisplay()
    {
        if (lifeIcons == null)
            return;

        for (int i = 0; i < lifeIcons.Length; i++)
        {
            Image lifeIcon = lifeIcons[i];

            if (lifeIcon == null)
                continue;

            // Ocultar iconos que excedan la cantidad máxima de vidas.
            bool isWithinMaxLives = i < maxLives;
            lifeIcon.gameObject.SetActive(isWithinMaxLives);

            if (!isWithinMaxLives)
                continue;

            if (activeLifeSprite != null && inactiveLifeSprite != null)
            {
                lifeIcon.sprite = (i < lives)
                    ? activeLifeSprite
                    : inactiveLifeSprite;
            }

            lifeIcon.preserveAspect = true;
            lifeIcon.raycastTarget = false;
        }

        if (maxLives > lifeIcons.Length)
        {
            Debug.LogWarning(
                "La cantidad máxima de vidas (" + maxLives +
                ") supera la cantidad de cristales asignados (" +
                lifeIcons.Length + ")."
            );
        }
    }

    // =====================================================
    // ACTUALIZAR INTERFAZ
    // =====================================================

    private void UpdateUI()
    {
        if (scoreText != null)
            scoreText.text = "Puntaje: " + score.ToString();

        UpdateLivesDisplay();

        if (comboText != null)
            comboText.text = "Combo: x" + combo.ToString();

        if (progressBar != null && levelDuration > 0f)
        {
            progressBar.value =
                Mathf.Clamp01(elapsedTime / levelDuration);
        }
    }

    // =====================================================
    // VICTORIA Y DERROTA
    // =====================================================

    private void WinGame()
    {
        EndGame(true);
    }

    private void LoseGame()
    {
        EndGame(false);
    }

    private void EndGame(bool victory)
    {
        if (levelFinished)
            return;

        levelFinished = true;
        gameStarted = false;

        ClearNotes();

        isBlinking = false;
        successReaction = false;

        RestoreCharacterColors();
        UpdateUI();

        if (screenController != null)
        {
            screenController.ShowResult(victory, score);
        }
        else
        {
            Debug.LogWarning(
                "GameScreenController no está asignado en RhythmLaneController."
            );
        }
    }

    // =====================================================
    // LIMPIAR NOTAS
    // =====================================================

    private void ClearNotes()
    {
        foreach (RhythmNote note in activeNotes)
        {
            if (note != null && note.image != null)
                Destroy(note.image.gameObject);
        }

        activeNotes.Clear();
        pendingSequence.Clear();
    }
}
