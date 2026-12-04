# Client Android

Ouvrir `android/` dans Android Studio avec JDK 17 et le SDK Android 35, puis lancer `:app` sur une tablette Android 8 ou plus récente. En ligne de commande, exécuter `gradlew.bat :app:assembleDebug :app:testDebugUnitTest` depuis `android/`. Démarrer l'agent Windows et ouvrir sa fenêtre d'association : scanner le QR code, ou coller son URI dans l'application. Les appareils doivent être sur le même réseau local.

Le client vérifie l'empreinte complète du certificat présent dans le QR code, signe les demandes avec une clé P-256 Android Keystore et conserve l'identité du PC après association. La reconnexion est tentée tant que l'écran est ouvert. Le tableau de bord affiche les valeurs CPU et RAM fournies par l'agent ; les données absentes sont indiquées comme indisponibles. L'oubli local ne révoque pas l'appareil côté PC : utiliser la liste des appareils de l'agent pour le révoquer.

Cette première version ne fournit pas encore la découverte mDNS, le code manuel, ni les autres modules. Ne pas partager le QR code : il contient un secret d'association temporaire.
