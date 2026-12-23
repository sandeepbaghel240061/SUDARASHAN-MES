#!/usr/bin/env bash
# Deploys or upgrades SUDARASHAN-MES on a Kubernetes cluster:
#   1. creates the namespace,
#   2. runs the initialize job (database migrations and seed data) and waits for it,
#   3. applies everything else, then waits for the rollouts.
#
#   ./deploy.sh overlays/production
#
# The secrets must exist before you run it (see base/secret.example.yaml). Needs kubectl 1.27 or newer.
set -euo pipefail

overlay="${1:?Usage: deploy.sh <overlay directory>, for example overlays/production}"
namespace="${MES_NAMESPACE:-sudarashan-mes}"
initialize_timeout="${MES_INITIALIZE_TIMEOUT:-600s}"
rollout_timeout="${MES_ROLLOUT_TIMEOUT:-300s}"
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

echo "==> Namespace ${namespace}"
kubectl create namespace "${namespace}" --dry-run=client -o yaml | kubectl apply -f -

echo "==> Secret mes-secrets must exist"
kubectl -n "${namespace}" get secret mes-secrets >/dev/null

echo "==> Initialize job (a finished job of an earlier release is replaced)"
kubectl -n "${namespace}" delete job mes-initialize --ignore-not-found
kubectl apply -k "${here}/${overlay}" -l 'app.kubernetes.io/name=mes-initialize'
if ! kubectl -n "${namespace}" wait --for=condition=complete "job/mes-initialize" --timeout="${initialize_timeout}"; then
  echo "The initialize job did not finish. Its log:" >&2
  kubectl -n "${namespace}" logs job/mes-initialize --tail=50 >&2 || true
  exit 1
fi

echo "==> Application"
kubectl apply -k "${here}/${overlay}" -l 'app.kubernetes.io/part-of=sudarashan-mes,app.kubernetes.io/name!=mes-initialize'

echo "==> Waiting for the rollouts"
for deployment in mes-api mes-worker mes-web mes-processbuilder; do
  kubectl -n "${namespace}" rollout status "deployment/${deployment}" --timeout="${rollout_timeout}"
done

echo "Done. Check: kubectl -n ${namespace} get pods"
