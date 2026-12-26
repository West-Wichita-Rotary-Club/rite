import { useLanguage } from "../i18n.jsx";
import { useContent } from "../hooks/useContent.js";
import { api } from "../api.js";
import { ContentStatus } from "./ContentStatus.jsx";

export function ImpactStats({ limit }) {
  const { localize } = useLanguage();
  const { status, data, error } = useContent(api.getImpact);
  const metrics = (data?.metrics ?? []).slice(0, limit);

  return (
    <>
      <ContentStatus status={status} error={error} />
      {status === "ready" && (
        <div className="stats-grid">
          {metrics.map((metric) => (
            <div key={metric.id} className="stat-card">
              <p className="stat-number">{metric.value}</p>
              <p className="stat-label">{localize(metric.label)}</p>
              {metric.asOf && <p className="stat-asof">{localize(metric.asOf)}</p>}
            </div>
          ))}
        </div>
      )}
    </>
  );
}
