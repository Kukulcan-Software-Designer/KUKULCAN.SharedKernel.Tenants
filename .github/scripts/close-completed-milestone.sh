#!/usr/bin/env bash
set -euo pipefail

: "${GITHUB_REPOSITORY:?GITHUB_REPOSITORY is required}"

# Issues without a milestone do not affect milestone lifecycle.
if [[ -z "${ISSUE_MILESTONE_NUMBER:-}" ]]; then
  echo "Closed issue has no milestone; nothing to do."
  exit 0
fi

if [[ ! "${ISSUE_MILESTONE_NUMBER}" =~ ^[0-9]+$ ]]; then
  echo "Invalid milestone number: ${ISSUE_MILESTONE_NUMBER}" >&2
  exit 1
fi

# The Issues endpoint also returns pull requests, so exclude those explicitly.
# --slurp wraps all paginated responses in an outer array.
open_issue_pages="$(gh api --paginate --slurp \
  "repos/${GITHUB_REPOSITORY}/issues?milestone=${ISSUE_MILESTONE_NUMBER}&state=open&per_page=100")"

remaining_open_issues="$(jq '[.[][] | select(.pull_request == null)] | length' \
  <<< "${open_issue_pages}")"

if [[ "${remaining_open_issues}" -gt 0 ]]; then
  echo "Milestone ${ISSUE_MILESTONE_NUMBER} still has ${remaining_open_issues} open issue(s); keeping it open."
  exit 0
fi

echo "Milestone ${ISSUE_MILESTONE_NUMBER} has no remaining open issues; closing it."
gh api --method PATCH -f state=closed \
  "repos/${GITHUB_REPOSITORY}/milestones/${ISSUE_MILESTONE_NUMBER}"
