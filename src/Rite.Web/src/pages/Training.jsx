import { Link } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";
import { useAccount } from "../context/AccountContext.jsx";
import { SubNav } from "../components/SubNav.jsx";
import { guideAudiences } from "../lib/guide.js";

const FILES = "/assets/training";
const HANDOUTS = ["teacher", "host", "leader"];

export function Training() {
  const { t } = useLanguage();
  const { account } = useAccount();
  const staff = guideAudiences(account).filter((name) => name === "editor" || name === "coordinator");

  return (
    <section className="section">
      <h1 className="section-title">{t("training.title")}</h1>
      <p className="section-lede">{t("training.intro")}</p>
      <SubNav section="community" />
      <div className="form-actions">
        <Link className="button gold" to="/guide">
          {t("training.start")}
        </Link>
      </div>

      <h2 className="form-title">{t("training.groupsTitle")}</h2>
      <div className="resource-grid">
        {HANDOUTS.map((name) => (
          <Card key={name} title={t(`guide.audiences.${name}`)} body={t(`training.${name}Body`)}>
            <GuideLink name={name} />
            <a className="button ghost" href={`${FILES}/RITE-handout-${name}.pdf`} target="_blank" rel="noreferrer">
              {t("training.handout")}
              <span className="visually-hidden">: {t(`guide.audiences.${name}`)}</span>
            </a>
          </Card>
        ))}
        {staff.map((name) => (
          <Card key={name} title={t(`guide.audiences.${name}`)} body={t(`training.${name}Body`)}>
            <GuideLink name={name} />
          </Card>
        ))}
      </div>

      <h2 className="form-title">{t("training.presentTitle")}</h2>
      <article className="card gold">
        <h3 className="card-title">{t("training.slidesTitle")}</h3>
        <p>{t("training.slidesBody")}</p>
        <div className="form-actions">
          <a className="button gold" href={`${FILES}/RITE-site-tour.pptx`} download>
            {t("training.slides")}
          </a>
        </div>
      </article>
    </section>
  );
}

function Card({ title, body, children }) {
  return (
    <article className="card royal">
      <h3 className="card-title">{title}</h3>
      <p>{body}</p>
      <div className="form-actions">{children}</div>
    </article>
  );
}

function GuideLink({ name }) {
  const { t } = useLanguage();
  return (
    <Link className="button ghost" to={`/guide?for=${name}`}>
      {t("training.steps")}
      <span className="visually-hidden">: {t(`guide.audiences.${name}`)}</span>
    </Link>
  );
}
