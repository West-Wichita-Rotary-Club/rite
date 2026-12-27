// Empty in both .env.development and .env.production (ps-008): the SPA and the
// API are served from the same origin everywhere — in production because
// src/Rite.Api serves this build's static files directly, and in development via
// vite.config.js's /api proxy to the dotnet API on :5159 — so every call here is
// a same-origin relative path, and no origin needs CORS-approving.
const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? "";

async function getJson(path) {
  const response = await fetch(`${API_BASE_URL}${path}`, { cache: "no-store" });
  if (!response.ok) {
    throw new Error(`${path} returned ${response.status}`);
  }
  return response.json();
}

// Account calls (ps-009) never throw on a non-2xx response — 400/401/409 are
// expected, meaningful outcomes (bad input, wrong credentials, duplicate email),
// not failures the caller should have to catch. AccountContext branches on `ok`
// and the server's `error` code instead.
async function accountRequest(path, { method = "GET", body } = {}) {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    method,
    credentials: "same-origin",
    headers: body ? { "Content-Type": "application/json" } : undefined,
    body: body ? JSON.stringify(body) : undefined
  });
  let data = null;
  try {
    data = await response.json();
  } catch (_error) {
    data = null;
  }
  return { ok: response.ok, status: response.status, data };
}

export const api = {
  getTimeline: () => getJson("/api/timeline"),
  getStories: () => getJson("/api/stories"),
  getAlumni: () => getJson("/api/alumni"),
  getResources: () => getJson("/api/resources"),
  getFaq: () => getJson("/api/faq"),
  getImpact: () => getJson("/api/impact"),
  getProgramCycle: () => getJson("/api/program-cycle"),
  getGuide: () => getJson("/api/guide"),
  getSchools: () => getJson("/api/schools"),
  getCommunityMemories: () => getJson("/api/community/memories"),
  getSiteText: () => getJson("/api/site-text"),
  getCms: () => accountRequest("/api/cms"),
  proposeContentChange: (payload) => accountRequest("/api/cms/changes", { method: "POST", body: payload }),
  approveContentChange: (id) => accountRequest(`/api/cms/changes/${id}/approve`, { method: "POST" }),
  rejectContentChange: (id, reason) =>
    accountRequest(`/api/cms/changes/${id}/reject`, { method: "POST", body: { reason } }),
  undoContentChange: (id) => accountRequest(`/api/cms/changes/${id}/undo`, { method: "POST" }),
  withdrawContentChange: (id) => accountRequest(`/api/cms/changes/${id}`, { method: "DELETE" }),
  checkTranslation: (payload) => accountRequest("/api/cms/checks", { method: "POST", body: payload }),
  makeEditor: (id) => accountRequest(`/api/account/users/${id}/make-editor`, { method: "POST" }),
  removeEditor: (id) => accountRequest(`/api/account/users/${id}/remove-editor`, { method: "POST" }),
  makeBoardMember: (id) => accountRequest(`/api/account/users/${id}/make-board-member`, { method: "POST" }),
  removeBoardMember: (id) => accountRequest(`/api/account/users/${id}/remove-board-member`, { method: "POST" }),
  joinBoard: () => accountRequest("/api/board/join", { method: "POST" }),
  getBoardUnread: () => accountRequest("/api/board/unread"),
  markBoardRead: () => accountRequest("/api/board/read-all", { method: "POST" }),
  listTopics: (before) => accountRequest(`/api/board/topics${before ? `?before=${before}` : ""}`),
  createTopic: (payload) => accountRequest("/api/board/topics", { method: "POST", body: payload }),
  getTopic: (id, before) => accountRequest(`/api/board/topics/${id}${before ? `?before=${before}` : ""}`),
  replyToTopic: (id, text) => accountRequest(`/api/board/topics/${id}/posts`, { method: "POST", body: { text } }),
  markTopicRead: (id, postId) => accountRequest(`/api/board/topics/${id}/read`, { method: "POST", body: { postId } }),
  editPost: (id, payload) => accountRequest(`/api/board/posts/${id}`, { method: "PUT", body: payload }),
  deletePost: (id) => accountRequest(`/api/board/posts/${id}`, { method: "DELETE" }),
  reportPost: (id, reason) => accountRequest(`/api/board/posts/${id}/report`, { method: "POST", body: { reason } }),
  listBoardReports: () => accountRequest("/api/board/reports"),
  keepPost: (id) => accountRequest(`/api/board/posts/${id}/keep`, { method: "POST" }),
  removePost: (id) => accountRequest(`/api/board/posts/${id}/remove`, { method: "POST" }),
  restorePost: (id) => accountRequest(`/api/board/posts/${id}/restore`, { method: "POST" }),
  sendFeedback: (payload) => accountRequest("/api/feedback", { method: "POST", body: payload }),
  listFeedback: () => accountRequest("/api/feedback"),
  setFeedbackStatus: (id, status) => accountRequest(`/api/feedback/${id}/status`, { method: "POST", body: { status } }),
  deleteFeedback: (id) => accountRequest(`/api/feedback/${id}`, { method: "DELETE" }),
  registerAccount: (payload) => accountRequest("/api/account/register", { method: "POST", body: payload }),
  loginAccount: (payload) => accountRequest("/api/account/login", { method: "POST", body: payload }),
  logoutAccount: () => accountRequest("/api/account/logout", { method: "POST" }),
  getCurrentAccount: () => accountRequest("/api/account/me"),
  updateAccountProfile: (payload) => accountRequest("/api/account/me", { method: "PUT", body: payload }),
  listAccounts: () => accountRequest("/api/account/users"),
  deactivateAccount: (id) => accountRequest(`/api/account/users/${id}/deactivate`, { method: "POST" }),
  reactivateAccount: (id) => accountRequest(`/api/account/users/${id}/reactivate`, { method: "POST" }),
  getClaim: () => accountRequest("/api/account/claim"),
  saveClaim: (payload) => accountRequest("/api/account/claim", { method: "PUT", body: payload }),
  withdrawClaim: () => accountRequest("/api/account/claim", { method: "DELETE" }),
  listMemories: () => accountRequest("/api/account/memories"),
  createMemory: (payload) => accountRequest("/api/account/memories", { method: "POST", body: payload }),
  updateMemory: (id, payload) => accountRequest(`/api/account/memories/${id}`, { method: "PUT", body: payload }),
  deleteMemory: (id) => accountRequest(`/api/account/memories/${id}`, { method: "DELETE" }),
  // ps-018: coordinator-only review queue, same authorization as the account
  // endpoints above.
  listPendingClaims: () => accountRequest("/api/review/claims"),
  approveClaim: (id) => accountRequest(`/api/review/claims/${id}/approve`, { method: "POST" }),
  rejectClaim: (id, reason) => accountRequest(`/api/review/claims/${id}/reject`, { method: "POST", body: { reason } }),
  listPendingMemories: () => accountRequest("/api/review/memories"),
  approveMemory: (id) => accountRequest(`/api/review/memories/${id}/approve`, { method: "POST" }),
  rejectMemory: (id, reason) =>
    accountRequest(`/api/review/memories/${id}/reject`, { method: "POST", body: { reason } })
};
