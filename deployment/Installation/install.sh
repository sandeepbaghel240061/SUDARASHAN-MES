#!/usr/bin/env bash
# Installs SUDARASHAN-MES on a Linux server as systemd services. Run from the unpacked release package
# (built for linux-x64) as root.
#
#   sudo ./install.sh \
#     --provider PostgreSql \
#     --connection 'Host=localhost;Database=sudarashan_mes;Username=mes;Password=...' \
#     --archive-connection 'Host=localhost;Database=sudarashan_mes_archive;Username=mes;Password=...' \
#     --admin-password-file /root/mes-admin-password.txt
#
# Options:
#   --provider SqlServer|PostgreSql|Oracle   database provider (default PostgreSql)
#   --connection TEXT                 live database connection string (required)
#   --archive-connection TEXT         history database connection string (optional)
#   --admin-password-file FILE        file holding the first administrator password (required)
#   --jwt-signing-key-file FILE       32+ characters; generated and kept in /etc/sudarashan-mes when left out
#   --install-dir DIR                 default /opt/sudarashan-mes
#   --api-port N --web-port N --builder-port N --gpm-port N     defaults 5101, 5100, 5102, 5103
#   --skip-process-builder --skip-global-process-manager
#   --demo-data                       demonstration data. Never in production.
#   --dry-run                         print what would be done and change nothing
set -euo pipefail

provider="PostgreSql"
connection=""
archive_connection=""
admin_password_file=""
jwt_key_file=""
install_dir="/opt/sudarashan-mes"
config_dir="/etc/sudarashan-mes"
data_dir="/var/lib/sudarashan-mes"
api_port=5101
web_port=5100
builder_port=5102
gpm_port=5103
cm_port=5104
skip_builder="false"
skip_gpm="false"
skip_cm="false"
demo_data="false"
dry_run="false"
service_user="sudarashan-mes"

usage() { sed -n '2,24p' "$0" | sed 's/^# \{0,1\}//'; exit "${1:-0}"; }

while [[ $# -gt 0 ]]; do
  case "$1" in
    --provider) provider="$2"; shift 2 ;;
    --connection) connection="$2"; shift 2 ;;
    --archive-connection) archive_connection="$2"; shift 2 ;;
    --admin-password-file) admin_password_file="$2"; shift 2 ;;
    --jwt-signing-key-file) jwt_key_file="$2"; shift 2 ;;
    --install-dir) install_dir="$2"; shift 2 ;;
    --api-port) api_port="$2"; shift 2 ;;
    --web-port) web_port="$2"; shift 2 ;;
    --builder-port) builder_port="$2"; shift 2 ;;
    --gpm-port) gpm_port="$2"; shift 2 ;;
    --skip-global-process-manager) skip_gpm="true"; shift ;;
    --skip-process-builder) skip_builder="true"; shift ;;
    --cm-port) cm_port="$2"; shift 2 ;;
    --skip-configuration-manager) skip_cm="true"; shift ;;
    --demo-data) demo_data="true"; shift ;;
    --dry-run) dry_run="true"; shift ;;
    -h|--help) usage 0 ;;
    *) echo "Unknown option $1" >&2; usage 2 ;;
  esac
done

run() {
  if [[ "${dry_run}" == "true" ]]; then
    echo "[dry run] $*"
  else
    "$@"
  fi
}

fail() { echo "Error: $*" >&2; exit 1; }

[[ "${provider}" == "SqlServer" || "${provider}" == "PostgreSql" || "${provider}" == "Oracle" ]] || fail "--provider must be SqlServer, PostgreSql or Oracle"
[[ -n "${connection}" ]] || fail "--connection is required"
[[ -n "${admin_password_file}" && -r "${admin_password_file}" ]] || fail "--admin-password-file is required and must be readable"
if [[ "${dry_run}" != "true" && "${EUID}" -ne 0 ]]; then fail "run as root (or use --dry-run)"; fi

package_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
for folder in api web; do
  [[ -d "${package_dir}/${folder}" ]] || fail "the folder '${folder}' is missing next to install.sh; run it from the release package"
done
command -v systemctl >/dev/null 2>&1 || [[ "${dry_run}" == "true" ]] || fail "systemd is required"

