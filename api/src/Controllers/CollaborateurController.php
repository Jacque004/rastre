<?php

declare(strict_types=1);

namespace Rastre\Controllers;

use PDO;
use Rastre\Audit;
use Rastre\Auth;
use Rastre\Request;
use Rastre\Response;

final class CollaborateurController
{
    private const IDENTITY_FIELDS = [
        'matricule', 'statut_agent', 'nom', 'nom_usage', 'prenom',
        'date_naissance', 'lieu_naissance', 'dept_pays_naissance', 'sexe',
        'situation_familiale_id', 'nir', 'adresse_ligne1', 'adresse_ligne2',
        'code_postal', 'ville', 'pays', 'telephone', 'email',
        'piece_identite_type', 'piece_identite_numero',
    ];

    public function __construct(private PDO $pdo)
    {
    }

    public function list(array $user): void
    {
        [$sql, $params] = $this->buildListQuery(false);
        $stmt = $this->pdo->prepare($sql);
        $stmt->execute($params);
        Response::json(['data' => $stmt->fetchAll()]);
    }

    public function export(array $user): void
    {
        [$sql, $params] = $this->buildListQuery(true);
        $stmt = $this->pdo->prepare($sql);
        $stmt->execute($params);
        $rows = $stmt->fetchAll();

        $out = fopen('php://temp', 'r+');
        if ($out === false) {
            Response::json(['error' => 'Export impossible'], 500);
        }

        fputcsv($out, [
            'Matricule', 'Nom', 'Prenom', 'Statut', 'Ville', 'Email',
            'Type contrat', 'Debut contrat', 'Fin contrat', 'Entite',
        ], ';');

        foreach ($rows as $r) {
            fputcsv($out, [
                $r['matricule'] ?? '',
                $r['nom'] ?? '',
                $r['prenom'] ?? '',
                $r['statut_agent'] ?? '',
                $r['ville'] ?? '',
                $r['email'] ?? '',
                $r['type_contrat'] ?? '',
                $r['contrat_date_debut'] ?? '',
                $r['contrat_date_fin'] ?? '',
                $r['entite'] ?? '',
            ], ';');
        }

        rewind($out);
        $csv = stream_get_contents($out) ?: '';
        fclose($out);

        $filename = 'rastre_collaborateurs_' . date('Ymd_His') . '.csv';
        Audit::log($this->pdo, (int)$user['id'], 'export', 'collaborateur', null, ['count' => count($rows)]);
        Response::csv($filename, $csv);
    }

    /** @return array{0:string,1:array<string,mixed>} */
    private function buildListQuery(bool $forExport): array
    {
        $q = trim((string)($_GET['q'] ?? ''));
        $statut = trim((string)($_GET['statut_agent'] ?? ''));
        $typeContratId = (int)($_GET['type_contrat_id'] ?? 0);
        $entiteId = (int)($_GET['entite_id'] ?? 0);
        $expireJours = (int)($_GET['expire_jours'] ?? 0);

        $sql = 'SELECT c.id, c.matricule, c.statut_agent, c.nom, c.prenom, c.date_naissance, c.ville, c.email,
                       ct.date_debut AS contrat_date_debut,
                       ct.date_fin AS contrat_date_fin,
                       tc.libelle AS type_contrat,
                       e.libelle AS entite,
                       e.id AS entite_id,
                       CASE
                         WHEN ct.date_fin IS NULL THEN NULL
                         ELSE DATEDIFF(ct.date_fin, CURDATE())
                       END AS jours_restants
                FROM collaborateur c
                LEFT JOIN contrat ct ON ct.collaborateur_id = c.id AND ct.courant = 1
                LEFT JOIN type_contrat tc ON tc.id = ct.type_contrat_id
                LEFT JOIN affectation a ON a.collaborateur_id = c.id
                     AND a.date_fin IS NULL
                     AND a.date_effet = (
                         SELECT MAX(a2.date_effet) FROM affectation a2
                         WHERE a2.collaborateur_id = c.id AND a2.date_fin IS NULL
                     )
                LEFT JOIN entite e ON e.id = a.entite_id
                WHERE 1=1';

        $params = [];

        if ($q !== '') {
            $sql .= ' AND (c.matricule LIKE :q OR c.nom LIKE :q OR c.prenom LIKE :q)';
            $params['q'] = '%' . $q . '%';
        }
        if (in_array($statut, ['contractuel', 'titulaire', 'autre'], true)) {
            $sql .= ' AND c.statut_agent = :statut';
            $params['statut'] = $statut;
        }
        if ($typeContratId > 0) {
            $sql .= ' AND ct.type_contrat_id = :type_id';
            $params['type_id'] = $typeContratId;
        }
        if ($entiteId > 0) {
            $sql .= ' AND a.entite_id = :entite_id';
            $params['entite_id'] = $entiteId;
        }
        if ($expireJours > 0) {
            $sql .= ' AND ct.date_fin IS NOT NULL
                      AND ct.date_fin >= CURDATE()
                      AND ct.date_fin <= DATE_ADD(CURDATE(), INTERVAL :expire_jours DAY)';
            $params['expire_jours'] = min($expireJours, 365);
        }

        $sql .= ' ORDER BY c.nom, c.prenom';
        if (!$forExport) {
            $sql .= ' LIMIT 500';
        }

        return [$sql, $params];
    }

