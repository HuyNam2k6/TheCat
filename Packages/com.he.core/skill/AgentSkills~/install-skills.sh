#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PLUGIN_SRC="${SCRIPT_DIR}/unity-plugin"
SKILLS_SRC="${PLUGIN_SRC}/skills"

TARGET="all"
PROJECT_DIR=""
DRY_RUN=0

usage() {
  cat <<'EOF'
Usage: ./install-skills.sh [options]

Installs the bundled 33 Unity Agent Skills and official Unity Plugin.

Options:
  --all              Install both global skills (~/.agents/skills) and plugin (~/.gemini/config/plugins/unity) [default]
  --skills-only      Install only the 33 skills into ~/.agents/skills
  --plugin-only      Install only the Unity plugin into ~/.gemini/config/plugins/unity
  --project <dir>    Install the 33 skills into <dir>/.agents/skills instead of global directories
  --dry-run          Preview actions without copying files
  -h, --help         Show this help message
EOF
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --all) TARGET="all"; shift ;;
    --skills-only) TARGET="skills"; shift ;;
    --plugin-only) TARGET="plugin"; shift ;;
    --project)
      if [[ $# -lt 2 ]]; then
        echo "Error: --project requires a directory path." >&2
        exit 1
      fi
      PROJECT_DIR="$2"
      shift 2
      ;;
    --dry-run) DRY_RUN=1; shift ;;
    -h|--help) usage; exit 0 ;;
    *)
      echo "Unknown option: $1" >&2
      usage
      exit 1
      ;;
  esac
done

if [[ ! -d "${SKILLS_SRC}" ]]; then
  echo "Error: Bundled Unity skills directory not found at ${SKILLS_SRC}" >&2
  exit 1
fi

sync_dir() {
  local src="$1"
  local dst="$2"
  if [[ "${DRY_RUN}" -eq 1 ]]; then
    echo "[DRY-RUN] Sync ${src} -> ${dst}"
    return
  fi
  rm -rf "${dst}"
  mkdir -p "$(dirname "${dst}")"
  cp -R "${src}" "${dst}"
}

SKILL_COUNT=0
for dir in "${SKILLS_SRC}"/*/; do
  [[ -d "${dir}" ]] && SKILL_COUNT=$((SKILL_COUNT + 1))
done

echo "=== He Core - Unity Agent Skills Installer (${SKILL_COUNT} skills) ==="

if [[ -n "${PROJECT_DIR}" ]]; then
  DEST_SKILLS="${PROJECT_DIR%/}/.agents/skills"
  echo "Mode: Project-local install -> ${DEST_SKILLS}"
  for dir in "${SKILLS_SRC}"/*/; do
    [[ -d "${dir}" ]] || continue
    skill_name="$(basename "${dir}")"
    sync_dir "${dir%/}" "${DEST_SKILLS}/${skill_name}"
  done
  [[ "${DRY_RUN}" -eq 0 ]] && echo "[OK] Installed ${SKILL_COUNT} Unity skills into ${DEST_SKILLS}"
  exit 0
fi

if [[ "${TARGET}" == "all" || "${TARGET}" == "skills" ]]; then
  DEST_SKILLS="${HOME}/.agents/skills"
  echo "Installing ${SKILL_COUNT} skills -> ${DEST_SKILLS}"
  for dir in "${SKILLS_SRC}"/*/; do
    [[ -d "${dir}" ]] || continue
    skill_name="$(basename "${dir}")"
    sync_dir "${dir%/}" "${DEST_SKILLS}/${skill_name}"
  done
  [[ "${DRY_RUN}" -eq 0 ]] && echo "[OK] Installed ${SKILL_COUNT} Unity skills into ${DEST_SKILLS}"
fi

if [[ "${TARGET}" == "all" || "${TARGET}" == "plugin" ]]; then
  DEST_PLUGIN="${HOME}/.gemini/config/plugins/unity"
  echo "Installing Unity plugin -> ${DEST_PLUGIN}"
  sync_dir "${PLUGIN_SRC}" "${DEST_PLUGIN}"
  [[ "${DRY_RUN}" -eq 0 ]] && echo "[OK] Installed Unity plugin into ${DEST_PLUGIN}"
fi

if [[ "${DRY_RUN}" -eq 1 ]]; then
  echo "Dry run complete. No files were modified."
else
  echo "Done! Restart your AI IDE / agent session to reload newly installed Unity skills."
fi
