/* Migration v1.1 Notes RH + Documents
   Selectionner la base rastre puis Importer.
   #1050 = tables deja presentes, OK. */

CREATE TABLE IF NOT EXISTS note_rh (
  id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  collaborateur_id INT UNSIGNED NOT NULL,
  utilisateur_id INT UNSIGNED NULL,
  contenu TEXT NOT NULL,
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at DATETIME NULL ON UPDATE CURRENT_TIMESTAMP,
  CONSTRAINT fk_note_collab FOREIGN KEY (collaborateur_id) REFERENCES collaborateur(id) ON DELETE CASCADE,
  CONSTRAINT fk_note_user FOREIGN KEY (utilisateur_id) REFERENCES utilisateur(id) ON DELETE SET NULL,
  KEY idx_note_collab (collaborateur_id, created_at)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS document (
  id INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  collaborateur_id INT UNSIGNED NOT NULL,
  type_doc VARCHAR(60) NOT NULL DEFAULT 'autre',
  nom_original VARCHAR(255) NOT NULL,
  nom_stockage VARCHAR(255) NOT NULL,
  mime_type VARCHAR(120) NULL,
  taille INT UNSIGNED NOT NULL DEFAULT 0,
  uploaded_by INT UNSIGNED NULL,
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_doc_collab FOREIGN KEY (collaborateur_id) REFERENCES collaborateur(id) ON DELETE CASCADE,
  CONSTRAINT fk_doc_user FOREIGN KEY (uploaded_by) REFERENCES utilisateur(id) ON DELETE SET NULL,
  KEY idx_doc_collab (collaborateur_id, created_at)
) ENGINE=InnoDB;
