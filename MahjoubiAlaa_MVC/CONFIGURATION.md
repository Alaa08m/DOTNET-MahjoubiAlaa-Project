# Configuration locale de Synapse

Le projet pédagogique utilise uniquement des données fictives. Les paramètres locaux restent en dehors du dépôt.

## Visual Studio et SQL Server

1. Sur le projet **MahjoubiAlaa_MVC**, choisir **Gérer les secrets utilisateur**.
2. Dans le fichier local ouvert par Visual Studio, renseigner les quatre clés ci-dessous. Remplacer chaque indication entre chevrons par une valeur propre au poste.
3. Sélectionner le profil **https** en environnement **Development**. Au démarrage, le projet applique les migrations à la base configurée. Utiliser une base réservée à la démonstration.

```json
{
  "ConnectionStrings:DefaultConnection": "<chaîne SQL Server locale pour DB_MahjoubiAlaa>",
  "Demonstration:Administrateur": "<mot de passe local de l’administrateur>",
  "Demonstration:Psychiatre": "<mot de passe local du psychiatre>",
  "Demonstration:Secretaire": "<mot de passe local de la secrétaire>"
}
```

Les comptes initiaux sont `admin@cabinet.test`, `psychiatre@cabinet.test` et `secretaire@cabinet.test`. Choisir trois mots de passe distincts avec au moins huit caractères, une majuscule, une minuscule, un chiffre et un caractère spécial.

La création des comptes a lieu uniquement si la table des utilisateurs est vide. Pour un compte existant, modifier le mot de passe depuis **Profil → Sécurité**. Une modification du fichier local ne change pas les mots de passe déjà enregistrés par Identity.

Les [secrets utilisateur .NET](https://learn.microsoft.com/fr-fr/aspnet/core/security/app-secrets?view=aspnetcore-10.0) sont stockés localement en clair. Ne pas partager ce fichier. Ne jamais réutiliser un ancien mot de passe qui figure dans l’historique Git.

## Hors développement

Configurer `ConnectionStrings__DefaultConnection` dans l’environnement protégé de l’hôte et utiliser HTTPS. Pour une base vide, fournir aussi `Initialisation__EmailAdmin` et `Initialisation__MotDePasseAdmin` au premier démarrage, puis retirer ces deux paramètres. Aucun compte ni patient de démonstration n’est créé dans ce mode. Utiliser une base distincte, car les données existantes ne sont pas supprimées.
