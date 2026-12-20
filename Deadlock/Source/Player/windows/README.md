# Windows x64 distribution

Build the single-file game into `dist/index.html` first. Run the following from the player source folder with Python 3.9 or later.

```sh
python windows/package.py --work build/windows --zip build/Deadlock-Windows.zip
```

Use a dedicated work folder. The script fetches the official Electron 45.8.2 Windows x64 distribution, checks its SHA-256 against the value published in the corresponding npm release and packages the game with its native desktop runtime. To rebuild offline, supply the verified archive in the work folder. Electron and Chromium notices stay beside the executable. The original executable is renamed with its bytes intact. The custom icon is used by the game window.

The Windows app loads only its bundled HTML. The renderer has no Node integration, uses context isolation and sandboxing, and cannot open external windows. The game does not need a server. The Web distribution remains separate.

Extract the full ZIP. On a Windows x64 computer with WebGL 2 support, open `Deadlock/Deadlock.exe`, check F11, play a round, exit and reopen to check saved progress. The executable depends on the adjacent runtime files.
