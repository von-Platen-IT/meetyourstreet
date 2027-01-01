#!/bin/sh
set -e
docker rm -f mys-test-db >/dev/null 2>&1 || true
docker run --rm -d --name mys-test-db -p 5436:5432 -e POSTGRES_PASSWORD=test -e POSTGRES_DB=mys_test postgres:19 >/dev/null
i=0
while [ $i -lt 30 ]; do
  if docker exec mys-test-db pg_isready -U postgres >/dev/null 2>&1; then
    break
  fi
  i=$((i+1))
  sleep 1
done
export MYS_TEST_CONNECTION="Host=localhost;Port=5436;Database=mys_test;Username=postgres;Password=test"
dotnet test --solution Mys.slnx "$@"
rc=$?
docker rm -f mys-test-db >/dev/null 2>&1 || true
exit $rc
