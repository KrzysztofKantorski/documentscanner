import { useState } from "react";
import type { KeyboardEvent } from "react";

interface StackInputProps {
  id: string;
  value: string[];
  onChange: (value: string[]) => void;
  invalid?: boolean;
  describedBy?: string;
}

export default function StackInput({ id, value, onChange, invalid, describedBy }: StackInputProps) {
  const [text, setText] = useState("");

  const addFromText = () => {
    const items = text.split(",").map((s) => s.trim()).filter(Boolean);
    if (items.length === 0) return;

    const next = [...value];
    items.forEach((item) => {
      if (!next.some((x) => x.toLowerCase() === item.toLowerCase())) next.push(item);
    });
    onChange(next);
    setText("");
  };

  const handleKeyDown = (e: KeyboardEvent<HTMLInputElement>) => {
    if ((e.key === "Enter" || e.key === ",") && text.trim()) {
      e.preventDefault(); // Enter nie wysyła formularza, gdy dodajemy technologię
      addFromText();
    } else if (e.key === "Backspace" && !text && value.length > 0) {
      onChange(value.slice(0, -1));
    }
  };

  const remove = (item: string) => onChange(value.filter((x) => x !== item));

  return (
    <div className="dj-chips" data-invalid={invalid}>
      {value.map((item) => (
        <span key={item} className="dj-chip">
          {item}
          <button
            type="button"
            className="dj-chip-remove"
            aria-label={`Usuń technologię ${item}`}
            onClick={() => remove(item)}
          >
            ×
          </button>
        </span>
      ))}
      <input
        id={id}
        className="dj-chips-input"
        value={text}
        placeholder={value.length ? "" : "np. Python, Docker (Enter dodaje)"}
        aria-invalid={invalid}
        aria-describedby={describedBy}
        onChange={(e) => setText(e.target.value)}
        onKeyDown={handleKeyDown}
        onBlur={addFromText}
      />
    </div>
  );
}