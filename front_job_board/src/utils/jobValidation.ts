import type { DraftErrors, JobDraft } from "../models/job";

/** Zwraca obiekt błędów (pusty = formularz poprawny). */
export function validateDraft(draft: JobDraft): DraftErrors {
  const errors: DraftErrors = {};
  const from = Number(draft.salaryFrom);
  const to = Number(draft.salaryTo);

  if (draft.title.trim().length < 3) {
    errors.title = "Podaj nazwę stanowiska (min. 3 znaki).";
  }
  if (!draft.salaryFrom || !(from > 0)) {
    errors.salaryFrom = "Podaj kwotę większą od 0.";
  }
  if (!draft.salaryTo || !(to > 0)) {
    errors.salaryTo = "Podaj kwotę większą od 0.";
  } else if (from > 0 && to < from) {
    errors.salaryTo = "Wartość „do” nie może być mniejsza niż „od”.";
  }
  if (draft.stack.length === 0) {
    errors.stack = "Dodaj przynajmniej jedną technologię.";
  }
  return errors;
}