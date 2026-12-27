// "Click {labels.signIn}" -> [{ text: "Click " }, { text: "Sign in", label: true }].
// The guide names buttons by the id of their wording, so it always matches the site,
// also after someone changes a button's text in the editor.
export function guideParts(line, t) {
  return line
    .split(/(\{[\w-]+(?:\.[\w-]+)+\})/)
    .filter(Boolean)
    .map((text) => {
      const label = /^\{.+\..+\}$/.test(text) ? t(text.slice(1, -1)) : null;
      return typeof label === "string" ? { text: label, label: true } : { text };
    });
}

export const guideSteps = (text) =>
  (text ?? "")
    .split("\n")
    .map((step) => step.trim())
    .filter(Boolean);

// Who sees which part. The editor and coordinator parts aren't secret; they are left
// out for everyone else to keep the guide short.
export function guideAudiences(account) {
  return [
    "everyone",
    "teacher",
    "host",
    "leader",
    ...(account?.isEditor || account?.isCoordinator ? ["editor"] : []),
    ...(account?.isCoordinator ? ["coordinator"] : [])
  ];
}
