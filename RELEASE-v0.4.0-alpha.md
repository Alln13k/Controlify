# Controlify v0.4.0-alpha — Audio et centre de contrôle

## Fichiers

- `Controlify.Agent.exe` : agent Windows 64 bits autonome.
- `Controlify-Android-v0.4.0-alpha.apk` : application Android de test.

Fermer l'ancien agent depuis son menu de notification avant de le remplacer. Installer les deux clients de cette version pour profiter du module audio. Les autorisations d'appairage existantes sont conservées.

## Nouveautés

- Fenêtre principale Windows : accueil, monitoring, état audio et paramètres, commandes de fermeture/réduction/agrandissement et accès aux appareils associés.
- Navigation Android : accueil, audio, monitoring et paramètres.
- Volume général, volume et mute du microphone, volume et mute par session audio sur la tablette. Synchronisation avec Windows chaque seconde.
- Monitoring CPU/RAM, historique des 60 dernières mesures CPU, disques locaux et processus classés par mémoire résidente.

## Vérification et limites

Les deux applications compilent. Les 34 tests Windows passent, dont la lecture des périphériques audio réels et leur consultation et abonnement via TLS après authentification ; les tests Android disponibles passent. Les nouveaux contrôles audio n'ont pas encore été testés sur tablette physique.

Le panneau Audio Windows ouvre le mixeur natif pour les modifications locales. La sélection des périphériques par défaut n'est pas encore implémentée. Les processus sont affichés en lecture seule. GPU, températures et FPS ne sont pas mesurés. Stream Deck, médias, AI Monitor, nettoyage et mise à jour automatique restent à développer. Cette version pose l'interface principale ; elle ne représente pas encore toutes les finitions visuelles demandées.
