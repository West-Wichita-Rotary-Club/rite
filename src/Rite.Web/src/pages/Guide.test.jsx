import { existsSync, readFileSync } from "node:fs";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { App } from "../App.jsx";
import { builtInCopy, LanguageProvider } from "../i18n.jsx";
import { AccountProvider } from "../context/AccountContext.jsx";
import { guideParts } from "../lib/guide.js";

const guide = JSON.parse(readFileSync("../../docs/content/guide.json", "utf8"));
const lookUp = (lang) => (path) => path.split(".").reduce((value, key) => value?.[key], builtInCopy[lang]);
let account;

beforeEach(() => {
  window.localStorage.clear();
  account = null;
  vi.stubGlobal("fetch", async (url) => {
    const body = { "/api/guide": guide, "/api/account/me": account, "/api/account/memories": [] }[url];
    return body ? { ok: true, status: 200, json: async () => body } : { ok: false, status: 401, json: async () => null };
  });
});

function open(path, siteText) {
  return render(
    <LanguageProvider siteText={siteText}>
      <AccountProvider>
        <MemoryRouter initialEntries={[path]}>
          <App />
        </MemoryRouter>
      </AccountProvider>
    </LanguageProvider>
  );
}

describe("Guide", () => {
  it("shows the part for one kind of user, with the real button names", async () => {
    open("/guide?for=teacher");
    expect(await screen.findByRole("heading", { name: "Share a memory and photos" })).toBeInTheDocument();
    expect(screen.getByText("Save memory")).toBeInTheDocument();
    expect(screen.queryByRole("heading", { name: "Create your account" })).not.toBeInTheDocument();
  });

  it("puts the site's address on the printed page only", async () => {
    open("/guide");
    expect(await screen.findByText("rite-ict.org/guide")).toHaveClass("print-only");
  });

  it("uses a button name that was changed on the site", async () => {
    open("/guide?for=teacher", [{ id: "labels.memorySaveButton", text: { en: "Keep it safe", es: "" } }]);
    expect(await screen.findByText("Keep it safe")).toBeInTheDocument();
  });

  it("keeps the coordinators' part for coordinators, also in the whole guide", async () => {
    open("/guide?for=all");
    expect(await screen.findByRole("heading", { name: "Create your account" })).toBeInTheDocument();
    expect(screen.queryByText("Your weekly checklist")).not.toBeInTheDocument();
  });

  it("shows coordinators everything", async () => {
    account = { email: "lead@example.com", name: "Lead", isCoordinator: true };
    open("/guide?for=all");
    for (const topic of guide.topics) {
      expect(await screen.findByRole("heading", { name: topic.title.en })).toBeInTheDocument();
    }
  });
});

describe("guide content", () => {
  it.each(["en", "es"])("only names buttons that exist (%s)", (lang) => {
    for (const topic of guide.topics) {
      for (const text of [topic.steps[lang], topic.tip?.[lang] ?? ""]) {
        const shown = guideParts(text, lookUp(lang)).map((part) => part.text).join("");
        expect(shown).not.toMatch(/\{[^}]*\.[^}]*\}/);
      }
    }
  });

  it("says the same in both languages", () => {
    const names = (text) => [...text.matchAll(/\{[^}]+\.[^}]+\}/g)].map(([name]) => name).sort();
    for (const { id, steps } of guide.topics) {
      expect([id, steps.es.split("\n").length, names(steps.es)]).toEqual([id, steps.en.split("\n").length, names(steps.en)]);
    }
  });

  it("has every picture it promises", () => {
    for (const { id, picture } of guide.topics) {
      for (const lang of picture ? ["en", "es"] : []) {
        expect([id, existsSync(`public/assets/guide/${id}-${lang}.png`)]).toEqual([id, true]);
      }
    }
  });
});
