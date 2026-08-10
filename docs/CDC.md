# Cahier des Charges — Logiciel de Gestion de la Carrière et de la Paye

| | |
|---|---|
| **Version** | 1.0 (figée) |
| **Date** | 09/08/2026 |
| **Statut** | Validé pour démarrage MVP |
| **Architecture** | Client lourd C# WinForms · API PHP · MySQL |

---

## 1. Contexte

Logiciel RH couvrant :

1. **Gestion administrative de carrière** (dossier collaborateur, contrats, affectations, fonctions) — périmètre MVP.
2. **Gestion de la paye** — hors MVP, itération ultérieure.

Architecture 3-tiers :

- **Client** : C# WinForms (.NET 8) — postes RH / gestionnaires.
- **API** : PHP 8.1+ (API REST JSON, sans framework lourd).
- **Base** : MySQL 8 (XAMPP en développement).

Échanges : HTTP(S) + JSON. Authentification par jeton Bearer stocké côté serveur.

---

## 2. Objectifs

- Centraliser et sécuriser les informations administratives des collaborateurs.
- Structurer le dossier en onglets (Identité, Organisme…).
- Tracer les contrats des agents contractuels.
- Lier affectation et fonction à la carrière / au contrat.
- Préparer l’extension paye sur les mêmes données.

---

## 3. Acteurs et droits

| Rôle | Code | Droits MVP |
|------|------|------------|
| Administrateur système | `admin` | Tout + gestion utilisateurs |
| Gestionnaire RH / Carrière | `rh_carriere` | CRUD dossiers, contrats, affectations |
| Consultation | `lecture` | Lecture seule des dossiers (hors champs ultra-sensibles si configuré) |
| Responsable paye | `paye` | Réservé (stub) — lecture carrière pour itération paye |

**Décision** : gestion des droits par rôle dès la v1. Pas d’accès « agent lui-même » en MVP.

---

## 4. Architecture technique

### 4.1 Stack figée

| Couche | Choix |
|--------|--------|
| Client | C# WinForms, .NET 8 |
| API | PHP 8.1+, REST JSON, PDO/MySQL |
| BDD | MySQL 8, charset `utf8mb4` |
| Auth | Jeton Bearer (table `api_token`), durée 8 h |
| Transport prod | HTTPS obligatoire |

### 4.2 Sécurité

- HTTPS en production.
- Mots de passe hashés (`password_hash` / bcrypt).
- Accès onglet Identité réservé aux rôles `admin` et `rh_carriere` (écriture) ; `lecture` en lecture seule.
- Journalisation des accès et modifications sensibles (`audit_log`).
- Sauvegarde MySQL : hors scope applicatif — procédure d’exploitation à documenter.

---

## 5. Périmètre MVP (v1)

### 5.1 Dossier collaborateur — Onglet Identité

Table principale `collaborateur` + sous-table `enfant`.

| Champ | Obligatoire | Notes |
|-------|:-----------:|-------|
| Matricule | Oui | Unique |
| Nom | Oui | |
| Nom d’usage | Non | |
| Prénom | Oui | |
| Date de naissance | Oui | |
| Lieu de naissance | Oui | |
| Département / pays de naissance | Non | |
| Sexe | Oui | `M` / `F` / `X` |
| Situation familiale | Non | Liste paramétrable |
| NIR (n° sécu) | Non* | Sensible ; format 15 caractères ; *obligatoire si renseigné pour paye future |
| Adresse (ligne 1) | Oui | |
| Adresse (ligne 2) | Non | |
| Code postal | Oui | |
| Ville | Oui | |
| Pays | Non | Défaut France |
| Téléphone | Non | |
| E-mail | Non | |
| Pièce d’identité (type + n°) | Non | Métadonnées uniquement en MVP |
| Stockage scan documents | — | **Hors MVP** |

**Enfants** (0..N) :

| Champ | Obligatoire |
|-------|:-----------:|
| Nom | Oui |
| Prénom | Oui |
| Date de naissance | Oui |
| Lien de parenté | Non | Défaut : enfant |

### 5.2 Statut agent

