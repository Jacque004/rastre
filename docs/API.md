# API RASTRE — Documentation technique MVP

Base URL (XAMPP) : `http://localhost/rastre/api/public`

Format : JSON · Auth : `Authorization: Bearer <token>`

## Authentification

| Méthode | Route | Auth | Description |
|---------|-------|------|-------------|
| POST | `/auth/login` | Non | `{ "login", "password" }` → token |
| GET | `/auth/me` | Oui | Utilisateur courant |
| POST | `/auth/logout` | Oui | Révoque le jeton |

Comptes seed : `admin` / `rh` / `lecteur` — mot de passe `admin123`

## Référentiels

| Méthode | Route |
|---------|-------|
| GET | `/referentiels/situations-familiales` |
| GET | `/referentiels/types-contrat` |
| GET | `/referentiels/entites` |
| GET | `/referentiels/gestionnaires` |

## Tableau de bord & échéancier

| Méthode | Route | Description |
|---------|-------|-------------|
| GET | `/dashboard` | KPI + échéances urgentes + dossiers incomplets + tâches |
| GET | `/collaborateurs/{id}/completude` | Checklist / score de complétude |
| GET | `/taches?statut=` | Liste tâches (`ouverte` / `faite` / `annulee` / `tous`) |
| POST | `/taches` | Créer une tâche RH |
| GET/PUT/DELETE | `/taches/{id}` | Lire / modifier / supprimer |

## Collaborateurs (Identité)

| Méthode | Route | Droits écriture |
|---------|-------|-----------------|
| GET | `/collaborateurs` | lecture+ |
| GET | `/collaborateurs/export` | lecture+ |
| GET | `/collaborateurs/{id}` | lecture+ |
| POST | `/collaborateurs` | admin, rh_carriere |
| PUT | `/collaborateurs/{id}` | admin, rh_carriere |
| DELETE | `/collaborateurs/{id}` | admin |

Filtres liste / export : `q`, `statut_agent`, `type_contrat_id`, `entite_id`, `expire_jours`.

Corps création / mise à jour : champs identité CDC §5.1 + tableau optionnel `enfants[]`.

## Alertes

| Méthode | Route |
|---------|-------|
| GET | `/alertes/contrats?jours=90` |

## Contrats

| Méthode | Route |
|---------|-------|
| GET | `/collaborateurs/{id}/contrats` |
| POST | `/collaborateurs/{id}/contrats` |
| GET | `/contrats/{id}` |
| PUT | `/contrats/{id}` |
| DELETE | `/contrats/{id}` |

Corps contrat : `type_contrat_id`, `date_debut`, `date_fin?`, `reference?`, `observations?`, `courant?`, `fonction_intitule?` (à la création).

| Méthode | Route | Description |
|---------|-------|-------------|
| POST | `/contrats/{id}/renouveler` | Renouvelle le contrat (`duree_mois`, `copier_fonction`…) |

## Notes RH

| Méthode | Route |
|---------|-------|
| GET | `/collaborateurs/{id}/notes` |
| POST | `/collaborateurs/{id}/notes` |
| PUT | `/notes/{id}` |
| DELETE | `/notes/{id}` |

## Documents (pièces jointes)

| Méthode | Route |
|---------|-------|
| GET | `/collaborateurs/{id}/documents` |
| POST | `/collaborateurs/{id}/documents` | multipart `file` + `type_doc` |
| GET | `/documents/{id}/download` |
| DELETE | `/documents/{id}` |

Types : `contrat`, `piece_identite`, `arrete`, `courrier`, `autre`.

## Affectations

| Méthode | Route |
|---------|-------|
| GET | `/collaborateurs/{id}/affectations` |
| POST | `/collaborateurs/{id}/affectations` |
| GET | `/affectations/{id}` |
| PUT | `/affectations/{id}` |
| DELETE | `/affectations/{id}` |

Corps : `entite_id`, `date_effet`, `date_fin?`, `cloturer_precedente?` (création).

## Santé

`GET /health` → `{ "status": "ok" }`
