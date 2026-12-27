import { useCallback, useEffect, useState } from "react";
import { Navigate } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";
import { useAccount } from "../context/AccountContext.jsx";
import { useBoard } from "../context/BoardContext.jsx";
import { api } from "../api.js";
import { issueUrl, replyUrl } from "../lib/feedback.js";

const STATUSES = ["new", "inprogress", "done"];

export function FeedbackInbox() {
  const { t, lang } = useLanguage();
  const { account, status } = useAccount();
  const { newFeedback, refresh } = useBoard();
  const allowed = Boolean(account?.isCoordinator);
  const [items, setItems] = useState(null);
  const [view, setView] = useState("open");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    const { ok, data } = await api.listFeedback();
    if (ok) {
      setItems(data);
    } else {
      setError(t("feedback.errors.load"));
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    if (allowed) {
      load();
    }
  }, [allowed, load, newFeedback]);

  if (status === "loading") {
    return (
      <section className="section">
        <p>{t("labels.loading")}</p>
      </section>
    );
  }
  if (!account) {
    return <Navigate to="/login" replace />;
  }
  if (!allowed) {
    return (
      <section className="section">
        <p className="status-panel warning">{t("labels.forbiddenNotice")}</p>
      </section>
    );
  }

  async function run(request) {
    setBusy(true);
    setError("");
    const { ok } = await request();
    setBusy(false);
    if (!ok) {
      setError(t("feedback.errors.save"));
    }
    await Promise.all([load(), refresh()]);
  }

  function openIssue(item) {
    if (window.confirm(t("feedback.issueWarning"))) {
      window.open(issueUrl(item), "_blank", "noopener");
    }
  }

  const shown = (items ?? []).filter((item) => view === "all" || (item.status === "done") === (view === "done"));

  return (
    <section className="section">
      <h1 className="section-title">{t("feedback.inboxTitle")}</h1>
      <p className="section-lede">{t("feedback.inboxIntro")}</p>
      <div className="child-nav" role="group" aria-label={t("feedback.inboxTitle")}>
        {["open", "done", "all"].map((name) => (
          <button
            key={name}
            type="button"
            className={`child-nav-button${view === name ? " active" : ""}`}
            aria-pressed={view === name}
            onClick={() => setView(name)}
          >
            {t(`feedback.views.${name}`)}
          </button>
        ))}
      </div>
      {error && (
        <div className="status-panel warning" role="alert">
          {error}
        </div>
      )}
      {items === null && !error && <p>{t("labels.loading")}</p>}
      {items !== null && shown.length === 0 && <p className="empty-note">{t("feedback.empty")}</p>}
      <ul className="board-list">
        {shown.map((item) => (
          <li key={item.id} className="card">
            <p className="meta">
              {t(`feedback.kinds.${item.kind}`)} · {new Date(item.createdAt).toLocaleString(lang)}
              <span className={`pending-badge${item.status === "new" ? "" : " approved"}`}>
                {t(`feedback.statuses.${item.status}`)}
              </span>
            </p>
            <p className="board-text">{item.message}</p>
            <p className="meta">
              {[
                item.email || t("feedback.noEmail"),
                item.page && `${t("feedback.page")}: ${item.page}`,
                item.language.toUpperCase(),
                item.browser
              ]
                .filter(Boolean)
                .join(" · ")}
            </p>
            <div className="form-actions">
              <label className="field">
                {t("feedback.status")}
                <select
                  value={item.status}
                  disabled={busy}
                  onChange={(event) => run(() => api.setFeedbackStatus(item.id, event.target.value))}
                >
                  {STATUSES.map((name) => (
                    <option key={name} value={name}>
                      {t(`feedback.statuses.${name}`)}
                    </option>
                  ))}
                </select>
              </label>
              {item.email && (
                <a className="button ghost" href={replyUrl(item, t("feedback.replySubject"))}>
                  {t("feedback.reply")}
                </a>
              )}
              <button type="button" className="button ghost" onClick={() => openIssue(item)}>
                {t("feedback.createIssue")}
              </button>
              <button
                type="button"
                className="button ghost"
                disabled={busy}
                onClick={() => window.confirm(t("feedback.deleteConfirm")) && run(() => api.deleteFeedback(item.id))}
              >
                {t("feedback.delete")}
              </button>
            </div>
          </li>
        ))}
      </ul>
    </section>
  );
}
