import type { Job, NewJob } from "../models/job";

const STORAGE_KEY = "devjobs.jobs";

function readAll(): Job[] {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as Job[]) : [];
  } catch {
    return [];
  }
}

function writeAll(jobs: Job[]): void {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(jobs));
  } catch {
    throw new Error("Nie udało się zapisać danych w przeglądarce.");
  }
}

export async function fetchJobs(): Promise<Job[]> {
  return readAll();
}

export async function createJob(data: NewJob): Promise<Job> {
  const job: Job = { id: crypto.randomUUID(), ...data };
  writeAll([job, ...readAll()]);
  return job;
}

export async function deleteJob(id: string): Promise<void> {
  writeAll(readAll().filter((job) => job.id !== id));
}