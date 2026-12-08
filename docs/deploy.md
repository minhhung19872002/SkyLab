# Deploy PROD (CI/CD)

## Tổng quan

| File | Chạy khi | Làm gì |
|---|---|---|
| `.github/workflows/ci.yml` | Pull request, push nhánh khác `main` | Build thử 3 Docker image (không push) |
| `.github/workflows/cd.yml` | Push `main`, hoặc bấm chạy tay | Build 3 image → GHCR → SSH vào VM PROD → `deploy/deploy.sh` → smoke test |

```
push main ─► GitHub Actions build song song:
               ghcr.io/<owner>/skylab-backend:<sha>
               ghcr.io/<owner>/skylab-db-migrator:<sha>
               ghcr.io/<owner>/skylab-frontend:<sha>
          ─► SSH hung@42.96.16.210, stream deploy/deploy.sh:
               cd /home/hung/prod
               docker pull 3 image  →  docker tag thành tên image compose đang dùng
               docker compose run --rm db-migrator          (migration DB)
               docker compose up -d --no-deps backend frontend
               chờ healthy
          ─► curl SITE_URL / API_URL/health
```

**Không build trên VM**: `dotnet publish` ăn vài GB RAM, build trên VM dễ làm treo
cả máy (đã xảy ra với BlueDental). VM chỉ pull image.

**Không đụng hạ tầng**: `docker-compose.yml` và `.env` (mật khẩu DB, domain, CORS…)
vẫn nằm trên server ở `/home/hung/prod`, không đưa vào git. Deploy chỉ thay
`backend` + `frontend` (và chạy `db-migrator`); postgres, redis, mongodb, gotenberg,
collabora và mọi volume giữ nguyên.

---

## Bước 1 — Khảo sát PROD hiện tại (làm 1 lần, trên VM, bằng user `hung`)

Cần biết 4 thứ trước khi chuyển. Chạy trên VM `42.96.16.210` bằng user `hung`
(user `danh` không đọc được `/home/hung/prod`):

```bash
# 1a. Script deploy cũ mà GitHub repo cũ đang gọi (forced-command "backend"/"frontend")
grep -n 'command=' ~/.ssh/authorized_keys
#     -> mở file script được nêu trong command="..." để xem nó làm gì ngoài build + up

# 1b. Tên service + tên image compose đang dùng
cd /home/hung/prod
docker compose config --services
docker compose config --images

# 1c. URL API mà frontend PROD đang được build với (VITE_API_BASE_URL)
grep -nE 'VITE_API_BASE_URL|FRONTEND_API_URL' docker-compose.yml .env

# 1d. Templates có bị mount từ bản clone repo BE cũ không? Có ai upload mẫu qua UI không?
docker compose config backend | grep -n -B2 -A2 'wwwroot/templates'
ls -d */                       # tìm thư mục clone repo BE cũ, vd lab-specimen-management-be/
git -C <thư-mục-clone-BE> status --short -- src/LabSpecimenManagement.HttpApi.Host/wwwroot/templates
```

Đối chiếu:

- **1b**: service phải tên `backend`, `db-migrator`, `frontend`. Nếu khác, khai báo
  thêm biến `BACKEND_SERVICE` / `MIGRATOR_SERVICE` / `FRONTEND_SERVICE` (xem
  `deploy/deploy.sh`) hoặc báo để sửa CD.
- **1c**: giá trị này dùng cho biến `VITE_API_BASE_URL` ở bước 3.
- **1d**: nếu `git status` có file sửa/mới trong `templates` (mẫu upload qua UI),
  **chép các file đó vào `SkyLab.BE/src/LabSpecimenManagement.HttpApi.Host/wwwroot/templates/`
  và commit** trước, vì bước 4 sẽ bỏ mount này.
- **1a**: nếu script cũ còn làm việc khác (vd cập nhật nginx, chạy script phụ), ghi
  lại để thêm vào `deploy/deploy.sh`.

## Bước 2 — Tạo SSH key riêng cho deploy

Trên **máy của bạn** (không phải VM), không đặt passphrase:

```bash
ssh-keygen -t ed25519 -C "skylab-github-deploy" -f ~/.ssh/skylab_deploy -N ""
```

Thêm nội dung `~/.ssh/skylab_deploy.pub` vào **cuối** `/home/hung/.ssh/authorized_keys`
trên VM (nhờ anh Hùng nếu cần). Lưu ý:

- Key này **không** có `command="..."` ở đầu dòng (deploy cần chạy `bash -s`).
- **Không sửa/xóa** dòng key cũ có `command=` — repo cũ vẫn dùng cho tới bước 5.
- `hung` phải thuộc group `docker`: `id hung` phải có `docker`.

Thử từ máy bạn: `ssh -i ~/.ssh/skylab_deploy hung@42.96.16.210 'docker compose version'`.

Lấy host key để ghim:

```bash
ssh-keyscan 42.96.16.210
```

## Bước 3 — Khai báo trên GitHub (repo SkyLab)

**3a. Environment `production`**: `Settings → Environments → New environment → production`.

Secrets (`Add environment secret`):

