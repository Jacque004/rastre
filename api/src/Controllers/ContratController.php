<?php

declare(strict_types=1);

namespace Rastre\Controllers;

use PDO;
use Rastre\Audit;
use Rastre\Auth;
use Rastre\Request;
use Rastre\Response;

final class ContratController
{
    public function __construct(private PDO $pdo)
    {
    }

    public function listByCollaborateur(array $user, int $collaborateurId): void
    {
        $this->assertCollaborateurExists($collaborateurId);
        $stmt = $this->pdo->prepare(
            'SELECT c.*, t.code AS type_code, t.libelle AS type_libelle
             FROM contrat c
             INNER JOIN type_contrat t ON t.id = c.type_contrat_id
             WHERE c.collaborateur_id = :id
             ORDER BY c.date_debut DESC'
        );
        $stmt->execute(['id' => $collaborateurId]);
        $contrats = $stmt->fetchAll();

        foreach ($contrats as &$contrat) {
            $contrat['fonctions'] = $this->fonctions((int)$contrat['id']);
        }

        Response::json(['data' => $contrats]);
    }

    public function create(array $user, int $collaborateurId): void
    {
        Auth::requireWrite($user);
        $collab = $this->assertCollaborateurExists($collaborateurId);
        if ($collab['statut_agent'] !== 'contractuel') {
            Response::json(['error' => 'Les contrats ne s\'appliquent qu\'aux agents contractuels'], 422);
        }

        $body = Request::jsonBody();
        $data = $this->validate($body, true);

        if (!empty($data['courant'])) {
            $this->clearCourant($collaborateurId);
        }

        $stmt = $this->pdo->prepare(
            'INSERT INTO contrat (collaborateur_id, type_contrat_id, date_debut, date_fin, reference, observations, courant)
             VALUES (:cid, :type, :debut, :fin, :ref, :obs, :courant)'
        );
        $stmt->execute([
            'cid' => $collaborateurId,
            'type' => $data['type_contrat_id'],
            'debut' => $data['date_debut'],
            'fin' => $data['date_fin'],
            'ref' => $data['reference'],
            'obs' => $data['observations'],
            'courant' => $data['courant'],
        ]);
        $id = (int)$this->pdo->lastInsertId();

        if (!empty($body['fonction_intitule'])) {
            $this->pdo->prepare(
                'INSERT INTO fonction (contrat_id, intitule, date_debut, date_fin)
                 VALUES (:cid, :intitule, :debut, NULL)'
            )->execute([
                'cid' => $id,
                'intitule' => trim((string)$body['fonction_intitule']),
                'debut' => $data['date_debut'],
            ]);
        }

        Audit::log($this->pdo, (int)$user['id'], 'create', 'contrat', $id);
        $this->get($user, $id);
    }

    public function get(array $user, int $id): void
    {
        $stmt = $this->pdo->prepare(
            'SELECT c.*, t.code AS type_code, t.libelle AS type_libelle
             FROM contrat c
             INNER JOIN type_contrat t ON t.id = c.type_contrat_id
             WHERE c.id = :id'
        );
        $stmt->execute(['id' => $id]);
        $contrat = $stmt->fetch();
        if (!$contrat) {
            Response::json(['error' => 'Contrat introuvable'], 404);
        }
        $contrat['fonctions'] = $this->fonctions($id);
        Response::json(['data' => $contrat]);
    }

    public function update(array $user, int $id): void
    {
        Auth::requireWrite($user);
        $existing = $this->pdo->prepare('SELECT * FROM contrat WHERE id = :id');
        $existing->execute(['id' => $id]);
        $contrat = $existing->fetch();
        if (!$contrat) {
            Response::json(['error' => 'Contrat introuvable'], 404);
        }

        $body = Request::jsonBody();
        $data = $this->validate($body, false);
        if ($data === []) {
            Response::json(['error' => 'Aucune donnée à mettre à jour'], 422);
        }

        if (isset($data['courant']) && (int)$data['courant'] === 1) {
            $this->clearCourant((int)$contrat['collaborateur_id']);
        }

        $sets = [];
        foreach (array_keys($data) as $f) {
            $sets[] = "$f = :$f";
        }
        $data['id'] = $id;
        $this->pdo->prepare('UPDATE contrat SET ' . implode(', ', $sets) . ' WHERE id = :id')
            ->execute($data);

        Audit::log($this->pdo, (int)$user['id'], 'update', 'contrat', $id);
        $this->get($user, $id);
    }

