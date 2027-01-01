using MareaBaja.Gameplay;
using UnityEditor;
using UnityEngine;

namespace MareaBaja.EditorTools
{
    /// <summary>Shortcuts to try things in Play mode. They do not exist in the finished game.</summary>
    public static class TestTools
    {
        const int Money = 2000;

        [MenuItem("Marea Baja/Prueba: dinero y llaves de Ladrillal")]
        static void GiveEverything()
        {
            var player = Object.FindAnyObjectByType<Interactor>();
            player.Wallet.Wallet.Earn(Money);
            foreach (var property in Object.FindObjectsByType<Property>(FindObjectsSortMode.None)) property.GiveTo(player);
            player.Messages.Post($"Prueba: +${Money} y todas las llaves");
        }

        [MenuItem("Marea Baja/Prueba: adelantar 5 horas")]
        static void SkipHours() => Object.FindAnyObjectByType<TownDirectory>().SkipTime(300d);

        [MenuItem("Marea Baja/Prueba: dinero y llaves de Ladrillal", true)]
        [MenuItem("Marea Baja/Prueba: adelantar 5 horas", true)]
        static bool IsPlaying() => Application.isPlaying;
    }
}
