#!/usr/bin/env bash
# Deploy BE+FE (1 Docker image, FE serve từ wwwroot) lên Render free + Postgres Neon free.
#
# Chuẩn bị (1 lần):
#   export RENDER_API_KEY=...        # dashboard.render.com → Account Settings → API Keys
#   export NEON_API_KEY=...          # console.neon.tech → Account settings → API keys
#   (hoặc thay NEON_API_KEY bằng NEON_CONNECTION_URI=postgresql://... copy từ Neon console)
#
# Chạy:   ./deploy.sh
# Secrets sinh ra (JWT key, admin, DB URI) lưu ở .deploy.env (đã gitignore).
# Chạy lại lần sau = trigger deploy mới từ branch hiện tại (repo phải đã push).
set -euo pipefail
cd "$(dirname "$0")"

STATE=.deploy.env
[ -f "$STATE" ] && { set -a; . "./$STATE"; set +a; }

for c in curl jq openssl python3 git; do
  command -v "$c" >/dev/null || { echo "Thiếu '$c' — cài trước"; exit 1; }
done
[ -n "${RENDER_API_KEY:-}" ] || { echo "Thiếu RENDER_API_KEY (dashboard.render.com → Account Settings → API Keys)"; exit 1; }

RENDER_REGION=${RENDER_REGION:-singapore}
NEON_PROJECT=${NEON_PROJECT:-klaundry}
NEON_REGION=${NEON_REGION:-aws-ap-southeast-1}

# ─── Secrets sinh 1 lần, persist để redeploy không đổi ──────────────────────
JWT_ADMIN_KEY=${JWT_ADMIN_KEY:-$(openssl rand -base64 48)}
JWT_APP_KEY=${JWT_APP_KEY:-$(openssl rand -base64 48)}
ADMIN_EMAIL=${ADMIN_EMAIL:-admin@klaundry.dev}
ADMIN_PASSWORD=${ADMIN_PASSWORD:-"Klaundry-$(openssl rand -hex 4)"}
RENDER_SERVICE_NAME=${RENDER_SERVICE_NAME:-"klaundry-demo-$(openssl rand -hex 2)"}

save_state() {
  umask 077
  cat > "$STATE" <<EOF
# Auto-generated bởi deploy.sh — KHÔNG commit
JWT_ADMIN_KEY=$JWT_ADMIN_KEY
JWT_APP_KEY=$JWT_APP_KEY
ADMIN_EMAIL=$ADMIN_EMAIL
ADMIN_PASSWORD=$ADMIN_PASSWORD
RENDER_SERVICE_NAME=$RENDER_SERVICE_NAME
NEON_CONNECTION_URI=${NEON_CONNECTION_URI:-}
EOF
}

# ─── Neon: lấy/tạo Postgres, đổi postgresql:// → connection string Npgsql ──
neon_conn() {
  if [ -n "${NEON_CONNECTION_URI:-}" ]; then echo "$NEON_CONNECTION_URI"; return; fi
  [ -n "${NEON_API_KEY:-}" ] || { echo "Cần NEON_API_KEY hoặc NEON_CONNECTION_URI" >&2; exit 1; }

  local pid resp
  pid=$(curl -sS --max-time 60 -H "Authorization: Bearer $NEON_API_KEY" \
        "https://console.neon.tech/api/v2/projects?limit=400" \
        | jq -r --arg n "$NEON_PROJECT" '[.projects[]? | select(.name==$n) | .id][0] // empty')
  if [ -z "$pid" ]; then
    echo "→ Tạo Neon project '$NEON_PROJECT' ($NEON_REGION)..." >&2

   : "${NEON_ORG_ID:?Thiếu NEON_ORG_ID}"

resp=$(curl -sS --max-time 120 -X POST "https://console.neon.tech/api/v2/projects" \
  -H "Authorization: Bearer $NEON_API_KEY" \
  -H "Content-Type: application/json" \
  -d "$(jq -n \
    --arg n "$NEON_PROJECT" \
    --arg r "$NEON_REGION" \
    --arg org "$NEON_ORG_ID" \
    '{project:{name:$n,region_id:$r,pg_version:16,org_id:$org}}')")

    local u
    u=$(jq -r '.connection_uris[0].connection_uri // empty' <<<"$resp")
    [ -n "$u" ] || { echo "Tạo Neon thất bại: $resp" >&2; exit 1; }
    echo "$u"
  else
    echo "Neon project đã tồn tại nhưng chưa có NEON_CONNECTION_URI trong $STATE." >&2
    echo "Copy connection string từ console.neon.tech, thêm dòng NEON_CONNECTION_URI=postgresql://... vào $STATE rồi chạy lại." >&2
    exit 1
  fi
}

