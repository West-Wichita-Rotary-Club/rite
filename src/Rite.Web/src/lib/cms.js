// Helpers for the editing page (pages/ContentEditor.jsx). `fields` is always a
// surface's field list from the server (src/Rite.Api/Cms/ContentSchema.cs).

// The web app's built-in wording as editable items: { nav: { home: "Home" } } in
// each language becomes [{ id: "nav.home", text: { en: "Home", es: "Inicio" } }].
export function siteTextItems(copy, overrides) {
  const changed = new Map(overrides.map((item) => [item.id, item]));
  const items = [];
  const walk = (en, es, path) => {
    for (const [key, value] of Object.entries(en)) {
      const id = path ? `${path}.${key}` : key;
      if (value && typeof value === "object") {
        walk(value, es?.[key] ?? {}, id);
      } else {
        items.push(changed.get(id) ?? { id, text: { en: value, es: es?.[key] ?? "" } });
      }
    }
  };
  walk(copy.en, copy.es, "");
  return items;
}

const isLocalized = (field) => field.type.startsWith("localized");

// Every English/Spanish pair in an item. Compared with what was last checked, so
// changing either language makes the check out of date.
export function translationText(fields, item) {
  const pairs = [];
  const walk = (list, source) => {
    for (const field of list) {
      const value = source?.[field.name];
      if (isLocalized(field) && value) {
        pairs.push([value.en ?? "", value.es ?? ""]);
      } else if (field.type === "list") {
        (value ?? []).forEach((entry) => walk(field.fields, entry));
      }
    }
  };
  walk(fields, item);
  return JSON.stringify(pairs);
}

export function yearsText(entry) {
  return entry.range ? `${entry.range.start}-${entry.range.end}` : (entry.years ?? []).join(", ");
}

// "2019, 2023" -> years; "2010-2026" -> range; anything else -> null
export function parseYears(text) {
  const range = text.trim().match(/^(\d{4})\s*[-–]\s*(\d{4})$/);
  if (range) {
    return { range: { start: Number(range[1]), end: Number(range[2]) } };
  }
  const years = text.split(",").map((year) => year.trim());
  return years.every((year) => /^\d{4}$/.test(year)) ? { years: years.map(Number) } : null;
}

export function emptyValue(field) {
  switch (field.type) {
    case "localized":
    case "localized-long":
      return { en: "", es: "" };
    case "select":
      return field.options[0];
    case "choices":
    case "list":
      return [];
    case "participation":
      return [{ role: field.options[0], years: "" }];
    default:
      return "";
  }
}

// The form's working copy of an item, and back again. Years are edited as text.
export function toDraft(fields, item) {
  return Object.fromEntries(
    fields.map((field) => {
      const value = item?.[field.name];
      if (value === undefined || value === null) {
        return [field.name, emptyValue(field)];
      }
      if (field.type === "participation") {
        return [field.name, value.map((entry) => ({ role: entry.role, years: yearsText(entry) }))];
      }
      if (field.type === "list") {
        return [field.name, value.map((entry) => toDraft(field.fields, entry))];
      }
      return [field.name, isLocalized(field) ? { en: value.en ?? "", es: value.es ?? "" } : value];
    })
  );
}

export function fromDraft(fields, draft) {
  return Object.fromEntries(
    fields.map((field) => {
      const value = draft[field.name];
      if (field.type === "participation") {
        return [field.name, value.map((row) => ({ role: row.role, ...parseYears(row.years) }))];
      }
      if (field.type === "list") {
        return [field.name, value.map((entry) => fromDraft(field.fields, entry))];
      }
      return [field.name, value];
    })
  );
}

// What an item looks like as plain lines, for comparing before and after:
// [{ field: "title", lang: "es", text: "..." }]
function lines(fields, item, t) {
  if (!item) {
    return [];
  }
  return fields.flatMap((field) => {
    const value = item[field.name];
    if (value === undefined || value === null) {
      return [];
    }
    const line = (text, lang = "") => ({ key: `${field.name}.${lang}`, field: field.name, lang, text });
    if (isLocalized(field)) {
      return [line(value.en ?? "", "en"), line(value.es ?? "", "es")];
    }
    switch (field.type) {
      case "select":
        return [line(t(`cms.options.${value}`))];
      case "choices":
        return [line(value.map((option) => t(`cms.options.${option}`)).join(", "))];
      case "participation":
        return [line(value.map((entry) => `${t(`roles.${entry.role}`)}: ${yearsText(entry)}`).join("; "))];
      case "list":
        return value.flatMap((entry, index) =>
          lines(field.fields, entry, t).map((inner) => ({
            ...inner,
            key: `${field.name}.${index}.${inner.key}`,
            field: field.name
          }))
        );
      default:
        return [line(String(value))];
    }
  });
}

export function compareItems(fields, before, after, t) {
  const old = new Map(lines(fields, before, t).map((line) => [line.key, line]));
  const now = new Map(lines(fields, after, t).map((line) => [line.key, line]));
  return [...new Set([...old.keys(), ...now.keys()])]
    .map((key) => ({ ...(now.get(key) ?? old.get(key)), before: old.get(key)?.text ?? "", after: now.get(key)?.text ?? "" }))
    .filter((row) => row.before !== row.after);
}
