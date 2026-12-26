import { Outlet } from "react-router-dom";
import { BoardProvider } from "../context/BoardContext.jsx";
import { Header } from "./Header.jsx";
import { Footer } from "./Footer.jsx";

export function Layout() {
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