to_npgsql() {
  # Neon URI → Npgsql; bỏ '-pooler' vì EF migrate lúc startup không hợp với PgBouncer transaction mode
  python3 - "$1" <<'PY'
import sys, urllib.parse
u = urllib.parse.urlparse(sys.argv[1])
host = (u.hostname or "").replace("-pooler", "")
db = (u.path or "/neondb").lstrip("/")
user = urllib.parse.unquote(u.username or "")
pwd = urllib.parse.unquote(u.password or "")
print(f"Host={host};Port={u.port or 5432};Database={db};Username={user};Password={pwd};SSL Mode=Require")
PY
}

NEON_CONNECTION_URI=$(neon_conn)
DB_CONN=$(to_npgsql "$NEON_CONNECTION_URI")
save_state
echo "→ Neon OK"

# ─── Render API ────────────────────────────────────────────────────────────
rapi() { curl -sS --max-time 60 -H "Authorization: Bearer $RENDER_API_KEY" -H "Accept: application/json" -H "Content-Type: application/json" "$@"; }

OWNER_ID=$(rapi "https://api.render.com/v1/owners" | jq -r '[.[]? | .owner.id][0] // empty')
[ -n "$OWNER_ID" ] || { echo "Không lấy được Render owner — kiểm tra RENDER_API_KEY"; exit 1; }

ALL_SERVICES=$(rapi "https://api.render.com/v1/services?limit=100")
SERVICE_ID=$(jq -r --arg n "$RENDER_SERVICE_NAME" '[.[]? | select(.service.name==$n) | .service.id][0] // empty' <<<"$ALL_SERVICES")

