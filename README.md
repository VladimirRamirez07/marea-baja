<div align="center">

<img src="docs/media/banner.jpg" alt="Marea Baja in neon letters over the seafront at night" width="100%">

# Marea Baja

**An open-world 3D tycoon and stealth game set in a fictional tropical coast town.**

![Unity](https://img.shields.io/badge/Unity-6000.3%20LTS-000000?style=flat-square&logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-117%20scripts-512BD4?style=flat-square)
![Render pipeline](https://img.shields.io/badge/render-URP%2017-1F7A8C?style=flat-square)
![Tests](https://img.shields.io/badge/automated%20tests-114-2E7D32?style=flat-square)
![Languages](https://img.shields.io/badge/languages-English%20%7C%20Spanish-E07A3F?style=flat-square)
[![License](https://img.shields.io/badge/license-All%20rights%20reserved-B23A48?style=flat-square)](LICENSE)

<img src="docs/media/arrival.gif" alt="Teo arrives in Puerto Calma by bus" width="760">

</div>

Teo Salas steps off the bus with one rented room, a debt and no money. Build an underground business, learn the routines of your neighbors, take the seafront back from Los Cangrejos and stay ahead of the police.

[Trailer](#trailer) | [Gallery](#gallery) | [Features](#features) | [Getting started](#getting-started) | [How to play](#how-to-play) | [Controls](#controls) | [Under the hood](#under-the-hood) | [License](#license)

## Trailer

https://github.com/user-attachments/assets/c6b99376-891b-41d7-bb9f-8182cab95c28

Fifty seconds, with sound, all of it recorded in the game. If the player does not load, [open the file](docs/media/trailer.mp4).

## Gallery

| | |
|:---:|:---:|
| <img src="docs/media/plaza.gif" alt="Walking across the plaza while the pigeons fly away" width="385"><br>The plaza of Puerto Calma | <img src="docs/media/ladrillal.gif" alt="Main street of Ladrillal at dusk" width="385"><br>Ladrillal, the brick town across the bridge |
| <img src="docs/media/mixing.gif" alt="Mixing a product at the pot" width="385"><br>Stop the needle in the light band for a better mix | <img src="docs/media/selling.gif" alt="Selling to Nico at the pier" width="385"><br>Every neighbor has tastes, trust and a routine |
| <img src="docs/media/chase.gif" alt="A police sergeant chases and arrests the player" width="385"><br>Dealing in front of the police has a price | <img src="docs/media/garden.gif" alt="Plants growing under purple lights" width="385"><br>Grow four invented plants |
| <img src="docs/media/phone.gif" alt="Orders, contacts, business and map on the phone" width="385"><br>Orders, contacts, business and map on the phone | <img src="docs/media/day.gif" alt="A full day over the bay, with rain in the afternoon" width="385"><br>Day, night and rain over the bay |

## Features

- **Two connected towns.** Puerto Calma, on the coast, and Ladrillal, in the hills, joined by a bridge and a bus line.
- **A full production loop.** Grow, dry, mix, pack and sell, with quality, additives and upgrades.
- **Neighbors with a life.** Each one has a home, a schedule, favorite products and a level of trust, and introduces you to friends.
- **Police that see and hear.** Suspicion, searches, chases, hiding spots and a curfew. Rain, darkness and crouching help you.
- **A business to run.** Cash and bank, fronts, properties and hired sellers.
- **A story with two endings,** told in five cinematics.
- **Automatic save,** options menu, gamepad support and the whole game in English and Spanish.

## Getting started

1. Install Unity 6000.3.31f1 from Unity Hub.
2. Install [Git LFS](https://git-lfs.com) and clone the repository:

   ```powershell
   git lfs install
   git clone https://github.com/VladimirRamirez07/marea-baja.git
   ```

3. Open the folder from Unity Hub, load `Assets/_Project/Scenes/Sandbox.unity` and press Play.

The language can be changed from the main menu or the options.

## How to play

1. Pick up the algae and bags in your room, or buy them from Doña Mirna across the street.
2. Mix at the pot: stop the needle inside the light band three times. Hold mint or syrup to add it.
3. Bag the result at the press.
4. Talk to the neighbors to sell. Each one prefers a different additive and pays more for it.
5. Win over strangers with a free sample, check orders on the phone and deliver on time to build trust.
6. Watch out for the police: do not deal or show product in front of them, do not run close by, and hide if they chase you.
7. From 21:00 there is a curfew. Neighbors pay 50% more if you knock on their door, but a second street officer patrols.
8. Deposit cash at the machine, buy fronts with bank money and hire people through Chispa.
9. Follow the story: pay the debt, take the seafront back from Los Cangrejos and decide what to do with their books.
10. Explore: the phone has a map, the bus crosses town for $2 and Don Chepe sells cheaper at the plaza market.
11. When it rains, officers see less and neighbors pay 20% more.
12. Keep spare goods and cash in the chest, take only what you need, and sleep from 20:00 to skip the night.
13. Buy the grow room in Ladrillal and visit Vilma at the hardware store: four invented plants, fertilizer, sprinklers, a drying rack and bigger chests.

## Controls

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move / look | WASD / mouse | Left / right stick |
| Sprint | Shift | Left stick press |
| Jump | Space | South button |
| Crouch | Ctrl | East button |
| Interact | E | West button |
| Drop item | G | D-pad down |
| Flashlight | F | D-pad up |
| Phone | Tab | Select |
| Select slot | 1 to 8, mouse wheel | Shoulders |
| Put the item away | Same number again | - |
| Pause | Esc | Start |

## Under the hood

| Folder | Content |
|---|---|
| `Assets/_Project/Scripts/Core` | Rules of the game: clock, prices, trust, growth, law |
| `Assets/_Project/Scripts/Gameplay` | Player, neighbors, police, business, story, cinematics, interface |
| `Assets/_Project/Editor` | The builder that generates both towns from code |
| `Assets/_Project/Tests` | 37 edit mode tests and 77 play mode tests |
| `Tools` | Python scripts that make the sounds, the music and the murals |
| `docs` | [Design document](docs/GDD.md) (in Spanish) and [credits](docs/CREDITS.md) |

- **The town is code.** `Marea Baja > Rebuild Sandbox`, in the Unity menu, generates the whole scene, so manual changes to it are lost.
- **Small details stay cheap.** They are merged by material and area, and hidden at a distance.
- **No text is left behind.** All texts live in `Assets/_Project/Resources/English.txt`, and a test fails if a translation is missing.
- **The story is tested.** Tests play the real scene: they buy, mix, sell, get arrested and walk to every place.

To run the tests, open `Window > General > Test Runner` in Unity.

## Roadmap

- [x] Project setup and design document
- [x] First-person player, interaction and test street
- [x] Core loop: produce, pack, sell, collect
- [x] Customers with routines, tastes and schedules
- [x] Police, suspicion, searches and curfew
- [x] Progression: money, upgrades, properties, employees
- [x] Full neighborhood, day and night cycle, rain
- [x] Final art, audio, cinematics, menus, save system, two languages
- [ ] Release build

## Credits

Designed and developed by [Vladimir Ramirez](https://github.com/VladimirRamirez07). Third-party textures, models and animations are CC0, from ambientCG, Poly Haven and Quaternius. The full list is in [docs/CREDITS.md](docs/CREDITS.md).

## License

Copyright (c) 2027 Axel Vladimir Ramirez. All rights reserved.

This is not an open source project. You may read the code and run the game for personal, non-commercial evaluation. Any other use needs written permission. See [LICENSE](LICENSE).

## Content note

Marea Baja is satirical fiction. Every substance, place, character and brand in it is invented.
