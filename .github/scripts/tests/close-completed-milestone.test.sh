#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
SCRIPT="${ROOT_DIR}/.github/scripts/close-completed-milestone.sh"
TEST_TMP="$(mktemp -d)"
trap 'rm -rf "${TEST_TMP}"' EXIT
mkdir -p "${TEST_TMP}/bin"
export GH_LOG="${TEST_TMP}/gh.log"

cat > "${TEST_TMP}/bin/gh" <<'FAKE_GH'
#!/usr/bin/env bash
set -euo pipefail
printf '%s\n' "$*" >> "${GH_LOG}"
if [[ "$1" == "api" && "${2:-}" == "--paginate" ]]; then
  printf '%s' "${FAKE_OPEN_ISSUES_JSON:?FAKE_OPEN_ISSUES_JSON is required}"
elif [[ "$1" == "api" && "${2:-}" == "--method" && "${3:-}" == "PATCH" ]]; then
  :
else
  echo "Unexpected gh invocation: $*" >&2
  exit 2
fi
FAKE_GH
chmod +x "${TEST_TMP}/bin/gh"
export PATH="${TEST_TMP}/bin:${PATH}"

fail() { echo "FAIL: $*" >&2; exit 1; }
assert_contains() { grep -Fq -- "$1" "${GH_LOG}" || fail "Expected command not found: $1"; }
assert_not_contains() { grep -Fq -- "$1" "${GH_LOG}" && fail "Unexpected command found: $1" || true; }

REPOSITORY="Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants"
run_case() {
  : > "${GH_LOG}"
  export GITHUB_REPOSITORY="${REPOSITORY}"
  export ISSUE_MILESTONE_NUMBER="$1"
  export FAKE_OPEN_ISSUES_JSON="$2"
  bash "${SCRIPT}"
}

# An empty milestone is closed.
run_case 4 '[[]]'
assert_contains "repos/${REPOSITORY}/issues?milestone=4&state=open&per_page=100"
assert_contains "api --method PATCH -f state=closed repos/${REPOSITORY}/milestones/4"

# Any remaining open issue keeps the milestone open.
run_case 5 '[[{"number":51,"state":"open","milestone":{"number":5}}]]'
assert_not_contains "api --method PATCH"

# Open pull requests are not Issues and do not keep the milestone open.
run_case 6 '[[{"number":61,"state":"open","pull_request":{"url":"https://api.github.com/repos/example/example/pulls/61"}}]]'
assert_contains "api --method PATCH -f state=closed repos/${REPOSITORY}/milestones/6"

# Missing milestone metadata is a safe no-op.
: > "${GH_LOG}"
export GITHUB_REPOSITORY="${REPOSITORY}"
unset ISSUE_MILESTONE_NUMBER
bash "${SCRIPT}"
assert_not_contains "api"

echo "All completed milestone tests passed."
