import { readFileSync } from "node:fs";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { App } from "../App.jsx";
import { builtInCopy, LanguageProvider } from "../i18n.jsx";
import { AccountProvider } from "../context/AccountContext.jsx";
import { compareItems, fromDraft, parseYears, siteTextItems, toDraft, translationText } from "../lib/cms.js";

const TEXT = { name: "text", type: "localized-long", required: true };
const SURFACES = [
  { name: "site-text", fields: [TEXT] },
  {
    name: "faq",
    fields: [
      { name: "question", type: "localized", required: true },
      { name: "answer", type: "localized-long", required: true },
      { name: "category", type: "select", required: true, options: ["general", "host"] }
    ]
  }
];
const FAQ = {
  id: "faq-1",
  question: { en: "What is RITE?", es: "Que es RITE?" },
  answer: { en: "An exchange.", es: "Un intercambio." },
  category: "general"
};
let state;
let account;
let requests;

beforeEach(() => {
  window.localStorage.clear();
  requests = [];
  account = { email: "e@example.com", name: "Eva", isEditor: true, isCoordinator: false };
  state = { surfaces: SURFACES, content: { "site-text": [], faq: [FAQ] }, pending: [], history: [], checks: [] };
  vi.stubGlobal("fetch", async (url, options = {}) => {
    if (options.method && options.method !== "GET") {
      requests.push({ url, method: options.method, body: options.body && JSON.parse(options.body) });
    }
    const body = { "/api/account/me": account, "/api/cms": state, "/api/account/memories": [] }[url] ?? null;
    return { ok: true, status: 200, json: async () => body };
  });
});

function open(siteText) {
  return render(
    <LanguageProvider siteText={siteText}>
      <AccountProvider>
        <MemoryRouter initialEntries={["/edit"]}>
          <App />
        </MemoryRouter>
      </AccountProvider>
    </LanguageProvider>
  );
}

async function openFaq() {
  open();
  fireEvent.click(await screen.findByRole("button", { name: "FAQ" }));
}

const change = (extra) => ({
  id: "c1",
  surface: "faq",
  itemId: "faq-1",
  before: FAQ,
  after: { ...FAQ, question: { en: "What is RITE?", es: "¿Qué es RITE?" } },
  status: "pending",
  authorName: "Eva",
  isMine: false,
  createdAt: "2026-12-26T00:00:00Z",
  ...extra
});

describe("ContentEditor", () => {
  it("is closed to members without a role", async () => {
    account = { ...account, isEditor: false };
    open();
    expect(await screen.findByText("Only editors and coordinators can see this page.")).toBeInTheDocument();
    expect(screen.queryByText("Edit content")).not.toBeInTheDocument();
  });

  it("sends an editor's change for review with the checked wording", async () => {
    await openFaq();
    fireEvent.click(screen.getByRole("button", { name: "Edit" }));
    fireEvent.change(screen.getByLabelText("Question — Spanish"), { target: { value: "¿Qué es RITE? " } });
    fireEvent.click(screen.getByLabelText("I have checked that the Spanish is right"));
    expect(screen.queryByRole("button", { name: "Publish now" })).not.toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Send for review" }));

    expect(await screen.findByText("Sent. A coordinator will review it.")).toBeInTheDocument();
    const { body } = requests[0];
    expect(body).toMatchObject({ surface: "faq", itemId: "faq-1", publish: false });
    expect(body.fields.answer).toEqual(FAQ.answer);
    const stored = { ...FAQ, question: { en: "What is RITE?", es: "¿Qué es RITE?" } };
    expect(body.checkedText).toBe(translationText(SURFACES[1].fields, stored));
  });

  it("lets a coordinator compare and publish a waiting change", async () => {
    account = { ...account, isEditor: false, isCoordinator: true };
    state.pending = [change()];
    open();
    fireEvent.click(await screen.findByRole("button", { name: "Waiting for review (1)" }));
    const row = screen.getByText("Question (ES)").closest("tr");
    expect(within(row).getByText("Que es RITE?")).toBeInTheDocument();
    expect(within(row).getByText("¿Qué es RITE?")).toBeInTheDocument();
    expect(screen.queryByText("Answer (ES)")).not.toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Publish" }));
    await waitFor(() => expect(requests[0]?.url).toBe("/api/cms/changes/c1/approve"));
  });

  it("does not offer publishing to an editor, and locks an item someone else is changing", async () => {
    state.pending = [change()];
    await openFaq();
    expect(screen.getByRole("button", { name: "Edit" })).toBeDisabled();
    fireEvent.click(screen.getByRole("button", { name: "Waiting for review (1)" }));
    expect(screen.queryByRole("button", { name: "Publish" })).not.toBeInTheDocument();
  });

  it("counts Spanish as checked only while the wording is the same", async () => {
    state.checks = [{ surface: "faq", itemId: "faq-1", text: translationText(SURFACES[1].fields, FAQ) }];
    await openFaq();
    expect(screen.getByText("Spanish checked: 1 / 1")).toBeInTheDocument();
  });

  it("uses wording changed on the site in place of the built-in wording", async () => {
    open([{ id: "cms.title", text: { en: "Our own title" } }]);
    expect(await screen.findByRole("heading", { name: "Our own title" })).toBeInTheDocument();
  });
});

describe("cms helpers", () => {
  it("lists every built-in text in both languages", () => {
    const items = siteTextItems(builtInCopy, []);
    expect(items.length).toBeGreaterThan(200);
    expect(items.filter((item) => typeof item.text.en !== "string" || !item.text.es)).toEqual([]);
  });

  it("keeps an alumni profile the same through the form", () => {
    const fields = [
      { name: "name", type: "text" },
      { name: "participation", type: "participation", options: ["leader", "host"] },
      { name: "pictures", type: "list", fields: [{ name: "caption", type: "localized-long" }] }
    ];
    const { profiles } = JSON.parse(readFileSync("../../docs/content/alumni.json", "utf8"));
    for (const profile of profiles) {
      const saved = fromDraft(fields, toDraft(fields, profile));
      expect(saved.participation).toEqual(profile.participation);
      expect(saved.pictures).toEqual(profile.pictures.map(({ caption }) => ({ caption })));
    }
  });

  it("reads years and refuses anything else", () => {
    expect(parseYears("2019, 2023")).toEqual({ years: [2019, 2023] });
    expect(parseYears("2010-2026")).toEqual({ range: { start: 2010, end: 2026 } });
    expect(parseYears("last year")).toBeNull();
    expect(parseYears("")).toBeNull();
  });

  it("names every field and option the server can send", () => {
    const schema = readFileSync("../Rite.Api/Cms/ContentSchema.cs", "utf8");
    const names = [...schema.matchAll(/new\("([A-Za-z]+)", "(?:text|localized|localized-long|select|choices|list|participation)"/g)];
    expect(names.length).toBeGreaterThan(30);
    for (const lang of ["en", "es"]) {
      expect(names.filter(([, name]) => !builtInCopy[lang].cms.fields[name])).toEqual([]);
    }
  });

  it("shows an added item as having nothing before", () => {
    expect(compareItems([TEXT], null, { text: { en: "Hi" } }, (key) => key)).toEqual([
      expect.objectContaining({ lang: "en", before: "", after: "Hi" })
    ]);
  });
});
