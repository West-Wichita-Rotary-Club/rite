import { Link, useSearchParams } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";
import { useAccount } from "../context/AccountContext.jsx";
import { useContent } from "../hooks/useContent.js";
import { api } from "../api.js";
import { ContentStatus } from "../components/ContentStatus.jsx";
import { guideAudiences, guideParts, guideSteps } from "../lib/guide.js";

const ALL = "all";

export function Guide() {
  const { t } = useLanguage();
  const { account } = useAccount();
  const { status, data, error } = useContent(api.getGuide);
  const [params] = useSearchParams();
  const audiences = guideAudiences(account);
  const wanted = params.get("for");
  const chosen = wanted === ALL || audiences.includes(wanted) ? wanted : "everyone";
  const topics = data?.topics ?? [];

  return (
    <section className="section guide">
      <h1 className="section-title">{t("guide.title")}</h1>
      <p className="section-lede">{t("guide.intro")}</p>
      <p className="print-only">rite-ict.org/guide</p>
      <nav className="child-nav" aria-label={t("guide.title")}>
        {[...audiences, ALL].map((name) => (
          <Link
            key={name}
            to={`/guide?for=${name}`}
            className={`child-nav-button${chosen === name ? " active" : ""}`}
            aria-current={chosen === name ? "page" : undefined}
          >
            {t(`guide.audiences.${name}`)}
          </Link>
        ))}
      </nav>
      <ContentStatus status={status} error={error} />
      {status === "ready" && (
        <>
          <div className="form-actions no-print">
            <button type="button" className="button ghost" onClick={() => window.print()}>
              {t("guide.print")}
            </button>
          </div>
          {(chosen === ALL ? audiences : [chosen]).map((name) => (
            <section key={name} aria-labelledby={`guide-${name}`}>
              <h2 className="form-title" id={`guide-${name}`}>
                {t(`guide.audiences.${name}`)}
              </h2>
              {topics
                .filter((topic) => topic.audience === name)
                .map((topic) => (
                  <Topic key={topic.id} topic={topic} />
                ))}
            </section>
          ))}
        </>
      )}
      <p className="no-print">
        {t("guide.stuck")} <Link to="/feedback">{t("feedback.link")}</Link>
      </p>
    </section>
  );
}

function Topic({ topic }) {
  const { t, lang, localize } = useLanguage();
  const text = (line) =>
    guideParts(line, t).map((part, index) => (part.label ? <strong key={index}>{part.text}</strong> : part.text));

  return (
    <article className="card guide-topic">
      <div>
        <h3 className="card-title">{localize(topic.title)}</h3>
        <ol>
          {guideSteps(localize(topic.steps)).map((step, index) => (
            <li key={index}>{text(step)}</li>
          ))}
        </ol>
        {localize(topic.tip) && (
          <p className="guide-tip">
            <strong>{t("guide.tip")}:</strong> {text(localize(topic.tip))}
          </p>
        )}
      </div>
      {topic.picture && (
        <img
          src={`/assets/guide/${topic.id}-${lang}.png`}
          alt={`${t("guide.pictureAlt")}: ${localize(topic.title)}`}
        />
      )}
    </article>
  );
}
