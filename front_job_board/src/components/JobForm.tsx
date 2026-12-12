import { useId, useState } from "react";
import type { FormEvent, KeyboardEvent } from "react";

const WORK_MODES = ["Remote", "Hybrid", "Onsite"] as const;
const SENIORITIES = ["Junior", "Mid", "Senior"] as const;

type WorkMode = (typeof WORK_MODES)[number];
type Seniority = (typeof SENIORITIES)[number];

/** Dane gotowe do zapisu (bez id). */
export interface JobFormValues {
  title: string;
  salaryFrom: number;
  salaryTo: number;
  stack: string[];
  mode: WorkMode;
  seniority: Seniority;
}

interface JobFormProps {
  onSubmit: (values: JobFormValues) => Promise<void>;
  onCancel: () => void;
}

type Errors = Partial<Record<"title" | "salaryFrom" | "salaryTo" | "stack", string>>;

export default function JobForm({ onSubmit, onCancel }: JobFormProps) {
  const uid = useId();

  const [title, setTitle] = useState("");
  const [salaryFrom, setSalaryFrom] = useState("");
  const [salaryTo, setSalaryTo] = useState("");
  const [stack, setStack] = useState<string[]>([]);
  const [stackText, setStackText] = useState("");
  const [mode, setMode] = useState<WorkMode>("Remote");
  const [seniority, setSeniority] = useState<Seniority>("Mid");

  const [errors, setErrors] = useState<Errors>({});
  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState("");

  /* ---- pole technologii: Enter lub przecinek dodaje, Backspace usuwa ostatnią ---- */
  const addStackFromText = () => {
    const items = stackText.split(",").map((s) => s.trim()).filter(Boolean);
    if (items.length === 0) return stack;

    const next = [...stack];
    items.forEach((item) => {
      if (!next.some((x) => x.toLowerCase() === item.toLowerCase())) next.push(item);
    });
    setStack(next);
    setStackText("");
    return next;
  };

  const handleStackKeyDown = (e: KeyboardEvent<HTMLInputElement>) => {
    if ((e.key === "Enter" || e.key === ",") && stackText.trim()) {
      e.preventDefault();
      addStackFromText();
    } else if (e.key === "Backspace" && !stackText && stack.length > 0) {
      setStack(stack.slice(0, -1));
    }
  };

  /* ---- wysyłanie ---- */
  const handleSubmit = async (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();

    const finalStack = addStackFromText(); // dopisz niezatwierdzony tekst z pola
    const from = Number(salaryFrom);
    const to = Number(salaryTo);

    const found: Errors = {};
    if (title.trim().length < 3) found.title = "Podaj nazwę stanowiska (min. 3 znaki).";
    if (!salaryFrom || !(from > 0)) found.salaryFrom = "Podaj kwotę większą od 0.";
    if (!salaryTo || !(to > 0)) found.salaryTo = "Podaj kwotę większą od 0.";
    else if (from > 0 && to < from) found.salaryTo = "Wartość „do” nie może być mniejsza niż „od”.";
    if (finalStack.length === 0) found.stack = "Dodaj przynajmniej jedną technologię.";

    setErrors(found);
    if (Object.keys(found).length > 0) return;

    setSubmitting(true);
    setSubmitError("");
    try {
      await onSubmit({
        title: title.trim(),
        salaryFrom: from,
        salaryTo: to,
        stack: finalStack,
        mode,
        seniority,
      });
    } catch (err: unknown) {
      setSubmitError(err instanceof Error ? err.message : "Nie udało się zapisać oferty.");
      setSubmitting(false);
    }
  };

  const id = (name: string) => `${uid}-${name}`;
  const errId = (name: keyof Errors) => (errors[name] ? `${id(name)}-error` : undefined);

  return (
    <form className="dj-form" onSubmit={handleSubmit} noValidate aria-label="Nowa oferta pracy">
      <div className="dj-field">
        <label htmlFor={id("title")}>Stanowisko</label>
        <input
          id={id("title")}
          className="dj-input"
          value={title}
          placeholder="np. Cloud AI Engineer"
          aria-invalid={!!errors.title}
          aria-describedby={errId("title")}
          onChange={(e) => setTitle(e.target.value)}
        />
        {errors.title && <p id={errId("title")} className="dj-error">{errors.title}</p>}
      </div>

      <div className="dj-grid-2">
        <div className="dj-field">
          <label htmlFor={id("salaryFrom")}>Widełki od (tys. PLN)</label>
          <input
            id={id("salaryFrom")}
            className="dj-input"
            type="number"
            min="0"
            step="1"
            inputMode="numeric"
            value={salaryFrom}
            aria-invalid={!!errors.salaryFrom}
            aria-describedby={errId("salaryFrom")}
            onChange={(e) => setSalaryFrom(e.target.value)}
          />
          {errors.salaryFrom && (
            <p id={errId("salaryFrom")} className="dj-error">{errors.salaryFrom}</p>
          )}
        </div>

        <div className="dj-field">
          <label htmlFor={id("salaryTo")}>Widełki do (tys. PLN)</label>
          <input
            id={id("salaryTo")}
            className="dj-input"
            type="number"
            min="0"
            step="1"
            inputMode="numeric"
            value={salaryTo}
            aria-invalid={!!errors.salaryTo}
            aria-describedby={errId("salaryTo")}
            onChange={(e) => setSalaryTo(e.target.value)}
          />
          {errors.salaryTo && (
            <p id={errId("salaryTo")} className="dj-error">{errors.salaryTo}</p>
          )}
        </div>
      </div>

      <div className="dj-field">
        <label htmlFor={id("stack")}>Stack technologiczny</label>
        <div className="dj-chips" data-invalid={!!errors.stack}>
          {stack.map((item) => (
            <span key={item} className="dj-chip">
              {item}
              <button
                type="button"
                className="dj-chip-remove"
                aria-label={`Usuń technologię ${item}`}
                onClick={() => setStack(stack.filter((x) => x !== item))}
              >
                ×
              </button>
            </span>
          ))}
          <input
            id={id("stack")}
            className="dj-chips-input"
            value={stackText}
            placeholder={stack.length ? "" : "np. Python, Docker (Enter dodaje)"}
            aria-invalid={!!errors.stack}
            aria-describedby={errId("stack")}
            onChange={(e) => setStackText(e.target.value)}
            onKeyDown={handleStackKeyDown}
            onBlur={addStackFromText}
          />
        </div>
        {errors.stack && <p id={errId("stack")} className="dj-error">{errors.stack}</p>}
      </div>

      <div className="dj-grid-2">
        <div className="dj-field">
          <label htmlFor={id("mode")}>Tryb pracy</label>
          <select
            id={id("mode")}
            className="dj-input"
            value={mode}
            onChange={(e) => setMode(e.target.value as WorkMode)}
          >
            {WORK_MODES.map((m) => (
              <option key={m}>{m}</option>
            ))}
          </select>
        </div>

        <div className="dj-field">
          <label htmlFor={id("seniority")}>Poziom</label>
          <select
            id={id("seniority")}
            className="dj-input"
            value={seniority}
            onChange={(e) => setSeniority(e.target.value as Seniority)}
          >
            {SENIORITIES.map((s) => (
              <option key={s}>{s}</option>
            ))}
          </select>
        </div>
      </div>

      {submitError && <p className="dj-error" role="alert">{submitError}</p>}

      <div className="dj-actions">
        <button type="submit" className="dj-btn" disabled={submitting}>
          {submitting ? "Zapisywanie…" : "Opublikuj ofertę"}
        </button>
        <button type="button" className="dj-btn dj-btn--ghost" onClick={onCancel}>
          Anuluj
        </button>
      </div>
    </form>
  );
}