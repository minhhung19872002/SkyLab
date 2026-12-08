# Deploy https://skylab.bluestar.com.vn (VM BlueStar 14.225.83.93)

Stack riêng (DB riêng) trên VM dùng chung, độc lập với PROD (`cd.yml`, 42.96.16.210) và StarLab UAT (`lab-specimen-*` trên cùng VM).

| Thành phần | Ở đâu |
|---|---|
| Workflow | `.github/workflows/cd-bluestar.yml`: push `main` thì build 3 image lên GHCR rồi SSH deploy, cuối cùng chạy smoke test |
| Compose | `deploy/bluestar/docker-compose.yml` (project `skylab`, container `skylab-*`, không mở cổng ra host) |
| Secrets app | `~/SkyLab/deploy/bluestar/.env` trên VM (không có trong git) |
| Script deploy | `deploy/bluestar/skylab-deploy.sh`. **Bản chạy thật là bản sao** `~/apps/skylab-deploy.sh` |
| Reverse proxy | `~/proxy/sites/skylab.caddy` (bản gốc: `deploy/bluestar/skylab.caddy`). Một domain, chia theo path |
| Backup trước migrate | `~/backups/skylab/predeploy-*.sql.gz` (giữ 10 bản) |
| Bản đang chạy | `~/apps/skylab.REVISION` |

Không build trên VM: VM dùng chung, 11 GB RAM, không có swap. Lệnh `dotnet publish` đã từng làm treo máy.

## GitHub

Environment `bluestar` (chỉ cho nhánh `main`) có các secret `SSH_HOST`, `SSH_USER`, `SSH_PRIVATE_KEY`, `SSH_KNOWN_HOSTS`.
Key deploy bị khóa vào script trong `~/.ssh/authorized_keys` của `hung`:
`restrict,command="/home/hung/apps/skylab-deploy.sh" ssh-ed25519 … github-actions-deploy-skylab`.
Key này chỉ chạy được `<sha> pull`, không mở được shell.

## Sửa script deploy

Commit không làm đổi lệnh mà key chạy. Sau khi sửa `deploy/bluestar/skylab-deploy.sh`, phải chép lại bản sao lên VM:

```sh
scp deploy/bluestar/skylab-deploy.sh hung@14.225.83.93:apps/skylab-deploy.sh
```

## Vận hành trên VM

```sh
cd ~/SkyLab && deploy/bluestar/sl.sh ps
deploy/bluestar/sl.sh logs -f --tail 100 skylab-backend
```

## Rollback

Vào Actions, chọn **CD BlueStar**, bấm **Run workflow** và điền `image_sha` = SHA đầy đủ của một commit đã build trước đó.
Migration DB không tự quay lại. Nếu cần, restore từ `~/backups/skylab/`.