    public function get(array $user, int $id): void
    {
        $collab = $this->fetchCollaborateur($id);
        if (!$collab) {
            Response::json(['error' => 'Collaborateur introuvable'], 404);
        }

        $enfants = $this->pdo->prepare(
            'SELECT id, nom, prenom, date_naissance, lien_parente FROM enfant WHERE collaborateur_id = :id ORDER BY date_naissance'
        );
        $enfants->execute(['id' => $id]);

        Audit::log($this->pdo, (int)$user['id'], 'read', 'collaborateur', $id);

        Response::json([
            'data' => $collab,
            'enfants' => $enfants->fetchAll(),
            'completude' => \Rastre\Completude::forCollaborateur($this->pdo, $id),
        ]);
    }

    public function completude(array $user, int $id): void
    {
        if (!$this->fetchCollaborateur($id)) {
            Response::json(['error' => 'Collaborateur introuvable'], 404);
        }
        Response::json(['data' => \Rastre\Completude::forCollaborateur($this->pdo, $id)]);
    }

    public function create(array $user): void
    {
        Auth::requireWrite($user);
        $body = Request::jsonBody();
        $data = $this->validateIdentity($body, true);

        $fields = array_keys($data);
        $placeholders = array_map(fn($f) => ':' . $f, $fields);
        $sql = 'INSERT INTO collaborateur (' . implode(',', $fields) . ')
                VALUES (' . implode(',', $placeholders) . ')';
        $stmt = $this->pdo->prepare($sql);
        $stmt->execute($data);
        $id = (int)$this->pdo->lastInsertId();

        if (!empty($body['enfants']) && is_array($body['enfants'])) {
            $this->replaceEnfants($id, $body['enfants']);
        }

        Audit::log($this->pdo, (int)$user['id'], 'create', 'collaborateur', $id, ['matricule' => $data['matricule']]);
        $this->get($user, $id);
    }

    public function update(array $user, int $id): void
    {
        Auth::requireWrite($user);
        if (!$this->fetchCollaborateur($id)) {
            Response::json(['error' => 'Collaborateur introuvable'], 404);
        }

        $body = Request::jsonBody();
        $data = $this->validateIdentity($body, false);
        if ($data === []) {
            Response::json(['error' => 'Aucune donnée à mettre à jour'], 422);
        }

        $sets = [];
        foreach (array_keys($data) as $f) {
            $sets[] = "$f = :$f";
        }
        $data['id'] = $id;
        $sql = 'UPDATE collaborateur SET ' . implode(', ', $sets) . ' WHERE id = :id';
        $this->pdo->prepare($sql)->execute($data);

        if (array_key_exists('enfants', $body) && is_array($body['enfants'])) {
            $this->replaceEnfants($id, $body['enfants']);
        }

        Audit::log($this->pdo, (int)$user['id'], 'update', 'collaborateur', $id);
        $this->get($user, $id);
    }

