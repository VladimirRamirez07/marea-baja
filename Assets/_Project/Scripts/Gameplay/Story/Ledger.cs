using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>One of the gang's account books. Only there during its part of the story.</summary>
    public sealed class Ledger : MonoBehaviour, IInteractable
    {
        [SerializeField] StoryDirector story;
        [SerializeField] GameObject visual;

        Collider trigger;

        public string Prompt => Words.Of("Tomar el cuaderno");

        public void Configure(StoryDirector director, GameObject book)
        {
            story = director;
            visual = book;
        }

        void Awake() => trigger = GetComponent<Collider>();

        void Update()
        {
            bool present = story.Stage == StoryStage.Ledgers;
            if (visual.activeSelf != present) visual.SetActive(present);
            trigger.enabled = present;
        }

        public bool CanInteract(Interactor interactor) => story.Stage == StoryStage.Ledgers;

        public void Interact(Interactor interactor)
        {
            story.RegisterLedger();
            Destroy(gameObject);
        }
    }
}
