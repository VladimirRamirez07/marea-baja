using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Writes what people say in the street over their heads, if the player is close enough to hear it.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SpeechView : MonoBehaviour
    {
        const float HearDistance = 11f;
        const float ClearDistance = 7f;
        const float HeadHeight = 2.12f;

        sealed class Bubble
        {
            public Label Text;
            public float EndsAt;
        }

        [SerializeField] PlayerInputReader input;
        [SerializeField] Camera view;

        readonly Dictionary<CharacterAnimator, Bubble> bubbles = new Dictionary<CharacterAnimator, Bubble>();
        VisualElement layer;

        void OnEnable()
        {
            layer = GetComponent<UIDocument>().rootVisualElement.Q("speech");
            CharacterAnimator.Said += Write;
        }

        void OnDisable() => CharacterAnimator.Said -= Write;

        void Write(CharacterAnimator speaker, string line)
        {
            if (!bubbles.TryGetValue(speaker, out var bubble))
            {
                bubble = new Bubble { Text = new Label { pickingMode = PickingMode.Ignore } };
                bubble.Text.AddToClassList("speech");
                layer.Add(bubble.Text);
                bubbles.Add(speaker, bubble);
            }
            bubble.Text.text = line;
            bubble.EndsAt = Time.time + CharacterAnimator.SecondsFor(line) + 0.4f;
        }

        void LateUpdate()
        {
            layer.EnableInClassList("hidden", input.Modal is IDialogue);
            foreach (var speaker in bubbles.Keys.ToArray())
            {
                var bubble = bubbles[speaker];
                if (speaker == null || Time.time >= bubble.EndsAt)
                {
                    bubble.Text.RemoveFromHierarchy();
                    bubbles.Remove(speaker);
                    continue;
                }
                var head = speaker.transform.position + Vector3.up * HeadHeight;
                var toHead = head - view.transform.position;
                float distance = toHead.magnitude;
                bool visible = distance < HearDistance && Vector3.Dot(toHead, view.transform.forward) > 0.3f && speaker.Body.gameObject.activeInHierarchy;
                bubble.Text.style.opacity = visible ? Mathf.InverseLerp(HearDistance, ClearDistance, distance) : 0f;
                if (!visible) continue;
                var place = RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, head, view);
                bubble.Text.style.left = place.x;
                bubble.Text.style.top = place.y;
            }
        }
    }
}