    public function delete(array $user, int $id): void
    {
        Auth::requireWrite($user);
        if (!in_array($user['role'], ['admin'], true)) {
            Response::json(['error' => 'Suppression réservée à l\'administrateur'], 403);
        }
        $stmt = $this->pdo->prepare('DELETE FROM collaborateur WHERE id = :id');
        $stmt->execute(['id' => $id]);
        if ($stmt->rowCount() === 0) {
            Response::json(['error' => 'Collaborateur introuvable'], 404);
        }
        Audit::log($this->pdo, (int)$user['id'], 'delete', 'collaborateur', $id);
        Response::json(['ok' => true]);
    }

    private function fetchCollaborateur(int $id): ?array
    {
        $stmt = $this->pdo->prepare('SELECT * FROM collaborateur WHERE id = :id');
        $stmt->execute(['id' => $id]);
        $row = $stmt->fetch();
        return $row ?: null;
    }

    private function validateIdentity(array $body, bool $creating): array
    {
        $required = [
            'matricule', 'statut_agent', 'nom', 'prenom', 'date_naissance',
            'lieu_naissance', 'sexe', 'adresse_ligne1', 'code_postal', 'ville',
        ];

        if ($creating) {
            foreach ($required as $field) {
                if (!isset($body[$field]) || trim((string)$body[$field]) === '') {
                    Response::json(['error' => "Champ obligatoire manquant : $field"], 422);
                }
            }
        }

        $data = [];
        foreach (self::IDENTITY_FIELDS as $field) {
            if (!array_key_exists($field, $body)) {
                continue;
            }
            $value = $body[$field];
            if ($value === '' || $value === null) {
                $data[$field] = in_array($field, $required, true) && $creating ? $value : null;
                if ($field === 'pays' && ($value === '' || $value === null)) {
                    $data[$field] = 'France';
                }
                continue;
            }
            $data[$field] = is_string($value) ? trim($value) : $value;
        }

        if (isset($data['statut_agent']) && !in_array($data['statut_agent'], ['contractuel', 'titulaire', 'autre'], true)) {
            Response::json(['error' => 'statut_agent invalide'], 422);
        }
        if (isset($data['sexe']) && !in_array($data['sexe'], ['M', 'F', 'X'], true)) {
            Response::json(['error' => 'sexe invalide'], 422);
        }
        if (isset($data['nir']) && $data['nir'] !== null) {
            $nir = preg_replace('/\s+/', '', (string)$data['nir']);
            if (strlen($nir) < 13 || strlen($nir) > 15) {
                Response::json(['error' => 'NIR invalide (13 à 15 caractères)'], 422);
            }
            $data['nir'] = $nir;
        }
        if (array_key_exists('situation_familiale_id', $data)) {
            $data['situation_familiale_id'] = $data['situation_familiale_id'] === null
                ? null
                : (int)$data['situation_familiale_id'];
        }

        return $data;
    }

    private function replaceEnfants(int $collaborateurId, array $enfants): void
    {
        $this->pdo->prepare('DELETE FROM enfant WHERE collaborateur_id = :id')
            ->execute(['id' => $collaborateurId]);

        $ins = $this->pdo->prepare(
            'INSERT INTO enfant (collaborateur_id, nom, prenom, date_naissance, lien_parente)
             VALUES (:cid, :nom, :prenom, :dn, :lien)'
        );

        foreach ($enfants as $enfant) {
            $nom = trim((string)($enfant['nom'] ?? ''));
            $prenom = trim((string)($enfant['prenom'] ?? ''));
            $dn = (string)($enfant['date_naissance'] ?? '');
            if ($nom === '' || $prenom === '' || $dn === '') {
                Response::json(['error' => 'Enfant invalide (nom, prénom, date de naissance requis)'], 422);
            }
            $ins->execute([
                'cid' => $collaborateurId,
                'nom' => $nom,
                'prenom' => $prenom,
                'dn' => $dn,
                'lien' => trim((string)($enfant['lien_parente'] ?? 'enfant')) ?: 'enfant',
            ]);
        }
    }
}
