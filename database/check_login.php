<?php

declare(strict_types=1);

require dirname(__DIR__) . '/api/bootstrap.php';

$config = require dirname(__DIR__) . '/api/config.php';
$pdo = Rastre\Database::connection($config['db']);

$password = 'admin123';
$stmt = $pdo->query('SELECT login, mot_de_passe, actif FROM utilisateur ORDER BY id');
$count = 0;

while ($row = $stmt->fetch()) {
    $count++;
    $ok = password_verify($password, $row['mot_de_passe']) ? 'OK' : 'FAIL';
    echo $row['login'] . ' actif=' . $row['actif'] . ' verify=' . $ok . PHP_EOL;
}

if ($count === 0) {
    echo "AUCUN_UTILISATEUR\n";
    exit(2);
}

// Reset hashes if needed
$needReset = false;
$stmt = $pdo->query('SELECT login, mot_de_passe FROM utilisateur');
while ($row = $stmt->fetch()) {
    if (!password_verify($password, $row['mot_de_passe'])) {
        $needReset = true;
        break;
    }
}

if ($needReset) {
    $hash = password_hash($password, PASSWORD_DEFAULT);
    $upd = $pdo->prepare('UPDATE utilisateur SET mot_de_passe = :h, actif = 1');
    $upd->execute(['h' => $hash]);
    echo "RESET_OK password=admin123\n";
} else {
    echo "HASHES_OK\n";
}
