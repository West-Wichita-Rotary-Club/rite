import { Link } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";
import { useContent } from "../hooks/useContent.js";
import { api } from "../api.js";
import { ContentStatus } from "../components/ContentStatus.jsx";
import { ImpactStats } from "../components/ImpactStats.jsx";
import { SubNav } from "../components/SubNav.jsx";

export function About() {
  const { t, localize } = useLanguage();
  const { status, data, error } = useContent(api.getProgramCycle);

  return (
    <section className="section">
      <h1 className="section-title">{t("about.landingTitle")}</h1>
      <p className="section-lede">{t("about.landingIntro")}</p>
      <SubNav section="about" />

      <h2 className="card-title">{t("about.whyTitle")}</h2>
      <p>{t("about.whyBody")}</p>

      <h2 className="card-title">{t("about.howTitle")}</h2>
      <p>{t("about.howIntro")}</p>
      <ContentStatus status={status} error={error} />
      {status === "ready" && (
        <div className="timeline">
          {data.phases.map((phase) => (
            <article key={phase.id} className="timeline-card">
              <p className="timeline-year">{localize(phase.period)}</p>
              <div>
                <h3 className="card-title">{localize(phase.title)}</h3>
                <p>{localize(phase.body)}</p>
              </div>
            </article>
          ))}
        </div>
      )}

      <h2 className="card-title">{t("sections.impactTitle")}</h2>
      <p>{t("sections.impactIntro")}</p>
      <ImpactStats />
      <div className="form-actions">
        <Link className="button ghost" to="/history">
          {t("about.seeFullHistory")}
        </Link>
        <Link className="button ghost" to="/faq">
          {t("about.seeFaq")}
        </Link>
      </div>
    </section>
  );
}
