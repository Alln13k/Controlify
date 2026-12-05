# v0.5.3-alpha — Barre fine Worket et quotas Codex

- Navigation horizontale sur une seule ligne de 54 dp, défilement sur petits écrans et animation de sélection discrète.
- Huit palettes sombres reprises du code Worket MIT, sélection persistante dans Réglages. Ce port natif ne reproduit pas encore tous les réglages de transparence et les modes clairs de Worket.
- AI Monitor : fenêtres de quota Codex observées dans les journaux locaux du PC, pourcentage restant/utilisé, réinitialisation et date de la mesure. La collecte lit CODEX_HOME/sessions ou le dossier utilisateur .codex/sessions. Aucun identifiant, texte de conversation ou contenu de session n'est envoyé.
- Les quotas sont des relevés locaux potentiellement anciens, pas une API de quota en direct. Sans événement disponible, la tablette affiche explicitement « indisponible ».
- Stream Deck : indication d'agent incompatible, boutons d'exécution désactivés dans ce cas, échange de positions, réinitialisation et surfaces retravaillées. Les raccourcis visent la fenêtre active sur le PC. Leur dysfonctionnement signalé n'a pas été reproduit sur tablette et n'est pas annoncé comme résolu.

Installer les deux composants : APK Android et nouvel agent Windows. Quitter l'ancien agent dans la zone de notification avant remplacement.

Vérifications : 36 tests Windows réussis (dont lecture des quotas, absence de contenu privé et source absente), compilation Windows et Android et tests unitaires Android. Aucun appareil Android connecté : rendu tactile et actions distantes non validés sur le matériel utilisateur.

Fichiers : Controlify-Android-v0.5.3-alpha.apk et Controlify-Windows-x64-v0.5.3-alpha.zip. APK signé avec la clé de développement locale utilisée pour les précédents builds.
