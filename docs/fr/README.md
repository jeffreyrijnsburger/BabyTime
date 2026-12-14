# BabyTime en français

BabyTime est un tableau de bord familial à héberger sur votre serveur. Deux comptes parentaux partagent les tétées, les mesures, les tâches, les achats, les photos, les fichiers et les messages. La page d’accueil et la couleur d’accent sont propres à chaque compte.

Sélectionnez **Français** dans le menu des langues sur l’écran de connexion ou dans la barre supérieure. Les captures montrent une famille fictive dans l’interface anglaise.

![Tableau de bord avec le profil de bébé, des mémos et des tâches](../screenshots/dashboard.png)

## Tétées

Dans **Tétées**, sélectionnez le bébé puis **Démarrer à gauche** ou **Démarrer à droite**. Changez de côté pendant la tétée, mettez le minuteur en pause, puis choisissez un côté pour reprendre. **Terminer** enregistre une seule tétée avec la durée de chaque côté. Le minuteur reste enregistré sur le serveur si vous rechargez la page. Dans les navigateurs compatibles, l’écran reste allumé pendant que le minuteur tourne et que l’onglet est visible.

Après la tétée, vous pouvez indiquer si bébé a régurgité, s’il a mouillé sa couche et s’il y a eu des selles. Chaque réponse est enregistrée séparément. Choisissez **Noter plus tard** pour remettre ces observations à plus tard. Pour ajouter une tétée passée, choisissez **Ajouter une entrée**. Vous pouvez sélectionner les deux côtés, indiquer le dernier et laisser vide une durée inconnue. Une entrée peut aussi contenir une observation seule ou une note.

**Prochaine tétée** indique cinq heures possibles, 3 h, 3 h 30, 4 h, 4 h 30 et 5 h après le début de la dernière tétée. Consultez le journal par **Jour**, **Semaine** ou **Mois**, changez de date ou appliquez les filtres par côté ou régurgitation. La recherche porte sur les notes.

![Minuteur, suggestions pour la prochaine tétée et graphique](../screenshots/feeding.png)

![Observations de régurgitation, d’urine et de selles après la tétée](feeding-observations.png)

## Tirage du lait

Dans **Tirage du lait**, choisissez le bébé, la date et l’heure. Saisissez les millilitres de chaque côté et ajoutez éventuellement une note. Laissez vide un côté non renseigné et saisissez `0` lorsque la quantité mesurée était nulle. Enregistrez, consultez les totaux ou sélectionnez des dates pour retrouver des séances. Les entrées sont modifiables et supprimables. Vous pouvez exporter la période affichée en PDF. Tu peux également indiquer la durée en minutes.

![Journal de tirage du lait](../screenshots/pumping.png)

## Poids, taille et température

Chaque type de mesure dispose de son propre graphique, historique et export. Saisissez le poids en grammes, la taille en centimètres et la température en degrés Celsius. Sélectionnez le bébé et indiquez la date, l’heure et la valeur. Les périodes de 7, 30 et 90 jours, **Toutes les dates** ou une plage personnalisée actualisent le graphique et l’historique. Vous pouvez modifier et supprimer une mesure. Les zones de température sont indiquées en couleur, avec des liens de référence sous le graphique.

![Graphique de poids avec sélecteur de période et formulaire](../screenshots/weight.png)

[Taille](../screenshots/length.png) · [Température](../screenshots/temperature.png)

## Organisation familiale

- **Profils et tableau de bord.** Renseignez le prénom, la date de naissance, le début de grossesse ou le terme prévu. Le tableau de bord affiche l’âge ou l’avancement de la grossesse, les mémos et les tâches à venir. [Profils](../screenshots/baby-profiles.png)
- **Liste de tâches.** Attribuez les tâches, fixez leur priorité et leur échéance, ajoutez des liens et des photos, puis filtrez par statut, catégorie ou parent. [Liste de tâches](../screenshots/checklist.png)
- **Achats.** Enregistrez quantités, prix estimés et liens vers les produits. Cochez les achats réalisés et consultez les totaux estimés et restants. [Achats](../screenshots/purchases.png)
- **Photos, fichiers et discussion.** Ajoutez des photos avec légende, partagez des documents téléchargeables et envoyez des messages à l’autre parent. [Photos](../screenshots/photos.png) · [Fichiers](../screenshots/files.png) · [Discussion](../screenshots/chat.png)
- **PDF.** Téléchargez une section ou le dossier complet depuis le tableau de bord. Les mesures suivent le profil et la plage de dates sélectionnés. Le PDF des tétées reprend l’historique enregistré de tous les profils. Les liens vers les fichiers originaux nécessitent une connexion.

## Android et paramètres

