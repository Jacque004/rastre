<?php

declare(strict_types=1);

/**
 * Installation CLI : php database/install.php
 * Crée la base, applique rastre.sql + seed.sql
 */

$host = getenv('RASTRE_DB_HOST') ?: '127.0.0.1';
$port = getenv('RASTRE_DB_PORT') ?: '3306';
$user = getenv('RASTRE_DB_USER') ?: 'root';
$pass = getenv('RASTRE_DB_PASS') !== false ? getenv('RASTRE_DB_PASS') : '';

$root = dirname(__DIR__);
$schema = file_get_contents($root . '/database/rastre.sql');
$seed = file_get_contents($root . '/database/seed.sql');

if ($schema === false || $seed === false) {
    fwrite(STDERR, "Impossible de lire rastre.sql / seed.sql\n");
    exit(1);
}

try {
    $pdo = new PDO(
        "mysql:host={$host};port={$port};charset=utf8mb4",
        $user,
        $pass,
        [PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION]
    );
} catch (PDOException $e) {
    fwrite(STDERR, 'Connexion MySQL échouée : ' . $e->getMessage() . "\n");
    exit(1);
}

$pdo->exec(
    'CREATE DATABASE IF NOT EXISTS rastre
     CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci'
);
$pdo->exec('USE rastre');

runSqlFile($pdo, $schema);
runSqlFile($pdo, $seed);

echo "Installation OK — base 'rastre' prête.\n";
echo "Comptes démo (mot de passe admin123) : admin, rh, lecteur\n";

function runSqlFile(PDO $pdo, string $sql): void
{
    // Retirer commentaires ligne
    $lines = preg_split("/\r\n|\n|\r/", $sql) ?: [];
    $buffer = '';
    foreach ($lines as $line) {
        if (preg_match('/^\s*--/', $line)) {
            continue;
        }
        $buffer .= $line . "\n";
    }

    foreach (array_filter(array_map('trim', explode(';', $buffer))) as $statement) {
        if ($statement === '') {
            continue;
        }
        $pdo->exec($statement);
    }
}
