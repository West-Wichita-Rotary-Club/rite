import { useLanguage } from "../i18n.jsx";

export function StoryCards({ stories }) {
  const { localize } = useLanguage();

  return (
    <div className="card-grid">
      {stories.map((story) => (
        <article key={story.id} className={`card ${story.band}`}>
          <p className="meta">
            {localize(story.tag)} · {story.year}
          </p>
          <h3 className="card-title">{localize(story.title)}</h3>
          <p>{localize(story.excerpt)}</p>
          <p className="meta">
            {story.author} · {localize(story.role)}
          </p>
        </article>
      ))}
    </div>
  );
}
