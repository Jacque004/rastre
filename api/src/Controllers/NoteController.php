<?php

declare(strict_types=1);

namespace Rastre\Controllers;

use PDO;
use Rastre\Audit;
use Rastre\Auth;
use Rastre\Request;
use Rastre\Response;

final class NoteController
{
    public function __construct(private PDO $pdo)
    {
    }

    public function listByCollaborateur(array $user, int $collaborateurId): void
    {
        $this->assertCollaborateur($collaborateurId);
        $stmt = $this->pdo->prepare(
            'SELECT n.id, n.collaborateur_id, n.utilisateur_id, n.contenu, n.created_at, n.updated_at,
                    u.nom AS auteur_nom, u.prenom AS auteur_prenom, u.login AS auteur_login
             FROM note_rh n
             LEFT JOIN utilisateur u ON u.id = n.utilisateur_id
             WHERE n.collaborateur_id = :id
             ORDER BY n.created_at DESC'
        );
        $stmt->execute(['id' => $collaborateurId]);
        Response::json(['data' => $stmt->fetchAll()]);
    }

    public function create(array $user, int $collaborateurId): void
    {
        Auth::requireWrite($user);
        $this->assertCollaborateur($collaborateurId);
        $body = Request::jsonBody();
        $contenu = trim((string)($body['contenu'] ?? ''));
        if ($contenu === '') {
            Response::json(['error' => 'Le contenu de la note est obligatoire'], 422);
        }

        $stmt = $this->pdo->prepare(
            'INSERT INTO note_rh (collaborateur_id, utilisateur_id, contenu)
             VALUES (:cid, :uid, :contenu)'
        );
        $stmt->execute([
            'cid' => $collaborateurId,
            'uid' => (int)$user['id'],
            'contenu' => $contenu,
        ]);
        $id = (int)$this->pdo->lastInsertId();
        Audit::log($this->pdo, (int)$user['id'], 'create', 'note_rh', $id);
        $this->get($user, $id);
    }

    public function get(array $user, int $id): void
    {
        $stmt = $this->pdo->prepare(
            'SELECT n.id, n.collaborateur_id, n.utilisateur_id, n.contenu, n.created_at, n.updated_at,
                    u.nom AS auteur_nom, u.prenom AS auteur_prenom, u.login AS auteur_login
             FROM note_rh n
             LEFT JOIN utilisateur u ON u.id = n.utilisateur_id
             WHERE n.id = :id'
        );
        $stmt->execute(['id' => $id]);
        $row = $stmt->fetch();
        if (!$row) {
            Response::json(['error' => 'Note introuvable'], 404);
        }
        Response::json(['data' => $row]);
    }

    public function update(array $user, int $id): void
    {
        Auth::requireWrite($user);
        $existing = $this->pdo->prepare('SELECT * FROM note_rh WHERE id = :id');
        $existing->execute(['id' => $id]);
        $note = $existing->fetch();
        if (!$note) {
            Response::json(['error' => 'Note introuvable'], 404);
        }
        if ((int)$note['utilisateur_id'] !== (int)$user['id'] && $user['role'] !== 'admin') {
            Response::json(['error' => 'Vous ne pouvez modifier que vos propres notes'], 403);
        }

        $body = Request::jsonBody();
        $contenu = trim((string)($body['contenu'] ?? ''));
        if ($contenu === '') {
            Response::json(['error' => 'Le contenu de la note est obligatoire'], 422);
        }

        $this->pdo->prepare('UPDATE note_rh SET contenu = :contenu WHERE id = :id')
            ->execute(['contenu' => $contenu, 'id' => $id]);
        Audit::log($this->pdo, (int)$user['id'], 'update', 'note_rh', $id);
        $this->get($user, $id);
    }

    public function delete(array $user, int $id): void
    {
        Auth::requireWrite($user);
        $existing = $this->pdo->prepare('SELECT * FROM note_rh WHERE id = :id');
        $existing->execute(['id' => $id]);
        $note = $existing->fetch();
        if (!$note) {
            Response::json(['error' => 'Note introuvable'], 404);
        }
        if ((int)$note['utilisateur_id'] !== (int)$user['id'] && $user['role'] !== 'admin') {
            Response::json(['error' => 'Vous ne pouvez supprimer que vos propres notes'], 403);
        }

        $this->pdo->prepare('DELETE FROM note_rh WHERE id = :id')->execute(['id' => $id]);
        Audit::log($this->pdo, (int)$user['id'], 'delete', 'note_rh', $id);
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
}
