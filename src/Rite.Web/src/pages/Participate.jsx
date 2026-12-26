import { Link } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";
import { useContent } from "../hooks/useContent.js";
import { api } from "../api.js";
import { ContentStatus } from "../components/ContentStatus.jsx";
import { StoryCards } from "../components/StoryCards.jsx";
import { SubNav } from "../components/SubNav.jsx";

export function Participate() {
  const { t, localize } = useLanguage();
  const faq = useContent(api.getFaq);
  const stories = useContent(api.getStories);
  const hostFaqs = (faq.data?.faqs ?? []).filter((item) => item.id.startsWith("host-faq"));
  const recruiting = (stories.data?.stories ?? []).filter((story) => story.audiences?.includes("recruiting"));

  return (
    <section className="section">
      <h1 className="section-title">{t("participate.landingTitle")}</h1>
      <p className="section-lede">{t("participate.landingIntro")}</p>
      <SubNav section="participate" />

      <h2 className="card-title">{t("participate.teacherTitle")}</h2>
      <p>{t("participate.teacherBody")}</p>
      <div className="form-actions">
        <Link className="button gold" to="/register">
          {t("participate.registerCta")}
        </Link>
      </div>

      <h2 className="card-title">{t("participate.hostTitle")}</h2>
      <p>{t("participate.hostBody")}</p>
      <div className="form-actions">
        <Link className="button gold" to="/register">
          {t("participate.hostCta")}
        </Link>
      </div>
      <h3 className="card-title">{t("participate.hostFaqTitle")}</h3>
      <ContentStatus status={faq.status} error={faq.error} />
      <div className="faq-list">
        {hostFaqs.map((item) => (
          <article key={item.id} className="faq-item">
            <h4 className="card-title">{localize(item.question)}</h4>
            <p>{localize(item.answer)}</p>
          </article>
        ))}
      </div>

      <h2 className="card-title">{t("participate.volunteerTitle")}</h2>
      <p>{t("participate.volunteerBody")}</p>
      <div className="form-actions">
        <Link className="button ghost" to="/schools">
          {t("participate.seeSchools")}
        </Link>
      </div>

      <h2 className="card-title">{t("participate.storiesTitle")}</h2>
      <p>{t("participate.storiesIntro")}</p>
      <ContentStatus status={stories.status} error={stories.error} />
      <StoryCards stories={recruiting} />
      <div className="form-actions">
        <Link className="button ghost" to="/stories">
          {t("participate.seeAllStories")}
        </Link>
      </div>
    </section>
  );
}
