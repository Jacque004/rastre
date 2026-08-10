<?php

declare(strict_types=1);

namespace Rastre\Controllers;

use PDO;
use Rastre\Completude;
use Rastre\Response;

final class DashboardController
{
    public function __construct(private PDO $pdo)
    {
    }

    public function index(array $user): void
    {
        $buckets = [
            'j7' => $this->countExpires(7),
            'j14' => $this->countExpires(14),
            'j30' => $this->countExpires(30),
            'j90' => $this->countExpires(90),
        ];

        $expiresPasses = (int)$this->pdo->query(
            'SELECT COUNT(*) FROM contrat
             WHERE courant = 1 AND date_fin IS NOT NULL AND date_fin < CURDATE()'
        )->fetchColumn();

        $urgents = $this->listExpires(30, 50);
        $incomplets = $this->listIncomplets(40);
        $taches = $this->listTachesDue(40);

        $tachesRetard = (int)$this->pdo->query(
            "SELECT COUNT(*) FROM tache_rh
             WHERE statut = 'ouverte' AND echeance < CURDATE()"
        )->fetchColumn();
        $tachesAujourdhui = (int)$this->pdo->query(
            "SELECT COUNT(*) FROM tache_rh
             WHERE statut = 'ouverte' AND echeance = CURDATE()"
        )->fetchColumn();
        $taches7j = (int)$this->pdo->query(
            "SELECT COUNT(*) FROM tache_rh
             WHERE statut = 'ouverte'
               AND echeance >= CURDATE()
               AND echeance <= DATE_ADD(CURDATE(), INTERVAL 7 DAY)"
        )->fetchColumn();

        Response::json([
            'generated_at' => date('c'),
            'kpis' => [
                'echeances_j7' => $buckets['j7'],
                'echeances_j14' => $buckets['j14'],
                'echeances_j30' => $buckets['j30'],
                'echeances_j90' => $buckets['j90'],
                'expires_passes' => $expiresPasses,
                'dossiers_incomplets' => count($incomplets),
                'taches_retard' => $tachesRetard,
                'taches_aujourdhui' => $tachesAujourdhui,
                'taches_7j' => $taches7j,
            ],
            'echeances_urgentes' => $urgents,
            'dossiers_incomplets' => $incomplets,
            'taches_a_traiter' => $taches,
        ]);
    }

    private function countExpires(int $jours): int
    {
        $stmt = $this->pdo->prepare(
            'SELECT COUNT(*) FROM contrat
             WHERE courant = 1
               AND date_fin IS NOT NULL
               AND date_fin >= CURDATE()
               AND date_fin <= DATE_ADD(CURDATE(), INTERVAL :j DAY)'
        );
        $stmt->execute(['j' => $jours]);
        return (int)$stmt->fetchColumn();
    }

    /** @return list<array<string,mixed>> */
    private function listExpires(int $jours, int $limit): array
    {
        $stmt = $this->pdo->prepare(
            'SELECT c.id AS collaborateur_id, c.matricule, c.nom, c.prenom,
                    ct.id AS contrat_id, ct.date_fin,
                    t.libelle AS type_contrat,
                    DATEDIFF(ct.date_fin, CURDATE()) AS jours_restants
             FROM contrat ct
             INNER JOIN collaborateur c ON c.id = ct.collaborateur_id
             INNER JOIN type_contrat t ON t.id = ct.type_contrat_id
             WHERE ct.courant = 1
               AND ct.date_fin IS NOT NULL
               AND ct.date_fin >= CURDATE()
               AND ct.date_fin <= DATE_ADD(CURDATE(), INTERVAL :j DAY)
             ORDER BY ct.date_fin ASC
             LIMIT ' . (int)$limit
        );
        $stmt->execute(['j' => $jours]);
        return $stmt->fetchAll();
    }

    /** @return list<array<string,mixed>> */
    private function listIncomplets(int $limit): array
    {
        $ids = $this->pdo->query('SELECT id, matricule, nom, prenom, statut_agent FROM collaborateur ORDER BY nom, prenom LIMIT 500')
            ->fetchAll();
        $out = [];
        foreach ($ids as $row) {
            $cmp = Completude::forCollaborateur($this->pdo, (int)$row['id']);
            if ($cmp['score'] >= 80) {
                continue;
            }
            $out[] = [
                'collaborateur_id' => (int)$row['id'],
                'matricule' => $row['matricule'],
                'nom' => $row['nom'],
                'prenom' => $row['prenom'],
                'statut_agent' => $row['statut_agent'],
                'score' => $cmp['score'],
                'done' => $cmp['done'],
                'total' => $cmp['total'],
                'manquants' => array_values(array_map(
                    static fn(array $i) => $i['label'],
                    array_filter($cmp['items'], static fn(array $i) => !$i['ok'])
                )),
            ];
            if (count($out) >= $limit) {
                break;
            }
        }
        usort($out, static fn($a, $b) => $a['score'] <=> $b['score']);
        return $out;
    }

    /** @return list<array<string,mixed>> */
    private function listTachesDue(int $limit): array
    {
        $stmt = $this->pdo->query(
            "SELECT t.id, t.titre, t.type_tache, t.echeance, t.statut, t.collaborateur_id,
                    c.matricule, c.nom, c.prenom,
                    u.nom AS assigne_nom, u.prenom AS assigne_prenom,
                    DATEDIFF(t.echeance, CURDATE()) AS jours_restants
             FROM tache_rh t
             LEFT JOIN collaborateur c ON c.id = t.collaborateur_id
             LEFT JOIN utilisateur u ON u.id = t.assigne_a
             WHERE t.statut = 'ouverte'
               AND t.echeance <= DATE_ADD(CURDATE(), INTERVAL 14 DAY)
             ORDER BY t.echeance ASC, t.id ASC
             LIMIT " . (int)$limit
        );
        return $stmt->fetchAll();
    }
}
