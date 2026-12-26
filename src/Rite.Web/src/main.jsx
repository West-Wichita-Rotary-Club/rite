import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router-dom";
import { App } from "./App.jsx";
import { LanguageProvider } from "./i18n.jsx";
import { api } from "./api.js";
import { AccountProvider } from "./context/AccountContext.jsx";
import "./styles.css";

// Wording changed on the site is fetched first, so pages don't open with the old
// text. If that is slow or fails, the site opens with its built-in wording.
Promise.race([
  api.getSiteText().then((data) => data.items).catch(() => []),
  new Promise((resolve) => setTimeout(resolve, 2000, []))
]).then((siteText) => {
  createRoot(document.getElementById("root")).render(
    <StrictMode>
      <BrowserRouter>
        <LanguageProvider siteText={siteText}>
          <AccountProvider>
            <App />
          </AccountProvider>
        </LanguageProvider>
      </BrowserRouter>
    </StrictMode>
  );
});
