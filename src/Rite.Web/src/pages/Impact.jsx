import { useLanguage } from "../i18n.jsx";
import { ImpactStats } from "../components/ImpactStats.jsx";
import { SubNav } from "../components/SubNav.jsx";

export function Impact() {
  const { t } = useLanguage();

  return (
    <section className="section">
      <h1 className="section-title">{t("sections.impactTitle")}</h1>
      <p className="section-lede">{t("sections.impactIntro")}</p>
      <SubNav section="about" />
      <ImpactStats />
    </section>
  );
}