admin_password="$(tr -d '\r\n' < "${admin_password_file}")"

if [[ -n "${jwt_key_file}" ]]; then
  jwt_signing_key="$(tr -d '\r\n' < "${jwt_key_file}")"
elif [[ -r "${config_dir}/jwt-signing-key" ]]; then
  jwt_signing_key="$(tr -d '\r\n' < "${config_dir}/jwt-signing-key")"
else
  jwt_signing_key="$(head -c 48 /dev/urandom | base64 | tr -d '\n')"
  new_key="true"
fi
[[ "${#jwt_signing_key}" -ge 32 ]] || fail "the JWT signing key must be 32 characters or longer"

echo "Installing SUDARASHAN-MES to ${install_dir}"
if ! id "${service_user}" >/dev/null 2>&1; then
  run useradd --system --home-dir "${data_dir}" --shell /usr/sbin/nologin "${service_user}"
fi
run install -d -m 0755 "${install_dir}"
run install -d -m 0750 -o "${service_user}" -g "${service_user}" "${data_dir}" "${data_dir}/dataprotection" "${data_dir}/dataprotection-processbuilder" "${data_dir}/dataprotection-gpm" "${data_dir}/config"
run install -d -m 0750 -o root -g "${service_user}" "${config_dir}"

if [[ "${new_key:-false}" == "true" && "${dry_run}" != "true" ]]; then
  umask 077
  printf '%s' "${jwt_signing_key}" > "${config_dir}/jwt-signing-key"
fi

# write_environment_file NAME then KEY=VALUE lines on stdin. Readable by root and the service user only.
write_environment_file() {
  local file="${config_dir}/$1.env"
  if [[ "${dry_run}" == "true" ]]; then
    echo "[dry run] write ${file} (mode 0640, root:${service_user}) with $(grep -c . <<<"$2") settings"
    return
  fi
  umask 027
  printf '%s\n' "$2" > "${file}"
  chown "root:${service_user}" "${file}"
  chmod 0640 "${file}"
}

install_service() {
  local name="$1" folder="$2" executable="$3" description="$4"
  run rm -rf "${install_dir:?}/${folder}.new"
  run cp -a "${package_dir}/${folder}" "${install_dir}/${folder}.new"
  run chmod 0755 "${install_dir}/${folder}.new/${executable}"
  if [[ "${dry_run}" == "true" ]]; then
    echo "[dry run] replace ${install_dir}/${folder} and write /etc/systemd/system/${name}.service"
    return
  fi
  systemctl stop "${name}" 2>/dev/null || true
  rm -rf "${install_dir:?}/${folder}"
  mv "${install_dir}/${folder}.new" "${install_dir}/${folder}"
  cat > "/etc/systemd/system/${name}.service" <<UNIT
[Unit]
Description=${description}
After=network-online.target
Wants=network-online.target

[Service]
Type=notify
WorkingDirectory=${install_dir}/${folder}
ExecStart=${install_dir}/${folder}/${executable}
EnvironmentFile=${config_dir}/${name}.env
User=${service_user}
Group=${service_user}
Restart=on-failure
RestartSec=5
TimeoutStartSec=600
NoNewPrivileges=true
PrivateTmp=true
ProtectSystem=full
ProtectHome=true
ReadWritePaths=${data_dir}

[Install]
WantedBy=multi-user.target
UNIT
  systemctl daemon-reload
  systemctl enable "${name}" >/dev/null
}

wait_for_health() {
  local name="$1" url="$2" timeout="$3"
  if [[ "${dry_run}" == "true" ]]; then echo "[dry run] wait for ${name} at ${url}"; return; fi
  local deadline=$((SECONDS + timeout))
  while (( SECONDS < deadline )); do
    if [[ "$(curl -s -o /dev/null -w '%{http_code}' --max-time 5 "${url}" || true)" == "200" ]]; then
      echo "  ${name} is healthy (${url})"
      return
    fi
    sleep 3
  done
  fail "${name} did not become healthy within ${timeout} s. See: journalctl -u ${name}"
}

