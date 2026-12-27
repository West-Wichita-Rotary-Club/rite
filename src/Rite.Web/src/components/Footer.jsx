import { Link, useLocation } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";

export function Footer() {
  const { t } = useLanguage();
  const { pathname } = useLocation();

  return (
    <footer className="footer">
      <div className="footer-inner">
        <div>
          <p>{t("footerTitle")}</p>
          <p>{t("footerSub")}</p>
        </div>
        <div className="footer-links">
          <Link to="/guide">{t("guide.link")}</Link>
          {!pathname.startsWith("/feedback") && (
            <Link to="/feedback" state={{ from: pathname }}>
              {t("feedback.link")}
            </Link>
          )}
        </div>
      </div>
    </footer>
  );
}
