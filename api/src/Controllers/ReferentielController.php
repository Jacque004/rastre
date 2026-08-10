<?php

declare(strict_types=1);

namespace Rastre\Controllers;

use PDO;
use Rastre\Response;

final class ReferentielController
{
    public function __construct(private PDO $pdo)
    {
    }

    public function situationsFamiliales(): void
    {
        $rows = $this->pdo->query(
            'SELECT id, code, libelle FROM situation_familiale WHERE actif = 1 ORDER BY libelle'
        )->fetchAll();
        Response::json(['data' => $rows]);
    }

    public function typesContrat(): void
    {
        $rows = $this->pdo->query(
            'SELECT id, code, libelle FROM type_contrat WHERE actif = 1 ORDER BY libelle'
        )->fetchAll();
        Response::json(['data' => $rows]);
    }

    public function entites(): void
    {
        $rows = $this->pdo->query(
            'SELECT id, parent_id, code, libelle FROM entite WHERE actif = 1 ORDER BY libelle'
        )->fetchAll();
        Response::json(['data' => $rows]);
    }

    /** Liste courte pour assignation de tâches (tous rôles authentifiés). */
    public function gestionnaires(): void
    {
        $rows = $this->pdo->query(
            "SELECT id, login, nom, prenom, role
             FROM utilisateur
             WHERE actif = 1 AND role IN ('admin', 'rh_carriere')
             ORDER BY nom, prenom"
        )->fetchAll();
        Response::json(['data' => $rows]);
    }
}
