# Castle Battles

## Play on Windows

1. Extract the full ZIP to a local folder.
2. Open the `Windows` folder and double-click `Castle Battles.exe`. Keep the executable, its data folder, and the other build files together. Unity is only needed for editing.

## Open in Unity

1. Install Unity Editor **6000.6.10f1** through Unity Hub. Include Windows Build Support if you plan to rebuild the game.
2. In Unity Hub, choose **Add > Add project from disk** and select the extracted `Unity Project` folder. Allow Unity to resolve packages and import assets on first launch.
3. Open `Assets/MainMenu.unity` and press **Play**. The gameplay scene is `Assets/Game.unity`.
4. To rebuild, open **File > Build Profiles** and build for Windows 64-bit. Keep MainMenu before Game in the scene list and choose a fresh output folder outside the Unity project.

The source includes Assets, Packages, and ProjectSettings. Unity regenerates its local caches on first import.