L’application nécessite Android 11 ou une version ultérieure et une connexion Internet. Le navigateur par défaut permet d’approuver le téléphone. Si vous êtes déjà connecté dans le navigateur, approuvez l’appareil puis choisissez **Ouvrir BabyTime**. La connexion directe dans l’application est aussi disponible. **Paramètres → Gestion des appareils** permet de vérifier et de révoquer les appareils approuvés.

Dans l’application Android, ouvrez **Tétées → Notification de tétée** et sélectionnez le bébé. Activez la notification et accordez l’autorisation si Android la demande. Appuyez sur la notification pour revenir à la page des tétées. Les PDF apparaissent dans Téléchargements. Depuis Android 13, la langue de l’application peut être modifiée dans les paramètres Android. Le sélecteur BabyTime détermine la langue du tableau de bord.

Dans **Paramètres**, choisissez la page après connexion et la couleur d’accent. La page des tétées est la page d’accueil par défaut. Si la connexion est interrompue, **Actualiser maintenant** recharge la même page. [Paramètres](../screenshots/settings.png) · [Minuteur dans le navigateur mobile](../screenshots/feeding-mobile.png)

## Installer et tester

Installez le SDK .NET 10 et PostgreSQL. Créez une base vide et un rôle autorisé à créer et modifier ses tables. Copiez le fichier d’exemple, configurez la chaîne de connexion PostgreSQL et les deux comptes parentaux. Utilisez des adresses distinctes et des mots de passe d’au moins 12 caractères avec majuscule, minuscule, chiffre et caractère spécial. Pour créer les tâches initiales en français, configurez `SeedCulture` sur `fr-FR`. Les données déjà saisies conservent leur texte.

```bash
cp BabyTime.Web/appsettings.example.json BabyTime.Web/appsettings.json
dotnet run --project BabyTime.Web --launch-profile http
```

Après le premier démarrage, appliquez ce script pour les achats et les photos.

```bash
psql -h localhost -U babytime -d babytime -v ON_ERROR_STOP=1 \
  -f BabyTime.Web/Migrations/Scripts/20260523000000_AddPurchasesAndBabyPhotos.sql
```

Ouvrez [la page de connexion locale](http://localhost:5044/inloggen). Pour un usage partagé, servez l’application en HTTPS. Stockez les identifiants dans des variables d’environnement ou le fichier local ignoré par Git. Sauvegardez la base de données, les fichiers déposés et les clés de protection des données. Configurez un dossier persistant dans `DataProtection:KeyPath`.

```bash
dotnet test BabyTime.Tests/BabyTime.Tests.csproj
```

Pour inclure les tests d’intégration PostgreSQL, renseignez `BABYTIME_TEST_POSTGRES` avec une chaîne de connexion à un serveur de test. Le rôle doit pouvoir se connecter à `postgres` et créer des bases. Les tests créent et suppriment une base temporaire qui leur est propre.

## Compiler Android

Installez Bash, le JDK 17, Android SDK Platform 36, D8/R8 et les outils `aapt2`, `zipalign`, `apksigner` et `zip`. Renseignez `JAVA_HOME`, `ANDROID_JAR` et `R8_JAR`. Vous pouvez aussi fournir des chemins explicites avec `AAPT2` et `ZIPALIGN`. Pour utiliser votre propre serveur HTTPS, modifiez le domaine dans `MainActivity.java`, `BrowserSignIn.java` et `FeedingNotification.java` avant la compilation.

```bash
bash BabyTime.Android/build.sh
apksigner sign --ks /path/to/your-keystore.jks \
  --out BabyTime.Android/build/BabyTime.apk \
  BabyTime.Android/build/BabyTime-unsigned.apk
apksigner verify BabyTime.Android/build/BabyTime.apk
```

Signez l’APK avec votre clé. Une mise à jour de `com.infamust.babytime` doit utiliser la même clé que l’installation existante et augmenter `versionCode` dans le manifeste.

## Contribuer et licence

Signalez un problème avec la version de BabyTime et des étapes de reproduction. Pour proposer une modification, créez un fork et une branche depuis `main`, réalisez une modification ciblée, lancez les tests puis ouvrez une demande de fusion. Expliquez vos vérifications et joignez des captures avec des données fictives si l’interface a changé.

L’IA est autorisée pour le code, les tests, les traductions et la documentation. Relisez et vérifiez le résultat, respectez les licences et gardez les identifiants et les données familiales hors des requêtes à l’IA et des contributions. BabyTime est sous [licence MIT](../../LICENSE). Les bibliothèques et la police des PDF chinois conservent leurs licences respectives.

[Galerie complète](../screenshots/README.md) · [Brochure en français](BabyTime-overview.pdf)
