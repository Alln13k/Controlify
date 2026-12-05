# v0.5.4-alpha — Mises à jour intégrées

Installer cette version une fois manuellement sur Windows et Android pour activer le système de mise à jour.

## Fonctionnement

- Recherche GitHub au démarrage puis toutes les six heures pendant que l'application tourne. Les releases alpha sont prises en compte ; les brouillons sont ignorés. Pas de service de surveillance lorsque l'application Android est fermée.
- Windows : téléchargement automatique du nouvel EXE autonome (ou du ZIP Windows compatible), validation SHA-256 fournie par GitHub, arrêt de l'agent, remplacement atomique et redémarrage. L'ancien EXE est conservé sous `Controlify.Agent.exe.previous`. Les données utilisateur ne sont pas remplacées. Un bouton « Vérifier et mettre à jour » est disponible dans le panneau technique.
- Android : téléchargement automatique, validation SHA-256, du package, du code version et de la signature identique à l'application installée. L'installateur Android demande la confirmation obligatoire. Autoriser la source Controlify à la première installation puis revenir et appuyer sur « Installer ».
- État et erreurs dans l'application. Les échecs réseau n'interrompent pas la connexion au PC. Sans empreinte publiée, le fichier est refusé.

## Distribution

Conserver la même clé de signature APK pour les futures releases. Une nouvelle clé rendrait la mise à jour incompatible. Le build actuel utilise la clé de développement locale existante. Pour Windows, publier `Controlify.Agent.exe` autonome ou un ZIP `Controlify-Windows-x64-*.zip` contenant cet EXE à la racine ou dans `windows/`. Pour Android publier `Controlify-Android-*.apk`. Utiliser des tags numériques croissants, par exemple `v0.5.5-alpha`. Les révisions sous le même numéro ne sont pas considérées comme une mise à jour.

L'agent doit être placé dans un dossier accessible en écriture à son utilisateur. Aucun contournement des privilèges Windows ou du système d'installation Android. Le contrôle SHA-256 repose sur les métadonnées HTTPS GitHub ; les EXE ne sont pas signés Authenticode.

## Vérification

Builds Windows/Android réussis et tests unitaires Android, dont comparaison numérique des versions. L'installation complète d'une future release sur tablette et le remplacement du processus Windows en production n'ont pas encore été testés sur le matériel utilisateur. À vérifier lors de la prochaine version supérieure.
