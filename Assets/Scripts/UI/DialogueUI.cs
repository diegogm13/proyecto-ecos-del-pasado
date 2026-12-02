using System;
using System.Collections;
using System.Collections.Generic;
using Ecos.Core;
using Ecos.Data;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ecos.UI
{
    /// <summary>
    /// Sistema de diálogo (Guion técnico): caja con retrato, nombre y texto que se escribe letra por letra.
    /// Bloquea el movimiento mientras dura y, al terminar, aplica los efectos del DialogueData
    /// (identificar en el Códice, entregar objetos, objetivos).
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [Serializable]
        public struct Portrait
        {
            public string speaker;
            public Sprite sprite;
            public float voicePitch;   // tono de su "voz" al hablar (1 = normal)
        }

        [SerializeField] private GameChannels channels;
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Image portraitImage;
        [SerializeField] private GameObject continueHint;
        [SerializeField] private Portrait[] portraits;
        [SerializeField] private float charactersPerSecond = 45f;

        [Header("Voces (una sílaba cada dos letras mientras aparece el texto)")]
        [SerializeField] private AudioSource voiceSource;
        [SerializeField] private AudioClip[] voiceClips;

        private readonly Queue<DialogueData> pending = new();
        private InputAction submit;
        private DialogueData current;
        private int lineIndex;
        private bool typing;
        private float openedAt;
        private Coroutine typeRoutine;

        public bool IsOpen => current != null;

        private void Awake()
        {
            submit = actions.FindAction("UI/Submit", true);
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }

        private void OnEnable()
        {
            submit.Enable();
            submit.performed += OnSubmit;
            channels.dialogueRequested.Register(Enqueue);
        }

        private void OnDisable()
        {
            submit.performed -= OnSubmit;
            channels.dialogueRequested.Unregister(Enqueue);
            if (current != null) GameplayLock.Pop();
            current = null;
        }

        private void Enqueue(DialogueData data)
        {
            if (data == null || data.lines == null || data.lines.Length == 0) return;
            if (current != null) { pending.Enqueue(data); return; }
            Open(data);
        }

        private void Open(DialogueData data)
        {
            current = data;
            lineIndex = 0;
            openedAt = Time.unscaledTime;
            GameplayLock.Push();
            group.alpha = 1f;
            group.blocksRaycasts = true;
            ShowLine();
        }

        private void ShowLine()
        {
            DialogueLine line = current.lines[lineIndex];
            bool narrator = string.IsNullOrEmpty(line.speaker);
            speakerText.text = narrator ? string.Empty : line.thought ? $"{line.speaker} <size=70%>(pensando)</size>" : line.speaker;
            bodyText.fontStyle = line.thought || narrator ? FontStyles.Italic : FontStyles.Normal;

            Sprite face = null;
            voicePitch = 1f;
            foreach (Portrait p in portraits)
                if (p.speaker == line.speaker) { face = p.sprite; if (p.voicePitch > 0f) voicePitch = p.voicePitch; }
            voiced = !narrator;                       // las placas y glifos no tienen voz
            voiceVolume = line.thought ? 0.45f : 1f;  // los pensamientos suenan más bajo

            // Sin retrato (glifos, placas): se muestra el objeto del que se habla, si lo hay.
            if (face == null && current.givesItem != null) face = current.givesItem.icon;
            if (face == null && current.identifies != null) face = current.identifies.illustration;

            portraitImage.enabled = face != null;
            portraitImage.sprite = face;
            if (portraitImage.transform.parent != null)
                portraitImage.transform.parent.gameObject.SetActive(face != null);   // sin imagen no queda un cuadro vacío

            if (typeRoutine != null) StopCoroutine(typeRoutine);
            typeRoutine = StartCoroutine(TypeText(line.text));
        }

        private IEnumerator TypeText(string text)
        {
            typing = true;
            continueHint.SetActive(false);
            bodyText.text = text;
            bodyText.maxVisibleCharacters = 0;
            bodyText.ForceMeshUpdate();
            int total = bodyText.textInfo.characterCount;
            float shown = 0f;
            int lastVoiced = -2;
            while (shown < total)
            {
                shown += Time.unscaledDeltaTime * charactersPerSecond;
                int visible = Mathf.Min(total, (int)shown);
                bodyText.maxVisibleCharacters = visible;
                if (voiced && visible > 0 && visible - lastVoiced >= 3)
                {
                    lastVoiced = visible;
                    if (!char.IsWhiteSpace(bodyText.textInfo.characterInfo[visible - 1].character)) PlayVoice();
                }
                yield return null;
            }
            FinishTyping();
        }

        private float voicePitch = 1f;
        private float voiceVolume = 1f;
        private bool voiced;

        // Voz humana: sílabas cortas tomadas al azar de las grabaciones, solo de tramos con voz (no silencios).
        private const float SyllableLength = 0.14f;
        private const float SyllableFade = 0.03f;
        private readonly List<(AudioClip clip, List<float> starts)> voiceBank = new();
        private float voiceStopAt;
        private float voiceBaseVolume;

        private void BuildVoiceBank()
        {
            voiceBank.Clear();
            if (voiceClips == null) return;
            foreach (AudioClip clip in voiceClips)
            {
                if (clip == null) continue;
                var starts = new List<float>();
                if (clip.LoadAudioData() && clip.loadType == AudioClipLoadType.DecompressOnLoad)
                {
                    int ch = clip.channels, freq = clip.frequency;
                    var data = new float[clip.samples * ch];
                    clip.GetData(data, 0);
                    float peak = 0f;
                    foreach (float v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
                    int window = Mathf.Max(1, (int)(SyllableLength * freq)) * ch;
                    for (int i = 0; i + window < data.Length; i += window / 2)
                    {
                        float sum = 0f;
                        for (int j = i; j < i + window; j += ch) sum += data[j] * data[j];
                        if (Mathf.Sqrt(sum / (window / ch)) > peak * 0.15f) starts.Add((float)(i / ch) / freq);
                    }
                }
                if (starts.Count == 0)
                    for (float t = 0f; t + SyllableLength < clip.length; t += SyllableLength) starts.Add(t);
                voiceBank.Add((clip, starts));
            }
        }

        private void PlayVoice()
        {
            if (voiceSource == null) return;
            if (voiceBank.Count == 0) BuildVoiceBank();
            if (voiceBank.Count == 0) return;

            var (clip, starts) = voiceBank[UnityEngine.Random.Range(0, voiceBank.Count)];
            float pitch = voicePitch * UnityEngine.Random.Range(0.95f, 1.05f);
            voiceBaseVolume = 0.7f * voiceVolume;
            voiceSource.Stop();
            voiceSource.clip = clip;
            voiceSource.pitch = pitch;
            voiceSource.volume = voiceBaseVolume;
            voiceSource.Play();
            voiceSource.time = starts[UnityEngine.Random.Range(0, starts.Count)];
            voiceStopAt = Time.unscaledTime + SyllableLength / pitch;
        }

        // Corta la sílaba a tiempo con un desvanecido corto para que no haga clic.
        private void LateUpdate()
        {
            if (voiceSource == null || !voiceSource.isPlaying) return;
            float remaining = voiceStopAt - Time.unscaledTime;
            if (remaining <= 0f) voiceSource.Stop();
            else if (remaining < SyllableFade) voiceSource.volume = voiceBaseVolume * remaining / SyllableFade;
        }

        private void FinishTyping()
        {
            typing = false;
            bodyText.maxVisibleCharacters = int.MaxValue;
            continueHint.SetActive(true);
        }

        private void OnSubmit(InputAction.CallbackContext _)
        {
            // La misma tecla E que abrió el diálogo no debe saltar la primera línea.
            if (current == null || Time.unscaledTime - openedAt < 0.2f) return;

            if (typing)
            {
                if (typeRoutine != null) StopCoroutine(typeRoutine);
                FinishTyping();
                return;
            }

            lineIndex++;
            if (lineIndex < current.lines.Length) ShowLine();
            else Close();
        }

        private void Close()
        {
            DialogueData finished = current;
            current = null;
            group.alpha = 0f;
            group.blocksRaycasts = false;
            GameplayLock.Pop();

            ApplyEffects(finished);
            channels.dialogueFinished?.Raise(finished);

            if (pending.Count > 0) Open(pending.Dequeue());
        }

        private void ApplyEffects(DialogueData d)
        {
            if (d.givesItem != null)
            {
                channels.inventory.Add(d.givesItem, Mathf.Max(1, d.givesAmount));
                channels.Toast($"Recibiste: {d.givesItem.displayName}");
            }
            if (d.completesQuest != null) channels.quests.Complete(d.completesQuest);
            if (d.startsQuest != null) channels.quests.Begin(d.startsQuest);
            if (d.identifies != null) channels.codex.Identify(d.identifies);
        }
    }
}
