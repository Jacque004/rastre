-- Données de référence / démo RASTRE
-- Importer après rastre.sql (la base "rastre" doit déjà exister).

USE `rastre`;

-- Situations familiales
INSERT INTO situation_familiale (code, libelle) VALUES
  ('celibataire', 'Célibataire'),
  ('marie', 'Marié(e)'),
  ('pacse', 'Pacsé(e)'),
  ('divorce', 'Divorcé(e)'),
  ('veuf', 'Veuf(ve)'),
  ('concubinage', 'Concubinage');

-- Types de contrat
INSERT INTO type_contrat (code, libelle) VALUES
  ('besoin_service', 'Besoin de service'),
  ('cdd', 'CDD'),
  ('vacation', 'Vacation'),
  ('cdi', 'CDI'),
  ('stage', 'Stage'),
  ('autre', 'Autre');

-- Organigramme minimal
INSERT INTO entite (id, parent_id, code, libelle) VALUES
  (1, NULL, 'DG', 'Direction générale'),
  (2, 1, 'DRH', 'Direction des ressources humaines'),
  (3, 1, 'DFIN', 'Direction financière'),
  (4, 2, 'SERV_CARR', 'Service carrière');

-- Comptes démo — mot de passe : admin123
INSERT INTO utilisateur (login, mot_de_passe, nom, prenom, role, actif) VALUES
  ('admin', '$2y$10$81qDVtqkPiTV/Xb1DzMgAOlnc5aet2SJ.utdg3W6c6Fqvz.e1TvGa', 'Administrateur', 'Système', 'admin', 1),
  ('rh', '$2y$10$81qDVtqkPiTV/Xb1DzMgAOlnc5aet2SJ.utdg3W6c6Fqvz.e1TvGa', 'Dupont', 'Marie', 'rh_carriere', 1),
  ('lecteur', '$2y$10$81qDVtqkPiTV/Xb1DzMgAOlnc5aet2SJ.utdg3W6c6Fqvz.e1TvGa', 'Martin', 'Paul', 'lecture', 1);

-- Collaborateur démo (contractuel)
INSERT INTO collaborateur (
  matricule, statut_agent, nom, prenom, date_naissance, lieu_naissance, sexe,
  situation_familiale_id, adresse_ligne1, code_postal, ville, telephone, email
) VALUES (
  'MAT-2026-001', 'contractuel', 'Bernard', 'Alice', '1990-05-12', 'Lyon', 'F',
  2, '12 rue de la République', '69002', 'Lyon', '0612345678', 'alice.bernard@example.org'
);

INSERT INTO enfant (collaborateur_id, nom, prenom, date_naissance) VALUES
  (1, 'Bernard', 'Léo', '2018-03-21');

INSERT INTO contrat (collaborateur_id, type_contrat_id, date_debut, date_fin, reference, courant) VALUES
  (1, 2, '2025-09-01', '2026-08-31', 'CDD-2025-0142', 1);

INSERT INTO fonction (contrat_id, intitule, date_debut, date_fin) VALUES
  (1, 'Gestionnaire administratif', '2025-09-01', NULL);

INSERT INTO affectation (collaborateur_id, entite_id, date_effet) VALUES
  (1, 4, '2025-09-01');
