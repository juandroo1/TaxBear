#!/usr/bin/env bash
# Backup und Wiederherstellung der DB in Produktion (Task 6.2, AK-8.2; README, «Backup und Wiederherstellung»).
# Läuft im Dienst «backup» aus docker-compose.prod.yml, im selben Image wie die DB. Die Verbindung kommt aus PGHOST,
# PGUSER, PGPASSWORD und PGDATABASE, die Zeitzone aus TZ.
#
#   daily           Standard: ein Backup beim Start, danach jede Nacht um 03:00; scheitert eines, stündlich ein neuer
#                   Versuch. Räumt nach jedem Versuch und mindestens stündlich auf, damit jedes Backup spätestens
#                   14 Tage nach seiner Entstehung verschwindet, auch eines vom Start oder von Hand.
#   once            ein Backup jetzt, danach aufräumen
#   list            die Backups mit Zeitpunkt (im Namen) und Grösse
#   restore DATEI   ersetzt den ganzen Inhalt der DB durch das Backup DATEI aus dem Ordner der Backups; web und
#                   backup müssen gestoppt sein
#   check           Healthcheck: Es gibt ein Backup, das jünger als 26 Stunden ist.
set -euo pipefail

readonly dir=/backups
readonly daily_at=03:00
# Eine Stunde weniger als 14 Tage, weil höchstens eine Stunde bis zur nächsten Aufräumung vergeht.
readonly delete_after_minutes=$((14 * 24 * 60 - 60))
readonly healthy_minutes=$((26 * 60))

# Als root gestartet: Ordner und Backups an postgres übergeben, auch Backups, die jemand hineinkopiert hat, und als
# postgres weiter, auch beim Healthcheck.
if [[ $(id -u) == 0 ]]; then
  chown postgres:postgres "$dir"
  chmod 700 "$dir"
  find "$dir" -maxdepth 1 -type f \( ! -user postgres -o -perm /077 \) -exec chown postgres:postgres {} + \
    -exec chmod 600 {} +
  exec gosu postgres bash "$0" "$@"
fi

log() { echo "$(date '+%F %T') $*"; }

backup() {
  local name tmp=''
  name="taxbear-$(date +%Y-%m-%d-%H%M%S).dump"
  # Erst unter einem anderen Namen, damit ein abgebrochenes Backup nie wie ein fertiges aussieht. mktemp legt die Datei
  # nur für postgres lesbar an (600), pg_dump und mv behalten das: Backups enthalten die Meldungen und die Schlüssel
  # von Data Protection.
  if ! tmp=$(mktemp "$dir/.taxbear-XXXXXX.partial") || ! pg_dump --format=custom --file="$tmp" ||
    ! mv -- "$tmp" "$dir/$name"; then
    [[ -z $tmp ]] || rm -f -- "$tmp"
    log "Backup fehlgeschlagen."
    return 1
  fi
  log "Backup gespeichert: $name ($(stat --format=%s "$dir/$name") Bytes)"
}

# Löscht Backups, die bald 14 Tage alt sind, und Reste abgebrochener Backups.
prune() {
  local deleted name
  if ! deleted=$(find "$dir" -maxdepth 1 -type f \( -name 'taxbear-*.dump' -mmin +$delete_after_minutes -o \
    -name '.taxbear-*.partial' -mmin +60 \) -delete -printf '%f\n'); then
    log "Aufräumen fehlgeschlagen; alte Backups sind vielleicht noch da."
    return 1
  fi
  for name in $deleted; do
    log "Gelöscht: $name"
  done
}

# Zeitpunkt des nächsten Backups nach Plan, in Sekunden seit 1970.
next_run() {
  local today
  today=$(date --date="today $daily_at" +%s)
  if ((today > $(date +%s))); then
    echo "$today"
  else
    date --date="tomorrow $daily_at" +%s
  fi
}

