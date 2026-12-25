#!/usr/bin/env bash
# Builds the release package: the three applications, the installer scripts and the documentation in one folder,
# and a .zip (Windows) and .tar.gz (Linux) of it.
#
#   deployment/Installation/build-release.sh 1.0.0 [win-x64|linux-x64]
#
# The runtime id defaults to win-x64 (the laptop and most plants). The applications are published self-contained,
# so the target machine needs no .NET installation.
set -euo pipefail

version="${1:?Usage: build-release.sh <version> [runtime id]}"
runtime="${2:-win-x64}"
repository_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
package_name="sudarashan-mes-${version}-${runtime}"
output_root="${repository_root}/artifacts/release"
package_directory="${output_root}/${package_name}"

rm -rf "${package_directory}"
mkdir -p "${package_directory}"

for application in API Web ProcessBuilder GlobalProcessManager ConfigurationManager; do
  echo "==> Publishing MES.${application} for ${runtime}"
  dotnet publish "${repository_root}/src/MES.${application}/MES.${application}.csproj" \
    --configuration Release \
    --runtime "${runtime}" \
    --self-contained true \
    -p:Version="${version}" \
    --output "${package_directory}/$(echo "${application}" | tr '[:upper:]' '[:lower:]')"
done

echo "==> Adding installer scripts and documents"
cp "${repository_root}/deployment/Installation/"{install.ps1,uninstall.ps1,validate-installation.ps1,install.sh,uninstall.sh,validate-installation.sh,README.md} "${package_directory}/"
mkdir -p "${package_directory}/database"
cp -r "${repository_root}/database/Scripts" "${package_directory}/database/"
cp -r "${repository_root}/documentation" "${package_directory}/documentation"
echo "${version}" > "${package_directory}/VERSION"

echo "==> Packing"
(cd "${output_root}" && zip -qr "${package_name}.zip" "${package_name}" && tar -czf "${package_name}.tar.gz" "${package_name}")
(cd "${output_root}" && sha256sum "${package_name}.zip" "${package_name}.tar.gz" > "${package_name}.sha256")
echo "Package: ${output_root}/${package_name}.zip (and .tar.gz, .sha256)"
