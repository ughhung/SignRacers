# Sign Racers

A mobile kart racer where **American Sign Language powers your kart**. Tap a power-up, sign the word to your phone's camera, and a correct sign gives you a boost or an item. A wrong sign costs you speed.

Built in Unity for iPhone, with online multiplayer for up to 4 players.

## Trailer

[![Sign Racers trailer](https://img.youtube.com/vi/IlzlfIc7TEs/hqdefault.jpg)](https://www.youtube.com/shorts/IlzlfIc7TEs)

## Demo

[![Sign Racers demo](https://img.youtube.com/vi/lH_RKao0amg/hqdefault.jpg)](https://www.youtube.com/watch?v=lH_RKao0amg)

## Features

- **Three ways to play:**
  - **Sign to Race:** sign the word shown on screen to the camera.
  - **Tap to Race:** watch a video of the sign and tap the matching word.
  - **Hybrid:** each prompt is randomly one or the other.
- **Five power-ups:** Super Boost, Slow Others, Shield, Shot and Magnet.
- **Online multiplayer:** quick play, room codes, or browse public games. Players vote on the 5 signs for each race, then review them before it starts.
- **Learn as you play:** a Dictionary with every sign's reference video, plus camera Practice.
- **Locker:** earn 1 coin per correct sign and spend coins on kart skins.
- **Two tracks**, with ramps, gaps and shortcuts.

## Built with

| | |
| --- | --- |
| Engine | Unity 6000.3.25f1 (Unity 6.3 LTS), URP |
| Multiplayer | Photon Fusion 2, Shared mode |
| Sign recognition | SLRGTk 0.2.0 (Georgia Tech's sign language recognition toolkit) |
| Other | Input System, TextMesh Pro, Splines |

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
