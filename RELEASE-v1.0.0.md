# Controlify v1.0.0 — Nouvelle interface, mixeur intégré

## Installation

Fermer l'ancien agent depuis son menu de notification. Remplacer le client PC par `Controlify.Agent.exe`, puis installer `Controlify-Android-v1.0.0.apk` sur la tablette. Les connexions autorisées sont conservées. Ne pas désinstaller l'APK précédent si vous souhaitez conserver sa clé d'appareil.

## Nouveautés

- Refonte des interfaces Windows et Android : palette graphite/argent, composants réutilisables, navigation regroupée et états explicites.
- Windows : boutons circulaires de fermeture/réduction/agrandissement, déplacement et redimensionnement de la fenêtre, graphique CPU, anneau mémoire, activité des connexions et paramètres de démarrage.
- Mixeur Windows intégré : faders par session audio, sortie générale, microphone et mute. Navigation au clavier avec les flèches et espace.
- Android : navigation compacte, accueil avec contrôles audio rapides, mixeur organisé par applications et confirmation avant dissociation.
- Les parcours QR code et association manuelle existants sont conservés.

## Vérification

Compilation des deux clients et tests disponibles. Rendu réel des vues Windows accueil/audio/paramètres inspecté avec les données et périphériques de la machine. Les nouvelles interactions tactiles n'ont pas encore été testées sur tablette physique.

## Fonctions disponibles et limites

Audio : volume général, micro et sessions d'applications, synchronisés avec Windows. Monitoring : CPU/RAM, historique court, disques et processus en lecture seule sur Android.

Stream Deck, média, AI Monitor, nettoyage, sélection du périphérique audio par défaut et mise à jour automatique ne sont pas encore implémentés. Les pages correspondantes le précisent et ne présentent pas de données fictives. GPU, températures et FPS restent indisponibles. Cette V1 d'interface ne représente pas encore l'intégralité fonctionnelle du cahier des charges.
