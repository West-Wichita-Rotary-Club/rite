import { Link, NavLink, useLocation, useNavigate } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";
import { useAccount } from "../context/AccountContext.jsx";
import { useBoard } from "../context/BoardContext.jsx";
import { SECTIONS } from "./SubNav.jsx";

const isWithin = (pathname, page) => pathname === page || pathname.startsWith(`${page}/`);

export function Header() {
  const { t, lang, setLang } = useLanguage();
  const { account, signOut } = useAccount();
  const { canUse, unread, newFeedback } = useBoard();
  const navigate = useNavigate();
  const { pathname } = useLocation();

  return (
    <header className="site-header">
      <div className="header-inner">
        <NavLink to="/" className="brand">
          <img src="/assets/WestWichitaRotary.png" alt="Rotary Club of West Wichita" />
          <div className="brand-mark">
            <span className="brand-title">RITE</span>
            <span className="brand-subtitle">{t("siteSub")}</span>
          </div>
        </NavLink>
        <nav className="nav" aria-label="Primary">
          {Object.entries(SECTIONS).map(([key, pages]) => (
            <Link
              key={key}
              to={pages[0].to}
              className={`nav-button${pages.some((page) => isWithin(pathname, page.to)) ? " active" : ""}`}
            >
              {t(`nav.${key}`)}
            </Link>
          ))}
        </nav>
        <div className="header-actions">
          <div className="language-toggle" role="group" aria-label="Language">
            <button
              type="button"
              className={`lang-button${lang === "en" ? " active" : ""}`}
              onClick={() => setLang("en")}
            >
              EN
            </button>
            <button
              type="button"
              className={`lang-button${lang === "es" ? " active" : ""}`}
              onClick={() => setLang("es")}
            >
              ES
            </button>
          </div>
          {account ? (
            <>
              {canUse && (
                <NavLink to="/board" className="button ghost">
                  {t("nav.board")}{" "}
                  {unread > 0 && (
                    <span className="unread-count">
                      {unread > 99 ? "99+" : unread}{" "}
                      <span className="visually-hidden">{t("board.unread")}</span>
                    </span>
                  )}
                </NavLink>
              )}
              {(account.isEditor || account.isCoordinator) && (
                <NavLink to="/edit" className="button ghost">
                  {t("cms.navLink")}
                </NavLink>
              )}
              {account.isCoordinator && (
                <>
                  <NavLink to="/feedback/inbox" className="button ghost">
                    {t("feedback.inboxLink")}{" "}
                    {newFeedback > 0 && (
                      <span className="unread-count">
                        {newFeedback > 99 ? "99+" : newFeedback}{" "}
                        <span className="visually-hidden">{t("feedback.isNew")}</span>
                      </span>
                    )}
                  </NavLink>
                  <NavLink to="/coordinator" className="button ghost">
                    {t("labels.coordinatorNavLink")}
                  </NavLink>
                </>
              )}
              <NavLink to="/account" className="button ghost">
                {account.name || account.email}
              </NavLink>
              <button
                type="button"
                className="button gold"
                onClick={async () => {
                  await signOut();
                  navigate("/");
                }}
              >
                {t("labels.signOut")}
              </button>
            </>
          ) : (
            <>
              <NavLink to="/login" className="button ghost">
                {t("labels.signIn")}
              </NavLink>
              <NavLink to="/register" className="button gold">
                {t("labels.register")}
              </NavLink>
            </>
          )}
        </div>
      </div>
    </header>
  );
}
