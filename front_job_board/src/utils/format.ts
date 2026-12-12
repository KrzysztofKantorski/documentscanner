import type { Job } from "../models/job";

export const formatSalary = (job: Job): string =>
  `${job.salaryFrom}k–${job.salaryTo}k PLN`;