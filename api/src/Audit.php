<?php

declare(strict_types=1);

namespace Rastre;

use PDO;

final class Audit
{
    public static function log(
        PDO $pdo,
        ?int $userId,
        string $action,
        string $entityType,
        ?int $entityId,
        ?array $detail = null
    ): void {
        $stmt = $pdo->prepare(
            'INSERT INTO audit_log (utilisateur_id, action, entite_type, entite_id, detail, ip)
             VALUES (:uid, :action, :etype, :eid, :detail, :ip)'
        );
        $stmt->execute([
            'uid' => $userId,
            'action' => $action,
            'etype' => $entityType,
            'eid' => $entityId,
            'detail' => $detail === null ? null : json_encode($detail, JSON_UNESCAPED_UNICODE),
            'ip' => $_SERVER['REMOTE_ADDR'] ?? null,
        ]);
    }
}
