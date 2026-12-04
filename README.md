# Sign Racers

A mobile kart racer where **American Sign Language powers your kart**. Tap a power-up, sign the word to your phone's camera, and a correct sign gives you a boost or an item. A wrong sign costs you speed.

Built in Unity for iPhone, with online multiplayer for up to 4 players.

## Trailer

[![Sign Racers trailer](https://img.youtube.com/vi/9GOazurmeIc/maxresdefault.jpg)](https://www.youtube.com/shorts/9GOazurmeIc)

▶ [Click to watch the trailer on YouTube](https://www.youtube.com/shorts/9GOazurmeIc)

## Demo

[![Sign Racers demo](https://img.youtube.com/vi/lH_RKao0amg/maxresdefault.jpg)](https://www.youtube.com/watch?v=lH_RKao0amg)

▶ [Click to watch the demo on YouTube](https://www.youtube.com/watch?v=lH_RKao0amg)

## Features

- **Three ways to play:**
  - **Sign to Race:** sign the word shown on screen to the camera.
  - **Tap to Race:** watch a video of the sign and tap the matching word.
  - **Hybrid:** each prompt is randomly one or the other.
- **Six power-ups:** Boost, Super Boost, Magnet, Shot Brake, Multi Brakes and Shield (see [Power-ups](#power-ups)).
- **Online multiplayer:** quick play, room codes, or browse public games. Players vote on the 5 signs for each race, then review them before it starts.
- **Learn as you play:** a Dictionary with every sign's reference video, plus camera Practice.
- **Locker:** earn 1 coin per correct sign and spend coins on kart skins.
- **Two tracks**, with ramps, gaps and shortcuts.

## Game loop

![Sign Racers game loop: Solo goes Mode, Track, Signs, Practice, then Race. Multiplayer goes Quick Play, Create Room, Enter Code or Browse, then Lobby, Vote, Review, then Race. Both end in Results.](docs/game-loop.png)

## Power-ups

| | Power-up | What it does |
| :---: | --- | --- |
| <img src="Assets/Art/Icon/car.png" width="48" alt=""> | **Boost** | A quick boost: 1.4x speed for 1.5 s |
| <img src="Assets/Art/Icon/car-battery.png" width="48" alt=""> | **Super Boost** | A bigger boost: 1.8x speed for 2.5 s |
| <img src="Assets/Art/Icon/fire-wheel.png" width="48" alt=""> | **Magnet** | A MEGA boost, but you must sign 3 words correctly: 2.2x speed for 4 s |
| <img src="Assets/Art/Icon/brake.png" width="48" alt=""> | **Shot Brake** | Slows and spins the player in front of you: 0.4x speed for 1.5 s, range 120 m |
| <img src="Assets/Art/Icon/break.png" width="48" alt=""> | **Multi Brakes** | Slows every other player: 0.5x speed for 3 s |
| <img src="Assets/Art/Icon/helmet.png" width="48" alt=""> | **Shield (Helmet)** | Blocks incoming attacks for 8 s |

## Built with

<table>
  <tr><td><b>Engine</b></td><td>Unity 6000.3.25f1 (Unity 6.3 LTS), URP</td></tr>
  <tr><td><b>Multiplayer</b></td><td>Photon Fusion 2, Shared mode</td></tr>
  <tr><td><b>Sign recognition</b></td><td>SLRGTk 0.2.0 (Georgia Tech's sign language recognition toolkit)</td></tr>
  <tr><td><b>Other</b></td><td>Input System, TextMesh Pro, Splines</td></tr>
</table>

## Getting started

1. Install **Unity 6000.3.25f1** through Unity Hub.
2. Clone the repo and open the folder in Unity Hub.
3. **SLRGTk:** the toolkit comes from Georgia Tech's package registry, already listed in `Packages/manifest.json`. You need access to that registry for the packages to download.
4. **Photon:** add your own Photon Fusion App ID in `Assets/Photon/Fusion/Resources/PhotonAppSettings`.
5. Open `Assets/Scenes/Splash.unity` and press Play.

### Testing in the Editor

- Steer with the on-screen stick (using the mouse) or with **A/D** or the arrow keys.
- Your webcam is used for signing.
- Testing keys (Editor and development builds only):
  - **1 to 5:** use an item.
  - **B:** super boost.
  - **C:** add coins.

### Building for iPhone

1. Open **File > Build Profiles**, switch to iOS and build.
2. Open the Xcode project, set your signing team, and run it on a real iPhone. The Simulator has no camera.
3. `Assets/Plugins/IOS/SlrgtkCsStubs.c` fills in 4 functions the SLRGTk iOS plugin is missing. Delete it if Xcode reports "duplicate symbol".

## Project structure

```
Assets/
  Art/          fonts, icons, materials, sounds, UI sprites
  Photon/       Photon Fusion SDK
  Plugins/IOS/  SLRGTk iOS link fix
  Prefabs/      karts, skins, UI screens, the sign toolkit
  Resources/    files loaded by name (UI skin, sounds, sign list)
  Scenes/       Splash, MainMenu, Game, Locker, Track_Hand, Track_Loop
  Scripts/      Audio, Core, Items, Kart, Race, Signs, Skins, Track, UI
  ThirdParty/   skyboxes and clouds
```

## Credits

- Sign recognition: SLRGTk, Georgia Tech <!-- add the research group's name and a link -->
- UI sprites: Kenney
- Skyboxes: Farland Skies; clouds: Simple Sky (Unity Asset Store)
- Fonts: Exo 2 and Londrina Solid (SIL Open Font License)
