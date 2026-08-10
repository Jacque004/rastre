<?php

declare(strict_types=1);

namespace Rastre\Controllers;

use PDO;
use Rastre\Audit;
use Rastre\Auth;
use Rastre\Request;
use Rastre\Response;

final class TacheController
{
    private const TYPES = ['renouvellement', 'visite', 'essai', 'dossier', 'autre'];
    private const STATUTS = ['ouverte', 'faite', 'annulee'];

    public function __construct(private PDO $pdo)
    {
    }

    public function list(array $user): void
    {
        $statut = $_GET['statut'] ?? 'ouverte';
        $from = $_GET['from'] ?? null;
        $to = $_GET['to'] ?? null;
        $assigne = isset($_GET['assigne_a']) ? (int)$_GET['assigne_a'] : null;
        $collab = isset($_GET['collaborateur_id']) ? (int)$_GET['collaborateur_id'] : null;

        $sql = 'SELECT t.*, c.matricule, c.nom, c.prenom,
                       ua.nom AS assigne_nom, ua.prenom AS assigne_prenom, ua.login AS assigne_login,
                       DATEDIFF(t.echeance, CURDATE()) AS jours_restants
                FROM tache_rh t
                LEFT JOIN collaborateur c ON c.id = t.collaborateur_id
                LEFT JOIN utilisateur ua ON ua.id = t.assigne_a
                WHERE 1=1';
        $params = [];

        if ($statut !== 'tous' && $statut !== '') {
            $sql .= ' AND t.statut = :statut';
            $params['statut'] = $statut;
        }
        if ($from) {
            $sql .= ' AND t.echeance >= :from';
            $params['from'] = $from;
        }
        if ($to) {
            $sql .= ' AND t.echeance <= :to';
            $params['to'] = $to;
        }
        if ($assigne) {
            $sql .= ' AND t.assigne_a = :assigne';
            $params['assigne'] = $assigne;
        }
        if ($collab) {
            $sql .= ' AND t.collaborateur_id = :cid';
            $params['cid'] = $collab;
        }

        $sql .= ' ORDER BY CASE t.statut WHEN \'ouverte\' THEN 0 WHEN \'faite\' THEN 1 ELSE 2 END,
                         t.echeance ASC, t.id DESC
                  LIMIT 500';

        $stmt = $this->pdo->prepare($sql);
        $stmt->execute($params);
        Response::json(['data' => $stmt->fetchAll()]);
    }

