#!/usr/bin/env bash
# SkyLab PROD deploy — chạy TRÊN VM. CD (.github/workflows/cd.yml) stream file này
# qua ssh ("bash -s"), nên VM không cần clone repo SkyLab.
#
# KHÔNG build trên VM: kéo image đã build sẵn trên GitHub Actions (GHCR), gán lại
# đúng tên image mà docker-compose.yml trên server đang dùng, chạy migrator, rồi
# tạo lại container backend + frontend. Hạ tầng (postgres, redis, mongodb,
# gotenberg, collabora) và volume KHÔNG bị đụng tới.
#
# Chạy tay trên VM (vd rollback về 1 commit cũ đã build):
#   SHA=<sha>; OWNER=minhhung19872002
#   BACKEND_IMAGE=ghcr.io/$OWNER/skylab-backend:$SHA \
#   MIGRATOR_IMAGE=ghcr.io/$OWNER/skylab-db-migrator:$SHA \
#   FRONTEND_IMAGE=ghcr.io/$OWNER/skylab-frontend:$SHA \
#   bash deploy.sh
# (cần `docker login ghcr.io` trước, vì package GHCR là private)
set -euo pipefail

: "${BACKEND_IMAGE:?thiếu BACKEND_IMAGE}"
: "${MIGRATOR_IMAGE:?thiếu MIGRATOR_IMAGE}"
: "${FRONTEND_IMAGE:?thiếu FRONTEND_IMAGE}"
COMPOSE_DIR=${COMPOSE_DIR:-/home/hung/prod}
BACKEND_SERVICE=${BACKEND_SERVICE:-backend}
MIGRATOR_SERVICE=${MIGRATOR_SERVICE:-db-migrator}
FRONTEND_SERVICE=${FRONTEND_SERVICE:-frontend}
# CD đăng nhập GHCR vào docker config tạm này (không đụng ~/.docker dùng chung).
GHCR_CONFIG=${GHCR_CONFIG:-$HOME/.cache/skylab-ghcr}
IMAGE_SOURCE=${IMAGE_SOURCE:-}

cd "$COMPOSE_DIR"
docker compose config -q || { echo "::error::docker compose config lỗi trong $COMPOSE_DIR"; exit 1; }

