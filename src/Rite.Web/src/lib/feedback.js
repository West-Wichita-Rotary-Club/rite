const NEW_ISSUE = "https://github.com/West-Wichita-Rotary-Club/rite/issues/new";
// GitHub refuses addresses much longer than this
const MAX_ADDRESS = 7000;

// A GitHub "new issue" page filled in from feedback, for a coordinator to check and
// submit. The repository is public, so the sender's email is never included.
export function issueUrl(item) {
  const build = (message) => {
    const cut = message.length < item.message.length;
    const title = item.message.split("\n")[0].slice(0, 80);
    const details = [item.page && `Page: ${item.page}`, item.browser && `Browser: ${item.browser}`].filter(Boolean);
    const body = [message + (cut ? "…" : ""), details.join("\n")].filter(Boolean).join("\n\n");
    return `${NEW_ISSUE}?${new URLSearchParams({ title, body })}`;
  };
  let message = item.message;
  while (build(message).length > MAX_ADDRESS) {
    message = message.slice(0, Math.floor(message.length * 0.8));
  }
  return build(message);
}

export function replyUrl(item, subject) {
  const quoted = item.message.slice(0, 1000).replace(/^/gm, "> ");
  return `mailto:${encodeURIComponent(item.email)}?subject=${encodeURIComponent(subject)}&body=${encodeURIComponent(`\n\n${quoted}`)}`;
}
