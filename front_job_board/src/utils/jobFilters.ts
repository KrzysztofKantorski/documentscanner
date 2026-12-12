import { ALL } from "../models/job";
import type { FilterName, Job, JobFilters } from "../models/job";

export type FilterOptions = Record<FilterName, string[]>;

const unique = <T,>(values: T[]): T[] => [...new Set(values)];

/** Buduje listy opcji do filtrów na podstawie dostępnych ofert. */
export function getFilterOptions(jobs: Job[]): FilterOptions {
  return {
    stack: unique(jobs.flatMap((j) => j.stack)).sort(),
    mode: unique(jobs.map((j) => j.mode)),
    seniority: unique(jobs.map((j) => j.seniority)),
  };
}

export function applyFilters(jobs: Job[], { stack, mode, seniority }: JobFilters): Job[] {
  return jobs.filter(
    (job) =>
      (stack === ALL || job.stack.includes(stack)) &&
      (mode === ALL || job.mode === mode) &&
      (seniority === ALL || job.seniority === seniority)
  );
}