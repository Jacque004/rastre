<?php

declare(strict_types=1);

namespace Rastre;

use PDO;

/**
 * Calcul de la checklist / complétude d'un dossier collaborateur.
 */
final class Completude
{
    /**
     * @return array{
     *   score:int,
     *   total:int,
     *   done:int,
     *   items:list<array{code:string,label:string,ok:bool,hint:?string}>
     * }
     */
    public static function forCollaborateur(PDO $pdo, int $collaborateurId): array
    {
        $stmt = $pdo->prepare('SELECT * FROM collaborateur WHERE id = :id');
        $stmt->execute(['id' => $collaborateurId]);
        $c = $stmt->fetch();
        if (!$c) {
            return ['score' => 0, 'total' => 0, 'done' => 0, 'items' => []];
        }

        $docs = $pdo->prepare('SELECT DISTINCT type_doc FROM document WHERE collaborateur_id = :id');
        $docs->execute(['id' => $collaborateurId]);
        $docTypes = array_column($docs->fetchAll(), 'type_doc');

        $contrat = $pdo->prepare(
            'SELECT id, date_fin FROM contrat
             WHERE collaborateur_id = :id AND courant = 1
             ORDER BY id DESC LIMIT 1'
        );
        $contrat->execute(['id' => $collaborateurId]);
        $ct = $contrat->fetch() ?: null;

        $hasFonction = false;
        if ($ct) {
            $fn = $pdo->prepare(
                'SELECT id FROM fonction WHERE contrat_id = :id
                 AND (date_fin IS NULL OR date_fin >= CURDATE())
                 LIMIT 1'
            );
            $fn->execute(['id' => (int)$ct['id']]);
            $hasFonction = (bool)$fn->fetch();
            if (!$hasFonction) {
                $fn2 = $pdo->prepare('SELECT id FROM fonction WHERE contrat_id = :id LIMIT 1');
                $fn2->execute(['id' => (int)$ct['id']]);
                $hasFonction = (bool)$fn2->fetch();
            }
        }

        $aff = $pdo->prepare(
            'SELECT id FROM affectation
             WHERE collaborateur_id = :id AND date_fin IS NULL
             LIMIT 1'
        );
        $aff->execute(['id' => $collaborateurId]);
        $hasAff = (bool)$aff->fetch();

        $isContractuel = ($c['statut_agent'] ?? '') === 'contractuel';

        $items = [];
        $items[] = self::item(
            'contact',
            'Coordonnées (e-mail ou téléphone)',
            trim((string)($c['email'] ?? '')) !== '' || trim((string)($c['telephone'] ?? '')) !== '',
            'Renseigner un e-mail ou un téléphone dans Identité.'
        );
        $items[] = self::item(
            'nir',
            'NIR (n° de sécurité sociale)',
            trim((string)($c['nir'] ?? '')) !== '',
            'Utile pour la paye et les déclarations.'
        );
        $items[] = self::item(
            'piece',
            'Pièce d\'identité',
            (trim((string)($c['piece_identite_type'] ?? '')) !== '' && trim((string)($c['piece_identite_numero'] ?? '')) !== '')
                || in_array('piece_identite', $docTypes, true),
            'Saisir type + numéro, ou joindre un document « pièce d\'identité ».'
        );
        $items[] = self::item(
            'situation',
            'Situation familiale',
            !empty($c['situation_familiale_id']),
            'Sélectionner la situation familiale.'
        );
        $items[] = self::item(
            'affectation',
            'Affectation active',
            $hasAff,
            'Créer une affectation sans date de fin dans Organisme.'
        );

        if ($isContractuel) {
            $items[] = self::item(
                'contrat',
                'Contrat courant',
                $ct !== null,
                'Enregistrer un contrat marqué « courant ».'
            );
            $items[] = self::item(
                'contrat_fin',
                'Date de fin de contrat',
                $ct !== null && !empty($ct['date_fin']),
                'Indiquer la date de fin pour les alertes d\'échéance.'
            );
            $items[] = self::item(
                'fonction',
                'Fonction / poste',
                $hasFonction,
                'Renseigner la fonction sur le contrat courant.'
            );
            $items[] = self::item(
                'doc_contrat',
                'Document contrat / avenant',
                in_array('contrat', $docTypes, true),
                'Joindre le PDF du contrat dans Documents.'
            );
        }

        $total = count($items);
        $done = count(array_filter($items, static fn(array $i) => $i['ok']));
        $score = $total === 0 ? 100 : (int)round(($done / $total) * 100);

        return [
            'score' => $score,
            'total' => $total,
            'done' => $done,
            'items' => $items,
        ];
    }

    /** @return array{code:string,label:string,ok:bool,hint:?string} */
    private static function item(string $code, string $label, bool $ok, ?string $hint): array
    {
        return [
            'code' => $code,
            'label' => $label,
            'ok' => $ok,
            'hint' => $ok ? null : $hint,
        ];
    }
}