daily() {
  # docker compose stop: sofort und mit Exitcode 0 beenden, statt nach der Wartezeit von Docker abgeschossen zu werden.
  trap 'exit 0' TERM INT
  local due=0 seconds
  while true; do
    if (($(date +%s) >= due)); then
      if backup; then
        due=$(next_run)
      else
        log "Neuer Versuch in einer Stunde."
        due=$(($(date +%s) + 3600))
      fi
    fi
    # Ein Fehler beim Aufräumen steht im Log. Der Dienst läuft trotzdem weiter: Beendet er sich, startet Docker ihn neu,
    # und bei jedem Start entstünde ein weiteres Backup.
    prune || :
    seconds=$((due - $(date +%s)))
    ((seconds < 3600)) || seconds=3600
    ((seconds > 0)) || seconds=0
    sleep "$seconds" &
    wait $!
  done
}

once() {
  local status=0
  backup || status=$?
  prune || status=$?
  return "$status"
}

list() {
  local found
  found=$(find "$dir" -maxdepth 1 -type f -name 'taxbear-*.dump' -printf '%f %10s Bytes\n' | LC_ALL=C sort)
  echo "${found:-Keine Backups.}"
}

restore() {
  local file=${1:-} service sql status=0
  if [[ -z $file ]]; then
    echo "Aufruf: restore DATEI; die Backups zeigt «list»." >&2
    return 2
  fi
  # Nur Dateien aus dem Ordner der Backups, auch wenn der Aufruf einen Pfad nennt.
  file=$(basename -- "$file")
  if [[ ! -f $dir/$file ]]; then
    echo "Das Backup $file gibt es nicht; die Backups zeigt «list»." >&2
    return 1
  fi

  # Solange web oder backup laufen, haben ihre Namen im Netz backend eine Adresse; dieser Container aus «docker compose
  # run» hat keinen. Offene Verbindungen zur DB zeigen das nicht sicher: web schliesst ruhende nach fünf Minuten.
  for service in web backup; do
    if getent hosts "$service" > /dev/null; then
      echo "$service läuft noch. Zuerst: docker compose stop web backup" >&2
      return 1
    fi
  done

  # Zuerst das ganze Backup lesen: Bräche pg_restore mitten im Einspielen ab, bestätigte psql sonst den Teil davor.
  sql=$(mktemp)
  if ! pg_restore --no-owner --file="$sql" "$dir/$file"; then
    rm -f -- "$sql"
    echo "Das Backup $file lässt sich nicht lesen; die Datenbank ist unverändert." >&2
    return 1
  fi

  # In einer Transaktion: alles im Schema public löschen, das Schema wie in einer neuen Datenbank anlegen und das Backup
  # einspielen. Scheitert etwas, bleibt die Datenbank wie vorher. Anders als mit pg_restore --clean bleiben keine
  # Tabellen zurück, die erst eine spätere Migration angelegt hat; web legt sie beim Start wieder an.
  psql --no-psqlrc --quiet --single-transaction --set=ON_ERROR_STOP=1 --output=/dev/null \
    --command='SET client_min_messages = warning' \
    --command='DROP SCHEMA public CASCADE' \
    --command='CREATE SCHEMA public AUTHORIZATION pg_database_owner' \
    --command="COMMENT ON SCHEMA public IS 'standard public schema'" \
    --command='GRANT USAGE ON SCHEMA public TO PUBLIC' \
    --file="$sql" || status=$?
  rm -f -- "$sql"
  if ((status != 0)); then
    echo "Wiederherstellung fehlgeschlagen; die Datenbank ist unverändert." >&2
    return "$status"
  fi
  log "Wiederhergestellt aus $file. Weiter mit: docker compose up -d"
}

check() {
  if [[ -n $(find "$dir" -maxdepth 1 -type f -name 'taxbear-*.dump' -mmin -$healthy_minutes -print -quit) ]]; then
    echo "Es gibt ein Backup, das jünger als 26 Stunden ist."
  else
    echo "Kein Backup in den letzten 26 Stunden."
    return 1
  fi
}

case ${1:-daily} in
  daily) daily ;;
  once) once ;;
  list) list ;;
  restore) restore "${2:-}" ;;
  check) check ;;
  *)
    echo "Unbekannter Befehl «$1»; möglich sind daily, once, list, restore DATEI und check." >&2
    exit 2
    ;;
esac