Champ `statut_agent` sur le collaborateur :

| Valeur | Comportement UI |
|--------|-----------------|
| `contractuel` | Sous-onglet Contrat visible et éditable |
| `titulaire` | Sous-onglet Contrat **masqué** ; volet titularisation hors MVP |
| `autre` | Contrat masqué |

### 5.3 Sous-onglet Contrat (contractuels uniquement)

| Champ | Obligatoire | Notes |
|-------|:-----------:|-------|
| Type de contrat | Oui | Liste paramétrable (`type_contrat`) |
| Date de début | Oui | |
| Date de fin | Non | Null = contrat en cours / indéterminé |
| Référence / n° contrat | Non | |
| Observations | Non | |
| Actif | Oui | Calculé ou flag ; un seul contrat « courant » recommandé |

**Règles** :

- `date_fin` ≥ `date_debut` si renseignée.
- Types de contrat = **liste fermée paramétrable** (pas de saisie libre).
- Types seed MVP : Besoin de service, CDD, Vacation, CDI, Stage, Autre.

### 5.4 Fonction (liée au contrat) — modèle figé, UI partielle MVP

**Décision** : relation **Contrat (1) → Fonction (1..N)** historisée.

| Champ | Obligatoire |
|-------|:-----------:|
| Intitulé | Oui |
| Date de début | Oui |
| Date de fin | Non |

En MVP : API + affichage minimal sous le contrat ; saisie complète possible en v1.1.

### 5.5 Affectation — modèle figé, hors UI MVP détaillée

**Décision** : `entite` hiérarchique (`parent_id`) + `affectation` historisée (date d’effet).  
UI Affectation : v1.1. Schéma SQL présent dès le MVP.

### 5.6 Modèle relationnel validé

```
Utilisateur (N) ── rôle

Collaborateur (1) ── (1) champs identité (même table)
Collaborateur (1) ── (0..N) Enfant
Collaborateur (1) ── (0..N) Contrat          [si contractuel]
Contrat        (1) ── (0..N) Fonction        [historisée, 1..N métier]
Collaborateur (1) ── (0..N) Affectation
Entite         (1) ── (0..N) Affectation
Entite         (1) ── (0..N) Entite enfant   [parent_id]
TypeContrat    (1) ── (0..N) Contrat
```

---

## 6. Hors périmètre MVP (backlog)

- Module Paye (calculs, bulletins, cotisations, primes).
- Stockage de documents scannés.
- Congés, absences, arrêts maladie.
- Avancements, promotions, mutations (historique carrière étendu).
- Éditions / exports avancés.
- UI complète Affectation + organigramme.
- Installateur client WinForms.

---

## 7. Exigences non-fonctionnelles

- Confidentialité / RGPD : données enfants et NIR protégées ; audit.
- Ergonomie : navigation par onglets / sous-onglets.
- Intégrité : cohérence des dates de contrat.
- Évolutivité : tables paye / documents ajoutables sans refonte.

---

## 8. Livrables MVP

| Livrable | Contenu |
|----------|---------|
| CDC v1.0 | Ce document |
| Scripts MySQL | `database/rastre.sql`, `database/seed.sql` |
| API PHP | Endpoints auth, collaborateurs, enfants, contrats, types |
| Client WinForms | Liste + fiche dossier (Identité + Contrat) |
| Doc technique | `docs/API.md` |

---

## 9. Décisions clôturées (ex-points ouverts)

1. **Champs Identité** — liste §5.1 (définitive pour MVP).
2. **Titulaires** — sous-onglet Contrat masqué ; pas d’onglet titularisation en MVP.
3. **Types de contrat** — table de référence paramétrable.
4. **Entités** — hiérarchie `parent_id` ; UI reportée v1.1.
5. **Contrat ↔ Fonction** — 1-N historisé.
6. **Droits** — rôles `admin`, `rh_carriere`, `lecture`, `paye` (stub).
7. **Paye** — hors MVP.
8. **Contraintes techniques** — PHP 8.1+, MySQL 8 (XAMPP), WinForms .NET 8, API REST JSON.
