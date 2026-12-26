import { beforeEach, describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { App } from "../App.jsx";
import { builtInCopy, LanguageProvider } from "../i18n.jsx";
import { AccountProvider } from "../context/AccountContext.jsx";
import { linkParts } from "../lib/board.js";

let account;
let responses;
let requests;

const person = (name, isCoordinator = false) => ({ name, isCoordinator });
const post = (id, extra) => ({
  id,
  isOpening: id === 1,
  author: person("Ana"),
  isMine: false,
  state: "visible",
  text: `Message ${id}`,
  createdAt: "2026-12-26T00:00:00Z",
  editedAt: null,
  ...extra
});
const topic = (extra) => ({ id: 7, title: "Lesson ideas", removed: false, readUpTo: 0, hasEarlier: false, posts: [post(1)], ...extra });

beforeEach(() => {
  window.localStorage.clear();
  requests = [];
  account = { email: "ben@example.com", name: "Ben", isCoordinator: false, isEditor: false, boardAccess: "member" };
  responses = {
    "/api/board/unread": { unread: 2, toReview: 0, toLetIn: 0 },
    "/api/board/topics": {
      topics: [
        {
          id: 7, title: "Lesson ideas", author: person("Ana"), replies: 1, unread: 2, removed: false,
          lastAuthor: person("Ana"), lastPostAt: "2026-12-26T00:00:00Z"
        }
      ],
      next: null
    },
    "/api/board/topics/7": topic(),
    "/api/account/memories": []
  };
  vi.stubGlobal("fetch", async (url, options = {}) => {
    const method = options.method ?? "GET";
    if (method !== "GET") {
      requests.push({ url, method, body: options.body && JSON.parse(options.body) });
      const failure = responses[`${method} ${url}`];
      return failure ?? { ok: true, status: 200, json: async () => ({ id: 7 }) };
    }
    if (url === "/api/account/me" && !account) {
      return { ok: false, status: 401, json: async () => null };
    }
    const body = url === "/api/account/me" ? account : responses[url];
    return body ? { ok: true, status: 200, json: async () => body } : { ok: false, status: 404, json: async () => null };
  });
});

function open(path = "/board") {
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

const header = () => within(document.querySelector(".site-header"));

describe("Board", () => {
  it("asks visitors to sign in and requests nothing from the board", async () => {
    account = null;
    open();
    expect(await screen.findByText("Sign in or register to ask to join.")).toBeInTheDocument();
    expect(header().queryByText("Messages")).not.toBeInTheDocument();
  });

  it("lets a member ask to join", async () => {
    account.boardAccess = "none";
    open();
    fireEvent.click(await screen.findByRole("button", { name: "Ask to join" }));
    expect(await screen.findByText("You have asked to join. A coordinator will let you in.")).toBeInTheDocument();
    expect(requests[0].url).toBe("/api/board/join");
  });

  it("sends someone without a name to their profile", async () => {
    account = { ...account, boardAccess: "none", name: "" };
    open();
    expect(await screen.findByRole("link", { name: "Go to my profile" })).toHaveAttribute("href", "/account");
  });

  it("shows the unread count in the header and next to the topic", async () => {
    open();
    expect(await screen.findByRole("link", { name: "Lesson ideas" })).toBeInTheDocument();
    expect(header().getByRole("link", { name: "Messages 2 unread" })).toHaveAttribute("href", "/board");
    expect(document.querySelector(".board-list .unread-count")).toHaveTextContent("2");
  });

  it("starts a topic and opens it", async () => {
    open();
    fireEvent.click(await screen.findByRole("button", { name: "Start a topic" }));
    fireEvent.change(screen.getByLabelText("Title"), { target: { value: "Hello" } });
    fireEvent.change(screen.getByLabelText("Message"), { target: { value: "Hi all" } });
    fireEvent.click(screen.getByRole("button", { name: "Post" }));
    expect(await screen.findByText("Message 1")).toBeInTheDocument();
    expect(requests[0]).toMatchObject({ url: "/api/board/topics", body: { title: "Hello", text: "Hi all" } });
  });

  it("shows coordinators reported messages and lets them remove one", async () => {
    account = { ...account, isCoordinator: true, boardAccess: "none" };
    responses["/api/board/unread"] = { unread: 0, toReview: 1, toLetIn: 1 };
    responses["/api/board/reports"] = [
      { postId: 3, topicId: 7, title: "Lesson ideas", text: "Unkind", author: person("Cy"), canRemove: true, reasons: [{ by: "Ana", reason: "Rude" }] }
    ];
    open();
    expect(await screen.findByText("Reported by Ana: Rude")).toBeInTheDocument();
    expect(screen.getByText(/1 person is waiting to be let in/)).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Remove" }));
    await waitFor(() => expect(requests.map((request) => request.url)).toContain("/api/board/posts/3/remove"));
  });
});

describe("BoardTopic", () => {
  it("marks the topic read up to its last message and keeps new ones marked", async () => {
    responses["/api/board/topics/7"] = topic({ readUpTo: 1, posts: [post(1), post(2)] });
    open("/board/7");
    expect(await screen.findByText("New")).toBeInTheDocument();
    await waitFor(() => expect(requests).toEqual([{ url: "/api/board/topics/7/read", method: "POST", body: { postId: 2 } }]));
    expect(screen.getAllByText("New")).toHaveLength(1);
  });

  it("keeps the reply when it could not be sent", async () => {
    responses["/api/board/topics/7"] = topic({ readUpTo: 1 });
    responses["POST /api/board/topics/7/posts"] = {
      ok: false, status: 429, json: async () => ({ error: "too-many-attempts" })
    };
    open("/board/7");
    fireEvent.change(await screen.findByLabelText("Reply"), { target: { value: "My long reply" } });
    fireEvent.click(screen.getByRole("button", { name: "Post" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("Wait a few minutes");
    expect(screen.getByLabelText("Reply")).toHaveValue("My long reply");
  });

  it("offers edit and delete on your own messages, and report on others'", async () => {
    responses["/api/board/topics/7"] = topic({ readUpTo: 2, posts: [post(1), post(2, { isMine: true })] });
    open("/board/7");
    const [others, mine] = (await screen.findAllByRole("listitem")).filter((item) => item.className === "card");
    expect(within(others).getByRole("button", { name: "Report" })).toBeInTheDocument();
    expect(within(others).queryByRole("button", { name: "Edit" })).not.toBeInTheDocument();
    expect(within(mine).queryByRole("button", { name: "Report" })).not.toBeInTheDocument();
    fireEvent.click(within(mine).getByRole("button", { name: "Edit" }));
    fireEvent.change(within(mine).getByLabelText("Message"), { target: { value: "Fixed" } });
    fireEvent.click(within(mine).getByRole("button", { name: "Save" }));
    await waitFor(() => expect(requests[0]).toMatchObject({ url: "/api/board/posts/2", method: "PUT", body: { text: "Fixed" } }));
  });

  it("shows a message as text, never as HTML", async () => {
    responses["/api/board/topics/7"] = topic({ readUpTo: 1, posts: [post(1, { text: "<img src=x> see https://example.com/a." })] });
    open("/board/7");
    expect(await screen.findByText(/<img src=x> see/)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "https://example.com/a" })).toHaveAttribute("rel", "noopener noreferrer nofollow");
  });

  it("says so when a topic is gone", async () => {
    open("/board/99");
    expect(await screen.findByText("This topic doesn't exist or was removed.")).toBeInTheDocument();
  });
});

describe("board wording and links", () => {
  it("has the same texts in both languages", () => {
    const keys = (value) => Object.entries(value).flatMap(([key, inner]) => (typeof inner === "object" ? keys(inner) : [key]));
    expect(keys(builtInCopy.es.board)).toEqual(keys(builtInCopy.en.board));
  });

  it("links only web addresses", () => {
    expect(linkParts("javascript:alert(1)")).toEqual([{ text: "javascript:alert(1)" }]);
    expect(linkParts("(https://a.org)")).toEqual([{ text: "(" }, { text: "https://a.org", url: "https://a.org" }, { text: ")" }]);
  });
});