# Tên image compose dùng cho 1 service: `image:` của chính service đó nếu có,
# không thì (service chỉ có `build:`) compose tự đặt "<project>-<service>".
# Không dùng `config --images <svc>`: nó in lẫn image của các service phụ thuộc.
compose_image() {
  local svc=$1 cfg project img
  cfg=$(docker compose config "$svc" 2>/dev/null | tr -d '\r') || true
  project=$(sed -n 's/^name: *//p' <<<"$cfg" | head -n1)
  img=$(awk -v want="  $svc:" '
    /^services:/ { in_s = 1; next }
    in_s && /^[^ ]/ { in_s = 0 }
    in_s && /^  [^ ]/ { cur = ($0 == want); if (cur) found = 1; next }
    in_s && cur && /^    image: / { sub(/^    image: */, ""); gsub(/["\047]/, ""); print; exit }
    END { if (!found) exit 3 }' <<<"$cfg") \
    || { echo "::error::Không tìm thấy service '$svc' trong $COMPOSE_DIR" >&2; return 1; }
  [[ -n "$project" || -n "$img" ]] || { echo "::error::Không xác định được tên image của '$svc'" >&2; return 1; }
  printf '%s' "${img:-$project-$svc}"
}

wait_healthy() {
  local svc=$1 cid st=starting
  cid=$(docker compose ps -q "$svc")
  [[ -n "$cid" ]] || { echo "::error::Service $svc không chạy"; return 1; }
  # Image không có HEALTHCHECK -> chỉ cần container đang chạy.
  if [[ -z "$(docker inspect -f '{{if .State.Health}}y{{end}}' "$cid")" ]]; then
    [[ "$(docker inspect -f '{{.State.Running}}' "$cid")" == true ]]; return
  fi
  for _ in $(seq 1 60); do
    st=$(docker inspect -f '{{.State.Health.Status}}' "$cid")
    [[ "$st" == healthy ]] && { echo "    $svc: healthy"; return 0; }
    [[ "$st" == unhealthy ]] && break
    sleep 5
  done
  echo "::error::$svc không healthy (trạng thái: $st). Log 100 dòng cuối:"
  docker compose logs --tail=100 "$svc" || true
  return 1
}

echo "==> [1/6] Đang chạy (ghi lại để rollback)"
for svc in "$BACKEND_SERVICE" "$FRONTEND_SERVICE"; do
  cid=$(docker compose ps -q "$svc" || true)
  if [[ -n "$cid" ]]; then echo "    $svc: $(docker inspect -f '{{.Config.Image}} {{.Image}}' "$cid")"; fi
done

BACKEND_TAG=$(compose_image "$BACKEND_SERVICE")
MIGRATOR_TAG=$(compose_image "$MIGRATOR_SERVICE")
FRONTEND_TAG=$(compose_image "$FRONTEND_SERVICE")
echo "    image compose: $BACKEND_TAG | $MIGRATOR_TAG | $FRONTEND_TAG"

# Compose PROD cũ bind-mount wwwroot/templates từ bản clone repo BE cũ. Bản clone
# đó không còn được cập nhật -> mẫu in (BM01..., báo giá) sẽ đứng yên ở bản cũ dù
# code mới đã đổi. Phải bỏ mount đó (xem docs/deploy.md bước 4) trước khi deploy.
if docker compose config "$BACKEND_SERVICE" | grep -qE 'target: /app/wwwroot/templates/?$'; then
  echo "::error::Service $BACKEND_SERVICE còn mount /app/wwwroot/templates từ ngoài image -> mẫu in sẽ không cập nhật. Xem docs/deploy.md bước 4."
  exit 1
fi

echo "==> [2/6] Kéo image đã build sẵn"
pull() { if [[ -d "$GHCR_CONFIG" ]]; then docker --config "$GHCR_CONFIG" pull -q "$1"; else docker pull -q "$1"; fi; }
pull "$BACKEND_IMAGE"
pull "$MIGRATOR_IMAGE"
pull "$FRONTEND_IMAGE"

echo "==> [3/6] Gán tên image compose đang dùng"
docker tag "$BACKEND_IMAGE"  "$BACKEND_TAG";  echo "    $BACKEND_IMAGE -> $BACKEND_TAG"
docker tag "$MIGRATOR_IMAGE" "$MIGRATOR_TAG"; echo "    $MIGRATOR_IMAGE -> $MIGRATOR_TAG"
docker tag "$FRONTEND_IMAGE" "$FRONTEND_TAG"; echo "    $FRONTEND_IMAGE -> $FRONTEND_TAG"
docker rmi "$BACKEND_IMAGE" "$MIGRATOR_IMAGE" "$FRONTEND_IMAGE" >/dev/null || true  # chỉ gỡ tag ghcr

echo "==> [4/6] Chạy migrator"
if ! docker compose run --rm --no-deps "$MIGRATOR_SERVICE"; then
  echo "::error::MIGRATOR THẤT BẠI — backend/frontend chưa bị thay, vẫn chạy bản cũ."
  exit 1
fi

echo "==> [5/6] Tạo lại backend + frontend (không đụng hạ tầng)"
docker compose up -d --no-deps --no-build "$BACKEND_SERVICE" "$FRONTEND_SERVICE"
wait_healthy "$BACKEND_SERVICE"
wait_healthy "$FRONTEND_SERVICE"

echo "==> [6/6] Dọn image cũ của SkyLab"
# Chỉ xóa image dangling CÓ nhãn của repo này — VM chạy chung nhiều hệ thống khác.
if [[ -n "$IMAGE_SOURCE" ]]; then
  docker image prune -f --filter "label=org.opencontainers.image.source=$IMAGE_SOURCE" >/dev/null || true
fi
docker compose ps

echo "Deploy xong: ${DEPLOY_SHA:-?}"
