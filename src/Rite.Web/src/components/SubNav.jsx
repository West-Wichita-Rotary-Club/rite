import { NavLink } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";

// The three top-level sections and the pages inside each. Header.jsx uses it to
// keep a section highlighted on its inner pages.
export const SECTIONS = {
  about: [
    { to: "/about", key: "about" },
    { to: "/history", key: "history" },
    { to: "/impact", key: "impact" },
    { to: "/faq", key: "faq" }
  ],
  participate: [
    { to: "/participate", key: "participate" },
    { to: "/schools", key: "schools" }
  ],
  community: [
    { to: "/community", key: "community" },
    { to: "/board", key: "board" },
    { to: "/alumni", key: "directory" },
    { to: "/stories", key: "stories" },
    { to: "/resources", key: "resources" },
    { to: "/training", key: "training" }
  ]
};

export function SubNav({ section }) {
  const { t } = useLanguage();

  return (
    <nav className="child-nav" aria-label={t("audience.subnavLabel")}>
      {SECTIONS[section].map((item) => (
        <NavLink
          key={item.to}
          to={item.to}
          className={({ isActive }) => `child-nav-button${isActive ? " active" : ""}`}
        >
          {t(`nav.${item.key}`)}
        </NavLink>
      ))}
    </nav>
  );
}
