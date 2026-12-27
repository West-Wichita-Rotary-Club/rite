import { beforeEach, describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { App } from "../App.jsx";
import { builtInCopy, LanguageProvider } from "../i18n.jsx";
import { AccountProvider } from "../context/AccountContext.jsx";
import { issueUrl, replyUrl } from "../lib/feedback.js";

const ITEM = {
  id: 4, kind: "problem", status: "new", message: "The page is blank", email: "ana@example.com",
  page: "/history", language: "es", browser: "TestBrowser", createdAt: "2026-12-26T00:00:00Z"
};
let account;
let inbox;
let requests;
let sendResult;

beforeEach(() => {
  window.localStorage.clear();
  vi.restoreAllMocks();
  account = null;
  inbox = [ITEM, { ...ITEM, id: 3, status: "done", message: "Old one", email: "" }];
  requests = [];
  sendResult = { ok: true, status: 200, json: async () => null };
  vi.stubGlobal("fetch", async (url, options = {}) => {
    const method = options.method ?? "GET";
    if (method !== "GET") {
      requests.push({ url, method, body: options.body && JSON.parse(options.body) });
      return sendResult;
    }
    const body = {
      "/api/account/me": account,
      "/api/account/memories": [],
      "/api/feedback": inbox,
      "/api/faq": { faqs: [] },
      "/api/board/unread": { unread: 0, toReview: 0, toLetIn: 0, newFeedback: 1 }
    }[url];
    return body ? { ok: true, status: 200, json: async () => body } : { ok: false, status: 401, json: async () => null };
  });
});

function open(path) {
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

async function fillIn() {
  fireEvent.click(await screen.findByLabelText("Idea"));
  fireEvent.change(screen.getByLabelText("Your message"), { target: { value: "More photos" } });
}

describe("Feedback", () => {
  it("is reached from the footer and remembers the page, without signing in", async () => {
    open("/faq");
    fireEvent.click(screen.getByRole("link", { name: "Help & feedback" }));
    await fillIn();
    fireEvent.click(screen.getByRole("button", { name: "Send" }));
    expect(await screen.findByRole("heading", { name: "Thank you" })).toBeInTheDocument();
    expect(requests).toEqual([
      {
        url: "/api/feedback", method: "POST",
        body: { kind: "idea", message: "More photos", email: "", website: "", page: "/faq", language: "en" }
      }
    ]);
    expect(screen.getByRole("link", { name: "Back to where I was" })).toHaveAttribute("href", "/faq");
  });

  it("fills in a signed-in member's email, which can be cleared", async () => {
    account = { email: "ben@example.com", name: "Ben" };
    open("/feedback");
    expect(await screen.findByLabelText(/Your email/)).toHaveValue("ben@example.com");
    expect(screen.getByLabelText(/Your email/)).not.toBeRequired();
  });

  it("keeps the message when it could not be sent", async () => {
    sendResult = { ok: false, status: 429, json: async () => ({ error: "too-many-attempts" }) };
    open("/feedback");
    await fillIn();
    fireEvent.click(screen.getByRole("button", { name: "Send" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("Wait a few minutes");
    expect(screen.getByLabelText("Your message")).toHaveValue("More photos");
  });

  it("keeps the trap field away from people and screen readers", async () => {
    open("/feedback");
    await screen.findByLabelText("Your message");
    const trap = document.querySelector("input[name=website]");
    expect(trap).toHaveAttribute("tabindex", "-1");
    expect(trap.closest("[aria-hidden=true]")).not.toBeNull();
  });
});

describe("FeedbackInbox", () => {
  it("is closed to members", async () => {
    account = { email: "ben@example.com", name: "Ben", boardAccess: "member" };
    open("/feedback/inbox");
    expect(await screen.findByText("Only coordinators can see this page.")).toBeInTheDocument();
    expect(screen.queryByRole("link", { name: /^Feedback/ })).not.toBeInTheDocument();
  });

  it("shows coordinators what is open, with a count in the menu", async () => {
    account = { email: "lead@example.com", name: "Lead", isCoordinator: true };
    open("/feedback/inbox");
    expect(await screen.findByText("The page is blank")).toBeInTheDocument();
    expect(screen.queryByText("Old one")).not.toBeInTheDocument();
    expect(await screen.findByRole("link", { name: "Feedback 1 new" })).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText("Status"), { target: { value: "done" } });
    await waitFor(() => expect(requests[0]).toMatchObject({ url: "/api/feedback/4/status", body: { status: "done" } }));
    fireEvent.click(screen.getByRole("button", { name: "Done" }));
    const old = (await screen.findByText("Old one")).closest("li");
    expect(within(old).queryByText("Reply by email")).not.toBeInTheDocument();
  });

  it("warns before opening a public GitHub issue", async () => {
    account = { email: "lead@example.com", name: "Lead", isCoordinator: true };
    const confirm = vi.spyOn(window, "confirm").mockReturnValue(false);
    const openWindow = vi.spyOn(window, "open").mockReturnValue(null);
    open("/feedback/inbox");
    fireEvent.click(await screen.findByRole("button", { name: "Create GitHub issue" }));
    expect(confirm.mock.calls[0][0]).toContain("public");
    expect(openWindow).not.toHaveBeenCalled();
    confirm.mockReturnValue(true);
    fireEvent.click(screen.getByRole("button", { name: "Create GitHub issue" }));
    expect(openWindow).toHaveBeenCalledWith(issueUrl(ITEM), "_blank", "noopener");
  });
});

describe("feedback links", () => {
  it("never puts the sender's email in a GitHub issue", () => {
    const url = new URL(issueUrl(ITEM));
    expect(url.origin + url.pathname).toBe("https://github.com/West-Wichita-Rotary-Club/rite/issues/new");
    expect(url.searchParams.get("body")).toBe("The page is blank\n\nPage: /history\nBrowser: TestBrowser");
    expect(decodeURIComponent(url.href)).not.toContain("ana@");
  });

  it("shortens a long message to an address GitHub accepts", () => {
    expect(issueUrl({ ...ITEM, message: "ñ&".repeat(2500) }).length).toBeLessThanOrEqual(7000);
  });

  it("cannot be given extra email headers", () => {
    expect(replyUrl({ ...ITEM, email: "a@b.com?bcc=c@d.com" }, "Hi")).toMatch(/^mailto:a%40b\.com%3Fbcc%3Dc%40d\.com\?subject=Hi&body=/);
  });

  it("has the same texts in both languages", () => {
    const keys = (value) => Object.entries(value).flatMap(([key, inner]) => (typeof inner === "object" ? keys(inner) : [key]));
    expect(keys(builtInCopy.es.feedback)).toEqual(keys(builtInCopy.en.feedback));
  });
});
