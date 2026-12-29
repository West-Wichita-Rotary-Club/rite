import { useEffect } from "react";
import { builtInCopy, useLanguage } from "../i18n.jsx";

// Pages search engines leave out have no `seo` wording; they use their own heading.
// src/Rite.Api/Seo/SeoPages.cs has the same list.
const PRIVATE_TITLES = {
  register: "sections.registerTitle",
  login: "sections.loginTitle",
  account: "sections.accountTitle",
  coordinator: "sections.coordinatorTitle",
  edit: "cms.title",
  board: "board.title",
  feedback: "feedback.title"
};

// The tab title of a page, or null for one alumni or school page: those set their own,
// once the name is loaded.
export function useSectionTitle(pathname) {
  const { t } = useLanguage();
  const [section = "home", detail] = pathname.toLowerCase().split("/").filter(Boolean);
  if (detail && (section === "alumni" || section === "schools")) {
    return null;
  }
  if (Object.hasOwn(builtInCopy.en.seo, section)) {
    return t(`seo.${section}.title`);
  }
  return `${t(PRIVATE_TITLES[section] ?? "labels.notFound").replace(/\.$/, "")} | RITE`;
}

export function usePageTitle(title) {
  useEffect(() => {
    if (title) {
      document.title = title;
    }
  }, [title]);
}
