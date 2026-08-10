<?php

declare(strict_types=1);

/**
 * Crée un compte administrateur.
 *
 * Usage :
 *   php database/create_admin.php <login> <mot_de_passe> <nom> <prenom>
 *
 * Exemple :
 *   php database/create_admin.php jean.dupont MonMotDePasse Dupont Jean
 */

if ($argc < 5) {
    fwrite(STDERR, "Usage: php database/create_admin.php <login> <mot_de_passe> <nom> <prenom>\n");
    exit(1);
}

[, $login, $password, $nom, $prenom] = $argv;
$login = strtolower(trim($login));
$nom = trim($nom);
$prenom = trim($prenom);

if ($login === '' || strlen($password) < 6 || $nom === '' || $prenom === '') {
    fwrite(STDERR, "Paramètres invalides (login requis, mot de passe ≥ 6 caractères, nom/prénom requis).\n");
    exit(1);
}

require dirname(__DIR__) . '/api/bootstrap.php';
$config = require dirname(__DIR__) . '/api/config.php';
$pdo = Rastre\Database::connection($config['db']);

$exists = $pdo->prepare('SELECT id FROM utilisateur WHERE login = :login LIMIT 1');
$exists->execute(['login' => $login]);
if ($exists->fetch()) {
    fwrite(STDERR, "Le login \"$login\" existe déjà.\n");
    exit(1);
}

$hash = password_hash($password, PASSWORD_DEFAULT);
$stmt = $pdo->prepare(
    'INSERT INTO utilisateur (login, mot_de_passe, nom, prenom, role, actif)
     VALUES (:login, :pwd, :nom, :prenom, \'admin\', 1)'
);
$stmt->execute([
    'login' => $login,
    'pwd' => $hash,
    'nom' => $nom,
    'prenom' => $prenom,
]);

echo "Compte admin créé : $login ($prenom $nom)\n";
echo "Connectez-vous avec ce login et votre mot de passe.\n";
