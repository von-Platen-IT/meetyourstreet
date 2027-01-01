#!/bin/sh
PW=$(docker exec mys-mys-db-1 printenv POSTGRES_PASSWORD)
echo "laenge=${#PW}"
echo "erste3=$(printf '%s' "$PW" | cut -c1-3)"
