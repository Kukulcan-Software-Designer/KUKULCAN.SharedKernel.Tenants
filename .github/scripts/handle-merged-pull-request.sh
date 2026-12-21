#!/usr/bin/env bash
set -euo pipefail

: "${GITHUB_REPOSITORY:?GITHUB_REPOSITORY is required}"
: "${PR_NUMBER:?PR_NUMBER is required}"
: "${BASE_BRANCH:?BASE_BRANCH is required}"
: "${HEAD_BRANCH:?HEAD_BRANCH is required}"
: "${HEAD_REPO:?HEAD_REPO is required}"

# The Development sidebar relationship is represented by connected/disconnected
# timeline events. closingIssuesReferences only describes closing keywords and
# does not include manually linked issues for non-default target branches.
timeline_pages="$(gh api --paginate --slurp \
  "repos/${GITHUB_REPOSITORY}/issues/${PR_NUMBER}/timeline?per_page=100")"

linked_events="$(jq -r '
  add
  | sort_by([.created_at // "", .id // 0])[]
  | select(.event == "connected" or .event == "disconnected")
  | select(.subject.number != null)
  | [
      .event,
      (.subject.number // "" | tostring),
      (.subject.repository.full_name // "")
    ]
  | @tsv
' <<< "${timeline_pages}")"

declare -A linked_issues=()

while IFS=$'\t' read -r event issue_number issue_repository; do
  [[ "${issue_number}" =~ ^[0-9]+$ ]] || continue

  # GITHUB_TOKEN is scoped to this repository. Do not silently treat an
  # unknown or cross-repository subject as a local issue.
  [[ "${issue_repository}" == "${GITHUB_REPOSITORY}" ]] || continue

  case "${event}" in
    connected)
      linked_issues["${issue_number}"]=1
      ;;
    disconnected)
      unset 'linked_issues[$issue_number]'
      ;;
  esac
done <<< "${linked_events}"

for issue_number in "${!linked_issues[@]}"; do
  issue_state="$(gh issue view "${issue_number}" \
    --repo "${GITHUB_REPOSITORY}" \
    --json state \
    --jq '.state')"

  if [[ "${issue_state}" == "OPEN" ]]; then
    echo "Closing Development-linked issue ${GITHUB_REPOSITORY}#${issue_number}."
    gh issue close "${issue_number}" \
      --repo "${GITHUB_REPOSITORY}" \
      --reason completed
  else
    echo "Development-linked issue ${GITHUB_REPOSITORY}#${issue_number} is already ${issue_state}; skipping."
  fi
done

# Delete a source branch only for a merged PR targeting Develop, and only
# when the source branch belongs to this repository.
if [[ "${BASE_BRANCH}" != "Develop" ]]; then
  echo "Target branch is ${BASE_BRANCH}; source branch will be preserved."
  exit 0
fi

if [[ "${HEAD_REPO}" != "${GITHUB_REPOSITORY}" ]]; then
  echo "Source branch belongs to ${HEAD_REPO}; no branch will be deleted."
  exit 0
fi

case "${HEAD_BRANCH}" in
  main|Main|develop|Develop|Develop-2)
    echo "Source branch ${HEAD_BRANCH} is protected; it will not be deleted."
    exit 0
    ;;
esac

echo "Deleting merged feature branch ${HEAD_BRANCH} after merge into Develop."
gh api --method DELETE \
  "repos/${GITHUB_REPOSITORY}/git/refs/heads/${HEAD_BRANCH}"
