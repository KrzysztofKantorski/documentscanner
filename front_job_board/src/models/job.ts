export const WORK_MODES =["Remote", "Hybrid", "Onsite"] as const;
export const SENIORITIES = ["Junior", "Mid", "Senior"] as const;

export type WorkMode = (typeof WORK_MODES)[number];
export type Seniority= (typeof SENIORITIES)[number];

export interface Job{
    id: string;
    title: string;
    salaryFrom: number;
    salaryTo: number;
    stack: string[];
    mode: WorkMode;
    seniority: Seniority;
}

export type NewJob = Omit<Job,"id">;

export interface JobDraft {
    title: string;
    salaryFrom: string;
    salaryTo: string;
    stack: string[];
    mode: WorkMode;
    seniority: Seniority;
}

export type DraftErrors = Partial<Record<keyof JobDraft, string>>;

export interface JobFilters {
    stack: string;
    mode: string;
    seniority: string;
}

export type FilterName = keyof JobFilters;

export const ALL = "";

export const EMPTY_FILTERS: JobFilters = { stack: ALL, mode: ALL, seniority: ALL };

export const EMPTY_DRAFT: JobDraft = {
  title: "",
  salaryFrom: "",
  salaryTo: "",
  stack: [],
  mode: "Remote",
  seniority: "Mid",
};
