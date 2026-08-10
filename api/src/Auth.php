<?php

declare(strict_types=1);

namespace Rastre;

use PDO;

final class Auth
{
    /** @return array{id:int,login:string,role:string,nom:string,prenom:string} */
    public static function requireUser(PDO $pdo, array $roles = []): array
    {
        $token = Request::bearerToken();
        if ($token === null) {
            Response::json(['error' => 'Authentification requise'], 401);
        }

        $stmt = $pdo->prepare(
            'SELECT u.id, u.login, u.role, u.nom, u.prenom
             FROM api_token t
             INNER JOIN utilisateur u ON u.id = t.utilisateur_id
             WHERE t.token = :token
               AND t.expires_at > NOW()
               AND u.actif = 1
             LIMIT 1'
        );
        $stmt->execute(['token' => $token]);
        $user = $stmt->fetch();

        if (!$user) {
            Response::json(['error' => 'Jeton invalide ou expiré'], 401);
        }

        if ($roles !== [] && !in_array($user['role'], $roles, true)) {
            Response::json(['error' => 'Droits insuffisants'], 403);
        }

        return $user;
    }

    public static function canWrite(array $user): bool
    {
        return in_array($user['role'], ['admin', 'rh_carriere'], true);
    }

    public static function requireWrite(array $user): void
    {
        if (!self::canWrite($user)) {
            Response::json(['error' => 'Droits en écriture insuffisants'], 403);
        }
    }
}
