# QuickCMD

Hub Windows + Android avec interface cyberpunk (fond noir, texte vert monospace).

## Windows (.exe)

**Compilation :** .NET Framework 4.x, `csc.exe` inclus avec Windows.

```cmd
build.bat          # menu : [1] Stable [2] Beta
build_stable.bat   # compilation directe version stable
build_beta.bat     # compilation directe version beta
```

| Version | Fonctionnalites |
|---------|----------------|
| **Stable** | Systeme, Reseau, Securite, Jeux, Dev, Themes |
| **Beta** | Stable + OSINT, Discord, Remote Shell, IA/Ollama, USB, Toolbox, Cyberpunk, Creatifs, Extensions |

## Android (.apk)

**Compilation :** Android SDK 34, JDK 21, Gradle.

```cmd
cd android
build.bat          # menu : [1] Stable [2] Beta
```

| Version | Activites |
|---------|-----------|
| **Stable** | Terminal, Reseau, Outils (mdp, fichiers, DNS), A propos |
| **Beta** | Stable + Discord, Remote Shell, Infos PC, Nettoyeur, Matrix Rain, Snake |

## Build requirements

- **Windows**: .NET Framework 4.x (preinstalle)
- **Android**: Android SDK (platforms 34, build-tools 34+), JDK 17+
  - SDK path: `C:\Users\<user>\AppData\Local\Android\Sdk`
  - JDK path: `C:\Program Files\Java\jdk-17+`
