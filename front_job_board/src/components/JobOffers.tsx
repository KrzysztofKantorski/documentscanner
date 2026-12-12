import { useState } from "react";
import { Link } from "react-router";
import { useJobs} from "../hooks/useJobs";
import { useJobFilters } from "../hooks/useJobFilters";
import type { Job } from "../models/job";
import JobFilters from "./JobFilters";
import JobCard from "./JobCard";
import EmptyState from "./EmptyState";

interface JobOffersProps{
    onSelect?: (job: Job | null) => void;
}

export default function JobOffers({ onSelect }: JobOffersProps) {
    const { jobs, loading, error, removeJob } = useJobs();
    const { filters, options, filteredJobs, setFilter, resetFilters } = useJobFilters(jobs);

    const [ selectedId, setSelectedId] = useState<string |null> (null);

    const activeId = jobs.some((j) => j.id === selectedId)
    ? selectedId
    : jobs[0]?.id ?? null;
    const handleSelect = (job: Job) => {
    setSelectedId(job.id);
    onSelect?.(job);
  };

  const handleDelete = async (job: Job) => {
    if (!window.confirm(`Usunąć ofertę "${job.title}"?`)) return;
    await removeJob(job.id);
    if (job.id===activeId) onSelect?.(null);
  };

  const showEmpty = !loading && !error && filteredJobs.length === 0;

  return (
    <section className="dj" aria-label="Oferty pracy It">
      <header className="dj-top">
        <h1 className="dj-logo">DEVJOBS.AI</h1>
        <JobFilters filters={filters} options={options} onChange={setFilter}/>
      </header>

      <div className="dj-body">
        <div className="dj-bar">
          <h2 className="dj-heading">Active It Job Offers</h2>
          <Link to="/jobs/new" className="dj-btn">Dodaj oferte</Link>
        </div>

        {loading && <p className="dj-status">Ładownaie ofert...</p>}
        {error && <p className="dj-status dj-status--error">{error}</p>}

        {showEmpty && (
          <EmptyState hasJobs={jobs.length > 0} onReset={resetFilters}/>
        )}


        {filteredJobs.length > 0 && (
          <ul className="dj-list">
            {filteredJobs.map((job) => (
              <JobCard
                key={job.id}
                job={job}
                selected={job.id === activeId}
                onSelect={handleSelect}
                onDelete={handleDelete}
              />
            ))}
          </ul>
        )}
      </div>
    </section>
  )
}