| Tên | Giá trị |
|---|---|
| `SSH_HOST` | `42.96.16.210` |
| `SSH_USER` | `hung` |
| `SSH_PRIVATE_KEY` | Toàn bộ file `~/.ssh/skylab_deploy` (cả dòng `-----BEGIN…` và `-----END…`) |
| `SSH_KNOWN_HOSTS` | Nguyên output của `ssh-keyscan 42.96.16.210` |
| `SSH_PORT` | Bỏ trống nếu là 22 |

Variables (`Add environment variable`):

| Tên | Giá trị | Bỏ trống thì |
|---|---|---|
| `COMPOSE_DIR` | `/home/hung/prod` | mặc định `/home/hung/prod` |
| `SITE_URL` | URL web PROD, vd `https://tihelab.vn` | bỏ qua kiểm tra web |
| `API_URL` | URL API PROD (gọi `API_URL/health`) | bỏ qua kiểm tra API |

Tuỳ chọn: tick **Required reviewers** (chọn chính bạn) → mỗi lần deploy PROD phải
bấm duyệt trong tab Actions, tránh push nhầm là lên PROD ngay.

**3b. Repository variable**: `Settings → Secrets and variables → Actions → Variables → New repository variable`:

| Tên | Giá trị |
|---|---|
| `VITE_API_BASE_URL` | Giá trị tìm được ở bước 1c |

(Đây là biến cấp repo, không phải environment, vì job build image không chạy trong environment.)

## Bước 4 — Bỏ mount templates trong compose PROD

Compose PROD cũ (theo bản trong repo BE) có dòng:

```yaml
    - ./lab-specimen-management-be/src/LabSpecimenManagement.HttpApi.Host/wwwroot/templates:/app/wwwroot/templates
```

Bản clone repo BE cũ sẽ không còn được cập nhật, nên nếu giữ mount này thì mẫu in
(BM01–BM05, báo giá, sổ nhận mẫu…) sẽ **đứng yên ở bản cũ**. Image mới đã có sẵn
templates bên trong, nên xóa dòng đó (nhớ làm bước 1d trước):

```bash
cd /home/hung/prod
cp docker-compose.yml docker-compose.yml.bak-$(date +%Y%m%d)
nano docker-compose.yml        # xóa dòng mount .../wwwroot/templates của service backend
docker compose config -q && echo OK
```

Sửa file chưa ảnh hưởng container đang chạy; thay đổi chỉ có hiệu lực ở lần deploy
kế tiếp. `deploy.sh` sẽ **báo lỗi và dừng** nếu mount này còn.

## Bước 5 — Tắt deploy PROD từ repo cũ

Nếu không tắt, push `main` ở repo cũ sẽ build lại code cũ và **đè lên PROD**.

- `homedew/LabSpecimenManagementDaklak.BE` → tab Actions → **Deploy Backend to PROD** → `…` → **Disable workflow**.
- `homedew/LabSpecimenManagementDaklak.FE` → tab Actions → **Deploy Frontend to PROD** → `…` → **Disable workflow**.
- Workflow UAT (`develop`) của repo cũ **giữ nguyên** nếu UAT vẫn deploy từ repo cũ.

Sau khi SkyLab deploy ổn vài lần, có thể xóa dòng key `command=` cũ khỏi
`authorized_keys` của `hung`.

## Bước 6 — Deploy lần đầu

Code `main` của SkyLab đang **trùng với PROD hiện tại** (BE `91343cd`, FE `1dca147`),
nên lần đầu chỉ là đổi cách deploy, chức năng không đổi — dùng để kiểm tra đường ống.

1. Tab **Actions → CD → Run workflow** (nhánh `main`, để trống `image_sha`).
2. Theo dõi log job **Deploy PROD**: bước `[1/6]` in image đang chạy (ghi lại phòng
   cần quay về), `[4/6]` migrator, `[5/6]` chờ `backend: healthy`.
3. Mở web PROD, đăng nhập, in thử 1 phiếu kết quả (kiểm tra templates).

Từ giờ: **push `main` = tự deploy PROD** (trừ khi commit chỉ sửa `*.md` / `docs/`).

## Rollback

- **Về một commit đã deploy trước** (image còn trên GHCR): Actions → CD → Run
  workflow → điền `image_sha` = SHA commit đó. Không build lại, chỉ deploy.
- **Lần đầu bị lỗi, muốn về đúng image cũ build trên VM**: trên VM, image cũ vẫn còn
  (ID in ở bước `[1/6]`):

  ```bash
  cd /home/hung/prod
  docker tag <IMAGE_ID_CŨ_backend>  <tên image backend ở bước 1b>
  docker tag <IMAGE_ID_CŨ_frontend> <tên image frontend ở bước 1b>
  docker compose up -d --no-deps --no-build backend frontend
  ```

- **Migration DB không tự quay lại.** Nếu commit mới có migration làm hỏng dữ
  liệu, phải restore từ backup (`/home/hung/prod/backup-s3.sh` chạy 02:00 hằng ngày).

## Ghi chú

- Package GHCR (`skylab-*`) là private. Job deploy đăng nhập GHCR cho VM bằng
  `GITHUB_TOKEN` của chính nó, vào `~/.cache/skylab-ghcr`, xóa khi xong — không cần PAT.
- `deploy.sh` chỉ dọn image dangling có nhãn của repo SkyLab (VM chạy chung nhiều hệ thống).
- `Dockerfile` của FE đang bỏ qua lỗi TypeScript (`npm run build || npx vite build`),
  nên CI xanh không có nghĩa là `tsc` sạch.