    public function delete(array $user, int $id): void
    {
        Auth::requireWrite($user);
        $stmt = $this->pdo->prepare('DELETE FROM contrat WHERE id = :id');
        $stmt->execute(['id' => $id]);
        if ($stmt->rowCount() === 0) {
            Response::json(['error' => 'Contrat introuvable'], 404);
        }
        Audit::log($this->pdo, (int)$user['id'], 'delete', 'contrat', $id);
        Response::json(['ok' => true]);
    }

    /**
     * Renouvelle un contrat : clôture l'ancien, crée un nouveau courant.
     * Body optionnel : duree_mois (défaut 12), date_debut, date_fin, reference, observations, copier_fonction (bool).
     */
    public function renouveler(array $user, int $id): void
    {
        Auth::requireWrite($user);
        $stmt = $this->pdo->prepare('SELECT * FROM contrat WHERE id = :id');
        $stmt->execute(['id' => $id]);
        $ancien = $stmt->fetch();
        if (!$ancien) {
            Response::json(['error' => 'Contrat introuvable'], 404);
        }

        $body = Request::jsonBody();
        $dureeMois = (int)($body['duree_mois'] ?? 12);
        if ($dureeMois < 1) {
            $dureeMois = 12;
        }
        if ($dureeMois > 60) {
            $dureeMois = 60;
        }

        $dateDebut = !empty($body['date_debut'])
            ? (string)$body['date_debut']
            : (
                !empty($ancien['date_fin'])
                    ? (new \DateTimeImmutable((string)$ancien['date_fin']))->modify('+1 day')->format('Y-m-d')
                    : (new \DateTimeImmutable('today'))->format('Y-m-d')
            );

        $dateFin = array_key_exists('date_fin', $body)
            ? (($body['date_fin'] === null || $body['date_fin'] === '') ? null : (string)$body['date_fin'])
            : (new \DateTimeImmutable($dateDebut))->modify("+{$dureeMois} months")->modify('-1 day')->format('Y-m-d');

        if ($dateFin !== null && $dateFin < $dateDebut) {
            Response::json(['error' => 'Dates de renouvellement incohérentes'], 422);
        }

        $reference = array_key_exists('reference', $body)
            ? (($body['reference'] === null || $body['reference'] === '') ? null : trim((string)$body['reference']))
            : (
                !empty($ancien['reference'])
                    ? trim((string)$ancien['reference']) . '-R'
                    : null
            );

        $observations = array_key_exists('observations', $body)
            ? (($body['observations'] === null || $body['observations'] === '') ? null : trim((string)$body['observations']))
            : ($ancien['observations'] ?? null);

        $this->pdo->beginTransaction();
        try {
            // Clôturer l'ancien si pas de fin
            if (empty($ancien['date_fin'])) {
                $veille = (new \DateTimeImmutable($dateDebut))->modify('-1 day')->format('Y-m-d');
                $this->pdo->prepare('UPDATE contrat SET date_fin = :fin, courant = 0 WHERE id = :id')
                    ->execute(['fin' => $veille, 'id' => $id]);
            } else {
                $this->pdo->prepare('UPDATE contrat SET courant = 0 WHERE id = :id')
                    ->execute(['id' => $id]);
            }

            $this->clearCourant((int)$ancien['collaborateur_id']);

            $ins = $this->pdo->prepare(
                'INSERT INTO contrat (collaborateur_id, type_contrat_id, date_debut, date_fin, reference, observations, courant)
                 VALUES (:cid, :type, :debut, :fin, :ref, :obs, 1)'
            );
            $ins->execute([
                'cid' => $ancien['collaborateur_id'],
                'type' => $ancien['type_contrat_id'],
                'debut' => $dateDebut,
                'fin' => $dateFin,
                'ref' => $reference,
                'obs' => $observations,
            ]);
            $newId = (int)$this->pdo->lastInsertId();

            $copierFonction = !array_key_exists('copier_fonction', $body) || (bool)$body['copier_fonction'];
            if ($copierFonction) {
                $fonctions = $this->fonctions($id);
                $active = null;
                foreach ($fonctions as $f) {
                    if ($f['date_fin'] === null) {
                        $active = $f;
                    }
                }
                if ($active === null && $fonctions !== []) {
                    $active = $fonctions[count($fonctions) - 1];
                }
                if ($active !== null) {
                    $this->pdo->prepare(
                        'INSERT INTO fonction (contrat_id, intitule, date_debut, date_fin)
                         VALUES (:cid, :intitule, :debut, NULL)'
                    )->execute([
                        'cid' => $newId,
                        'intitule' => $active['intitule'],
                        'debut' => $dateDebut,
                    ]);
                }
            }

            $this->pdo->commit();
        } catch (\Throwable $e) {
            $this->pdo->rollBack();
            Response::json(['error' => 'Renouvellement impossible : ' . $e->getMessage()], 500);
        }

        Audit::log($this->pdo, (int)$user['id'], 'renouveler', 'contrat', $newId, [
            'depuis_contrat_id' => $id,
            'duree_mois' => $dureeMois,
        ]);
        $this->get($user, $newId);
    }

