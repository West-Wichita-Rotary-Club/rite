import { useState } from "react";
import { Link, useLocation } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";
import { useAccount } from "../context/AccountContext.jsx";
import { api } from "../api.js";

const KINDS = ["question", "problem", "idea"];

export function Feedback() {
  const { t, lang } = useLanguage();
  const { account, status } = useAccount();
  // Set by the link in Footer.jsx
  const page = useLocation().state?.from ?? "";
  const [sent, setSent] = useState(false);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function send(event) {
    event.preventDefault();
    const form = Object.fromEntries(new FormData(event.currentTarget));
    setBusy(true);
    setError("");
    let result;
    try {
      result = await api.sendFeedback({ ...form, page, language: lang });
    } catch (_error) {
      result = { ok: false };
    }
    setBusy(false);
    if (result.ok) {
      setSent(true);
    } else {
      setError(t(`feedback.errors.${result.data?.error}`) ?? t("feedback.errors.send"));
    }
  }

  if (sent) {
    return (
      <section className="section">
        <h1 className="section-title">{t("feedback.thanksTitle")}</h1>
        <p className="section-lede" role="status">
          {t("feedback.thanks")}
        </p>
        <div className="form-actions">
          {page && (
            <Link className="button gold" to={page}>
              {t("feedback.goBack")}
            </Link>
          )}
          <button type="button" className="button ghost" onClick={() => setSent(false)}>
            {t("feedback.another")}
          </button>
        </div>
      </section>
    );
  }

  return (
    <section className="section">
      <h1 className="section-title">{t("feedback.title")}</h1>
      <p className="section-lede">{t("feedback.intro")}</p>
      <p>
        {t("feedback.faqFirst")} <Link to="/faq">{t("nav.faq")}</Link> · <Link to="/guide">{t("guide.title")}</Link>
      </p>
      {/* Drawn once the account is known, so the email can start filled in */}
      {status !== "loading" && (
        <form className="form-card feedback-form" onSubmit={send}>
          <fieldset className="cms-group">
            <legend>{t("feedback.kind")}</legend>
            {KINDS.map((kind) => (
              <label className="cms-check" key={kind}>
                <input type="radio" name="kind" value={kind} required />
                {t(`feedback.kinds.${kind}`)}
              </label>
            ))}
          </fieldset>
          <label className="field">
            {t("feedback.message")}
            <textarea name="message" required maxLength={5000} rows={7} />
          </label>
          <label className="field">
            {t("feedback.email")}
            <input type="email" name="email" maxLength={256} autoComplete="email" defaultValue={account?.email ?? ""} />
          </label>
          {/* Hidden from people; a program that fills it in is ignored by the server */}
          <div className="visually-hidden" aria-hidden="true">
            <label>
              Website
              <input name="website" tabIndex={-1} autoComplete="off" />
            </label>
          </div>
          <p className="privacy-note">
            {t("feedback.privacy")} {t("feedback.included")}
            {page && ` ${t("feedback.page")}: ${page}`}
          </p>
          {error && (
            <div className="status-panel warning" role="alert">
              {error}
            </div>
          )}
          <div className="form-actions">
            <button type="submit" className="button gold" disabled={busy}>
              {t("feedback.send")}
            </button>
          </div>
        </form>
      )}
    </section>
  );
}