    public function create(array $user): void
    {
        Auth::requireWrite($user);
        $body = Request::jsonBody();
        $titre = trim((string)($body['titre'] ?? ''));
        $echeance = trim((string)($body['echeance'] ?? ''));
        if ($titre === '' || $echeance === '') {
            Response::json(['error' => 'Titre et échéance obligatoires'], 422);
        }

        $type = (string)($body['type_tache'] ?? 'autre');
        if (!in_array($type, self::TYPES, true)) {
            $type = 'autre';
        }

        $cid = isset($body['collaborateur_id']) && $body['collaborateur_id'] !== null && $body['collaborateur_id'] !== ''
            ? (int)$body['collaborateur_id']
            : null;
        if ($cid !== null) {
            $this->assertCollaborateur($cid);
        }

        $assigne = isset($body['assigne_a']) && $body['assigne_a'] !== null && $body['assigne_a'] !== ''
            ? (int)$body['assigne_a']
            : (int)$user['id'];

        $stmt = $this->pdo->prepare(
            'INSERT INTO tache_rh
             (collaborateur_id, titre, description, type_tache, echeance, statut, assigne_a, created_by)
             VALUES (:cid, :titre, :desc, :type, :ech, \'ouverte\', :assigne, :by)'
        );
        $stmt->execute([
            'cid' => $cid,
            'titre' => $titre,
            'desc' => trim((string)($body['description'] ?? '')) ?: null,
            'type' => $type,
            'ech' => $echeance,
            'assigne' => $assigne ?: null,
            'by' => (int)$user['id'],
        ]);
        $id = (int)$this->pdo->lastInsertId();
        Audit::log($this->pdo, (int)$user['id'], 'create', 'tache_rh', $id);
        $this->get($user, $id);
    }

    public function get(array $user, int $id): void
    {
        $row = $this->fetch($id);
        if (!$row) {
            Response::json(['error' => 'Tâche introuvable'], 404);
        }
        Response::json(['data' => $row]);
    }

    public function update(array $user, int $id): void
    {
        Auth::requireWrite($user);
        $existing = $this->fetch($id);
        if (!$existing) {
            Response::json(['error' => 'Tâche introuvable'], 404);
        }

        $body = Request::jsonBody();
        $titre = array_key_exists('titre', $body) ? trim((string)$body['titre']) : (string)$existing['titre'];
        $echeance = array_key_exists('echeance', $body) ? trim((string)$body['echeance']) : (string)$existing['echeance'];
        if ($titre === '' || $echeance === '') {
            Response::json(['error' => 'Titre et échéance obligatoires'], 422);
        }

        $type = array_key_exists('type_tache', $body) ? (string)$body['type_tache'] : (string)$existing['type_tache'];
        if (!in_array($type, self::TYPES, true)) {
            $type = 'autre';
        }

        $statut = array_key_exists('statut', $body) ? (string)$body['statut'] : (string)$existing['statut'];
        if (!in_array($statut, self::STATUTS, true)) {
            $statut = 'ouverte';
        }

        $cid = $existing['collaborateur_id'];
        if (array_key_exists('collaborateur_id', $body)) {
            $cid = $body['collaborateur_id'] !== null && $body['collaborateur_id'] !== ''
                ? (int)$body['collaborateur_id']
                : null;
            if ($cid !== null) {
                $this->assertCollaborateur($cid);
            }
        }

        $assigne = $existing['assigne_a'];
        if (array_key_exists('assigne_a', $body)) {
            $assigne = $body['assigne_a'] !== null && $body['assigne_a'] !== ''
                ? (int)$body['assigne_a']
                : null;
        }

        $desc = array_key_exists('description', $body)
            ? (trim((string)$body['description']) ?: null)
            : $existing['description'];

        $this->pdo->prepare(
            'UPDATE tache_rh
             SET collaborateur_id = :cid, titre = :titre, description = :desc,
                 type_tache = :type, echeance = :ech, statut = :statut, assigne_a = :assigne
             WHERE id = :id'
        )->execute([
            'cid' => $cid,
            'titre' => $titre,
            'desc' => $desc,
            'type' => $type,
            'ech' => $echeance,
            'statut' => $statut,
            'assigne' => $assigne,
            'id' => $id,
        ]);
        Audit::log($this->pdo, (int)$user['id'], 'update', 'tache_rh', $id, ['statut' => $statut]);
        $this->get($user, $id);
    }

    public function delete(array $user, int $id): void
    {
        Auth::requireWrite($user);
        $existing = $this->fetch($id);
        if (!$existing) {
            Response::json(['error' => 'Tâche introuvable'], 404);
        }
        $this->pdo->prepare('DELETE FROM tache_rh WHERE id = :id')->execute(['id' => $id]);
        Audit::log($this->pdo, (int)$user['id'], 'delete', 'tache_rh', $id);
        Response::json(['ok' => true]);
    }

    /** @return array<string,mixed>|false */
    private function fetch(int $id): array|false
    {
        $stmt = $this->pdo->prepare(
            'SELECT t.*, c.matricule, c.nom, c.prenom,
                    ua.nom AS assigne_nom, ua.prenom AS assigne_prenom, ua.login AS assigne_login,
                    DATEDIFF(t.echeance, CURDATE()) AS jours_restants
             FROM tache_rh t
             LEFT JOIN collaborateur c ON c.id = t.collaborateur_id
             LEFT JOIN utilisateur ua ON ua.id = t.assigne_a
             WHERE t.id = :id'
        );
        $stmt->execute(['id' => $id]);
        return $stmt->fetch();
    }

    private function assertCollaborateur(int $id): void
    {
        $stmt = $this->pdo->prepare('SELECT id FROM collaborateur WHERE id = :id');
        $stmt->execute(['id' => $id]);
        if (!$stmt->fetch()) {
            Response::json(['error' => 'Collaborateur introuvable'], 404);
        }
    }
}
