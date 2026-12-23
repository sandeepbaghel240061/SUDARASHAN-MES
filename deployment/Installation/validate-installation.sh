#!/usr/bin/env bash
# Checks a running SUDARASHAN-MES installation (installation qualification checks). Exit code 0 = all passed.
#
#   validate-installation.sh
#   MES_VALIDATE_PASSWORD='...' validate-installation.sh --api http://mes-api:8080 --web http://mes-web:8080
#
# Options: --api URL  --web URL  --builder URL  --user NAME  --skip-builder
# The password is read from MES_VALIDATE_PASSWORD (so that it does not show in the process list).
set -uo pipefail

api_url="http://localhost:5101"
web_url="http://localhost:5100"
builder_url="http://localhost:5102"
user_name="admin"
skip_builder="false"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --api) api_url="$2"; shift 2 ;;
    --web) web_url="$2"; shift 2 ;;
    --builder) builder_url="$2"; shift 2 ;;
    --user) user_name="$2"; shift 2 ;;
    --skip-builder) skip_builder="true"; shift ;;
    *) echo "Unknown option $1" >&2; exit 2 ;;
  esac
done

checks_run=0
checks_failed=0

report() {
  local passed="$1" name="$2" detail="$3"
  checks_run=$((checks_run + 1))
  if [[ "${passed}" == "true" ]]; then
    echo "[PASS] ${name}  ${detail}"
  else
    echo "[FAIL] ${name}  ${detail}"
    checks_failed=$((checks_failed + 1))
  fi
}

status_of() {
  # Prints the HTTP status code, or 000 when the address cannot be reached.
  curl -s -o /dev/null -w '%{http_code}' --max-time 15 "$@" || true
}

expect_status() {
  local name="$1" expected="$2" url="$3"
  shift 3
  local actual
  actual="$(status_of "$@" "${url}")"
  if [[ "${actual}" == "${expected}" ]]; then
    report true "${name}" "returned ${actual}"
  else
    report false "${name}" "returned ${actual}, expected ${expected} (${url})"
  fi
}

expect_status "API is healthy" 200 "${api_url}/health"
expect_status "Portal is healthy" 200 "${web_url}/health"
if [[ "${skip_builder}" != "true" ]]; then
  expect_status "Process Builder responds" 200 "${builder_url}/"
fi

for protected_path in /api/v1/users /api/v1/machines/gateways /api/v1/reporting/datasets; do
  expect_status "Anonymous call is refused: ${protected_path}" 401 "${api_url}${protected_path}"
done
expect_status "API contract is published" 200 "${api_url}/openapi/v1.json"

if [[ -n "${MES_VALIDATE_PASSWORD:-}" ]]; then
  login_body="$(printf '{"userName":"%s","password":"%s"}' "${user_name}" "${MES_VALIDATE_PASSWORD//\"/\\\"}")"
  login_response="$(curl -s --max-time 30 -X POST -H 'Content-Type: application/json' -d "${login_body}" "${api_url}/api/v1/auth/login" || true)"
  access_token="$(printf '%s' "${login_response}" | sed -n 's/.*"accessToken":"\([^"]*\)".*/\1/p')"
  if [[ -n "${access_token}" ]]; then
    report true "Sign-in works" "signed in as ${user_name}"
    for path in /api/v1/auth/me /api/v1/organization/tree /api/v1/reporting/datasets /api/v1/analytics/metrics; do
      expect_status "Signed-in call works: ${path}" 200 "${api_url}${path}" -H "Authorization: Bearer ${access_token}"
    done
  else
    report false "Sign-in works" "no access token returned"
  fi
else
  echo "MES_VALIDATE_PASSWORD not set: sign-in checks skipped."
fi

echo
echo "${checks_run} checks, ${checks_failed} failed"
[[ "${checks_failed}" -eq 0 ]]
