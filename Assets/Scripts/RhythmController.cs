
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

    public enum HandPose
    {
        None = -1,
        BothDown = 0,
        BothUp = 1,
        RightUp = 2,
        LeftUp = 3
    }

    private class RhythmNote
    {
        public RectTransform rectTransform;
        public DiamondNoteGraphic graphic;

        public Image handPoseIcon;
        public HandPose handPose = HandPose.None;

        public RhythmCharacter character;
        public RhythmCharacter character2;

        public RhythmCharacter pendingCharacter;
        public float pendingTime;
    }

    private List<RhythmCharacter> pendingSequence =
        new List<RhythmCharacter>();

    [Header("Personajes")]
    public RhythmCharacter aura;
    public RhythmCharacter nyx;
    public RhythmCharacter pulse;
    public RhythmCharacter ray;

    [Header("Cristy original")]
    public SpriteRenderer cristySprite;
    public Animator cristyAnimator;

    private RhythmCharacter[] characters;

    // =====================================================
    // ILUMINACIÓN DE LA PLATAFORMA
    // =====================================================

    [System.Serializable]
    public class PlatformZoneVisual
    {
        [Tooltip("SpriteRenderer del triángulo de la plataforma.")]
        public SpriteRenderer sprite;

        [Range(0f, 1f)]
        [Tooltip("Opacidad del triángulo cuando está en reposo.")]
        public float standbyAlpha = 0.20f;

        [Range(0f, 1f)]
        [Tooltip("Opacidad máxima cuando se ilumina.")]
        public float successAlpha = 1f;

        [Min(0.05f)]
        [Tooltip("Duración del destello de acierto.")]
        public float successDuration = 0.45f;

        [Tooltip("Color del destello cuando se produce un error.")]
        public Color missColor = Color.white;

        [Range(0f, 1f)]
        [Tooltip("Opacidad durante el parpadeo de error.")]
        public float missAlpha = 0.9f;

        // NUEVO: guarda el color original configurado en Inspector.
        [System.NonSerialized]
        private Color originalColor;

        [System.NonSerialized]
        private float timer;

        [System.NonSerialized]
        private bool successActive;

        [System.NonSerialized]
        private bool missActive;

        [System.NonSerialized]
        private float missDuration;

        public void Initialize()
        {
            timer = 0f;
            successActive = false;
            missActive = false;

            // NUEVO: conservar el color RGB del SpriteRenderer.
            if (sprite != null)
            {
                originalColor = sprite.color;
            }

            ApplyStandby();
        }

        public void TriggerSuccess()
        {
            if (sprite == null)
                return;

            successActive = true;
            missActive = false;

            timer = successDuration;
        }

        public void TriggerMiss(float duration)
        {
            if (sprite == null)
                return;

            successActive = false;
            missActive = true;

            timer = duration;
            missDuration = duration;
        }

        public void UpdateVisual(float deltaTime, float blinkInterval)
        {
            if (sprite == null)
                return;

            if (successActive)
            {
                timer -= deltaTime;

                float progress = 1f -
                    Mathf.Clamp01(timer / Mathf.Max(0.05f, successDuration));

                float alpha = Mathf.Lerp(
                    successAlpha,
                    standbyAlpha,
                    progress
                );

                // NUEVO: mantener el color original durante el acierto.
                Color color = originalColor;
                color.a = alpha;
                sprite.color = color;

                if (timer <= 0f)
                {
                    successActive = false;
                    ApplyStandby();
                }

                return;
            }

            if (missActive)
            {
                timer -= deltaTime;

                float elapsed = missDuration - timer;

                bool visible =
                    Mathf.FloorToInt(elapsed / Mathf.Max(0.01f, blinkInterval)) % 2 == 0;

                if (visible)
                {
                    Color color = missColor;
                    color.a = missAlpha;
                    sprite.color = color;
                }
                else
                {
                    ApplyStandby();
                }

                if (timer <= 0f)
                {
                    missActive = false;
                    ApplyStandby();
                }
            }
        }

        public void ApplyStandby()
        {
            if (sprite == null)
                return;

            // NUEVO: conservar RGB y modificar solamente la transparencia.
            Color color = originalColor;
            color.a = standbyAlpha;

            sprite.color = color;
        }
    }

    [Header("Iluminación de los sectores de la plataforma")]

    public PlatformZoneVisual auraPlatformZone;
    public PlatformZoneVisual nyxPlatformZone;
    public PlatformZoneVisual pulsePlatformZone;
    public PlatformZoneVisual rayPlatformZone;

    private PlatformZoneVisual[] platformZones;

    // =====================================================
    // POSES DE BRAZOS
    // =====================================================

    [Header("Sistema de poses de brazos")]

    public bool useHandPoses = true;

    [Range(0f, 1f)]
    [Tooltip("Probabilidad de pose de brazos en notas simples normales.")]
    public float handPoseChance = 0.45f;

    [Header("Iconos de poses para las notas")]
    public Sprite iconBothDown;
    public Sprite iconBothUp;
    public Sprite iconRightUp;
    public Sprite iconLeftUp;

    [Header("Sprites completos de Cristy para las poses")]
    public Sprite cristyBothDown;
    public Sprite cristyBothUp;
    public Sprite cristyRightUp;
    public Sprite cristyLeftUp;

    [Header("Visual independiente de poses de Cristy")]

    public SpriteRenderer cristyPoseSpriteRenderer;

    public Vector3 poseSpriteScale = new Vector3(0.7f, 0.7f, 1f);

    public Vector3 poseSpritePosition = Vector3.zero;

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
    public Text livesText;
    public GameObject livesBackground;
    

    [Header("Contador visual de vidas")]
    public RectTransform livesContainer;

    public Image[] lifeIcons;

    public Sprite activeLifeSprite;
    public Sprite inactiveLifeSprite;

    // =====================================================
    // CONFIGURACIÓN DE NOTAS
    // =====================================================

    [Header("Configuración de notas")]
    public RectTransform hitMarker;
    public DiamondNoteGraphic notePrefab;

    public float noteSpeed = 350f;

    [FormerlySerializedAs("spawnInterval")]
    [Min(0.1f)]
    public float stage1SpawnInterval = 2f;

    [Min(0.1f)]
    public float stage2SpawnInterval = 1.5f;

    [Min(0.1f)]
    public float stage3SpawnInterval = 1.25f;

    public float noteSize = 40f;
    public float hitWindowPixels = 80f;

    private float currentSpawnInterval = 1.3f;

    [Header("Poses combinadas (dos colores simultáneos)")]

    [Range(0f, 1f)]
    public float combinedNoteChance = 0.08f;

    public int pointsPerCombinedHit = 100;
    public float chordWindow = 0.15f;

    [Header("Seguidillas rápidas (notas individuales consecutivas)")]

    [Range(0f, 1f)]
    public float stage1SequenceChance = 0.02f;

    [Range(0f, 1f)]
    public float stage2SequenceChance = 0.10f;

    [Range(0f, 1f)]
    public float stage3SequenceChance = 0.18f;

    [Range(0f, 1f)]
    public float tripleSequenceChance = 0.35f;

    [Min(0.1f)]
    public float rapidSequenceSpawnInterval = 0.45f;

    private List<RhythmNote> activeNotes =
        new List<RhythmNote>();

    private float spawnTimer = 0f;

    // =====================================================
    // CONFIGURACIÓN DEL NIVEL
    // =====================================================

    [Header("Configuración del nivel")]
    public float levelDuration = 90f;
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

        platformZones = new PlatformZoneVisual[]
        {
            auraPlatformZone,
            nyxPlatformZone,
            pulsePlatformZone,
            rayPlatformZone
        };

        foreach (PlatformZoneVisual zone in platformZones)
        {
            if (zone != null)
                zone.Initialize();
        }

        if (cristySprite != null && cristyAnimator == null)
        {
            cristyAnimator = cristySprite.GetComponent<Animator>();
        }

        if (cristyPoseSpriteRenderer != null)
        {
            cristyPoseSpriteRenderer.enabled = false;
            cristyPoseSpriteRenderer.sprite = null;
            ApplyPoseSpriteTransform();
        }

        InitializeLivesUI();

        if (livesText != null)
            livesText.gameObject.SetActive(false);

        RestoreCharacterColors();

        UpdateUI();
    }

    private void Update()
    {
        UpdatePlatformZones();

        if (!gameStarted || levelFinished)
            return;

        elapsedTime += Time.deltaTime;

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
    // ILUMINACIÓN DE LA PLATAFORMA
    // =====================================================

    private void UpdatePlatformZones()
    {
        if (platformZones == null)
            return;

        foreach (PlatformZoneVisual zone in platformZones)
        {
            if (zone != null)
            {
                zone.UpdateVisual(Time.deltaTime, blinkInterval);
            }
        }
    }

    private PlatformZoneVisual GetPlatformZone(
        RhythmCharacter character)
    {
        if (character == null)
            return null;

        if (character == aura)
            return auraPlatformZone;

        if (character == nyx)
            return nyxPlatformZone;

        if (character == pulse)
            return pulsePlatformZone;

        if (character == ray)
            return rayPlatformZone;

        return null;
    }

    private void TriggerPlatformSuccess(RhythmCharacter character)
    {
        PlatformZoneVisual zone = GetPlatformZone(character);

        if (zone != null)
            zone.TriggerSuccess();
    }

    private void TriggerPlatformMiss(RhythmCharacter character)
    {
        PlatformZoneVisual zone = GetPlatformZone(character);

        if (zone == null)
            return;

        float totalBlinkDuration =
            blinkInterval * Mathf.Max(1, blinkCount) * 2f;

        zone.TriggerMiss(totalBlinkDuration);
    }

    private void RestorePlatformZones()
    {
        if (platformZones == null)
            return;

        foreach (PlatformZoneVisual zone in platformZones)
        {
            if (zone != null)
                zone.Initialize();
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

        UpdateDifficulty();

        RestoreCharacterColors();
        RestorePlatformZones();

        if (progressBar != null)
            progressBar.value = 0f;

        if (livesBackground != null)
            livesBackground.SetActive(true);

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

        if (pendingSequence.Count > 0)
        {
            RhythmCharacter nextCharacter = pendingSequence[0];
            pendingSequence.RemoveAt(0);

            CreateSingleNote(nextCharacter, false);
            return;
        }

        if (Random.value < GetCurrentSequenceChance())
        {
            PrepareSequence();
            return;
        }

        if (Random.value < combinedNoteChance)
        {
            CreateCombinedNote();
            return;
        }

        RhythmCharacter character =
            characters[Random.Range(0, characters.Length)];

        CreateSingleNote(character, true);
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

        RhythmCharacter firstCharacter = pendingSequence[0];
        pendingSequence.RemoveAt(0);

        CreateSingleNote(firstCharacter, false);
    }

    // =====================================================
    // CREAR NOTAS VISUALES
    // =====================================================

    private RhythmNote CreateNote(
        RhythmCharacter firstCharacter,
        RhythmCharacter secondCharacter = null,
        bool allowHandPose = true)
    {
        if (notePrefab == null || laneArea == null)
            return null;

        DiamondNoteGraphic newGraphic =
            Instantiate(notePrefab, laneArea);

        RectTransform noteRect = newGraphic.rectTransform;
        noteRect.sizeDelta = new Vector2(noteSize, noteSize);

        float spawnX = laneArea.rect.width / 2f + noteSize;
        noteRect.anchoredPosition = new Vector2(spawnX, 0f);

        newGraphic.raycastTarget = false;

        ConfigureNoteGraphic(
            newGraphic,
            firstCharacter,
            secondCharacter
        );

        RhythmNote rhythmNote = new RhythmNote();

        rhythmNote.rectTransform = noteRect;
        rhythmNote.graphic = newGraphic;
        rhythmNote.character = firstCharacter;
        rhythmNote.character2 = secondCharacter;

        rhythmNote.handPoseIcon =
            newGraphic.GetComponentInChildren<Image>(true);

        ConfigureHandPose(rhythmNote, allowHandPose);

        activeNotes.Add(rhythmNote);

        return rhythmNote;
    }

    // =====================================================
    // CONFIGURAR POSE DE BRAZOS DE LA NOTA
    // =====================================================

    private void ConfigureHandPose(
        RhythmNote note,
        bool allowHandPose)
    {
        if (note == null)
            return;

        note.handPose = HandPose.None;

        if (note.handPoseIcon != null)
        {
            note.handPoseIcon.gameObject.SetActive(false);
        }

        if (!useHandPoses || !allowHandPose || note.character2 != null)
            return;

        if (Random.value >= handPoseChance)
            return;

        note.handPose = (HandPose)Random.Range(0, 4);

        Sprite selectedIcon = GetHandPoseIcon(note.handPose);

        if (selectedIcon == null)
        {
            Debug.LogWarning(
                "Falta asignar el icono correspondiente a la pose: " +
                note.handPose
            );

            note.handPose = HandPose.None;
            return;
        }

        if (note.handPoseIcon == null)
        {
            Debug.LogWarning(
                "No se encontró un componente Image hijo en el prefab Note."
            );

            note.handPose = HandPose.None;
            return;
        }

        note.handPoseIcon.sprite = selectedIcon;
        note.handPoseIcon.preserveAspect = true;
        note.handPoseIcon.raycastTarget = false;
        note.handPoseIcon.gameObject.SetActive(true);
    }

    private Sprite GetHandPoseIcon(HandPose pose)
    {
        switch (pose)
        {
            case HandPose.BothDown:
                return iconBothDown;

            case HandPose.BothUp:
                return iconBothUp;

            case HandPose.RightUp:
                return iconRightUp;

            case HandPose.LeftUp:
                return iconLeftUp;

            default:
                return null;
        }
    }

    private Sprite GetCristyPoseSprite(HandPose pose)
    {
        switch (pose)
        {
            case HandPose.BothDown:
                return cristyBothDown;

            case HandPose.BothUp:
                return cristyBothUp;

            case HandPose.RightUp:
                return cristyRightUp;

            case HandPose.LeftUp:
                return cristyLeftUp;

            default:
                return null;
        }
    }

    // =====================================================
    // CONFIGURAR VISUAL DE POSE DE CRISTY
    // =====================================================

    private void ApplyPoseSpriteTransform()
    {
        if (cristyPoseSpriteRenderer == null)
            return;

        Transform poseTransform = cristyPoseSpriteRenderer.transform;

        poseTransform.localScale = poseSpriteScale;
        poseTransform.localPosition = poseSpritePosition;
    }

    private void ShowCristyPose(HandPose pose, Color reactionColor)
    {
        Sprite poseSprite = GetCristyPoseSprite(pose);

        if (poseSprite == null)
        {
            Debug.LogWarning(
                "Falta asignar el sprite de Cristy para la pose: " + pose
            );

            RestoreCristyAnimation();
            return;
        }

        if (cristyPoseSpriteRenderer == null)
        {
            Debug.LogWarning(
                "No está asignado Cristy Pose Sprite Renderer."
            );

            RestoreCristyAnimation();
            return;
        }

        ApplyPoseSpriteTransform();

        cristyPoseSpriteRenderer.sprite = poseSprite;
        cristyPoseSpriteRenderer.color = reactionColor;
        cristyPoseSpriteRenderer.enabled = true;

        if (cristySprite != null)
        {
            cristySprite.enabled = false;
        }
    }

    // =====================================================
    // CONFIGURAR ROMBO DE COLORES
    // =====================================================

    private void ConfigureNoteGraphic(
        DiamondNoteGraphic graphic,
        RhythmCharacter firstCharacter,
        RhythmCharacter secondCharacter)
    {
        if (graphic == null)
            return;

        Color pulseColor = pulse != null ? pulse.noteColor : Color.white;
        Color rayColor = ray != null ? ray.noteColor : Color.white;
        Color nyxColor = nyx != null ? nyx.noteColor : Color.white;
        Color auraColor = aura != null ? aura.noteColor : Color.white;

        bool pulseActive =
            firstCharacter == pulse || secondCharacter == pulse;

        bool rayActive =
            firstCharacter == ray || secondCharacter == ray;

        bool nyxActive =
            firstCharacter == nyx || secondCharacter == nyx;

        bool auraActive =
            firstCharacter == aura || secondCharacter == aura;

        graphic.Configure(
            pulseColor,
            rayColor,
            nyxColor,
            auraColor,
            pulseActive,
            rayActive,
            nyxActive,
            auraActive
        );
    }

    private void CreateSingleNote(
        RhythmCharacter character,
        bool allowHandPose = true)
    {
        if (character == null)
            return;

        CreateNote(character, null, allowHandPose);
    }

    private void CreateCombinedNote()
    {
        if (characters == null || characters.Length < 2)
            return;

        int firstIndex = Random.Range(0, characters.Length);
        int secondIndex = Random.Range(0, characters.Length - 1);

        if (secondIndex >= firstIndex)
            secondIndex++;

        RhythmCharacter firstCharacter = characters[firstIndex];
        RhythmCharacter secondCharacter = characters[secondIndex];

        CreateNote(firstCharacter, secondCharacter, false);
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

            if (note.character2 == null)
            {
                if (firstKeyDown)
                {
                    ResolveHit(note);
                    return;
                }

                continue;
            }

            bool secondKeyDown =
                Input.GetKeyDown(note.character2.key);

            if (firstKeyDown && secondKeyDown)
            {
                ResolveHit(note);
                return;
            }

            if (note.pendingCharacter != null &&
                Time.time - note.pendingTime > chordWindow)
            {
                note.pendingCharacter = null;
            }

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

        if (note.character2 != null)
            score += pointsPerCombinedHit;
        else
            score += pointsPerHit;

        combo++;

        activeNotes.Remove(note);

        if (note.graphic != null)
            Destroy(note.graphic.gameObject);

        reactionCharacter = note.character;
        reactionCharacter2 = note.character2;

        successReaction = true;
        isBlinking = false;

        reactionTimer = successDisplayTime;

        if (reactionCharacter != null &&
            reactionCharacter.sprite != null)
        {
            reactionCharacter.sprite.enabled = true;
            reactionCharacter.sprite.color =
                reactionCharacter.noteColor;
        }

        if (reactionCharacter2 != null &&
            reactionCharacter2.sprite != null)
        {
            reactionCharacter2.sprite.enabled = true;
            reactionCharacter2.sprite.color =
                reactionCharacter2.noteColor;
        }

        // Iluminar el sector correspondiente de la plataforma.
        TriggerPlatformSuccess(reactionCharacter);
        TriggerPlatformSuccess(reactionCharacter2);

        if (cristySprite != null)
        {
            Color reactionColor;

            if (reactionCharacter2 != null)
            {
                reactionColor = Color.Lerp(
                    reactionCharacter.noteColor,
                    reactionCharacter2.noteColor,
                    0.5f
                );
            }
            else
            {
                reactionColor = reactionCharacter.noteColor;
            }

            cristySprite.enabled = true;

            if (note.handPose != HandPose.None)
            {
                ShowCristyPose(note.handPose, reactionColor);
            }
            else
            {
                RestoreCristyAnimation();
                cristySprite.color = reactionColor;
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

        if (note.graphic != null)
            Destroy(note.graphic.gameObject);

        lives--;
        combo = 0;

        reactionCharacter = note.character;
        reactionCharacter2 = note.character2;

        successReaction = false;
        isBlinking = true;

        blinkVisible = true;
        currentBlinkCount = 0;
        blinkTimer = 0f;

        if (reactionCharacter != null &&
            reactionCharacter.sprite != null)
        {
            reactionCharacter.sprite.enabled = true;
            reactionCharacter.sprite.color = missColor;
        }

        if (reactionCharacter2 != null &&
            reactionCharacter2.sprite != null)
        {
            reactionCharacter2.sprite.enabled = true;
            reactionCharacter2.sprite.color = missColor;
        }

        // Hacer parpadear los sectores correspondientes.
        TriggerPlatformMiss(reactionCharacter);
        TriggerPlatformMiss(reactionCharacter2);

        if (cristySprite != null)
        {
            RestoreCristyAnimation();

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
    // RESTAURAR ANIMACIÓN DE CRISTY
    // =====================================================

    private void RestoreCristyAnimation()
    {
        if (cristyPoseSpriteRenderer != null)
        {
            cristyPoseSpriteRenderer.enabled = false;
        }

        if (cristySprite != null)
        {
            cristySprite.enabled = true;
        }

        if (cristyAnimator != null)
        {
            cristyAnimator.enabled = true;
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
            RestoreCristyAnimation();
            cristySprite.color = Color.white;
        }
        else if (cristyPoseSpriteRenderer != null)
        {
            cristyPoseSpriteRenderer.enabled = false;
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
        if ((lifeIcons == null || lifeIcons.Length == 0) &&
            livesContainer != null)
        {
            lifeIcons = livesContainer.GetComponentsInChildren<Image>(true);
        }

        if (lifeIcons == null || lifeIcons.Length == 0)
        {
            Debug.LogWarning(
                "No se encontraron los cristales del contador de vidas."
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
        RestorePlatformZones();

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
            if (note != null && note.graphic != null)
                Destroy(note.graphic.gameObject);
        }

        activeNotes.Clear();
        pendingSequence.Clear();
    }
}
