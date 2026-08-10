<?php

declare(strict_types=1);

use Rastre\Router;

require dirname(__DIR__) . '/bootstrap.php';

$config = require dirname(__DIR__) . '/config.php';

header('Access-Control-Allow-Origin: ' . ($config['cors_origin'] ?? '*'));
header('Access-Control-Allow-Headers: Authorization, Content-Type');
header('Access-Control-Allow-Methods: GET, POST, PUT, PATCH, DELETE, OPTIONS');

if ($_SERVER['REQUEST_METHOD'] === 'OPTIONS') {
    http_response_code(204);
    exit;
}

$uri = parse_url($_SERVER['REQUEST_URI'] ?? '/', PHP_URL_PATH) ?: '/';
$baseCandidates = [
    '/rastre/api/public',
    '/api/public',
    '/rastre/api',
    '/api',
];
foreach ($baseCandidates as $base) {
    if (str_starts_with($uri, $base)) {
        $uri = substr($uri, strlen($base)) ?: '/';
        break;
    }
}
$uri = '/' . trim($uri, '/');
if ($uri !== '/') {
    // keep leading slash, no trailing
    $uri = rtrim($uri, '/') ?: '/';
}

$method = strtoupper($_SERVER['REQUEST_METHOD'] ?? 'GET');

(new Router($config))->dispatch($method, $uri === '' ? '/' : $uri);
