# v0.5.5-alpha — Typographie et composants Worket sur Android

- Correction de la couleur héritée des textes : couleur de contenu explicite à la racine, dans les panneaux et dans le thème. Le texte clair est conservé sur les surfaces sombres.
- Police Bricolage Grotesque de Worket embarquée dans l'APK (graisses 400/600, licence OFL incluse). Les corps, titres, labels et boutons utilisent une échelle cohérente.
- Dimensions reprises des tokens Worket : titres 34 sp, corps 14 sp, panneaux arrondis à 16 dp, contrôles à 9 dp, cadre principal à 20 dp. Les cibles tactiles restent adaptées à Android.
- Huit thèmes Worket avec variantes claire et sombre, sélection persistante et galerie d'aperçus. Couleurs des processus et graphiques raccordées au thème.
- Cadre de contenu translucide sous la barre supérieure fine. Boutons et sélecteurs uniformisés dans l'association, le mixeur, le deck, les réglages et les autres écrans.
- Protocoles, données locales Codex et système de mise à jour existants conservés.

Il s'agit d'une adaptation native du design Worket, pas de l'exécution de son interface Web. Le flou et la réfraction CSS ne sont pas reproduits. Les fonctions manquantes précédemment documentées restent manquantes.

Vérifications : compilation Android et tests, dont contraste du texte principal sur toutes les palettes claires et sombres ; publication Windows pour garder les numéros de version cohérents avec les mises à jour automatiques. Aucun appareil Android connecté : le rendu final et le tactile ne sont pas validés en exécution sur tablette.

Assets : `Controlify-Android-v0.5.5-alpha.apk`, `Controlify.Agent.exe`. APK signé avec la même clé de développement locale. La v0.5.4 peut détecter cette release via son système de mise à jour.
