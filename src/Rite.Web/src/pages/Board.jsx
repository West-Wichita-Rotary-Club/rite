import { useCallback, useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";
import { useAccount } from "../context/AccountContext.jsx";
import { useBoard } from "../context/BoardContext.jsx";
import { api } from "../api.js";
import { SubNav } from "../components/SubNav.jsx";

export function Board() {
  const { t } = useLanguage();
  const { status } = useAccount();
  const { canUse } = useBoard();

  return (
    <section className="section">
      <h1 className="section-title">{t("board.title")}</h1>
      <p className="section-lede">{t("board.intro")}</p>
      <SubNav section="community" />
      {status === "loading" ? <p>{t("labels.loading")}</p> : canUse ? <Topics /> : <AskToJoin />}
    </section>
  );
}

export function AskToJoin() {
  const { t } = useLanguage();
  const { account, askToJoinBoard } = useAccount();
  const [error, setError] = useState("");

  if (!account) {
    return (
      <div className="status-panel">
        <p>{t("board.signInFirst")}</p>
        <div className="form-actions">
          <Link className="button gold" to="/login">
            {t("labels.signIn")}
          </Link>
          <Link className="button ghost" to="/register">
            {t("labels.register")}
          </Link>
        </div>
      </div>
    );
  }
  if (account.boardAccess === "requested") {
    return <p className="status-panel">{t("board.asked")}</p>;
  }
  if (!account.name?.trim()) {
    return (
      <div className="status-panel">
        <p>{t("board.nameFirst")}</p>
        <Link className="button gold" to="/account">
          {t("board.toProfile")}
        </Link>
      </div>
    );
  }
  return (
    <div className="status-panel">
      <p>{t("board.askIntro")}</p>
      {error && <p role="alert">{error}</p>}
      <button
        type="button"
        className="button gold"
        onClick={async () => {
          const result = await askToJoinBoard();
          setError(result.ok ? "" : (t(`board.errors.${result.error}`) ?? t("board.errors.save")));
        }}
      >
        {t("board.ask")}
      </button>
    </div>
  );
}

function Topics() {
  const { t, lang } = useLanguage();
  const { account } = useAccount();
  const { unread, toReview, toLetIn, refresh } = useBoard();
  const navigate = useNavigate();
  const [topics, setTopics] = useState(null);
  const [next, setNext] = useState(null);
  const [writing, setWriting] = useState(false);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  const load = useCallback(
    async (before) => {
      const { ok, data } = await api.listTopics(before);
      if (ok) {
        setTopics((existing) => (before ? [...(existing ?? []), ...data.topics] : data.topics));
        setNext(data.next);
        setError("");
      } else {
        setError(t("board.errors.load"));
      }
    },
    // eslint-disable-next-line react-hooks/exhaustive-deps
    []
  );

  // A changed count means there are new messages, so the list is loaded again
  useEffect(() => {
    load();
  }, [load, unread]);

  async function start(event) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    setBusy(true);
    const { ok, data } = await api.createTopic({ title: form.get("title"), text: form.get("text") });
    setBusy(false);
    if (ok) {
      navigate(`/board/${data.id}`);
    } else {
      setError(t(`board.errors.${data?.error}`) ?? t("board.errors.save"));
    }
  }

  return (
    <>
      <p className="privacy-note">{t("board.rules")}</p>
      {error && (
        <div className="status-panel warning" role="alert">
          {error}
        </div>
      )}
      {account.isCoordinator && toLetIn > 0 && (
        <p className="status-panel">
          {toLetIn} {t(toLetIn === 1 ? "board.toLetInOne" : "board.toLetIn")}{" "}
          <Link to="/coordinator">{t("labels.coordinatorNavLink")}</Link>
        </p>
      )}
      {account.isCoordinator && toReview > 0 && <Reports onDecided={() => Promise.all([refresh(), load()])} />}

      {writing ? (
        <form className="card board-form" onSubmit={start}>
          <label className="field">
            {t("board.topicTitle")}
            <input name="title" required maxLength={150} autoFocus />
          </label>
          <label className="field">
            {t("board.message")}
            <textarea name="text" required maxLength={5000} rows={6} />
          </label>
          <div className="form-actions">
            <button type="submit" className="button gold" disabled={busy}>
              {t("board.post")}
            </button>
            <button type="button" className="button ghost" onClick={() => setWriting(false)}>
              {t("board.cancel")}
            </button>
          </div>
        </form>
      ) : (
        <div className="form-actions">
          <button type="button" className="button gold" onClick={() => setWriting(true)}>
            {t("board.start")}
          </button>
          {unread > 0 && (
            <button type="button" className="button ghost" onClick={() => api.markBoardRead().then(refresh)}>
              {t("board.markAllRead")}
            </button>
          )}
        </div>
      )}

      {topics === null && !error && <p>{t("labels.loading")}</p>}
      {topics?.length === 0 && <p className="empty-note">{t("board.empty")}</p>}
      <ul className="board-list">
        {(topics ?? []).map((topic) => (
          <li key={topic.id} className="card">
            <h2>
              <Link to={`/board/${topic.id}`}>{topic.title}</Link>{" "}
              {topic.unread > 0 && (
                <span className="unread-count">
                  {topic.unread}{" "}
                  <span className="visually-hidden">{t("board.unread")}</span>
                </span>
              )}
              {topic.removed && <span className="pending-badge">{t("board.removedTopic")}</span>}
            </h2>
            <p className="meta">
              {t("board.startedBy")} {topic.author?.name || t("board.someone")} · {topic.replies}{" "}
              {t(topic.replies === 1 ? "board.replyOne" : "board.replies")} · {t("board.lastMessage")}:{" "}
              {topic.lastAuthor?.name || t("board.someone")}, {new Date(topic.lastPostAt).toLocaleString(lang)}
            </p>
          </li>
        ))}
      </ul>
      {next && (
        <button type="button" className="button ghost" onClick={() => load(next)}>
          {t("board.more")}
        </button>
      )}
    </>
  );
}

