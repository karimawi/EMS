#!/usr/bin/env bash
# Installs EFG Events on a Linux server (Ubuntu or Debian) with one command, from a clone of the repository:
#
#   sudo ./deploy/install.sh                      http://<the server's address>
#   sudo ./deploy/install.sh events.example.com   https://events.example.com (point the domain at the server first)
#
# It installs Docker if it's missing, then asks deploy/setup.sh's questions (database password, demo data, address,
# the event) with server answers suggested; without a terminal, it takes them all. Run it again after a `git pull` to
# update: Enter keeps every setting, and the data stays as it is.
set -euo pipefail
cd "$(dirname "$0")/.."

domain="${1:-}"

say() { printf '\n\033[1;32m%s\033[0m\n' "$*"; }
fail() { printf '\n\033[1;31m%s\033[0m\n' "$*" >&2; exit 1; }

[ "$(id -u)" -eq 0 ] || fail "Run it with sudo, so it can install Docker and open ports 80 and 443."

# SQL Server only ships for x86-64 and won't start with less than 2 GB of memory.
[ "$(uname -m)" = x86_64 ] || fail "This server is $(uname -m). SQL Server needs an x86-64 (Intel or AMD) server."
memory_mb=$(( $(awk '/MemTotal/ { print $2 }' /proc/meminfo) / 1024 ))
[ "$memory_mb" -ge 1900 ] || fail "This server has ${memory_mb} MB of memory. SQL Server needs at least 2 GB, and 4 GB is comfortable."

if ! command -v docker >/dev/null 2>&1; then
  say "Installing Docker…"
  curl -fsSL https://get.docker.com | sh
fi

setup_options=(--server --no-start)
[ -n "$domain" ] && setup_options+=(--domain "$domain")
[ -t 0 ] || setup_options+=(--defaults)
./deploy/setup.sh "${setup_options[@]}"

setting() { sed -n "s/^$1=//p" .env | tail -n 1 | tr -d "'\""; }
http_port="$(setting EMS_HTTP_PORT)"
https_port="$(setting EMS_HTTPS_PORT)"
site="$(setting EMS_SITE_ADDRESS)"
[ "$site" = ":80" ] && domain="" || domain="$site"

if command -v ufw >/dev/null 2>&1 && ufw status | grep -q "Status: active"; then
  ufw allow "${http_port:-80}/tcp" >/dev/null
  ufw allow "${https_port:-443}/tcp" >/dev/null
fi

say "Starting EFG Events. The first run downloads SQL Server and builds the app, which takes a few minutes…"
docker compose up --detach --build --wait --wait-timeout 900

address="$(curl -4 -fsS --max-time 5 https://api.ipify.org 2>/dev/null || hostname -I | awk '{ print $1 }')"
if [ -n "$domain" ]; then
  resolved="$(getent ahostsv4 "$domain" | awk '{ print $1; exit }' || true)"
  say "EFG Events is running at https://${domain}"
  if [ "$resolved" != "$address" ]; then
    echo "Note: ${domain} points at '${resolved:-nothing}', not this server (${address}). HTTPS starts working once it does."
  fi
else
  say "EFG Events is running at http://${address}$( [ "${http_port:-80}" = 80 ] || printf ':%s' "$http_port")"
fi
echo "If the page doesn't open, allow ports ${http_port:-80} and ${https_port:-443} in your provider's firewall."
echo "Demo data: sudo docker compose exec web ems-demo status | clear | load | save"
