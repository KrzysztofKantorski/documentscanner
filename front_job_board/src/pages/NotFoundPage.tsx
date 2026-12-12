import { Link } from "react-router";

export default function NotFoundPage() {
  return (
    <section className="dj" aria-label="Nie znaleziono strony">
      <header className="dj-top">
        <h1 className="dj-logo">
          <Link to="/">DEVJOBS.AI</Link>
        </h1>
      </header>

      <div className="dj-body">
        <div className="dj-empty">
          Nie ma takiej strony.{" "}
          <Link to="/" className="dj-reset">
            Wróć do ofert
          </Link>
        </div>
      </div>
    </section>
  );
}