/* Migration v1.2 — Échéancier tâches RH
   Sélectionner la base rastre puis Importer.
   #1050 = table déjà présente, OK. */

CREATE TABLE IF NOT EXISTS tache_rh (
  id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  collaborateur_id INT UNSIGNED NULL,
  titre VARCHAR(200) NOT NULL,
  description TEXT NULL,
  type_tache VARCHAR(40) NOT NULL DEFAULT 'autre',
  echeance DATE NOT NULL,
  statut VARCHAR(20) NOT NULL DEFAULT 'ouverte',
  assigne_a INT UNSIGNED NULL,
  created_by INT UNSIGNED NULL,
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at DATETIME NULL ON UPDATE CURRENT_TIMESTAMP,
  CONSTRAINT fk_tache_collab FOREIGN KEY (collaborateur_id) REFERENCES collaborateur(id) ON DELETE CASCADE,
  CONSTRAINT fk_tache_assigne FOREIGN KEY (assigne_a) REFERENCES utilisateur(id) ON DELETE SET NULL,
  CONSTRAINT fk_tache_auteur FOREIGN KEY (created_by) REFERENCES utilisateur(id) ON DELETE SET NULL,
  KEY idx_tache_echeance (statut, echeance),
  KEY idx_tache_collab (collaborateur_id, echeance)
) ENGINE=InnoDB;
