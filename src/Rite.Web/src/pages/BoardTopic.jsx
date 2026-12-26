import { useCallback, useEffect, useRef, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { useLanguage } from "../i18n.jsx";
import { useAccount } from "../context/AccountContext.jsx";
import { useBoard } from "../context/BoardContext.jsx";
import { api } from "../api.js";
import { linkParts } from "../lib/board.js";
import { AskToJoin } from "./Board.jsx";

export function BoardTopic() {
  const { t } = useLanguage();
  const { status } = useAccount();
  const { canUse } = useBoard();
  const { id } = useParams();

  return (
    <section className="section">
      <p>
        <Link to="/board">← {t("board.back")}</Link>
      </p>
      {status === "loading" ? <p>{t("labels.loading")}</p> : canUse ? <Topic key={id} id={id} /> : <AskToJoin />}
    </section>
  );
}

function Topic({ id }) {
  const { t } = useLanguage();
  const { account } = useAccount();
  const { unread, refresh } = useBoard();
  const navigate = useNavigate();
  const [topic, setTopic] = useState(null);
  const [missing, setMissing] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [reply, setReply] = useState("");
  const [busy, setBusy] = useState(false);
  const firstNew = useRef(null);
  const markedUpTo = useRef(0);

  const load = useCallback(
    async (before) => {
      const { ok, status, data } = await api.getTopic(id, before);
      if (!ok) {
        setMissing(status === 404);
        setError(status === 404 ? "" : t("board.errors.load"));
        return;
      }
      setTopic((existing) => {
        const posts = new Map([...(existing?.posts ?? []), ...data.posts].map((post) => [post.id, post]));
        return {
          ...data,
          posts: [...posts.values()].sort((a, b) => a.id - b.id),
          // What was new when the page was opened stays marked while it is being read
          readUpTo: existing?.readUpTo ?? data.readUpTo,
          hasEarlier: before || !existing ? data.hasEarlier : existing.hasEarlier
        };
      });
      const last = data.posts.at(-1);
      if (!before && last && last.id > Math.max(data.readUpTo, markedUpTo.current)) {
        markedUpTo.current = last.id;
        await api.markTopicRead(id, last.id);
        refresh();
      }
    },
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [id, refresh]
  );

  useEffect(() => {
    load();
  }, [load, unread]);

  const opened = topic !== null;
  useEffect(() => {
    if (opened) {
      firstNew.current?.scrollIntoView?.({ block: "center" });
    }
  }, [opened]);

  if (missing) {
    return <p className="status-panel warning">{t("board.notFound")}</p>;
  }
  if (!topic) {
    return <p role={error ? "alert" : undefined}>{error || t("labels.loading")}</p>;
  }

  async function run(request, success = "") {
    setBusy(true);
    setNotice("");
    setError("");
    const { ok, data } = await request();
    setBusy(false);
    if (ok) {
      setNotice(success);
      await load();
    } else {
      setError(t(`board.errors.${data?.error}`) ?? t("board.errors.save"));
    }
    return ok;
  }

  async function sendReply(event) {
    event.preventDefault();
    if (await run(() => api.replyToTopic(id, reply))) {
      setReply("");
    }
  }

  async function removeOwn(post) {
    if (!window.confirm(t("board.deleteConfirm"))) {
      return;
    }
    if (post.isOpening && topic.posts.length === 1) {
      const { ok } = await api.deletePost(post.id);
      if (ok) {
        navigate("/board");
      } else {
        setError(t("board.errors.save"));
      }
      return;
    }
    run(() => api.deletePost(post.id));
  }

  function report(post) {
    const reason = window.prompt(t("board.reportPrompt"));
    if (reason?.trim()) {
      run(() => api.reportPost(post.id, reason.slice(0, 500)), t("board.reported"));
    }
  }

  function remove(post) {
    if (window.confirm(t(post.isOpening ? "board.removeTopicConfirm" : "board.removeConfirm"))) {
      run(() => api.removePost(post.id));
    }
  }

  const isNew = (post) => post.id > topic.readUpTo && !post.isMine;
  const firstNewId = topic.posts.find(isNew)?.id;

  return (
    <>
      <h1 className="section-title">{topic.title}</h1>
      {topic.removed && <p className="status-panel warning">{t("board.removedTopic")}</p>}
      {topic.hasEarlier && (
        <button type="button" className="button ghost" onClick={() => load(topic.posts[0].id)}>
          {t("board.earlier")}
        </button>
      )}
      <ul className="board-list">
        {topic.posts.map((post) => (
          <li key={post.id} className="card" ref={post.id === firstNewId ? firstNew : undefined}>
            <Post
              post={post}
              title={topic.title}
              isNew={isNew(post)}
              isCoordinator={account.isCoordinator}
              busy={busy}
              onSave={(payload) => run(() => api.editPost(post.id, payload))}
              onDelete={() => removeOwn(post)}
              onReport={() => report(post)}
              onRemove={() => remove(post)}
              onRestore={() => run(() => api.restorePost(post.id))}
            />
          </li>
        ))}
      </ul>
      {notice && (
        <div className="status-panel" role="status">
          {notice}
        </div>
      )}
      {error && (
        <div className="status-panel warning" role="alert">
          {error}
        </div>
      )}
      {!topic.removed && (
        <form className="board-form" onSubmit={sendReply}>
          <label className="field">
            {t("board.reply")}
            <textarea
              value={reply}
              onChange={(event) => setReply(event.target.value)}
              required
              maxLength={5000}
              rows={4}
            />
          </label>
          <p className="privacy-note">{t("board.rules")}</p>
          <div className="form-actions">
            <button type="submit" className="button gold" disabled={busy}>
              {t("board.post")}
            </button>
          </div>
        </form>
      )}
    </>
  );
}

function Post({ post, title, isNew, isCoordinator, busy, onSave, onDelete, onReport, onRemove, onRestore }) {
  const { t, lang } = useLanguage();
  const [editing, setEditing] = useState(false);
  const visible = post.state === "visible";

  async function save(event) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    if (await onSave({ title: form.get("title"), text: form.get("text") })) {
      setEditing(false);
    }
  }

  return (
    <article>
      <p className="meta">
        {post.author?.name || t("board.someone")}
        {post.author?.isCoordinator && ` (${t("labels.coordinatorBadge")})`} ·{" "}
        <time dateTime={post.createdAt}>{new Date(post.createdAt).toLocaleString(lang)}</time>
        {post.editedAt && visible && ` · ${t("board.edited")}`}
        {isNew && visible && <span className="pending-badge">{t("board.newBadge")}</span>}
      </p>
      {editing ? (
        <form className="board-form" onSubmit={save}>
          {post.isOpening && (
            <label className="field">
              {t("board.topicTitle")}
              <input name="title" defaultValue={title} required maxLength={150} />
            </label>
          )}
          <label className="field">
            {t("board.message")}
            <textarea name="text" defaultValue={post.text} required maxLength={5000} rows={5} autoFocus />
          </label>
          <div className="form-actions">
            <button type="submit" className="button gold" disabled={busy}>
              {t("board.save")}
            </button>
            <button type="button" className="button ghost" onClick={() => setEditing(false)}>
              {t("board.cancel")}
            </button>
          </div>
        </form>
      ) : (
        <>
          {!visible && (
            <p className="empty-note">{t(post.state === "removed" ? "board.removedNote" : "board.deletedNote")}</p>
          )}
          {post.text && (
            <p className="board-text">
              {linkParts(post.text).map((part, index) =>
                part.url ? (
                  <a key={index} href={part.url} target="_blank" rel="noopener noreferrer nofollow">
                    {part.text}
                  </a>
                ) : (
                  part.text
                )
              )}
            </p>
          )}
          <div className="form-actions">
            {visible && post.isMine && (
              <>
                <button type="button" className="button ghost" onClick={() => setEditing(true)}>
                  {t("board.edit")}
                </button>
                <button type="button" className="button ghost" disabled={busy} onClick={onDelete}>
                  {t("board.delete")}
                </button>
              </>
            )}
            {visible && !post.isMine && !isCoordinator && (
              <button type="button" className="button ghost" disabled={busy} onClick={onReport}>
                {t("board.report")}
              </button>
            )}
            {visible && !post.isMine && isCoordinator && (
              <button type="button" className="button ghost" disabled={busy} onClick={onRemove}>
                {t("board.remove")}
              </button>
            )}
            {post.state === "removed" && isCoordinator && (
              <button type="button" className="button ghost" disabled={busy} onClick={onRestore}>
                {t("board.restore")}
              </button>
            )}
          </div>
        </>
      )}
    </article>
  );
}
