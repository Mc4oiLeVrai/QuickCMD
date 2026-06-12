# QuickCMD Hub 🚀

**Terminal multifonction Windows** — 90+ outils intégrés dans une console interactive.

![Version](https://img.shields.io/badge/version-5.0-blue)
![Platform](https://img.shields.io/badge/platform-Windows-lightgrey)
![.NET](https://img.shields.io/badge/.NET-Framework%204.x-green)

## Fonctionnalités

### Système & Gaming
- Optimiseur FPS, changeur DNS gaming, lanceur de jeu
- Informations PC, nettoyeur temporaire, réparation Windows
- Gestionnaire de processus, optimiseur démarrage

### Réseau & Internet
- Infos Wi-Fi (profils + clés), IP + géolocalisation
- Speedtest intégré, scanner Wi-Fi, monitor connexion
- Scanner de ports, détecteur d'appareils connectés

### Fun / Cyber / Jeux
- Matrix Rain, simulations (Linux, BIOS, Windows Update)
- Snake, Morpion, RPG texte, Devine le nombre, Roulette
- Console Anonymous, Terminal cyberpunk
- **Jeu Dino** (clone du Chrome Dino, jouable hors ligne)

### IA / Assistant
- Chatbot IA, générateur de commandes
- Lanceur intelligent d'applications
- **Chat Ollama** (IA locale via Ollama)

### Cyberpunk / Futuriste
- Interface holographique, Terminal radar
- Mode Jarvis, Data stream cyberpunk

### Toolbox
- Boîte à outils dev, hub de scripts
- Dashboard PC temps réel, convertisseur d'unités
- Gestionnaire serveur, calculatrice rapide

### USB / Portable
- Mode USB (détection + copie), lanceur portable
- Coffre chiffré (USB Vault)

### Créatifs / Simulations
- ASCII Art generator, palette couleurs ANSI
- Mini éditeur texte, Fake OS rétro, simulateur serveur

### Extensions & Avance
- **API HTTP locale** (port 9876, CORS activé)
- **Système de plugins** (.dll / .bat / .ps1)
- **Discord Rich Presence** (IPC + Webhook)
- **Système de logs** horodatés
- **Mises à jour automatiques**
- **Lanceur Win+R** pour accès rapide

### Personnalisation
- 8 thèmes (Cyberpunk, Matrix, Classic, RGB, Kali, Ocean, Hacker, Military)
- Fond personnalisé (couleur RGB ou image de fond)
- Couleur RGB via séquences VT (Windows 10+)

### Sécurité
- Comptes utilisateur avec rôles (admin/user)
- Coffre-fort de mots de passe, générateur de mots de passe
- Commandes cachées

## Installation

### Prérequis
- Windows 7 ou plus récent
- .NET Framework 4.x (installé par défaut sur Windows 8+)

### Téléchargement
Téléchargez `QuickCMD.exe` depuis la [dernière release](https://github.com/quickcmd/quickcmd/releases/latest).

### Compilation manuelle
```batch
build.bat
```
ou directement :
```batch
csc /target:exe /reference:System.Drawing.dll /win32manifest:app.manifest /win32icon:icon.ico /out:QuickCMD.exe Program.cs
```

## Utilisation

| Commande | Action |
|----------|--------|
| `QuickCMD.exe` | Lancement normal |
| `QuickCMD.exe /hack` | Lance directement le Faux Hack |
| `QuickCMD.exe /cmd` | Terminal CMD classique |
| `QuickCMD.exe /theme:N` | Thème au démarrage (0-7) |
| `Win+R → quickcmd_hack` | Si le lanceur est installé |

## Commandes cachées (menu principal)

Tapez dans le menu : `matrix`, `hack`, `42`, `root`, `beep`, `coin`, `rickroll`, `linux`, `ia`, `snake`, `morpion`, `bios`, `winupd`, `clean`.

## Compilation

- Compilateur : `csc.exe` (.NET Framework 4.x)
- Langage : C# 5 (compatible avec le compilateur du Framework)
- Fichier unique : tout le code dans `Program.cs`
- Dépendance externe : `System.Drawing.dll` (incluse dans .NET Framework)

## Structure du projet

```
QuickCMD/
├── QuickCMD.exe        # Exécutable compilé
├── Program.cs          # Code source complet
├── app.manifest        # Manifeste UAC (admin requis)
├── icon.ico            # Icône de l'application
├── build.bat           # Script de compilation
└── README.md           # Ce fichier
```

## Licence

Projet personnel — libre d'utilisation, de modification et de partage.