    private function assertCollaborateurExists(int $id): array
    {
        $stmt = $this->pdo->prepare('SELECT id, statut_agent FROM collaborateur WHERE id = :id');
        $stmt->execute(['id' => $id]);
        $row = $stmt->fetch();
        if (!$row) {
            Response::json(['error' => 'Collaborateur introuvable'], 404);
        }
        return $row;
    }

    private function clearCourant(int $collaborateurId): void
    {
        $this->pdo->prepare('UPDATE contrat SET courant = 0 WHERE collaborateur_id = :id')
            ->execute(['id' => $collaborateurId]);
    }

    private function fonctions(int $contratId): array
    {
        $stmt = $this->pdo->prepare(
            'SELECT id, intitule, date_debut, date_fin FROM fonction WHERE contrat_id = :id ORDER BY date_debut'
        );
        $stmt->execute(['id' => $contratId]);
        return $stmt->fetchAll();
    }

    private function validate(array $body, bool $creating): array
    {
        if ($creating) {
            foreach (['type_contrat_id', 'date_debut'] as $field) {
                if (!isset($body[$field]) || $body[$field] === '') {
                    Response::json(['error' => "Champ obligatoire manquant : $field"], 422);
                }
            }
        }

        $data = [];
        foreach (['type_contrat_id', 'date_debut', 'date_fin', 'reference', 'observations', 'courant'] as $field) {
            if (!array_key_exists($field, $body)) {
                continue;
            }
            $value = $body[$field];
            if ($field === 'type_contrat_id') {
                $data[$field] = (int)$value;
            } elseif ($field === 'courant') {
                $data[$field] = (int)((bool)$value);
            } elseif ($field === 'date_fin' || $field === 'reference' || $field === 'observations') {
                $data[$field] = ($value === '' || $value === null) ? null : (is_string($value) ? trim($value) : $value);
            } else {
                $data[$field] = is_string($value) ? trim($value) : $value;
            }
        }

        $debut = $data['date_debut'] ?? null;
        $fin = $data['date_fin'] ?? null;
        if ($debut && $fin && $fin < $debut) {
            Response::json(['error' => 'La date de fin doit être postérieure ou égale à la date de début'], 422);
        }

        if ($creating && !isset($data['courant'])) {
            $data['courant'] = 1;
        }

        return $data;
    }
}
