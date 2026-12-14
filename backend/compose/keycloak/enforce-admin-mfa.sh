#!/usr/bin/env bash
set -euo pipefail

: "${KEYCLOAK_SERVER_URL:?Set KEYCLOAK_SERVER_URL to the HTTPS Keycloak base URL}"
: "${KEYCLOAK_ADMIN_USER:?Set KEYCLOAK_ADMIN_USER to a Keycloak realm administrator}"
: "${KEYCLOAK_ADMIN_PASSWORD:?Set KEYCLOAK_ADMIN_PASSWORD from a secret manager}"
REALM="${KEYCLOAK_REALM:-minto}"
KCADM="${KCADM:-/opt/keycloak/bin/kcadm.sh}"
command -v jq >/dev/null || { echo "jq is required" >&2; exit 1; }
[[ -x "$KCADM" ]] || { echo "kcadm.sh not found at $KCADM" >&2; exit 1; }
[[ "$KEYCLOAK_SERVER_URL" == https://* ]] || { echo "Production Keycloak must use HTTPS" >&2; exit 1; }

"$KCADM" config credentials --server "$KEYCLOAK_SERVER_URL" --realm master --user "$KEYCLOAK_ADMIN_USER" --password "$KEYCLOAK_ADMIN_PASSWORD"

# Keycloak's browser flow must challenge for OTP on every admin sign-in.
FLOW_QUEUE=(browser)
declare -A VISITED_FLOWS=()
OTP_EXECUTION=""
OTP_FLOW=""
while ((${#FLOW_QUEUE[@]} > 0)); do
  FLOW_ALIAS="${FLOW_QUEUE[0]}"
  FLOW_QUEUE=("${FLOW_QUEUE[@]:1}")
  [[ -z "${VISITED_FLOWS[$FLOW_ALIAS]:-}" ]] || continue
  VISITED_FLOWS[$FLOW_ALIAS]=1
  EXECUTIONS=$("$KCADM" get "authentication/flows/$FLOW_ALIAS/executions" -r "$REALM")
  OTP_EXECUTION=$(printf '%s' "$EXECUTIONS" | jq -c '[.[] | select(.authenticator? == "auth-otp-form")][0] // empty')
  if [[ -n "$OTP_EXECUTION" ]]; then OTP_FLOW="$FLOW_ALIAS"; break; fi
  while IFS= read -r child_flow; do [[ -n "$child_flow" ]] && FLOW_QUEUE+=("$child_flow"); done < <(printf '%s' "$EXECUTIONS" | jq -r '.[] | select(.flow == true) | .flowAlias // empty')
done
if [[ -z "$OTP_EXECUTION" ]]; then
  echo "The Browser flow has no OTP authenticator. Provision the expected Minto browser flow before deploying." >&2
  exit 1
fi
OTP_ID=$(printf '%s' "$OTP_EXECUTION" | jq -er '.id')
OTP_REQUIREMENT=$(printf '%s' "$OTP_EXECUTION" | jq -r '.requirement // ""')
if [[ "$OTP_REQUIREMENT" != REQUIRED ]]; then
  "$KCADM" update "authentication/flows/$OTP_FLOW/executions" -r "$REALM" -s "id=$OTP_ID" -s requirement=REQUIRED
fi
VERIFIED=$("$KCADM" get "authentication/flows/$OTP_FLOW/executions" -r "$REALM" | jq -er --arg id "$OTP_ID" '[.[] | select(.id == $id)][0].requirement')
[[ "$VERIFIED" == REQUIRED ]] || { echo "OTP is not required by the Browser flow" >&2; exit 1; }

# Make every current administrator enroll if they do not already have an OTP credential.
ADMIN_USERS=$("$KCADM" get roles/Admin/users -r "$REALM")
while IFS= read -r user_id; do
  [[ -n "$user_id" ]] || continue
  CREDENTIALS=$("$KCADM" get "users/$user_id/credentials" -r "$REALM")
  if ! printf '%s' "$CREDENTIALS" | jq -e 'any(.[]; .type == "otp")' >/dev/null; then
    USER=$("$KCADM" get "users/$user_id" -r "$REALM")
    ACTIONS=$(printf '%s' "$USER" | jq -c '(.requiredActions // []) + (if ((.requiredActions // []) | index("CONFIGURE_TOTP")) == null then ["CONFIGURE_TOTP"] else [] end) | unique')
    "$KCADM" update "users/$user_id" -r "$REALM" -s "requiredActions=$ACTIONS"
  fi
done < <(printf '%s' "$ADMIN_USERS" | jq -r '.[].id')

echo "Verified required OTP in the Browser flow and queued enrollment for administrators without an OTP credential."
