import { useCallback, useEffect, useMemo, useState } from "react";
import { Navigate } from "react-router-dom";
import { builtInCopy, useLanguage } from "../i18n.jsx";
import { useAccount } from "../context/AccountContext.jsx";
import { api } from "../api.js";
import { ContentForm } from "../components/ContentForm.jsx";
import { compareItems, fromDraft, siteTextItems, toDraft, translationText } from "../lib/cms.js";

const NEW = "new";

export function ContentEditor() {
  const { t, lang, localize } = useLanguage();
  const { account, status } = useAccount();
  const allowed = Boolean(account?.isEditor || account?.isCoordinator);
  const canPublish = Boolean(account?.isCoordinator);
  const [cms, setCms] = useState(null);
  const [view, setView] = useState("content");
  const [surfaceName, setSurfaceName] = useState("site-text");
  const [search, setSearch] = useState("");
  const [onlyUnchecked, setOnlyUnchecked] = useState(false);
  const [editing, setEditing] = useState(null);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    const { ok, data } = await api.getCms();
    if (ok) {
      setCms({
        ...data,
        content: { ...data.content, "site-text": siteTextItems(builtInCopy, data.content["site-text"]) }
      });
    }
    return ok;
  }, []);

  useEffect(() => {
    if (allowed) {
      load().then((ok) => ok || setError(t("cms.errors.load")));
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [allowed, load]);

  const surfaces = useMemo(() => new Map((cms?.surfaces ?? []).map((surface) => [surface.name, surface])), [cms]);
  const checks = useMemo(
    () => new Map((cms?.checks ?? []).map((check) => [`${check.surface}/${check.itemId}`, check.text])),
    [cms]
  );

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
        <p className="status-panel warning">{t("cms.notAllowed")}</p>
      </section>
    );
  }
  if (!cms) {
    return (
      <section className="section">
        <p>{error || t("labels.loading")}</p>
      </section>
    );
  }

  const surface = surfaces.get(surfaceName);
  const items = cms.content[surfaceName];
  const isChecked = (name, item) =>
    checks.get(`${name}/${item.id}`) === translationText(surfaces.get(name).fields, item);
  const titleOf = (name, item) => localize(item?.[surfaces.get(name).fields[0].name]) ?? "";
  const waiting = new Map(cms.pending.filter((c) => c.surface === surfaceName).map((c) => [c.itemId, c]));

  const wanted = search.trim().toLowerCase();
  const shown = items.filter(
    (item) =>
      (!wanted || JSON.stringify(item).toLowerCase().includes(wanted)) && !(onlyUnchecked && isChecked(surfaceName, item))
  );
  const checkedCount = items.filter((item) => isChecked(surfaceName, item)).length;

  // Runs one request, then shows the result from freshly loaded data
  async function run(request, success) {
    setBusy(true);
    setError("");
    setNotice("");
    const { ok, status: code, data } = await request();
    if (ok || code === 409) {
      await load();
    }
    setBusy(false);
    if (ok) {
      setNotice(success);
    } else if (data?.error === "invalid-field") {
      setError(`${t("cms.errors.field")} ${t(`cms.fields.${data.field}`) ?? data.field}`);
    } else {
      setError(t(`cms.errors.${data?.error}`) ?? t("cms.errors.save"));
    }
    return ok;
  }

  async function save(item, draft, { checked, publish }) {
    const fields = fromDraft(surface.fields, draft);
    const ok = await run(
      () =>
        api.proposeContentChange({
          surface: surfaceName,
          itemId: item?.id ?? null,
          fields,
          checkedText: checked ? translationText(surface.fields, { ...item, ...trimmed(surface.fields, fields) }) : null,
          publish
        }),
      publish ? t("cms.published") : t("cms.sent")
    );
    if (ok) {
      setEditing(null);
    }
  }

  function remove(item) {
    if (window.confirm(`${t("cms.deleteConfirm")} ${titleOf(surfaceName, item)}`)) {
      run(
        () => api.proposeContentChange({ surface: surfaceName, itemId: item.id, delete: true, publish: canPublish }),
        canPublish ? t("cms.published") : t("cms.sent")
      );
    }
  }

  function reject(change) {
    const reason = window.prompt(t("cms.rejectReason"));
    if (reason?.trim()) {
      run(() => api.rejectContentChange(change.id, reason), t("cms.rejected"));
    }
  }

  async function publishAll() {
    if (!window.confirm(t("cms.publishAllConfirm"))) {
      return;
    }
    for (const change of cms.pending) {
      if (!(await run(() => api.approveContentChange(change.id), t("cms.published")))) {
        return;
      }
    }
  }

  const open = (next) => {
    setEditing(null);
    setError("");
    setNotice("");
    setView(next);
  };

  const form = (item) => (
    <ContentForm
      key={item?.id ?? NEW}
      fields={surface.fields}
      // Your own waiting change is continued rather than started again
      initial={toDraft(surface.fields, waiting.get(item?.id)?.after ?? item)}
      canPublish={canPublish}
      error={error}
      busy={busy}
      onCancel={() => {
        setEditing(null);
        setError("");
      }}
      onSave={(draft, options) => save(item, draft, options)}
    />
  );

  const renderChange = (change) => {
    const { fields } = surfaces.get(change.surface);
    // Page text that was never changed before has its original wording in the web app
    const before =
      change.before ??
      (change.surface === "site-text" ? siteTextItems(builtInCopy, []).find((item) => item.id === change.itemId) : null);
    const kind = !change.after && change.surface !== "site-text" ? "deleted" : before ? "edited" : "added";
    const after = change.after ?? (change.surface === "site-text" ? before : null);
    return (
      <article className="card cms-change" key={change.id}>
        <p className="meta">
          {t(`cms.surfaces.${change.surface}`)} · {t(`cms.kinds.${kind}`)} · {change.authorName} ·{" "}
          {new Date(change.createdAt).toLocaleString(lang)}
          {change.spanishChecked && ` · ${t("cms.spanishChecked")}`}
        </p>
        <h3 className="card-title">{titleOf(change.surface, after ?? before)}</h3>
        <div className="cms-scroll">
          <table className="data-table">
            <thead>
              <tr>
                <th>{t("cms.field")}</th>
                <th>{t("cms.before")}</th>
                <th>{t("cms.after")}</th>
              </tr>
            </thead>
            <tbody>
              {compareItems(fields, before, change.after, t).map((row) => (
                <tr key={row.key}>
                  <td>
                    {t(`cms.fields.${row.field}`)}
                    {row.lang && ` (${row.lang.toUpperCase()})`}
                  </td>
                  <td>{row.before}</td>
                  <td>{row.after}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {change.reviewedAt && (
          <p className="meta">
            {t(change.status === "approved" ? "cms.publishedBy" : "cms.rejectedBy")} {change.reviewerName} ·{" "}
            {new Date(change.reviewedAt).toLocaleString(lang)}
            {change.rejectionReason && ` · ${change.rejectionReason}`}
          </p>
        )}
        <div className="form-actions">
          {change.status === "pending" && canPublish && (
            <>
              <button
                type="button"
                className="button gold"
                disabled={busy}
                onClick={() => run(() => api.approveContentChange(change.id), t("cms.published"))}
              >
                {t("cms.publish")}
              </button>
              <button type="button" className="button ghost" disabled={busy} onClick={() => reject(change)}>
                {t("cms.reject")}
              </button>
            </>
          )}
          {change.status === "pending" && change.isMine && (
            <button
              type="button"
              className="button ghost"
              disabled={busy}
              onClick={() => run(() => api.withdrawContentChange(change.id), t("cms.withdrawn"))}
            >
              {t("cms.withdraw")}
            </button>
          )}
          {change.canUndo && canPublish && (
            <button
              type="button"
              className="button ghost"
              disabled={busy}
              onClick={() =>
                window.confirm(t("cms.undoConfirm")) && run(() => api.undoContentChange(change.id), t("cms.undone"))
              }
            >
              {t("cms.undo")}
            </button>
          )}
        </div>
      </article>
    );
  };

  return (
    <section className="section">
      <h1 className="section-title">{t("cms.title")}</h1>
      <p className="section-lede">{t(canPublish ? "cms.introCoordinator" : "cms.introEditor")}</p>

      <div className="child-nav" role="group" aria-label={t("cms.title")}>
        {["content", "waiting", "history"].map((name) => (
          <button
            key={name}
            type="button"
            className={`child-nav-button${view === name ? " active" : ""}`}
            aria-pressed={view === name}
            onClick={() => open(name)}
          >
            {t(`cms.views.${name}`)}
            {name === "waiting" && ` (${cms.pending.length})`}
          </button>
        ))}
      </div>

      {notice && (
        <div className="status-panel" role="status">
          {notice}
        </div>
      )}
      {error && !editing && (
        <div className="status-panel warning" role="alert">
          {error}
        </div>
      )}

      {view === "waiting" && (
        <>
          {canPublish && cms.pending.length > 1 && (
            <div className="form-actions">
              <button type="button" className="button ghost" disabled={busy} onClick={publishAll}>
                {t("cms.publishAll")}
              </button>
            </div>
          )}
          {cms.pending.length ? cms.pending.map(renderChange) : <p className="empty-note">{t("cms.nothingWaiting")}</p>}
        </>
      )}

      {view === "history" &&
        (cms.history.length ? cms.history.map(renderChange) : <p className="empty-note">{t("cms.noHistory")}</p>)}

      {view === "content" && (
        <>
          <div className="filters cms-surfaces">
            {cms.surfaces.map(({ name }) => (
              <button
                key={name}
                type="button"
                className={`filter-button${surfaceName === name ? " active" : ""}`}
                aria-pressed={surfaceName === name}
                onClick={() => {
                  setSurfaceName(name);
                  open("content");
                }}
              >
                {t(`cms.surfaces.${name}`)}
              </button>
            ))}
          </div>
          <div className="cms-tools">
            <label className="field">
              {t("cms.search")}
              <input type="search" value={search} onChange={(event) => setSearch(event.target.value)} />
            </label>
            <label className="cms-check">
              <input type="checkbox" checked={onlyUnchecked} onChange={(event) => setOnlyUnchecked(event.target.checked)} />
              {t("cms.onlyUnchecked")}
            </label>
            <p className="meta">
              {t("cms.spanishChecked")}: {checkedCount} / {items.length}
            </p>
            {surfaceName !== "site-text" && (
              <button type="button" className="button gold" onClick={() => setEditing(NEW)}>
                {t("cms.add")}
              </button>
            )}
          </div>

          {editing === NEW && <div className="card">{form(null)}</div>}
          {shown.length === 0 && <p className="empty-note">{t("cms.nothingFound")}</p>}

          <ul className="cms-list">
            {shown.map((item) => {
              const change = waiting.get(item.id);
              const locked = change && !change.isMine;
              return (
                <li key={item.id} className="card">
                  {editing === item.id ? (
                    form(item)
                  ) : (
                    <div className="cms-item">
                      <div>
                        <h3>{titleOf(surfaceName, item)}</h3>
                        <p className="meta">
                          {surfaceName === "site-text" && `${item.text.es || "—"} · ${item.id}`}
                          {isChecked(surfaceName, item) && ` ✓ ${t("cms.spanishChecked")}`}
                        </p>
                        {change && <span className="pending-badge">{t("cms.waiting")}</span>}
                      </div>
                      <div className="form-actions">
                        <button
                          type="button"
                          className="button ghost"
                          disabled={busy || locked}
                          onClick={() => {
                            setNotice("");
                            setError("");
                            setEditing(item.id);
                          }}
                        >
                          {t("cms.edit")}
                        </button>
                        {!isChecked(surfaceName, item) && (
                          <button
                            type="button"
                            className="button ghost"
                            disabled={busy}
                            onClick={() =>
                              run(
                                () =>
                                  api.checkTranslation({
                                    surface: surfaceName,
                                    itemId: item.id,
                                    text: translationText(surface.fields, item)
                                  }),
                                t("cms.marked")
                              )
                            }
                          >
                            {t("cms.spanishIsRight")}
                          </button>
                        )}
                        {surfaceName !== "site-text" && (
                          <button type="button" className="button ghost" disabled={busy || locked} onClick={() => remove(item)}>
                            {t("cms.delete")}
                          </button>
                        )}
                      </div>
                    </div>
                  )}
                </li>
              );
            })}
          </ul>
        </>
      )}
    </section>
  );
}

// The server trims text; the "checked" wording has to match what it stores
function trimmed(fields, values) {
  const tidy = (field, value) => {
    if (field.type.startsWith("localized")) {
      return { en: value.en.trim(), es: value.es.trim() };
    }
    return field.type === "list" ? value.map((entry) => trimmed(field.fields, entry)) : value;
  };
  return Object.fromEntries(fields.map((field) => [field.name, tidy(field, values[field.name])]));
}
