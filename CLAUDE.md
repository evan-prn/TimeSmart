# CLAUDE.md

Guidance pour Claude Code (et Claude en général) quand il travaille dans ce dépôt.

## Le projet

TimeSmart est une application personnelle de suivi du temps (time-tracking), en C# / .NET.
Redémarrage d'un projet existant, lancé le 2026-08-10.

Ce dépôt est piloté depuis le Jarvis personnel d'Evan, référencé sous
`projets/perso/timesmart/` dans son workspace `jarvis`. La fiche projet (objectif, tâches,
journal de décisions) vit là-bas, pas ici.

## ⚠️ Ne pas pousser sur le dépôt public avant le 2026-08-20

**Le nom "TimeSmart" est déjà utilisé comme preuve dans le dossier écrit du Bachelor d'Evan**,
compétence 4.5, via un dépôt GitHub public existant avec une architecture Domain/Application/
Infrastructure et des scripts de provisioning VPS. Ce dépôt local est un redémarrage de ce même
projet.

**Tant que le dossier n'est pas remis (échéance 2026-08-20), ne jamais pousser ce code sur le
dépôt public existant, ni y créer/écraser de branche, sans confirmation explicite d'Evan.** Un
push écraserait l'état du dépôt vérifiable par le jury et invaliderait une preuve déjà rédigée.
Un dépôt git local a été initialisé pour ce redémarrage, sans remote configuré pour cette raison.

## Architecture

Clean architecture, quatre projets sous `src/` :

| Projet | Rôle | Dépend de |
|---|---|---|
| `TimeSmart.Domain` | Entités métier, aucune dépendance externe | — |
| `TimeSmart.Application` | Cas d'usage, interfaces de persistance | `Domain` |
| `TimeSmart.Infrastructure` | Implémentation EF Core / SQLite des interfaces | `Application` |
| `TimeSmart.Desktop` | Application WPF (.NET 10, Windows), composition root | `Application`, `Infrastructure` |

Plus `tests/TimeSmart.Domain.Tests` (xUnit) pour la couche Domain.

**Règle de dépendance stricte : `Domain` ne référence jamais rien d'autre. `Application` ne
connaît que des interfaces, jamais EF Core ni WPF directement.** Toute nouvelle dépendance
technique (base de données, réseau, système de fichiers) va dans `Infrastructure`.

## Stockage

SQLite embarqué via EF Core (`Microsoft.EntityFrameworkCore.Sqlite`). Le fichier de base de
données vit dans `%LocalAppData%\TimeSmart\timesmart.db`, jamais dans le dépôt. Le schéma est
créé via `DbContext.Database.EnsureCreated()` au démarrage — pas encore de migrations EF Core
formelles, à introduire si le schéma se stabilise.

## Commandes

| Quoi | Commande |
|---|---|
| Compiler toute la solution | `dotnet build` |
| Lancer les tests | `dotnet test` |
| Lancer l'application | `dotnet run --project src/TimeSmart.Desktop` |
| Ajouter un package à un projet | `dotnet add src/<Projet>/<Projet>.csproj package <Nom>` |

## Conventions

- Pas de commentaires sauf pour une contrainte non évidente (voir le commentaire sur `App.xaml.cs`
  concernant la collision de noms `Application`)
- Toute vulnérabilité NuGet signalée (`NU1903`) doit être corrigée en épinglant explicitement la
  dépendance transitive concernée à une version corrigée, pas ignorée
- Pas de Docker : application desktop Windows avec stockage SQLite embarqué, aucun service à
  conteneuriser pour l'instant
