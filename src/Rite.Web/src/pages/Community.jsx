import { Link } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";
import { useAccount } from "../context/AccountContext.jsx";
import { useContent } from "../hooks/useContent.js";
import { api } from "../api.js";
import { ContentStatus } from "../components/ContentStatus.jsx";
import { StoryCards } from "../components/StoryCards.jsx";
import { SubNav } from "../components/SubNav.jsx";

export function Community() {
  const { t, localize } = useLanguage();
  const { account } = useAccount();
  // Only memories a coordinator approved; the server decides which those are
  const memories = useContent(api.getCommunityMemories);
  const stories = useContent(api.getStories);
  const resources = useContent(api.getResources);
  const communityStories = (stories.data?.stories ?? []).filter(
    (story) => story.audiences?.includes("alumni") || story.audiences?.includes("active")
  );
  const activeResources = (resources.data?.resources ?? []).filter((item) => item.audiences?.includes("active"));

  return (
    <section className="section">
      <h1 className="section-title">{t("community.landingTitle")}</h1>
      <p className="section-lede">{t("community.landingIntro")}</p>
      <SubNav section="community" />

      <h2 className="card-title">{t("community.cohortTitle")}</h2>
      <p>{t("community.cohortBody")}</p>

      <h2 className="card-title">{t("community.memoriesTitle")}</h2>
      <ContentStatus status={memories.status} error={memories.error} />
      {memories.status === "ready" && memories.data.length === 0 && (
        <p className="empty-note">{t("community.memoriesEmpty")}</p>
      )}
      <div className="card-grid">
        {(memories.data ?? []).map((memory) => (
          <article key={memory.id} className="card gold">
            <h3 className="card-title">{memory.title}</h3>
            <p className="memory-text">{memory.text}</p>
            {memory.photos.map((photo) => (
              <img
                key={photo.id}
                className="community-photo"
                src={photo.url}
                alt={`${t("community.memoryPhotoAlt")}: ${memory.title}`}
                loading="lazy"
              />
            ))}
          </article>
        ))}
      </div>
      <div className="form-actions">
        <Link className="button gold" to={account ? "/account" : "/register"}>
          {t("community.storyCta")}
        </Link>
      </div>

      <h2 className="card-title">{t("sections.storiesTitle")}</h2>
      <ContentStatus status={stories.status} error={stories.error} />
      <StoryCards stories={communityStories} />
      <div className="form-actions">
        <Link className="button ghost" to="/alumni">
          {t("community.directoryCta")}
        </Link>
      </div>

      <h2 className="card-title">{t("community.currentTitle")}</h2>
      <p>{t("community.currentBody")}</p>
      <ContentStatus status={resources.status} error={resources.error} />
      <div className="resource-grid">
        {activeResources.map((resource) => (
          <article key={resource.id} className="card royal">
            <h3 className="card-title">{localize(resource.title)}</h3>
            <p>{localize(resource.body)}</p>
          </article>
        ))}
      </div>
      <div className="form-actions">
        <Link className="button ghost" to="/resources">
          {t("community.resourcesCta")}
        </Link>
      </div>
    </section>
  );
}
