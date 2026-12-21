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

case "$1" in
  api)
    if [[ "${2:-}" == "--paginate" ]]; then
      printf '%s' "${FAKE_TIMELINE_JSON:?FAKE_TIMELINE_JSON is required}"
    elif [[ "${2:-}" == "--method" && "${3:-}" == "DELETE" ]]; then
      :
    else
      echo "Unexpected gh api invocation: $*" >&2
      exit 2
    fi
    ;;
  issue)
    case "${2:-}" in
      view) printf '%s' "${FAKE_ISSUE_STATE:-OPEN}" ;;
      close) : ;;
      *) echo "Unexpected gh issue invocation: $*" >&2; exit 2 ;;
    esac
    ;;
  *)
    echo "Unexpected gh invocation: $*" >&2
    exit 2
    ;;
esac
FAKE_GH
chmod +x "${TEST_TMP}/bin/gh"
export PATH="${TEST_TMP}/bin:${PATH}"

fail() { echo "FAIL: $*" >&2; exit 1; }
assert_contains() { grep -Fq -- "$1" "${GH_LOG}" || fail "Expected command not found: $1"; }
assert_not_contains() { grep -Fq -- "$1" "${GH_LOG}" && fail "Unexpected command found: $1" || true; }

REPOSITORY="Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants"
CONNECTED_ISSUE_17='{"event":"connected","id":1,"created_at":"2026-12-21T10:00:00Z","subject":{"type":"issue","number":17,"repository":{"full_name":"Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants"}}}'
DISCONNECTED_ISSUE_17='{"event":"disconnected","id":2,"created_at":"2026-12-21T10:01:00Z","subject":{"type":"issue","number":17,"repository":{"full_name":"Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants"}}}'
CROSS_REPO_ISSUE='{"event":"connected","id":3,"created_at":"2026-12-21T10:00:00Z","subject":{"type":"issue","number":77,"repository":{"full_name":"another-owner/another-repo"}}}'
CROSS_REFERENCE='{"event":"cross-referenced","id":4,"created_at":"2026-12-21T10:00:00Z","subject":{"type":"issue","number":88,"repository":{"full_name":"Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants"}}}'

run_case() {
  : > "${GH_LOG}"
  export GITHUB_REPOSITORY="${REPOSITORY}"
  export PR_NUMBER=42
  export BASE_BRANCH="$1"
  export HEAD_BRANCH="$2"
  export HEAD_REPO="$3"
  export FAKE_TIMELINE_JSON="$4"
  export FAKE_ISSUE_STATE="${5:-OPEN}"
  bash "${SCRIPT}"
}

# A real Development connection closes the issue and permits feature-branch deletion.
run_case "Develop" "FEATURES/example" "${REPOSITORY}" "[[${CONNECTED_ISSUE_17}]]"
assert_contains "issues/42/timeline?per_page=100"
assert_contains "issue close 17 --repo ${REPOSITORY} --reason completed"
assert_contains "api --method DELETE repos/${REPOSITORY}/git/refs/heads/FEATURES/example"

# A later Development disconnection removes the issue from the active linked set.
run_case "Develop" "FEATURES/unlinked" "${REPOSITORY}" "[[${CONNECTED_ISSUE_17},${DISCONNECTED_ISSUE_17}]]"
assert_not_contains "issue close 17"
assert_contains "api --method DELETE repos/${REPOSITORY}/git/refs/heads/FEATURES/unlinked"

# Cross-reference mentions and links to issues in other repositories are not closed.
run_case "Develop" "FEATURES/foreign-links" "${REPOSITORY}" "[[${CROSS_REPO_ISSUE},${CROSS_REFERENCE}]]"
assert_not_contains "issue close"
assert_contains "api --method DELETE repos/${REPOSITORY}/git/refs/heads/FEATURES/foreign-links"

# Already closed linked issues are not closed again.
run_case "Develop" "FEATURES/already-closed" "${REPOSITORY}" "[[${CONNECTED_ISSUE_17}]]" "CLOSED"
assert_not_contains "issue close 17"
assert_contains "api --method DELETE repos/${REPOSITORY}/git/refs/heads/FEATURES/already-closed"

# PRs targeting anything other than Develop never delete their source branch.
run_case "main" "Develop" "${REPOSITORY}" "[[]]"
assert_not_contains "api --method DELETE"

# Fork branches are never deleted in the base repository.
run_case "Develop" "FEATURES/fork-work" "contributor/KUKULCAN.SharedKernel.Tenants" "[[]]"
assert_not_contains "api --method DELETE"

# Every protected branch spelling is preserved, even for a same-repository PR to Develop.
for protected_branch in main Main develop Develop Develop-2; do
  run_case "Develop" "${protected_branch}" "${REPOSITORY}" "[[]]"
  assert_not_contains "api --method DELETE"
done

echo "All merged pull request handling tests passed."
