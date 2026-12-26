// Splits a message into text and web addresses: [{ text, url? }]. Only http and
// https become links, and everything is still rendered as plain text.
export function linkParts(message) {
  return message
    .split(/(https?:\/\/[^\s<>"]+)/)
    .filter(Boolean)
    .flatMap((text) => {
      if (!/^https?:\/\//.test(text)) {
        return [{ text }];
      }
      const url = text.replace(/[.,;:!?)\]'’”]+$/, "");
      return url === text ? [{ text, url }] : [{ text: url, url }, { text: text.slice(url.length) }];
    });
}
