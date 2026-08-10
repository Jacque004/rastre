-- RASTRE — Schéma MySQL MVP (Identité + Contrat)
-- Charset utf8mb4 | MySQL 8 / MariaDB
--
-- Prérequis : la base "rastre" doit déjà exister
-- (phpMyAdmin → Nouvelle base de données → rastre / utf8mb4_unicode_ci).
-- Puis importer ce fichier, puis seed.sql.

USE `rastre`;

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 0;

DROP TABLE IF EXISTS document;
DROP TABLE IF EXISTS note_rh;
DROP TABLE IF EXISTS audit_log;
DROP TABLE IF EXISTS api_token;
DROP TABLE IF EXISTS fonction;
DROP TABLE IF EXISTS contrat;
DROP TABLE IF EXISTS type_contrat;
DROP TABLE IF EXISTS affectation;
DROP TABLE IF EXISTS entite;
DROP TABLE IF EXISTS enfant;
DROP TABLE IF EXISTS collaborateur;
DROP TABLE IF EXISTS situation_familiale;
DROP TABLE IF EXISTS utilisateur;

SET FOREIGN_KEY_CHECKS = 1;

-- ---------------------------------------------------------------------------
-- Référentiels & sécurité
-- ---------------------------------------------------------------------------

CREATE TABLE utilisateur (
  id              INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  login           VARCHAR(80)  NOT NULL UNIQUE,
  mot_de_passe    VARCHAR(255) NOT NULL,
  nom             VARCHAR(100) NOT NULL,
  prenom          VARCHAR(100) NOT NULL,
  role            ENUM('admin','rh_carriere','lecture','paye') NOT NULL DEFAULT 'lecture',
  actif           TINYINT(1)   NOT NULL DEFAULT 1,
  created_at      DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      DATETIME     NULL ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB;

CREATE TABLE api_token (
  id              INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  utilisateur_id  INT UNSIGNED NOT NULL,
  token           CHAR(64)     NOT NULL UNIQUE,
  expires_at      DATETIME     NOT NULL,
  created_at      DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_token_user FOREIGN KEY (utilisateur_id) REFERENCES utilisateur(id) ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE situation_familiale (
  id     TINYINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  code   VARCHAR(40)  NOT NULL UNIQUE,
  libelle VARCHAR(100) NOT NULL,
  actif  TINYINT(1)   NOT NULL DEFAULT 1
) ENGINE=InnoDB;

CREATE TABLE type_contrat (
  id      SMALLINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  code    VARCHAR(40)  NOT NULL UNIQUE,
  libelle VARCHAR(120) NOT NULL,
  actif   TINYINT(1)   NOT NULL DEFAULT 1
) ENGINE=InnoDB;

CREATE TABLE entite (
  id         INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  parent_id  INT UNSIGNED NULL,
  code       VARCHAR(40)  NOT NULL UNIQUE,
  libelle    VARCHAR(200) NOT NULL,
  actif      TINYINT(1)   NOT NULL DEFAULT 1,
  CONSTRAINT fk_entite_parent FOREIGN KEY (parent_id) REFERENCES entite(id) ON DELETE SET NULL
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------------
-- Collaborateur / Identité
-- ---------------------------------------------------------------------------

CREATE TABLE collaborateur (
  id                      INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  matricule               VARCHAR(40)  NOT NULL UNIQUE,
  statut_agent            ENUM('contractuel','titulaire','autre') NOT NULL DEFAULT 'contractuel',
  nom                     VARCHAR(100) NOT NULL,
  nom_usage               VARCHAR(100) NULL,
  prenom                  VARCHAR(100) NOT NULL,
  date_naissance          DATE         NOT NULL,
  lieu_naissance          VARCHAR(150) NOT NULL,
  dept_pays_naissance     VARCHAR(100) NULL,
  sexe                    ENUM('M','F','X') NOT NULL,
  situation_familiale_id  TINYINT UNSIGNED NULL,
  nir                     VARCHAR(15)  NULL,
  adresse_ligne1          VARCHAR(200) NOT NULL,
  adresse_ligne2          VARCHAR(200) NULL,
  code_postal              VARCHAR(20)  NOT NULL,
  ville                   VARCHAR(120) NOT NULL,
  pays                    VARCHAR(100) NOT NULL DEFAULT 'France',
  telephone               VARCHAR(40)  NULL,
  email                   VARCHAR(180) NULL,
  piece_identite_type     VARCHAR(60)  NULL,
  piece_identite_numero   VARCHAR(80)  NULL,
  created_at              DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at              DATETIME     NULL ON UPDATE CURRENT_TIMESTAMP,
  CONSTRAINT fk_collab_sitfam FOREIGN KEY (situation_familiale_id) REFERENCES situation_familiale(id) ON DELETE SET NULL,
  CONSTRAINT chk_nir_len CHECK (nir IS NULL OR CHAR_LENGTH(nir) BETWEEN 13 AND 15)
) ENGINE=InnoDB;

CREATE TABLE enfant (
  id                INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  collaborateur_id  INT UNSIGNED NOT NULL,
  nom               VARCHAR(100) NOT NULL,
  prenom            VARCHAR(100) NOT NULL,
  date_naissance    DATE         NOT NULL,
  lien_parente      VARCHAR(60)  NOT NULL DEFAULT 'enfant',
  created_at        DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_enfant_collab FOREIGN KEY (collaborateur_id) REFERENCES collaborateur(id) ON DELETE CASCADE
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------------
-- Carrière : contrat, fonction, affectation
-- ---------------------------------------------------------------------------

CREATE TABLE contrat (
  id                INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  collaborateur_id  INT UNSIGNED NOT NULL,
  type_contrat_id   SMALLINT UNSIGNED NOT NULL,
  date_debut        DATE         NOT NULL,
  date_fin          DATE         NULL,
  reference         VARCHAR(80)  NULL,
  observations      TEXT         NULL,
  courant           TINYINT(1)   NOT NULL DEFAULT 1,
  created_at        DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at        DATETIME     NULL ON UPDATE CURRENT_TIMESTAMP,
  CONSTRAINT fk_contrat_collab FOREIGN KEY (collaborateur_id) REFERENCES collaborateur(id) ON DELETE CASCADE,
  CONSTRAINT fk_contrat_type FOREIGN KEY (type_contrat_id) REFERENCES type_contrat(id),
  CONSTRAINT chk_contrat_dates CHECK (date_fin IS NULL OR date_fin >= date_debut)
) ENGINE=InnoDB;

CREATE TABLE fonction (
  id           INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  contrat_id   INT UNSIGNED NOT NULL,
  intitule     VARCHAR(200) NOT NULL,
  date_debut   DATE         NOT NULL,
  date_fin     DATE         NULL,
  created_at   DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_fonction_contrat FOREIGN KEY (contrat_id) REFERENCES contrat(id) ON DELETE CASCADE,
  CONSTRAINT chk_fonction_dates CHECK (date_fin IS NULL OR date_fin >= date_debut)
) ENGINE=InnoDB;

CREATE TABLE affectation (
  id                INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  collaborateur_id  INT UNSIGNED NOT NULL,
  entite_id         INT UNSIGNED NOT NULL,
  date_effet        DATE         NOT NULL,
  date_fin          DATE         NULL,
  created_at        DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_aff_collab FOREIGN KEY (collaborateur_id) REFERENCES collaborateur(id) ON DELETE CASCADE,
  CONSTRAINT fk_aff_entite FOREIGN KEY (entite_id) REFERENCES entite(id),
  CONSTRAINT chk_aff_dates CHECK (date_fin IS NULL OR date_fin >= date_effet)
) ENGINE=InnoDB;

CREATE TABLE audit_log (
  id                BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  utilisateur_id    INT UNSIGNED NULL,
  action            VARCHAR(40)  NOT NULL,
  entite_type       VARCHAR(60)  NOT NULL,
  entite_id         INT UNSIGNED NULL,
  detail            JSON         NULL,
  ip                VARCHAR(45)  NULL,
  created_at        DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_audit_user FOREIGN KEY (utilisateur_id) REFERENCES utilisateur(id) ON DELETE SET NULL
) ENGINE=InnoDB;

CREATE TABLE note_rh (
  id                INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  collaborateur_id  INT UNSIGNED NOT NULL,
  utilisateur_id    INT UNSIGNED NULL,
  contenu           TEXT         NOT NULL,
  created_at        DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at        DATETIME     NULL ON UPDATE CURRENT_TIMESTAMP,
  CONSTRAINT fk_note_collab FOREIGN KEY (collaborateur_id) REFERENCES collaborateur(id) ON DELETE CASCADE,
  CONSTRAINT fk_note_user FOREIGN KEY (utilisateur_id) REFERENCES utilisateur(id) ON DELETE SET NULL
) ENGINE=InnoDB;

CREATE TABLE document (
  id                INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  collaborateur_id  INT UNSIGNED NOT NULL,
  type_doc          VARCHAR(60)  NOT NULL DEFAULT 'autre',
  nom_original      VARCHAR(255) NOT NULL,
  nom_stockage      VARCHAR(255) NOT NULL,
  mime_type         VARCHAR(120) NULL,
  taille            INT UNSIGNED NOT NULL DEFAULT 0,
  uploaded_by       INT UNSIGNED NULL,
  created_at        DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_doc_collab FOREIGN KEY (collaborateur_id) REFERENCES collaborateur(id) ON DELETE CASCADE,
  CONSTRAINT fk_doc_user FOREIGN KEY (uploaded_by) REFERENCES utilisateur(id) ON DELETE SET NULL
) ENGINE=InnoDB;

CREATE TABLE tache_rh (
  id                INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  collaborateur_id  INT UNSIGNED NULL,
  titre             VARCHAR(200) NOT NULL,
  description       TEXT         NULL,
  type_tache        VARCHAR(40)  NOT NULL DEFAULT 'autre',
  echeance          DATE         NOT NULL,
  statut            VARCHAR(20)  NOT NULL DEFAULT 'ouverte',
  assigne_a         INT UNSIGNED NULL,
  created_by        INT UNSIGNED NULL,
  created_at        DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at        DATETIME     NULL ON UPDATE CURRENT_TIMESTAMP,
  CONSTRAINT fk_tache_collab FOREIGN KEY (collaborateur_id) REFERENCES collaborateur(id) ON DELETE CASCADE,
  CONSTRAINT fk_tache_assigne FOREIGN KEY (assigne_a) REFERENCES utilisateur(id) ON DELETE SET NULL,
  CONSTRAINT fk_tache_auteur FOREIGN KEY (created_by) REFERENCES utilisateur(id) ON DELETE SET NULL
) ENGINE=InnoDB;

CREATE INDEX idx_collab_nom ON collaborateur (nom, prenom);
CREATE INDEX idx_contrat_collab ON contrat (collaborateur_id, date_debut);
CREATE INDEX idx_enfant_collab ON enfant (collaborateur_id);
CREATE INDEX idx_audit_created ON audit_log (created_at);
CREATE INDEX idx_note_collab ON note_rh (collaborateur_id, created_at);
CREATE INDEX idx_doc_collab ON document (collaborateur_id, created_at);
CREATE INDEX idx_tache_echeance ON tache_rh (statut, echeance);
CREATE INDEX idx_tache_collab ON tache_rh (collaborateur_id, echeance);
