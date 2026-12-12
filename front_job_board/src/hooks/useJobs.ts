import { useCallback, useEffect, useState } from "react";
import { createJob, deleteJob, fetchJobs } from "../services/jobService";
import type { Job, NewJob } from "../models/job";

export function useJobs() {
  const [jobs, setJobs] = useState<Job[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;

    fetchJobs()
      .then((data) => {
        if (!cancelled) setJobs(data);
      })
      .catch((err: unknown) => {
        if (!cancelled) {
          setError(err instanceof Error ? err.message : "Nie udało się pobrać ofert.");
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, []);

  const addJob = useCallback(async (data: NewJob): Promise<Job> => {
    const job = await createJob(data);
    setJobs((prev) => [job, ...prev]);
    return job;
  }, []);

  const removeJob = useCallback(async (id: string): Promise<void> => {
    await deleteJob(id);
    setJobs((prev) => prev.filter((job) => job.id !== id));
  }, []);

  return { jobs, loading, error, addJob, removeJob };
}