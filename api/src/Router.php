<?php

declare(strict_types=1);

namespace Rastre;

use Rastre\Controllers\AffectationController;
use Rastre\Controllers\AlerteController;
use Rastre\Controllers\AuthController;
use Rastre\Controllers\CollaborateurController;
use Rastre\Controllers\ContratController;
use Rastre\Controllers\DashboardController;
use Rastre\Controllers\DocumentController;
use Rastre\Controllers\NoteController;
use Rastre\Controllers\ReferentielController;
use Rastre\Controllers\TacheController;
use Rastre\Controllers\UtilisateurController;

final class Router
{
    public function __construct(private array $config)
    {
    }

    public function dispatch(string $method, string $path): void
    {
        $pdo = Database::connection($this->config['db']);
        $authCtrl = new AuthController($pdo, (int)$this->config['token_ttl_hours']);
        $refCtrl = new ReferentielController($pdo);
        $collabCtrl = new CollaborateurController($pdo);
        $contratCtrl = new ContratController($pdo);
        $affCtrl = new AffectationController($pdo);
        $alerteCtrl = new AlerteController($pdo);
        $noteCtrl = new NoteController($pdo);
        $docCtrl = new DocumentController($pdo, $this->config);
        $userCtrl = new UtilisateurController($pdo);
        $dashCtrl = new DashboardController($pdo);
        $tacheCtrl = new TacheController($pdo);

        if ($method === 'GET' && $path === '/health') {
            Response::json(['status' => 'ok', 'app' => 'rastre-api']);
        }

        if ($method === 'POST' && $path === '/auth/login') {
            $authCtrl->login();
        }

        $user = Auth::requireUser($pdo);

        if ($method === 'GET' && $path === '/auth/me') {
            $authCtrl->me($user);
        }
        if ($method === 'POST' && $path === '/auth/logout') {
            $authCtrl->logout($user);
        }

        if ($method === 'GET' && $path === '/referentiels/situations-familiales') {
            $refCtrl->situationsFamiliales();
        }
        if ($method === 'GET' && $path === '/referentiels/types-contrat') {
            $refCtrl->typesContrat();
        }
        if ($method === 'GET' && $path === '/referentiels/entites') {
            $refCtrl->entites();
        }
        if ($method === 'GET' && $path === '/referentiels/gestionnaires') {
            $refCtrl->gestionnaires();
        }

        if ($method === 'GET' && $path === '/alertes/contrats') {
            $alerteCtrl->contrats();
        }

        if ($method === 'GET' && $path === '/dashboard') {
            $dashCtrl->index($user);
        }

        if ($method === 'GET' && $path === '/taches') {
            $tacheCtrl->list($user);
        }
        if ($method === 'POST' && $path === '/taches') {
            $tacheCtrl->create($user);
        }
        if (preg_match('#^/taches/(\d+)$#', $path, $m)) {
            $tid = (int)$m[1];
            if ($method === 'GET') {
                $tacheCtrl->get($user, $tid);
            }
            if ($method === 'PUT' || $method === 'PATCH') {
                $tacheCtrl->update($user, $tid);
            }
            if ($method === 'DELETE') {
                $tacheCtrl->delete($user, $tid);
            }
        }

        if ($method === 'GET' && $path === '/collaborateurs/export') {
            $collabCtrl->export($user);
        }
        if ($method === 'GET' && $path === '/collaborateurs') {
            $collabCtrl->list($user);
        }
        if ($method === 'POST' && $path === '/collaborateurs') {
            $collabCtrl->create($user);
        }
        if (preg_match('#^/collaborateurs/(\d+)$#', $path, $m)) {
            $id = (int)$m[1];
            if ($method === 'GET') {
                $collabCtrl->get($user, $id);
            }
            if ($method === 'PUT' || $method === 'PATCH') {
                $collabCtrl->update($user, $id);
            }
            if ($method === 'DELETE') {
                $collabCtrl->delete($user, $id);
            }
        }

        if (preg_match('#^/collaborateurs/(\d+)/contrats$#', $path, $m)) {
            $cid = (int)$m[1];
            if ($method === 'GET') {
                $contratCtrl->listByCollaborateur($user, $cid);
            }
            if ($method === 'POST') {
                $contratCtrl->create($user, $cid);
            }
        }

        if (preg_match('#^/collaborateurs/(\d+)/affectations$#', $path, $m)) {
            $cid = (int)$m[1];
            if ($method === 'GET') {
                $affCtrl->listByCollaborateur($user, $cid);
            }
            if ($method === 'POST') {
                $affCtrl->create($user, $cid);
            }
        }

        if (preg_match('#^/collaborateurs/(\d+)/notes$#', $path, $m)) {
            $cid = (int)$m[1];
            if ($method === 'GET') {
                $noteCtrl->listByCollaborateur($user, $cid);
            }
            if ($method === 'POST') {
                $noteCtrl->create($user, $cid);
            }
        }

        if (preg_match('#^/collaborateurs/(\d+)/documents$#', $path, $m)) {
            $cid = (int)$m[1];
            if ($method === 'GET') {
                $docCtrl->listByCollaborateur($user, $cid);
            }
            if ($method === 'POST') {
                $docCtrl->upload($user, $cid);
            }
        }

        if (preg_match('#^/collaborateurs/(\d+)/completude$#', $path, $m)) {
            if ($method === 'GET') {
                $collabCtrl->completude($user, (int)$m[1]);
            }
        }

        if (preg_match('#^/contrats/(\d+)/renouveler$#', $path, $m)) {
            if ($method === 'POST') {
                $contratCtrl->renouveler($user, (int)$m[1]);
            }
        }

        if (preg_match('#^/contrats/(\d+)$#', $path, $m)) {
            $id = (int)$m[1];
            if ($method === 'GET') {
                $contratCtrl->get($user, $id);
            }
            if ($method === 'PUT' || $method === 'PATCH') {
                $contratCtrl->update($user, $id);
            }
            if ($method === 'DELETE') {
                $contratCtrl->delete($user, $id);
            }
        }

        if (preg_match('#^/affectations/(\d+)$#', $path, $m)) {
            $id = (int)$m[1];
            if ($method === 'GET') {
                $affCtrl->get($user, $id);
            }
            if ($method === 'PUT' || $method === 'PATCH') {
                $affCtrl->update($user, $id);
            }
            if ($method === 'DELETE') {
                $affCtrl->delete($user, $id);
            }
        }

        if (preg_match('#^/notes/(\d+)$#', $path, $m)) {
            $id = (int)$m[1];
            if ($method === 'GET') {
                $noteCtrl->get($user, $id);
            }
            if ($method === 'PUT' || $method === 'PATCH') {
                $noteCtrl->update($user, $id);
            }
            if ($method === 'DELETE') {
                $noteCtrl->delete($user, $id);
            }
        }

        if (preg_match('#^/documents/(\d+)/download$#', $path, $m)) {
            if ($method === 'GET') {
                $docCtrl->download($user, (int)$m[1]);
            }
        }
        if (preg_match('#^/documents/(\d+)$#', $path, $m)) {
            if ($method === 'DELETE') {
                $docCtrl->delete($user, (int)$m[1]);
            }
        }

        if ($method === 'GET' && $path === '/utilisateurs') {
            $userCtrl->list($user);
        }
        if ($method === 'POST' && $path === '/utilisateurs') {
            $userCtrl->create($user);
        }

        Response::json(['error' => 'Route introuvable', 'path' => $path], 404);
    }
}
