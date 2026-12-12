import { formatSalary } from "../utils/format";
import type { Job } from "../models/job";

interface JobCardProps {
    job: Job;
    selected: boolean;
    onSelect: (job:Job) => void;
    onDelete: (job:Job) => void;
}

export default function JobCard({job, onSelect,onDelete,selected}:JobCardProps) {
    return (
        <li className="dj-item">
            <button
              type="button"
              className="dj-card"
              aria-pressed={selected}
              onClick={() => onSelect(job)}>
                <div className="dj-row">
                    <span className="dj-title">{job.title}</span>
                    <span className="dj-salary">{formatSalary(job)}</span>
                </div>
                <p className="dj-stack">
                    <b>Stack:</b> {job.stack.join(", ")}
                </p>
                <p className="dj-meta">
                    {job.mode}, {job.seniority}
                </p>
              </button>

              <button
                type="button"
                className="dj-delete"
                aria-label={`Usuń ofertę ${job.title}`}
                onClick={() => onDelete(job)}>
                    Usuń
                </button>
        </li>
    );
}