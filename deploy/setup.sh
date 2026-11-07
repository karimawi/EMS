#!/usr/bin/env bash
# Sets up EFG Events with Docker: asks a few questions, writes .env, then builds and starts everything.
#
#   ./deploy/setup.sh                 on your own machine (Docker Desktop, or Docker on Linux)
#   ./deploy/setup.sh --defaults      no questions: a new random password, the demo event, http://localhost:8080
#   ./deploy/setup.sh --no-start      write .env only
#
# deploy/install.sh runs it with --server on a fresh Linux server, where it suggests ports 80 and 443. Run it again
# whenever you like: it starts from the settings already in .env, and the data in the database stays as it is.
# On Windows, use deploy/setup.ps1.
set -euo pipefail
cd "$(dirname "$0")/.."

# Filled in by the questions below.
password="" domain="" http_port="" https_port="" event_name="" event_date="" time_zone="" country_code="" folder="" token="" report_server=""

server=false
defaults=false
start=true
domain=""
while [ $# -gt 0 ]; do
  case "$1" in
    --server) server=true ;;
    --defaults) defaults=true ;;
    --no-start) start=false ;;
    --domain) domain="${2:-}"; shift ;;
    -h | --help) sed -n '2,11p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) printf 'Unknown option: %s (see --help)\n' "$1" >&2; exit 2 ;;
  esac
  shift
done

bold() { printf '\033[1m%s\033[0m\n' "$*"; }
say() { printf '\n\033[1;32m%s\033[0m\n' "$*"; }
warn() { printf '\033[33m%s\033[0m\n' "$*"; }
fail() { printf '\n\033[1;31m%s\033[0m\n' "$*" >&2; exit 1; }

# --- Reading and writing .env ------------------------------------------------------------------------------------------

# The value of KEY in .env, without the quotes setup may have put around it.
get_setting() {
  [ -f .env ] || return 0
  local value
  value="$(sed -n "s/^$1=//p" .env | tail -n 1)"
  value="${value%\"}"; value="${value#\"}"; value="${value%\'}"; value="${value#\'}"
  printf '%s' "$value"
}

# Sets KEY=value in .env, keeping the comments around it. Values with spaces go in single quotes, which Compose reads
# literally.
set_setting() {
  local line
  if [[ "$2" =~ ^[A-Za-z0-9_.:/@%^*+~!,-]*$ ]]; then line="$1=$2"; else line="$1='$2'"; fi
  if grep -q "^$1=" .env; then
    KEY="$1" LINE="$line" awk 'index($0, ENVIRON["KEY"] "=") == 1 { print ENVIRON["LINE"]; next } { print }' .env > .env.tmp
    mv .env.tmp .env
  else
    printf '%s\n' "$line" >> .env
  fi
}

# --- Asking ----------------------------------------------------------------------------------------------------------

# ask VAR "Question" "default": Enter keeps the default. With --defaults, nothing is asked.
ask() {
  local answer=""
  if ! $defaults; then
    read -r -p "$2${3:+ [$3]}: " answer || true
  fi
  printf -v "$1" '%s' "${answer:-$3}"
}

# yes_no "Question" Y|N: true for yes.
yes_no() {
  local answer=""
  if ! $defaults; then
    read -r -p "$1 [$( [ "$2" = Y ] && echo Y/n || echo y/N )]: " answer || true
  fi
  case "${answer:-$2}" in [Yy]*) return 0 ;; *) return 1 ;; esac
}

# A password SQL Server accepts, and that's safe in .env and in a connection string.
password_problem() {
  local password="$1" kinds=0
  [ "${#password}" -ge 8 ] || { echo "It needs at least 8 characters."; return; }
  [[ "$password" =~ ^[A-Za-z0-9_.!@%^*+~-]+$ ]] || { echo "Use only letters, digits and _ - . ! @ % ^ * + ~"; return; }
  [[ "$password" =~ [A-Z] ]] && kinds=$((kinds + 1))
  [[ "$password" =~ [a-z] ]] && kinds=$((kinds + 1))
  [[ "$password" =~ [0-9] ]] && kinds=$((kinds + 1))
  [[ "$password" =~ [^A-Za-z0-9] ]] && kinds=$((kinds + 1))
  [ "$kinds" -ge 3 ] || echo "Mix at least three of: upper case, lower case, digits, symbols."
}

new_password() { printf '%sAa1' "$(head -c 48 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | cut -c1-28)"; }

