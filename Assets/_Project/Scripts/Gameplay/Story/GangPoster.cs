using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    public sealed class GangPoster : MonoBehaviour, IInteractable
    {
        public string Prompt { get; private set; } = string.Empty;

        public bool CanInteract(Interactor interactor)
        {
            bool canTear = interactor.Story.Stage >= StoryStage.Posters;
            Prompt = canTear ? Words.Of("Arrancar cartel de Los Cangrejos") : Words.Of("Cartel de Los Cangrejos");
            return canTear;
        }

        public void Interact(Interactor interactor)
        {
            interactor.Story.RegisterPoster();
            Destroy(gameObject);
        }
    }
}
