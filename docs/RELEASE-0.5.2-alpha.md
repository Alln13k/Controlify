# v0.5.2-alpha — Mobile au centre, agent discret

## Installation

Quitter l'ancien agent depuis sa zone de notification, extraire le ZIP Windows et lancer Controlify.Agent.exe. Installer l'APK sur la tablette. Les données d'association et la configuration du Stream Deck sont conservées lors d'une mise à jour compatible.

## Modifications

- Agent Windows : panneau natif compact, état du serveur, port/adresses, connexions actives, appareils autorisés, association, démarrage automatique, accès aux journaux et arrêt. Suppression du moteur WebView2, de la collecte de métriques dupliquée dans l'interface et de la commande audio locale.
- Android : navigation horizontale flottante, état de connexion, contenu centré plafonné à 1200 dp, fond à lumières radiales, panneaux avec reflets et profondeur, sélection animée.
- Accueil : historique CPU réel, mémoire réelle et anneau de progression, volume principal, microphone, commandes média et accès au Stream Deck.
- Le mixeur vertical, les trois pages de raccourcis persistants et le protocole sécurisé existants sont conservés. Une réponse Windows confirme désormais l'acceptation d'une commande de raccourci ; elle ne garantit pas que l'application cible a traité les touches.
- Confirmation avant dissociation du PC.

## État réel des modules

L'association, l'audio principal/micro/applications, le monitoring existant, les raccourcis prédéfinis et les commandes média sont implémentés. Les images/macros du deck, la réorganisation libre, la sélection des périphériques, GSMTC et ses métadonnées, les sources IA et les opérations de nettoyage restent à développer. Les pages correspondantes expliquent la disponibilité ; aucune donnée de démonstration ni suppression automatique.

## Vérification

Build Android et tests unitaires Android ; publication Windows x64 et tests Windows. Les compositions larges et étroites de l'accueil ont des branches dédiées ; la navigation supérieure défile horizontalement lorsque nécessaire. Aucun appareil ou émulateur Android n'est connecté : le rendu sur plusieurs tailles et le fonctionnement tactile ne sont pas encore validés en exécution. Cette version est un build alpha, pas une validation complète du nouveau cahier des charges.

Fichiers : `Controlify-Android-v0.5.2-alpha.apk`, `Controlify-Windows-x64-v0.5.2-alpha.zip`. APK de développement, compatible avec la signature locale des précédents builds.
