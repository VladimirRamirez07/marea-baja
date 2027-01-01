using System.Linq;
using MareaBaja.Core;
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

        [MenuItem("Marea Baja/Prueba: herramientas y semillas")]
        static void GiveGarden()
        {
            var player = Object.FindAnyObjectByType<Interactor>();
            var room = Object.FindObjectsByType<Property>(FindObjectsSortMode.None).Single(place => place.PlaceName == "Cuarto de cultivo");
            room.GiveTo(player);
            player.Enterprise.Open(Unlock.Garden | Unlock.Bruma | Unlock.Espuma | Unlock.Brasa | Unlock.Globo);
            var chest = Object.FindObjectsByType<StorageBox>(FindObjectsSortMode.None).Single(box => room.Inside.Contains(box.transform.position + Vector3.up * 0.3f));
            foreach (var offer in Object.FindObjectsByType<Shop>(FindObjectsSortMode.None).Single(shop => shop.Keeper == "Vilma").Offers) chest.Contents.Add(offer.item, offer.item.Kind == ItemKind.Seed ? 6 : offer.item.MaxStack);
            foreach (var line in player.Enterprise.Products.Skip(4)) player.Inventory.Give(line.packed, 3);
            player.Messages.Post("Prueba: todo para sembrar está en el baúl del cuarto de cultivo");
        }

        [MenuItem("Marea Baja/Prueba: adelantar 5 horas")]
        static void SkipHours() => Object.FindAnyObjectByType<TownDirectory>().SkipTime(300d);

        [MenuItem("Marea Baja/Prueba: dinero y llaves de Ladrillal", true)]
        [MenuItem("Marea Baja/Prueba: herramientas y semillas", true)]
        [MenuItem("Marea Baja/Prueba: adelantar 5 horas", true)]
        static bool IsPlaying() => Application.isPlaying;
    }
}