REPO_URL=$(git remote get-url origin | sed -E 's#^git@github.com:#https://github.com/#; s#\.git$##')
BRANCH=$(git rev-parse --abbrev-ref HEAD)
if [ "$(curl -s "https://api.github.com/repos/${REPO_URL#https://github.com/}" | jq -r '.private // false')" = "true" ]; then
  echo "⚠ Repo private → phải cài Render GitHub App cho repo này (dashboard.render.com → New → Web Service → GitHub), nếu không Render không build được."
fi

if [ -z "$SERVICE_ID" ]; then
  echo "→ Tạo Render service '$RENDER_SERVICE_NAME' từ $REPO_URL@$BRANCH ..."
  BODY=$(jq -n \
    --arg owner "$OWNER_ID" --arg name "$RENDER_SERVICE_NAME" \
    --arg repo "$REPO_URL" --arg branch "$BRANCH" --arg region "$RENDER_REGION" \
    --arg db "$DB_CONN" --arg jwta "$JWT_ADMIN_KEY" --arg jwtp "$JWT_APP_KEY" \
    --arg mail "$ADMIN_EMAIL" --arg pass "$ADMIN_PASSWORD" \
    '{
      type: "web_service", name: $name, ownerId: $owner,
      repo: $repo, branch: $branch, autoDeploy: "yes",
      serviceDetails: {
        env: "docker", plan: "free", region: $region,
        healthCheckPath: "/health",
        envSpecificDetails: { dockerfilePath: "./LaundryAPI/Dockerfile", dockerContext: "." }
      },
      envVars: [
        {key:"ASPNETCORE_ENVIRONMENT", value:"Production"},
        {key:"ConnectionStrings__DefaultConnection", value:$db},
        {key:"ConnectionStrings__TenantSharedConnection", value:$db},
        {key:"MultiTenancy__Enabled", value:"false"},
        {key:"Jwt__Admin__Key", value:$jwta},
        {key:"Jwt__App__Key", value:$jwtp},
        {key:"Seed__SuperAdmin__Email", value:$mail},
        {key:"Seed__SuperAdmin__Password", value:$pass},
        {key:"Seed__SampleData", value:"true"}
      ]
    }')
  RESP=$(curl -sS --max-time 60 -w $'\n%{http_code}' -X POST "https://api.render.com/v1/services" \
    -H "Authorization: Bearer $RENDER_API_KEY" -H "Accept: application/json" -H "Content-Type: application/json" \
    -d "$BODY")
  CODE=${RESP##*$'\n'}; JSON=${RESP%$'\n'*}
  if [ "$CODE" -ge 300 ]; then
    echo "Render API lỗi ($CODE):"; echo "$JSON"; echo
    echo "Gợi ý: repo private chưa cấp quyền Render GitHub App, hoặc region '$RENDER_REGION' không hỗ trợ free."
    exit 1
  fi
  SERVICE_ID=$(jq -r '.service.id' <<<"$JSON")
  DEPLOY_ID=$(jq -r '.deployId // empty' <<<"$JSON")
else
  echo "→ Service đã có ($SERVICE_ID) — trigger deploy mới..."
  # Đảm bảo service cũ cũng có Seed__SampleData: PATCH tạo mới, 409/422 (đã có) thì PUT update.
  Resp=$(curl -sS --max-time 60 -w $'\n%{http_code}' -X PATCH "https://api.render.com/v1/services/$SERVICE_ID/env-vars" \
    -H "Authorization: Bearer $RENDER_API_KEY" -H "Content-Type: application/json" \
    -d '[{"key":"Seed__SampleData","value":"true"}]')
  EV_CODE=${Resp##*$'\n'}
  if [ "$EV_CODE" = "201" ] || [ "$EV_CODE" = "200" ]; then
    echo "→ Đã thêm Seed__SampleData=true"
  else
    Resp=$(curl -sS --max-time 60 -w $'\n%{http_code}' -X PUT "https://api.render.com/v1/services/$SERVICE_ID/env-vars/Seed__SampleData" \
      -H "Authorization: Bearer $RENDER_API_KEY" -H "Content-Type: application/json" \
      -d '{"value":"true"}')
    EV_CODE=${Resp##*$'\n'}
    if [ "$EV_CODE" = "201" ] || [ "$EV_CODE" = "200" ]; then
      echo "→ Đã update Seed__SampleData=true"
    else
      echo "⚠ Không set được Seed__SampleData (HTTP $EV_CODE): ${Resp%$'\n'*}"
    fi
  fi
  JSON=$(rapi -X POST "https://api.render.com/v1/services/$SERVICE_ID/deploys" -d '{"clearCache":"do_not_clear"}')
  DEPLOY_ID=$(jq -r '.id // empty' <<<"$JSON")
fi

SERVICE_URL=$(rapi "https://api.render.com/v1/services/$SERVICE_ID" | jq -r '.serviceDetails.url // .service.serviceDetails.url // empty')

# ─── Chờ deploy xong ───────────────────────────────────────────────────────
if [ -n "$DEPLOY_ID" ]; then
  echo "→ Đang build trên Render (lần đầu ~5-10 phút)..."
  for _ in $(seq 1 60); do
    STATUS=$(rapi "https://api.render.com/v1/services/$SERVICE_ID/deploys/$DEPLOY_ID" | jq -r '.status // empty')
    case "$STATUS" in
      live) echo "→ Deploy LIVE"; break ;;
      build_failed|update_failed|pre_deploy_failed|canceled|deactivated)
        echo "→ Deploy thất bại: $STATUS — xem log: https://dashboard.render.com/web/$SERVICE_ID"; exit 1 ;;
    esac
    sleep 15
  done
fi

# ─── Kiểm chứng data mẫu thật sự có trong DB ────────────────────────────────
BASE_URL=${SERVICE_URL:-https://${RENDER_SERVICE_NAME}.onrender.com}
echo "→ Kiểm tra Seed__SampleData trên service..."
curl -sS --max-time 60 -H "Authorization: Bearer $RENDER_API_KEY" \
  "https://api.render.com/v1/services/$SERVICE_ID/env-vars" \
  | jq -e --arg k "Seed__SampleData" '(.envVars // .)[]? | select(.key==$k)' >/dev/null \
  && echo "  ✓ env var có mặt" \
  || echo "  ✗ env var THIẾU — sửa trong dashboard.render.com → Environment"

echo "→ Thử login bằng tài khoản data mẫu (chờ app ngủ dậy ~60s nếu cần)..."
for _ in $(seq 1 4); do
  LOGIN=$(curl -sS --max-time 90 -X POST "$BASE_URL/api/app/auth/login" \
    -H "Content-Type: application/json" \
    -d '{"email":"owner@klaundry.local","password":"Owner@12345"}')
  [[ "$LOGIN" == *"accessToken"* ]] && { echo "  ✓ Data mẫu OK — login được"; break; }
  echo "  ... chưa được ($LOGIN)"
  sleep 15
done

cat <<EOF

════════════════════════════════════════════
  URL      : ${SERVICE_URL:-https://${RENDER_SERVICE_NAME}.onrender.com}
  Admin    : ${SERVICE_URL:-https://${RENDER_SERVICE_NAME}.onrender.com}/admin/login
  Email    : $ADMIN_EMAIL
  Password : $ADMIN_PASSWORD
  Logs     : https://dashboard.render.com/web/$SERVICE_ID
════════════════════════════════════════════
Lần đầu vào web có thể chậm ~30-60s (free tier ngủ sau 15' idle).
Redeploy: git push rồi chạy lại ./deploy.sh
EOF
