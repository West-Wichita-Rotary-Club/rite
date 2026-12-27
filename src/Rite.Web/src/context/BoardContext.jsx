import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react";
import { useLocation } from "react-router-dom";
import { api } from "../api.js";
import { useAccount } from "./AccountContext.jsx";

const CHECK_EVERY_MS = 60_000;
const NOTHING = { unread: 0, toReview: 0, toLetIn: 0, newFeedback: 0 };
const BoardContext = createContext({ ...NOTHING, canUse: false, refresh: () => {} });

// Also carries the coordinators' count of new feedback, to ask the server only once.
// Keeps the unread count current: on every page change, once a minute, and when the
// person comes back to the tab. A hidden tab doesn't ask.
export function BoardProvider({ children }) {
  const { account } = useAccount();
  const { pathname } = useLocation();
  const [counts, setCounts] = useState(NOTHING);
  const canUse = Boolean(account?.isCoordinator || account?.boardAccess === "member");

  const refresh = useCallback(async () => {
    try {
      const { ok, data } = await api.getBoardUnread();
      if (ok && data) {
        setCounts(data);
      }
    } catch (_error) {
      // Offline for a moment: keep the last count, the next check tries again
    }
  }, []);

  useEffect(() => {
    if (canUse) {
      refresh();
    } else {
      setCounts(NOTHING);
    }
  }, [canUse, account?.email, pathname, refresh]);

  useEffect(() => {
    if (!canUse) {
      return undefined;
    }
    const check = () => document.visibilityState === "visible" && refresh();
    const timer = setInterval(check, CHECK_EVERY_MS);
    document.addEventListener("visibilitychange", check);
    return () => {
      clearInterval(timer);
      document.removeEventListener("visibilitychange", check);
    };
  }, [canUse, refresh]);

  const value = useMemo(() => ({ ...counts, canUse, refresh }), [counts, canUse, refresh]);
  return <BoardContext.Provider value={value}>{children}</BoardContext.Provider>;
}

export const useBoard = () => useContext(BoardContext);
