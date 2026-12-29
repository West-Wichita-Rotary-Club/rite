import { createContext, useContext, useEffect, useMemo, useState } from "react";

// All built-in wording, in both languages. The API reads the same file to give search
// engines the text of each page (src/Rite.Api/Seo). `seo` holds each public page's title
// and description. JSON, so no comments and no functions in it.
import copy from "./copy.json";

export const builtInCopy = copy;

function readPath(lang, path) {
  return path.split(".").reduce((value, key) => value?.[key], copy[lang]);
}

export function localize(value, lang) {
  return value && typeof value === "object" ? value[lang] ?? value.en : value;
}

const LanguageContext = createContext(null);

// siteText: wording changed on the site ([{ id, text: { en, es } }]), used in place
// of the built-in wording above.
export function LanguageProvider({ children, siteText }) {
  const [lang, setLang] = useState(() => {
    try {
      return window.localStorage.getItem("rite-lang") === "es" ? "es" : "en";
    } catch {
      return "en";
    }
  });

  const changed = useMemo(() => new Map((siteText ?? []).map((item) => [item.id, item.text])), [siteText]);

  // For screen readers, spelling checks and browser translation
  useEffect(() => {
    document.documentElement.lang = lang;
  }, [lang]);

  const value = useMemo(
    () => ({
      lang,
      setLang: (next) => {
        setLang(next);
        try {
          window.localStorage.setItem("rite-lang", next);
        } catch {
          // Private-browsing modes may block storage; language just won't persist.
        }
      },
      t: (path) => (changed.has(path) ? localize(changed.get(path), lang) : readPath(lang, path)),
      localize: (localizedValue) => localize(localizedValue, lang)
    }),
    [lang, changed]
  );

  return <LanguageContext.Provider value={value}>{children}</LanguageContext.Provider>;
}

export function useLanguage() {
  const context = useContext(LanguageContext);
  if (!context) {
    throw new Error("useLanguage must be used within a LanguageProvider");
  }
  return context;
}