function Reports({ onDecided }) {
  const { t } = useLanguage();
  const { toReview } = useBoard();
  const [reports, setReports] = useState([]);
  const [error, setError] = useState("");

  useEffect(() => {
    api.listBoardReports().then(({ ok, data }) => (ok ? setReports(data) : setError(t("board.errors.load"))));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [toReview]);

  async function decide(request, report) {
    const { ok } = await request(report.postId);
    if (ok) {
      setReports((existing) => existing.filter((other) => other.postId !== report.postId));
      onDecided();
    } else {
      setError(t("board.errors.save"));
    }
  }

  return (
    <section aria-labelledby="reports-title">
      <h2 className="form-title" id="reports-title">
        {t("board.reportsTitle")}
      </h2>
      {error && <p role="alert">{error}</p>}
      {reports.map((report) => (
        <article key={report.postId} className="card cranberry">
          <h3 className="card-title">{report.title}</h3>
          <p className="meta">{report.author?.name || t("board.someone")}</p>
          <p className="board-text">{report.text}</p>
          {report.reasons.map((reason, index) => (
            <p className="meta" key={index}>
              {t("board.reportedBy")} {reason.by || t("board.someone")}: {reason.reason}
            </p>
          ))}
          <div className="form-actions">
            {report.canRemove && (
              <button type="button" className="button gold" onClick={() => decide(api.removePost, report)}>
                {t("board.remove")}
              </button>
            )}
            <button type="button" className="button ghost" onClick={() => decide(api.keepPost, report)}>
              {t("board.keep")}
            </button>
            <Link to={`/board/${report.topicId}`}>{t("board.openTopic")}</Link>
          </div>
        </article>
      ))}
    </section>
  );
}
