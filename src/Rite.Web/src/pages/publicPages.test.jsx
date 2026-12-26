import { existsSync, readFileSync } from "node:fs";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { App } from "../App.jsx";
import { LanguageProvider } from "../i18n.jsx";
import { AccountProvider } from "../context/AccountContext.jsx";

// The API returns these files as they are, so using them here catches a page that
// reads a field the real content doesn't have.
const content = (name) => JSON.parse(readFileSync(`../../docs/content/${name}.json`, "utf8"));
const memory = {
  id: "m1",
  title: "My host family",
  text: "We still write to each other.",
  photos: [{ id: "p1", url: "/api/community/memories/m1/photos/p1" }]
};
let memories;

beforeEach(() => {
  memories = [memory];
  window.localStorage.clear();
  vi.stubGlobal("fetch", async (url) => {
    const name = url.replace("/api/", "");
    if (name === "account/me") {
      return { ok: false, status: 401, json: async () => null };
    }
    return { ok: true, status: 200, json: async () => (name === "community/memories" ? memories : content(name)) };
  });
});

function open(path, lang = "en") {
  window.localStorage.setItem("rite-lang", lang);
  return render(
    <LanguageProvider>
      <AccountProvider>
        <MemoryRouter initialEntries={[path]}>
          <App />
        </MemoryRouter>
      </AccountProvider>
    </LanguageProvider>
  );
}

describe("public pages", () => {
  it.each(["en", "es"])("shows the text of every story (%s)", async (lang) => {
    open("/stories", lang);
    for (const story of content("stories").stories) {
      expect(await screen.findByText(story.excerpt[lang])).toBeInTheDocument();
    }
  });

  it.each(["en", "es"])("shows every phase of the exchange on the About page (%s)", async (lang) => {
    open("/about", lang);
    for (const phase of content("program-cycle").phases) {
      expect(await screen.findByText(phase.body[lang])).toBeInTheDocument();
    }
  });

  it("shows host-family questions and recruiting stories on the Participate page", async () => {
    open("/participate");
    for (const faq of content("faq").faqs.filter((item) => item.id.startsWith("host-faq"))) {
      expect(await screen.findByText(faq.answer.en)).toBeInTheDocument();
    }
    const story = content("stories").stories.find((item) => item.audiences.includes("recruiting"));
    expect(await screen.findByText(story.excerpt.en)).toBeInTheDocument();
  });

  it("shows approved memories with their photos on the Community page", async () => {
    open("/community");
    expect(await screen.findByText(memory.text)).toBeInTheDocument();
    expect(screen.getByAltText("Photo shared with this memory: My host family")).toHaveAttribute(
      "src",
      memory.photos[0].url
    );
  });

  it("says so when no memory has been approved yet", async () => {
    memories = [];
    open("/community");
    expect(await screen.findByText(/No memories have been shared yet/)).toBeInTheDocument();
  });

  it("shows an alumni profile's memory text and photo", async () => {
    const { profiles } = content("alumni");
    const withMemory = profiles.find((profile) => profile.memories.length > 0);
    const { unmount } = open(`/alumni/${withMemory.id}`);
    expect(await screen.findByText(withMemory.memories[0].body.en)).toBeInTheDocument();
    unmount();

    const withPicture = profiles.find((profile) => profile.pictures.length > 0);
    const { container } = open(`/alumni/${withPicture.id}`);
    await screen.findByText(withPicture.pictures[0].caption.en);
    expect(container.querySelector("figure img")).toHaveAttribute("src", `/${withPicture.pictures[0].src}`);
  });

  it("ships every picture the pages and content use", () => {
    const pictures = content("alumni").profiles.flatMap((profile) => profile.pictures.map((picture) => picture.src));
    for (const file of ["assets/WestWichitaRotary.png", "assets/RITE-Hero-Graphic.jpg", ...pictures]) {
      expect(existsSync(`public/${file}`), file).toBe(true);
    }
  });

  it.each([
    ["/faq", "About RITE"],
    ["/schools", "Participate"],
    ["/alumni/dalia-hale", "Community"]
  ])("keeps the right section highlighted on %s", async (path, section) => {
    open(path);
    const active = within(await screen.findByRole("navigation", { name: "Primary" }))
      .getAllByRole("link")
      .filter((link) => link.classList.contains("active"));
    expect(active.map((link) => link.textContent)).toEqual([section]);
  });
});
