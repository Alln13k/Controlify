# Controlify

Controlify relie une tablette Android à un PC Windows sur le réseau local. Cette première version permet l'association par QR code et affiche les mesures CPU et RAM fournies par le PC.

## Installation

Téléchargez l'APK Android et l'archive Windows depuis les [releases](https://github.com/Alln13k/Controlify/releases). Sur Windows 64 bits, extrayez l'archive puis lancez `Controlify.Agent.exe`. Installez l'APK sur une tablette Android 8 ou plus récente. Placez les deux appareils sur le même réseau, ouvrez la fenêtre d'association de l'agent et scannez son QR code avec l'application Android.

La connexion utilise TLS avec vérification de l'empreinte du certificat et une clé d'appareil Android Keystore. Gérez la révocation depuis l'agent Windows. La reconnexion Android fonctionne lorsque l'écran de l'application est ouvert.

## État du projet

Version initiale : association par QR code, monitoring CPU/RAM, navigation principale Windows/Android et mixeur audio tactile (volume général, microphone et sessions par application). Les états audio sont collectés avec Windows Core Audio via NAudio et synchronisés chaque seconde. L'onglet Monitoring Android conserve les 60 dernières mesures CPU. La découverte réseau et l'association par code restent à valider sur une tablette physique.

La version 1.0.0 reconstruit les interfaces Windows et Android autour d'une palette graphite/argent et de composants communs par plateforme. Le mixeur Windows possède désormais ses propres faders, utilisables à la souris ou avec les flèches et la touche espace. Android propose un accueil avec commandes audio rapides, un mixeur par applications, le monitoring et une confirmation avant dissociation.

La sélection des périphériques par défaut, le Stream Deck, les médias, l'IA, la maintenance et la mise à jour automatique restent à développer. Leurs entrées de navigation affichent explicitement un état indisponible. Le numéro 1.0.0 correspond à cette livraison d'interface et ne signifie pas que tous les modules du cahier des charges sont terminés.

## Développement

L'interface commune reprend la mise en page, les composants et les thèmes du projet [Worket](https://github.com/Alln13k/Worket) (licence MIT : `frontend/public/Worket-LICENSE.txt`). Depuis `frontend/`, exécuter `npm ci`, `npm test` puis `npm run build` avant de compiler Windows ou Android. Le client Windows nécessite Microsoft Edge WebView2 Runtime ; Android utilise sa WebView système. Les préférences et dispositions sont enregistrées localement sur chaque appareil.

L'agent utilise .NET 10 : `dotnet test windows/tests/Controlify.Tests/Controlify.Tests.csproj` et `dotnet build windows/src/Controlify.Agent/Controlify.Agent.csproj`. Le client Android utilise JDK 17 et le SDK Android 35 : depuis `android/`, exécuter `gradlew.bat :app:assembleDebug :app:testDebugUnitTest`. Voir [android/README.md](android/README.md) et [la spécification du protocole](protocol/PROTOCOL.md).
