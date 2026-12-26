import { useLanguage } from "../i18n.jsx";
import { useContent } from "../hooks/useContent.js";
import { api } from "../api.js";
import { ContentStatus } from "../components/ContentStatus.jsx";
import { StoryCards } from "../components/StoryCards.jsx";
import { SubNav } from "../components/SubNav.jsx";

export function Stories() {
  const { t } = useLanguage();
  const { status, data, error } = useContent(api.getStories);

  return (
    <section className="section">
      <h1 className="section-title">{t("sections.storiesTitle")}</h1>
      <p className="section-lede">{t("sections.storiesIntro")}</p>
      <SubNav section="community" />
      <ContentStatus status={status} error={error} />
      <StoryCards stories={data?.stories ?? []} />
    </section>
  );
}
