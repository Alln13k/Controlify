# Controlify

Controlify relie une tablette Android à un PC Windows sur le réseau local. Cette première version permet l'association par QR code et affiche les mesures CPU et RAM fournies par le PC.

## Installation

Téléchargez l'APK Android et l'archive Windows depuis les [releases](https://github.com/Alln13k/Controlify/releases). Sur Windows 64 bits, extrayez l'archive puis lancez `Controlify.Agent.exe`. Installez l'APK sur une tablette Android 8 ou plus récente. Placez les deux appareils sur le même réseau, ouvrez la fenêtre d'association de l'agent et scannez son QR code avec l'application Android.

La connexion utilise TLS avec vérification de l'empreinte du certificat et une clé d'appareil Android Keystore. Gérez la révocation depuis l'agent Windows. La reconnexion Android fonctionne lorsque l'écran de l'application est ouvert.

## État du projet

Version initiale : l'association par QR code et le monitoring CPU/RAM sont implémentés. La découverte réseau et l'association par code sont ajoutées mais restent à valider sur une tablette physique. Les modules audio, commandes, médias, IA et maintenance restent à développer.

## Développement

L'agent utilise .NET 10 : `dotnet test windows/tests/Controlify.Tests/Controlify.Tests.csproj` et `dotnet build windows/src/Controlify.Agent/Controlify.Agent.csproj`. Le client Android utilise JDK 17 et le SDK Android 35 : depuis `android/`, exécuter `gradlew.bat :app:assembleDebug :app:testDebugUnitTest`. Voir [android/README.md](android/README.md) et [la spécification du protocole](protocol/PROTOCOL.md).
