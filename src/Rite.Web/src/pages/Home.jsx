import { Link } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";
import { useContent } from "../hooks/useContent.js";
import { api } from "../api.js";
import { ContentStatus } from "../components/ContentStatus.jsx";
import { ImpactStats } from "../components/ImpactStats.jsx";
import { StoryCards } from "../components/StoryCards.jsx";

const AUDIENCES = [
  { key: "recruit", to: "/participate", band: "gold" },
  { key: "alumni", to: "/community", band: "royal" },
  { key: "active", to: "/resources", band: "turquoise" }
];

export function Home() {
  const { t } = useLanguage();
  const { status, data, error } = useContent(api.getStories);

  return (
    <>
      <section className="hero">
        <div className="hero-inner">
          <div>
            <p className="eyebrow">{t("motto")}</p>
            <h1>{t("heroTitle")}</h1>
            <p>{t("heroBody")}</p>
            <div className="hero-actions">
              <Link className="button gold" to="/about">
                {t("heroPrimary")}
              </Link>
              <Link className="button outline" to="/stories">
                {t("heroSecondary")}
              </Link>
            </div>
          </div>
          <div className="hero-panel">
            <img src="/assets/RITE-Hero-Graphic.jpg" alt={t("areasAlt")} width="1200" height="675" fetchpriority="high" />
          </div>
        </div>
      </section>

      <section className="section">
        <h2 className="section-title">{t("audience.cardsTitle")}</h2>
        <p className="section-lede">{t("audience.cardsIntro")}</p>
        <div className="card-grid">
          {AUDIENCES.map(({ key, to, band }) => (
            <article key={key} className={`card ${band}`}>
              <h3 className="card-title">{t(`audience.${key}Title`)}</h3>
              <p>{t(`audience.${key}Body`)}</p>
              <div className="form-actions">
                <Link className="button ghost" to={to}>
                  {t(`audience.${key}Cta`)}
                </Link>
              </div>
            </article>
          ))}
        </div>
      </section>

      <section className="section">
        <h2 className="section-title">{t("sections.impactTitle")}</h2>
        <p className="section-lede">{t("sections.impactIntro")}</p>
        <ImpactStats limit={4} />
      </section>

      <section className="section">
        <h2 className="section-title">{t("sections.storiesTitle")}</h2>
        <ContentStatus status={status} error={error} />
        <StoryCards stories={(data?.stories ?? []).slice(0, 3)} />
      </section>
    </>
  );
}
