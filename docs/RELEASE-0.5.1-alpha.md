# Controlify v0.5.1-alpha — Mixeur tactile et Stream Deck natif

Installer l'agent Windows et l'APK ensemble. Quitter l'ancien agent depuis la zone de notification avant de remplacer son exécutable.

## Fonctionnalités

- Interface Android native avec navigation latérale, panneaux arrondis et mixeur à curseurs verticaux.
- Volume principal, microphone et sessions d'applications : lecture et commandes réelles via le module audio Windows existant.
- Stream Deck : trois pages de neuf boutons, noms et actions sauvegardés localement. Actions disponibles : copier, coller, annuler, enregistrer, bureau, vue des tâches, capture, recherche et commandes média.
- Lecture/pause, précédent et suivant via les touches multimédia Windows.
- Monitoring du PC et association native existante conservés.
- Agent PC recentré sur l'association et la gestion des appareils ; les commandes sont sur la tablette.

## Limites et vérification

Les raccourcis ciblent la fenêtre active de la session Windows ; Windows peut bloquer l'injection dans les applications élevées. Le protocole expose `controls.execute` avec un paramètre `action` limité aux actions ci-dessus. Il utilise la même authentification d'appareil que les commandes audio. Aucun programme arbitraire ni commande shell n'est accepté.

Le Stream Deck ne propose pas encore les images personnalisées, les macros ni les combinaisons libres. La sélection des périphériques audio, les métadonnées GSMTC, le nettoyage et les intégrations IA ne sont pas inclus dans cette version. Les commandes média ne renvoient pas de titre ou de pochette.

Compilation Android, tests unitaires Android, compilation Windows et tests Windows à exécuter avant distribution. La tablette physique n'est pas connectée à l'environnement de développement ; le rendu tactile et l'exécution distante ne sont pas encore validés sur le matériel de l'utilisateur.

Fichiers : `Controlify.Agent.exe` et `Controlify-Android-v0.5.1-alpha.apk`. APK signé avec la clé de développement locale, comme les builds de test précédents. WebView2 Runtime reste nécessaire au panneau de l'agent Windows.
