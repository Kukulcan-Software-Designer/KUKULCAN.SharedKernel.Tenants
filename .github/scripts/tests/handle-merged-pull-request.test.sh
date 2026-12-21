#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
SCRIPT="${ROOT_DIR}/.github/scripts/handle-merged-pull-request.sh"
TEST_TMP="$(mktemp -d)"
trap 'rm -rf "${TEST_TMP}"' EXIT
mkdir -p "${TEST_TMP}/bin"
export GH_LOG="${TEST_TMP}/gh.log"

cat > "${TEST_TMP}/bin/gh" <<'FAKE_GH'
#!/usr/bin/env bash
set -euo pipefail
printf '%s\n' "$*" >> "${GH_LOG}"
case "$1 $2" in
  'api graphql') printf '%s' "${FAKE_LINKED_ISSUES:-}" ;;
  'issue view') printf '%s' "${FAKE_ISSUE_STATE:-OPEN}" ;;
  'issue close'|'api --method') ;;
  *) echo "Unexpected gh invocation: $*" >&2; exit 2 ;;
esac
FAKE_GH
chmod +x "${TEST_TMP}/bin/gh"
export PATH="${TEST_TMP}/bin:${PATH}"

fail() { echo "FAIL: $*" >&2; exit 1; }
assert_contains() { grep -Fq -- "$1" "${GH_LOG}" || fail "Expected command not found: $1"; }
assert_not_contains() { grep -Fq -- "$1" "${GH_LOG}" && fail "Unexpected command found: $1" || true; }
run_case() {
  : > "${GH_LOG}"
  export GITHUB_REPOSITORY="Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants"
  export PR_NUMBER=42 BASE_BRANCH="$1" HEAD_BRANCH="$2" HEAD_REPO="$3" FAKE_LINKED_ISSUES="$4" FAKE_ISSUE_STATE="${5:-OPEN}"
  bash "${SCRIPT}"
}

# Feature branch -> Develop: close the linked issue and delete the source branch.
run_case "Develop" "FEATURES/example" "Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants" $'Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants\t17'
assert_contains "issue close 17 --repo Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants --reason completed"
assert_contains "api --method DELETE repos/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/git/refs/heads/FEATURES/example"

# Develop -> main: close linked issues but never delete the Develop source branch.
run_case "main" "Develop" "Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants" $'Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants\t18'
assert_contains "issue close 18 --repo Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants --reason completed"
assert_not_contains "api --method DELETE"

# Fork PR -> Develop: do not delete a same-named branch in the base repository.
run_case "Develop" "FEATURES/fork-work" "contributor/KUKULCAN.SharedKernel.Tenants" ""
assert_not_contains "api --method DELETE"

# Already closed linked issues are left untouched; merged feature branch is still deleted.
run_case "Develop" "FEATURES/already-closed" "Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants" $'Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants\t19' "CLOSED"
assert_not_contains "issue close 19"
assert_contains "api --method DELETE repos/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/git/refs/heads/FEATURES/already-closed"

echo "All merged pull request handling tests passed."