echo "[1/3] API"
write_environment_file mes-api "ASPNETCORE_ENVIRONMENT=Production
MES_CONFIG_DIRECTORY=${data_dir}/config
ASPNETCORE_URLS=http://+:${api_port}
Database__Provider=${provider}
ConnectionStrings__Mes=${connection}
ConnectionStrings__MesArchive=${archive_connection}
Jwt__SigningKey=${jwt_signing_key}
Seed__AdminPassword=${admin_password}
Seed__DemoData=${demo_data}"
install_service mes-api api MES.API "SUDARASHAN-MES API"
run systemctl start mes-api
wait_for_health "API" "http://localhost:${api_port}/health" 300

echo "[2/3] Portal"
write_environment_file mes-web "ASPNETCORE_ENVIRONMENT=Production
MES_CONFIG_DIRECTORY=${data_dir}/config
ASPNETCORE_URLS=http://+:${web_port}
Database__Provider=${provider}
ConnectionStrings__Mes=${connection}
ConnectionStrings__MesArchive=${archive_connection}
Database__SkipInitialization=true
DataProtection__KeysDirectory=${data_dir}/dataprotection"
install_service mes-web web MES.Web "SUDARASHAN-MES Portal"
run systemctl start mes-web
wait_for_health "Portal" "http://localhost:${web_port}/health" 120

if [[ "${skip_builder}" != "true" && -d "${package_dir}/processbuilder" ]]; then
  echo "[3/3] Process Builder"
  write_environment_file mes-processbuilder "ASPNETCORE_ENVIRONMENT=Production
MES_CONFIG_DIRECTORY=${data_dir}/config
ASPNETCORE_URLS=http://+:${builder_port}
MesApi__BaseUrl=http://localhost:${api_port}
DataProtection__KeysDirectory=${data_dir}/dataprotection-processbuilder"
  install_service mes-processbuilder processbuilder MES.ProcessBuilder "SUDARASHAN-MES Process Builder"
  run systemctl start mes-processbuilder
  wait_for_health "Process Builder" "http://localhost:${builder_port}/" 120
else
  echo "[3/3] Process Builder skipped"
fi

if [[ "${skip_gpm}" != "true" && -d "${package_dir}/globalprocessmanager" ]]; then
  echo "[4/4] Global Process Manager"
  write_environment_file mes-gpm "ASPNETCORE_ENVIRONMENT=Production
MES_CONFIG_DIRECTORY=${data_dir}/config
ASPNETCORE_URLS=http://+:${gpm_port}
MesApi__BaseUrl=http://localhost:${api_port}
DataProtection__KeysDirectory=${data_dir}/dataprotection-gpm"
  install_service mes-gpm globalprocessmanager MES.GlobalProcessManager "SUDARASHAN-MES Global Process Manager"
  run systemctl start mes-gpm
  wait_for_health "Global Process Manager" "http://localhost:${gpm_port}/" 120
else
  echo "[4/4] Global Process Manager skipped"
fi

if [[ "${skip_cm}" != "true" && -d "${package_dir}/configurationmanager" ]]; then
  echo "[5/5] Configuration Manager (answers only on this computer)"
  write_environment_file mes-configuration-manager "ASPNETCORE_ENVIRONMENT=Production
MES_CONFIG_DIRECTORY=${data_dir}/config
ASPNETCORE_URLS=http://localhost:${cm_port}"
  install_service mes-configuration-manager configurationmanager MES.ConfigurationManager "SUDARASHAN-MES Configuration Manager"
  run systemctl start mes-configuration-manager
  wait_for_health "Configuration Manager" "http://localhost:${cm_port}/" 120
else
  echo "[5/5] Configuration Manager skipped"
fi

cat <<DONE

Installed.
  Portal:          http://localhost:${web_port}
  API:             http://localhost:${api_port}
  Process Builder: http://localhost:${builder_port}
  Global Process Manager: http://localhost:${gpm_port}
  Configuration Manager: http://localhost:${cm_port}  (only on this computer; settings file ${data_dir}/config)
  Sign in as admin with the password from ${admin_password_file}; you are asked to change it.
  Delete that file now. Put a TLS-terminating reverse proxy in front before users outside this machine connect.
  Check the installation: ./validate-installation.sh
  Logs: journalctl -u mes-api -u mes-web -u mes-processbuilder -u mes-gpm -u mes-configuration-manager
DONE
