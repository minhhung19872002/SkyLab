import { createRoot } from "react-dom/client";
import { App as AntApp, ConfigProvider } from "antd";
import { HelmetProvider } from "react-helmet-async";
import viVN from "antd/locale/vi_VN";
import "antd/dist/reset.css";
import "./styles/tokens.css";
import "./styles/variables.css";
import "./index.css";
import "./styles/skylab-antd.css";
import "./i18n/config";
import App from "./App.tsx";
import theme from "./theme";
import { registerSW } from "virtual:pwa-register";
import { OFFLINE_ENABLED } from "./config/features";

if (!OFFLINE_ENABLED) {
  // Offline tạm tắt: gỡ service worker cũ + xoá Cache Storage còn trên máy (nguồn gây dính bản cũ).
  // Máy đang chạy bản cũ thì sw.js tự huỷ (vite.config selfDestroying) lo phần gỡ + tải lại trang.
  navigator.serviceWorker
    ?.getRegistrations()
    .then((registrations) => Promise.all(registrations.map((r) => r.unregister())))
    .catch(() => undefined);
  if ("caches" in window) {
    caches
      .keys()
      .then((names) => Promise.all(names.map((name) => caches.delete(name))))
      .catch(() => undefined);
  }
} else {
  // Register service worker for PWA offline support
  registerSW({
    onNeedRefresh() {
      // Dispatch event để AppUpdateNotification hiển thị dialog
      window.dispatchEvent(new CustomEvent("sw-update-available"));
    },
    onOfflineReady() {
      console.log("App ready to work offline");
    },
    onRegistered(registration) {
      console.log("Service Worker registered:", registration);
      // Kiểm tra SW update định kỳ (mỗi 5 phút)
      if (registration) {
        setInterval(() => {
          registration.update();
        }, 5 * 60 * 1000);
      }
    },
    onRegisterError(error) {
      console.error("Service Worker registration error:", error);
    },
  });
}

// Modal.confirm/info/warning/error, message, notification tĩnh render ngoài cây React
// → không nhận ConfigProvider bên dưới. holderRender bọc chúng để cũng căn giữa + đúng theme/locale.
ConfigProvider.config({
  holderRender: (children) => (
    <ConfigProvider theme={theme} locale={viVN} modal={{ centered: true }}>
      {children}
    </ConfigProvider>
  ),
});

createRoot(document.getElementById("root")!).render(
  <HelmetProvider>
    <ConfigProvider theme={theme} locale={viVN} modal={{ centered: true }}>
      <AntApp>
        <App />
      </AntApp>
    </ConfigProvider>
  </HelmetProvider>
);
