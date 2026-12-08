# SkyLab

Monorepo hệ thống quản lý phòng thí nghiệm (LIMS).

| Thư mục | Nội dung | Chạy local |
|---|---|---|
| `SkyLab.BE/` | ABP Framework / .NET, PostgreSQL | xem `SkyLab.BE/README.md` |
| `SkyLab.FE/` | React + Vite + Ant Design | `cd SkyLab.FE && npm install && npm run dev` |

Code lấy từ nhánh `main` (PROD) của 2 repo cũ.

**Deploy:** push `main` = tự build image trên GitHub Actions và deploy PROD (`.github/workflows/cd.yml` + `deploy/deploy.sh`). Cấu hình lần đầu, rollback: [docs/deploy.md](docs/deploy.md).
