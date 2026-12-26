import { useState } from "react";
import { useLanguage } from "../i18n.jsx";
import { parseYears } from "../lib/cms.js";

function Localized({ field, value, onChange }) {
  const { t } = useLanguage();
  const label = t(`cms.fields.${field.name}`);
  const long = field.type === "localized-long";

  return (
    <div className="cms-pair">
      {["en", "es"].map((lang) => {
        const props = {
          lang,
          value: value[lang],
          required: field.required && lang === "en",
          maxLength: long ? 6000 : 300,
          onChange: (event) => onChange({ ...value, [lang]: event.target.value })
        };
        return (
          <label className="field" key={lang}>
            {label} — {t(`cms.${lang}`)}
            {long ? <textarea rows={5} {...props} /> : <input {...props} />}
          </label>
        );
      })}
    </div>
  );
}

function Participation({ field, value, onChange }) {
  const { t } = useLanguage();
  const update = (index, changes) => onChange(value.map((row, i) => (i === index ? { ...row, ...changes } : row)));

  return (
    <fieldset className="cms-group">
      <legend>{t("cms.fields.participation")}</legend>
      {value.map((row, index) => (
        <div className="cms-row" key={index}>
          <select aria-label={t("cms.role")} value={row.role} onChange={(event) => update(index, { role: event.target.value })}>
            {field.options.map((role) => (
              <option key={role} value={role}>
                {t(`roles.${role}`)}
              </option>
            ))}
          </select>
          <input
            aria-label={t("cms.years")}
            placeholder="2019, 2023"
            required
            value={row.years}
            onChange={(event) => update(index, { years: event.target.value })}
          />
          {value.length > 1 && (
            <button type="button" className="button ghost" onClick={() => onChange(value.filter((_, i) => i !== index))}>
              {t("cms.remove")}
            </button>
          )}
        </div>
      ))}
      <p className="privacy-note">{t("cms.yearsHelp")}</p>
      <button
        type="button"
        className="button ghost"
        onClick={() => onChange([...value, { role: field.options[0], years: "" }])}
      >
        {t("cms.addRole")}
      </button>
    </fieldset>
  );
}

function Fields({ fields, draft, onChange }) {
  const { t } = useLanguage();

  return fields.map((field) => {
    const value = draft[field.name];
    const set = (next) => onChange({ ...draft, [field.name]: next });
    const label = t(`cms.fields.${field.name}`);

    if (field.type.startsWith("localized")) {
      return <Localized key={field.name} field={field} value={value} onChange={set} />;
    }
    if (field.type === "participation") {
      return <Participation key={field.name} field={field} value={value} onChange={set} />;
    }
    if (field.type === "list") {
      return value.map((entry, index) => (
        <fieldset className="cms-group" key={`${field.name}-${index}`}>
          <legend>
            {label} {index + 1}
          </legend>
          <Fields
            fields={field.fields}
            draft={entry}
            onChange={(next) => set(value.map((old, i) => (i === index ? next : old)))}
          />
        </fieldset>
      ));
    }
    if (field.type === "choices") {
      return (
        <fieldset className="cms-group" key={field.name}>
          <legend>{label}</legend>
          {field.options.map((option) => (
            <label className="cms-check" key={option}>
              <input
                type="checkbox"
                checked={value.includes(option)}
                onChange={(event) =>
                  set(event.target.checked ? [...value, option] : value.filter((chosen) => chosen !== option))
                }
              />
              {t(`cms.options.${option}`)}
            </label>
          ))}
        </fieldset>
      );
    }
    return (
      <label className="field" key={field.name}>
        {label}
        {field.type === "select" ? (
          <select value={value} onChange={(event) => set(event.target.value)}>
            {field.options.map((option) => (
              <option key={option} value={option}>
                {t(`cms.options.${option}`)}
              </option>
            ))}
          </select>
        ) : (
          <input value={value} maxLength={300} required={field.required} onChange={(event) => set(event.target.value)} />
        )}
      </label>
    );
  });
}

export function ContentForm({ fields, initial, canPublish, error, busy, onSave, onCancel }) {
  const { t } = useLanguage();
  const [draft, setDraft] = useState(initial);
  const [checked, setChecked] = useState(false);
  const [yearsError, setYearsError] = useState(false);

  function submit(event) {
    event.preventDefault();
    const badYears = fields.some(
      (field) => field.type === "participation" && draft[field.name].some((row) => !parseYears(row.years))
    );
    setYearsError(badYears);
    if (!badYears) {
      onSave(draft, { checked, publish: canPublish && event.nativeEvent.submitter?.value === "publish" });
    }
  }

  return (
    <form className="cms-form" onSubmit={submit}>
      <Fields fields={fields} draft={draft} onChange={setDraft} />
      <label className="cms-check">
        <input type="checkbox" checked={checked} onChange={(event) => setChecked(event.target.checked)} />
        {t("cms.iChecked")}
      </label>
      {(error || yearsError) && (
        <div className="status-panel warning" role="alert">
          {yearsError ? t("cms.errors.years") : error}
        </div>
      )}
      <div className="form-actions">
        {canPublish && (
          <button className="button gold" type="submit" value="publish" disabled={busy}>
            {t("cms.publishNow")}
          </button>
        )}
        {!canPublish && (
          <button className="button gold" type="submit" value="send" disabled={busy}>
            {t("cms.sendForReview")}
          </button>
        )}
        <button className="button ghost" type="button" onClick={onCancel}>
          {t("cms.cancel")}
        </button>
      </div>
    </form>
  );
}
