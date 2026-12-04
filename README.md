# Controlify

Controlify relie une tablette Android à un PC Windows sur le réseau local. Cette première version permet l'association par QR code et affiche les mesures CPU et RAM fournies par le PC.

## Installation

Téléchargez l'APK Android et l'archive Windows depuis les [releases](https://github.com/Alln13k/Controlify/releases). Sur Windows 64 bits, extrayez l'archive puis lancez `Controlify.Agent.exe`. Installez l'APK sur une tablette Android 8 ou plus récente. Placez les deux appareils sur le même réseau, ouvrez la fenêtre d'association de l'agent et scannez son QR code avec l'application Android.

La connexion utilise TLS avec vérification de l'empreinte du certificat et une clé d'appareil Android Keystore. Gérez la révocation depuis l'agent Windows. La reconnexion Android fonctionne lorsque l'écran de l'application est ouvert.

## État du projet

Version initiale : association par QR code, monitoring CPU/RAM, navigation principale Windows/Android et mixeur audio tactile (volume général, microphone et sessions par application). Les états audio sont collectés avec Windows Core Audio via NAudio et synchronisés chaque seconde. L'onglet Monitoring Android conserve les 60 dernières mesures CPU. La découverte réseau et l'association par code restent à valider sur une tablette physique.

La sélection des périphériques par défaut, le Stream Deck, les médias, l'IA, la maintenance et la mise à jour automatique restent à développer. Le panneau Audio Windows ouvre le mixeur natif pour la modification locale ; les curseurs intégrés sont pour l'instant disponibles sur Android. La nouvelle interface est une première base, pas encore l'ensemble des finitions visuelles prévues.

## Développement

L'agent utilise .NET 10 : `dotnet test windows/tests/Controlify.Tests/Controlify.Tests.csproj` et `dotnet build windows/src/Controlify.Agent/Controlify.Agent.csproj`. Le client Android utilise JDK 17 et le SDK Android 35 : depuis `android/`, exécuter `gradlew.bat :app:assembleDebug :app:testDebugUnitTest`. Voir [android/README.md](android/README.md) et [la spécification du protocole](protocol/PROTOCOL.md).
