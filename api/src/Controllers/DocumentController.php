<?php

declare(strict_types=1);

namespace Rastre\Controllers;

use PDO;
use Rastre\Audit;
use Rastre\Auth;
use Rastre\Response;

final class DocumentController
{
    private const ALLOWED_TYPES = [
        'contrat', 'piece_identite', 'arrete', 'courrier', 'autre',
    ];

    private const ALLOWED_EXT = [
        'pdf', 'png', 'jpg', 'jpeg', 'gif', 'webp', 'doc', 'docx', 'odt',
    ];

    public function __construct(private PDO $pdo, private array $config)
    {
    }

    public function listByCollaborateur(array $user, int $collaborateurId): void
    {
        $this->assertCollaborateur($collaborateurId);
        $stmt = $this->pdo->prepare(
            'SELECT d.id, d.collaborateur_id, d.type_doc, d.nom_original, d.mime_type, d.taille,
                    d.uploaded_by, d.created_at,
                    u.nom AS auteur_nom, u.prenom AS auteur_prenom
             FROM document d
             LEFT JOIN utilisateur u ON u.id = d.uploaded_by
             WHERE d.collaborateur_id = :id
             ORDER BY d.created_at DESC'
        );
        $stmt->execute(['id' => $collaborateurId]);
        Response::json(['data' => $stmt->fetchAll()]);
    }

    public function upload(array $user, int $collaborateurId): void
    {
        Auth::requireWrite($user);
        $this->assertCollaborateur($collaborateurId);

        if (!isset($_FILES['file']) || !is_array($_FILES['file'])) {
            Response::json(['error' => 'Fichier manquant (champ "file")'], 422);
        }

        $file = $_FILES['file'];
        if (($file['error'] ?? UPLOAD_ERR_NO_FILE) !== UPLOAD_ERR_OK) {
            Response::json(['error' => 'Échec du téléversement (code ' . (int)$file['error'] . ')'], 422);
        }

        $max = (int)($this->config['upload_max_bytes'] ?? 10485760);
        $size = (int)($file['size'] ?? 0);
        if ($size <= 0 || $size > $max) {
            Response::json(['error' => 'Fichier trop volumineux (max ' . (int)($max / 1024 / 1024) . ' Mo)'], 422);
        }

        $original = basename((string)($file['name'] ?? 'document'));
        $ext = strtolower(pathinfo($original, PATHINFO_EXTENSION));
        if (!in_array($ext, self::ALLOWED_EXT, true)) {
            Response::json(['error' => 'Extension non autorisée'], 422);
        }

        $typeDoc = trim((string)($_POST['type_doc'] ?? 'autre'));
        if (!in_array($typeDoc, self::ALLOWED_TYPES, true)) {
            $typeDoc = 'autre';
        }

        $storageRoot = (string)$this->config['storage_path'];
        $dir = $storageRoot . DIRECTORY_SEPARATOR . $collaborateurId;
        if (!is_dir($dir) && !mkdir($dir, 0775, true) && !is_dir($dir)) {
            Response::json(['error' => 'Impossible de créer le dossier de stockage'], 500);
        }

        $stored = bin2hex(random_bytes(16)) . '.' . $ext;
        $dest = $dir . DIRECTORY_SEPARATOR . $stored;
        if (!move_uploaded_file((string)$file['tmp_name'], $dest)) {
            Response::json(['error' => 'Impossible d\'enregistrer le fichier'], 500);
        }

        $mime = (string)($file['type'] ?? 'application/octet-stream');
        $stmt = $this->pdo->prepare(
            'INSERT INTO document (collaborateur_id, type_doc, nom_original, nom_stockage, mime_type, taille, uploaded_by)
             VALUES (:cid, :type, :orig, :stock, :mime, :taille, :uid)'
        );
        $stmt->execute([
            'cid' => $collaborateurId,
            'type' => $typeDoc,
            'orig' => $original,
            'stock' => $stored,
            'mime' => $mime,
            'taille' => $size,
            'uid' => (int)$user['id'],
        ]);
        $id = (int)$this->pdo->lastInsertId();
        Audit::log($this->pdo, (int)$user['id'], 'upload', 'document', $id, [
            'nom' => $original,
            'type_doc' => $typeDoc,
        ]);

        $get = $this->pdo->prepare(
            'SELECT d.id, d.collaborateur_id, d.type_doc, d.nom_original, d.mime_type, d.taille,
                    d.uploaded_by, d.created_at
             FROM document d WHERE d.id = :id'
        );
        $get->execute(['id' => $id]);
        Response::json(['data' => $get->fetch()], 201);
    }

    public function download(array $user, int $id): void
    {
        $doc = $this->fetchDoc($id);
        $path = $this->pathFor($doc);
        Response::file($path, (string)$doc['nom_original'], $doc['mime_type'] ?: null);
    }

    public function delete(array $user, int $id): void
    {
        Auth::requireWrite($user);
        $doc = $this->fetchDoc($id);
        $path = $this->pathFor($doc);

        $this->pdo->prepare('DELETE FROM document WHERE id = :id')->execute(['id' => $id]);
        if (is_file($path)) {
            @unlink($path);
        }
        Audit::log($this->pdo, (int)$user['id'], 'delete', 'document', $id);
        Response::json(['ok' => true]);
    }

    private function fetchDoc(int $id): array
    {
        $stmt = $this->pdo->prepare('SELECT * FROM document WHERE id = :id');
        $stmt->execute(['id' => $id]);
        $doc = $stmt->fetch();
        if (!$doc) {
            Response::json(['error' => 'Document introuvable'], 404);
        }
        return $doc;
    }

    private function pathFor(array $doc): string
    {
        return rtrim((string)$this->config['storage_path'], DIRECTORY_SEPARATOR)
            . DIRECTORY_SEPARATOR . $doc['collaborateur_id']
            . DIRECTORY_SEPARATOR . $doc['nom_stockage'];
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
