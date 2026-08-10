<?php

declare(strict_types=1);

namespace Rastre\Controllers;

use PDO;
use Rastre\Response;

final class AlerteController
{
    public function __construct(private PDO $pdo)
    {
    }

    public function contrats(): void
    {
        $jours = (int)($_GET['jours'] ?? 90);
        if ($jours < 1) {
            $jours = 90;
        }
        if ($jours > 365) {
            $jours = 365;
        }

        $stmt = $this->pdo->prepare(
            'SELECT c.id AS collaborateur_id, c.matricule, c.nom, c.prenom,
                    ct.id AS contrat_id, ct.date_debut, ct.date_fin, ct.reference,
                    t.libelle AS type_contrat,
                    DATEDIFF(ct.date_fin, CURDATE()) AS jours_restants
             FROM contrat ct
             INNER JOIN collaborateur c ON c.id = ct.collaborateur_id
             INNER JOIN type_contrat t ON t.id = ct.type_contrat_id
             WHERE ct.courant = 1
               AND ct.date_fin IS NOT NULL
               AND ct.date_fin >= CURDATE()
               AND ct.date_fin <= DATE_ADD(CURDATE(), INTERVAL :jours DAY)
             ORDER BY ct.date_fin ASC, c.nom, c.prenom
             LIMIT 300'
        );
        $stmt->execute(['jours' => $jours]);
        $rows = $stmt->fetchAll();

        $expires = $this->pdo->query(
            'SELECT COUNT(*) FROM contrat
             WHERE courant = 1 AND date_fin IS NOT NULL AND date_fin < CURDATE()'
        )->fetchColumn();

        Response::json([
            'jours' => $jours,
            'count' => count($rows),
            'expires_passes' => (int)$expires,
            'data' => $rows,
        ]);
    }
}
