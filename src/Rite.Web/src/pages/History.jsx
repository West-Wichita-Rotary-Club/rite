import { useLanguage } from "../i18n.jsx";
import { useContent } from "../hooks/useContent.js";
import { api } from "../api.js";
import { ContentStatus } from "../components/ContentStatus.jsx";
import { SubNav } from "../components/SubNav.jsx";

export function History() {
  const { t, localize } = useLanguage();
  const { status, data, error } = useContent(api.getTimeline);
  // By first year, because new entries are added to the end on the site
  const milestones = [...(data?.milestones ?? [])].sort((a, b) => parseInt(a.year, 10) - parseInt(b.year, 10));

  return (
    <section className="section">
      <h1 className="section-title">{t("sections.historyTitle")}</h1>
      <p className="section-lede">{t("sections.historyIntro")}</p>
      <SubNav section="about" />
      <ContentStatus status={status} error={error} />
      {status === "ready" && (
        <div className="timeline">
          {milestones.map((milestone) => (
            <article key={milestone.id} className="timeline-card">
              <p className="timeline-year">{milestone.year}</p>
              <div>
                <h2 className="card-title">{localize(milestone.title)}</h2>
                <p>{localize(milestone.body)}</p>
              </div>
            </article>
          ))}
        </div>
      )}
    </section>
  );
}
