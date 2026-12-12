import { Link } from "react-router";

interface EmptyStateProps {
  hasJobs: boolean;
  onReset: () => void;
}

export default function EmptyState({ hasJobs, onReset }: EmptyStateProps) {
  if (!hasJobs) {
    return (
      <div className="dj-empty">
        Nie ma jeszcze żadnych ofert.{" "}
        <Link to="/jobs/new" className="dj-reset">
          Dodaj pierwszą ofertę
        </Link>
      </div>
    );
  }

  return (
    <div className="dj-empty">
      Brak ofert dla wybranych filtrów.{" "}
      <button type="button" className="dj-reset" onClick={onReset}>
        Wyczyść filtry
      </button>
    </div>
  );
}