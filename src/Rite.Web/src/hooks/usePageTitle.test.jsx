import { beforeEach, describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { App } from "../App.jsx";
import { builtInCopy, LanguageProvider } from "../i18n.jsx";
import { AccountProvider } from "../context/AccountContext.jsx";
import { schoolSlug } from "../lib/schools.js";

const SCHOOL = { type: "school", name: "Colegio José María", place: "Panama", desc: { en: "x", es: "x" } };

beforeEach(() => {
  window.localStorage.clear();
  vi.stubGlobal("fetch", async (url) =>
    url === "/api/schools"
      ? { ok: true, status: 200, json: async () => ({ schools: [SCHOOL] }) }
      : { ok: false, status: 401, json: async () => null }
  );
});

function open(path) {
  render(
    <LanguageProvider>
      <AccountProvider>
        <MemoryRouter initialEntries={[path]}>
          <App />
        </MemoryRouter>
      </AccountProvider>
    </LanguageProvider>
  );
}

describe("page titles", () => {
  it.each([
    ["/", builtInCopy.en.seo.home.title],
    ["/faq", builtInCopy.en.seo.faq.title],
    ["/login", "Sign in | RITE"],
    ["/nothing-here", "Not found | RITE"]
  ])("%s", (path, title) => {
    open(path);
    expect(document.title).toBe(title);
  });

  it("follows the chosen language, with the page's language set", () => {
    open("/faq");
    fireEvent.click(screen.getByRole("button", { name: "ES" }));
    expect(document.title).toBe(builtInCopy.es.seo.faq.title);
    expect(document.documentElement.lang).toBe("es");
  });

  it("uses the school's name, at the same address as the server", async () => {
    expect(schoolSlug(SCHOOL)).toBe("school-colegio-jose-maria");
    open("/schools/school-colegio-jose-maria");
    await waitFor(() => expect(document.title).toBe("Colegio José María | RITE"));
  });

  it("has both languages for every title and description", () => {
    for (const [key, page] of Object.entries(builtInCopy.en.seo)) {
      expect(Object.keys(builtInCopy.es.seo[key])).toEqual(Object.keys(page));
    }
  });
});
