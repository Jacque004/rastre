# RASTRE — Gestion de carrière (MVP)

Architecture : **WinForms (.NET 8)** · **API PHP 8.1** · **MySQL 8**

## Installation rapide (XAMPP)

1. Démarrer Apache + MySQL.
2. Créer la base :

```bash
php database/install.php
```

**Via phpMyAdmin** : créer d’abord la base vide `rastre` (utf8mb4_unicode_ci), puis importer `database/rastre.sql`, puis `database/seed.sql`.

**Mise à jour v1.1** (notes + documents) si la base existe déjà : importer `database/migrate_v1_1.sql`.

3. API accessible sur : `http://localhost/rastre/api/public/health`
4. Comptes démo : `admin` / `rh` / `lecteur` — mot de passe **`admin123`**

## Client WinForms

Prérequis : [SDK .NET 8](https://dotnet.microsoft.com/download)

```bash
cd client
dotnet run --project Rastre.Client
```

URL API configurable dans `client/Rastre.Client/AppConfig.cs`.

## Documentation

- Cahier des charges figé : [`docs/CDC.md`](docs/CDC.md)
- API REST : [`docs/API.md`](docs/API.md)
