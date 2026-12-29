import { Outlet, useLocation } from "react-router-dom";
import { BoardProvider } from "../context/BoardContext.jsx";
import { usePageTitle, useSectionTitle } from "../hooks/usePageTitle.js";
import { Header } from "./Header.jsx";
import { Footer } from "./Footer.jsx";

export function Layout() {
  const { pathname } = useLocation();
  usePageTitle(useSectionTitle(pathname));

  return (
    <BoardProvider>
      <div className="app-shell">
        <Header />
        <main>
          <Outlet />
        </main>
        <Footer />
      </div>
    </BoardProvider>
  );
}
