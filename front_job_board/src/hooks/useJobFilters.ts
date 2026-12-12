import { useMemo, useState } from "react";
import { EMPTY_FILTERS } from "../models/job";
import type { FilterName, Job, JobFilters } from "../models/job";
import { applyFilters, getFilterOptions } from "../utils/jobFilters";

export function useJobFilters(jobs: Job[]) {
  const [filters, setFilters] = useState<JobFilters>(EMPTY_FILTERS);

  const options = useMemo(() => getFilterOptions(jobs), [jobs]);
  const filteredJobs = useMemo(() => applyFilters(jobs, filters), [jobs, filters]);

  const setFilter = <K extends FilterName>(name: K, value: JobFilters[K]) =>
    setFilters((prev) => ({ ...prev, [name]: value }));

  const resetFilters = () => setFilters(EMPTY_FILTERS);

  return { filters, options, filteredJobs, setFilter, resetFilters };
}