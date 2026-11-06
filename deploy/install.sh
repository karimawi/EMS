#!/usr/bin/env bash
# Installs EFG Events on a Linux server (Ubuntu or Debian) with one command, from a clone of the repository:
#
#   sudo ./deploy/install.sh                      http://<the server's address>
#   sudo ./deploy/install.sh events.example.com   https://events.example.com (point the domain at the server first)
#
# Run it again after a `git pull` to update. The data and the settings in .env stay as they are.
set -euo pipefail
cd "$(dirname "$0")/.."

domain="${1:-}"

say() { printf '\n\033[1;32m%s\033[0m\n' "$*"; }
fail() { printf '\n\033[1;31m%s\033[0m\n' "$*" >&2; exit 1; }

# Sets KEY=value in .env, replacing the line if it's already there.
set_setting() {
  if grep -q "^$1=" .env; then sed -i "s|^$1=.*|$1=$2|" .env; else printf '%s=%s\n' "$1" "$2" >> .env; fi
}

[ "$(id -u)" -eq 0 ] || fail "Run it with sudo, so it can install Docker and open ports 80 and 443."

# SQL Server only ships for x86-64 and won't start with less than 2 GB of memory.
[ "$(uname -m)" = x86_64 ] || fail "This server is $(uname -m). SQL Server needs an x86-64 (Intel or AMD) server."
memory_mb=$(( $(awk '/MemTotal/ { print $2 }' /proc/meminfo) / 1024 ))
[ "$memory_mb" -ge 1900 ] || fail "This server has ${memory_mb} MB of memory. SQL Server needs at least 2 GB, and 4 GB is comfortable."

if ! command -v docker >/dev/null 2>&1; then
  say "Installing Docker…"
  curl -fsSL https://get.docker.com | sh
fi

if [ ! -f .env ]; then
  say "Creating .env with a new database password…"
  # Letters and digits only, so it's safe in a connection string, plus one of each kind SQL Server insists on.
  password="$(head -c 48 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | cut -c1-28)Aa1"
  cp .env.example .env
  set_setting EMS_DB_PASSWORD "$password"
  chmod 600 .env
fi

set_setting EMS_HTTP_PORT 80
set_setting EMS_HTTPS_PORT 443
set_setting EMS_SITE_ADDRESS "${domain:-:80}"

if command -v ufw >/dev/null 2>&1 && ufw status | grep -q "Status: active"; then
  ufw allow 80/tcp >/dev/null
  ufw allow 443/tcp >/dev/null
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
  say "EFG Events is running at http://${address}"
fi
echo "If the page doesn't open, allow ports 80 and 443 in your provider's firewall."
