import type { JobDraft, NewJob } from "../models/job";

/** Zamienia dane z formularza (tekst) na ofertę gotową do zapisu (liczby). */
export function draftToJob(draft: JobDraft): NewJob {
  return {
    title: draft.title.trim(),
    salaryFrom: Number(draft.salaryFrom),
    salaryTo: Number(draft.salaryTo),
    stack: draft.stack,
    mode: draft.mode,
    seniority: draft.seniority,
  };
}