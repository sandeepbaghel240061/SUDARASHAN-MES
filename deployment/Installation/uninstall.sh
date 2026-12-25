#!/usr/bin/env bash
# Removes the SUDARASHAN-MES systemd services and program files. The databases are never touched.
#   sudo ./uninstall.sh [--remove-data] [--install-dir DIR] [--dry-run]
# --remove-data also deletes /etc/sudarashan-mes (settings, signing key) and /var/lib/sudarashan-mes (cookie keys).
set -euo pipefail

install_dir="/opt/sudarashan-mes"
remove_data="false"
dry_run="false"
while [[ $# -gt 0 ]]; do
  case "$1" in
    --remove-data) remove_data="true"; shift ;;
    --install-dir) install_dir="$2"; shift 2 ;;
    --dry-run) dry_run="true"; shift ;;
    *) echo "Unknown option $1" >&2; exit 2 ;;
  esac
done

run() { if [[ "${dry_run}" == "true" ]]; then echo "[dry run] $*"; else "$@"; fi; }
if [[ "${dry_run}" != "true" && "${EUID}" -ne 0 ]]; then echo "Run as root (or use --dry-run)." >&2; exit 1; fi

for name in mes-configuration-manager mes-gpm mes-processbuilder mes-web mes-api; do
  if [[ -f "/etc/systemd/system/${name}.service" ]]; then
    run systemctl disable --now "${name}" || true
    run rm -f "/etc/systemd/system/${name}.service"
    echo "Removed service ${name}"
  fi
done
run systemctl daemon-reload || true
run rm -rf "${install_dir:?}"
if [[ "${remove_data}" == "true" ]]; then
  run rm -rf /etc/sudarashan-mes /var/lib/sudarashan-mes
  run userdel sudarashan-mes || true
fi
echo "Done. The databases were not changed."
