using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>A character who only exists for the story and stays in one place.</summary>
    public sealed class StoryCharacter : MonoBehaviour, IInteractable
    {
        [SerializeField] string displayName;
        [SerializeField] StoryDirector story;

        public string Prompt => Words.Say($"Hablar con {displayName}");

        public void Configure(string characterName, StoryDirector director)
        {
            displayName = characterName;
            story = director;
        }

        public bool CanInteract(Interactor interactor) => true;

        public void Interact(Interactor interactor)
        {
            var talk = new SimpleDialogue(displayName, interactor.Input, () => transform.position + Vector3.up * 1.75f);
            story.TalkToCollector(talk);
            GetComponent<CharacterAnimator>().Wave();
            interactor.Input.OpenModal(talk);
        }

        public void Leave() => gameObject.SetActive(false);
    }
}