port_ok() { [[ "$1" =~ ^[0-9]+$ ]] && [ "$1" -ge 1 ] && [ "$1" -le 65535 ]; }

# --- Checks ------------------------------------------------------------------------------------------------------------

command -v docker >/dev/null 2>&1 || fail "Docker isn't installed. Get Docker Desktop (Mac or Windows) or Docker Engine (Linux) first; on a fresh Linux server, sudo ./deploy/install.sh installs it for you."
docker compose version >/dev/null 2>&1 || fail "Docker Compose v2 isn't available ('docker compose'). Update Docker, then run this again."
docker info >/dev/null 2>&1 || fail "Docker isn't running, or you may not use it. Start Docker Desktop, or run this with sudo."

# The database volume outlives .env: if it's there, SQL Server already has a password.
project="${COMPOSE_PROJECT_NAME:-$(sed -n 's/^name: *//p' docker-compose.yml | head -n 1)}"
database_exists=false
if [ -n "$(docker volume ls -q --filter "label=com.docker.compose.project=${project:-efg-events}" --filter "label=com.docker.compose.volume=db-data")" ]; then
  database_exists=true
fi

bold "EFG Events setup"
if [ -f .env ]; then
  echo "Found .env from an earlier setup: Enter keeps each of its settings."
else
  cp .env.example .env
  chmod 600 .env
  echo "Press Enter to take the suggestion in [brackets]."
fi

# --- The questions ---------------------------------------------------------------------------------------------------

say "Database"
current_password="$(get_setting EMS_DB_PASSWORD)"
[ "$current_password" = "Change_me_to_something_long_1" ] && current_password=""
if $database_exists && [ -n "$current_password" ]; then
  echo "The database already exists, so it keeps its password (SQL Server would refuse a new one)."
  password="$current_password"
elif $database_exists; then
  $defaults && fail "The database already exists, but .env has no password for it. Run this without --defaults to enter it."
  warn "The database already exists, but .env has no password for it. Enter the one it was created with."
  read -r -s -p "Database password: " password; echo
else
  while true; do
    if [ -n "$current_password" ]; then hint="Enter to keep the one in .env"; else hint="Enter to make up a strong one"; fi
    if $defaults; then password=""; else read -r -s -p "Database password ($hint): " password; echo; fi
    if [ -z "$password" ] && [ -n "$current_password" ]; then password="$current_password"; break; fi
    if [ -z "$password" ]; then password="$(new_password)"; echo "Made up a 31-character password; it's in .env."; break; fi
    problem="$(password_problem "$password")"
    [ -z "$problem" ] && break
    warn "$problem"
  done
fi
set_setting EMS_DB_PASSWORD "$password"

if $database_exists; then
  echo "The database has its data already, so the demo setting only matters if it's ever empty again."
fi
if yes_no "Start with the demo event (hotels, investors, presenters and meetings to try things with)?" \
  "$( [ "$(get_setting EMS_SAMPLE_DATA)" = false ] && echo N || echo Y )"; then
  set_setting EMS_SAMPLE_DATA true
else
  set_setting EMS_SAMPLE_DATA false
fi

say "Address"
current_site="$(get_setting EMS_SITE_ADDRESS)"
[ -z "$domain" ] && [ "$current_site" != ":80" ] && domain="$current_site"
ask domain "Domain name for HTTPS, like events.example.com (Enter for plain HTTP)" "$domain"
domain="${domain#http://}"; domain="${domain#https://}"; domain="${domain%%/*}"
if [ -n "$domain" ] && [ "$domain" != ":80" ]; then
  set_setting EMS_SITE_ADDRESS "$domain"
  echo "HTTPS needs ports 80 and 443 open to the internet, and $domain pointed at this machine."
  http_port=80; https_port=443
else
  set_setting EMS_SITE_ADDRESS ":80"
  domain=""
  if $server; then suggested_http=80; suggested_https=443; else suggested_http=8080; suggested_https=8443; fi
  current_http="$(get_setting EMS_HTTP_PORT)"; current_https="$(get_setting EMS_HTTPS_PORT)"
  if $server && [ "$current_http" = 8080 ]; then current_http=""; current_https=""; fi
  while true; do
    ask http_port "Port to open it on" "${current_http:-$suggested_http}"
    port_ok "$http_port" && break
    warn "That isn't a port number (1-65535)."
  done
  https_port="${current_https:-$suggested_https}"
fi
set_setting EMS_HTTP_PORT "$http_port"
set_setting EMS_HTTPS_PORT "$https_port"

