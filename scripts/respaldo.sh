#!/usr/bin/env sh
# Restaurar: docker compose exec -T db pg_restore -U cotizador -d cotizador --clean < respaldos/<archivo>.dump
set -eu
mkdir -p respaldos
archivo="respaldos/cotizador-$(date +%Y%m%d-%H%M).dump"
docker compose exec -T db pg_dump -U cotizador -d cotizador -Fc > "$archivo"
echo "Respaldo creado: $archivo"
ls -1t respaldos/*.dump | tail -n +15 | xargs -r rm --
