$ErrorActionPreference = 'Stop'
# Compose ищет файл проекта в папке сценария.
Push-Location -LiteralPath $PSScriptRoot
try {
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
        throw 'Docker Desktop требуется для запуска базы Northwind.'
    }

    $dumpPath = Join-Path $PSScriptRoot 'database\northwind.sql'
    # Загружаем дамп Northwind, если его ещё нет в папке database.
    if (-not (Test-Path -LiteralPath $dumpPath -PathType Leaf)) {
        $uri = 'https://raw.githubusercontent.com/pthom/northwind_psql/master/northwind.sql'
        $content = (Invoke-WebRequest -UseBasicParsing -Uri $uri).Content
        if ($content -notmatch 'CREATE TABLE shippers' -or $content -notmatch 'INSERT INTO shippers') {
            throw 'Не удалось получить SQL-файл Northwind.'
        }
        # PostgreSQL 16 не использует настройку default_with_oids.
        $content = $content -replace '(?m)^SET default_with_oids = false;\r?\n', ''
        [IO.File]::WriteAllText($dumpPath, $content, [Text.UTF8Encoding]::new($false))
    }

    # Ждём готовности PostgreSQL по проверке из docker-compose.yml.
    docker compose up -d --wait
    if ($LASTEXITCODE -ne 0) {
        throw 'Не удалось запустить Northwind. Проверьте, запущен ли Docker Desktop.'
    }
} finally {
    Pop-Location
}
