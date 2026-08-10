<?php

declare(strict_types=1);

namespace Rastre\Controllers;

use PDO;
use Rastre\Audit;
use Rastre\Request;
use Rastre\Response;

final class UtilisateurController
{
    private const ROLES = ['admin', 'rh_carriere', 'lecture', 'paye'];

    public function __construct(private PDO $pdo)
    {
    }

    public function list(array $user): void
    {
        $this->requireAdmin($user);
        $rows = $this->pdo->query(
            'SELECT id, login, nom, prenom, role, actif, created_at
             FROM utilisateur
             ORDER BY nom, prenom'
        )->fetchAll();
        Response::json(['data' => $rows]);
    }

    public function create(array $user): void
    {
        $this->requireAdmin($user);
        $body = Request::jsonBody();

        $login = strtolower(trim((string)($body['login'] ?? '')));
        $password = (string)($body['password'] ?? '');
        $nom = trim((string)($body['nom'] ?? ''));
        $prenom = trim((string)($body['prenom'] ?? ''));
        $role = trim((string)($body['role'] ?? 'rh_carriere'));

        if ($login === '' || !preg_match('/^[a-z0-9._-]{3,80}$/', $login)) {
            Response::json(['error' => 'Login invalide (3-80 caractères : lettres, chiffres, . _ -)'], 422);
        }
        if (strlen($password) < 6) {
            Response::json(['error' => 'Mot de passe trop court (minimum 6 caractères)'], 422);
        }
        if ($nom === '' || $prenom === '') {
            Response::json(['error' => 'Nom et prénom obligatoires'], 422);
        }
        if (!in_array($role, self::ROLES, true)) {
            Response::json(['error' => 'Rôle invalide'], 422);
        }

        $exists = $this->pdo->prepare('SELECT id FROM utilisateur WHERE login = :login LIMIT 1');
        $exists->execute(['login' => $login]);
        if ($exists->fetch()) {
            Response::json(['error' => 'Ce login existe déjà'], 409);
        }

        $hash = password_hash($password, PASSWORD_DEFAULT);
        $stmt = $this->pdo->prepare(
            'INSERT INTO utilisateur (login, mot_de_passe, nom, prenom, role, actif)
             VALUES (:login, :pwd, :nom, :prenom, :role, 1)'
        );
        $stmt->execute([
            'login' => $login,
            'pwd' => $hash,
            'nom' => $nom,
            'prenom' => $prenom,
            'role' => $role,
        ]);
        $id = (int)$this->pdo->lastInsertId();

        Audit::log($this->pdo, (int)$user['id'], 'create', 'utilisateur', $id, [
            'login' => $login,
            'role' => $role,
        ]);

        Response::json([
            'data' => [
                'id' => $id,
                'login' => $login,
                'nom' => $nom,
                'prenom' => $prenom,
                'role' => $role,
                'actif' => 1,
            ],
        ], 201);
    }

    private function requireAdmin(array $user): void
    {
        if (($user['role'] ?? '') !== 'admin') {
            Response::json(['error' => 'Réservé aux administrateurs'], 403);
        }
    }
}
