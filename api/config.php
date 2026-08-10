<?php

declare(strict_types=1);

return [
    'db' => [
        'host' => getenv('RASTRE_DB_HOST') ?: '127.0.0.1',
        'port' => getenv('RASTRE_DB_PORT') ?: '3306',
        'name' => getenv('RASTRE_DB_NAME') ?: 'rastre',
        'user' => getenv('RASTRE_DB_USER') ?: 'root',
        'pass' => getenv('RASTRE_DB_PASS') !== false ? getenv('RASTRE_DB_PASS') : '',
        'charset' => 'utf8mb4',
    ],
    'token_ttl_hours' => 8,
    'cors_origin' => '*',
    'storage_path' => dirname(__DIR__) . DIRECTORY_SEPARATOR . 'storage' . DIRECTORY_SEPARATOR . 'documents',
    'upload_max_bytes' => 10 * 1024 * 1024, // 10 Mo
];
