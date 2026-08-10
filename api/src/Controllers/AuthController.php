<?php

declare(strict_types=1);

namespace Rastre\Controllers;

use PDO;
use Rastre\Audit;
use Rastre\Request;
use Rastre\Response;

final class AuthController
{
    public function __construct(private PDO $pdo, private int $tokenTtlHours)
    {
    }

    public function login(): void
    {
        $body = Request::jsonBody();
        $login = trim((string)($body['login'] ?? ''));
        $password = (string)($body['password'] ?? '');

        if ($login === '' || $password === '') {
            Response::json(['error' => 'Login et mot de passe requis'], 422);
        }

        $stmt = $this->pdo->prepare(
            'SELECT id, login, mot_de_passe, role, nom, prenom, actif
             FROM utilisateur WHERE login = :login LIMIT 1'
        );
        $stmt->execute(['login' => $login]);
        $user = $stmt->fetch();

        if (!$user || !(int)$user['actif'] || !password_verify($password, $user['mot_de_passe'])) {
            Response::json(['error' => 'Identifiants incorrects'], 401);
        }

        $token = bin2hex(random_bytes(32));
        $expires = (new \DateTimeImmutable("+{$this->tokenTtlHours} hours"))->format('Y-m-d H:i:s');

        $ins = $this->pdo->prepare(
            'INSERT INTO api_token (utilisateur_id, token, expires_at) VALUES (:uid, :token, :exp)'
        );
        $ins->execute([
            'uid' => $user['id'],
            'token' => $token,
            'exp' => $expires,
        ]);

        Audit::log($this->pdo, (int)$user['id'], 'login', 'utilisateur', (int)$user['id']);

        Response::json([
            'token' => $token,
            'expires_at' => $expires,
            'user' => [
                'id' => (int)$user['id'],
                'login' => $user['login'],
                'role' => $user['role'],
                'nom' => $user['nom'],
                'prenom' => $user['prenom'],
            ],
        ]);
    }

    public function me(array $user): void
    {
        Response::json(['user' => $user]);
    }

    public function logout(array $user): void
    {
        $token = Request::bearerToken();
        if ($token) {
            $stmt = $this->pdo->prepare('DELETE FROM api_token WHERE token = :token');
            $stmt->execute(['token' => $token]);
        }
        Audit::log($this->pdo, (int)$user['id'], 'logout', 'utilisateur', (int)$user['id']);
        Response::json(['ok' => true]);
    }
}
