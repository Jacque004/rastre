<?php

declare(strict_types=1);

namespace Rastre\Controllers;

use PDO;
use Rastre\Audit;
use Rastre\Auth;
use Rastre\Request;
use Rastre\Response;

final class AffectationController
{
    public function __construct(private PDO $pdo)
    {
    }

    public function listByCollaborateur(array $user, int $collaborateurId): void
    {
        $this->assertCollaborateur($collaborateurId);
        $stmt = $this->pdo->prepare(
            'SELECT a.*, e.code AS entite_code, e.libelle AS entite_libelle
             FROM affectation a
             INNER JOIN entite e ON e.id = a.entite_id
             WHERE a.collaborateur_id = :id
             ORDER BY a.date_effet DESC'
        );
        $stmt->execute(['id' => $collaborateurId]);
        Response::json(['data' => $stmt->fetchAll()]);
    }

    public function create(array $user, int $collaborateurId): void
    {
        Auth::requireWrite($user);
        $this->assertCollaborateur($collaborateurId);
        $body = Request::jsonBody();
        $data = $this->validate($body, true);

        if (!empty($body['cloturer_precedente'])) {
            $this->cloturerPrecedente($collaborateurId, $data['date_effet']);
        }

        $stmt = $this->pdo->prepare(
            'INSERT INTO affectation (collaborateur_id, entite_id, date_effet, date_fin)
             VALUES (:cid, :eid, :debut, :fin)'
        );
        $stmt->execute([
            'cid' => $collaborateurId,
            'eid' => $data['entite_id'],
            'debut' => $data['date_effet'],
            'fin' => $data['date_fin'],
        ]);
        $id = (int)$this->pdo->lastInsertId();
        Audit::log($this->pdo, (int)$user['id'], 'create', 'affectation', $id);
        $this->get($user, $id);
    }

    public function get(array $user, int $id): void
    {
        $stmt = $this->pdo->prepare(
            'SELECT a.*, e.code AS entite_code, e.libelle AS entite_libelle
             FROM affectation a
             INNER JOIN entite e ON e.id = a.entite_id
             WHERE a.id = :id'
        );
        $stmt->execute(['id' => $id]);
        $row = $stmt->fetch();
        if (!$row) {
            Response::json(['error' => 'Affectation introuvable'], 404);
        }
        Response::json(['data' => $row]);
    }

    public function update(array $user, int $id): void
    {
        Auth::requireWrite($user);
        $existing = $this->pdo->prepare('SELECT id FROM affectation WHERE id = :id');
        $existing->execute(['id' => $id]);
        if (!$existing->fetch()) {
            Response::json(['error' => 'Affectation introuvable'], 404);
        }

        $body = Request::jsonBody();
        $data = $this->validate($body, false);
        if ($data === []) {
            Response::json(['error' => 'Aucune donnée à mettre à jour'], 422);
        }

        $sets = [];
        foreach (array_keys($data) as $f) {
            $sets[] = "$f = :$f";
        }
        $data['id'] = $id;
        $this->pdo->prepare('UPDATE affectation SET ' . implode(', ', $sets) . ' WHERE id = :id')
            ->execute($data);

        Audit::log($this->pdo, (int)$user['id'], 'update', 'affectation', $id);
        $this->get($user, $id);
    }

    public function delete(array $user, int $id): void
    {
        Auth::requireWrite($user);
        $stmt = $this->pdo->prepare('DELETE FROM affectation WHERE id = :id');
        $stmt->execute(['id' => $id]);
        if ($stmt->rowCount() === 0) {
            Response::json(['error' => 'Affectation introuvable'], 404);
        }
        Audit::log($this->pdo, (int)$user['id'], 'delete', 'affectation', $id);
        Response::json(['ok' => true]);
    }

    private function assertCollaborateur(int $id): void
    {
        $stmt = $this->pdo->prepare('SELECT id FROM collaborateur WHERE id = :id');
        $stmt->execute(['id' => $id]);
        if (!$stmt->fetch()) {
            Response::json(['error' => 'Collaborateur introuvable'], 404);
        }
    }

    private function cloturerPrecedente(int $collaborateurId, string $dateEffet): void
    {
        $fin = (new \DateTimeImmutable($dateEffet))->modify('-1 day')->format('Y-m-d');
        $this->pdo->prepare(
            'UPDATE affectation
             SET date_fin = :fin
             WHERE collaborateur_id = :cid
               AND date_fin IS NULL
               AND date_effet < :effet'
        )->execute([
            'fin' => $fin,
            'cid' => $collaborateurId,
            'effet' => $dateEffet,
        ]);
    }

    private function validate(array $body, bool $creating): array
    {
        if ($creating) {
            foreach (['entite_id', 'date_effet'] as $field) {
                if (!isset($body[$field]) || $body[$field] === '') {
                    Response::json(['error' => "Champ obligatoire manquant : $field"], 422);
                }
            }
        }

        $data = [];
        foreach (['entite_id', 'date_effet', 'date_fin'] as $field) {
            if (!array_key_exists($field, $body)) {
                continue;
            }
            $value = $body[$field];
            if ($field === 'entite_id') {
                $data[$field] = (int)$value;
            } else {
                $data[$field] = ($value === '' || $value === null) ? null : (string)$value;
            }
        }

        $debut = $data['date_effet'] ?? null;
        $fin = $data['date_fin'] ?? null;
        if ($debut && $fin && $fin < $debut) {
            Response::json(['error' => 'La date de fin doit être postérieure ou égale à la date d\'effet'], 422);
        }

        return $data;
    }
}
