#!/usr/bin/env bash
set -euo pipefail

: "${GITHUB_REPOSITORY:?GITHUB_REPOSITORY is required}"
: "${PR_NUMBER:?PR_NUMBER is required}"
: "${BASE_BRANCH:?BASE_BRANCH is required}"
: "${HEAD_BRANCH:?HEAD_BRANCH is required}"
: "${HEAD_REPO:?HEAD_REPO is required}"

# GitHub's Development links are exposed by the PR's closing issue references.
repository_owner="${GITHUB_REPOSITORY%%/*}"
repository_name="${GITHUB_REPOSITORY#*/}"
linked_issues="$(gh api graphql \
  -F owner="${repository_owner}" \
  -F repo="${repository_name}" \
  -F pr="${PR_NUMBER}" \
  -f query='query($owner: String!, $repo: String!, $pr: Int!) { repository(owner: $owner, name: $repo) { pullRequest(number: $pr) { closingIssuesReferences(first: 100) { nodes { number repository { nameWithOwner } } } } } }' \
  --jq '.data.repository.pullRequest.closingIssuesReferences.nodes[] | [.repository.nameWithOwner, (.number | tostring)] | @tsv')"

while IFS=$'\t' read -r issue_repo issue_number; do
  [[ -n "${issue_repo}" && -n "${issue_number}" ]] || continue

  issue_state="$(gh issue view "${issue_number}" \
    --repo "${issue_repo}" \
    --json state \
    --jq '.state')"

  if [[ "${issue_state}" == "OPEN" ]]; then
    echo "Closing linked issue ${issue_repo}#${issue_number}."
    gh issue close "${issue_number}" \
      --repo "${issue_repo}" \
      --reason completed
  else
    echo "Linked issue ${issue_repo}#${issue_number} is already ${issue_state}; skipping."
  fi
done <<< "${linked_issues}"

# Only feature branches merged into Develop are eligible for deletion.
# In particular, a Develop -> main promotion must always preserve Develop.
if [[ "${BASE_BRANCH}" != "Develop" ]]; then
  echo "Target branch is ${BASE_BRANCH}; source branch will be preserved."
  exit 0
fi

if [[ "${HEAD_REPO}" != "${GITHUB_REPOSITORY}" ]]; then
  echo "Source branch belongs to ${HEAD_REPO}; no branch will be deleted in ${GITHUB_REPOSITORY}."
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