say "The event"
ask event_name "Event name, for invites and confirmations" "$(get_setting EMS_EVENT_NAME)"
set_setting EMS_EVENT_NAME "$(printf '%s' "${event_name:-EFG Holding investor meetings}" | tr -d "'\"\\\\\$\`")"

while true; do
  ask event_date "First day of the event, YYYY-MM-DD (Enter for today)" "$(get_setting EMS_EVENT_DATE)"
  if [ -z "$event_date" ] || { [[ "$event_date" =~ ^[0-9]{4}-[0-9]{2}-[0-9]{2}$ ]] && date -d "$event_date" >/dev/null 2>&1; } \
    || { [[ "$event_date" =~ ^[0-9]{4}-[0-9]{2}-[0-9]{2}$ ]] && date -j -f %Y-%m-%d "$event_date" >/dev/null 2>&1; }; then
    break
  fi
  warn "Write the date like 2026-11-19."
done
set_setting EMS_EVENT_DATE "$event_date"

while true; do
  ask time_zone "Time zone of the meetings" "$(get_setting EMS_TIME_ZONE)"
  time_zone="${time_zone:-Africa/Cairo}"
  if [ ! -d /usr/share/zoneinfo ] || [ -f "/usr/share/zoneinfo/$time_zone" ]; then break; fi
  warn "There's no time zone called $time_zone. Use a name like Africa/Cairo or Europe/London."
done
set_setting EMS_TIME_ZONE "$time_zone"

while true; do
  ask country_code "Calling code of the country most numbers are from, without +" "$(get_setting EMS_COUNTRY_CODE)"
  country_code="${country_code#+}"; country_code="${country_code:-20}"
  [[ "$country_code" =~ ^[0-9]{1,3}$ ]] && break
  warn "A calling code is 1 to 3 digits, like 20 for Egypt or 44 for the UK."
done
set_setting EMS_COUNTRY_CODE "$country_code"

if yes_no "Set the optional extras (SSIS folders, a logo.dev key, SSRS)?" N; then
  say "Optional"
  for key in EMS_SSIS_INBOX EMS_SSIS_PARTICIPANT_INBOX; do
    label="Folder on this machine for hotel CSV files waiting for SSIS"
    [ "$key" = EMS_SSIS_PARTICIPANT_INBOX ] && label="Folder for investor and presenter CSV files waiting for SSIS"
    ask folder "$label (Enter for a Docker volume)" "$(get_setting "$key")"
    if [ -n "$folder" ]; then
      mkdir -p "$folder" && { chown 1654:1654 "$folder" 2>/dev/null || chmod 777 "$folder" 2>/dev/null || true; }
    fi
    set_setting "$key" "$folder"
  done
  while true; do
    ask token "logo.dev publishable key, pk_... (Enter for none)" "$(get_setting EMS_LOGO_DEV_TOKEN)"
    [ -z "$token" ] || [[ "$token" =~ ^pk_[A-Za-z0-9_-]+$ ]] && break
    warn "A publishable key starts with pk_."
  done
  set_setting EMS_LOGO_DEV_TOKEN "$token"
  ask report_server "SSRS web service, like http://reports.example.com/ReportServer (Enter for none)" "$(get_setting EMS_REPORT_SERVER_URL)"
  set_setting EMS_REPORT_SERVER_URL "$report_server"
fi

chmod 600 .env

# --- Starting ----------------------------------------------------------------------------------------------------------

if [ -n "$domain" ]; then address="https://$domain"
elif [ "$http_port" = 80 ]; then address="http://localhost"
else address="http://localhost:$http_port"; fi

say "Saved the settings in .env"
if ! $start; then exit 0; fi
if ! yes_no "Build and start EFG Events now?" Y; then
  echo "Start it later with: docker compose up -d --build"
  exit 0
fi

say "Starting EFG Events. The first run downloads SQL Server and builds the app, which takes a few minutes…"
docker compose up --detach --build --wait --wait-timeout 900

say "EFG Events is running at $address"
cat <<EOF
Handy commands, from this folder:
  docker compose exec web ems-demo status   what's in the database, and the saved demo
  docker compose exec web ems-demo clear    put the demo aside and start the real event empty
  docker compose exec web ems-demo load     bring the demo back into an empty database
  docker compose exec web ems-demo save     make what's in the database now the demo
  ./deploy/backup.sh                        back up the database to backups/
  docker compose logs -f web                follow the app's log
EOF
