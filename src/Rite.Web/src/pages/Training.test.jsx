import { existsSync } from "node:fs";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { App } from "../App.jsx";
import { LanguageProvider } from "../i18n.jsx";
import { AccountProvider } from "../context/AccountContext.jsx";

let account;

beforeEach(() => {
  window.localStorage.clear();
  account = null;
  vi.stubGlobal("fetch", async (url) => {
    const body = { "/api/account/me": account, "/api/account/memories": [] }[url];
    return body ? { ok: true, status: 200, json: async () => body } : { ok: false, status: 401, json: async () => null };
  });
});

function open() {
  return render(
    <LanguageProvider>
      <AccountProvider>
        <MemoryRouter initialEntries={["/training"]}>
          <App />
        </MemoryRouter>
      </AccountProvider>
    </LanguageProvider>
  );
}

describe("Training", () => {
  it("is in the Community menu and links only to files that exist", async () => {
    const { container } = open();
    expect(await screen.findByRole("link", { name: "Training" })).toHaveAttribute("href", "/training");
    const files = [...container.querySelectorAll('a[href^="/assets/"]')].map((link) => link.getAttribute("href"));
    expect(files).toHaveLength(4);
    for (const file of files) {
      expect([file, existsSync(`public${file}`)]).toEqual([file, true]);
    }
  });

  it("offers each group its steps, and the coordinators' part only to coordinators", async () => {
    open();
    expect(await screen.findByRole("link", { name: "Read the steps: Teachers" })).toHaveAttribute("href", "/guide?for=teacher");
    expect(screen.queryByRole("link", { name: "Read the steps: Coordinators" })).not.toBeInTheDocument();
  });

  it("shows a coordinator the handbook", async () => {
    account = { email: "lead@example.com", name: "Lead", isCoordinator: true };
    open();
    expect(await screen.findByRole("link", { name: "Read the steps: Coordinators" })).toHaveAttribute(
      "href",
      "/guide?for=coordinator"
    );
  });
});
