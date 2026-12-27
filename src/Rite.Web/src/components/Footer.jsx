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
        {!pathname.startsWith("/feedback") && (
          <Link className="footer-link" to="/feedback" state={{ from: pathname }}>
            {t("feedback.link")}
          </Link>
        )}
      </div>
    </footer>
  );
}
