<?php

declare(strict_types=1);

namespace Rastre;

final class Response
{
    public static function json(mixed $data, int $status = 200): never
    {
        http_response_code($status);
        header('Content-Type: application/json; charset=utf-8');
        echo json_encode($data, JSON_UNESCAPED_UNICODE | JSON_UNESCAPED_SLASHES);
        exit;
    }

    public static function csv(string $filename, string $content): never
    {
        http_response_code(200);
        header('Content-Type: text/csv; charset=utf-8');
        header('Content-Disposition: attachment; filename="' . $filename . '"');
        header('Cache-Control: no-store');
        // BOM UTF-8 pour Excel
        echo "\xEF\xBB\xBF" . $content;
        exit;
    }

    public static function file(string $path, string $downloadName, ?string $mime = null): never
    {
        if (!is_file($path)) {
            self::json(['error' => 'Fichier introuvable'], 404);
        }
        http_response_code(200);
        header('Content-Type: ' . ($mime ?: 'application/octet-stream'));
        header('Content-Length: ' . (string)filesize($path));
        header('Content-Disposition: attachment; filename="' . str_replace('"', '', $downloadName) . '"');
        header('Cache-Control: no-store');
        readfile($path);
        exit;
    }
}
